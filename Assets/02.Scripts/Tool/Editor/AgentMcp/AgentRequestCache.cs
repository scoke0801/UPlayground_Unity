using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// 부작용이 있는 명령의 중복 실행 방지. MCP 서버는 연결이 끊기면 같은 명령을 다시 보낼 수 있어
    /// 같은 requestId에는 처음 결과를 돌려주고 다시 실행하지 않는다.
    /// </summary>
    public static class AgentRequestCache
    {
        private const string Key = "UPlayGround.AgentMcp.Requests";
        private const int Capacity = 20;

        private sealed class Entry
        {
            public string id;
            public bool ok;
            public string code;
            public string message;
            public JToken data;
        }

        /// <summary>
        /// <paramref name="guard"/>는 부작용 전의 거부 사유를 반환한다(통과하면 null).
        /// 거부는 저장하지 않아 조건을 고친 뒤 같은 requestId로 실행할 수 있다.
        /// </summary>
        public static AgentResult RunOnce(string requestId, Func<AgentResult> guard, Func<AgentResult> execute)
        {
            if (string.IsNullOrWhiteSpace(requestId))
                return AgentResult.Fail("MISSING_REQUEST_ID", "부작용이 있는 명령에는 requestId가 필요합니다.",
                    "호출마다 새 requestId를 넣고, 같은 명령의 재시도에는 같은 값을 쓰세요.");

            List<Entry> entries = Load();
            Entry cached = entries.Find(e => e.id == requestId);
            if (cached != null)
            {
                const string note = "이미 처리한 requestId라 다시 실행하지 않았습니다.";
                return cached.ok
                    ? AgentResult.Ok(cached.data, cached.code, note)
                    : AgentResult.Fail(cached.code, cached.message, note, cached.data);
            }

            AgentResult rejection = guard?.Invoke();
            if (rejection != null)
                return rejection;

            AgentResult result = execute();
            entries = Load();
            entries.Add(new Entry
            {
                id = requestId,
                ok = result.IsOk,
                code = result.Code,
                message = result.Message,
                data = result.Data == null ? null : JToken.FromObject(result.Data)
            });
            if (entries.Count > Capacity)
                entries.RemoveRange(0, entries.Count - Capacity);
            SessionState.SetString(Key, JsonConvert.SerializeObject(entries));
            return result;
        }

        private static List<Entry> Load()
        {
            string json = SessionState.GetString(Key, "");
            return string.IsNullOrEmpty(json) ? new List<Entry>() : JsonConvert.DeserializeObject<List<Entry>>(json);
        }
    }
}
