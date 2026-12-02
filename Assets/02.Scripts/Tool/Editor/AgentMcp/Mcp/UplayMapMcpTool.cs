using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplayMap"/>의 MCP 어댑터.</summary>
    [McpForUnityTool("uplay_map", Description =
        "UPlayground 맵 작업 안내·검증. 맵·지형·건물·환경 배치 전에 inspect로 파이프라인과 필독 지침을 확인한다. " +
        "action=inspect(profile 선택)|validate(profile, validator; 대상 씬이 열려 있어야 함). plan/apply는 미지원이다.")]
    public static class UplayMapMcpTool
    {
        public class Parameters
        {
            [ToolParameter("inspect | validate", Required = false)] public string action { get; set; }
            [ToolParameter("inspect·validate 대상 프로필 ID", Required = false)] public string profile { get; set; }
            [ToolParameter("validate 대상 도구 ID", Required = false)] public string validator { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplayMap.Handle(@params));
    }
}
