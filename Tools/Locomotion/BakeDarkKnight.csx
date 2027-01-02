// Unity 편집 모드에서 execute_code의 메서드 본문으로 실행한다. 일반·시련 공용 파생 메시 3개와 전용 이동 클립 6개를 갱신한다.
// 구매 원본에서 다시 시작한다. 프리팹의 메시 연결과 모션 슬롯, 보폭은 별도 저작 데이터다.
string folder = "Assets/10.Datas/Actor/Boss/DarkKnight/";
var sb = new System.Text.StringBuilder();
System.Func<string, AnimationClip> clipFor = key =>
{
    if (key.StartsWith("#"))
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(key.Substring(1)));
    return AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(folder + "DK_" + key + ".asset").motionSet.motions[0].motionClip;
};
string art = "Assets/08.Models/Characters/Runtime/Monster/DarkKnight";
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
    var hand = T("hand_r");
    var sw = T("DarkKnight_Sword");
    var glove = T("SKM_DKM_Gauntlets").GetComponent<SkinnedMeshRenderer>();
    System.Action<AnimationClip, float> pose = (cl, t) =>
    {
        cl.SampleAnimation(go, t * cl.length);
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    };
    // 같은 FBX 안의 다른 부품이 선택되지 않도록 로컬 파일 ID까지 대조한다.
    System.Func<string, long, Mesh> sourceMesh = (guid, id) =>
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
        {
            string key;
            long local;
            if (obj is Mesh && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out key, out local) && local == id)
                return (Mesh)obj;
        }

        throw new System.InvalidOperationException(guid);
    };
    string model = "45b20ed5984dab54899b71c58062e7d4";
    glove.sharedMesh = sourceMesh(model, -1694713040692203506L);
    sw.GetComponent<MeshFilter>().sharedMesh = sourceMesh("6ba691e2987184349a605184c3c1ff83", -5103810517169839786L);
    T("SKM_DKM_Cloth").GetComponent<SkinnedMeshRenderer>().sharedMesh = sourceMesh(model, 1093965901100057162L);
    // 손잡이 중앙에서만 지름을 줄이고, 가드와 검날, 잔상 소켓은 보존한다.
    var socket = sw.GetComponent<MeshFilter>();
    var sword = UnityEngine.Object.Instantiate(socket.sharedMesh);
    sword.name = "DarkKnight_Sword";
    var sv = sword.vertices;
    for (int ix = 0; ix < sv.Length; ix++)
    {
        var p = sv[ix];
        float blend = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.069f, .105f, Mathf.Abs(p.z)));
        float size = Mathf.Lerp(1f, .78f, blend);
        p.x *= size;
        p.y *= size;
        sv[ix] = p;
    }

    sword.vertices = sv;
    socket.sharedMesh = sword;
    temporary.Add(sword);
    // 손가락 관절을 손잡이 둘레에 감은 뒤 오른손 장갑의 해당 부분만 손바닥 기준으로 굽는다.
    var center = sw.localPosition;
    System.Action<Transform, Vector3, Vector3> aim = (bone, axis, goal) =>
    {
        bone.rotation = Quaternion.FromToRotation(axis, hand.TransformDirection(goal)) * bone.rotation;
    };
    int j = 0;
    foreach (var finger in new[] { "index", "middle", "ring", "pinky", "thumb" })
    {
        var f1 = T(finger + "_01_r");
        var f2 = T(finger + "_02_r");
        var f3 = T(finger + "_03_r");
        var axisEnd = f3.InverseTransformDirection(hand.TransformDirection(finger == "thumb" ? new Vector3(24, -5, 0) : new Vector3(13, -18, 1)));
        if (finger != "thumb")
        {
            var meta = f1.parent;
            var v = hand.InverseTransformDirection(f1.position - meta.position);
            aim(meta, f1.position - meta.position, new Vector3(v.x, new[] { -.012f, -.012f, -.015f, -.021f }[j], v.z));
            aim(f1, f2.position - f1.position, new Vector3(new[] { .008f, -.002f, .004f, .013f }[j], -.035f, new[] { .004f, 0, -.002f, -.004f }[j]));
            aim(f2, f3.position - f2.position, new Vector3(-.020f, -.021f, 0));
            aim(f3, f3.TransformDirection(axisEnd), new Vector3(-.026f, .010f, 0));
        }
        else
        {
            aim(f1, f2.position - f1.position, new Vector3(.027f, -.027f, .021f));
            aim(f2, f3.position - f2.position, new Vector3(.019f, -.026f, -.008f));
            aim(f3, f3.TransformDirection(axisEnd), new Vector3(.025f, -.008f, -.019f));
        }

        j++;
    }

    var gauntlet = UnityEngine.Object.Instantiate(glove.sharedMesh);
    gauntlet.name = "DarkKnight_SwordGauntlets";
    var bm = new Mesh();
    glove.BakeMesh(bm);
    var weights = gauntlet.boneWeights;
    var gv = gauntlet.vertices;
    var gn = gauntlet.normals;
    var gt = gauntlet.tangents;
    var bv = bm.vertices;
    var bn = bm.normals;
    var bt = bm.tangents;
    var bones = glove.bones;
    int hi = System.Array.IndexOf(bones, hand);
    var toHand = hand.worldToLocalMatrix * glove.transform.localToWorldMatrix;
    var fromHand = gauntlet.bindposes[hi].inverse;
    int touched = 0, inside = 0;
    for (int i = 0; i < weights.Length; i++)
    {
        var w = weights[i];
        if (!bones[w.boneIndex0].IsChildOf(hand) && !(w.weight1 > 0 && bones[w.boneIndex1].IsChildOf(hand)) && !(w.weight2 > 0 && bones[w.boneIndex2].IsChildOf(hand)) && !(w.weight3 > 0 && bones[w.boneIndex3].IsChildOf(hand)))
            continue;
        Vector3 h = toHand.MultiplyPoint3x4(bv[i]);
        if (h.x < .013f)
            continue;
        Vector3 rad = h - center;
        rad.z = 0;
        if (rad.magnitude < .0228f)
        {
            inside++;
            h += rad.normalized * (.0228f - rad.magnitude);
        }

        var digitName = bones[w.boneIndex0].name;
        if (digitName.Contains("_03_r") && !digitName.StartsWith("thumb"))
        {
            float curl = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.053f, -.074f, h.y));
            h = center + Quaternion.AngleAxis(-15f * curl, Vector3.forward) * (h - center);
        }

        gv[i] = fromHand.MultiplyPoint3x4(h);
        gn[i] = fromHand.MultiplyVector(toHand.MultiplyVector(bn[i])).normalized;
        if (bt.Length > 0)
        {
            Vector3 tv = fromHand.MultiplyVector(toHand.MultiplyVector(bt[i])).normalized;
            gt[i] = new Vector4(tv.x, tv.y, tv.z, bt[i].w);
        }

        weights[i] = new BoneWeight
        {
            boneIndex0 = hi,
            weight0 = 1f
        };
        touched++;
    }

    gauntlet.vertices = gv;
    gauntlet.normals = gn;
    gauntlet.tangents = gt;
    gauntlet.boneWeights = weights;
    gauntlet.RecalculateBounds();
    glove.sharedMesh = gauntlet;
    sb.AppendLine("오른손 정점 " + touched + ", 손잡이 보정 " + inside);
    UnityEngine.Object.DestroyImmediate(bm);
    temporary.Add(gauntlet);
    // 허리 고정부는 유지하고 앞 장식과 옆판은 각각 가까운 허벅지에 연결한다.
    var skirt = T("SKM_DKM_Cloth").GetComponent<SkinnedMeshRenderer>();
    var panels = UnityEngine.Object.Instantiate(skirt.sharedMesh);
    panels.name = "DarkKnight_Waistcloth";
    var pv = panels.vertices;
    var pw = panels.boneWeights;
    var ids = System.Array.ConvertAll(skirt.bones, z1 => z1.name);
    int ir = System.Array.IndexOf(ids, "thigh_r"), il = System.Array.IndexOf(ids, "thigh_l"), ip = System.Array.IndexOf(ids, "pelvis");
    var shape = skirt.transform.localToWorldMatrix;
    if (ir < 0 || il < 0 || ip < 0) throw new System.InvalidOperationException("옷자락 바인드 본 누락");
    int changed = 0;
    for (int pi = 0; pi < pv.Length; pi++)
    {
        var p = shape.MultiplyPoint3x4(pv[pi]);
        float depth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.005f, .785f, p.y));
        if (depth <= 0)
            continue;
        float front = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.008f, .13f, p.z));
        float side = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.052f, .165f, Mathf.Abs(p.x)));
        float spread = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.797f, .572f, p.y));
        float factor = (.38f + .58f * side + .51f * front * (1 - side)) * depth;
        float right = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.084f, .084f, p.x));
        float lead = factor * Mathf.Max(right, 1 - right), other = factor - lead;
        var w = new BoneWeight
        {
            boneIndex0 = ip,
            weight0 = 1 - factor,
            boneIndex1 = right > .5f ? ir : il,
            weight1 = lead,
            boneIndex2 = right > .5f ? il : ir,
            weight2 = other
        };
        if (lead > 1 - factor)
        {
            w.boneIndex0 = w.boneIndex1;
            w.boneIndex1 = ip;
            w.weight0 = lead;
            w.weight1 = 1 - factor;
        }

        pw[pi] = w;
        p.x *= 1 + depth * (.095f + .065f * spread);
        p.z += depth * (front * (.050f + .028f * spread) - Mathf.Max(0, -p.z) * .18f);
        pv[pi] = shape.inverse.MultiplyPoint3x4(p);
        changed++;
    }

    panels.vertices = pv;
    panels.boneWeights = pw;
    panels.RecalculateBounds();
    skirt.sharedMesh = panels;
    sb.AppendLine("옷자락 정점 " + changed + " / " + pv.Length);
    temporary.Add(panels);
    // 갑주 자세는 대기에서 잇고, 전사·대검 동작의 골반 회전에 각 걸음의 디딤과 회수를 맞춘다.
    var pelvis = T("pelvis");
    var chest = a.GetBoneTransform(HumanBodyBones.UpperChest) ?? a.GetBoneTransform(HumanBodyBones.Chest);
    var spine = new[]
    {
        a.GetBoneTransform(HumanBodyBones.Spine),
        a.GetBoneTransform(HumanBodyBones.Chest),
        chest
    };
    var rFoot = T("foot_r");
    var lFoot = T("foot_l");
    var footRest = new[]
    {
        rFoot.rotation,
        lFoot.rotation
    };
    var ankleDelta = new[]
    {
        rFoot.position - T("ball_r").position,
        lFoot.position - T("ball_l").position
    };
    var ground = T("ball_r").position.y + .005f;
    var baseHip = pelvis.rotation;
    var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var axisLen = typeof(Avatar).GetMethod("GetAxisLength", flags);
    var postRot = typeof(Avatar).GetMethod("GetPostRotation", flags);
    pose(clipFor("Idle"), .15f);
    var still = System.Array.ConvertAll(ts, x => x.localRotation);
    var guard = chest.rotation;
    var gaze = T("head").rotation;
    var leftArm = T("upperarm_l");
    var rightArm = T("upperarm_r");
    var leftFore = T("lowerarm_l");
    var rightFore = T("lowerarm_r");
    using (var hh = new HumanPoseHandler(a.avatar, root))
    {
        for (int gait = 0; gait < 6; gait++)
        {
            bool walk = gait == 0 || gait > 2, fast = gait == 2, back = gait == 3, lateral = gait >= 4;
            string gaitName = new[] { "Walk", "Run", "Sprint", "Walk_B", "Walk_L", "Walk_R" }[gait];
            // 전진 3종은 전사·대검 원본, 나머지는 보스의 후진·좌우 원본에서 읽는다.
            var motion = clipFor(new[]
            {
                "#a86a84f5445f38347802fbad1abded6c",
                "#589c3ff70fa93e443938e7b8615024d2",
                "#71e29fef64e545e4e99797d012a3abb1",
                "#c278a69be6992454cbadcc1cb14d71a7",
                "#58c2a688744f0b84c8fd5e5056520184",
                "#3062f6804da6d874e962c25009cb89cf"
            }[gait]);
            float seconds = new[] { 1.12f, .76f, .60f, 1.12f, .95f, .95f }[gait];
            float pace = new[] { 1.56f, 3.9f, 5.72f, 1.39f, 1.31f, 1.31f }[gait];
            float stance = new[] { .455f, .255f, .211f, .45f, .44f, .44f }[gait];
            int count = walk ? 46 : fast ? 36 : 42;
            var curves = new System.Collections.Generic.Dictionary<string, float[]>();
            var hp = new HumanPose();
            float reach = 0;
            for (int frame = 0; frame < count; frame++)
            {
                float time = (float)frame / count;
                pose(motion, Mathf.Repeat(time + (walk ? .50f : fast ? .63f : .55f), 1));
                float t = time * Mathf.PI * 2;
                float load = Mathf.Cos(2 * t - (walk ? .15f : .85f));
                // 원본의 골반 회전과 기울기만 받아 검을 뻗는 팔의 반동을 줄인다.
                var across = T("thigh_r").position - T("thigh_l").position;
                float yaw = Mathf.DeltaAngle(0, Mathf.Atan2(-across.z, across.x) * Mathf.Rad2Deg);
                var original = pelvis.position;
                var roll = Mathf.Clamp(across.y * 130, -4f, 4f);
                float height = lateral ? .858f + .012f * load : walk ? .900f + .023f * load : fast ? .858f - .037f * load : .866f - .030f * load;
                pelvis.position = new Vector3((walk ? .031f : .019f) * Mathf.Cos(t - .15f) + original.x * .18f, height, (walk ? .025f : .019f) + .009f * Mathf.Sin(2 * t));
                pelvis.rotation = Quaternion.Euler(walk ? 2f : fast ? 11f : 7f, lateral ? (-13 + 4 * Mathf.Sin(t)) : Mathf.Clamp(yaw, -14, 14) * .38f + (back ? -6 : walk ? 7 : 10) * Mathf.Sin(t), roll * .55f) * baseHip;
                var oldChest = chest.rotation;
                float swing = Mathf.Sin(t + .5f) * (lateral ? .32f : back ? -.65f : 1);
                var aimed = Quaternion.Euler((walk ? 3 : fast ? 19 : 13) + (walk ? 1 : 2) * Mathf.Cos(t * 2 - .3f), -(walk ? 6 : 9) * swing, (walk ? 1.3f : 2.8f) * Mathf.Sin(t - .4f)) * guard;
                var adjust = aimed * Quaternion.Inverse(oldChest);
                var oldSpine = System.Array.ConvertAll(spine, bn1 => bn1.rotation);
                for (int h = 0; h < 3; h++)
                    spine[h].rotation = Quaternion.Slerp(Quaternion.identity, adjust, (h + 1) / 3f) * oldSpine[h];
                for (int h = 0; h < ts.Length; h++)
                    if (ts[h] != chest && ts[h].IsChildOf(chest))
                        ts[h].localRotation = still[h];
                T("head").rotation = Quaternion.Euler(walk ? 2 : 6, -1.8f * swing, 0) * gaze;
                leftArm.rotation = Quaternion.Euler((walk ? 13 : fast ? 30 : 24) * swing + (walk ? 5 : 4), 0, 10) * leftArm.rotation;
                leftFore.rotation = Quaternion.Euler(walk ? -14 : -34 + 8 * swing, 0, 0) * leftFore.rotation;
                rightArm.rotation = Quaternion.Euler(-(walk ? 5 : 9) * swing + (walk ? 1 : 4), 0, walk ? 5 : 9) * rightArm.rotation;
                rightFore.rotation = Quaternion.Euler(walk ? -8 : -19, 0, 0) * rightFore.rotation;
                var lh = T("hand_l");
                lh.rotation = Quaternion.Euler(-13, 0, 0) * lh.rotation;
                foreach (var digit in new[] { "index", "middle", "ring", "pinky" })
                {
                    for (int jointIndex = 1; jointIndex <= 3; jointIndex++)
                    {
                        var seg = T(digit + "_0" + jointIndex + "_l");
                        seg.rotation = Quaternion.AngleAxis(-(walk ? .82f : 1.1f) * (jointIndex == 2 ? 39 : 21), lh.forward) * seg.rotation;
                    }
                }

                var direction = Quaternion.Euler((walk ? 18 : fast ? 12 : 15) + (walk ? 2 : 3) * Mathf.Sin(t - .6f) + 1.5f * Mathf.Cos(2 * t), (walk ? 12 : 17) + 4.5f * swing, 0) * Vector3.forward;
                hand.rotation = Quaternion.FromToRotation(sw.forward, direction) * hand.rotation;
                // 지지 중에는 진행 거리만큼 발끝을 뒤로 보내고 두 관절로 발목에 맞춘다.
                for (int side = 0; side < 2; side++)
                {
                    int sign = side == 0 ? 1 : -1;
                    var foot = side == 0 ? rFoot : lFoot;
                    var knee = foot.parent;
                    var hip = knee.parent;
                    float phase = Mathf.Repeat(time + side * .5f + stance * .5f, 1);
                    float air = Mathf.Clamp01((phase - stance) / (1 - stance));
                    float lift = Mathf.Sin(Mathf.PI * air);
                    float sweep = Mathf.SmoothStep(0, 1, air);
                    float stride = pace * seconds;
                    float z = .147f + (stance * .5f - phase + sweep) * stride;
                    z -= (walk ? .033f : fast ? .123f : .109f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.4f, 1, air)), 2);
                    z -= (walk ? .012f : .084f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.665f, 1, air)), 2);
                    float y = ground + lift * lift * (walk ? .072f : fast ? .26f : .197f) * (1 + .34f * Mathf.Cos(Mathf.PI * air));
                    float rollOff = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(stance * .66f, stance, phase));
                    float pitch = (walk ? 21 : fast ? 40 : 35) * rollOff * (1 - Mathf.SmoothStep(0, 1, air * 1.8f)) + lift * lift * (walk ? 13 : 32) * (1 - air);
                    float heel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, .90f, air)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.90f, 1f, air)));
                    pitch -= heel * (4);
                    if (back || lateral)
                        pitch = lift * lift * 12;
                    var turn = Quaternion.Euler(pitch, sign * (walk ? 7 : 4), 0);
                    var target = new Vector3(sign * ((walk ? .145f : .10f) + .025f * lift * lift), y + Mathf.Sin(pitch * Mathf.Deg2Rad) * .045f, z);
                    if (back)
                        target.z = .294f - target.z;
                    if (lateral)
                    {
                        target.x = sign * .234f + (gait == 4 ? -1 : 1) * (z - .147f);
                        target.z = .147f - sign * .113f;
                        target.y = ground + lift * lift * .062f;
                    }

                    var ankle = target + turn * ankleDelta[side];
                    float a1 = Vector3.Distance(knee.position, hip.position), a2 = Vector3.Distance(foot.position, knee.position);
                    Vector3 step = ankle - hip.position;
                    float dist = Mathf.Min(a1 + a2 - .003f, step.magnitude);
                    reach = Mathf.Max(reach, step.magnitude - dist);
                    var normal = step.normalized;
                    var bend = Vector3.ProjectOnPlane(new Vector3(sign * (walk ? .26f : .16f), 0, 1), normal).normalized;
                    float d = (dist * dist + a1 * a1 - a2 * a2) / (2 * dist);
                    var joint = normal * d + bend * Mathf.Sqrt(Mathf.Max(0, a1 * a1 - d * d));
                    hip.rotation = Quaternion.FromToRotation(knee.position - hip.position, joint) * hip.rotation;
                    knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, normal * dist - joint) * knee.rotation;
                    foot.rotation = turn * footRest[side];
                }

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
                foreach (var id in new[]
                {
                    HumanBodyBones.LeftFoot,
                    HumanBodyBones.RightFoot
                }

                )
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

            var clip = new AnimationClip
            {
                name = "DarkKnight_Stride_" + gaitName,
                frameRate = 60
            };
            // 양 끝의 기울기까지 감아 반복 경계가 튀지 않게 한다.
            var binds = new EditorCurveBinding[curves.Count];
            var values = new AnimationCurve[curves.Count];
            int index = 0;
            foreach (var pair in curves)
            {
                var vals = pair.Value;
                var keys = new Keyframe[count + 1];
                float dt = seconds / count;
                for (int b = 0; b <= count; b++)
                {
                    float slope = (vals[(b + 1) % count] - vals[(b + count - 1) % count]) / (2 * dt);
                    keys[b] = new Keyframe(b == count ? seconds : b * dt, vals[b % count], slope, slope);
                }

                binds[index] = EditorCurveBinding.FloatCurve("", typeof(Animator), pair.Key);
                values[index++] = new AnimationCurve(keys);
            }

            AnimationUtility.SetEditorCurves(clip, binds, values);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlendOrientation = settings.loopBlendPositionY = settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = settings.keepOriginalPositionY = settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            temporary.Add(clip);
            sb.AppendLine(gaitName + " 발목 목표 보정 상한 " + reach + " 휴머노이드 " + clip.isHumanMotion);
        }
    }

    // 생성이 끝나기 전에 대상 파일을 수정하지 않는다.
    if (temporary.Count != 9)
        throw new System.InvalidOperationException();
    var updated = new System.Collections.Generic.List<UnityEngine.Object>();
    Undo.IncrementCurrentGroup();
    int group = Undo.GetCurrentGroup();
    try
    {
        if (!AssetDatabase.IsValidFolder(art))
            AssetDatabase.CreateFolder("Assets/08.Models/Characters/Runtime/Monster", "DarkKnight");
        foreach (var obj in temporary)
        {
            string path = obj is Mesh ? art + "/" + obj.name + ".asset" : folder + obj.name + ".anim";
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
                Undo.RegisterCompleteObjectUndo(dest, "흑기사 전용 동작과 장비");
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
