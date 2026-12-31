// 단홍의 출전 프리팹과 원본 두 MotionSet에서 파지 표본과 낙성창 파생 클립을 다시 만든다.
// Unity MCP execute_code에서 편집 모드에 실행. 원본은 읽기만 하고 파생 에셋의 GUID를 보존한다.
if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return "편집 불가";
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Danhong.prefab");
var map = prefab.GetComponentInChildren<UPlayGround.Animation.PlayerActorAnimator>(true).PlayerMotionSet;
var spear = UPlayGround.Data.EnumType.WeaponType.Spear;
var owner = AssetDatabase.LoadAssetAtPath<UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath("b57177864016e10418cfc68972802186"));
var path = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/";
var binding = path + "Bindings/Danhong_WeaponMotions.asset";
if (map.GetActorAnimationMotionSet(spear) != owner && AssetDatabase.GetAssetPath(map.GetActorAnimationMotionSet(spear)) != binding)
    throw new Exception("단홍의 창 연결이 달라졌습니다.");

var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
var go = (GameObject)UnityEngine.Object.Instantiate(prefab, stage);
var sb = new System.Text.StringBuilder();
try
{
    var a = go.GetComponentsInChildren<Animator>(true).First(x => x.isHuman);
    a.Rebind();
    var pc = go.GetComponentsInChildren<UnityEngine.Animations.ParentConstraint>(true).Single(x => x.name == "Spear");
    var src = pc.GetSource(0).sourceTransform;
    var rot = Quaternion.Euler(pc.GetRotationOffset(0));

    Func<HumanBodyBones, Transform> bone = b => a.GetBoneTransform(b);
    Action<AnimationClip, float> sample = (clip, t) => {
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        clip.SampleAnimation(a.gameObject, t);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    };


    var star = AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(AssetDatabase.GUIDToAssetPath("9c6eb5a0a84941eebee7eab5d0ed98ed"));
    var final = AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(AssetDatabase.GUIDToAssetPath("f8dc3e1b9b8c53348b21a8b19fb8d094"));
    var srcStar = star.motionSet.motions[0].motionClip;
    var breaker = final.motionSet.motions[0].motionClip;
    Func<float, float, float, float> ease = (t, start, stop) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, stop, t));

    if (srcStar.frameRate != 60 || breaker.frameRate != 30 || src.name != "RedSpear") throw new Exception("원본 클립이나 소켓이 달라졌습니다.");
    var thrust = UnityEngine.Object.Instantiate(srcStar);
    thrust.name = "Danhong_Star";

    // 낙성창 60Hz 58~69프레임에서 파천의 급강하로 전환해 69프레임에 착지한다.
    // 전후 이동은 원래 낙성창의 궤적을 유지하고 공중 높이는 착지 직전까지 보존한다.
    var masks = AnimationUtility.GetCurveBindings(srcStar).Where(b => b.type == typeof(Animator) && b.path == ""&&
        b.propertyName != "RootT.x" && b.propertyName != "RootT.z").ToArray();
    var channels = new List<AnimationCurve>();
    foreach (var b in masks) {
        var source = AnimationUtility.GetEditorCurve(srcStar, b);
        var strike = AnimationUtility.GetEditorCurve(breaker, b);
        if (strike == null) throw new Exception(b.propertyName);
        var keys = new List<Keyframe>();
        for (int i = 0; i <= Mathf.RoundToInt(srcStar.length*60); ++i) {
            float t = i/60f;
            float frame = i<=69 ? Mathf.Lerp(120f, 134f, Mathf.InverseLerp(58, 69, i)) :
                        i <= 102 ? 134f+(i-69)*23f/33f : Mathf.Min(177f, 157f+(i-102)*.6f);
            float weight = ease(i, b.propertyName == "RootT.y"?67:58, 69)*(1-ease(i, 119, 138));
            float value = Mathf.Lerp(source.Evaluate(t), strike.Evaluate(frame/30f), weight);
            keys.Add(new Keyframe(t, value));
        }
        var curve = new AnimationCurve(keys.ToArray());
        for (int k = 0; k<curve.length; k++) curve.SmoothTangents(k, 0);
        channels.Add(curve);
    }
    AnimationUtility.SetEditorCurves(thrust, masks, channels.ToArray());
    thrust.EnsureQuaternionContinuity();

    var plunge = UnityEngine.Object.Instantiate(star);
    plunge.name = plunge.motionSet.motionSetName = thrust.name;
    var sky = UnityEngine.Object.Instantiate(final);
    sky.name = sky.motionSet.motionSetName = "Danhong_Ultimate";
    var grip = sky.motionSet.globalEvents.OfType<UPlayGround.Data.Event.WeaponGripOffsetEvent>().Single();
    grip.translationOffset = Vector3.zero;
    grip.overrideRotation = true;
    grip.rotationOffset = pc.GetRotationOffset(0);
    grip.lengthScale = new AnimationCurve();
    grip.gripPoses = new Pose[179];

    var lm = bone(HumanBodyBones.LeftMiddleIntermediate);
    var lt = bone(HumanBodyBones.LeftThumbDistal);
    var rm = bone(HumanBodyBones.RightMiddleIntermediate);
    var rt = bone(HumanBodyBones.RightThumbDistal);

    // 오른손 소켓이 기준이다. 왼손이 자루를 받치는 구간에서만 두 손의 안쪽을 따라 축을 돌린다.
    for (int i = 0; i<grip.gripPoses.Length; i++) {
        sample(breaker, i/30f);
        float w = ease(i, 0, 2)*(1-ease(i, 5, 9))+ease(i, 18, 21)*(1-ease(i, 43, 46))+
            ease(i, 60, 65)*(1-ease(i, 83, 87))+ease(i, 119, 123)*(1-ease(i, 159, 162))+
            ease(i, 164, 166)*(1-ease(i, 175, 178));
        Vector3 right = Vector3.Lerp(src.position, (rm.position+rt.position)*.5f, .52f*w);
        Vector3 left = (lm.position+lt.position)*.5f;
        Vector3 line = Quaternion.Inverse(src.rotation)*(left-right);
        Vector3 axis = rot*Vector3.forward;
        Vector3 direction = Vector3.RotateTowards(axis, line.normalized, Mathf.Deg2Rad*18f, 0f);
        var q = Quaternion.FromToRotation(axis, Vector3.Slerp(axis, direction, w))*rot;
        grip.gripPoses[i] = new Pose(Quaternion.Inverse(src.rotation)*(right-src.position), q);
    }

    float minForward = 1, maxAnkle = 0, maxHandGap = 0;
    for (int i = 69; i <= 102; i++) {
        sample(thrust, i/60f);
        Vector3 forward = src.rotation*rot*Vector3.forward;
        minForward = Mathf.Min(minForward, forward.z);
        maxAnkle = Mathf.Max(maxAnkle, Mathf.Max(bone(HumanBodyBones.LeftFoot).position.y, bone(HumanBodyBones.RightFoot).position.y));
        maxHandGap = Mathf.Max(maxHandGap, Vector3.Cross(forward, (lt.position+lm.position)*.5f-src.position).magnitude);
    }
    sb.AppendLine($"착지 34표본 전방 내적 최솟값 {minForward:F3} 발목 최대 높이 {maxAnkle:F3} 왼손 중심~창축 최대 거리 {maxHandGap:F3}");
    if (minForward<.90f || maxAnkle>.20f || maxHandGap>.08f || !thrust.humanMotion || Mathf.Abs(thrust.length-srcStar.length)>.001f)
        throw new Exception(sb.ToString());

    var derived = UnityEngine.Object.Instantiate(owner);
    derived.name = "Danhong_WeaponMotions";
    derived.fallbackMotionSet = owner;
    derived.motionSlots.Clear();
    derived.abilityMotions.Clear();
    var saved = new List<UnityEngine.Object>();
    Undo.IncrementCurrentGroup();
    int group = Undo.GetCurrentGroup();
    const string label = "단홍 창 모션 연결";
    Undo.SetCurrentGroupName(label);
    try {
        Func<UnityEngine.Object, string, UnityEngine.Object> save = (item, file) => {
            var prior = AssetDatabase.LoadMainAssetAtPath(file);
            if (!prior) {
                if (System.IO.File.Exists(file)) throw new Exception("읽을 수 없는 에셋 "+file);
                AssetDatabase.CreateAsset(item, file);
                Undo.RegisterCreatedObjectUndo(item, label);
                prior = item;
            } else {
                if (prior.GetType() != item.GetType() || prior.name != item.name) throw new Exception("다른 에셋 "+file);
                Undo.RegisterCompleteObjectUndo(prior, label);
                EditorUtility.CopySerialized(item, prior);
                UnityEngine.Object.DestroyImmediate(item);
            }
            EditorUtility.SetDirty(prior);
            saved.Add(prior);
            return prior;
        };

    var clip = (AnimationClip)save(thrust, "Assets/07.Animations/Player/UltimateRedesign/Danhong_Star.anim");
        plunge.motionSet.motions[0].motionClip = clip;
        plunge.motionSet.motions[0].motionName = clip.name;
        var skill = (UPlayGround.Animation.MotionSetAsset)save(plunge, path + "Danhong_Star.asset");
        var ultimate = (UPlayGround.Animation.MotionSetAsset)save(sky, path + "Danhong_Ultimate.asset");
        var key = new UPlayGround.Data.Actor.Animation.MotionKey("Spear.FinalArt");
        var starKey = new UPlayGround.Data.Actor.Animation.MotionKey("Spear.Art.Star");
        derived.SetAbilityMotionAsset(key, ultimate);
        derived.SetAbilityMotionAsset(starKey, skill);
        var weaponSet = (UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet)save(derived, binding);
        Undo.RegisterCompleteObjectUndo(map, label);
        map.motionSets[spear] = weaponSet;
        EditorUtility.SetDirty(map);
        saved.Add(map);
        if (map.GetAbilityMotionAsset(spear, key) != ultimate || map.GetAbilityMotionAsset(spear, starKey) != skill ||
           owner.abilityMotions.Any(pair => !pair.Key.Equals(key) && !pair.Key.Equals(starKey) &&
               map.GetAbilityMotionAsset(spear, pair.Key) != pair.Value)) throw new Exception("모션 매핑 검증 실패");
        foreach (var asset in saved) AssetDatabase.SaveAssetIfDirty(asset);
        Undo.CollapseUndoOperations(group);
        sb.AppendLine("단홍 모션 연결 완료");
    } catch {
        Undo.RevertAllDownToGroup(group);
        foreach (var asset in saved) if (asset) AssetDatabase.SaveAssetIfDirty(asset);
        throw;
    }
}
finally
{
    UnityEngine.Object.DestroyImmediate(go);
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage);
}
return sb.ToString();
