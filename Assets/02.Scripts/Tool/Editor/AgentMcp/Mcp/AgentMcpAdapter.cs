using MCPForUnity.Editor.Helpers;

namespace UPlayGround.Tool.Editor.AgentMcp.Mcp
{
    /// <summary>MCP 패키지 타입을 참조하는 코드는 이 폴더에만 둔다.</summary>
    internal static class AgentMcpAdapter
    {
        private const double PollIntervalSeconds = 1.0;

        public static object Wrap(AgentResult result)
        {
            if (result.IsPending)
                return new PendingResponse(result.Message ?? result.Code, PollIntervalSeconds, result.Data);
            if (result.IsOk)
                return new SuccessResponse(result.Message ?? result.Code, result.Data);
            return new ErrorResponse(result.Code, new { message = result.Message, next = result.Next, detail = result.Data });
        }
    }
}
