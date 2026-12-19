#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using Animancer;
using UnityEditor;
using UnityEngine;
using UPlayGround;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Event;
using UPlayGround.Data.EnumType;
using Object = UnityEngine.Object;

// 격리 Play 전용. 끝 프레임의 보정된 본을 읽고 별도 카메라로 같은 포즈를 저장한다.
public static class LocCapture
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly FieldInfo Owner = typeof(ActorAnimator).GetField("_actor", Private);
    static readonly FieldInfo Rate = typeof(ActorAnimator).GetField("_strideRate", Private);
    static readonly FieldInfo State = typeof(ActorAnimator).GetField("_currentState", Private);
    static readonly FieldInfo Stride = typeof(ActorAnimator).GetField("_stride", Private);
    static readonly PropertyInfo Blocked = typeof(UPlayGround.MovementController.ActorMovementController)
        .GetProperty("GroundMotionBlocked", Private);
    static readonly PropertyInfo Playing = typeof(ActorAnimator).GetProperty("PlayingSlot", Private);
    static readonly MethodInfo ActiveWeapon = typeof(PlayerActorAnimator).GetMethod("GetActiveWeaponTypeForMotion", Private);
    static readonly object[] WeaponSlot = new object[1];
    static readonly Vector3 Missing = Vector3.one * float.NaN;
    static ActorAnimator target;
    static GameActor actor;
    static Transform root;
    static readonly Transform[,] joints = new Transform[2, 4];
    static ActorAnimationMotionSet selected;
    static WeaponType weapon;
    static Vector3 prior;
    static string view;
    static Camera game, camera;
    static RenderTexture rt;
    static Texture2D pixels;
    static StreamWriter trace, raw, feet, samples;
    static StreamWriter events, steps, pose;
    static readonly HumanBodyBones[] landmarks =
    {
        HumanBodyBones.Head, HumanBodyBones.Neck, HumanBodyBones.Chest, HumanBodyBones.Hips,
        HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder
    };
    static readonly Transform[] upperBody = new Transform[landmarks.Length];
    static MotionEventExecutor executor;
    static string dir;
    static bool running, lateral;
    static int frame, count, generation, previous;
    static float original;
    static double lastTick;
    static Vector3 offset;
    public static string Status { get; private set; } = "대기";

    // 스폰 명령과 다음 MCP 호출 사이에 추격이 끝나지 않도록, 미리 대기시킨 뒤 첫 편집기 틱부터 기록한다.
    static Action armed;
    static float framing = 1f;
    public static bool Active => running || armed != null;
    public static string Arm(string folder, string actorNameSubstring, int frames, string mode = "side", int fps = 30,
        float scale = 1f, double timeout = 35)
    {
        if (Active || !Application.isPlaying || EditorApplication.isPaused || timeout <= 0 || Directory.Exists(folder))
            return "녹화 대기 불가 " + Status;
        double until = EditorApplication.timeSinceStartup + timeout;
        Status = "스폰 대기 " + actorNameSubstring;
        armed = () =>
        {
            if (!Application.isPlaying || EditorApplication.timeSinceStartup >= until)
            {
                Status = "스폰 대기 만료";
                Disarm();
                return;
            }
            try
            {
                var result = Begin(folder, actorNameSubstring, frames, mode, fps, scale);
                if (result == "액터 없음") return;
                Status = result;
                Disarm();
            }
            catch (Exception error)
            {
                Status = error.ToString();
                Disarm();
            }
        };
        EditorApplication.update += CheckSpawn;
        return Status;
    }
    static void CheckSpawn() => armed?.Invoke();
    static void Disarm()
    {
        EditorApplication.update -= CheckSpawn;
        armed = null;
    }

    public static string Start(string folder, string actorNameSubstring, int frames, bool side)
        => Start(folder, actorNameSubstring, frames, side ? "side" : "game");

    // game은 게임 구도, side와 feet는 시작 시점의 측면을 따라간다. data는 렌더를 생략한다.
    public static string Start(string folder, string actorNameSubstring, int frames, string mode, int fps = 30,
        float scale = 1f)
        => armed == null ? Begin(folder, actorNameSubstring, frames, mode, fps, scale) : "이미 스폰 대기 중";

    static string Begin(string folder, string actorNameSubstring, int frames, string mode, int fps, float scale)
    {
        if (running || !(scale > 0f) || float.IsInfinity(scale)) return "촬영 크기 확인";
        framing = Mathf.Clamp(scale, .2f, 12f);
        if (!Application.isPlaying || EditorApplication.isPaused || running || frames < 1 || fps < 1 ||
            string.IsNullOrWhiteSpace(actorNameSubstring)) return "기록 시작 불가 " + Status;
        if (mode != "game" && mode != "side" && mode != "feet" && mode != "data") return "잘못된 촬영 모드";
        view = mode;
        game = Camera.main;
        if (!game && mode != "data") return "메인 카메라 없음";
        target = null;
        float closest = float.PositiveInfinity;
        bool exact = false;
        foreach (var a in Object.FindObjectsByType<ActorAnimator>(FindObjectsSortMode.None))
        {
            if (!a.isActiveAndEnabled) continue;
            var owner = Owner.GetValue(a) as GameActor;
            if (!owner) owner = a.GetComponentInParent<GameActor>();
            if (!owner || (owner.Animator && owner.Animator != a)) continue;
            var set = Resolve(a, out _);
            string label = $"{owner.name}|{owner.GetType().Name}|{a.name}|{a.GetType().Name}|{set?.name}|{(a as PlayerActorAnimator)?.PlayerMotionSet?.name}";
            if (label.IndexOf(actorNameSubstring, StringComparison.OrdinalIgnoreCase) < 0) continue;
            float d = game ? (owner.transform.position - game.transform.position).sqrMagnitude : 0;
            bool typeMatch = string.Equals(actorNameSubstring, owner.GetType().Name, StringComparison.OrdinalIgnoreCase);
            if (exact && !typeMatch || typeMatch == exact && d >= closest) continue;
            exact = typeMatch;
            closest = d;
            target = a;
            actor = owner;
            root = owner.transform;
        }
        if (!target || !target.GetAnimancerComponent()) return "액터 없음";
        string output = Path.GetFullPath("output") + Path.DirectorySeparatorChar;
        dir = Path.GetFullPath(folder);
        if (!dir.StartsWith(output, StringComparison.OrdinalIgnoreCase) || Directory.Exists(dir))
            return "output 아래 새 폴더 필요";
        frame = 0;
        previous = -1;
        count = frames;
        lateral = mode == "side" || mode == "feet";
        prior = Missing;
        original = Time.captureDeltaTime;
        running = true;
        try
        {
            selected = Resolve(target, out weapon);
            Bind();
            Directory.CreateDirectory(dir);
            events = File.CreateText(Path.Combine(dir, "events.csv"));
            events.WriteLine("frame,unity,motion,clipCycles,event,start,foot,release");
            steps = File.CreateText(Path.Combine(dir, "control.csv"));
            steps.WriteLine("frame,unity,state,blocked,slot,clipCycles");
            executor = target.GetComponent<MotionEventExecutor>();
            if (executor) executor.EventExecuted += RecordEvent;
            trace = File.CreateText(Path.Combine(dir, "trace.txt"));
            raw = File.CreateText(Path.Combine(dir, "bones.csv"));
            feet = File.CreateText(Path.Combine(dir, "feet.txt"));
            if (target.GetAnimator && target.GetAnimator.isHuman)
            {
                pose = File.CreateText(Path.Combine(dir, "pose.csv"));
                pose.Write("unity,invincible,animX,animY,animZ,odometerX,odometerY,odometerZ");
                foreach (var bone in landmarks) pose.Write($",{bone}X,{bone}Y,{bone}Z");
                pose.WriteLine();
            }
            raw.WriteLine("frame,unity,timeScale,foot,x,y,z,normalized,contact,duration,yaw,clipCycles");
            samples = File.CreateText(Path.Combine(dir, "frames.csv"));
            samples.WriteLine("frame,unity,timeScale,dt,unscaledDt,motion,weapon,set,clip,clipTime,stateRate,graphRate,strideRate,rootX,rootY,rootZ,yaw,dx,dy,dz,kccX,kccZ,scaleX,scaleY,scaleZ,stable,slope,groundY,leftToeX,leftToeY,leftToeZ,leftAnkleX,leftAnkleY,leftAnkleZ,leftKneeX,leftKneeY,leftKneeZ,leftHipX,leftHipY,leftHipZ,rightToeX,rightToeY,rightToeZ,rightAnkleX,rightAnkleY,rightAnkleZ,rightKneeX,rightKneeY,rightKneeZ,rightHipX,rightHipY,rightHipZ");
            if (mode != "data")
            {
                camera = new GameObject("보행 계측 카메라") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
                camera.enabled = false;
                rt = new RenderTexture(1280, 720, 24);
                pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            }
            offset = root.right;
            offset.y = 0;
            offset = mode == "feet" ? offset.normalized * 1.65f + Vector3.up * .24f
                : offset.normalized * 3.2f + Vector3.up * .42f;
            offset *= framing;
            Time.captureFramerate = fps;
            EditorApplication.playModeStateChanged += Mode;
            AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
            EditorApplication.update += Watch;
            lastTick = EditorApplication.timeSinceStartup;
            Status = $"{root.name} {actor.GetType().Name} {weapon} {selected?.name} 발끝 {joints[0,0]?.name}/{joints[1,0]?.name} {mode} {fps}fps";
            File.WriteAllText(Path.Combine(dir,"actor.txt"), Status);
            target.StartCoroutine(Record(++generation));
            return Status;
        }
        catch { Cleanup(); throw; }
    }

    static ActorAnimationMotionSet Resolve(ActorAnimator a, out WeaponType current)
    {
        current = WeaponType.NoWeapon;
        if (a is PlayerActorAnimator player && player.PlayerMotionSet && player.PlayerMotionSet.motionSets != null)
        {
            var slot = (UPlayGround.Gameplay.Tag.GameplayTag)Playing.GetValue(player);
            if (!slot.IsValid()) slot = MotionTags.Walk;
            WeaponSlot[0] = slot;
            current = (WeaponType)ActiveWeapon.Invoke(player, WeaponSlot);
            var set = player.PlayerMotionSet.GetActorAnimationMotionSet(current);
            if (set && set.GetMotionSetAsset(slot)) return set;
            return player.PlayerMotionSet.GetActorAnimationMotionSet(WeaponType.NoWeapon) ?? set;
        }
        return a.MotionSet;
    }

    static void Bind()
    {
        Animator rig = target.GetAnimancerComponent() ? target.GetAnimator : target.GetComponentInChildren<Animator>();
        for (int i = 0; i < landmarks.Length; i++)
            upperBody[i] = rig && rig.isHuman ? rig.GetBoneTransform(landmarks[i]) : null;
        for (int i = 0; i < 2; i++)
        {
            bool l = i == 0;
            if (rig && rig.isHuman)
            {
                joints[i,0] = StrideFoot.FindToe(rig, l);
                joints[i,1] = rig.GetBoneTransform(l ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                joints[i,2] = rig.GetBoneTransform(l ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                joints[i,3] = rig.GetBoneTransform(l ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            }
            else
            {
                joints[i,0] = FindToe(l);
                for (int j = 1; j < 4; j++) joints[i,j] = joints[i,j-1] ? joints[i,j-1].parent : null;
            }
        }
    }

    static Transform FindToe(bool isLeft)
    {
        string path = isLeft ? selected?.leftToePath : selected?.rightToePath;
        if (!string.IsNullOrEmpty(path) && target.transform.Find(path) is Transform t) return t;
        string pattern = isLeft ? "(left.*toe|(?:toe|ball).*[_ .]l$)" : "(right.*toe|(?:toe|ball).*[_ .]r$)";
        foreach (Transform bone in target.GetComponentsInChildren<Transform>())
            if (Regex.IsMatch(bone.name, pattern, RegexOptions.IgnoreCase)) return bone;
        return null;
    }

    static IEnumerator Record(int id)
    {
        var wait = new WaitForEndOfFrame();
        while (running && id == generation)
        {
            yield return wait;
            if (!running || id != generation) yield break;
            try
            {
                if (previous >= 0 && Time.frameCount != previous + 1)
                    throw new InvalidOperationException("표본 누락");
                previous = Time.frameCount;
                Save();
                lastTick = EditorApplication.timeSinceStartup;
                Status = $"{++frame}/{count}";
                if (frame == count) Stop();
            }
            catch (Exception e)
            {
                Status = e.ToString();
                Cleanup();
            }
        }
    }

    static void Render()
    {
        camera.CopyFrom(game);
        camera.enabled = false;
        camera.targetTexture = rt;
        camera.aspect = 16f / 9;
        camera.transform.SetPositionAndRotation(game.transform.position, game.transform.rotation);
        if (lateral)
        {
            camera.fieldOfView = 34;
            camera.nearClipPlane = .05f;
            camera.useOcclusionCulling = false;
            float height = (view == "feet" ? .32f : .75f) * framing;
            camera.transform.SetPositionAndRotation(root.position + Vector3.up * height + offset, Quaternion.LookRotation(-offset));
            camera.ResetWorldToCameraMatrix();
            camera.ResetProjectionMatrix();
        }
        var old = RenderTexture.active;
        try
        {
            camera.Render();
            RenderTexture.active = rt;
            pixels.ReadPixels(new Rect(0,0,1280,720), 0, 0, false);
            File.WriteAllBytes(Path.Combine(dir, $"{frame:D05}.jpg"), pixels.EncodeToJPG(92));
        }
        finally { RenderTexture.active = old; }
    }

    static string Triple(Vector3 v) => FormattableString.Invariant($"{v.x:R},{v.y:R},{v.z:R}");
    static string Label(string value) => Regex.Replace(string.IsNullOrEmpty(value) ? "None" : value, @"[\s(),""\r\n]+", "_");

    static void RecordEvent(MotionEventBase evt)
    {
        if (!running || events == null || !target || evt == null) return;
        var state = State.GetValue(target) as AnimancerState;
        string key = Label(target.CurrentMotionAsset ? target.CurrentMotionAsset.name : target.CurrentMotionSetName);
        // 발 떼기 힌트와 실제 발소리 요청은 같은 타입이다. 같은 프레임에 둘 다 있어도 따로 집계한다.
        string foot = evt is FootstepEvent step ? step.foot + "," + (step.releaseOnly ? "1" : "0") : ",";
        events.WriteLine(FormattableString.Invariant($"{frame},{Time.frameCount},{key},{state?.NormalizedTime ?? float.NaN:R},{evt.GetType().Name},{evt.startTime:R},{foot}"));
    }

    static void Save()
    {
        var set = Resolve(target, out weapon);
        if (selected != set)
        {
            selected = set;
            Bind();
        }
        if (view != "data") Render();
        Vector3 p = root.position;
        string key = Label(target.CurrentMotionAsset ? target.CurrentMotionAsset.name : target.CurrentMotionSetName);
        float strideRate = (float)Rate.GetValue(target);
        trace.WriteLine(FormattableString.Invariant($"{frame} {key} ({p.x:R}, {p.y:R}, {p.z:R}) {strideRate:R} {target.CurrentMotionSetTime:R}"));
        var stride = (ActorAnimationMotionSet.Stride)Stride.GetValue(target);
        var state = State.GetValue(target) as AnimancerState;
        float n = state?.NormalizedTime ?? float.NaN;
        var motor = actor.ActorController ? actor.ActorController.Motor : null;
        var controller = actor.ActorController;
        steps.WriteLine(FormattableString.Invariant($"{frame},{previous},{controller?.CurrentState?.StateId},{(controller && (bool)Blocked.GetValue(controller) ? 1 : 0)},{Playing.GetValue(target)},{n:R}"));
        // 같은 프레임에서 애니메이터 원본 이동과 모터 위치를 짝지어 후퇴 방향 및 진행률을 비교한다.
        if (pose != null)
        {
            int invincible = controller?.CurrentState?.GrantsInvincibility == true ? 1 : 0;
            pose.Write($"{previous},{invincible},{Triple(target.DeltaPosition)},{Triple(target.RootMotionWorldOdometer)}");
            foreach (var bone in upperBody) pose.Write("," + Triple(bone ? bone.position : Missing));
            pose.WriteLine();
        }
        bool active = motor && motor.enabled;
        var velocity = active ? motor.BaseVelocity : Missing;
        bool hit = active && motor.GroundingStatus.FoundAnyGround && motor.GroundingStatus.GroundCollider;
        float slope = hit ? Vector3.Angle(motor.GroundingStatus.GroundNormal, Vector3.up) : float.NaN;
        float ground = hit ? motor.GroundingStatus.GroundPoint.y : float.NaN;
        var component = target.GetAnimancerComponent();
        float graph = component ? component.Graph.Speed : float.NaN;
        string clip = Label(state?.Clip ? state.Clip.name : null);
        // 보간된 화면 기준의 월드 변위와 KCC 물리 속도를 분리한다. 첫 표본에는 이전 위치가 없다.
        samples.Write(FormattableString.Invariant($"{frame},{previous},{Time.timeScale:R},{Time.deltaTime:R},{Time.unscaledDeltaTime:R},{key},{weapon},{Label(selected?.name)},{clip},{state?.Time ?? float.NaN:R},{state?.Speed ?? float.NaN:R},{graph:R},{strideRate:R},{Triple(p)},{root.eulerAngles.y:R},{Triple(p - prior)},{velocity.x:R},{velocity.z:R},{Triple(target.transform.lossyScale)},{(active && motor.GroundingStatus.IsStableOnGround ? 1 : 0)},{slope:R},{ground:R}"));
        prior = p;
        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                samples.Write(',');
                samples.Write(Triple(joints[i,j] ? joints[i,j].position : Missing));
            }
            var toe = joints[i,0];
            if (!toe) continue;
            var v = toe.position;
            float cycle = n * stride.Cycles;
            var contact = stride.Contact(cycle, i == 0);
            // 비균일한 두 걸음도 같은 착지 구간 안에서는 기준을 재설정하지 않는다.
            raw.WriteLine(FormattableString.Invariant($"{frame},{previous},{Time.timeScale:R},{i},{v.x:R},{v.y:R},{v.z:R},{contact.x:R},0,{contact.y:R},{root.eulerAngles.y:R},{cycle:R}"));
            float phase = Mathf.Repeat(contact.x, 1);
            // 비보행 구간은 지지에서 제외한다. 분석 시 동일한 지지 길이의 보행 구간만 선택한다.
            if (!(stride.speed > 0 && contact.y > 0 && phase >= 0 && phase < 1)) phase = .999999f;
            feet.WriteLine(FormattableString.Invariant($"Play {frame} {i} {phase:R} {v.x:R} {v.z:R}"));
        }
        samples.WriteLine();
    }

    static void Mode(PlayModeStateChange mode)
    {
        if (mode == PlayModeStateChange.ExitingPlayMode) Stop();
    }
    static void Watch()
    {
        if (!target || !target.isActiveAndEnabled || (view != "data" && !game) || !root ||
            EditorApplication.timeSinceStartup - lastTick > 15) Stop();
    }
    public static string Stop()
    {
        if (armed != null) { Disarm(); Status = "스폰 대기 취소"; }
        if (running) Status = frame == count ? $"완료 {frame}" : $"중단 {frame}/{count}";
        Cleanup();
        return Status;
    }
    static void Cleanup()
    {
        if (!running) return;
        running = false;
        if (executor) executor.EventExecuted -= RecordEvent;
        executor = null;
        Time.captureDeltaTime = original;
        EditorApplication.playModeStateChanged -= Mode;
        AssemblyReloadEvents.beforeAssemblyReload -= Cleanup;
        EditorApplication.update -= Watch;
        try
        {
            if (camera) Object.DestroyImmediate(camera.gameObject);
            if (rt) Object.DestroyImmediate(rt);
            if (pixels) Object.DestroyImmediate(pixels);
        }
        finally
        {
            Close(ref trace);
            Close(ref raw);
            Close(ref feet);
            Close(ref samples);
            Close(ref events);
            Close(ref steps);
            Close(ref pose);
            Array.Clear(upperBody, 0, upperBody.Length);
        }
    }

    static void Close(ref StreamWriter stream)
    {
        try { stream?.Dispose(); }
        catch (Exception e) { Status += " 저장 오류 " + e.Message; }
        finally { stream = null; }
    }
}
#endif
