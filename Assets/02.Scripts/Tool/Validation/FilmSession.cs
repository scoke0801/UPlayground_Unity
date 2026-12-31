#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Combat;
using UPlayGround.Data.UI;
using UPlayGround.Data.Path;
using UPlayGround.Data.Save;
using UPlayGround.Components;
using UPlayGround.Combat;
using UPlayGround.Dialogue;
using UPlayGround.Gameplay.Encounter;
using UPlayGround.Gameplay.World.LivingWorld;
using UPlayGround.Manager;
using UPlayGround.Manager.World;
using UPlayGround.UI;
using Process = System.Diagnostics.Process;

namespace UPlayGround.Tool
{
    /// <summary>전용 실행 인자가 있는 개발 Player에서 새 게임을 시작하고 지정 프레임을 촬영한다.</summary>
    [DefaultExecutionOrder(32000)]
    public sealed class FilmSession : MonoBehaviour
    {
        [Serializable]
        private sealed class Plan
        {
            public string character;
            public string[] party;
            public int fps, width, height;
            public Shot[] shots;
        }

        [Serializable]
        private sealed class Shot
        {
            public string name;
            public string lead;
            public string[] skills;
            public string arenaFlag;
            public float[][] formation;
            public float distance;
            public int partyLevel;
            public bool flanks, requireSwap;
            public string[] party;
            public string section;
            public int frames, settle;
            public float clearRadius;
            public bool hideUI;
            public bool freeCamera, manual;
            public float[] from, to, look, endLook, teleport;
            public float fov = 55;
            public Cue[] inputs;
            public string action, subject, prerequisite, choice;
            public float orbit;
            public int startMinute, endMinute;
        }

        [Serializable]
        private sealed class Cue
        {
            public int start, frames;
            public float x, y, pan, tilt;
            public string button;
            [NonSerialized] public GamepadButton parsed;
        }

        private Plan _plan;
        private Shot _shot;
        private Camera _camera;
        private Gamepad _pad;
        private int _frame;
        private string _folder;
        private Process _encoder;
        private Texture2D _texture;
        private byte[] _pixels, _audioBytes;
        private FileStream _sound;
        private bool _recording;
        private int _channels;
        private string _filmEncoder;

#if UNITY_EDITOR
        // 격리 플레이에서 호출한다. 에디터의 게임 뷰 크기를 그대로 사용하고 종료 요청은 보내지 않는다.
        public static void RecordEditor(string path, string encoder)
        {
            if (!Application.isPlaying || FindFirstObjectByType<FilmSession>()) throw new InvalidOperationException("플레이 및 녹화 상태 확인 필요");
            new GameObject(nameof(FilmSession)).AddComponent<FilmSession>().RunEditor(path, encoder).Forget();
        }

        private async UniTask RunEditor(string path, string encoder)
        {
            _folder = Path.GetDirectoryName(Path.GetFullPath(path));
            var previous = Time.captureDeltaTime;
            var invincible = PlayerActor.IsTrainingInvincible;
            var mixers = Resources.FindObjectsOfTypeAll<UnityEngine.Audio.AudioMixer>();
            var levels = new System.Collections.Generic.Dictionary<UnityEngine.Audio.AudioMixer, float>();
            try
            {
                foreach (var mixer in mixers)
                    if (mixer.GetFloat("BGMVolume", out float level) && mixer.SetFloat("BGMVolume", -80f)) levels[mixer] = level;
                _filmEncoder = encoder;
                _plan = JsonConvert.DeserializeObject<Plan>(File.ReadAllText(path));
                _plan.width = Screen.width & ~1;
                _plan.height = Screen.height & ~1;
                foreach (var shot in _plan.shots)
                    if (shot.inputs != null)
                        foreach (var cue in shot.inputs)
                            if (!string.IsNullOrEmpty(cue.button)) cue.parsed = Enum.Parse<GamepadButton>(cue.button);
                _pad = InputSystem.AddDevice<Gamepad>();
                PlayerActor.IsTrainingInvincible = true;
                File.WriteAllText(Path.Combine(_folder,"screen.txt"), $"{_plan.width} {_plan.height} {levels.Count}");
                bool ok = await CaptureFilmSequence();
                File.WriteAllText(Path.Combine(_folder,"result.txt"), ok ? "OK" : "PARTIAL");
            }
            catch (Exception e) { File.WriteAllText(Path.Combine(_folder,"result.txt"), e.ToString()); }
            finally
            {
                Time.captureDeltaTime = previous;
                PlayerActor.IsTrainingInvincible = invincible;
                foreach (var pair in levels) if (pair.Key) pair.Key.SetFloat("BGMVolume", pair.Value);
                if (_pad != null) InputSystem.RemoveDevice(_pad);
                if (_texture) Destroy(_texture);
                Destroy(gameObject);
            }
        }
#endif

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-filmPlan");
            if (i < 0) return;
            if (i + 1 >= args.Length) { Application.Quit(2); return; }
            var host = new GameObject(nameof(FilmSession));
            DontDestroyOnLoad(host);
            host.AddComponent<FilmSession>().Run(args[i + 1]).Forget();
        }
#endif

        private async UniTask Run(string path)
        {
            int code = 1;
            try
            {
                Application.runInBackground = true;
                Debug.developerConsoleVisible = false;
                _folder = Path.GetDirectoryName(Path.GetFullPath(path));
                _plan = JsonConvert.DeserializeObject<Plan>(File.ReadAllText(path),
                    new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error });
                if (_plan.width != 2560 || _plan.height != 1440 ||
                    _plan.fps < 1 || _plan.fps > 120 || _plan.shots.Length == 0 ||
                    !Enum.TryParse(_plan.character, out CharacterActorType character) ||
                    !Enum.IsDefined(typeof(CharacterActorType), character))
                    throw new InvalidDataException("촬영 설정 또는 캐릭터 오류");
                foreach (Shot shot in _plan.shots)
                {
                    if (shot.frames <= 0 || shot.settle < 0 || (shot.from != null && shot.look == null))
                        throw new InvalidDataException(shot.name);
                    if (shot.manual && (!shot.freeCamera || shot.action != null || shot.to != null ||
                        shot.endLook != null || shot.orbit != 0))
                        throw new InvalidDataException("수동 카메라와 자동 연출 중복 " + shot.name);
                    if (shot.freeCamera && (shot.from == null || shot.teleport != null || shot.inputs != null ||
                        shot.action is not (null or "sky" or "roam")))
                        throw new InvalidDataException("자유 카메라에 액터 이동 또는 조작 불가 " + shot.name);
                    if (shot.inputs == null) continue;
                    foreach (Cue cue in shot.inputs)
                        if (!string.IsNullOrEmpty(cue.button))
                            cue.parsed = (GamepadButton)Enum.Parse(typeof(GamepadButton), cue.button);
                }

                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                _pad = InputSystem.AddDevice<Gamepad>();
                bool manual = Array.Exists(_plan.shots, s => s.manual);
                if (manual) InputSystem.onEvent += ReadFilmControls;
                foreach (var device in InputSystem.devices)
                    if (device != _pad && !(manual && device is Keyboard or Mouse)) InputSystem.DisableDevice(device);
                float deadline = Time.realtimeSinceStartup + 240;
                while (FindFirstObjectByType<UI_Scene_TitleMenu>() is not { IsVisible: true })
                {
                    if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("타이틀");
                    await UniTask.Delay(250, ignoreTimeScale: true);
                }
                var maps = await AssetManager.Instance.TryLoadGlobalAsync<MapConfigDatabaseSO>("MapConfigDatabase", nameof(FilmSession));
                var start = NewGameStartFlow.TryStart(character, maps);
                if (start != NewGameStartResult.Started) throw new InvalidOperationException(start.ToString());
                var scenes = UPlayGround.Manager.SceneManager.Instance;
                deadline = Time.realtimeSinceStartup + 300;
                while (scenes.CurrentMapID != maps.DefaultStartMapId || scenes.LoadState != SceneLoadState.Completed ||
                       PartyManager.Instance.ActiveCharacter?.ActorController?.Motor == null ||
                       PartyManager.Instance.HasPendingSceneRestore || !CameraManager.Instance.IsSceneCameraReady ||
                       FindFirstObjectByType<LoadingSceneController>() != null ||
                       Array.Exists(FindObjectsByType<RuntimePlacementLoader>(FindObjectsSortMode.None), x => !x.IsSpawnComplete))
                {
                    if (scenes.LoadState == SceneLoadState.Failed || Time.realtimeSinceStartup > deadline)
                        throw new InvalidOperationException("월드 진입 실패 " + scenes.LastLoadFailure);
                    await UniTask.Delay(250, ignoreTimeScale: true);
                }
                await UniTask.Delay(1500, ignoreTimeScale: true);
                new GameObject("FilmGuideSuppression").AddComponent<UPlayGround.UI.Guide.UIGuidePopupSuppression>();
                PlayerActor.IsTrainingInvincible = true;
                code = await CaptureFilmSequence() ? 0 : 3;
            }
            catch (Exception error) { Debug.LogException(error); }
            finally
            {
                InputSystem.onEvent -= ReadFilmControls;
                SetFilmObserver(null);
                if (_recording) AudioRenderer.Stop();
                _sound?.Dispose();
                _encoder?.Dispose();
                Application.Quit(code);
            }
        }

        private bool HasFilmDisplay() =>
#if UNITY_EDITOR
            (Screen.width & ~1) == _plan.width && (Screen.height & ~1) == _plan.height;
#else
            Application.isFocused &&
            Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen &&
            Screen.width == _plan.width && Screen.height == _plan.height &&
            Screen.currentResolution.width == _plan.width && Screen.currentResolution.height == _plan.height;
#endif

        private async UniTask CheckFilmDisplay()
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            int stable = 0;
            while (stable < 5)
            {
                await UniTask.DelayFrame(1);
                stable = HasFilmDisplay() ? stable + 1 : 0;
                if (Time.realtimeSinceStartup > deadline)
                    throw new InvalidOperationException($"독점 전체화면 진입 실패 {Screen.fullScreenMode} {Screen.width}x{Screen.height} 모니터={Screen.currentResolution} 포커스={Application.isFocused}");
            }
            Debug.Log($"[Film] {Screen.fullScreenMode} {Screen.width}x{Screen.height} 모니터={Screen.currentResolution}");
        }

        private async UniTask<bool> CaptureFilmSequence()
        {
            _texture = new Texture2D(_plan.width, _plan.height, TextureFormat.RGB24, false);
            _pixels = new byte[_plan.width * _plan.height * 3];
            _placements = FindObjectsByType<RuntimePlacementLoader>(FindObjectsSortMode.None);
            _environments = FindObjectsByType<EnvironmentController>(FindObjectsSortMode.None);
            _channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            if (AudioSettings.speakerMode != AudioSpeakerMode.Stereo && _channels != 1)
                throw new InvalidOperationException("스테레오 또는 모노 출력 필요");

            string parts = Directory.CreateDirectory(Path.Combine(_folder, "parts")).FullName;
            File.WriteAllText(Path.Combine(_folder, "audio.txt"), $"{AudioSettings.outputSampleRate} {_channels}");
            bool complete = true;
            Time.captureFramerate = _plan.fps;
            for (int i = 0; i < _plan.shots.Length; i++)
            {
                Shot shot = _plan.shots[i];
                if (shot.name == "_preroll")
                {
                    await UniTask.DelayFrame(shot.settle + shot.frames);
                    continue;
                }
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    string id = i.ToString("D3");
                    string work = Path.Combine(parts, $"{id}-try{attempt}");
                    Directory.CreateDirectory(work);
                    try
                    {
                        Debug.Log($"[Film] {shot.name} 시도={attempt}");
                        await PrepareFilmParty(shot);
                        await CheckFilmDisplay();
                        await RecordShot(shot, work, attempt);
                        // 영상과 음성이 모두 닫힌 장면만 후처리에서 참조한다.
                        Directory.Move(work, Path.Combine(parts, id));
                        break;
                    }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        File.WriteAllText(Path.Combine(work, "failure.txt"), error.ToString());
                        if (attempt == 2)
                        {
                            complete = false;
                            File.AppendAllText(Path.Combine(_folder, "failed.txt"), shot.name + Environment.NewLine);
                        }
                        else await UniTask.DelayFrame(_plan.fps);
                    }
                }
            }
            return complete;
        }

        private async UniTask PrepareFilmParty(Shot shot)
        {
            var party = PartyManager.Instance;
            var order = Array.ConvertAll(shot.party ?? _plan.party ?? new[] { shot.lead ?? _plan.character }, Enum.Parse<CharacterActorType>);
            // 기존 조작 캐릭터가 새 편성에 남으면 편성 순서만 바뀐다. 촬영 주역부터 확정한다.
            if (shot.lead != null && party.ActiveCharacterType != order[0])
            {
                party.EnsureCharacterUnlocked(order[0]);
                if (!await party.SetBattleOrderAsync(new[] { order[0] }) || party.ActiveCharacterType != order[0])
                    throw new InvalidOperationException("촬영 주역 전환 실패 " + shot.lead);
                await UniTask.DelayFrame(_plan.fps);
            }
            bool same = party.BattleOrder.Count == order.Length;
            for (int i = 0; same && i < order.Length; i++) same = party.BattleOrder[i] == order[i];
            if (!same)
            {
                foreach (var member in order) party.EnsureCharacterUnlocked(member);
                if (!await party.SetBattleOrderAsync(order)) throw new InvalidOperationException("촬영 편성 실패");
                await UniTask.DelayFrame(_plan.fps);
            }
            if (shot.action == "duel" && shot.partyLevel > 0)
            {
                foreach (var member in order)
                {
                    party.SetLevelForDebug(member, shot.partyLevel);
                    if (party.GetLevel(member) != shot.partyLevel) throw new InvalidOperationException("전투 레벨 준비 실패");
                }
                await UniTask.DelayFrame(2);
                party.HealAllParty(true);
            }
        }

        private async UniTask RecordShot(Shot shot, string work, int attempt)
        {
            _camera = Camera.main;
            if (!_camera) throw new InvalidOperationException("메인 카메라 없음");
            float originalFov = _camera.fieldOfView;
            var actor = PartyManager.Instance.ActiveCharacter;
            var scene = new FilmQhdSequence(this, shot, actor);
            Canvas[] hidden = Array.Empty<Canvas>();
            int w = _plan.width, h = _plan.height;
            try
            {
                _shot = shot;
                _frame = -shot.settle;
                if (shot.freeCamera) BeginFilmFreeCamera(shot);
                else if (shot.teleport != null) actor.PlaceAtPose(Point(shot.teleport), actor.transform.rotation);
                scene.Begin();
                if (shot.hideUI)
                {
                    hidden = Array.FindAll(FindObjectsByType<Canvas>(FindObjectsSortMode.None), c => c.enabled && c.isRootCanvas);
                    foreach (var canvas in hidden) canvas.enabled = false;
                }
                _encoder = Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _filmEncoder ?? Environment.GetEnvironmentVariable("UPLAY_FILM_FFMPEG") ?? "ffmpeg.exe",
                    WorkingDirectory = work, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true,
                    Arguments = $"-nostdin -loglevel error -n -f rawvideo -pixel_format rgb24 -video_size {w}x{h} -framerate {_plan.fps} -i pipe:0 -vf vflip -c:v libx264 -preset veryfast -crf 15 -pix_fmt yuv420p video.mp4"
                });
                _sound = new FileStream(Path.Combine(work, "mix.f32"), FileMode.CreateNew, FileAccess.Write);
                _recording = AudioRenderer.Start();
                if (!_recording) throw new InvalidOperationException("오디오 녹음 시작 실패");
                if (attempt > 1 && shot.action == "roam") _frame -= 3 * _plan.fps;
                for (; _frame < shot.frames; _frame++)
                {
                    if (shot.action != "duel") QueueInput();
                    scene.Tick(_frame);
                    await UniTask.WaitForEndOfFrame(this);
                    WriteAudio(_frame >= 0);
                    if (_frame < 0) continue;
                    if (!HasFilmDisplay() || !_camera)
                        throw new InvalidOperationException($"촬영 중 화면 변경 {shot.name} {_frame} {Screen.fullScreenMode} {Screen.width}x{Screen.height}");
                    _texture.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                    _texture.GetRawTextureData<byte>().CopyTo(_pixels);
                    _encoder.StandardInput.BaseStream.Write(_pixels, 0, _pixels.Length);
                    if (scene.DuelEnded)
                    {
                        File.WriteAllText(Path.Combine(work, "frames.txt"), (_frame + 1).ToString());
                        break;
                    }
                }
                // 정면 컷은 보스의 첫 공격 전에 닫고, 녹화 밖에서 연출의 정상 종료까지 검사한다.
                for (int i = 0; scene.WaitingForIntro && i < 2 * _plan.fps; i++)
                {
                    await UniTask.WaitForEndOfFrame(this);
                    WriteAudio(false);
                    scene.Tick(_frame + i);
                }
                scene.Finish();
            }
            finally
            {
                _shot = null;
                _subject = null;
                InputSystem.QueueStateEvent(_pad, new GamepadState());
                SetFilmObserver(null);
                if (_camera) _camera.fieldOfView = originalFov;
                foreach (var canvas in hidden) if (canvas) canvas.enabled = true;
                try { scene.Cleanup(); }
                finally
                {
                    if (_recording) AudioRenderer.Stop();
                    _recording = false;
                    _sound?.Dispose();
                    _sound = null;
                    using var encoder = _encoder;
                    _encoder = null;
                    if (encoder != null)
                    {
                        encoder.StandardInput.Close();
                        if (!encoder.WaitForExit(60000))
                        {
                            encoder.Kill();
                            throw new IOException("FFmpeg 응답 시간 초과");
                        }
                        if (encoder.ExitCode != 0) throw new IOException("FFmpeg 인코딩 실패");
                    }
                }
            }
            await UniTask.DelayFrame(2);
        }

        // 장면이 끝나면 관측한 게임 상태로 성공을 판정한다. 시간 경과만으로 통과시키지 않는다.
        private sealed class FilmQhdSequence : IMonsterFatalDamagePolicy
        {
            private readonly Shot _s;
            private readonly PlayerActor _player;
            private readonly FilmSession _owner;
            private MonsterActor _target;
            private MonsterActor[] _flanks;
            private DungeonBossEncounter _arena;
            private Pose _returnPose;
            private bool _resumeEncounter;
            private MonsterActor[] _wave;
            private float[] _health;
            private int _nextWave = -1, _peakHits;
            private ActorRagdoll _body;
            private MonsterIntroPlayer _intro;
            private UI_Scene_GuildQuestBoard _board;
            private UIKeyType _key;
            private Vector3 _start, _direction;
            private int _choice = -1, _opened = -1, _lastPress = -100, _joins;
            private bool _seen, _done, _engaged;
            private int _ending = -1;
            public bool DuelEnded => _ending >= 0 && _owner._frame >= _ending;
            private bool _priorUnlock;
            private int _usedSkills;
            private int _callFrame = -1;
            private IDisposable _targetLease;
            private System.Collections.Generic.List<GameObject> _hiddenMonsters;
            private EnvironmentController _sky;
            private float _dayStart;
            private bool _flash;
            private CharacterActorType _initial;
            private readonly System.Collections.Generic.HashSet<CharacterActorType> _casters = new();

            public FilmQhdSequence(FilmSession owner, Shot shot, PlayerActor player)
            {
                _owner = owner;
                _s = shot;
                _player = player;
                _initial = PartyManager.Instance.ActiveCharacterType;
            }

            private GameSaveData _priorQuest;
            private float _priorMinutes;
            public void Begin()
            {
                var shot = _s;
                if (shot.action == "demo")
                {
                    var party = PartyManager.Instance;
                    _priorUnlock = party.IsPracticeUnlockAll;
                    party.SetFilmSkills(_initial, shot.skills);
                    party.SetPracticeUnlockAll(true);
                    BeginArena();
                }
                if (shot.action == "duel")
                {
                    PlayerActor.IsTrainingInvincible = false;
                    if (!string.IsNullOrEmpty(shot.arenaFlag)) BeginArenaDuel();
                }
                if (shot.action == "intro")
                {
                    // 재시도 대기 중에는 보스가 연출을 먼저 소비하지 않도록 촬영 직전에 재무장한다.
                    _target = Nearby<MonsterActor>();
                    if (_target) _target.ResetFilmEncounter();
                }
                if (shot.action == "sky")
                {
                    foreach (var controller in FindObjectsByType<EnvironmentController>(FindObjectsSortMode.None))
                        if (controller.IsReady && controller.isActiveAndEnabled) { _sky = controller; break; }
                    if (!_sky) Fail("활성 환경 제어기 없음");
                    _priorMinutes = GameTimeManager.Instance.TotalGameMinutes;
                    _dayStart = GameTimeManager.Instance.CurrentDay * 1440f;
                    if (shot.startMinute < GameTimeManager.Instance.MinuteOfDay) _dayStart += 1440;
                }
                if (shot.action == "menu")
                {
                    _key = Enum.Parse<UIKeyType>(shot.subject);
                    if (!UIManager.Instance.ShowUI(_key)) Fail("메뉴 열기 실패");
                }
                if (shot.action == "guild")
                {
                    // 메인 보고를 마친 상태만 격리 세션에 준비한다. 실제 게시 의뢰는 접수원 대화를 거친다.
                    _priorQuest = new GameSaveData();
                    QuestManager.Instance.ExportSaveData(_priorQuest);
                    var save = new GameSaveData();
                    var quests = QuestManager.Instance;
                    quests.ExportSaveData(save);
                    if (!save.quest.completedQuestIds.Contains(shot.prerequisite))
                        save.quest.completedQuestIds.Add(shot.prerequisite);
                    quests.ImportSaveData(save);
                    DialogueManager.Instance.OnChoicePresented += Choices;
                }
            }

            private void Choices(System.Collections.Generic.List<ChoiceData> choices)
            {
                _choice = choices.FindIndex(x => x.nextNodeId == _s.choice);
            }

            private void Fail(string reason) => throw new InvalidOperationException(_s.name + " " + reason);

            private T Nearby<T>() where T : GameActor
            {
                T best = null;
                float range = 95f * 95f;
                foreach (var actor in FindObjectsByType<T>(FindObjectsSortMode.None))
                {
                    if (actor.ActorId != _s.subject) continue;
                    Vector3 origin = _s.freeCamera ? _owner.transform.position : _player.transform.position;
                    float d = (actor.transform.position - origin).sqrMagnitude;
                    if (d >= range) continue;
                    best = actor;
                    range = d;
                }
                return best;
            }

            public bool WaitingForIntro => _s.action == "intro" && _s.from != null && _seen && !_done;

            public void Tick(int frame)
            {
                if (frame == -Math.Min(30, _s.settle) && (_s.action == "duel" ||
                    ((_s.action is "auto" or "link") && _s.clearRadius > 0f)))
                {
                    // 직전 조우 지역에 남은 동료만 준비 구간에 합류시킨 뒤 평소 대형으로 이동시킨다.
                    var leader = _player.transform;
                    int slot = 0;
                    foreach (var ally in FindObjectsByType<CompanionActor>(FindObjectsSortMode.None))
                        if ((ally.transform.position - leader.position).sqrMagnitude > Mathf.Max(16f, _s.clearRadius * _s.clearRadius))
                        {
                            var offset = Quaternion.AngleAxis(120f * slot++, Vector3.up) * leader.forward * 2f;
                            ally.TakePlace(new Pose(leader.position + offset, leader.rotation));
                        }
                }
                // 근접 배치를 기다렸다가 촬영 상대를 만들기 전에 주변을 비운다.
                if (_s.clearRadius > 0 && (frame == -Math.Min(30, _s.settle) || frame == 0))
                    CheckSurroundings(true);
                switch (_s.action)
                {
                    case "portrait":
                        _owner._subject = _player.transform;
                        _done = _player.CharacterType == _initial;
                        break;
                    case null: _done = true; break;
                    case "hud":
                        if (frame >= 0 && (!UIManager.Instance.IsUIActive(UIKeyType.HudPlayerInfo.ToKey()) ||
                                           !UIManager.Instance.IsUIActive(UIKeyType.HudSkill.ToKey()))) Fail("HUD 미표시");
                        _done = true;
                        break;
                    case "menu":
                        if (frame >= 0 && !UIManager.Instance.IsUIActive(_key.ToKey())) Fail("메뉴 미표시");
                        _done = true;
                        break;
                    case "guild": Guild(frame); break;
                    case "sky": FilmSky(frame); break;
                    case "roam":
                        if (!_target && frame % 10 == 0)
                        {
                            _target = Nearby<MonsterActor>();
                            if (_target)
                            {
                                _owner._subject = _target.transform;
                                _targetLease?.Dispose();
                                _targetLease = _target.TryGetComponent<Simulation.ActorSimulationParticipant>(out var sim)
                                    ? sim.AcquireActiveLease(this, "자유 카메라 촬영") : null;
                            }
                        }
                        if (frame < 0) break;
                        if (!_target) Fail("배치 몬스터 없음");
                        if (frame == 0) _start = _target.transform.position;
                        _done |= Vector3.ProjectOnPlane(_target.transform.position - _start, Vector3.up).sqrMagnitude > .16f;
                        break;
                    case "intro":
                        if (!_target && frame % 5 == 0) _target = Nearby<MonsterActor>();
                        if (!_target) break;
                        if (_s.from != null) _owner._subject = _target.transform;
                        if (!_seen)
                        {
                            if (!_engaged && frame >= 0 && _target.Detection != null)
                            {
                                _engaged = true;
                                _target.Detection.AcquireTarget(_player.transform);
                            }
                            if (_target.TryGetComponent(out _intro) && _intro.isActiveAndEnabled)
                            {
                                if (frame < 0) Fail("녹화 전 인트로 진입");
                                _intro.FilmFrontView = _s.from != null;
                                _intro.FilmFrameSeconds = 1f / _owner._plan.fps;
                                _seen = true;
                            }
                        }
                        else if (!_intro && !_done)
                        {
                            // 실시간으로 진행하는 연출의 종료 시각은 녹화 프레임 수와 다를 수 있다.
                            if (!_intro.ReachedEnd) Fail("인트로 조기 중단");
                            _done = true;
                        }
                        break;
                    case "duel":
                        if (_ending >= 0) break;
                        if (!_target && frame % 5 == 0) _target = Nearby<MonsterActor>();
                        if (_target && !_engaged && _target.Detection != null)
                        {
                            if (PartyManager.Instance.BattleOrder.Count != _s.party.Length ||
                                FindObjectsByType<CompanionActor>(FindObjectsSortMode.None).Length < _s.party.Length - 1)
                                Fail("보스전 편성 누락");
                            _target.OnDied += EndDuel;
                            _target.Detection.AcquireEncounterTarget(_player.transform);
                            _engaged = true;
                        }
                        if (frame > 5 * _owner._plan.fps && !_engaged) Fail("보스가 전장에 없음");
                        if (frame >= 0 && _target && !_target.IsAlive()) EndDuel(_target);
                        if (frame >= 0 && !_player.IsAlive()) EndDuel(null);
                        if (frame >= 0 && _target && _ending < 0 && Time.timeScale > 0f)
                            Fight(frame);
                        break;
                    case "demo":
                        if (frame >= -Math.Min(8, _s.settle)) FilmArena(frame);
                        break;
                    case "link":
                    case "auto": case "ultimate": case "ragdoll": case "motion":
                        if (frame >= -Math.Min(8, _s.settle)) Combat(frame);
                        break;
                    default: Fail("지원하지 않는 장면"); break;
                }
            }

            private void FilmSky(int frame)
            {
                float t = Mathf.Clamp01(frame / (float)(_s.frames - 1));
                float minute = Mathf.Lerp(_s.startMinute, _s.endMinute, t);
                GameTimeManager.Instance.SetTotalGameMinutes(_dayStart + minute);
                bool storm = _s.subject == "storm";
                bool snow = _s.subject == "snow";
                float front = storm ? Mathf.SmoothStep(0, 1, t * 2.5f) : 0;
                float rain = storm ? Mathf.SmoothStep(0, 1, (t - .24f) * 4) : 0;
                _sky.SetWeatherPreview(new EnvironmentSchedule.Sample
                {
                    PresetId = _s.subject, PhaseMinute = Mathf.Repeat(minute, 1440),
                    Cloud = snow ? .65f : Mathf.Lerp(.18f, 1, front), RainCloud = front,
                    Wind = new Vector2(.45f + .45f * front, .12f),
                    Rain = rain, Wetness = rain, Storm = rain, Snow = snow ? 1 : 0
                });
                if (frame < 0) return;
                if (storm && (frame == _s.frames / 2 || frame == _s.frames * 3 / 4))
                {
                    var camera = _owner._camera.transform;
                    var direction = camera.forward + camera.right * (t < .7f ? -.32f : .38f);
                    if (!_sky.FilmSkyLightning(camera.position, direction)) Fail("번개 연출 요청 실패");
                }
                if (storm && frame >= _s.frames / 2 && _sky.LightningIntensity > .001f) _flash = true;
                _done = _sky.IsReady && (storm ? _flash && _sky.Current.Rain > 0 && _sky.RainCloudIntensity > 0 :
                    snow ? _sky.Current.Snow > 0 : _s.subject == "day");
            }

            private void Guild(int frame)
            {
                if (frame < 0 || _done) return;
                if (frame == 0)
                {
                    var npc = Nearby<NpcActor>();
                    if (!npc || !npc.CanInteract() || Vector3.Distance(npc.transform.position, _player.transform.position) > 6)
                        Fail("접수원 상호작용 불가");
                    _player.FaceTargetHorizontally(npc.transform.position);
                    npc.Interact(_player);
                }
                if (!_board && frame % 6 == 0) _board = FindFirstObjectByType<UI_Scene_GuildQuestBoard>();
                if (_board && _board.IsVisible)
                {
                    if (_opened < 0) _opened = frame;
                    if (frame - _opened >= 3 * _owner._plan.fps)
                        _done = _board.FilmAcceptSelected();
                }
                else if (frame > 0 && frame % _owner._plan.fps == 0)
                {
                    var dialogue = DialogueManager.Instance;
                    if (_choice >= 0)
                    {
                        int index = _choice;
                        _choice = -1;
                        dialogue.SelectChoice(index);
                    }
                    else
                    {
                        dialogue.CompleteTyping();
                        dialogue.Advance();
                    }
                }
            }

            // 자동전투와 연계 촬영에 생성한 상대만 다음 타격까지 살아 있게 한다.
            public MonsterFatalDamageResolution ResolveFatalDamage(MonsterActor victim, in HitRequest request,
                float requestedDamage, out float appliedDamage)
            {
                appliedDamage = Mathf.Max(0f, victim.CurrentHealth - 1f);
                return MonsterFatalDamageResolution.Prevented;
            }

            private void Fight(int frame)
            {
                var state = new GamepadState();
                var delta = _target.transform.position - _player.transform.position;
                delta.y = 0f;
                var direction = Vector3.ProjectOnPlane(_owner._camera.transform.forward, Vector3.up).normalized;
                float angle = Vector3.SignedAngle(direction, delta, Vector3.up) * Mathf.Deg2Rad;
                bool locked = CameraManager.Instance.GetLockOnTarget() != null;
                int beat = frame % 149;
                if (!locked && frame % 20 == 3) state = state.WithButton(GamepadButton.RightStick);
                if (!locked) state.rightStick.x = Mathf.Clamp(angle, -.65f, .65f);
                if (_target.BreakGauge && _target.BreakGauge.IsExposed)
                {
                    if (_target.BreakGauge.CanCallCompanion && frame % 8 == 2)
                        state = state.WithButton(GamepadButton.RightShoulder);
                    else if (!_target.BreakGauge.CanCallCompanion && frame % 12 == 1) state.rightTrigger = 1;
                }
                else if (_s.distance > 0)
                {
                    // 원거리 전투에서는 동료가 전열을 잡을 공간을 남기고, 접근하면 옆으로 빠진다.
                    float gap = delta.magnitude;
                    float side = (frame / 145) % 2 == 0 ? 1 : -1;
                    if (gap < 4.2f)
                    {
                        state.leftStick = new Vector2(.75f * side, -.65f);
                        if (frame % 28 < 4) state = state.WithButton(GamepadButton.East);
                    }
                    else if (gap > _s.distance + 2f)
                        state.leftStick = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    else if (beat >= 124)
                        state.leftStick = new Vector2(side * .65f, gap < _s.distance ? -.42f : .2f);
                    else if (beat < 16 && frame > 149)
                    {
                        state.leftTrigger = 1;
                        if (beat >= 4 && beat < 10)
                            state = state.WithButton((frame / 149) % 2 == 0 ? GamepadButton.West : GamepadButton.North);
                    }
                    else if (beat % 22 < 7) state = state.WithButton(GamepadButton.West);
                }
                else if (delta.magnitude > 2.35f)
                    state.leftStick = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                else if (beat >= 108 && beat < 125)
                {
                    state.leftStick = new Vector2((frame / 149) % 2 == 0 ? .9f : -.9f, -.3f);
                    if (beat < 112) state = state.WithButton(GamepadButton.East);
                }
                else if (beat < 108 && beat % 19 < 5)
                    state = state.WithButton(beat >= 76 ? GamepadButton.North : GamepadButton.West);
                InputSystem.QueueStateEvent(_owner._pad, state);
            }

            private void EndDuel(MonsterActor defeated)
            {
                if (_ending >= 0) return;
                _ending = Math.Max(0, _owner._frame) + 3 * _owner._plan.fps;
                InputSystem.QueueStateEvent(_owner._pad, new GamepadState());
                _done = true;
                Debug.Log($"[Film] 전투 종료 보스 처치={defeated != null} 프레임={_owner._frame}");
            }

            private void BeginArenaDuel()
            {
                if (_s.formation?.Length != 1 || _s.partyLevel <= 0) Fail("보스 한 명과 전투 레벨 필요");
                BeginArena();
                SpawnWave();
                _target = _wave[0];
                _target.ApplyRuntimeLevel(_s.partyLevel);
                _target.SetHealth(_target.MaxHealth);
            }

            private void BeginArena()
            {
                foreach (var encounter in FindObjectsByType<DungeonBossEncounter>(FindObjectsSortMode.None))
                {
                    if (encounter.DefeatedFlag != _s.arenaFlag) continue;
                    if (_arena) Fail("촬영 전장 중복");
                    _arena = encounter;
                }
                if (!_arena || _s.formation == null || _s.formation.Length == 0) Fail("촬영 전장 또는 대형 없음");
                if (_arena.CurrentActor) Fail("진행 중인 보스 조우");
                var center = ArenaGround(_arena.transform.position);
                _returnPose = new Pose(_player.transform.position, _player.transform.rotation);
                _resumeEncounter = _arena.enabled;
                _arena.enabled = false;
                _player.PlaceAtPose(center, _returnPose.rotation);
                _wave = new MonsterActor[_s.formation.Length];
                _health = new float[_wave.Length];
            }

            private Vector3 ArenaGround(Vector3 point)
            {
                if (!NavMesh.SamplePosition(point, out var hit, 2f, NavMesh.AllAreas))
                    Fail("전장 바닥을 찾지 못함 " + point);
                return hit.position + Vector3.up * .08f;
            }

            private void SpawnWave()
            {
                var origin = _player.transform.position;
                var forward = Vector3.ProjectOnPlane(_owner._camera.transform.forward, Vector3.up).normalized;
                var right = Vector3.Cross(Vector3.up, forward);
                _player.PlaceAtPose(origin, Quaternion.LookRotation(forward));
                for (int i = 0; i < _wave.Length; i++)
                {
                    var offset = _s.formation[i];
                    var point = ArenaGround(origin + right * offset[0] + forward * offset[1]);
                    var facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(origin - point, Vector3.up));
                    var foe = ActorSpawnManager.Instance.SpawnActor(_s.subject, point, facing, null, null) as MonsterActor;
                    if (!foe) Fail("몬스터 생성 실패 " + _s.subject);
                    _wave[i] = foe;
                    // 처치 보상과 월드 기록만 막고 전투 판단, 피격, 사망은 필드 규칙을 따른다.
                    foe.IsTrainingOpponent = true;
                    // 보스는 레벨과 편성을 확인한 뒤 교전을 시작한다.
                    if (_s.action != "duel") foe.Detection?.AcquireEncounterTarget(_player.transform);
                    _health[i] = foe.CurrentHealth;
                }
            }

            private void FilmArena(int frame)
            {
                if (frame == -Math.Min(8, _s.settle)) SpawnWave();
                if (frame < 0) return;
                if (Mathf.Abs(_player.transform.position.y - _arena.transform.position.y) > 8f)
                    Fail("촬영 전장 이탈");
                int alive = 0, hits = 0;
                for (int i = 0; i < _wave.Length; i++)
                {
                    var foe = _wave[i];
                    if (!foe) continue;
                    if (foe.IsAlive()) alive++;
                    if (foe.CurrentHealth < _health[i]) hits++;
                    _health[i] = foe.CurrentHealth;
                }
                _peakHits = Math.Max(_peakHits, hits);
                if (alive == 0 && frame + 2 * _owner._plan.fps < _s.frames)
                {
                    if (_nextWave < 0) _nextWave = frame + _owner._plan.fps;
                    if (frame == _nextWave)
                    {
                        ClearWave();
                        SpawnWave();
                        _nextWave = -1;
                    }
                }
                int count = _s.skills?.Length ?? 0;
                for (int i = 0; i < count; i++)
                    if (_player.Abilities.GetPlayerCooldownRemaining(PlayerSkillLayout.At(i)) > 0)
                        _usedSkills |= 1 << i;
                _done = count == 0 ? _peakHits > 0 : _usedSkills == (1 << count) - 1;
            }

            private void ClearWave()
            {
                if (_wave == null) return;
                foreach (var foe in _wave)
                    if (foe)
                    {
                        foe.gameObject.SetActive(false);
                        Destroy(foe.gameObject);
                    }
            }

            private void Combat(int f)
            {
                var party = PartyManager.Instance;
                bool close = _s.action == "ragdoll" || _s.action == "motion";
                if (f == -Math.Min(8, _s.settle))
                {
                    _start = _player.transform.position;
                    _direction = Vector3.ProjectOnPlane(_owner._camera.transform.forward, Vector3.up).normalized;
                    _player.PlaceAtPose(_start, Quaternion.LookRotation(_direction));
                    float distance = _s.distance > 0 ? _s.distance : close ? 1.6f : 4f;
                    _target = ActorSpawnManager.Instance.SpawnActor(_s.subject,
                        _start + _direction * distance, Quaternion.LookRotation(-_direction), null, null) as MonsterActor;
                    if (!_target) Fail("전투 상대 생성 실패");
                    _target.IsTrainingOpponent = true;
                    if (_s.flanks)
                    {
                        _flanks = new MonsterActor[2];
                        var right = Vector3.Cross(Vector3.up, _direction);
                        for (int i = 0; i < _flanks.Length; i++)
                        {
                            var pos = _start + _direction * distance + right * (i == 0 ? -3.5f : 3.5f);
                            var foe = ActorSpawnManager.Instance.SpawnActor(_s.subject, pos,
                                Quaternion.LookRotation(_start - pos), null, null) as MonsterActor;
                            if (!foe) Fail("좌우 전투 상대 생성 실패");
                            _flanks[i] = foe;
                            foe.IsTrainingOpponent = true;
                            if (_s.action == "auto") foe.Detection?.AcquireEncounterTarget(_player.transform);
                        }
                    }
                    if (!close) _targetLease = _target.OverrideFatalDamagePolicy(this);
                    _body = _target.GetComponentInChildren<ActorRagdoll>();
                    if (_s.action == "ragdoll") _target.SetHealth(1);
                    if (_s.action == "ultimate")
                        foreach (var type in party.BattleOrder)
                            _player.AddSkillGaugeForCharacter(type, _player.GetMaxSkillGaugeForCharacter(type));
                }
                if (close)
                {
                    if (!_body) return;
                    if (f < 24 && _target.IsAlive()) _target.PlaceAtPose(_start + _direction * 1.45f, Quaternion.LookRotation(-_direction));
                    if (f == 12 || (f == 54 && _target.IsAlive())) _player.FilmHeavyPress(true);
                    if (f == 15 || f == 58) _player.FilmHeavyPress(false);
                    _done |= _s.action == "ragdoll" ? _body.Mode == RagdollMode.Dead : _body.Mode == RagdollMode.Impact;
                    return;
                }
                // 동료가 교전 대상으로 선택할 수 있도록 준비 구간에 골렘의 위협 대상을 지정한다.
                if ((_s.action is "auto" or "link") && f == -1 && _target && _target.Detection != null)
                    _target.Detection.AcquireEncounterTarget(_player.transform);
                if (_s.action == "link" && _target && _target.BreakGauge)
                {
                    var gauge = _target.BreakGauge;
                    if (f == -2 && !gauge.TryPrepareInterruptWindow(.05f)) Fail("협공 준비 실패");
                    if (f >= 0 && _callFrame < 0 && gauge.HasLink &&
                        party.TryGetBreakLink(out var enemy, out _) && enemy == _target)
                        _callFrame = f + 3;
                    if (_callFrame >= 0)
                    {
                        int elapsed = f - _callFrame;
                        if (elapsed == 0) _owner.PressFilmButton(GamepadButton.RightShoulder);
                        if (elapsed == 18 || elapsed == 27) _owner.PressFilmButton(GamepadButton.RightTrigger);
                        _seen |= elapsed > 0 && gauge.LinkPaused;
                        _done |= _seen && _player.PlayerController?.CurrentState?.StateId == UPlayGround.State.ActorStateId.SpecialBreakAttack;
                    }
                }
                if (_target && _target.CurrentHealth > 0 && _target.CurrentHealth < _target.MaxHealth)
                {
                    _target.SetHealth(_target.MaxHealth);
                    if (f >= 0 && _s.action == "auto") _seen = true;
                }
                if (_s.action == "auto" && _seen && party.BattleOrder.Count > 1)
                    _done |= !_s.requireSwap || party.ActiveCharacterType != _initial;
                if (_s.action != "ultimate") return;
                if (!_target || !_target.IsAlive()) Fail("궁극기 연계 대상 소실");
                if (f == 20 && !_player.RequestPartyUltimate()) Fail("궁극기 시작 거절");
                if (_player.UltimateWindowRemaining > 0 && _player.UltimateWindowRemaining < .6f && f - _lastPress > 22)
                {
                    _player.FilmUltimatePress();
                    _lastPress = f;
                    _joins++;
                }
                if (_player.UltimateChainActive) _casters.Add(party.ActiveCharacterType);
                _seen |= party.ActiveCharacterType != _initial;
                _done = _seen && _casters.Count == party.BattleOrder.Count && _joins >= party.BattleOrder.Count - 1
                    && !_player.UltimateChainActive && party.ActiveCharacterType == _initial;
            }

            public void Cleanup()
            {
                if (_flanks != null)
                    foreach (var foe in _flanks)
                        if (foe)
                        {
                            foe.gameObject.SetActive(false);
                            Destroy(foe.gameObject);
                        }
                if (_s.action == "duel")
                {
                    if (_target) _target.OnDied -= EndDuel;
                    PlayerActor.IsTrainingInvincible = true;
                }
                if (_s.action == "demo" || _arena)
                {
                    try
                    {
                        ClearWave();
                        if (_wave != null && _player) _player.PlaceAtPose(_returnPose.position, _returnPose.rotation);
                    }
                    finally
                    {
                        if (_arena && _resumeEncounter) _arena.enabled = true;
                        if (_s.action == "demo")
                        {
                            PartyManager.Instance.SetFilmSkills(_initial, null);
                            PartyManager.Instance.SetPracticeUnlockAll(_priorUnlock);
                        }
                    }
                }
                _targetLease?.Dispose();
                _targetLease = null;
                if (_hiddenMonsters != null)
                {
                    foreach (var obj in _hiddenMonsters)
                        if (obj) obj.SetActive(true);
                    _hiddenMonsters.Clear();
                }
                if (_sky)
                {
                    _sky.ClearWeatherPreview();
                    GameTimeManager.Instance.SetTotalGameMinutes(_priorMinutes);
                }
                if (_s.action == "guild")
                {
                    var dialogue = DialogueManager.Instance;
                    dialogue.OnChoicePresented -= Choices;
                    if (_board && _board.IsVisible) _board.Hide();
                    if (!_done) dialogue.CancelDialogue();
                    if (_priorQuest != null) QuestManager.Instance.ImportSaveData(_priorQuest);
                }
                if (_s.action == "menu") UIManager.Instance.HideUI(_key);
                if (_s.action == "intro" && _target)
                {
                    if (_intro) _intro.enabled = false;
                    _target.Detection?.ForceResetTarget();
                }
                if (_s.action == "ultimate") PartyManager.Instance.EndFilmChain();
                if (_target && _s.action is "auto" or "ultimate" or "motion" or "ragdoll" or "link")
                {
                    _target.gameObject.SetActive(false);
                    Destroy(_target.gameObject);
                }
            }

            private void CheckSurroundings(bool prepare = false)
            {
                if (_s.clearRadius <= 0) return;
                var center = _s.teleport != null ? Point(_s.teleport) : _player.transform.position;
                foreach (var monster in FindObjectsByType<MonsterActor>(FindObjectsSortMode.None))
                {
                    if (!monster || monster == _target || (_flanks != null && Array.IndexOf(_flanks, monster) >= 0)
                        || (_wave != null && Array.IndexOf(_wave, monster) >= 0)
                        || !monster.gameObject.activeInHierarchy || !monster.IsAlive()
                        || (monster.transform.position - center).sqrMagnitude > _s.clearRadius * _s.clearRadius) continue;
                    if (!prepare) Fail($"주변 몬스터 진입 {monster.name}");
                    // 생존 상태를 유지해 재스폰이나 처치 보상이 발생하지 않게 한다.
                    _hiddenMonsters ??= new();
                    _hiddenMonsters.Add(monster.gameObject);
                    monster.gameObject.SetActive(false);
                }
            }

            public void Finish()
            {
                CheckSurroundings();
                if (_wave != null) Debug.Log($"[Film] {_s.name} 한 프레임 최대 피격 {_peakHits}/{_wave.Length}");
                if (!_done) Fail("필수 동작 미관측 또는 촬영 시간 부족");
                Debug.Log($"[Film] 완료 {_s.name} 대상={_s.subject} 연계입력={_joins}");
            }
        }

        private Transform _subject;
        private RuntimePlacementLoader[] _placements;
        private EnvironmentController[] _environments;
        private Vector3 _flight;
        private Vector2 _turn;
        private bool _fast;
        private float _yaw, _pitch;

        private void SetFilmObserver(Transform observer)
        {
            if (_placements != null)
                foreach (var loader in _placements) if (loader) loader.FilmObserver = observer;
            if (_environments != null)
                foreach (var environment in _environments) if (environment) environment.FilmObserver = observer;
        }

        private void BeginFilmFreeCamera(Shot shot)
        {
            Vector3 target = Point(shot.look);
            Vector3 position = Point(shot.from);
            if (shot.action == "roam") position += target;
            if ((target - position).sqrMagnitude < .0001f) throw new InvalidDataException(shot.name);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            _yaw = transform.eulerAngles.y;
            _pitch = Mathf.DeltaAngle(0, transform.eulerAngles.x);
            _flight = default;
            _turn = default;
            SetFilmObserver(transform);
        }

        // 수동 촬영 장치의 입력은 게임 액션으로 전달하지 않는다.
        private void ReadFilmControls(InputEventPtr ev, InputDevice device)
        {
            if (device is not (Keyboard or Mouse) || (ev.type != StateEvent.Type && ev.type != DeltaStateEvent.Type)) return;
            ev.handled = true;
            if (_shot?.manual != true || !Application.isFocused) return;
            if (device is Mouse mouse)
            {
                if (mouse.delta.ReadValueFromEvent(ev, out Vector2 delta)) _turn += delta;
                return;
            }
            if (ev.type != StateEvent.Type) return;
            var keys = (Keyboard)device;
            _flight = new Vector3(keys.dKey.ReadValueFromEvent(ev) - keys.aKey.ReadValueFromEvent(ev),
                keys.eKey.ReadValueFromEvent(ev) - keys.qKey.ReadValueFromEvent(ev),
                keys.wKey.ReadValueFromEvent(ev) - keys.sKey.ReadValueFromEvent(ev));
            _fast = keys.leftShiftKey.ReadValueFromEvent(ev) > 0;
        }

        private void WriteAudio(bool keep)
        {
            int count = AudioRenderer.GetSampleCountForCaptureFrame() * _channels;
            if (count == 0) return;
            using var samples = new NativeArray<float>(count, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            if (!AudioRenderer.Render(samples)) throw new IOException("오디오 녹음 실패");
            if (!keep) return;
            var bytes = samples.Reinterpret<byte>(sizeof(float));
            if (_audioBytes?.Length != bytes.Length) _audioBytes = new byte[bytes.Length];
            bytes.CopyTo(_audioBytes);
            _sound.Write(_audioBytes, 0, bytes.Length);
        }

        private void PressFilmButton(GamepadButton button) =>
            InputSystem.QueueStateEvent(_pad, FilmButton(new GamepadState(), button));

        private static GamepadState FilmButton(GamepadState state, GamepadButton button)
        {
            if (button == GamepadButton.LeftTrigger) state.leftTrigger = 1;
            else if (button == GamepadButton.RightTrigger) state.rightTrigger = 1;
            else state = state.WithButton(button);
            return state;
        }

        private void QueueInput()
        {
            var state = new GamepadState();
            if (_shot.inputs != null)
                foreach (Cue cue in _shot.inputs)
                {
                    if (_frame < cue.start || _frame >= cue.start + cue.frames) continue;
                    state.leftStick += new Vector2(cue.x, cue.y);
                    state.rightStick += new Vector2(cue.pan, cue.tilt);
                    if (!string.IsNullOrEmpty(cue.button)) state = FilmButton(state, cue.parsed);
                }
            InputSystem.QueueStateEvent(_pad, state);
        }

        private static Vector3 Point(float[] p) => new(p[0], p[1], p[2]);

        private void LateUpdate()
        {
            if (_shot?.from == null || !_camera) return;
            float t = Mathf.SmoothStep(0, 1, _frame / (float)Math.Max(1, _shot.frames - 1));
            Vector3 p = Vector3.Lerp(Point(_shot.from), Point(_shot.to ?? _shot.from), t);
            Vector3 target = Vector3.Lerp(Point(_shot.look), Point(_shot.endLook ?? _shot.look), t);
            if (_shot.orbit != 0)
                p = target + Quaternion.AngleAxis(_shot.orbit * Mathf.Max(0, _frame) / _shot.frames, Vector3.up) * (p - target);
            if (_shot.manual)
            {
                _yaw += _turn.x * .12f;
                _pitch = Mathf.Clamp(_pitch - _turn.y * .12f, -89, 89);
                _turn = default;
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
                Vector3 move = transform.right * _flight.x + Vector3.up * _flight.y + transform.forward * _flight.z;
                transform.position += Vector3.ClampMagnitude(move, 1) * ((_fast ? 40f : 8f) / _plan.fps);
                _camera.transform.SetPositionAndRotation(transform.position, transform.rotation);
                _camera.fieldOfView = _shot.fov;
                return;
            }
            if (_shot.action == "portrait" && _subject)
            {
                target = _subject.position + Point(_shot.look);
                p = target + _subject.rotation * (p - Point(_shot.look));
            }
            if (_shot.action == "roam" && (_subject || _shot.freeCamera))
            {
                if (_subject) target = _subject.position + Vector3.up * .8f;
                p = target + Point(_shot.from);
            }
            if (_shot.action == "intro" && _subject)
            {
                // 조우 직전과 연출 복귀 후에도 플레이어 등 뒤로 돌아가지 않는다.
                float distance = Vector3.Distance(p, target);
                target = new Vector3(_subject.position.x, target.y, _subject.position.z);
                p = target + _subject.forward * distance;
            }
            if (_shot.freeCamera) transform.position = p;
            _camera.transform.SetPositionAndRotation(p, Quaternion.LookRotation(target - p));
            _camera.fieldOfView = _shot.fov;
        }
    }
}
#endif
