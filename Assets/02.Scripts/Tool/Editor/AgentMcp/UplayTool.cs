using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UPlayGround.EditorTools;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>허용 목록에 분류된 카탈로그 도구만 검색·실행한다.</summary>
    public static class UplayTool
    {
        private const string AllowlistPath = "Tools/AgentMcp/tool-allowlist.json";

        public sealed class AllowedTool
        {
            public string id;
            public string effect;
            public string output;
            public string note;
        }

        private sealed class Allowlist
        {
            public List<AllowedTool> tools = new();
        }

        public static AgentResult Handle(JObject args)
        {
            string action = (string)args?["action"] ?? "search";
            return action switch
            {
                "search" => Search((string)args?["filter"], (int?)args?["limit"] ?? 10),
                "run" => Run((string)args?["id"]),
                _ => AgentResult.Fail("UNKNOWN_ACTION", "지원하지 않는 action: " + action, "search 또는 run을 사용하세요.")
            };
        }

        public static List<AllowedTool> LoadAllowlist() =>
            JsonConvert.DeserializeObject<Allowlist>(File.ReadAllText(AllowlistPath)).tools;

        /// <summary>실행을 거부하는 이유를 반환한다. null이면 실행할 수 있다.</summary>
        public static string GetDenyReason(string id, IReadOnlyList<AllowedTool> allowlist)
        {
            // 빌드는 사용자 지시가 있어야 하므로 허용 목록에 잘못 올라가도 막는다.
            if (id.Contains("빌드") || id.Contains("BuildManager"))
                return "BUILD_BLOCKED";
            AllowedTool entry = allowlist.FirstOrDefault(t => t.id == id);
            if (entry == null)
                return "UNCLASSIFIED";
            return entry.effect is "read" or "report" ? null : "EFFECT_BLOCKED";
        }

        private static AgentResult Search(string filter, int limit)
        {
            List<AllowedTool> allowlist = LoadAllowlist();
            var matches = UPlaygroundToolCatalog.ToolIds
                .Where(id => string.IsNullOrEmpty(filter) || id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(id => GetDenyReason(id, allowlist) == null ? 0 : 1)
                .ThenBy(id => id, StringComparer.Ordinal)
                .ToList();
            int take = Math.Max(1, Math.Min(limit, 50));
            return AgentResult.Ok(new
            {
                total = matches.Count,
                tools = matches.Take(take).Select(id => new
                {
                    id,
                    runnable = GetDenyReason(id, allowlist) == null,
                    note = allowlist.FirstOrDefault(t => t.id == id)?.note
                }),
                omitted = Math.Max(0, matches.Count - take)
            });
        }

        private static AgentResult Run(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return AgentResult.Fail("MISSING_ID", "id가 필요합니다.", "search로 ID를 찾으세요.");
            if (UplaySession.ShouldWaitForCompile(EditorApplication.isCompiling, EditorApplication.isPlaying) || EditorUtility.scriptCompilationFailed)
                return AgentResult.Fail("COMPILE_NOT_READY", "컴파일 중이거나 컴파일 오류가 있습니다.", "Console 컴파일 오류를 먼저 해결하세요.");

            string normalized = UPlaygroundToolCatalog.NormalizeId(id);
            if (!UPlaygroundToolCatalog.Contains(normalized))
                return AgentResult.Fail("UNKNOWN_ID", "카탈로그에 없는 도구: " + normalized, "search로 ID를 확인하세요.");

            List<AllowedTool> allowlist = LoadAllowlist();
            string deny = GetDenyReason(normalized, allowlist);
            if (deny != null)
                return AgentResult.Fail(deny, "uplay_tool에서 실행할 수 없는 도구입니다: " + normalized,
                    "코드에서 쓰기 범위와 대화상자를 확인해 허용 목록에 분류하거나 기존 실행 경로를 사용하세요.");

            int mark = AgentLogTracker.Mark;
            bool invoked = UPlaygroundToolCatalog.TryExecute(normalized, out string error);
            AllowedTool entry = allowlist.First(t => t.id == normalized);
            var data = new { entry.output, logs = AgentLogTracker.Summarize(mark) };
            if (!invoked)
                return AgentResult.Fail("TOOL_FAILED", Truncate(error), "output 보고서와 logs를 확인하세요.", data);
            // 예외 없이 끝났다는 뜻이며 검증 통과 판정은 보고서로 한다.
            return AgentResult.Ok(data, "INVOKED");
        }

        private static string Truncate(string text) =>
            text != null && text.Length > 1200 ? text.Substring(0, 1200) + "…" : text;
    }
}
