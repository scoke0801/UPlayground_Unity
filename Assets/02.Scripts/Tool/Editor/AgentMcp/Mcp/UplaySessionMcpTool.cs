using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplaySession"/>의 MCP 어댑터. 장기 대기는 status 조회로 확인한다.</summary>
    [McpForUnityTool("uplay_session", Description =
        "UPlayground 플레이 진입. action=start(character=Raon, 타이틀 새 게임과 같은 함수)|load(slot, 실제 슬롯의 복사본)|" +
        "status|verify(시작 지급 대조)|stop. 저장은 항상 격리 폴더를 쓴다. PENDING이면 잠시 뒤 status를 호출한다. " +
        "이미 Play 중이면 끝내지 않고 거부하며, 같은 조건의 깨끗한 세션은 REUSED다.")]
    public static class UplaySessionMcpTool
    {
        public class Parameters
        {
            [ToolParameter("start | load | status | verify | stop", Required = false)] public string action { get; set; }
            [ToolParameter("start 캐릭터(CharacterActorType 이름)", Required = false)] public string character { get; set; }
            [ToolParameter("load 슬롯 번호", Required = false)] public int? slot { get; set; }
            [ToolParameter("true면 준비된 세션을 재사용하지 않음", Required = false)] public bool? fresh { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplaySession.Handle(@params));
    }
}
