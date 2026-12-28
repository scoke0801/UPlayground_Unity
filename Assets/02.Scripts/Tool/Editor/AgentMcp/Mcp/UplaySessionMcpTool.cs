using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary><see cref="UplaySession"/>의 MCP 어댑터. 준비·종료가 끝날 때까지 MCP 서버가 status를 대신 조회한다.</summary>
    [McpForUnityTool("uplay_session", Description =
        "UPlayground 플레이 진입. action=start(character=" + UplaySession.DefaultCharacter + ", 타이틀 새 게임과 같은 함수)|load(slot, 실제 슬롯의 복사본)|" +
        "status|verify(시작 지급 대조)|reload(files, Play를 끄지 않고 저장한 C#을 적용하고 성공·거부 이유·새 오류를 돌려줌)|stop. 저장은 항상 격리 폴더를 쓴다. " +
        "start·load는 READY나 실패까지, stop은 Play 종료까지 한 번의 호출로 기다리므로 status를 반복하지 않는다. " +
        "대기 시간 초과, PENDING·STOPPING, 연결 오류(Timeout receiving·Connection closed)로 끊겨도 작업은 계속되므로 status를 한 번 호출해 이어서 기다린다. " +
        "첫 안내 가이드 팝업은 게임을 멈추므로 자동으로 닫는다. 팝업 자체를 확인할 때만 guides=true. " +
        "이미 Play 중이면 끝내지 않고 거부하며, 같은 조건의 깨끗한 세션은 REUSED다.",
        RequiresPolling = true, PollAction = "status", MaxPollSeconds = MaxPollSeconds)]
    public static class UplaySessionMcpTool
    {
        // 클라이언트의 호출 제한(.codex/config.toml의 unityMCP tool_timeout_sec)보다 짧아야 진행 상태를 돌려줄 수 있다.
        private const int MaxPollSeconds = 240;

        public class Parameters
        {
            [ToolParameter("start | load | status | verify | reload | stop", Required = false)] public string action { get; set; }
            [ToolParameter("start 캐릭터(CharacterActorType 이름). 생략하면 " + UplaySession.DefaultCharacter, Required = false)] public string character { get; set; }
            [ToolParameter("load 슬롯 번호", Required = false)] public int? slot { get; set; }
            [ToolParameter("reload로 적용할 내 .cs 파일 경로 배열(Assets/...). 생략하면 다른 세션이 저장한 변경까지 모두 적용", Required = false)] public string[] files { get; set; }
            [ToolParameter("true면 준비된 세션을 재사용하지 않음", Required = false)] public bool? fresh { get; set; }
            [ToolParameter("true면 가이드 팝업을 자동으로 닫지 않음", Required = false)] public bool? guides { get; set; }
        }

        public static object HandleCommand(JObject @params) => AgentMcpAdapter.Wrap(UplaySession.Handle(@params));
    }
}
