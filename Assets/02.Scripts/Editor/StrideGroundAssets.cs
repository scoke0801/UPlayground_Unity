using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.World;
using Object = UnityEngine.Object;

namespace UPlayGround.Animation.Editor
{
    /// <summary>
    /// 별도 검토를 마친 지상 클립의 전진 중복과 야생동물 보폭만 적용한다.
    /// 원본을 덮어쓰지 않고 명시적으로 고른 셋·생활 프로필과 검사 당시 해시를 대조한다.
    /// </summary>
    public static class StrideGroundAssets
    {
        [Serializable]
        public sealed class Plan
        {
            public int version;
            public Loop[] loops;
            public Gait[] gaits;
            public Part[] parts;
        }

        [Serializable]
        public class Target
        {
            public string guid, path, sha256;
        }

        [Serializable]
        public sealed class Gait : Target
        {
            public string walk, run;
            public float walkSpeed, runSpeed;
            public bool fastAvoid, shared;
        }

        [Serializable]
        public sealed class Loop : Target
        {
            public string set, source, sourceHash;
            public string[] paths;
            public float travel;
        }

        [Serializable]
        public sealed class Part : Target
        {
            public string source, sourceHash;
            public string[] paths;
            public int periodFrames;
        }

        static Plan Read(string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("유휴 편집 모드 전용");
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(path));
            if (plan == null || plan.version != 1) throw new InvalidDataException("지원하지 않는 보행 계획");
            return plan;
        }

        static T Resolve<T>(Target data) where T : Object
        {
            string path = AssetDatabase.GUIDToAssetPath(data.guid);
            if (string.IsNullOrEmpty(path) || path != data.path || !path.StartsWith("Assets/10.Datas/", StringComparison.Ordinal))
                throw new InvalidDataException($"GUID·경로 불일치 {data.guid}");
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset || EditorUtility.IsDirty(asset) || !AssetDatabase.IsOpenForEdit(asset))
                throw new InvalidDataException($"미저장 또는 다른 형식 {path}");
            return asset;
        }

        static string Id(Object obj) => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(obj));

        public static int ApplyGaits(string path, string[] selected)
        {
            var entries = Read(path).gaits.ToDictionary(x => x.guid);
            var changes = new Dictionary<WildlifeProfileSO, Gait>();
            foreach (string id in selected.Distinct())
            {
                var data = entries[id];
                var profile = Resolve<WildlifeProfileSO>(data);
                if (profile.StrideMoveClip || profile.StrideFleeClip || profile.StrideMoveSpeed != 0 ||
                    profile.StrideFleeSpeed != 0 || profile.RunWhenAvoiding || profile.SharedGroundGait) continue;
                if (!profile.Move || !profile.Flee || profile.IsFlying || !profile.UseStagedResponse ||
                    Id(profile.Move) != data.walk || Id(profile.Flee) != data.run ||
                    !AssetDatabase.IsMainAsset(profile.Move) || !AssetDatabase.IsMainAsset(profile.Flee) ||
                    StrideCalibration.Hash(data.path) != data.sha256)
                    throw new InvalidDataException($"측정 대상 변경 {profile.name}");
                if (!(data.walkSpeed >= 0f && data.runSpeed >= 0f) || float.IsInfinity(data.walkSpeed + data.runSpeed) ||
                    (data.shared && (data.fastAvoid || profile.Move.length != profile.Flee.length)) ||
                    (!data.shared && !data.fastAvoid && data.walkSpeed <= 0 && data.runSpeed <= 0))
                    throw new InvalidDataException($"측정값 오류 {profile.name}");
                float walk = data.walkSpeed > 0 ? data.walkSpeed : profile.WalkCycleSpeed;
                float run = data.runSpeed > 0 ? data.runSpeed : profile.RunCycleSpeed;
                var range = profile.PlaybackSpeedRange;
                if (data.walkSpeed > 0 && (profile.MoveSpeed < walk * range.x || profile.MoveSpeed > walk * range.y ||
                    !data.fastAvoid && profile.AvoidSpeed > walk * range.y) ||
                    data.fastAvoid && (run <= walk || profile.AvoidSpeed < run * range.x ||
                        profile.AvoidSpeed > run * range.y || run * range.x >= walk * range.y) ||
                    data.runSpeed > 0 && (profile.FleeSpeed < run * range.x || profile.FleeSpeed > run * range.y))
                    throw new InvalidDataException($"지상 보행의 허용 배율 초과 {profile.name}");
                changes.Add(profile, data);
            }
            return StrideCalibration.WriteAssets(changes.Keys.ToArray(), profile =>
            {
                var data = changes[profile];
                profile.StrideMoveClip = profile.Move;
                profile.StrideFleeClip = profile.Flee;
                profile.StrideMoveSpeed = data.walkSpeed;
                profile.StrideFleeSpeed = data.runSpeed;
                profile.RunWhenAvoiding = data.fastAvoid;
                profile.SharedGroundGait = data.shared;
            });
        }

        // 클립 하나의 선형 이동만 빼고, 착지와 도약의 비선형 높낮이·좌우 흔들림과 시간축은 보존한다.
        // 상위 본과 자손이 동시에 보정되면 이동량이 두 번 빠지므로 독립 경로만 허용한다.
        public static AnimationClip MakeInPlace(AnimationClip source, string[] paths, float travel)
        {
            if (!source || source.humanMotion || !source.isLooping || !(source.length > 0f) || source.hasRootCurves ||
                paths == null || paths.Length < 1 || paths.Any(string.IsNullOrEmpty) || paths.Distinct().Count() != paths.Length ||
                paths.Any(p => paths.Any(a => p.StartsWith(a + "/", StringComparison.Ordinal))) ||
                !(Mathf.Abs(travel) > .05f) || float.IsInfinity(travel))
                throw new InvalidDataException("반복·전진 거리·독립 자식 경로 확인 필요");
            var bindings = AnimationUtility.GetCurveBindings(source);
            var keys = new List<EditorCurveBinding>();
            var values = new List<AnimationCurve>();
            foreach (var bone in paths)
            {
                var binding = bindings.Single(k => k.path == bone && k.type == typeof(Transform) && k.propertyName == "m_LocalPosition.z");
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                float delta = curve.Evaluate(source.length) - curve.Evaluate(0f);
                if (Mathf.Abs(delta - travel) > Mathf.Abs(travel) * .04f)
                    throw new InvalidDataException($"실측 전진 거리 불일치 {bone} {delta}");
                var sourceKeys = curve.keys;
                float slope = delta / source.length;
                for (int i = 0; i < sourceKeys.Length; i++)
                {
                    sourceKeys[i].value -= slope * sourceKeys[i].time;
                    sourceKeys[i].inTangent -= slope;
                    sourceKeys[i].outTangent -= slope;
                }
                curve.keys = sourceKeys;
                keys.Add(binding);
                values.Add(curve);
            }
            var output = Object.Instantiate(source);
            try
            {
                output.name = source.name + "_InPlace";
                AnimationUtility.SetEditorCurves(output, keys.ToArray(), values.ToArray());
                if (Mathf.Abs(output.length - source.length) > .0001f || !output.isLooping ||
                    AnimationUtility.GetCurveBindings(output).Length != bindings.Length)
                    throw new InvalidDataException($"클립 길이·바인딩 변경 {source.name}");
                foreach (var binding in keys)
                {
                    var after = AnimationUtility.GetEditorCurve(output, binding);
                    var before = AnimationUtility.GetEditorCurve(source, binding);
                    float delta = before.Evaluate(source.length) - before.Evaluate(0f);
                    for (int i = 0; i <= 120; i++)
                    {
                        float t = source.length * i / 120f;
                        if (Mathf.Abs(before.Evaluate(t) - delta * i / 120f - after.Evaluate(t)) > .00025f)
                            throw new InvalidDataException($"파생 클립 원본 잔차 초과 {source.name} {binding.path}");
                    }
                }
                return output;
            }
            catch
            {
                Object.DestroyImmediate(output);
                throw;
            }
        }

        // 전체 주기는 두고 짧게 반복하는 보조 본만 정수 횟수로 맞춘다. 선택하지 않은 본과 원본은 유지한다.
        // 각 관절의 같은 위상에서 가까운 회전만 허용한다. 큰 자세 변화나 회전축 전환이 있는 동작은 제외한다.
        static (EditorCurveBinding[] keys, AnimationCurve[] curves) Repeat(AnimationClip source, Part data)
        {
            int period = data.periodFrames;
            int frames = Mathf.RoundToInt(source.length * source.frameRate);
            if (source.humanMotion || source.hasRootCurves || !source.isLooping ||
                period < 3 || period > frames / 3 || data.paths == null || data.paths.Length == 0 ||
                data.paths.Distinct().Count() != data.paths.Length || data.paths.Any(string.IsNullOrEmpty))
                throw new InvalidDataException("독립 반복의 표본·경로 확인 필요");
            int beats = Mathf.RoundToInt((float)frames / period);
            int count = beats * period;
            float step = source.length / count;
            var keys = new List<EditorCurveBinding>();
            var curves = new List<AnimationCurve>();
            var bindings = AnimationUtility.GetCurveBindings(source);
            foreach (var path in data.paths)
            {
                var axes = "xyzw".Select(c => bindings.Single(b => b.type == typeof(Transform) &&
                    b.path == path && b.propertyName == "m_LocalRotation." + c)).ToArray();
                var sourceCurves = axes.Select(b => AnimationUtility.GetEditorCurve(source, b)).ToArray();
                var poses = new Quaternion[period];
                Quaternion At(int frame)
                {
                    var time = frame / source.frameRate;
                    var q = new Quaternion(sourceCurves[0].Evaluate(time), sourceCurves[1].Evaluate(time),
                        sourceCurves[2].Evaluate(time), sourceCurves[3].Evaluate(time));
                    if (!(Mathf.Abs(Quaternion.Dot(q, q) - 1f) < .02f))
                        throw new InvalidDataException($"정규화되지 않은 원본 회전 {path}");
                    return q.normalized;
                }
                // 가장자리가 잘린 주기는 쓰지 않고 모든 관절에서 같은 원본 한 주기를 고른다.
                int start = (frames / period - 1) / 2 * period;
                for (int i = 0; i < period; i++)
                {
                    var value = At(start + i);
                    if (i > 0 && Quaternion.Dot(poses[i - 1], value) < 0f)
                        value = new Quaternion(-value.x, -value.y, -value.z, -value.w);
                    poses[i] = value;
                    for (int j = i; j + period <= frames; j += period)
                        if (Quaternion.Angle(At(j), At(j + period)) > 8f)
                            throw new InvalidDataException($"반복 오차가 큰 관절 {path} {j}");
                }
                if (Quaternion.Dot(poses[0], poses[period - 1]) < 0f)
                    throw new InvalidDataException($"한 바퀴 회전은 별도 편집 필요 {path}");
                for (int axis = 0; axis < 4; axis++)
                {
                    var channel = new Keyframe[count + 1];
                    for (int i = 0; i <= count; i++)
                    {
                        float tangent = (poses[(i + 1) % period][axis] - poses[(i + period - 1) % period][axis]) / (2f * step);
                        channel[i] = new Keyframe(i == count ? source.length : i * step, poses[i % period][axis], tangent, tangent);
                    }
                    keys.Add(axes[axis]);
                    curves.Add(new AnimationCurve(channel));
                }
            }
            return (keys.ToArray(), curves.ToArray());
        }

        /// <summary>중복 전진을 제거한 파생본에 한해 별도 주기의 관절을 정렬한다.</summary>
        public static int ApplyRepeats(string path, string[] selected, bool preview)
        {
            var entries = Read(path).parts.ToDictionary(x => x.guid);
            var edits = new Dictionary<AnimationClip, (EditorCurveBinding[] keys, AnimationCurve[] curves)>();
            foreach (var guid in selected.Distinct())
            {
                var data = entries[guid];
                var target = Resolve<AnimationClip>(data);
                string src = AssetDatabase.GUIDToAssetPath(data.source);
                if (!src.EndsWith(".anim", StringComparison.Ordinal) ||
                    src.Substring(0, src.Length - 5) + "_InPlace.anim" != data.path ||
                    StrideCalibration.Hash(src) != data.sourceHash)
                    throw new InvalidDataException($"파생 경로·원본 불일치 {data.path}");
                var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(src);
                if (!source || EditorUtility.IsDirty(source) || Mathf.Abs(source.length - target.length) > .0001f ||
                    !target.isLooping || target.humanMotion || target.hasRootCurves)
                    throw new InvalidDataException($"파생 클립 재검사 필요 {data.path}");
                var edit = Repeat(source, data);
                if (SameCurves(target, edit.keys, edit.curves)) continue;
                if (StrideCalibration.Hash(data.path) != data.sha256)
                    throw new InvalidDataException($"측정 후 변경 {data.path}");
                edits.Add(target, edit);
            }
            if (preview) return edits.Count;
            return StrideCalibration.WriteAssets(edits.Keys.ToArray(), clip =>
            {
                var edit = edits[clip];
                float length = clip.length;
                int bindings = AnimationUtility.GetCurveBindings(clip).Length;
                AnimationUtility.SetEditorCurves(clip, edit.keys, edit.curves);
                if (!SameCurves(clip, edit.keys, edit.curves) || !clip.isLooping ||
                    AnimationUtility.GetCurveBindings(clip).Length != bindings || Mathf.Abs(clip.length - length) > .0001f)
                    throw new InvalidDataException($"반복 주기 기록 실패 {clip.name}");
            });
        }

        static bool SameCurves(AnimationClip target, EditorCurveBinding[] keys, AnimationCurve[] curves)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var actual = AnimationUtility.GetEditorCurve(target, keys[i]);
                var expected = curves[i];
                if (actual == null || actual.length != expected.length) return false;
                for (int j = 0; j < expected.length; j++)
                    if (Mathf.Abs(actual[j].time - expected[j].time) > .00001f ||
                        Mathf.Abs(actual[j].value - expected[j].value) > .00001f ||
                        Mathf.Abs(actual[j].inTangent - expected[j].inTangent) > .001f ||
                        Mathf.Abs(actual[j].outTangent - expected[j].outTangent) > .001f) return false;
            }
            return true;
        }

        // 독립 몬스터의 걷기·달리기 또는 야생동물의 지상 도주만 허용한다. 공격·비행은 경로가 달라서 거부한다.
        static ScriptableObject GetOwner(Loop data, out AnimationClip current)
        {
            if (string.IsNullOrEmpty(data.set))
            {
                var animal = Resolve<WildlifeProfileSO>(data);
                if (animal.IsFlying || animal.StrideFleeClip) throw new InvalidDataException($"비행 또는 수동 설정 {animal.name}");
                current = animal.Flee;
                return animal;
            }
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath(data.set));
            var asset = Resolve<MotionSetAsset>(data);
            var track = asset.motionSet;
            if (!set || EditorUtility.IsDirty(set) ||
                (asset != set.GetMotionSetAsset(MotionTags.Walk) && asset != set.GetMotionSetAsset(MotionTags.Run)) ||
                !StrideCalibration.CanSampleBase(track) || track.HasPlaybackLayers ||
                track.globalEvents?.Count > 0 || track.motions[0].events?.Count > 0)
                throw new InvalidDataException($"일치하는 단일 지상 보행 슬롯 없음 {asset.name}");
            current = track.motions[0].motionClip;
            return asset;
        }

        public static int ApplyLoops(string path, string[] selected, bool preview)
        {
            var entries = Read(path).loops.ToDictionary(x => x.guid);
            var changes = new Dictionary<ScriptableObject, (AnimationClip clip, string file)>();
            var made = new Dictionary<string, AnimationClip>();
            try
            {
                foreach (string id in selected.Distinct())
                {
                    var data = entries[id];
                    var target = GetOwner(data, out var clip);
                    string src = AssetDatabase.GUIDToAssetPath(data.source);
                    if (!src.StartsWith("Assets/10.Datas/", StringComparison.Ordinal) ||
                        !src.EndsWith(".anim", StringComparison.Ordinal) || StrideCalibration.Hash(src) != data.sourceHash)
                        throw new InvalidDataException($"원본 클립 변경 {src}");
                    string file = src.Substring(0, src.Length - 5) + "_InPlace.anim";
                    if (clip && AssetDatabase.GetAssetPath(clip) == file) continue;
                    if (!clip || EditorUtility.IsDirty(clip) || Id(clip) != data.source ||
                        StrideCalibration.Hash(data.path) != data.sha256 || File.Exists(file) || File.Exists(file + ".meta") ||
                        changes.Values.Any(v => v.file == file))
                        throw new InvalidDataException($"클립·경로·재사용 대상 검토 필요 {file}");
                    changes.Add(target, (MakeInPlace(clip, data.paths, data.travel), file));
                }
                if (preview) return changes.Count;
                foreach (var value in changes.Values)
                {
                    AssetDatabase.CreateAsset(value.clip, value.file);
                    if (AssetDatabase.GetAssetPath(value.clip) != value.file)
                        throw new IOException($"파생 클립 저장 실패 {value.file}");
                    made.Add(value.file, value.clip);
                }
                return StrideCalibration.WriteAssets(changes.Keys.ToArray(), target =>
                {
                    if (target is WildlifeProfileSO animal) animal.Flee = changes[target].clip;
                    else ((MotionSetAsset)target).motionSet.motions[0].motionClip = changes[target].clip;
                });
            }
            catch
            {
                // 이 실행에서 만든 복제본만 원복한다. 기존 원본과 사용자가 만든 파생본은 손대지 않는다.
                foreach (var pair in made)
                    if (AssetDatabase.LoadAssetAtPath<AnimationClip>(pair.Key) == pair.Value)
                        AssetDatabase.DeleteAsset(pair.Key);
                throw;
            }
            finally
            {
                foreach (var pair in changes.Values)
                    if (pair.clip && !EditorUtility.IsPersistent(pair.clip)) Object.DestroyImmediate(pair.clip);
            }
        }
    }
}
