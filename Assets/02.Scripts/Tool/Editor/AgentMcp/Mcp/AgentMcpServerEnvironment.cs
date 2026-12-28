using System;
using UnityEditor;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary>
    /// Unity가 띄우는 공용 MCP HTTP 서버에 사용 정보 전송 끔을 물려준다.
    /// 서버는 Editor의 환경 변수를 이어받으므로 클라이언트 설정(.codex/config.toml)으로는 전달할 수 없다.
    /// </summary>
    [InitializeOnLoad]
    internal static class AgentMcpServerEnvironment
    {
        private const string DisableTelemetryKey = "UNITY_MCP_DISABLE_TELEMETRY";

        static AgentMcpServerEnvironment()
        {
            // 패키지의 자동 시작은 첫 Editor 갱신 이후에 돌므로 로드 시점에 지정하면 늦지 않는다.
            Environment.SetEnvironmentVariable(DisableTelemetryKey, "1");
        }
    }
}
