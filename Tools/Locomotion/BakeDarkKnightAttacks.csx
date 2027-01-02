// Unity 편집 모드 execute_code 본문. 구매 원본과 시련 이동 곡선에서 흑기사 전용 공격을 다시 굽는다.
// 원본의 30fps 프레임 번호와 전체 길이를 유지한다. 기준 접촉은 68·93·55/122프레임이다.
string folder = "Assets/10.Datas/Actor/Boss/DarkKnight/";
string trial = "Assets/10.Datas/Actor/Boss/Trial/DarkKnight/";
var sb = new System.Text.StringBuilder();
var pr = new PreviewRenderUtility();
var go = pr.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Monster/MonsterActor_BossDarkKnight.prefab"));
var temporary = new System.Collections.Generic.List<UnityEngine.Object>();
try
{
    foreach (var bh in go.GetComponentsInChildren<MonoBehaviour>(true))
        if (bh)
            bh.enabled = false;
    foreach (var c in go.GetComponentsInChildren<Cloth>())
        c.enabled = false;
    foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
        ps.gameObject.SetActive(false);
    var a = go.GetComponent<Animator>();
    a.applyRootMotion = true;
    a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    a.Rebind();
    if (!a.avatar || !a.isHuman) throw new System.InvalidOperationException("휴머노이드 아바타가 필요합니다.");
    var root = go.transform;
    var ts = root.GetComponentsInChildren<Transform>(true);
    System.Func<string, Transform> T = k => System.Array.Find(ts, x => x.name == k);
    var pelvis = T("pelvis");
    var spine = a.GetBoneTransform(HumanBodyBones.Spine);
    var chest = a.GetBoneTransform(HumanBodyBones.Chest);
    var ribs = a.GetBoneTransform(HumanBodyBones.UpperChest);
    var neck = a.GetBoneTransform(HumanBodyBones.Neck);
    var head = a.GetBoneTransform(HumanBodyBones.Head);
    var trunk = new[] { spine, chest, ribs, neck, head };
    if (System.Array.Exists(trunk, bone => !bone))
        throw new System.InvalidOperationException("척추부터 머리까지의 휴머노이드 본을 확인하세요.");
    var neutral = System.Array.ConvertAll(trunk, x => x.rotation);
    var arms = new[] {
        HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
        HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand
    };
    var joints = System.Array.ConvertAll(arms, id => a.GetBoneTransform(id));
    var blade = T("Blade_Tip");
    var wrist = a.GetBoneTransform(HumanBodyBones.RightHand);
    var leftArm = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
    var rightArm = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
    if (!blade || System.Array.Exists(joints, bone => !bone))
        throw new System.InvalidOperationException("양팔과 검끝 소켓을 확인하세요.");
    var offsets = new[] { -3, 3, -2, 2, -1, 1, 0 };
    var rotations = new Quaternion[joints.Length];
    System.Func<Quaternion, float> heading = q => Mathf.DeltaAngle(0, 2 * Mathf.Atan2(q.y, q.w) * Mathf.Rad2Deg);
    System.Func<float, Quaternion> turnAround = degrees => Quaternion.AngleAxis(degrees, Vector3.up);
    System.Func<float, float, float> soften = (angle, limit) => limit * (float)System.Math.Tanh(angle / limit);
    // 큰 회전에서도 관절이 한계에 붙어 멈추지 않도록 원본 각도의 일부를 남긴다.
    System.Func<float, float, float> compressYaw = (angle, limit) => .8f * soften(angle, limit) + .10f * angle;
    var basis = pelvis.rotation;
    var feet = new[] { T("foot_r"), T("foot_l") };
    var rest = System.Array.ConvertAll(ts, x => x.localRotation);
    var footRest = System.Array.ConvertAll(feet, x => x.rotation);
    var ankleDelta = new[] { feet[0].position - T("ball_r").position, feet[1].position - T("ball_l").position };
    float ground = T("ball_r").position.y + .005f;
    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var axisLen = typeof(Avatar).GetMethod("GetAxisLength", flags);
    var postRot = typeof(Avatar).GetMethod("GetPostRotation", flags);
    System.Func<float,float,float,float> ease = (f, start, end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, f));
    // 팔꿈치는 모캡의 굽힘 평면에 남겨 두고, 손목의 월드 회전은 그대로 둔다.
    System.Action<Transform, Transform, Transform, Vector3, float> placeHand = (upperArm, forearm, palm, goal, weight) =>
    {
        if (weight <= 0) return;
        var handRot = palm.rotation;
        var axis = (goal - upperArm.position).normalized;
        var elbow = forearm.position - upperArm.position;
        var pole = Vector3.ProjectOnPlane(elbow, axis).normalized;
        float upperLen = elbow.magnitude, lowerLen = (palm.position - forearm.position).magnitude;
        float span = Mathf.Clamp(Vector3.Distance(goal, upperArm.position), .14f, upperLen + lowerLen - .008f);
        float along = (span * span + upperLen * upperLen - lowerLen * lowerLen) / (2 * span);
        var bend = axis * along + pole * Mathf.Sqrt(Mathf.Max(0, upperLen * upperLen - along * along));
        upperArm.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(elbow, bend), weight) * upperArm.rotation;
        var steer = Quaternion.FromToRotation(palm.position - forearm.position, axis * span - bend);
        forearm.rotation = Quaternion.Slerp(Quaternion.identity, steer, weight) * forearm.rotation;
        palm.rotation = handRot;
    };
    // 키는 원본 30fps 프레임과 값의 쌍이다. 한 구간 안에서만 모캡 시간을 재배치한다.
    System.Func<float[], AnimationCurve> track = pairs =>
    {
        var c = new AnimationCurve();
        for (int i = 0; i < pairs.Length; i += 2)
            c.AddKey(pairs[i], pairs[i + 1]);
        for (int i = 0; i < c.length; i++)
            AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
        for (int i = 0; i < c.length; i++)
            AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto);
        return c;
    };
    // 횡베기는 바깥으로 길게 열고 올려베기는 무릎 옆으로 끌어온다.
    // 심판은 낮게 가른 뒤 검을 일찍 들어 올려 뒤이은 강타를 예고한다.
    var sweepTime = track(new float[] { 22,22, 30,36, 36,52, 45,58, 52,60, 59,61.5f, 63,63, 68,68, 72,71.7f, 86,86 });
    var upperTime = track(new float[] { 30,30, 42,67, 50,84.3f, 62,85.8f, 72,86.4f, 82,87, 87,88.1f, 90,90, 93,92.6f, 98,96.8f, 108,108, 118,118 });
    // 첫 타의 감속부터 들어 올리는 구간까지 같은 시간 곡선을 쓴다.
    var judgeTime = track(new float[] { 55,55, 60,59.2f, 66,66, 73,76, 81,89, 92,102, 103,114, 110,116, 116,116.6f, 119,118, 122,121.6f, 126,125, 139,139 });
    // 수평 방향은 액터 앞이 0도, 오른쪽이 90도다.
    var sweepYaw = track(new float[] { 36,8, 39,21, 43,58, 50,108, 57,126, 60,122, 63,103, 66,55, 68,12, 71,-26, 77,-66, 84,-51 });
    var upperYaw = track(new float[] { 50,9, 53,19, 58,57, 68,106, 78,130, 84,122, 88,98, 91,43, 93,5, 96,-12, 102,-18 });
    var upperPitch = track(new float[] { 50,3, 57,2, 67,-11, 78,-17, 85,-16, 89,-21, 90,-24, 92,-21, 93,-10, 96,35, 101,60 });
    // 날이 반대편 어깨로 되감기지 않게 왼쪽을 감아 올린다. 투구 위를 넘을 때도 같은 축을 쓴다.
    var cutYaw = track(new float[] { 20,9, 23,20, 27,63, 36,161, 42,204, 45,203, 47,187, 50,127, 53,54, 55,15, 58,-18, 65,-54, 75,-97, 87,-139, 97,-162, 110,-188 });
    var cutPitch = track(new float[] { 20,0, 23,10, 27,51, 36,52, 43,41, 47,34, 52,5, 55,-7, 58,-3, 66,12, 76,23, 87,17, 95,14, 104,28, 110,45, 115,57, 118,84, 120,119, 122,171, 124,194, 127,200, 133,199, 137,195, 148,158 });
    // 일반 보스가 실제로 사용하는 대기 클립에서 진입·회수 기준을 가져온다.
    var idle = AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(folder + "DK_Idle.asset");
    var guard = idle.motionSet.motions[0].motionClip;
    guard.SampleAnimation(go, 0);
    root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    var guardTip = blade.position;
    var guardPosition = pelvis.position;
    var guardRotation = pelvis.rotation;
    var guardChest = chest.rotation;
    var upperBody = new System.Collections.Generic.List<Transform>(trunk);
    upperBody.AddRange(joints);
    var ready = upperBody.ConvertAll(t => t.localRotation);
    var bones = new System.Collections.Generic.List<Transform>(upperBody);
    for (int id = 0; id < (int)HumanBodyBones.LastBone; id++)
    {
        var bone = a.GetBoneTransform((HumanBodyBones)id);
        if (bone && !bones.Contains(bone)) bones.Add(bone);
    }
    using (var hh = new HumanPoseHandler(a.avatar, root))
    foreach (string action in new[] { "Sweep", "Uppercut", "Slam", "Chase", "Advance" })
    {
        bool up = action == "Uppercut", slam = action == "Slam", run = action == "Chase", advance = action == "Advance";
        bool sweep = action == "Sweep";
        string guid = up ? "a854eee385eabee479bcf700fc74e779" : slam ? "4d155ee7d5da4964484abd268ca6817c" :
            run ? "cc7aa6db8da214a479262de7e34e37a0" : "e4a5ef6cadb5b0b4a9bf1294be2bf3ed";
        var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
        if (!source || !source.isHumanMotion) throw new System.InvalidOperationException(guid);
        var travel = run || advance ? AssetDatabase.LoadAssetAtPath<UPlayGround.Combat.BossPatternMotion>(
            trial + (run ? "Motion_dash" : "Motion_sweep") + ".asset") : null;
        System.Func<float,float> distance = f =>
        {
            if (!travel) return 0;
            var part = travel.motionSet.motions[0];
            return travel.forwardTravel.Evaluate((f / 30f - part.ClipStartTime) / part.playbackSpeed);
        };
        int count = Mathf.RoundToInt(source.length * 30) + 1;
        var curves = new System.Collections.Generic.Dictionary<string, float[]>();
        var hp = new HumanPose();
        var contacts = slam ? new[] { 55, 122 } : new[] { up ? 93 : run ? 54 : 68 };
        var spreads = slam ? new[] { .19f, .29f } : new[] { up ? .31f : run ? .32f : .15f };
        var positions = new Vector3[count];
        var rotationsAtFrame = new Quaternion[count, bones.Count];
        float reach = 0;
        for (int frame = 0; frame < count; frame++)
        {
            // 접촉 시각은 고정하고 원본에서 몇 프레임에 몰려 있던 휘두름을 앞뒤로 펼친다.
            float sample = frame, load = 0, drive = 0, settle = 0;
            for (int n = 0; n < contacts.Length; n++)
            {
                float x = frame - contacts[n];
                sample -= x * spreads[n] * Mathf.Exp(-x * x / 144);
                load += ease(x,-27,-10) * (1 - ease(x,-10,0));
                drive += ease(x,-10,1) * (1 - ease(x,2,22));
                settle += ease(x,-2,4) * (1 - ease(x,4,24));
            }

            // 전진·돌진은 시련의 이동 곡선을 그대로 쓴다.
            if (!travel)
            {
                if (up && frame >= 30 && frame <= 118) sample = upperTime.Evaluate(frame);
                if (sweep && frame >= 22 && frame <= 86) sample = sweepTime.Evaluate(frame);
                if (slam && frame >= 55 && frame <= 139) sample = judgeTime.Evaluate(frame);
            }
            float open = sweep ? ease(frame,31,46) * (1 - ease(frame,57,66)) : 0;
            float crouch = up ? ease(frame,45,73) * (1 - ease(frame,86,94)) : 0;
            float cut = slam ? ease(frame,28,45) * (1 - ease(frame,56,72)) : 0;
            float link = slam ? ease(frame,53,65) * (1 - ease(frame,84,106)) : 0;
            float overhead = slam ? ease(frame,95,107) * (1 - ease(frame,114,122)) : 0;
            float crush = slam ? ease(frame,117,125) * (1 - ease(frame,135,157)) : 0;

            // 앞뒤 세 프레임의 회전을 함께 평균해 손목과 어깨의 급변을 줄인다.
            // 가운데 표본을 마지막에 읽어 골반과 손가락은 해당 시각의 자세를 유지한다.
            var torso = Quaternion.identity;
            var gaze = Quaternion.identity;
            float sum = 0;
            foreach (int offset in offsets)
            {
                float weight = Mathf.Exp(-.34f * offset * offset);
                sum += weight;
                source.SampleAnimation(go, Mathf.Clamp((sample + offset) / 30, 0, source.length));
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                torso = Quaternion.Slerp(torso, ribs.rotation * Quaternion.Inverse(neutral[2]), weight / sum);
                gaze = Quaternion.Slerp(gaze, head.rotation * Quaternion.Inverse(neutral[4]), weight / sum);
                for (int i = 0; i < joints.Length; i++)
                    rotations[i] = offset == offsets[0] ? joints[i].localRotation :
                        Quaternion.Slerp(rotations[i], joints[i].localRotation, weight / sum);
            }

            // 발을 디딘 골반과 흉곽의 상대 회전을 제한한다. 전후로 숙여도 방위가 뒤집히지 않게
            // 수직축 비틀림과 나머지 기울기를 분리하고, 골반에서 가슴까지 회전을 나눈다.
            float turnWeight = run ? ease(frame,0,10) : up ? 1 - ease(frame,114,132) : 1;
            float hipYaw = compressYaw(heading(pelvis.rotation * Quaternion.Inverse(basis)), 34) * turnWeight;
            var hipTurn = turnAround(hipYaw);
            float yaw = heading(torso);
            var tilt = Quaternion.Inverse(turnAround(yaw)) * torso;
            float lean = Quaternion.Angle(Quaternion.identity, tilt);
            float chestYaw = hipYaw + compressYaw(Mathf.DeltaAngle(hipYaw, yaw), 40);
            if (!run && !slam && !up)
            {
                float recover = ease(frame,78,108) * (1 - ease(frame,108,119));
                chestYaw = Mathf.Lerp(chestYaw, hipYaw, .42f * recover);
            }
            var body = turnAround(chestYaw) * Quaternion.RotateTowards(Quaternion.identity, tilt, soften(lean, 54));
            // 어깨선으로 공격 방향을 먼저 보여 주고 내려친 상체의 하중은 앞다리가 받는다.
            if (!travel)
            {
                float bow = 8 * crouch + 6 * cut + 10 * link - 8 * overhead + 22 * crush;
                body = Quaternion.AngleAxis(bow, Vector3.right) * body;
            }
            pelvis.rotation = hipTurn * basis;
            spine.rotation = Quaternion.Slerp(hipTurn, body, .26f) * neutral[0];
            chest.rotation = Quaternion.Slerp(hipTurn, body, .61f) * neutral[1];
            ribs.rotation = body * neutral[2];

            // 시선이 공격 방향에 남도록 목과 머리도 함께 푼다.
            float look = heading(gaze);
            float headYaw = chestYaw + soften(Mathf.DeltaAngle(chestYaw, look * .2f), 60);
            var sight = turnAround(headYaw) * Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(turnAround(look)) * gaze, .57f);
            neck.rotation = Quaternion.Slerp(body, sight, .46f) * neutral[3];
            head.rotation = sight * neutral[4];
            for (int i = 0; i < joints.Length; i++)
                joints[i].localRotation = rotations[i];

            if (up)
            {
                // 검끝이 최저점을 지나는 동안 손잡이를 축으로 날만 조금 들어 올린다.
                float lift = 12 * Mathf.Exp(-Mathf.Pow((sample - 90) / 2.6f, 2));
                var axis = Vector3.Cross(blade.position - wrist.position, Vector3.up).normalized;
                // 베고 난 뒤 오른쪽으로 되감기던 날을 머리 위로 빼며 회수한다.
                float rise = ease(frame,93,100) * (1 - ease(frame,100,114));
                float inward = ease(frame,90,96) * (1 - ease(frame,96,111));
                var arc = Quaternion.AngleAxis(32 * rise, Vector3.forward) * turnAround(-15 * inward);
                wrist.rotation = arc * Quaternion.AngleAxis(lift, axis) * wrist.rotation;
            }
            else if (!run)
            {
                // 체중이 앞발에 실린 후에도 날은 관성으로 돌아 나간다.
                float x = frame - contacts[0];
                float carry = ease(x,-3,9) * (1 - ease(x,11,39));
                wrist.rotation = turnAround(-39 * carry) * wrist.rotation;
            }
            if (slam || run)
            {
                float press = run ? 31 * ease(frame,48,57) * (1 - ease(frame,65,99))
                    : 32 * ease(frame,116,125) * (1 - ease(frame,130,151));
                var force = Quaternion.AngleAxis(press, Vector3.right);
                leftArm.rotation = force * leftArm.rotation;
                rightArm.rotation = force * rightArm.rotation;
            }
            if (overhead > 0)
            {
                var raise = Quaternion.AngleAxis(-32 * overhead, Vector3.right);
                leftArm.rotation = raise * leftArm.rotation;
                rightArm.rotation = raise * rightArm.rotation;
            }
            var pos = pelvis.position;
            pos.x = Mathf.Clamp(pos.x * .58f,-.103f,.103f);
            pos.z = pos.z * .45f - .045f * load + .072f * drive;
            pos.y = .912f + (pos.y - .92f) * .3f - .069f * load - (up ? .022f : .082f) * settle;
            if (run)
            {
                pos.y -= .036f * Mathf.Pow(Mathf.Cos((frame-6) * Mathf.PI/8),2) * (1 - ease(frame,30,40));
                pos = Vector3.Lerp(new Vector3(.04f,.903f,0),pos,ease(frame,0,6));
            }
            if (up) pos = Vector3.Lerp(pos,new Vector3(.04f,.903f,0),ease(frame,115,132));
            if (!travel)
            {
                // 선행하는 골반과 뒤따르는 가슴의 무게 이동을 발 디딤에 맞춘다.
                pos.y += .024f * open - .155f * crouch - .103f * cut - .063f * link
                    + .075f * overhead - .105f * crush;
                pos.z += (sweep ? .098f : up ? .074f : .108f) * drive
                    - .042f * crouch + .135f * link + .067f * crush;
            }
            // 대기에서 무기를 꺼내는 동안 어깨가 먼저 움직인다. 회수 때 발을 거둔 뒤 손이 따라온다.
            float enter = sweep ? ease(frame,35,52) : up ? ease(frame,50,71) : ease(frame,20,37);
            float leave = sweep ? ease(frame,78,103) : up ? ease(frame,104,133) : ease(frame,137,165);
            float posing = enter * (1 - leave);
            if (!travel)
            {
                float stance = up ? enter : posing;
                pos = Vector3.Lerp(guardPosition, pos, stance);
                pelvis.rotation = Quaternion.Slerp(guardRotation, pelvis.rotation, stance);
                for (int i = 0; i < upperBody.Count; i++)
                    upperBody[i].localRotation = Quaternion.Slerp(ready[i], upperBody[i].localRotation, posing);
                // 시련 돌진과 연결되는 골반은 고정하고 흉곽만 대기 방향으로 돌린다.
                if (up) chest.rotation = Quaternion.Slerp(chest.rotation, guardChest, leave);
            }
            pelvis.position = pos;
            var ankles = new Vector3[2];
            var turns = new Quaternion[2];
            float drop = 0;
            for (int side = 0; side < 2; side++)
            {
                // 각 걸음의 이륙·착지 프레임과 바닥의 발끝 좌표. 전진은 패턴이 소비한다.
                bool right = side == 0;
                int sign = right ? 1 : -1;
                float z = right ? (travel ? -.115f : .02f) : .205f, lift = 0;
                System.Action<int,int,float,float> step = (start,end,landing,arc) =>
                {
                    var t = Mathf.InverseLerp(start,end,frame);
                    z = Mathf.Lerp(z,landing,Mathf.SmoothStep(0,1,t));
                    lift += arc * Mathf.Pow(Mathf.Sin(t * Mathf.PI),2);
                };
                if (run)
                {
                    z = right ? .27f : -.15f;
                    if (right)
                    {
                        step(6,14,1.66f,.155f);
                        step(22,30,2.92f,.145f);
                        step(39,50,4.28f,.105f);
                    }
                    else
                    {
                        step(0,6,.985f,.125f);
                        step(14,22,2.32f,.15f);
                        step(30,39,3.54f,.122f);
                        step(50,60,3.89f,.065f);
                    }
                }
                else if (advance)
                {
                    if (right) step(45,66,.89f,.115f);
                    else step(66,77,.88f,.082f);
                }
                else
                {
                    int hit = contacts[0];
                    if (right) step(hit - (up ? 11 : slam ? 17 : 14), hit - (up ? 1 : 3), up ? .27f : slam ? .51f : .46f, up ? .075f : .112f);
                    else step(hit-1, hit+10, up ? -.15f : slam ? .018f : -.04f,.061f);
                    if (slam)
                    {
                        if (right) step(99,107,.058f,.072f);
                        else
                        {
                            step(107,119,.57f,.135f);
                            step(140,157,.205f,.056f);
                        }
                    }
                    if (sweep)
                    {
                        if (right) step(86,100,.02f,.063f);
                        else step(78,86,.205f,.049f);
                    }
                }
                float pitch = run ? 27 * ease(distance(frame)-z,0,.29f) * ease(frame,0,5) * (1 - ease(frame,46,55)) : 0;
                var turn = Quaternion.Euler(pitch,sign * 14,0);
                turns[side] = turn;
                var target = new Vector3(sign * .186f,ground + lift + .083f * Mathf.Sin(pitch * Mathf.Deg2Rad),z - distance(frame));
                ankles[side] = target + turn * ankleDelta[side];
                var knee = feet[side].parent;
                var hip = knee.parent;
                float len = Vector3.Distance(knee.position,hip.position) + Vector3.Distance(feet[side].position,knee.position) - .009f;
                var v = hip.position - ankles[side];
                drop = Mathf.Max(drop, v.y - Mathf.Sqrt(Mathf.Max(.01f,len*len - v.x*v.x - v.z*v.z)));
            }
            pelvis.position -= Vector3.up * drop;
            for (int side = 0; side < 2; side++)
            {
                var foot = feet[side];
                var knee = foot.parent;
                var hip = knee.parent;
                hip.localRotation = rest[System.Array.IndexOf(ts,hip)];
                knee.localRotation = rest[System.Array.IndexOf(ts,knee)];
                T(side == 0 ? "ball_r" : "ball_l").localRotation = rest[System.Array.IndexOf(ts,T(side == 0 ? "ball_r" : "ball_l"))];
                var turn = turns[side];
                var ankle = ankles[side];
                int sign = side == 0 ? 1 : -1;
                float a1 = Vector3.Distance(knee.position, hip.position), a2 = Vector3.Distance(foot.position, knee.position);
                Vector3 step = ankle - hip.position;
                float dist = Mathf.Min(a1 + a2 - .003f, step.magnitude);
                reach = Mathf.Max(reach, step.magnitude - dist);
                var normal = step.normalized;
                var bend = Vector3.ProjectOnPlane(new Vector3(sign * .32f, 0, 1), normal).normalized;
                float d = (dist * dist + a1 * a1 - a2 * a2) / (2 * dist);
                var joint = normal * d + bend * Mathf.Sqrt(Mathf.Max(0, a1 * a1 - d * d));
                hip.rotation = Quaternion.FromToRotation(knee.position - hip.position, joint) * hip.rotation;
                knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, normal * dist - joint) * knee.rotation;
                foot.rotation = turn * footRest[side];
            }

            // 목표 방향은 월드 축으로 잡는다. 팔의 원래 굽힘과 손잡이의 장축 회전은 모캡에서 이어 받는다.
            if (!travel)
            {
                float guide;
                Vector3 aim;
                if (sweep)
                {
                    aim = Quaternion.Euler(-(3 + ease(frame,36,53) - 8 * ease(frame,54,65) + 11 * ease(frame,69,80)), sweepYaw.Evaluate(frame), 0) * Vector3.forward;
                    guide = ease(frame,33,38) * (1 - ease(frame,70,82));
                }
                else if (up)
                {
                    aim = Quaternion.Euler(-upperPitch.Evaluate(frame), upperYaw.Evaluate(frame), 0) * Vector3.forward;
                    guide = ease(frame,46,51) * (1 - ease(frame,96,110));
                }
                else
                {
                    aim = Quaternion.Euler(-cutPitch.Evaluate(frame), cutYaw.Evaluate(frame), 0) * Vector3.forward;
                    guide = ease(frame,15,22) * (1 - ease(frame,135,151));
                }
                if (guide > 0)
                {
                    var ray = blade.position - wrist.position;
                    wrist.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(ray, aim), guide) * wrist.rotation;
                }

                // 투구를 비켜 머리 위로 검을 넘긴다. 손잡이 끝을 왼손으로 받친 뒤 회수할 때 놓는다.
                if (slam)
                {
                    float clear = ease(frame,78,92) * (1 - ease(frame,102,113));
                    var target = wrist.position + new Vector3(-.116f * clear, .15f * clear + .135f * overhead, .035f * overhead);
                    placeHand(rightArm, joints[6], wrist, target, ease(frame,76,89) * (1 - ease(frame,115,124)));
                }
                float grip = slam ? 1 - ease(frame,143,158) : up ? 1 - ease(frame,100,114) : 1 - ease(frame,76,98);
                var socket = wrist.TransformPoint(new Vector3(.066f, -.039f, -.114f));
                var support = socket - joints[3].TransformVector(new Vector3(-.066f, .039f, 0));
                placeHand(leftArm, joints[2], joints[3], support, grip * enter);
            }

            positions[frame] = pelvis.position;
            for (int i = 0; i < bones.Count; i++)
                rotationsAtFrame[frame,i] = bones[i].localRotation;
        }

        // 원본 시간에서 보정한 손목 방향과 디딤 시각이 달라질 수 있으므로 재생 시간에서도
        // 상체 회전을 고르게 연결한다. 다리와 골반은 디딘 위치를 유지하고 타격 시에는 폭을 좁힌다.
        for (int frame = 0; frame < count; frame++)
        {
            int near = Mathf.Abs(frame - contacts[0]);
            if (slam) near = Mathf.Min(near, Mathf.Abs(frame - contacts[1]));
            float sigma = Mathf.Lerp(1.1f, 2.2f, ease(near,2,12));
            for (int i = 0; i < bones.Count; i++)
            {
                var q = rotationsAtFrame[frame,i];
                if (!travel && i < upperBody.Count)
                {
                    Vector4 sum = Vector4.zero;
                    for (int j = -6; j <= 6; j++)
                    {
                        var r = rotationsAtFrame[Mathf.Clamp(frame + j,0,count - 1),i];
                        float w = Mathf.Exp(-.5f * j * j / (sigma * sigma));
                        if (Quaternion.Dot(q,r) < 0) w = -w;
                        sum += new Vector4(r.x,r.y,r.z,r.w) * w;
                    }
                    q = new Quaternion(sum.x,sum.y,sum.z,sum.w).normalized;
                }
                bones[i].localRotation = q;
            }
            pelvis.position = positions[frame];

            // 휴머노이드 근육과 양발 IK 목표를 같은 자세에서 기록한다.
            hh.GetHumanPose(ref hp);
            System.Action<string, float> put = (key, val) =>
            {
                if (!curves.ContainsKey(key))
                    curves[key] = new float[count];
                curves[key][frame] = val;
            };
            System.Action<string, Vector3, Quaternion> putPose = (prefix, p, q) =>
            {
                if (frame > 0)
                {
                    float dot = 0;
                    for (int b = 0; b < 4; b++)
                        dot += curves[prefix + "Q." + "xyzw"[b]][frame - 1] * q[b];
                    if (dot < 0)
                        q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                }

                for (int b = 0; b < 4; b++)
                {
                    if (b < 3)
                        put(prefix + "T." + "xyz"[b], p[b]);
                    put(prefix + "Q." + "xyzw"[b], q[b]);
                }
            };
            putPose("Root", hp.bodyPosition, hp.bodyRotation);
            for (int mi = 0; mi < hp.muscles.Length; mi++)
                put(System.Text.RegularExpressions.Regex.Replace(HumanTrait.MuscleName[mi], "^(Left|Right) (Thumb|Index|Middle|Ring|Little) ", "$1Hand.$2."), hp.muscles[mi]);
            foreach (var id in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var limb = a.GetBoneTransform(id);
                object[] args1 =
                {
                    (int)id
                };
                var q = limb.rotation * (Quaternion)postRot.Invoke(a.avatar, args1);
                var p = limb.position + q * (Vector3.right * (float)axisLen.Invoke(a.avatar, args1));
                var inv = Quaternion.Inverse(hp.bodyRotation);
                putPose(id.ToString(), inv * (p / a.humanScale - hp.bodyPosition), inv * q);
            }
        }

        // 손목이 반 바퀴를 지날 때 같은 각도가 -180°와 +180° 양쪽에 기록될 수 있다.
        // 회수 자세에서 거꾸로 풀어, 키 사이 보간에서도 검이 한 바퀴 돌지 않게 한다.
        if (!travel)
        {
            const string twist = "Right Forearm Twist In-Out";
            var valuesToUnwrap = curves[twist];
            int muscle = System.Array.IndexOf(HumanTrait.MuscleName, twist);
            float range = HumanTrait.GetMuscleDefaultMax(muscle);
            if (range <= 0 || !Mathf.Approximately(range, -HumanTrait.GetMuscleDefaultMin(muscle)))
                throw new System.InvalidOperationException("오른팔 비틀림 범위 확인");
            for (int i = count - 2; i >= 0; i--)
            {
                float next = valuesToUnwrap[i + 1];
                valuesToUnwrap[i] = next + Mathf.DeltaAngle(next * range, valuesToUnwrap[i] * range) / range;
            }
        }

        var clip = new AnimationClip
        {
            name = "DarkKnight_Attack_" + action,
            frameRate = 30
        };
        var binds = new EditorCurveBinding[curves.Count];
        var values = new AnimationCurve[curves.Count];
        int index = 0;
        foreach (var pair in curves)
        {
            var vals = pair.Value;
            var keys = new Keyframe[count];
            for (int i = 0; i < count; i++)
            {
                float slope = 15 * (vals[Mathf.Min(count-1,i+1)] - vals[Mathf.Max(0,i-1)]);
                keys[i] = new Keyframe(i/30f, vals[i], slope, slope);
            }
            binds[index] = EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key);
            values[index++] = new AnimationCurve(keys);
        }
        AnimationUtility.SetEditorCurves(clip, binds, values);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
        settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        temporary.Add(clip);
        if (!travel)
        {
            // 일찍 잘린 공격이나 검이 멀리서 튀어나오는 전환을 저장 전에 확인한다.
            var motion = AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(folder + "DK_" + action + ".asset");
            var part = motion.motionSet.motions[0];
            int first = Mathf.RoundToInt(part.ClipStartTime * 120);
            int last = Mathf.RoundToInt(part.ClipEndTime * 120);
            float gap = 0;
            float peak = 0, floorY = float.PositiveInfinity;
            var prev = Vector3.zero;
            for (int i = first; i <= last; i++)
            {
                clip.SampleAnimation(go, i / 120f);
                root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (i == first || i == last) gap = Mathf.Max(gap, Vector3.Distance(guardTip, blade.position));
                if (i > first) peak = Mathf.Max(peak, Vector3.Distance(prev, blade.position) * 120);
                floorY = Mathf.Min(floorY, blade.position.y);
                prev = blade.position;
            }
            sb.AppendLine(action + " 120Hz " + peak + " m/s " + floorY + " m, 대기 전환 " + gap + " m");
            if (peak > 32 || floorY < .05f || gap > .15f)
                throw new System.InvalidOperationException(action + " 검끝 재확인 " + peak + " m/s " + floorY + " m, 대기 전환 " + gap + " m");
        }
        if (!clip.isHumanMotion || Mathf.Abs(clip.length - source.length) > .0001f || reach > .001f)
            throw new System.InvalidOperationException(action + " 길이·발목 범위 확인 " + reach);
    }
    var updated = new System.Collections.Generic.List<UnityEngine.Object>();
    Undo.IncrementCurrentGroup();
    int group = Undo.GetCurrentGroup();
    try
    {
        foreach (var obj in temporary)
        {
            string path = folder + obj.name + ".anim";
            var dest = AssetDatabase.LoadMainAssetAtPath(path);
            if (!dest)
            {
                if (System.IO.File.Exists(path))
                    throw new System.IO.IOException(path);
                AssetDatabase.CreateAsset(obj, path);
                Undo.RegisterCreatedObjectUndo(obj, "흑기사 파생 에셋");
            }
            else
            {
                if (dest.GetType() != obj.GetType() || EditorUtility.IsDirty(dest))
                    throw new System.InvalidOperationException(path);
                Undo.RegisterCompleteObjectUndo(dest, "흑기사 전용 공격");
                updated.Add(dest);
                EditorUtility.CopySerialized(obj, dest);
                EditorUtility.SetDirty(dest);
            }

            sb.AppendLine(obj.name + " " + AssetDatabase.AssetPathToGUID(path));
        }

        foreach (var dest in updated)
            AssetDatabase.SaveAssetIfDirty(dest);
        Undo.CollapseUndoOperations(group);
    }
    catch
    {
        Undo.RevertAllDownToGroup(group);
        foreach (var dest in updated)
            AssetDatabase.SaveAssetIfDirty(dest);
        throw;
    }

    return sb.ToString();
}
finally
{
    foreach (var obj in temporary)
        if (obj && !EditorUtility.IsPersistent(obj))
            UnityEngine.Object.DestroyImmediate(obj);
    pr.Cleanup();
}
