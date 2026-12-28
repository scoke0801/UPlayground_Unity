using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UPlayGround.EditorTools;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// uplay가 시작한 Play를 끄지 않고 저장한 C#을 적용한다. 적용은 Hot Reload가 하고, 여기서는 소유 확인과 결과 전달을 맡는다.
    /// 에셋을 새로고침하지 않으므로 다른 세션이 저장 중인 에셋과 코드를 끌어오지 않는다.
    /// </summary>
    public static class UplayReload
    {
        // 새 코드가 몇 프레임 실행된 뒤에 알려야 매 프레임 나는 예외까지 결과에 담긴다.
        private const double SettleSeconds = 0.5;
        // MCP 도구의 조회 제한보다 짧아야 원인을 돌려줄 수 있다. 첫 준비가 끝나기를 기다리는 시간을 포함한다.
        private const double TimeoutSeconds = 200;

        private sealed class Run
        {
            public string runId;
            public double startedAt;
            public double finishedAt;
            public int logMark;
            public PlayCodeReload.Result result;
            public bool isReported;
        }

        private static Run s_run;

        internal static AgentResult Begin(UplaySession.Job job, string[] files)
        {
            if (job == null || !EditorApplication.isPlaying || job.phase == UplaySession.Phase.Stopped)
                return AgentResult.Fail("NO_OWNED_SESSION", "uplay가 시작한 Play가 없습니다. 사용자의 Play에는 적용하지 않습니다.",
                    "편집 모드라면 refresh_unity로 정상 컴파일하세요.");
            if (job.phase != UplaySession.Phase.Ready)
                return AgentResult.Fail("NOT_READY", "Play 준비가 끝나지 않았습니다: " + job.phase, "status가 READY가 된 뒤 다시 호출하세요.");
            // 연결이 끊겨 같은 명령이 다시 와도 새로 시작하지 않고 진행 중인 작업의 결과를 기다리게 한다.
            if (IsRunning(job))
                return Pending(job);
            if (PlayCodeReload.Apply == null)
                return AgentResult.Fail("HOT_RELOAD_UNAVAILABLE", "Hot Reload 패키지가 없습니다.", "stop으로 Play를 끝내고 정상 컴파일하세요.");

            var run = new Run { runId = job.runId, startedAt = EditorApplication.timeSinceStartup, logMark = AgentLogTracker.Mark };
            s_run = run;
            PlayCodeReload.Apply(files, result =>
            {
                run.result = result;
                run.finishedAt = EditorApplication.timeSinceStartup;
            });
            return Pending(job);
        }

        /// <summary>적용 중이거나 아직 알리지 않은 결과가 있으면 그것이 status의 답이다.</summary>
        internal static bool TryGetStatus(UplaySession.Job job, out AgentResult status)
        {
            status = null;
            if (s_run == null || s_run.isReported || job == null || s_run.runId != job.runId)
                return false;
            if (IsRunning(job))
            {
                status = Pending(job);
                return true;
            }

            s_run.isReported = true;
            status = ToResult(s_run.result ?? Interrupted(), new
            {
                seconds = Math.Round((s_run.result == null ? EditorApplication.timeSinceStartup : s_run.finishedAt) - s_run.startedAt, 1),
                details = s_run.result?.Details.Count > 0 ? s_run.result.Details : null,
                newErrors = AgentLogTracker.CountErrors(s_run.logMark),
                s_run.logMark,
                playing = EditorApplication.isPlaying
            });
            return true;
        }

        private static bool IsRunning(UplaySession.Job job)
        {
            if (s_run == null || s_run.isReported || s_run.runId != job.runId || !EditorApplication.isPlaying)
                return false;
            double now = EditorApplication.timeSinceStartup;
            return s_run.result == null
                ? now < s_run.startedAt + TimeoutSeconds
                : s_run.result.Outcome == PlayCodeReload.Outcome.Applied && now < s_run.finishedAt + SettleSeconds;
        }

        private static AgentResult Pending(UplaySession.Job job) =>
            AgentResult.Pending(new { job.runId, playing = EditorApplication.isPlaying }, "RELOADING", "저장한 코드를 적용하고 있습니다. status로 이어서 기다립니다.");

        private static PlayCodeReload.Result Interrupted() => new()
        {
            Outcome = PlayCodeReload.Outcome.Unavailable,
            Message = EditorApplication.isPlaying ? "시간 안에 결과가 오지 않았습니다." : "적용이 끝나기 전에 Play가 종료됐습니다."
        };

        internal static AgentResult ToResult(PlayCodeReload.Result result, object data) => result.Outcome switch
        {
            PlayCodeReload.Outcome.Applied => AgentResult.Ok(data, "RELOADED", result.Message),
            PlayCodeReload.Outcome.NoChange => AgentResult.Ok(data, "NO_CHANGE", result.Message),
            PlayCodeReload.Outcome.CompileError => AgentResult.Fail("COMPILE_ERROR", result.Message,
                "Play는 앞의 코드로 계속 실행 중입니다. 고쳐서 저장하고 reload를 다시 호출하세요. 다른 파일에 새로 만든 코드를 쓴다면 files에 그 파일도 넣으세요.", data),
            PlayCodeReload.Outcome.NeedsCompile => AgentResult.Fail("NEEDS_COMPILE", result.Message,
                "Play 중에는 바꿀 수 없는 변경입니다. stop으로 Play를 끝내고 정상 컴파일한 뒤 다시 start 하세요.", data),
            _ => AgentResult.Fail("RELOAD_UNAVAILABLE", result.Message, "한 번 더 호출해도 같으면 stop으로 Play를 끝내고 정상 컴파일하세요.", data)
        };

        /// <summary>파일 목록을 프로젝트 상대 경로로 맞춘다. 비어 있으면 null이며 저장된 변경 전부를 뜻한다.</summary>
        internal static string[] ParseFiles(JToken token)
        {
            IEnumerable<string> raw = token switch
            {
                JArray array => array.Select(t => (string)t),
                JValue { Type: JTokenType.String } text => ((string)text).Split(',', '\n'),
                _ => Enumerable.Empty<string>()
            };
            string root = Path.GetFullPath(".").Replace('\\', '/').TrimEnd('/') + "/";
            string[] files = raw.Select(f => f?.Trim().Replace('\\', '/'))
                .Where(f => !string.IsNullOrEmpty(f))
                .Select(f => f.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? f.Substring(root.Length) : f)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return files.Length > 0 ? files : null;
        }
    }
}
