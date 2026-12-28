using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using UPlayGround.HotReload.Protocol;

namespace UPlayGround.HotReload.Worker
{
    /// <summary>
    /// stdin NDJSON 요청을 순서대로 처리하고 stdout에 응답 한 줄을 쓴다. 소스가 바뀌면 요청과 무관하게 알림 한 줄을 먼저 보낸다. 로그는 stderr.
    /// 프로토콜에는 임의 셸 명령이나 C# eval이 없으며, 게임 어셈블리의 사용자 코드를 실행하지 않는다.
    /// 요청 취소는 Editor가 자신이 시작한 이 프로세스를 종료하고 늦게 도착한 응답을 버리는 방식으로 처리한다.
    /// </summary>
    public static class Program
    {
        public const string Version = "0.6.0";

        public static int Main()
        {
            Console.InputEncoding = new UTF8Encoding(false);
            var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            var stdin = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
            void Write(WorkerResponse message)
            {
                message.WorkerVersion = Version;
                string text = JsonConvert.SerializeObject(message, Formatting.None);
                lock (stdout) stdout.WriteLine(text);
            }
            var analyzer = new Analyzer(Write);
            string token = null;

            string line;
            while ((line = stdin.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                WorkerResponse resp;
                WorkerRequest req = null;
                try
                {
                    req = JsonConvert.DeserializeObject<WorkerRequest>(line);
                    if (req == null || req.ProtocolVersion != WorkerProtocol.Version)
                        throw new UnsupportedException(ResultCodes.ProtocolError, "프로토콜 버전 불일치");
                    if (req.Type == WorkerProtocol.Hello) token = req.SessionToken;
                    else if (token == null || req.SessionToken != token)
                        throw new UnsupportedException(ResultCodes.ProtocolError, "세션 토큰 불일치");

                    // 기준선은 Play에 들어가 맵을 읽는 동안 만든다. 그동안은 Editor에 양보하고, 저장한 코드를 분석할 때는 제 속도로 돈다.
                    if (req.Type == WorkerProtocol.PrepareBaseline) SetPriority(ProcessPriorityClass.BelowNormal);
                    else if (req.Type == WorkerProtocol.Analyze) SetPriority(ProcessPriorityClass.Normal);

                    resp = req.Type switch
                    {
                        WorkerProtocol.Hello => new WorkerResponse { ResultCode = ResultCodes.Ok },
                        WorkerProtocol.PrepareBaseline => analyzer.PrepareBaseline(req, CancellationToken.None),
                        WorkerProtocol.Analyze => analyzer.Analyze(req, CancellationToken.None),
                        WorkerProtocol.Sync => analyzer.Sync(req),
                        WorkerProtocol.Shutdown => new WorkerResponse { ResultCode = ResultCodes.Ok },
                        _ => throw new UnsupportedException(ResultCodes.ProtocolError, "알 수 없는 요청: " + req.Type),
                    };
                }
                catch (Exception e) when (UnsupportedException.Find(e) is { } known)
                {
                    resp = new WorkerResponse { ResultCode = known.Code };
                    resp.Diagnostics.Add(new Diagnostic { Code = known.Code, Message = known.Message });
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e);
                    resp = new WorkerResponse { ResultCode = ResultCodes.WorkerUnavailable };
                    resp.Diagnostics.Add(new Diagnostic { Code = ResultCodes.WorkerUnavailable, Message = e.GetType().Name + ": " + e.Message });
                }
                resp.RequestId = req?.RequestId;
                Write(resp);
                if (req?.Type == WorkerProtocol.Shutdown) break;
                // 응답을 보낸 뒤 정리하므로 Editor를 기다리게 하지 않는다. 기준선 준비가 남긴 임시 메모리를 세션 내내 쥐고 있지 않게 한다.
                if (req?.Type == WorkerProtocol.PrepareBaseline)
                {
                    resp = null; line = null;
                    GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
                    analyzer.WarmUpInBackground();
                }
            }
            return 0;
        }

        static void SetPriority(ProcessPriorityClass priority)
        {
            if (!OperatingSystem.IsWindows()) return; // 다른 OS에서는 올리는 데 권한이 필요하다.
            using var me = Process.GetCurrentProcess();
            if (me.PriorityClass != priority) me.PriorityClass = priority;
        }
    }
}
