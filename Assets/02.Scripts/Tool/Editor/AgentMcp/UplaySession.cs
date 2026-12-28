using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Item;
using UPlayGround.Data.Party;
using UPlayGround.Data.UI;
using UPlayGround.Manager;
using UPlayGround.UI;
using UPlayGround.UI.Guide;

namespace UPlayGround.Tool.Editor.AgentMcp
{
    /// <summary>
    /// Boot → Title → 시작/불러오기 → 조작 가능까지를 Editor update에서 진행한다.
    /// 진행은 조회 횟수와 무관하며, 작업 정보는 SessionState에 둔다.
    /// 타이틀 화면 조작은 건너뛰고 타이틀이 확정 뒤 부르는 것과 같은 함수를 부른다.
    /// </summary>
    [InitializeOnLoad]
    public static class UplaySession
    {
        internal const string JobKey = "UPlayGround.AgentMcp.Session";
        internal const string DefaultCharacter = nameof(CharacterActorType.Cheongun);
        private const string PreviousStartSceneKey = "UPlayGround.AgentMcp.PreviousStartScene";
        private const string StartSceneOwnedKey = "UPlayGround.AgentMcp.StartSceneOwned";
        private const string MapConfigKey = "MapConfigDatabase";
        private const string SandboxRoot = UplayState.OutputRoot + "/saves";
        private const double TimeoutSeconds = 540;
        private const double EnterPlayTimeoutSeconds = 30;
        // 새 연결이나 리로드 뒤 첫 조회에 이어 MCP 서버는 도구 목록을 다시 받는다. 이 통신이 Play 진입으로 Editor가 멈추는
        // 구간과 겹치면 연결이 끊겨 시작 호출이 오류로 돌아온다. 두 번째 조회에 답했다면 그 통신은 끝난 것이다.
        private const int SettledPollCount = 2;
        // 조회하지 않고 시작만 요청한 호출자를 위한 상한.
        private const double SettleTimeoutSeconds = 8;

        public enum Phase
        {
            Entering,
            Boot,
            Title,
            Loading,
            Ready,
            Failed,
            Stopped
        }

        public sealed class Job
        {
            public string runId;
            public string kind;
            public Phase phase;
            public string character;
            public int slot = -1;
            public string expectedMapId;
            public string saveFolder;
            public double startedAt;
            public double deadline;
            public double readyAt;
            public int logMark;
            public string failure;
            public List<string> blockers = new();
            public int newErrors;
            public bool keepSandbox;
            public bool isExiting;
            // 0이면 아직 Play 진입을 요청하지 않았다. 컴파일을 기다리는 동안 도메인이 리로드돼도 이어서 진행한다.
            public double enterRequestedAt;
            public bool keepGuides;
            public int dismissedGuides;
        }

        private static MapConfigDatabaseSO s_mapConfig;
        private static bool s_isLoadingMapConfig;
        private static bool s_wasGuideOpen;
        private static readonly double s_loadedAt = EditorApplication.timeSinceStartup;
        private static int s_pollsBeforeEnter;

        static UplaySession()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        public static Job Current
        {
            get
            {
                string json = SessionState.GetString(JobKey, "");
                return string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<Job>(json);
            }
        }

        private static void Save(Job job) => SessionState.SetString(JobKey, JsonConvert.SerializeObject(job));

        private static bool IsRunning(Job job) =>
            job != null && job.phase is Phase.Entering or Phase.Boot or Phase.Title or Phase.Loading;

        // 표시가 남아 있어도 Play가 끝났으면 기다리지 않는다.
        private static bool IsExiting(Job job) =>
            job.phase == Phase.Stopped && job.isExiting && EditorApplication.isPlaying;

        /// <summary>다른 uplay 작업이 실행 중인지 확인한다.</summary>
        public static bool IsBusy => IsRunning(Current);

        /// <summary>
        /// 컴파일이 끝나기를 기다려야 하는지 확인한다.
        /// Play 중에 예약된 컴파일은 Play가 끝나야 시작하므로, Play 중에 기다리면 영원히 끝나지 않는다.
        /// </summary>
        internal static bool ShouldWaitForCompile(bool isCompiling, bool isPlaying) => isCompiling && !isPlaying;

        /// <summary>이 세션이 닫을 가이드 팝업이 떠 있는지 확인한다. 팝업은 게임을 일시정지하고 조작 입력을 막는다.</summary>
        internal static bool IsDismissingGuide
        {
            get
            {
                Job job = Current;
                return ShouldDismissGuides(job) && GuidePopupRuntime.IsOpen();
            }
        }

        internal static bool ShouldDismissGuides(Job job) =>
            job != null && job.phase == Phase.Ready && !job.keepGuides && EditorApplication.isPlaying;

        public static AgentResult Handle(JObject args)
        {
            string action = (string)args?["action"] ?? "status";
            switch (action)
            {
                case "start":
                    return Start((string)args?["character"] ?? DefaultCharacter, (bool?)args?["fresh"] ?? false, (bool?)args?["guides"] ?? false);
                case "load":
                    return Load((int?)args?["slot"] ?? -1, (bool?)args?["fresh"] ?? false, (bool?)args?["guides"] ?? false);
                case "status":
                    return Status();
                case "reload":
                    return UplayReload.Begin(Current, UplayReload.ParseFiles(args?["files"]));
                case "stop":
                    return Stop();
                case "verify":
                    return VerifyStartingGrants();
                default:
                    return AgentResult.Fail("UNKNOWN_ACTION", "지원하지 않는 action: " + action, "start, load, status, reload, stop, verify 중에서 고르세요.");
            }
        }

        private static AgentResult Start(string characterName, bool fresh, bool keepGuides)
        {
            if (!Enum.TryParse(characterName, out CharacterActorType character) || character == CharacterActorType.None)
                return AgentResult.Fail("BAD_CHARACTER", "알 수 없는 캐릭터: " + characterName,
                    "선택 가능: " + string.Join(", ", SelectableCharacters()));
            string[] selectable = SelectableCharacters();
            if (!selectable.Contains(characterName))
                return AgentResult.Fail("CHARACTER_NOT_SELECTABLE", "타이틀에서 고를 수 없는 캐릭터: " + characterName,
                    "선택 가능: " + string.Join(", ", selectable));

            return Begin(new Job { kind = "start", character = characterName, keepGuides = keepGuides }, fresh);
        }

        private static AgentResult Load(int slot, bool fresh, bool keepGuides)
        {
            string source = Path.Combine(Application.persistentDataPath, "saves", $"save_slot_{slot}.sav");
            if (slot < 0 || !File.Exists(source))
                return AgentResult.Fail("NO_SAVE_SLOT", "저장 슬롯 파일이 없습니다: " + slot, "slot 번호를 확인하세요.");
            return Begin(new Job { kind = "load", slot = slot, keepGuides = keepGuides }, fresh);
        }

        private static AgentResult Begin(Job job, bool fresh)
        {
            Job current = Current;
            if (IsRunning(current))
            {
                // Play 진입 중 연결이 끊기면 MCP 서버가 같은 명령을 다시 보낼 수 있어 같은 요청은 같은 작업으로 응답한다.
                if (IsSameRequest(current, job))
                    return AgentResult.Pending(Describe(current), "PENDING", "같은 요청이 진행 중입니다. status로 확인하세요.");
                return AgentResult.Fail("BUSY", "다른 세션 작업이 진행 중입니다.", "status로 기다리거나 stop 하세요.", Describe(current));
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                bool isSame = current != null && current.phase == Phase.Ready && IsSameRequest(current, job);
                var ledger = AgentLedger.Current;
                bool isClean = !ledger.usedCheats && !ledger.usedInjection && !ledger.usedAssist;
                if (isSame && isClean && !fresh && AgentPlayProbe.GetReadyBlockers().Count == 0)
                    return AgentResult.Ok(Describe(current), "REUSED", "같은 조건의 준비된 플레이를 재사용합니다. 위치·진행은 현재 상태 그대로입니다.");
                return AgentResult.Fail("PLAY_IN_USE", "이미 Play 중입니다. 사용자의 플레이일 수 있어 자동으로 끝내지 않습니다.",
                    "직접 시작했거나 넘겨받은(playKept) uplay 세션이면 stop 후 다시 호출하세요. 코드만 바꿨다면 reload로 적용하세요.");
            }

            if (!EditorApplication.isCompiling && EditorUtility.scriptCompilationFailed)
                return AgentResult.Fail("COMPILE_NOT_READY", "컴파일 오류가 있습니다.", "Console 컴파일 오류를 먼저 해결하세요.");
            string[] dirty = UplayState.DirtyScenes();
            if (dirty.Length > 0)
                return AgentResult.Fail("DIRTY_SCENES", "저장하지 않은 씬 변경이 있습니다. 자동 저장·폐기하지 않습니다.",
                    "사용자에게 저장 여부를 확인하세요.", dirty);

            if (FindBootScene() == null)
                return AgentResult.Fail("NO_BOOT_SCENE", "빌드 설정의 첫 씬이 Boot가 아닙니다.", "Build Settings를 확인하세요.");

            job.runId = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            job.phase = Phase.Entering;
            job.startedAt = EditorApplication.timeSinceStartup;
            job.deadline = job.startedAt + TimeoutSeconds;
            s_pollsBeforeEnter = 0;
            Save(job);

            // Unity는 Play에 들어가면서 에셋을 새로고침한다. 그때 스크립트 변경이 발견되면 컴파일이 Play 뒤로 밀려
            // 이전 코드로 실행되므로, 먼저 새로고침하고 컴파일이 끝난 다음 Tick에서 들어간다.
            AssetDatabase.Refresh();
            return AgentResult.Pending(Describe(job), "PENDING", "준비 중입니다. status로 확인하세요.");
        }

        private static bool IsSameRequest(Job a, Job b) =>
            a.kind == b.kind && a.character == b.character && a.slot == b.slot && a.keepGuides == b.keepGuides;

        private static SceneAsset FindBootScene()
        {
            EditorBuildSettingsScene boot = EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled);
            var scene = boot != null ? AssetDatabase.LoadAssetAtPath<SceneAsset>(boot.path) : null;
            return scene != null && scene.name == "Boot" ? scene : null;
        }

        private static void EnterPlay(Job job)
        {
            job.saveFolder = PrepareSandbox(job);
            job.enterRequestedAt = EditorApplication.timeSinceStartup;
            job.logMark = AgentLogTracker.Mark;
            job.blockers.Clear();
            Save(job);

            SessionState.SetString(SaveManager.EditorSaveFolderOverrideKey, job.saveFolder);
            // playModeStartScene은 Editor에 남는 설정이라 이전 값을 기억해 모든 종료 경로에서 되돌린다.
            SessionState.SetString(PreviousStartSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(StartSceneOwnedKey, true);
            EditorSceneManager.playModeStartScene = FindBootScene();
            s_mapConfig = null;
            EditorApplication.EnterPlaymode();
        }

        /// <summary>실행마다 빈 저장 폴더를 만들고, 불러오기는 실제 슬롯을 복사해 읽는다.</summary>
        private static string PrepareSandbox(Job job)
        {
            string folder = $"{SandboxRoot}/{job.runId}";
            Directory.CreateDirectory(folder);
            if (job.slot >= 0)
            {
                string real = Path.Combine(Application.persistentDataPath, "saves");
                foreach (string name in new[] { $"save_slot_{job.slot}.sav", $"thumb_slot_{job.slot}.png" })
                {
                    string source = Path.Combine(real, name);
                    if (File.Exists(source))
                        File.Copy(source, Path.Combine(folder, name));
                }
            }

            return Path.GetFullPath(folder);
        }

        internal static string[] SelectableCharacters()
        {
            return AssetDatabase.FindAssets("t:CharacterSelectDatabaseSO")
                .Select(guid => AssetDatabase.LoadAssetAtPath<CharacterSelectDatabaseSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(db => db != null)
                .SelectMany(db => db.entries)
                .Where(e => !e.locked && e.characterType != CharacterActorType.None)
                .Select(e => e.characterType.ToString())
                .Distinct()
                .ToArray();
        }

        private static AgentResult Status()
        {
            Job job = Current;
            if (job == null)
                return AgentResult.Ok(new { phase = "None", playing = EditorApplication.isPlaying }, "NO_SESSION");
            if (IsRunning(job))
            {
                if (job.enterRequestedAt <= 0)
                    s_pollsBeforeEnter++;
                return AgentResult.Pending(Describe(job), "PENDING");
            }

            if (IsExiting(job))
                return AgentResult.Pending(Describe(job), "STOPPING");
            if (job.phase == Phase.Failed)
                return AgentResult.Fail("SESSION_FAILED", job.failure, "uplay_state logs로 원인을 확인한 뒤 stop 하세요.", Describe(job));
            if (UplayReload.TryGetStatus(job, out AgentResult reload))
                return reload;
            return AgentResult.Ok(Describe(job), job.phase.ToString().ToUpperInvariant());
        }

        private static AgentResult Stop()
        {
            Job job = Current;
            if (job == null)
                return AgentResult.Fail("NOT_OWNED", "uplay가 시작한 세션이 없습니다. 사용자의 Play는 끝내지 않습니다.");
            if (IsExiting(job))
                return AgentResult.Pending(Describe(job), "STOPPING");
            if (job.phase == Phase.Stopped)
                return AgentResult.Ok(new { job.runId }, "ALREADY_STOPPED");
            // 실패 세션의 격리 저장은 원인 조사를 위해 남긴다.
            job.keepSandbox = job.phase == Phase.Failed;
            job.phase = Phase.Stopped;
            // 진입을 요청하기 전에 멈춘 작업이면 지금 Play는 다른 사람의 것이다.
            job.isExiting = EditorApplication.isPlaying && job.enterRequestedAt > 0;
            Save(job);
            if (!job.isExiting)
            {
                Cleanup();
                return AgentResult.Ok(Describe(job), "STOPPED");
            }

            EditorApplication.ExitPlaymode();
            return AgentResult.Pending(Describe(job), "STOPPING");
        }

        public static object Describe(Job job)
        {
            double end = job.readyAt > 0 ? job.readyAt : EditorApplication.timeSinceStartup;
            return new
            {
                job.runId,
                job.kind,
                phase = job.phase.ToString(),
                character = job.character,
                slot = job.slot >= 0 ? job.slot : (int?)null,
                mapId = job.expectedMapId,
                seconds = Math.Round(end - job.startedAt, 1),
                job.newErrors,
                blockers = job.blockers.Count > 0 ? job.blockers : null,
                playing = EditorApplication.isPlaying,
                compiling = EditorApplication.isCompiling,
                note = EditorApplication.isPlaying && EditorApplication.isCompiling
                    ? "스크립트가 import돼 컴파일이 Play 종료 뒤로 예약됐습니다. 기다릴 필요가 없습니다. 고친 코드는 Play를 끄지 말고 reload로 적용하세요."
                    : null,
                dismissedGuides = job.dismissedGuides > 0 ? job.dismissedGuides : (int?)null,
                saveMode = "sandbox",
                fidelity = AgentFidelity.Shared.ToString()
            };
        }

        private static void Tick()
        {
            Job job = Current;
            if (ShouldDismissGuides(job))
                DismissGuide(job);
            if (!IsRunning(job))
                return;

            try
            {
                if (EditorApplication.timeSinceStartup > job.deadline)
                {
                    Fail(job, $"시간 초과({job.phase}): {string.Join(", ", job.blockers)}");
                    return;
                }

                if (ShouldWaitForCompile(EditorApplication.isCompiling, EditorApplication.isPlaying))
                {
                    SetBlockers(job, new List<string> { "compiling" });
                    return;
                }

                if (!EditorApplication.isPlaying || job.enterRequestedAt <= 0)
                {
                    TickEntering(job);
                    return;
                }

                switch (job.phase)
                {
                    case Phase.Entering:
                        job.phase = Phase.Boot;
                        Save(job);
                        break;
                    case Phase.Boot:
                        TickBoot(job);
                        break;
                    case Phase.Title:
                        TickTitle(job);
                        break;
                    case Phase.Loading:
                        TickLoading(job);
                        break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Fail(job, exception.Message);
            }
        }

        private static void TickEntering(Job job)
        {
            if (job.enterRequestedAt <= 0)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    Fail(job, "준비하는 동안 다른 Play가 시작됐습니다.");
                else if (EditorUtility.scriptCompilationFailed)
                    Fail(job, "컴파일 오류가 있어 Play를 시작하지 않았습니다.");
                else if (!EditorApplication.isUpdating && IsConnectionSettled(job))
                    EnterPlay(job);
                return;
            }

            if (EditorApplication.timeSinceStartup > job.enterRequestedAt + EnterPlayTimeoutSeconds)
                Fail(job, "Play Mode에 진입하지 못했습니다.");
        }

        private static bool IsConnectionSettled(Job job) =>
            s_pollsBeforeEnter >= SettledPollCount
            || EditorApplication.timeSinceStartup >= Math.Max(job.startedAt, s_loadedAt) + SettleTimeoutSeconds;

        /// <summary>가이드 팝업을 뒤로 가기와 같은 경로로 닫는다. 닫힘 연출 중 반복 호출은 팝업이 무시한다.</summary>
        private static void DismissGuide(Job job)
        {
            bool isOpen = GuidePopupRuntime.IsOpen();
            if (isOpen && !s_wasGuideOpen)
            {
                job.dismissedGuides++;
                Save(job);
            }

            s_wasGuideOpen = isOpen;
            if (isOpen)
                GuidePopupRuntime.Close();
        }

        private static void TickBoot(Job job)
        {
            GameManager manager = AgentPlayProbe.FindGameManager();
            if (manager == null)
                return;
            if (manager.BootState == GameBootState.Failed)
            {
                Fail(job, "부팅 실패: " + manager.InitializationFailure);
                return;
            }

            if (manager.BootState != GameBootState.Ready)
            {
                SetBlockers(job, new List<string> { "boot:" + manager.BootState });
                return;
            }

            job.phase = Phase.Title;
            Save(job);
        }

        private static void TickTitle(Job job)
        {
            // BootLoader가 타이틀을 로드하기 전에 시작하면 그 로드가 목적지를 덮는다.
            var title = UnityEngine.Object.FindFirstObjectByType<UI_Scene_TitleMenu>();
            if (title == null || !title.IsVisible)
            {
                SetBlockers(job, new List<string> { "titleMenu" });
                return;
            }

            if (job.kind == "load")
            {
                // 저장 슬롯 메뉴의 불러오기와 같은 두 호출이다.
                UISvc.UI.HideAllUI();
                if (!UISvc.Save.LoadGameToScene(job.slot))
                {
                    Fail(job, "슬롯 불러오기 실패: " + job.slot);
                    return;
                }

                // 씬 전환이 거부돼도 true가 반환되므로 전환이 실제로 시작됐는지 확인한다.
                var scenes = UPlayGround.Manager.SceneManager.Instance;
                if (!scenes.IsLoading)
                {
                    Fail(job, $"슬롯 {job.slot}은 읽었지만 씬 전환이 시작되지 않았습니다: {scenes.LastLoadFailure}");
                    return;
                }
            }
            else
            {
                if (s_mapConfig == null)
                {
                    SetBlockers(job, new List<string> { "mapConfig" });
                    if (!s_isLoadingMapConfig)
                        LoadMapConfigAsync().Forget();
                    return;
                }

                var character = (CharacterActorType)Enum.Parse(typeof(CharacterActorType), job.character);
                NewGameStartResult result = NewGameStartFlow.TryStart(character, s_mapConfig);
                if (result != NewGameStartResult.Started)
                {
                    Fail(job, "새 게임 시작 실패: " + result);
                    return;
                }

                job.expectedMapId = s_mapConfig.DefaultStartMapId;
            }

            AgentLedger.Note(AgentFidelity.Shared, job.kind);
            job.phase = Phase.Loading;
            Save(job);
        }

        private static async UniTaskVoid LoadMapConfigAsync()
        {
            s_isLoadingMapConfig = true;
            try
            {
                // SceneContext·CheatManager와 같은 주소이며 타이틀 프리팹이 직렬화한 에셋과 같다.
                s_mapConfig = await AssetManager.Instance.TryLoadGlobalAsync<MapConfigDatabaseSO>(MapConfigKey, nameof(UplaySession));
            }
            finally
            {
                s_isLoadingMapConfig = false;
            }
        }

        private static void TickLoading(Job job)
        {
            var scenes = UPlayGround.Manager.SceneManager.Instance;
            if (scenes.LoadState == SceneLoadState.Failed)
            {
                Fail(job, "씬 로드 실패: " + scenes.LastLoadFailure);
                return;
            }

            List<string> blockers = AgentPlayProbe.GetReadyBlockers();
            // 전환이 시작되기 전의 타이틀 상태를 준비 완료로 오인하지 않는다.
            bool isAtDestination = !string.IsNullOrEmpty(scenes.CurrentMapID) && !scenes.IsLoading
                && (job.expectedMapId == null || scenes.CurrentMapID == job.expectedMapId);
            if (!isAtDestination)
                blockers.Add("destination:" + scenes.CurrentMapID);
            if (blockers.Count > 0)
            {
                SetBlockers(job, blockers);
                return;
            }

            job.expectedMapId = scenes.CurrentMapID;
            job.blockers.Clear();
            job.phase = Phase.Ready;
            job.readyAt = EditorApplication.timeSinceStartup;
            job.newErrors = AgentLogTracker.CountErrors(job.logMark);
            Save(job);
        }

        private static void SetBlockers(Job job, List<string> blockers)
        {
            if (job.blockers.SequenceEqual(blockers))
                return;
            job.blockers = blockers;
            Save(job);
        }

        private static void Fail(Job job, string reason)
        {
            job.phase = Phase.Failed;
            job.failure = reason;
            job.readyAt = EditorApplication.timeSinceStartup;
            job.newErrors = AgentLogTracker.CountErrors(job.logMark);
            job.keepSandbox = true;
            Save(job);
            // Play에 들어가지 못했으면 종료 이벤트가 없어 저장 위치 지정까지 여기서 지운다.
            if (EditorApplication.isPlaying)
                RestoreStartScene();
            else
                Cleanup();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
                RestoreStartScene();
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            Job job = Current;
            if (job == null)
                return;
            job.isExiting = false;
            if (IsRunning(job))
            {
                job.failure = "준비 중 Play가 종료됐습니다.";
                job.phase = Phase.Failed;
                job.readyAt = EditorApplication.timeSinceStartup;
                job.keepSandbox = true;
            }
            else if (job.phase == Phase.Ready)
            {
                job.phase = Phase.Stopped;
            }

            Save(job);
            Cleanup();
            if (job.phase == Phase.Stopped && !job.keepSandbox)
                DeleteSandbox(job);
        }

        private static void DeleteSandbox(Job job)
        {
            if (string.IsNullOrEmpty(job.saveFolder) || !Directory.Exists(job.saveFolder))
                return;
            // 기록이 손상돼도 격리 루트 밖은 지우지 않는다.
            string root = Path.GetFullPath(SandboxRoot) + Path.DirectorySeparatorChar;
            if (Path.GetFullPath(job.saveFolder).StartsWith(root, StringComparison.OrdinalIgnoreCase))
                Directory.Delete(job.saveFolder, true);
        }

        private static void Cleanup()
        {
            RestoreStartScene();
            SessionState.EraseString(SaveManager.EditorSaveFolderOverrideKey);
            s_mapConfig = null;
        }

        private static void RestoreStartScene()
        {
            if (!SessionState.GetBool(StartSceneOwnedKey, false))
                return;
            string previous = SessionState.GetString(PreviousStartSceneKey, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous)
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseBool(StartSceneOwnedKey);
            SessionState.EraseString(PreviousStartSceneKey);
        }

        /// <summary>시작 지급이 적용됐는지 데이터 원본과 대조한다.</summary>
        public static AgentResult VerifyStartingGrants()
        {
            Job job = Current;
            if (job == null || job.phase != Phase.Ready || job.kind != "start" || !AgentPlayProbe.IsBooted)
                return AgentResult.Fail("NOT_READY", "새 게임으로 준비된 세션이 필요합니다.", "start 후 status가 READY일 때 호출하세요.");

            var starting = AssetDatabase.FindAssets("t:StartingInventorySO")
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid)).ToArray();
            var inventories = starting.Select(path => new
            {
                path,
                items = AssetDatabase.LoadAssetAtPath<StartingInventorySO>(path).items
                    .Where(e => e.item != null)
                    .GroupBy(e => e.item.itemId)
                    .Select(g => new { id = g.Key, expected = g.Sum(e => e.count), actual = InventoryManager.Instance.GetItemCount(g.Key) })
                    .ToArray()
            }).ToArray();

            MapConfigDatabaseSO maps = s_mapConfig;
            var protagonist = PartyManager.Instance.StoryProtagonistType;
            var skills = (maps?.GetNewGameStartingSkillNodeIds(job.expectedMapId) ?? Array.Empty<string>())
                .Select(id => new { id, rank = PartyManager.Instance.GetSkillNodeRank(protagonist, id) })
                .ToArray();

            return AgentResult.Ok(new
            {
                protagonist = protagonist.ToString(),
                gold = InventoryManager.Instance.Gold,
                inventories,
                startingSkillNodes = skills
            });
        }
    }
}
