using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Gameplay.World.LivingWorld;
using UPlayGround.MovementController;
using Set = UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet;

namespace UPlayGround.Animation.Editor
{
    /// <summary>실제 프리팹의 리그별로 모든 방향 클립을 샘플링하고 발마다 원시 곡선을 보존한다.</summary>
    public static class StrideMotionSurvey
    {
        const int Samples = 96;
        const string Folder = "output/stride";
        static readonly Regex EndPoint = new(
            @"^(ball_[lr]|Toes?_[lr]|Toes?_(Left|Right)|LeftToeBase|RightToeBase|toes?_01\.[lr]|toe\.[lr]|" +
            @"DEF-(front_)?toe\.[LR]|FrontLeg3(1)?_[LR]|MiddleLeg3_[LR]|BackLeg[37]_[LR]|" +
            @"(Front|Back|Right)Leg4_[LRM]|MiddleToe0?3_[LR]|Toe2_L( 1)?|Fingers?1_[LR]|fingers_[LR]|" +
            @"hand(_dupli_00[12])?\.[LR]|finger01\.[LR]|Foot_[LR]|ForeFoot|HindFoot|(Front|Hind)\.[LR]_Foot|" +
            @"Be_[01]|Feet_L 1|Finger1_L 1)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>일부만 재현할 때는 프리팹 경로를 명시하고 전체 결과와 다른 폴더에 기록한다.</summary>
        public static string Export(string[] paths = null, string folder = Folder)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("유휴 편집 모드에서 실행하세요.");
            if (paths != null && folder == Folder)
                throw new ArgumentException("부분 검사용 경로를 지정하세요.");
            Directory.CreateDirectory(folder);
            File.WriteAllText(folder + "/survey.txt", "검사 중단 또는 진행 중");
            if (paths == null)
            {
                try { paths = Prefabs(); }
                finally { EditorUtility.ClearProgressBar(); }
                Catalog(folder);
            }
            Array.Sort(paths, StringComparer.Ordinal);
            using var output = new SurveyOutput(folder);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                int count = 0;
                for (int i = 0; i < paths.Length; i++)
                {
                    string path = paths[i];
                    if (i % 10 == 0 && EditorUtility.DisplayCancelableProgressBar("방향별 보행 곡선", path, (float)i / paths.Length))
                        throw new OperationCanceledException("검사를 취소했습니다.");
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab || !prefab.GetComponentInChildren<ActorAnimator>(true)) continue;
                    var clone = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    try
                    {
                        foreach (var actor in clone.GetComponentsInChildren<ActorAnimator>(true))
                            output.Visit(actor, path);
                        count++;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(clone); }
                }
                return output.Complete(count);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static string Id(UnityEngine.Object asset) =>
            asset ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)) : "";

        /// <summary>에셋 폴더를 가정하지 않고 액터 컴포넌트나 그 파생 프리팹을 참조하는 후보를 좁힌다.</summary>
        internal static string[] Prefabs() => Prefabs(typeof(ActorAnimator));

        /// <summary>독립 NavMesh 생물은 공격용 모션 셋이 없다. 프리팹 체형과 종의 실제 지상 클립을 별도 조사한다.</summary>
        public static string ExportWildlife(string folder = Folder + "/wildlife-input")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("유휴 편집 모드에서 실행하세요.");
            Directory.CreateDirectory(folder);
            string status = Path.Combine(folder, "survey.txt");
            File.WriteAllText(status, "INCOMPLETE");
            using var output = File.CreateText(Path.Combine(folder, "tracks.tsv"));
            output.WriteLine("prefab\tspecies\tslot\tclip\tduration\tframes\tindex\tpath\tframe\tx\ty\tz");
            var scene = EditorSceneManager.NewPreviewScene();
            int ground = 0, flying = 0, extra = 0;
            try
            {
                var paths = Prefabs(typeof(WildlifeCreature));
                for (int i = 0; i < paths.Length; i++)
                {
                    string path = paths[i];
                    if (EditorUtility.DisplayCancelableProgressBar("야생동물 발 궤적", path, (float)i / paths.Length))
                        throw new OperationCanceledException("지상 표본 수집 중단");
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var clone = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    try
                    {
                        foreach (var animal in clone.GetComponentsInChildren<WildlifeCreature>(true))
                        {
                            var profile = animal.Profile;
                            if (!profile) throw new InvalidDataException($"종 설정 누락 {path}");
                            if (profile.IsFlying) { flying++; continue; }
                            var rig = animal.GetComponentInChildren<Animator>(true);
                            if (!rig || !profile.Move || !profile.Flee)
                                throw new InvalidDataException($"지상 애니메이터·걷기·도주 누락 {path}");
                            string prefix = AssetDatabase.AssetPathToGUID(path) + "\t" +
                                AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(profile)) + "\t";
                            SampleAnimal(output, animal.transform, rig, prefix + "Move", profile.Move);
                            SampleAnimal(output, animal.transform, rig, prefix + "Flee", profile.Flee);
                            if (profile.HasAvoidStride)
                            {
                                SampleAnimal(output, animal.transform, rig, prefix + "StrideAvoidClip", profile.StrideAvoidClip);
                                extra++;
                            }
                            ground++;
                        }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(clone); }
                }
                if (ground == 0) throw new InvalidDataException("지상 동물 검색 실패");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                EditorUtility.ClearProgressBar();
            }
            output.Flush();
            string result = $"OK 지상 {ground}개체 {ground * 2 + extra}슬롯, 비행 제외 {flying}개체";
            File.WriteAllText(status, result);
            return result;
        }

        static void SampleAnimal(TextWriter output, Transform root, Animator rig, string prefix, AnimationClip clip)
        {
            int count = Math.Max(Samples, Mathf.CeilToInt(clip.length * Samples));
            var bones = rig.GetComponentsInChildren<Transform>(true);
            var pose = bones.Select(b => (pos: b.localPosition, rot: b.localRotation, scale: b.localScale)).ToArray();
            var relative = Matrix4x4.Rotate(Quaternion.Inverse(root.rotation)) * Matrix4x4.Translate(-root.position);
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(clip));
            var rows = new string[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                string path = AnimationUtility.CalculateTransformPath(bones[i], rig.transform);
                if (path.Contains('\t') || path.Contains('\n') || path.Contains('\r'))
                    throw new InvalidDataException($"야생동물 본 경로에 구분자가 있습니다 {rig.name}");
                rows[i] = FormattableString.Invariant($"{prefix}\t{guid}\t{clip.length:F7}\t{count}\t{i}\t{path}\t");
            }
            for (int frame = 0; frame < count; frame++)
            {
                clip.SampleAnimation(rig.gameObject, clip.length * frame / count);
                for (int i = 0; i < bones.Length; i++)
                {
                    var point = relative.MultiplyPoint3x4(bones[i].position);
                    output.Write(rows[i]);
                    output.WriteLine(FormattableString.Invariant($"{frame}\t{point.x:F7}\t{point.y:F7}\t{point.z:F7}"));
                }
            }
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].SetLocalPositionAndRotation(pose[i].pos, pose[i].rot);
                bones[i].localScale = pose[i].scale;
            }
        }

        static string[] Prefabs(Type component)
        {
            var scripts = MonoImporter.GetAllRuntimeMonoScripts()
                .Where(s => s && component.IsAssignableFrom(s.GetClass()))
                .Select(AssetDatabase.GetAssetPath).ToHashSet();
            if (scripts.Count == 0) throw new InvalidDataException("액터 스크립트 검색 실패");
            var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)).ToList();
            var users = new Dictionary<string, List<string>>();
            var found = new HashSet<string>();
            var queue = new Queue<string>();
            for (int i = 0; i < prefabs.Count; i++)
            {
                var path = prefabs[i];
                if (i % 100 == 0 && EditorUtility.DisplayCancelableProgressBar("모든 프리팹 연결 대조", path,
                    (float)i / prefabs.Count)) throw new OperationCanceledException();
                foreach (string dep in AssetDatabase.GetDependencies(path, false))
                {
                    if (scripts.Contains(dep) && found.Add(path)) queue.Enqueue(path);
                    if (!dep.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!users.TryGetValue(dep, out var paths)) users[dep] = paths = new List<string>();
                    paths.Add(path);
                }
            }
            while (queue.Count > 0)
            {
                if (!users.TryGetValue(queue.Dequeue(), out var paths)) continue;
                foreach (string path in paths)
                    if (found.Add(path)) queue.Enqueue(path);
            }
            return found.OrderBy(p => p, StringComparer.Ordinal).ToArray();
        }

        static IEnumerable<T> All<T>() where T : UnityEngine.Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name).OrderBy(g => g, StringComparer.Ordinal)
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).Where(x => x);

        /// <summary>등록 밖의 셋도 폴백을 해석하고 실제 파일 식별자와 재생 범위를 남긴다.</summary>
        public static void Catalog(string folder = Folder)
        {
            Directory.CreateDirectory(folder);
            using var catalog = File.CreateText(folder + "/catalog.tsv");
            using var slots = File.CreateText(folder + "/slots.tsv");
            catalog.WriteLine("GUID\t경로\t유형\t폴백\t보폭설정\t상한");
            slots.WriteLine("GUID\t경로\t슬롯\t원본셋\t클립\t파일\t시작\t끝\t배율\t루트평균속도\t루트곡선\t모션GUID\t클립GUID\t파일ID");
            foreach (var map in All<PlayerActorAnimationMotionSet>())
            {
                catalog.WriteLine($"{Id(map)}\t{AssetDatabase.GetAssetPath(map)}\t무기표");
                if (map.motionSets == null) continue;
                foreach (var entry in map.motionSets)
                    slots.WriteLine($"{Id(map)}\t{AssetDatabase.GetAssetPath(map)}\t{entry.Key}\t{Id(entry.Value)}");
            }
            foreach (var set in All<Set>())
            {
                string path = AssetDatabase.GetAssetPath(set);
                catalog.WriteLine(FormattableString.Invariant($"{Id(set)}\t{path}\t일반\t{Id(set.fallbackMotionSet)}\t{StrideCalibration.HasSettings(set)}\t{set.maxStrideRate}"));
                foreach (var key in MovementKeys(set, null).Prepend(MotionTags.Idle))
                {
                    var source = Owner(set, key);
                    var asset = set.GetMotionSetAsset(key);
                    var list = asset?.motionSet?.motions;
                    if (list == null || list.Count == 0)
                    {
                        slots.WriteLine($"{Id(set)}\t{path}\t{key}\t{Id(source)}\t누락");
                        continue;
                    }
                    foreach (var motion in list)
                    {
                        var c = motion?.motionClip;
                        long localId = 0;
                        if (c) AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out _, out localId);
                        slots.WriteLine(FormattableString.Invariant($"{Id(set)}\t{path}\t{key}\t{Id(source)}\t{c?.name}\t{AssetDatabase.GetAssetPath(c)}\t{motion?.ClipStartTime}\t{motion?.ClipEndTime}\t{motion?.playbackSpeed}\t{c?.averageSpeed.magnitude}\t{c?.hasRootCurves}\t{Id(asset)}\t{Id(c)}\t{localId}"));
                    }
                }
            }
        }

        static IEnumerable<Transform> Feet(Animator rig)
        {
            if (!rig) yield break;
            Transform[] bones = rig.GetComponentsInChildren<Transform>(true);
            if (!rig.isHuman)
            {
                // 같은 리그에 제어용과 변형용 발끝이 공존하면 실제 스킨 본을 우선한다.
                // 다른 계통의 앞발이나 가중치 있는 동명 본은 별도 측정 대상으로 남긴다.
                var skin = new HashSet<Transform>(rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(r => r.enabled && r.sharedMesh).SelectMany(r => r.bones).Where(t => t));
                foreach (var bone in bones)
                {
                    if (!EndPoint.IsMatch(bone.name)) continue;
                    if (bone.parent && bone.parent.name.StartsWith("MCH-", StringComparison.OrdinalIgnoreCase) &&
                        !skin.Contains(bone) && !skin.Any(b => b.IsChildOf(bone)) &&
                        skin.Any(b => string.Equals(b.name, "DEF-" + bone.name, StringComparison.OrdinalIgnoreCase))) continue;
                    yield return bone;
                }
                yield break;
            }
            foreach (var side in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                var ankle = rig.GetBoneTransform(side);
                if (!ankle) continue;
                var toe = StrideFoot.FindToe(rig, side == HumanBodyBones.LeftFoot);
                yield return toe ? toe : ankle;
            }
        }

        static string Shape(Animator rig, Transform root, Transform[] feet)
        {
            if (!rig) return "-";
            var text = new StringBuilder(Id(rig.avatar)).Append(rig.isHuman).Append(rig.transform.lossyScale.ToString("F6"))
                .Append((Quaternion.Inverse(root.rotation) * rig.transform.rotation).ToString("F6"));
            if (rig.avatar && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(rig.avatar, out _, out long id))
                text.Append(id);
            foreach (var toe in feet)
            {
                text.Append(AnimationUtility.CalculateTransformPath(toe, root));
                for (var bone = toe; bone && bone != root; bone = bone.parent)
                    text.Append(bone.localPosition.ToString("F6")).Append(bone.localRotation.ToString("F6")).Append(bone.localScale.ToString("F6"));
            }
            return Hash128.Compute(text.ToString()).ToString();
        }

        internal static IEnumerable<GameplayTag> MovementKeys(Set set, Set unarmed)
        {
            var seen = new HashSet<GameplayTag>();
            foreach (var start in new[] { set, unarmed })
            {
                var source = start;
                for (int depth = 0; source && depth <= 8; depth++, source = source.fallbackMotionSet)
                {
                    if (source.runOverride && seen.Add(MotionTags.Run)) yield return MotionTags.Run;
                    if (source.sprintOverride && seen.Add(MotionTags.Sprint)) yield return MotionTags.Sprint;
                    if (source.motionSlots == null) continue;
                    foreach (var key in source.motionSlots.Keys)
                        if (key != MotionTags.Idle && key.ToString().StartsWith("Motion.Locomotion.", StringComparison.Ordinal)
                            && seen.Add(key)) yield return key;
                }
            }
        }

        static Set Owner(Set set, GameplayTag slot)
        {
            for (int depth = 0; set && depth <= 8; depth++, set = set.fallbackMotionSet)
            {
                if (slot == MotionTags.Run && set.runOverride || slot == MotionTags.Sprint && set.sprintOverride)
                    return set;
                if (set.motionSlots != null && set.motionSlots.TryGetValue(slot, out var asset) && asset) return set;
            }
            return null;
        }

        sealed class SurveyOutput : IDisposable
        {
            readonly StreamWriter _bindings, _bones, _samples;
            readonly string _folder;
            readonly Dictionary<(string, AnimationClip, float, float), int> _cache = new();
            int _connections;

            internal SurveyOutput(string folder)
            {
                _folder = folder;
                _bindings = File.CreateText(folder + "/bindings.tsv");
                _bones = File.CreateText(folder + "/bones.tsv");
                _samples = File.CreateText(folder + "/samples.tsv");
                _bindings.WriteLine("prefab\tactor\tshape\tmap\tweapon\tset\towner\tslot\tasset\tclip\tfileId\tname\tstart\tend\trate\trootX\trootZ\tloop\tcomplex\tsample\tpace");
                _bones.WriteLine("prefab\tactor\tshape\tavatar\thuman\tscale\tapplyRoot\tfootIK\twalk\trun\tsprint\tindex\tpath\tupper\tlower\tlength\tmask");
                _samples.WriteLine("sample\tindex\tframe\tx\ty\tz\tax\tay\taz");
            }

            internal void Visit(ActorAnimator actor, string path)
            {
                var root = actor.transform;
                var rig = actor.GetComponentInChildren<Animator>(true);
                Transform[] feet = Feet(rig).ToArray();
                string shape = Shape(rig, root, feet);
                string location = path + "\t" + AnimationUtility.CalculateTransformPath(root, root.root) + "\t" + shape;
                WriteBones(root, rig, location, feet);
                if (!rig) return;
                // 런타임 ApplyAnimancerSetup과 일치시킨다. 꺼 두면 루트가 골반에 합쳐져 루프 경계가 튄다.
                rig.applyRootMotion = true;
                var map = (actor as PlayerActorAnimator)?.PlayerMotionSet;
                if (map && map.motionSets != null)
                {
                    var unarmed = map.GetActorAnimationMotionSet(UPlayGround.Data.EnumType.WeaponType.NoWeapon);
                    foreach (var weapon in map.motionSets)
                        if (weapon.Value) VisitSet(root, rig, location, feet, shape, weapon.Value, unarmed, Id(map), weapon.Key.ToString());
                }
                else if (actor.MotionSet)
                    VisitSet(root, rig, location, feet, shape, actor.MotionSet, null, "", "");
            }

            void WriteBones(Transform root, Animator rig, string location, Transform[] feet)
            {
                var controller = root.root.GetComponentInChildren<ActorMovementController>(true);
                var ik = root.root.GetComponentInChildren<FootIKController>(true);
                for (int i = 0; i < Math.Max(1, feet.Length); i++)
                {
                    Transform toe = i < feet.Length ? feet[i] : null;
                    Transform ankle = toe?.parent, knee = ankle?.parent, hip = knee?.parent;
                    float upper = knee && hip ? Vector3.Distance(hip.position, knee.position) : 0;
                    float lower = knee && ankle ? Vector3.Distance(knee.position, ankle.position) : 0;
                    float length = ankle && toe ? Vector3.Distance(ankle.position, toe.position) : 0;
                    string path = toe ? AnimationUtility.CalculateTransformPath(toe, root) : "";
                    bool matched = rig && rig.isHuman && toe && ankle == rig.GetBoneTransform(i == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot)
                        && knee == rig.GetBoneTransform(i == 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg)
                        && hip == rig.GetBoneTransform(i == 0 ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                    _bones.WriteLine(FormattableString.Invariant($"{location}\t{Id(rig?.avatar)}\t{rig?.isHuman}\t{rig?.transform.lossyScale.ToString("F5")}\t{rig?.applyRootMotion}\t{(ik != null)}\t{controller?.MaxWalkMoveSpeed}\t{controller?.MaxRunMoveSpeed}\t{controller?.MaxSprintMoveSpeed}\t{i}\t{path}\t{upper}\t{lower}\t{length}\t{matched}"));
                }
            }

            void VisitSet(Transform root, Animator rig, string location, Transform[] feet, string shape, Set set,
                Set unarmed, string map, string weapon)
            {
                _connections++;
                foreach (var key in MovementKeys(set, unarmed))
                {
                    var pace = set.GetMotionSetAsset(key) ? set : unarmed;
                    var source = Owner(pace, key);
                    var asset = source?.GetMotionSetAsset(key);
                    var timeline = asset?.motionSet;
                    var motion = timeline?.motions?.FirstOrDefault();
                    var clip = motion?.motionClip;
                    if (!clip) continue;
                    float begin = motion.ClipStartTime;
                    float end = motion.ClipEndTime;
                    bool complex = !StrideCalibration.CanSampleBase(timeline) ||
                        timeline.HasPlaybackLayers && (!rig.isHuman || !clip.humanMotion);
                    var cacheKey = (shape, clip, begin, end);
                    if (!_cache.TryGetValue(cacheKey, out int sample) && feet.Length != 0 && end > begin && motion.playbackSpeed > 0f)
                    {
                        sample = _cache.Count + 1;
                        _cache.Add(cacheKey, sample);
                        Sample(sample, root, rig, clip, begin, end, feet);
                    }
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out var guid, out long localId);
                    _bindings.WriteLine(FormattableString.Invariant($"{location}\t{map}\t{weapon}\t{Id(set)}\t{Id(source)}\t{key}\t{Id(asset)}\t{guid}\t{localId}\t{clip.name}\t{begin}\t{end}\t{motion.playbackSpeed}\t{clip.averageSpeed.x}\t{clip.averageSpeed.z}\t{clip.isLooping}\t{complex}\t{sample}\t{Id(pace)}"));
                }
            }

            void Sample(int id, Transform root, Animator rig, AnimationClip clip, float begin, float end, Transform[] feet)
            {
                // 두 번째 바퀴를 별도로 평가해 첫 평가 포즈가 남는 리그를 드러낸다.
                int count = Samples * Math.Max(1, Mathf.CeilToInt((end - begin) / 1.5f));
                var model = rig.transform;
                var orientation = Quaternion.Inverse(root.rotation) * model.rotation;
                var position = model.localPosition;
                var rotation = model.localRotation;
                for (int frame = 0; frame < count * 2; frame++)
                {
                    clip.SampleAnimation(rig.gameObject, begin + (end - begin) * (frame % count) / count);
                    var inv = orientation * Quaternion.Inverse(model.rotation);
                    for (int i = 0; i < feet.Length; i++)
                    {
                        var v = inv * (feet[i].position - model.position);
                        var a = inv * (feet[i].parent.position - model.position);
                        _samples.WriteLine(FormattableString.Invariant($"{id}\t{i}\t{frame}\t{v.x:F6}\t{v.y:F6}\t{v.z:F6}\t{a.x:F6}\t{a.y:F6}\t{a.z:F6}"));
                    }
                }
                model.SetLocalPositionAndRotation(position, rotation);
            }

            internal string Complete(int count)
            {
                _samples.Flush();
                _bones.Flush();
                _bindings.Flush();
                string summary = $"프리팹 {count}, 모션셋 연결 {_connections}, 리그·클립 조합 {_cache.Count}";
                File.WriteAllText(_folder + "/survey.txt", summary);
                return summary;
            }

            public void Dispose()
            {
                _bindings.Dispose();
                _bones.Dispose();
                _samples.Dispose();
            }
        }
    }
}
