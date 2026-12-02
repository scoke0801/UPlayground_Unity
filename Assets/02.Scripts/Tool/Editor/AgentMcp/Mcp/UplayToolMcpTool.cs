using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplayTool"/>의 MCP 어댑터.</summary>
    [McpForUnityTool("uplay_tool", Description =
        "UPlayground 에디터 도구 검색·실행. action=search(filter, limit)|run(id). " +
        "허용 목록(Tools/AgentMcp/tool-allowlist.json)의 도구만 실행한다. INVOKED는 검증 통과가 아니다.")]
    public static class UplayToolMcpTool
    {
        public class Parameters
        {
            [ToolParameter("search | run", Required = false)] public string action { get; set; }
            [ToolParameter("search 부분 문자열", Required = false)] public string filter { get; set; }
            [ToolParameter("search 결과 상한", Required = false)] public int? limit { get; set; }
            [ToolParameter("run 대상 도구 ID", Required = false)] public string id { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplayTool.Handle(@params));
    }
}
