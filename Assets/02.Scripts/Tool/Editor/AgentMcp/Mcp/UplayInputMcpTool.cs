using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplayInput"/>의 MCP 어댑터.</summary>
    [McpForUnityTool("uplay_input", Description =
        "UPlayground 가상 게임패드 입력(uplay 세션 전용). action=list_actions(filter)|run(requestId, steps)|status|cancel. " +
        "steps 예: {press:'Attack',ms:100} {move:[0,1],ms:1500} {look:[1,0],ms:300} {wait:'dialogueActive',timeoutMs:5000} " +
        "{sleep:500} {walkTo:[x,y,z]}(assisted). 조건: dialogueActive, dialogueEnded, idle, ready, state:<ActorStateId>, ui:<타입>, noUi:<타입>. " +
        "run은 PENDING을 반환하므로 status로 확인하고, 재시도에는 같은 requestId를 쓴다.")]
    public static class UplayInputMcpTool
    {
        public class Parameters
        {
            [ToolParameter("list_actions | run | status | cancel", Required = false)] public string action { get; set; }
            [ToolParameter("run 중복 방지 ID", Required = false)] public string requestId { get; set; }
            [ToolParameter("run 단계 배열", Required = false)] public object[] steps { get; set; }
            [ToolParameter("list_actions 부분 문자열", Required = false)] public string filter { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplayInput.Handle(@params));
    }
}
