using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>Agent 도구의 공통 결과. MCP 패키지에 의존하지 않아 execute_code에서도 그대로 쓴다.</summary>
    public sealed class AgentResult
    {
        [JsonProperty("ok")] public bool IsOk { get; private set; }
        [JsonProperty("code")] public string Code { get; private set; }
        [JsonProperty("message", NullValueHandling = NullValueHandling.Ignore)] public string Message { get; private set; }
        [JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)] public object Data { get; private set; }
        [JsonProperty("next", NullValueHandling = NullValueHandling.Ignore)] public string Next { get; private set; }
        [JsonIgnore] public bool IsPending { get; private set; }

        public static AgentResult Ok(object data = null, string code = "OK", string message = null) =>
            new() { IsOk = true, Code = code, Data = data, Message = message };

        /// <summary>아직 끝나지 않은 작업. 폴링을 켠 MCP 도구에서는 서버가 끝날 때까지 대신 조회한다.</summary>
        public static AgentResult Pending(object data, string code, string message = null) =>
            new() { IsOk = true, IsPending = true, Code = code, Data = data, Message = message };

        /// <summary>실패에는 다음에 할 행동 하나를 함께 알린다.</summary>
        public static AgentResult Fail(string code, string message, string next = null, object data = null) =>
            new() { IsOk = false, Code = code, Message = message, Next = next, Data = data };

        public string ToJson() => JsonConvert.SerializeObject(this);

        public JObject ToJObject() => JObject.FromObject(this);
    }
}
