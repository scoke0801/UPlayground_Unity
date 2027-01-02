using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UPlayGround;
using UPlayGround.Combat;
using UPlayGround.Data.Ability;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Group;
using UPlayGround.Manager;
using UPlayGround.State;

public sealed class UplayDuel : MonoBehaviour
{
    public static string Status = "대기";
    static UplayDuel s_run;
    string _dir, _profile;
    bool _record, _ownedPad, _cleaned;
    int _seed;
    float _captureDelta, _health;
    Vector3 _position;
    Quaternion _rotation;
    Type _padType;
    UnityEngine.Random.State _random;
    readonly List<GameObject> _hidden = new List<GameObject>();
    UPlayGround.Data.Actor.ActorDefinitionSO _definition;
    sealed class Shot { public string Actor; public float Seconds; public float Distance = 7; }
    readonly List<Shot> _shots = new List<Shot>();
    PlayerActor _player;
    Gamepad _pad;
    UnityEngine.Camera _cam;
    Vector3 _origin;
    Quaternion _rot;
    MonsterActor _foe;
    GameObject _group;
    string _label = "";
    GUIStyle _style;
    StreamWriter _log;
    float _t0;
    string _lastHitInfo = "";

    public static string Begin(string actors, string profile, int seed, int seconds, bool record)
    {
        string sandbox = SessionState.GetString(SaveManager.EditorSaveFolderOverrideKey, "");
        if (!Application.isPlaying || string.IsNullOrEmpty(sandbox) ||
            !string.Equals(Path.GetDirectoryName(Path.GetFullPath(sandbox)), Path.GetFullPath("output/AgentMcp/saves"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("uplay 격리 Play가 필요합니다.");
        if (s_run || GameObject.Find("DuelRunner") || GameObject.Find("UplayDuelRunner"))
            throw new InvalidOperationException("이미 대련 중입니다.");
        if (seconds < 1 || seconds > 300) throw new ArgumentOutOfRangeException(nameof(seconds));
        new DuelPolicy(profile, seed);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string id in actors.Split(','))
            if (!System.Text.RegularExpressions.Regex.IsMatch(id, @"\A[\w-]+\z") || !ids.Add(id) ||
                !AssetDatabase.LoadAssetAtPath<UPlayGround.Data.Actor.ActorDefinitionSO>(AssetPath(id)))
                throw new ArgumentException("중복 또는 잘못된 액터 ID " + id);

        var player = PartyManager.Instance ? PartyManager.Instance.ActiveCharacter : null;
        if (!player || !player.IsAlive() || !UnityEngine.Camera.main)
            throw new InvalidOperationException("플레이어와 카메라 준비 후 실행하세요.");
        string dir = Path.GetFullPath("output/AgentMcp/Duel/" + profile + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var host = new GameObject("UplayDuelRunner");
        DontDestroyOnLoad(host);
        s_run = host.AddComponent<UplayDuel>();
        s_run._dir = dir;
        s_run._profile = profile;
        s_run._seed = seed;
        s_run._record = record;
        s_run._player = player;
        s_run._health = player.CurrentHealth;
        s_run._position = player.transform.position;
        s_run._rotation = player.transform.rotation;
        s_run._captureDelta = Time.captureDeltaTime;
        s_run._random = UnityEngine.Random.state;
        foreach (string id in actors.Split(',')) s_run._shots.Add(new Shot { Actor = id, Seconds = seconds });
        s_run.StartCoroutine(s_run.Guarded());
        return Status + " " + dir;
    }

    static string AssetPath(string id) => "Assets/10.Datas/Actor/DataBase/" + id + ".asset";

    public static string Stop()
    {
        if (s_run)
        {
            Status = "중단";
            s_run.StopAllCoroutines();
            s_run.Cleanup();
        }
        return Status;
    }
    IEnumerator Guarded()
    {
        var run = Run();
        while (true)
        {
            object cur;
            try
            {
                if (!run.MoveNext()) break;
                cur = run.Current;
            }
            catch (Exception e)
            {
                Status = "실패 " + e;
                Cleanup();
                File.WriteAllText(Path.Combine(_dir, "error.txt"), e.ToString());
                yield break;
            }
            yield return cur;
        }
        Status = "완료";
        Cleanup();
    }

    RecorderController _rec;
    RecorderControllerSettings _recSettings;
    MovieRecorderSettings _movie;
    void StartMovie(string file)
    {
        if (!_record)
        {
            Time.captureFramerate = 30;
            return;
        }
        _recSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        _movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        _movie.name = "Duel";
        _movie.Enabled = true;
        _movie.EncoderSettings = new CoreEncoderSettings { Codec = CoreEncoderSettings.OutputCodec.MP4, EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Medium };
        _movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1280, OutputHeight = 720 };
        _movie.CaptureAudio = false;
        _movie.OutputFile = file;
        _recSettings.AddRecorderSettings(_movie);
        _recSettings.SetRecordModeToManual();
        _recSettings.FrameRate = 30;
        _recSettings.CapFrameRate = false;
        _recSettings.FrameRatePlayback = FrameRatePlayback.Constant;
        _movie.CaptureAlpha = false;
        _rec = new RecorderController(_recSettings);
        _rec.PrepareRecording();
        if (!_rec.StartRecording()) throw new InvalidOperationException("녹화 시작 실패");
    }
    void StopMovie()
    {
        if (_rec != null)
        {
            _rec.StopRecording();
            _rec = null;
            DestroyImmediate(_movie);
            DestroyImmediate(_recSettings);
        }
        Time.captureDeltaTime = _captureDelta;
    }

    IEnumerator Run()
    {
        _cam = UnityEngine.Camera.main;
        _padType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UPlayGround.Tool.Editor.AgentMcp.AgentVirtualPad")).First(t => t != null);
        var existing = (Gamepad)_padType.GetProperty("Device").GetValue(null);
        _ownedPad = existing == null || !existing.added;
        _pad = (Gamepad)_padType.GetMethod("Acquire").Invoke(null, null);
        CombatLogRecorder.ResultObserved += OnResult;
        Status = "장소 탐색";
        FindArena();
        foreach (var shot in _shots)
        {
            PrepareField();
            _hitAt = -9;
            _response = "-";
            _lastHitInfo = "";
            _player.PlaceAtPose(_origin, _rot);
            Send(new GamepadState());
            CameraManager.Instance.ReleaseLockOn();
            CameraManager.Instance.SetRotationSmooth(_rot.eulerAngles.y, 14f, .1f);
            for (int i = 0; i < 20; i++) yield return null;
            UnityEngine.Random.InitState(_seed);
            Spawn(shot);
            _log = new StreamWriter(Path.Combine(_dir, shot.Actor + ".tsv"), false, new UTF8Encoding(false));
            _t0 = Time.time;
            StartMovie(Path.Combine(_dir, shot.Actor));
            var fight = Fight(shot);
            while (fight.MoveNext()) yield return fight.Current;
            StopMovie();
            _log.Dispose();
            _log = null;
            Send(new GamepadState());
            if (_side)
            {
                Destroy(_side.gameObject);
                _side = null;
            }
            RemoveOpponent();
            for (int i = 0; i < 15; i++) yield return null;
        }
    }

    void Spawn(Shot shot)
    {
        var at = _origin + _rot * Vector3.forward * shot.Distance;
        if (Physics.Raycast(at + Vector3.up * 6, Vector3.down, out var hit, 20, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore)) at = hit.point;
        _group = new GameObject("UplayDuelGroup");
        var group = _group.AddComponent<MonsterGroupController>();
        _definition = Instantiate(AssetDatabase.LoadAssetAtPath<UPlayGround.Data.Actor.ActorDefinitionSO>(AssetPath(shot.Actor)));
        _definition.combatFaction = null;
        _foe = ActorSpawnManager.Instance.SpawnActor(_definition, at + Vector3.up * .05f, _rot * Quaternion.Euler(0, 180, 0), group, _group.transform) as MonsterActor;
        if (!_foe) throw new InvalidOperationException("생성 실패 " + shot.Actor);
        _foe.IsTrainingOpponent = true;
        if (_foe.Combat) _foe.Combat.TrialCenter = (_origin + at) * .5f;
        // 촬영용 인스턴스에만 체력과 강인도 보정을 적용한다.
        _natural = _foe.MaxHealth;
        _foe.AbilitySystem.Attributes.SetBase(UPlayGround.Data.Stat.Attributes.Vital.MaxHealth, 6000f);
        _foe.SetHealth(_foe.MaxHealth);
        var poise = _foe.GetComponent<UPlayGround.Components.PoiseStat>();
        var vital = _foe.AbilitySystem.Attributes;
        _poise = poise ? poise.MaxPoise : 0;
        if (poise && _poise > 0)
        {
            vital.SetBase(UPlayGround.Data.Stat.Attributes.Vital.MaxPoise, _poise * 5f);
            poise.RecoverFull();
        }
        _foe.Detection?.AcquireEncounterTarget(_player.transform);
    }
    float _natural = 1, _poise;

    void Log(string kind, string text) => _log?.WriteLine((Time.time - _t0).ToString("F2") + "\t" + kind + "\t" + text);

    float _hitAt = -9;
    string _response = "-";
    void OnResult(CombatResult r)
    {
        if (_log == null) return;
        if (r.Victim == (GameActor)_player)
        {
            bool stunned = Time.time - _hitAt < .9f;
            Log("피격", r.DefenseOutcome + "\t" + r.FinalDamage.ToString("F0") + "\t" + r.ReactionState + "\t" + r.Hit.AbilityId + "\t대응=" + _response + "\t연속=" + stunned);
            _lastHitInfo = "받음 " + r.DefenseOutcome + " " + r.FinalDamage.ToString("F0");
            if (r.DamageApplied) _hitAt = Time.time;
        }
        else if (r.Victim == (GameActor)_foe) Log("타격", r.FinalDamage.ToString("F1") + "\t" + (r.FinalDamage / _natural).ToString("F4") + "\t" + r.ReactionState);
    }

    void Send(GamepadState s) { if (_pad != null && _pad.added) InputSystem.QueueStateEvent(_pad, s); }

    void Heal()
    {
        if (_player && _player.IsAlive()) _player.SetFilmHealth(_player.MaxHealth);
    }

    UnityEngine.Camera _side;
    void SideView()
    {
        if (!_side)
        {
            _side = new GameObject("DuelSideCamera").AddComponent<UnityEngine.Camera>();
            _side.CopyFrom(_cam);
            _side.depth = _cam.depth + 10;
            _side.fieldOfView = 40;
            _side.rect = new Rect(.005f, .56f, .4f, .435f);
        }
        float h = _foe.ActorController?.Motor ? _foe.ActorController.Motor.Capsule.height : 2;
        var a = _foe.transform.position;
        var b = _player.transform.position;
        var axis = Vector3.ProjectOnPlane(b - a, Vector3.up);
        float gap = Mathf.Min(axis.magnitude, 9);
        var mid = a + axis.normalized * gap * .45f + Vector3.up * Mathf.Max(.7f, h * .5f);
        var dir = Vector3.Cross(Vector3.up, axis.sqrMagnitude > .01f ? axis.normalized : Vector3.forward);
        if (Vector3.Dot(dir, _side.transform.position - mid) < 0 && _side.transform.position != Vector3.zero) dir = -dir;
        var want = mid + dir * Mathf.Max(3.2f, gap * .85f + h * 1.2f) + Vector3.up * h * .3f;
        _side.transform.position = Vector3.Distance(_side.transform.position, want) > 15 ? want : Vector3.Lerp(_side.transform.position, want, .25f);
        _side.transform.LookAt(mid);
    }

    IEnumerator Fight(Shot shot)
    {
        var policy = new DuelPolicy(_profile, _seed);
        Log("설정", _profile + "\t시드=" + _seed + "\t초=" + shot.Seconds);
        int attacks = 0, press = 0;
        float attackAt = -9, holdUntil = -9, dodgeAt = -9, lastPress = -9, comboRest = -9, lastLock = -9;
        ActorStateId foeState = ActorStateId.None, myState = ActorStateId.None;
        GameplayAbilitySO running = null;
        bool wasActive = false;
        float prevMotion = 0;
        float radius = _foe.ActorController?.Motor ? _foe.ActorController.Motor.Capsule.radius : .5f;
        int spawnCount = 1;
        bool half = false;
        float side = 1;
        Log("시작", shot.Actor + "\t원래체력=" + _natural + "\t원래강인도=" + _poise + "\t" + _foe.MaxHealth + "\t반경=" + radius);
        while (Time.time - _t0 < shot.Seconds)
        {
            if (!_player || !_player.IsAlive() || PartyManager.Instance.ActiveCharacter != _player || !_pad.added)
                throw new InvalidOperationException("플레이어 또는 가상 패드 변경");
            float t = Time.time;
            var s = new GamepadState();
            Heal();
            if (!_foe || !_foe.IsAlive())
            {
                if (spawnCount >= 6) throw new InvalidOperationException("대련 상대 교체 한도 초과");
                Log("사망", "교체");
                Send(new GamepadState());
                RemoveOpponent();
                yield return null;
                Spawn(shot);
                spawnCount++;
                foeState = ActorStateId.None;
                wasActive = false;
                holdUntil = dodgeAt = -9;
                if (half) _foe.SetHealth(_foe.MaxHealth * .45f);
                yield return null;
                continue;
            }
            // 절반을 넘긴 뒤에는 체력을 45%에서 이어 가서 두 구간을 같은 길이로 본다.
            bool second = t - _t0 > shot.Seconds * .5f;
            if (second && !half)
            {
                half = true;
                if (_foe.CurrentHealth > _foe.MaxHealth * .45f) _foe.SetHealth(_foe.MaxHealth * .45f);
                Log("후반", "체력 45%");
            }
            float floor = (second ? .2f : .56f) * _foe.MaxHealth;
            if (_foe.CurrentHealth < floor) _foe.SetHealth(floor);

            var delta = _foe.transform.position - _player.transform.position;
            delta.y = 0;
            float gap = delta.magnitude;
            var view = Vector3.ProjectOnPlane(_cam.transform.forward, Vector3.up).normalized;
            float yaw = Vector3.SignedAngle(view, delta, Vector3.up), rad = yaw * Mathf.Deg2Rad;
            var toward = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            bool locked = CameraManager.Instance.GetLockOnTarget() != null;
            if (!locked) { s.rightStick = new Vector2(Mathf.Clamp(yaw / 40f, -.8f, .8f), 0); if (Mathf.Abs(yaw) < 25 && t - lastLock > .6f) { lastLock = t; s = s.WithButton(GamepadButton.RightStick); } }

            var fs = _foe.ActorController.CurrentState?.StateId ?? ActorStateId.None;
            var ms = _player.ActorController.CurrentState?.StateId ?? ActorStateId.None;
            if (fs != foeState)
            {
                Log("상태", foeState + "→" + fs + "\t거리=" + gap.ToString("F2") + "\t체력=" + (_foe.CurrentHealth / _foe.MaxHealth).ToString("F2"));
            }
            if (ms != myState)
            {
                Log("나", myState + "→" + ms);
                myState = ms;
            }
            bool attacking = fs == ActorStateId.Attack || fs == ActorStateId.Flying_GroundAttack || fs == ActorStateId.Flying_Dive || fs == ActorStateId.Counter;
            float motion = _foe.Animator.CurrentMotionSetTime;
            if (attacking && (foeState != fs || motion + .1f < prevMotion))
            {
                running = _foe.Combat ? _foe.Combat.CurrentAbility : null;
                attackAt = t;
                _response = policy.Next();
                attacks++;
                _foe.Animator.TryGetTimeUntilNextEvent<BeginCollisionEvent, SpawnProjectileEvent>(out float first);
                float facing = Vector3.Angle(_foe.transform.forward, -delta), onScreen = Mathf.Abs(yaw);
                Log("공격", (running ? running.name : fs.ToString()) + "\t거리=" + gap.ToString("F2") + "\t첫판정=" + first.ToString("F2") + "\t대응=" + _response + "\t몸각=" + facing.ToString("F0") + "\t화면각=" + onScreen.ToString("F0") + "\t내상태=" + ms);
            }
            prevMotion = motion;
            foeState = fs;
            bool active = _foe.Combat && _foe.Combat.IsPossibleCollide;
            if (active != wasActive)
            {
                Log("판정", active ? "열림\t거리=" + gap.ToString("F2") : "닫힘\t거리=" + gap.ToString("F2"));
                wasActive = active;
            }

            float untilHit = 9;
            bool threat = attacking && _foe.Animator.TryGetTimeUntilNextEvent<BeginCollisionEvent, SpawnProjectileEvent>(out untilHit);
            bool seen = attacking && policy.Ready(t - attackAt);
            if (seen && threat && _response == "회피" && untilHit < .2f && t - dodgeAt > .8f)
            {
                dodgeAt = t;
                side = -side;
            }
            if (seen && threat && _response == "가드" && untilHit < .45f) holdUntil = t + .25f;
            if (active && _response == "가드" && seen) holdUntil = t + .2f;
            bool free = ms == ActorStateId.Idle || ms == ActorStateId.GroundMove || ms == ActorStateId.Attack || ms == ActorStateId.Stop || ms == ActorStateId.TurnInPlace;
            float reach = radius + 1.5f;
            if (t - dodgeAt < .3f)
            {
                s.leftStick = new Vector2(side * .8f, toward.y < 0 ? .5f : -.5f);
                if (t - dodgeAt < .1f) s = s.WithButton(GamepadButton.East);
            }
            else if (t < holdUntil) s = s.WithButton(GamepadButton.LeftShoulder);
            else if (attacking && (_response == "가드" || _response == "회피") && threat && untilHit < .6f) s.leftStick = new Vector2(side * .5f, 0);
            else if (gap > reach) s.leftStick = toward * (gap > reach + .4f ? 1f : .6f);
            else if (t < comboRest) s.leftStick = new Vector2(side * .6f, 0);
            else if (free)
            {
                if (t - lastPress > .3f)
                {
                    lastPress = t;
                    press++;
                    if (press % 5 == 0)
                    {
                        comboRest = t + .9f;
                        side = -side;
                    }
                }
                if (t - lastPress < .1f) s = s.WithButton(press % 10 == 4 ? GamepadButton.North : GamepadButton.West);
            }
            Send(s);
            if (_record) SideView();
            if (Time.frameCount % 6 != 0)
            {
                yield return null;
                continue;
            }
            _label = shot.Actor + "  " + (t - _t0).ToString("F1") + "초  체력 " + Mathf.RoundToInt(100 * _foe.CurrentHealth / _foe.MaxHealth) + "%  거리 " + gap.ToString("F1") + "\n적 " + fs + (attacking && running ? " " + running.name : "") + (active ? " ●판정" : "") + "\n나 " + ms + "  대응 " + _response + "  " + _lastHitInfo;
            Status = shot.Actor + " " + (t - _t0).ToString("F1");
            yield return null;
        }
        Log("끝", "공격=" + attacks + "\t생성=" + spawnCount);
    }


    void OnGUI()
    {
        if (_log == null) return;
        if (_style == null) _style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(13, Screen.height / 42), alignment = TextAnchor.UpperLeft, richText = false };
        GUI.Box(new Rect(Screen.width * .01f, Screen.height * .74f, Screen.width * .48f, Screen.height * .12f), _label, _style);
    }
    void RemoveOpponent()
    {
        if (_group) Destroy(_group);
        if (_definition) Destroy(_definition);
        _group = null;
        _foe = null;
        _definition = null;
    }

    void PrepareField()
    {
        foreach (var m in FindObjectsByType<MonsterActor>(FindObjectsSortMode.None))
        {
            if (!m || !m.gameObject.activeSelf || (m.transform.position - _origin).sqrMagnitude >= 90 * 90) continue;
            _hidden.Add(m.gameObject);
            m.gameObject.SetActive(false);
        }
    }

    void FindArena()
    {
        var start = _player.transform.position;
        float best = float.MaxValue;
        int ground = LayerMask.GetMask("Ground"), block = ground | 1;
        _origin = start;
        _rot = Quaternion.identity;
        for (float r = 20; r <= 220; r += 20)
            for (int k = 0; k < 16; k++)
            {
                var c = start + Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * r;
                float lo = 1e9f, hi = -1e9f;
                bool ok = true;
                for (int i = 0; ok && i < 49; i++)
                {
                    var p = c + new Vector3((i % 7 - 3) * 4f, 60, (i / 7 - 3) * 4f);
                    if (!Physics.Raycast(p, Vector3.down, out var hit, 140, block | (1 << 4), QueryTriggerInteraction.Collide) || !(hit.collider is TerrainCollider))
                    {
                        ok = false;
                        break;
                    }
                    lo = Mathf.Min(lo, hit.point.y);
                    hi = Mathf.Max(hi, hit.point.y);
                }
                if (!ok || !NavMesh.SamplePosition(new Vector3(c.x, (lo + hi) / 2, c.z), out var nav, 2.5f, NavMesh.AllAreas)) continue;
                float cost = (hi - lo) + r * .004f;
                if (cost < best)
                {
                    best = cost;
                    _origin = nav.position + Vector3.up * .05f;
                }
            }
        File.WriteAllText(Path.Combine(_dir, "arena.txt"), "시작 " + start + " 장소 " + _origin + " 비용 " + best);
        if (best > 1e8f) throw new InvalidOperationException("평지를 찾지 못함");
    }

    void OnDestroy()
    {
        if (_cleaned) return;
        Status = "중단";
        Cleanup(false);
    }

    void Cleanup(bool removeHost = true)
    {
        if (_cleaned) return;
        _cleaned = true;
        s_run = null;
        CombatLogRecorder.ResultObserved -= OnResult;
        try
        {
            StopMovie();
        }
        catch (Exception e)
        {
            Status = "녹화 종료 실패 " + e.Message;
            Debug.LogException(e);
        }
        Time.captureDeltaTime = _captureDelta;
        Send(new GamepadState());
        if (_ownedPad) _padType.GetMethod("Release").Invoke(null, null);
        _log?.Dispose();
        _log = null;
        if (_side) Destroy(_side.gameObject);
        RemoveOpponent();
        if (Application.isPlaying && _player && _player.IsAlive())
        {
            CameraManager.Instance.ReleaseLockOn();
            _player.PlaceAtPose(_position, _rotation);
            _player.SetFilmHealth(_health);
        }
        foreach (var go in _hidden) if (go) go.SetActive(true);
        UnityEngine.Random.state = _random;
        if (removeHost && Application.isPlaying) Destroy(gameObject);
    }
}
