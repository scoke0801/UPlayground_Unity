using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UPlayGround.Dialogue;
using UPlayGround.InputDefine;
using UPlayGround.Manager;
using UPlayGround.State;
using UPlayGround.UI;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// 액션 이름 기반의 가상 게임패드 시퀀스를 Editor update에서 프레임 단위로 실행한다.
    /// 입력은 Input System → InputLayer → 선입력 버퍼의 실제 경로를 지난다.
    /// uplay가 준비한 격리 세션에서만 동작해 사용자의 플레이를 조작하지 않는다.
    /// </summary>
    [InitializeOnLoad]
    public static class UplayInput
    {
        private const string ResultKey = "UPlayGround.AgentMcp.InputRun";
        private const int MinimumHoldFrames = 2;
        private const float ArriveDistance = 1.2f;
        private const float CornerDistance = 0.6f;

        public sealed class RunState
        {
            public string runId;
            public string status;
            public int stepIndex;
            public int stepCount;
            public string failure;
            public double seconds;
            public string fidelity;
            public float[] startPosition;
            public float[] endPosition;
            public float horizontalDistance;
            public JToken state;
            public JToken logs;
        }

        private sealed class Runner
        {
            public RunState result;
            public List<AgentStep> steps;
            public int logMark;
            public double startedAt;
            public double stepStartedAt;
            public double lastTickAt;
            public int stepStartedFrame;
            public bool isStepBegun;
            public int releaseFrame = -1;
            public List<InputControl> controls = new();
            public int pressedCount;
            public Vector3[] corners;
            public int cornerIndex;
        }

        private static Runner s_runner;

        static UplayInput()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static RunState Stored
        {
            get
            {
                string json = SessionState.GetString(ResultKey, "");
                return string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<RunState>(json);
            }
        }

        public static bool IsBusy => s_runner != null;

        public static AgentResult Handle(JObject args)
        {
            string action = (string)args?["action"] ?? "status";
            switch (action)
            {
                case "list_actions":
                    return ListActions((string)args?["filter"]);
                case "run":
                    List<AgentStep> steps = null;
                    return AgentRequestCache.RunOnce((string)args?["requestId"],
                        () => CheckRunnable(args, out steps), () => Run(steps));
                case "status":
                    return Status();
                case "cancel":
                    if (s_runner != null)
                        Finish("cancelled", "요청으로 중단했습니다.");
                    return Status();
                default:
                    return AgentResult.Fail("UNKNOWN_ACTION", "지원하지 않는 action: " + action, "list_actions, run, status, cancel 중에서 고르세요.");
            }
        }

        private static AgentResult CheckOwnedSession()
        {
            UplaySession.Job session = UplaySession.Current;
            if (!EditorApplication.isPlaying || session == null || session.phase != UplaySession.Phase.Ready)
                return AgentResult.Fail("NO_OWNED_SESSION", "uplay_session으로 준비한 플레이에서만 실행합니다.",
                    "uplay_session start 후 READY를 확인하세요.");
            return null;
        }

        private static AgentResult ListActions(string filter)
        {
            AgentResult blocked = CheckOwnedSession();
            if (blocked != null)
                return blocked;

            Gamepad pad = AgentVirtualPad.Acquire();
            var names = new List<object>();
            foreach (string map in new[] { InputMapNames.PlayerAction, InputMapNames.UI })
            {
                foreach (string name in AllActionNames(map))
                {
                    if (!string.IsNullOrEmpty(filter) && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    InputAction inputAction = InputManager.Instance.GetAction(map, name);
                    if (inputAction == null)
                        continue;
                    List<InputControl> controls = AgentBindingResolver.ResolvePress(inputAction, pad);
                    names.Add(new { map, name, pad = controls == null ? null : string.Join("+", controls.Select(c => c.name)) });
                }
            }

            if (s_runner == null)
                AgentVirtualPad.Release();
            return AgentResult.Ok(new { actions = names });
        }

        private static IEnumerable<string> AllActionNames(string map)
        {
            Type type = map == InputMapNames.PlayerAction ? typeof(PlayerAction) : typeof(UIAction);
            return type.GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()).Distinct();
        }

        /// <summary>장치에 손대기 전의 거부 조건.</summary>
        private static AgentResult CheckRunnable(JObject args, out List<AgentStep> steps)
        {
            steps = null;
            AgentResult blocked = CheckOwnedSession();
            if (blocked != null)
                return blocked;
            if (s_runner != null)
                return AgentResult.Fail("BUSY", "입력 시퀀스가 실행 중입니다.", "status로 기다리거나 cancel 하세요.");
            if (!AgentInputPlan.TryParse(args["steps"], out steps, out string error))
                return AgentResult.Fail("BAD_STEPS", error, "steps 형식을 고치세요.");
            List<string> notReady = AgentPlayProbe.GetReadyBlockers();
            if (notReady.Count > 0)
                return AgentResult.Fail("NOT_READY", "게임이 조작 가능한 상태가 아닙니다: " + string.Join(", ", notReady));
            return null;
        }

        private static AgentResult Run(List<AgentStep> steps)
        {
            Gamepad pad = AgentVirtualPad.Acquire();
            // 중간 단계에서 해석에 실패해 일부만 실행되지 않도록 먼저 모두 해석한다.
            for (int i = 0; i < steps.Count; i++)
            {
                if (!NeedsAction(steps[i]) || TryResolve(steps[i], pad, out _, out string reason))
                    continue;
                AgentVirtualPad.Release();
                return AgentResult.Fail("UNRESOLVED_ACTION", $"steps[{i}]: {reason}", "list_actions로 게임패드 바인딩을 확인하세요.");
            }

            bool isAssisted = steps.Any(s => s.kind == AgentStepKind.WalkTo);
            s_runner = new Runner
            {
                steps = steps,
                logMark = AgentLogTracker.Mark,
                startedAt = EditorApplication.timeSinceStartup,
                lastTickAt = EditorApplication.timeSinceStartup,
                result = new RunState
                {
                    runId = DateTime.Now.ToString("HHmmss_fff"),
                    status = "running",
                    stepCount = steps.Count,
                    startPosition = CurrentPosition(),
                    fidelity = (isAssisted ? AgentFidelity.Assisted : AgentFidelity.Input).ToString()
                }
            };
            AgentLedger.Note(isAssisted ? AgentFidelity.Assisted : AgentFidelity.Input, "input " + s_runner.result.runId);
            SessionState.SetString(ResultKey, JsonConvert.SerializeObject(s_runner.result));
            return AgentResult.Ok(new { s_runner.result.runId, s_runner.result.stepCount }, "PENDING", "status로 결과를 확인하세요.");
        }

        private static AgentResult Status()
        {
            if (s_runner != null)
            {
                return AgentResult.Ok(new { s_runner.result.runId, step = s_runner.result.stepIndex, s_runner.result.stepCount }, "PENDING");
            }

            RunState stored = Stored;
            if (stored == null)
                return AgentResult.Ok(null, "NO_RUN");
            if (stored.status == "running")
                return AgentResult.Fail("INTERRUPTED", "스크립트 리로드로 실행이 중단됐습니다. 자동 재실행하지 않습니다.", "상태를 확인한 뒤 새 requestId로 실행하세요.", stored);
            return stored.status == "done"
                ? AgentResult.Ok(stored, "DONE")
                : AgentResult.Fail(stored.status.ToUpperInvariant(), stored.failure, "state와 logs를 확인하세요.", stored);
        }

        private static bool NeedsAction(AgentStep step) =>
            step.kind is AgentStepKind.Press or AgentStepKind.Move or AgentStepKind.Look or AgentStepKind.WalkTo;

        private static bool TryResolve(AgentStep step, Gamepad pad, out List<InputControl> controls, out string reason)
        {
            controls = null;
            bool isVector = step.kind != AgentStepKind.Press;
            string map = step.map ?? InputMapNames.PlayerAction;
            string name = step.kind switch
            {
                AgentStepKind.Press => step.action,
                AgentStepKind.Look => PlayerAction.Look,
                _ => PlayerAction.Move
            };

            InputAction inputAction = InputManager.Instance.GetAction(map, name);
            if (inputAction == null)
            {
                reason = $"액션이 없습니다: {map}/{name}";
                return false;
            }

            controls = AgentBindingResolver.ResolvePress(inputAction, pad);
            if (controls == null || isVector && !(controls.Count == 1 && controls[0] is InputControl<Vector2>))
            {
                reason = $"게임패드로 해석할 수 없는 바인딩입니다: {map}/{name}";
                return false;
            }

            reason = null;
            return true;
        }

        private static void Tick()
        {
            Runner runner = s_runner;
            if (runner == null)
                return;

            try
            {
                if (!EditorApplication.isPlaying || AgentVirtualPad.Device == null)
                {
                    Finish("interrupted", "Play가 종료됐습니다.");
                    return;
                }

                if (EditorApplication.isPaused)
                {
                    Finish("interrupted", "Editor가 일시정지됐습니다.");
                    return;
                }

                PlayerActor player = PartyManager.Instance.ActiveCharacter;
                if (player != null && !player.IsAlive())
                {
                    Finish("failed", "플레이어가 사망했습니다.");
                    return;
                }

                double now = EditorApplication.timeSinceStartup;
                double sinceLastTick = now - runner.lastTickAt;
                runner.lastTickAt = now;
                if (UplaySession.IsDismissingGuide)
                {
                    // 팝업이 닫힐 때까지 게임이 멈춰 있으므로 단계 시간도 멈춰 이동 거리와 대기 제한이 줄지 않게 한다.
                    runner.stepStartedAt += sinceLastTick;
                    return;
                }

                if (runner.releaseFrame >= 0)
                {
                    if (Time.frameCount < runner.releaseFrame)
                        return;
                    runner.releaseFrame = -1;
                    Advance(runner);
                    return;
                }

                AgentStep step = runner.steps[runner.result.stepIndex];
                if (!runner.isStepBegun)
                {
                    Begin(runner, step);
                    return;
                }

                TickStep(runner, step, player);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish("failed", exception.Message);
            }
        }

        private static void Begin(Runner runner, AgentStep step)
        {
            runner.isStepBegun = true;
            runner.stepStartedAt = EditorApplication.timeSinceStartup;
            runner.stepStartedFrame = Time.frameCount;
            runner.controls.Clear();
            runner.pressedCount = 0;
            runner.corners = null;

            if (!NeedsAction(step))
                return;
            if (!TryResolve(step, AgentVirtualPad.Device, out List<InputControl> controls, out string reason))
                throw new InvalidOperationException(reason);
            runner.controls = controls;
            if (step.kind is AgentStepKind.Move or AgentStepKind.Look)
                AgentVirtualPad.Set(controls[0], step.vector);
            if (step.kind == AgentStepKind.WalkTo)
                runner.corners = CalculatePath(step.target);
        }

        private static void TickStep(Runner runner, AgentStep step, PlayerActor player)
        {
            double elapsedMs = (EditorApplication.timeSinceStartup - runner.stepStartedAt) * 1000d;
            int frames = Time.frameCount - runner.stepStartedFrame;

            switch (step.kind)
            {
                case AgentStepKind.Press:
                    // 조합 키는 보조 키가 먼저 반영된 다음 프레임에 주 키를 누른다.
                    if (runner.pressedCount < runner.controls.Count)
                    {
                        if (frames >= runner.pressedCount * MinimumHoldFrames)
                            AgentVirtualPad.Set(runner.controls[runner.pressedCount++], Vector2.right);
                        return;
                    }

                    if (elapsedMs >= step.durationMs && frames >= runner.controls.Count * MinimumHoldFrames)
                        ReleaseAndSettle(runner);
                    return;

                case AgentStepKind.Move:
                case AgentStepKind.Look:
                    if (step.condition != null)
                    {
                        if (IsMet(step.condition))
                            ReleaseAndSettle(runner);
                        else if (elapsedMs > step.timeoutMs)
                            Finish("timeout", "조건을 만족하지 못했습니다: " + step.condition);
                        return;
                    }

                    if (elapsedMs >= step.durationMs && frames >= MinimumHoldFrames)
                        ReleaseAndSettle(runner);
                    return;

                case AgentStepKind.Sleep:
                    if (elapsedMs >= step.durationMs)
                        Advance(runner);
                    return;

                case AgentStepKind.Wait:
                    if (IsMet(step.condition))
                        Advance(runner);
                    else if (elapsedMs > step.timeoutMs)
                        Finish("timeout", "조건을 만족하지 못했습니다: " + step.condition);
                    return;

                case AgentStepKind.WalkTo:
                    TickWalk(runner, step, player, elapsedMs);
                    return;
            }
        }

        /// <summary>경로는 NavMesh가 정하고 이동 자체는 스틱 입력으로 한다. 길 찾기 검증에는 쓸 수 없다.</summary>
        private static Vector3[] CalculatePath(Vector3 target)
        {
            PlayerActor player = PartyManager.Instance.ActiveCharacter;
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(target, out NavMeshHit end, 3f, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(player.transform.position, out NavMeshHit start, 3f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("목적지까지의 NavMesh 경로가 없습니다.");
            return path.corners;
        }

        private static void TickWalk(Runner runner, AgentStep step, PlayerActor player, double elapsedMs)
        {
            if (step.condition != null && IsMet(step.condition))
            {
                ReleaseAndSettle(runner);
                return;
            }

            Vector3 offset = Vector3.zero;
            while (runner.cornerIndex < runner.corners.Length)
            {
                offset = Vector3.ProjectOnPlane(runner.corners[runner.cornerIndex] - player.transform.position, Vector3.up);
                float reach = runner.cornerIndex == runner.corners.Length - 1 ? ArriveDistance : CornerDistance;
                if (offset.magnitude > reach)
                    break;
                runner.cornerIndex++;
            }

            if (runner.cornerIndex >= runner.corners.Length)
            {
                ReleaseAndSettle(runner);
                return;
            }

            if (elapsedMs > step.timeoutMs)
            {
                Finish("timeout", $"보행 시간 초과. 남은 지점 {runner.corners.Length - runner.cornerIndex}개");
                return;
            }

            Camera camera = Camera.main;
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = offset.normalized;
            AgentVirtualPad.Set(runner.controls[0], new Vector2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward)));
        }

        private static bool IsMet(string condition)
        {
            switch (condition)
            {
                case "dialogueActive":
                    return DialogueManager.Instance.IsDialogueActive;
                case "dialogueEnded":
                    return !DialogueManager.Instance.IsDialogueActive;
                case "ready":
                    return AgentPlayProbe.GetReadyBlockers().Count == 0;
                case "idle":
                    return CurrentStateName() == ActorStateId.Idle.ToString();
            }

            if (condition.StartsWith("state:"))
                return CurrentStateName() == condition.Substring(6);
            bool isVisible = condition.StartsWith("ui:");
            string name = condition.Substring(isVisible ? 3 : 5);
            bool found = UnityEngine.Object.FindObjectsByType<UI_Base>(FindObjectsSortMode.None)
                .Any(ui => ui.IsVisible && ui.GetType().Name == name);
            return isVisible == found;
        }

        private static string CurrentStateName() =>
            PartyManager.Instance.ActiveCharacter?.ActorController?.CurrentState?.StateId.ToString();

        /// <summary>해제 이벤트가 게임에 반영된 뒤 다음 단계로 간다.</summary>
        private static void ReleaseAndSettle(Runner runner)
        {
            AgentVirtualPad.ReleaseAllControls();
            runner.releaseFrame = Time.frameCount + MinimumHoldFrames;
        }

        private static void Advance(Runner runner)
        {
            runner.result.stepIndex++;
            runner.isStepBegun = false;
            runner.cornerIndex = 0;
            if (runner.result.stepIndex >= runner.steps.Count)
                Finish("done", null);
        }

        private static void Finish(string status, string failure)
        {
            Runner runner = s_runner;
            if (runner == null)
                return;
            s_runner = null;
            AgentVirtualPad.ReleaseAllControls();
            AgentVirtualPad.Release();

            runner.result.status = status;
            runner.result.failure = failure;
            runner.result.seconds = Math.Round(EditorApplication.timeSinceStartup - runner.startedAt, 1);
            runner.result.logs = JToken.FromObject(AgentLogTracker.Summarize(runner.logMark));
            if (EditorApplication.isPlaying)
            {
                runner.result.state = JToken.FromObject(UplayState.Snapshot(false));
                runner.result.endPosition = CurrentPosition();
                float[] start = runner.result.startPosition;
                float[] end = runner.result.endPosition;
                if (start != null && end != null)
                    runner.result.horizontalDistance = Mathf.Round(
                        Vector2.Distance(new Vector2(start[0], start[2]), new Vector2(end[0], end[2])) * 10f) / 10f;
            }

            SessionState.SetString(ResultKey, JsonConvert.SerializeObject(runner.result));
        }

        private static float[] CurrentPosition()
        {
            PlayerActor player = AgentPlayProbe.IsBooted ? PartyManager.Instance.ActiveCharacter : null;
            if (player == null)
                return null;
            Vector3 position = player.transform.position;
            return new[] { position.x, position.y, position.z };
        }
    }
}
