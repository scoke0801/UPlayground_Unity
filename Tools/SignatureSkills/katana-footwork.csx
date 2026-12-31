// Unity execute_code에서 편집 모드로 실행한다. 기본은 프리뷰이며 save를 true로 바꿔 반영한다.
// 구매 클립과 라온의 무기 트랙을 보존하고 카타나 기술의 파생 클립만 갱신한다.
if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed)
    throw new InvalidOperationException("정상 편집 모드가 필요합니다.");

bool save = false;
const string motions = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Signature/Katana_";
const string folder = "Assets/07.Animations/Player/Signature/Katana/";
var names = new[] { "Iai", "Rush", "Shatter", "Storm" };
var sources = new[] { "4c34632e04906e14e8e4cf2b71237374", "81e073fa2fefb6f4aa9d9dbf0cd3e5d8",
                      "4c65deccf1a6de44ca796b574d2e5000", "eb68fa5197dcf4646ab82dde8c909224" };
var log = new System.Text.StringBuilder();
var outputs = new List<AnimationClip>();
var sets = new List<UPlayGround.Animation.MotionSetAsset>();
var mesh = new Mesh();
var verts = new List<Vector3>();
var go = PrefabUtility.LoadPrefabContents("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab");
try
{
    go.SetActive(true);
    var anim = go.GetComponent<Animator>();
    anim.enabled = true;
    anim.applyRootMotion = true;
    anim.fireEvents = false;
    anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    anim.runtimeAnimatorController = null;
    anim.Rebind();
    var tr = anim.transform;
    var hips = anim.GetBoneTransform(HumanBodyBones.Hips);
    var boots = go.GetComponentsInChildren<SkinnedMeshRenderer>()
        .Where(b => b.name == "04_Boot" || b.name == "04_Boot_R").ToArray();
    if (boots.Length != 2) throw new Exception("장화 메시를 확인하세요.");
    Func<float> sole = () =>
    {
        float height = float.MaxValue;
        foreach (var boot in boots)
        {
            boot.BakeMesh(mesh);
            mesh.GetVertices(verts);
            var local = tr.worldToLocalMatrix * boot.localToWorldMatrix;
            for (int v = 0; v < verts.Count; v++)
                height = Mathf.Min(height, local.MultiplyPoint3x4(verts[v]).y);
        }
        return height;
    };
    // 좌표 원점과 애니메이터의 누적 이동을 분리하고 신발 밑창을 직접 잰다.
    Func<AnimationClip,float,float,int,float[]> sample = (clip, begin, end, steps) =>
    {
        var graph = UnityEngine.Playables.PlayableGraph.Create("카타나 접지");
        try
        {
            graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
            var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "표본", anim);
            var playable = UnityEngine.Animations.AnimationClipPlayable.Create(graph, clip);
            playable.SetApplyFootIK(clip.name == "Katana_Storm_Footwork");
            UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, playable);
            graph.Play();
            UnityEngine.Playables.PlayableExtensions.SetTime(playable, begin);
            graph.Evaluate(0);
            float[] y = new float[steps + 1];
            float path = 0;
            Vector3 delta = Vector3.zero;
            var info = new System.Text.StringBuilder();
            for (int i = 0; i <= steps; i++)
            {
                tr.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (i > 0)
                {
                    graph.Evaluate((end - begin) / steps);
                    var dp = Vector3.ProjectOnPlane(anim.deltaPosition, Vector3.up);
                    delta += dp;
                    path += dp.magnitude;
                }
                y[i] = sole();
                if (i % (steps / 10) == 0)
                    info.Append(y[i].ToString("F3") + " ");
            }
            log.AppendLine(clip.name + " 발 " + info + " 범위 " + y.Min().ToString("F3") + "~" + y.Max().ToString("F3")
                + " 경로 " + path.ToString("F3") + " 변위 " + delta.ToString("F3") + " 종료 골반 " + tr.InverseTransformPoint(hips.position).ToString("F3"));
            return y;
        }
        finally { graph.Destroy(); }
    };

    for (int k = 0; k < names.Length; k++)
    {
        string id = names[k];
        var asset = AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(motions + id + ".asset");
        var motion = asset.motionSet.motions.Single();
        var input = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(sources[k])).OfType<AnimationClip>()
            .Single(c => !c.name.StartsWith("__") && c.humanMotion);
        var copy = UnityEngine.Object.Instantiate(input);
        copy.name = "Katana_" + id + "_Footwork";
        outputs.Add(copy);
        sets.Add(asset);
        var path = folder + copy.name + ".anim";
        if (motion.motionClip != input && AssetDatabase.GetAssetPath(motion.motionClip) != path)
            throw new Exception(id + " 원본 연결 변경");
        float start = motion.ClipStartTime, stop = motion.ClipEndTime;
        var st = AnimationUtility.GetAnimationClipSettings(copy);
        var bindings = AnimationUtility.GetCurveBindings(copy);
        Func<string,EditorCurveBinding> binding = name => bindings.Single(b => b.type == typeof(Animator) && b.path == "" && b.propertyName == name);
        Func<string,AnimationCurve> read = name => AnimationUtility.GetEditorCurve(input, binding(name));
        Action<string,AnimationCurve> write = (name, curve) => AnimationUtility.SetEditorCurve(copy, binding(name), curve);
        sample(input, start, stop, 60);
        if (id == "Iai")
        {
            // 1.24~1.36초의 베기 안에서 통과한다. 몸과 실제 이동에 똑같은 변위를 주어 납도 후 잔여 오프셋을 없앤다.
            foreach (var name in new[] { "MotionT.z", "RootT.z" })
            {
                float z = read(name).Evaluate(start);
                float endZ = z + 3.2f / anim.humanScale;
                write(name, new AnimationCurve(new Keyframe(0, z), new Keyframe(1.245f, z),
                    new Keyframe(1.35f, endZ), new Keyframe(input.length, endZ)));
            }
        }
        else if (id == "Storm")
        {
            // 수평 이동을 잠근 뒤 검집에 맞춰 상체를 다시 잡는다.
            foreach (var name in new[] { "RootT.x", "RootT.z" })
                write(name, AnimationCurve.Constant(0, input.length, 0));
            st.loopBlendPositionXZ = true;
            st.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(copy, st);

            // 3타 회수부터 마지막 발도까지 일섬의 상체 준비 자세를 섞는다.
            // 검집은 골반에 있으므로 상체의 회전을 바꾼 뒤에도 원래 골반 방향을 보존한다.
            var ready = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(sources[0])).OfType<AnimationClip>()
                .Single(c => !c.name.StartsWith("__") && c.humanMotion);
            var turns = new[] { "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            var rot = turns.Select(read).ToArray();
            const int first = 89, last = 180;
            int keyCount = Mathf.RoundToInt(input.length * input.frameRate) + 1;
            float fps = input.frameRate;
            if (!Mathf.Approximately(fps, 60)) throw new Exception("음양참 원본 프레임 속도가 바뀌었습니다.");
            Func<Pose[]> pelvis = () =>
            {
                var graph = UnityEngine.Playables.PlayableGraph.Create("발도 기준 골반");
                try
                {
                    graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                    var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "골반", anim);
                    var ac = UnityEngine.Animations.AnimationClipPlayable.Create(graph, copy);
                    ac.SetApplyFootIK(false);
                    UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, ac);
                    graph.Play();
                    var result = new Pose[last - first + 1];
                    for (int f = first; f <= last; f++)
                    {
                        UnityEngine.Playables.PlayableExtensions.SetTime(ac, f / fps);
                        graph.Evaluate(0);
                        result[f - first] = new Pose(tr.InverseTransformPoint(hips.position), Quaternion.Inverse(tr.rotation) * hips.rotation);
                    }
                    return result;
                }
                finally { graph.Destroy(); }
            };
            var before = pelvis();
            var parts = new[] { "Spine ", "Chest ", "UpperChest ", "Neck ", "Head ", "Left Shoulder ", "Right Shoulder ",
                    "Left Arm ", "Right Arm ", "Left Forearm ", "Right Forearm ", "Left Hand ", "Right Hand " };
            var upper = bindings.Where(b => b.type == typeof(Animator) && b.path == "" && parts.Any(prefix => b.propertyName.StartsWith(prefix, StringComparison.Ordinal))).ToArray();
            var muscles = upper.ToList();
            var edited = new List<AnimationCurve>();
            if (upper.Length != 33 || upper.Concat(turns.Select(binding)).Any(b => AnimationUtility.GetEditorCurve(input, b).length != keyCount))
                throw new Exception("상체나 회전 곡선의 구성이 바뀌었습니다.");
            foreach (var b in upper)
            {
                // 앉아서 뽑던 일섬보다 허리를 세워 손잡이가 턱밑을 지나갈 공간을 남긴다.
                float lift = b.propertyName == "Spine Front-Back" ? .43f :
                    b.propertyName == "Chest Front-Back" ? .32f :
                    b.propertyName == "UpperChest Front-Back" ? .65f : 0;
                var guide = AnimationUtility.GetEditorCurve(ready, b);
                var curve = read(b.propertyName);
                var keys = curve.keys;
                for (int j = first + 1; j < last; j++)
                {
                    float frame = keys[j].time * fps;
                    float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(106, 117, frame)) *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(138, 135, frame));
                    float time = Mathf.Lerp(1.075f, 1.24f, Mathf.InverseLerp(115, 128, frame)) +
                        .059f * Mathf.InverseLerp(128, 135, frame);
                    float posture = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(102, 110, frame)) *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(138, 131, frame));
                    keys[j].value = Mathf.Lerp(keys[j].value, guide.Evaluate(time), blend) + lift * posture;
                }
                curve.keys = keys;
                edited.Add(curve);
            }
            // 3타를 끝내며 디딘 자세에서 양쪽 무릎의 굽힘 방향을 잡는다.
            // 회전 베기 원본의 안쪽 비틀림이 발도 준비 자세까지 넘어가지 않도록 한다.
            Func<int, float> stance = f => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(first, 101, f)) *
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(last, 168, f));
            const int planted = 104;
            foreach (var leg in new[] { "Left ", "Right " })
            {
                foreach (var muscle in new[] { "Upper Leg Front-Back", "Upper Leg In-Out", "Upper Leg Twist In-Out",
                    "Lower Leg Stretch", "Lower Leg Twist In-Out", "Foot Up-Down", "Foot Twist In-Out", "Toes Up-Down" })
                {
                    var b = binding(leg + muscle);
                    var c = read(b.propertyName);
                    var keys = c.keys;
                    if (keys.Length != keyCount) throw new Exception("음양참 하체 키 재확인");
                    float value = keys[planted].value;
                    // 앞무릎은 발가락이 가리키는 방향으로 굽힌다.
                    if (b.propertyName == "Right Upper Leg Twist In-Out") value += .085f;
                    // 지면 보정이 풀려도 뒷발 발등이 지면을 파고들지 않게 발목 자체를 편다.
                    if (b.propertyName == "Left Foot Up-Down") value = -.57f;
                    if (b.propertyName == "Left Lower Leg Twist In-Out") value = .17f;
                    if (b.propertyName == "Left Foot Twist In-Out") value = -.28f;
                    for (int f = first + 1; f < last; f++)
                        keys[f].value = Mathf.Lerp(keys[f].value, value, stance(f));
                    c.keys = keys;
                    edited.Add(c);
                    muscles.Add(b);
                }
            }
            AnimationUtility.SetEditorCurves(copy, muscles.ToArray(), edited.ToArray());
            var after = pelvis();
            var adjusted = turns.Select(read).ToArray();
            for (int f = first + 1; f < last; f++)
            {
                float t = f / fps;
                var orig = new Quaternion(rot[0][f].value, rot[1][f].value, rot[2][f].value, rot[3][f].value);
                var q = before[f - first].rotation * Quaternion.Inverse(after[f - first].rotation) * orig;
                if (Quaternion.Dot(orig, q) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                for (int axis = 0; axis < 4; axis++)
                {
                    var c = adjusted[axis];
                    if (Mathf.Abs(c[f].time - t) > .0001f) throw new Exception("회전 키 재확인");
                    c.MoveKey(f, new Keyframe(c[f].time, q[axis]));
                }
            }
            foreach (var c in edited.Concat(adjusted))
                for (int f = first + 1; f < last; f++) c.SmoothTangents(f, 0);
            AnimationUtility.SetEditorCurves(copy, muscles.Concat(turns.Select(binding)).ToArray(), edited.Concat(adjusted).ToArray());
            // 휴머노이드의 무게중심 변화만 상쇄한다. 이동량은 계속 0이고 골반과 검집은 원래 위치에 남는다.
            var center = pelvis();
            var axes = new[] { "RootT.x", "RootT.y", "RootT.z" };
            for (int axis = 0; axis < 3; axis++)
            {
                var curve = read(axes[axis]);
                var keys = curve.keys;
                if (keys.Length != keyCount) throw new Exception("골반 위치 키 재확인");
                for (int j = 0; j < keys.Length; j++)
                {
                    if (axis != 1) keys[j] = new Keyframe(keys[j].time, 0);
                    if (j <= first || j >= last) continue;
                    keys[j].value += (before[j - first].position - center[j - first].position)[axis] / anim.humanScale;
                }
                curve.keys = keys;
                for (int j = first + 1; j < last; j++) curve.SmoothTangents(j, 0);
                write(axes[axis], curve);
            }
            // 발 IK 좌표는 휴머노이드의 몸통 기준이므로 상체 회전과 중심 보정을 거꾸로 적용한다.
            var height = read("RootT.y");
            Func<int,Quaternion> rootAt = f => new Quaternion(rot[0][f].value, rot[1][f].value, rot[2][f].value, rot[3][f].value);
            var limbBindings = new List<EditorCurveBinding>();
            var limbCurves = new List<AnimationCurve>();
            foreach (var side in new[] { "LeftFoot", "RightFoot" })
            {
                var goals = new[] { "T.x", "T.y", "T.z", "Q.x", "Q.y", "Q.z", "Q.w" }.Select(s => binding(side + s)).ToArray();
                var curves = goals.Select(b => AnimationUtility.GetEditorCurve(input, b)).ToArray();
                if (curves.Any(c => c.length != keyCount)) throw new Exception("발 위치와 회전 키 재확인");
                // 3타 뒤 두 발이 향할 방향과 바닥 위치를 모델 공간에서 정한다.
                bool front = side == "RightFoot";
                int refKey = front ? planted : 121;
                var footRotation = new Quaternion(curves[3][refKey].value, curves[4][refKey].value, curves[5][refKey].value, curves[6][refKey].value);
                var plantedRotation = Quaternion.AngleAxis(front ? 31 : 85, Vector3.up) * rootAt(refKey) * footRotation;
                var plantedPosition = front ? new Vector3(.255f, .055f, .35f) : new Vector3(-.205f, .094f, -.445f);
                for (int f = first + 1; f < last; f++)
                {
                    var local = new Vector3(curves[0][f].value, curves[1][f].value, curves[2][f].value);
                    var orientation = new Quaternion(curves[3][f].value, curves[4][f].value, curves[5][f].value, curves[6][f].value);
                    var origin = rootAt(f);
                    var inverse = Quaternion.Inverse(new Quaternion(adjusted[0][f].value, adjusted[1][f].value, adjusted[2][f].value, adjusted[3][f].value));
                    var move = (center[f - first].position - before[f - first].position) / anim.humanScale;
                    float w = stance(f);
                    var target = inverse * (Vector3.Lerp(origin * local, plantedPosition - Vector3.up * height[f].value, w) + move);
                    var turn = inverse * Quaternion.Slerp(origin * orientation, plantedRotation, w);
                    for (int i = 0; i < curves.Length; i++)
                        curves[i].MoveKey(f, new Keyframe(curves[i][f].time, i < 3 ? target[i] : turn[i - 3]));
                }
                foreach (var c in curves)
                    for (int f = first + 1; f < last; f++) c.SmoothTangents(f, 0);
                limbBindings.AddRange(goals);
                limbCurves.AddRange(curves);
            }
            AnimationUtility.SetEditorCurves(copy, limbBindings.ToArray(), limbCurves.ToArray());
            var final = pelvis();
            float shift = final.Select((q,j) => Vector3.Distance(before[j].position, q.position)).Max();
            log.AppendLine("골반 위치 오차 " + shift);
            float error = final.Select((q,j) => Quaternion.Angle(before[j].rotation, q.rotation)).Max();
            log.AppendLine("골반 회전 오차 " + error);
            if (save && (error > .5f || shift > .005f)) throw new Exception("발도 중 골반 오차 초과");
        }
        else
        {
            st.loopBlendPositionY = true;
            st.keepOriginalPositionY = true;
            st.heightFromFeet = false;
            AnimationUtility.SetAnimationClipSettings(copy, st);
            // 휴머노이드 리타게팅 후 남는 높이 오차를 같은 모델에서 다시 측정한다.
            int count = Mathf.CeilToInt(input.length * 150);
            for (int pass = 0; pass < 3; pass++)
            {
                var heights = sample(copy, 0, input.length, count);
                var body = AnimationUtility.GetEditorCurve(copy, binding("RootT.y"));
                var keys = new Keyframe[count + 1];
                for (int i = 0; i <= count; i++)
                {
                    float t = i * input.length / count;
                    float floor = (heights[Mathf.Max(i - 1, 0)] + heights[i] * 2 + heights[Mathf.Min(i + 1, count)]) * .25f;
                    keys[i] = new Keyframe(t, body.Evaluate(t) + (.005f - floor) / anim.humanScale);
                }
                var curve = new AnimationCurve(keys);
                for (int i = 0; i <= count; i++) curve.SmoothTangents(i, 0);
                write("RootT.y", curve);
            }
        }
        var check = sample(copy, start, stop, 160);
        if (!copy.humanMotion || Mathf.Abs(copy.length - input.length) > .001f)
            throw new Exception(id + " 길이 또는 리그 불일치");
        if (save && (id == "Rush" || id == "Shatter") && (check.Min() < -.025f || check.Max() > .03f))
            throw new Exception(id + " 접지 오차 초과");
    }
    if (save)
    {
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        var touched = new List<UnityEngine.Object>();
        try
        {
            for (int i = 0; i < outputs.Count; i++)
            {
                var asset = sets[i];
                var copy = outputs[i];
                string path = folder + copy.name + ".anim";
                var target = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (target == null)
                {
                    if (AssetDatabase.AssetPathToGUID(path) != "") throw new Exception(path + " 경로 충돌");
                    AssetDatabase.CreateAsset(copy, path);
                    Undo.RegisterCreatedObjectUndo(copy, "카타나 파생 모션 생성");
                    target = copy;
                }
                else
                {
                    if (asset.motionSet.motions[0].motionClip != target) throw new Exception("다른 파생 클립이 있습니다. " + path);
                    Undo.RegisterCompleteObjectUndo(target, "카타나 동작 갱신");
                    EditorUtility.CopySerialized(copy, target);
                }
                touched.Add(target);
                var m = asset.motionSet.motions[0];
                var pass = names[i] == "Iai" ? m.events.OfType<UPlayGround.Data.Event.BeginCollisionEvent>().Single() : null;
                if (m.motionClip == target && (pass == null || pass.passThroughEnemyBodies && pass.endTime >= .34236f)) continue;
                Undo.RegisterCompleteObjectUndo(asset, "카타나 동작 연결");
                touched.Add(asset);
                m.motionClip = target;
                if (pass != null)
                {
                    // 돌진의 마지막 이동분이 적용되기 전에 적 몸체와 다시 충돌하지 않도록 한다.
                    pass.passThroughEnemyBodies = true;
                    pass.endTime = Mathf.Max(pass.endTime, .34236f);
                }
                log.AppendLine(path + " " + AssetDatabase.AssetPathToGUID(path));
            }
            foreach (var o in touched)
            {
                EditorUtility.SetDirty(o);
                AssetDatabase.SaveAssetIfDirty(o);
            }
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            foreach (var o in touched)
                if (o != null) AssetDatabase.SaveAssetIfDirty(o);
            throw;
        }
    }
}
finally
{
    PrefabUtility.UnloadPrefabContents(go);
    UnityEngine.Object.DestroyImmediate(mesh);
    foreach (var copy in outputs)
        if (copy != null && !AssetDatabase.Contains(copy)) UnityEngine.Object.DestroyImmediate(copy);
}
return log.ToString();
