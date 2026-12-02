using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplayCheat"/>의 MCP 어댑터.</summary>
    [McpForUnityTool("uplay_cheat", Description =
        "UPlayground 치트(F11 패널과 같은 CheatManager, uplay 격리 세션 전용). action=list|run(requestId, command, args). " +
        "치트를 쓴 세션은 진행 검증 근거가 될 수 없다. 재시도에는 같은 requestId를 쓴다.")]
    public static class UplayCheatMcpTool
    {
        public class Parameters
        {
            [ToolParameter("list | run", Required = false)] public string action { get; set; }
            [ToolParameter("run 중복 방지 ID", Required = false)] public string requestId { get; set; }
            [ToolParameter("list가 반환한 명령 이름", Required = false)] public string command { get; set; }
            // IEnumerable 형식은 배열 스키마가 되므로 object로 선언한다. 서버가 배열 스키마를 유지하면 [객체]로 보낸다.
            [ToolParameter("명령 인자 객체(스키마가 배열이면 객체 하나를 담은 배열)", Required = false)] public object args { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplayCheat.Handle(@params));
    }
}
