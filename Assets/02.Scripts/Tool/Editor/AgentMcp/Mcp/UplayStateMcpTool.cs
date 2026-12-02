using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplayState"/>의 MCP 어댑터.</summary>
    [McpForUnityTool("uplay_state", Description =
        "UPlayground 상태 조회. action=snapshot(기본, detailed 선택)|logs(since=logMark, warnings, limit)|capture(게임 카메라, UI 제외). " +
        "Play 상태 확인은 Console 덤프나 씬 탐색 대신 이 도구를 먼저 쓴다.")]
    public static class UplayStateMcpTool
    {
        public class Parameters
        {
            [ToolParameter("snapshot | logs | capture", Required = false)] public string action { get; set; }
            [ToolParameter("snapshot에 로스터와 HUD 포함", Required = false)] public bool? detailed { get; set; }
            [ToolParameter("logs 시작 표식(logMark)", Required = false)] public int? since { get; set; }
            [ToolParameter("logs에 경고 포함", Required = false)] public bool? warnings { get; set; }
            [ToolParameter("logs 묶음 상한", Required = false)] public int? limit { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplayState.Handle(@params));
    }
}
