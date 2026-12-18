using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using Set = UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet;

namespace UPlayGround.Animation.Editor
{
    /// <summary>지면이 수평인 프리뷰에서 원본과 같은 보폭을 주고 지지 중 발끝 오차와 관절 변화를 비교한다.</summary>
    public static class StridePlaybackValidation
    {
        static readonly int[] Rates = { 30, 60, 120 };

        sealed class Foot
        {
            public StrideFoot solver;
            public int index;
            public float before, after, lengthError, bendChange, correction, ankleAngle, toeHeight, heelLift;
            Vector3 _before, _after;
            int _last = int.MinValue;
            public int windows, steps;

            public void Tick(Vector2 contact, float limit, bool terrain)
            {
                var toe = solver.Toe;
                var ankle = toe.parent;
                var knee = ankle.parent;
                var hip = knee.parent;
                float phase = contact.x;
                bool support = Mathf.Repeat(phase, 1f) < contact.y;
                float angle = Vector3.Angle(hip.position - knee.position, ankle.position - knee.position);
                float upper = Vector3.Distance(hip.position, knee.position);
                float lower = Vector3.Distance(ankle.position, knee.position);
                Vector3 source = toe.position;
                Vector3 result;
                if (terrain)
                {
                    // Unity의 지형 IK 가중치와 관절 풀이는 Play에서만 확인한다. 여기서는 IK 목표점만 검사한다.
                    source = ankle.position;
                    result = source + solver.Horizontal(source, phase, contact.y, limit);
                }
                else
                {
                    var original = ankle.rotation;
                    float height = ankle.position.y;
                    solver.Apply(phase, contact.y, limit);
                    result = toe.position;
                    toeHeight = Mathf.Max(toeHeight, Mathf.Abs(result.y - source.y));
                    heelLift = Mathf.Max(heelLift, ankle.position.y - height);
                    ankleAngle = Mathf.Max(ankleAngle, Quaternion.Angle(original, ankle.rotation));
                    lengthError = Mathf.Max(lengthError, Mathf.Abs(Vector3.Distance(hip.position, knee.position) - upper));
                    lengthError = Mathf.Max(lengthError, Mathf.Abs(Vector3.Distance(ankle.position, knee.position) - lower));
                    bendChange = Mathf.Max(bendChange, Mathf.Abs(Vector3.Angle(hip.position - knee.position,
                        ankle.position - knee.position) - angle));
                }
                correction = Mathf.Max(correction, (result - source).magnitude);
                if (!support || phase < 0f) return;
                if (_last != Mathf.FloorToInt(phase))
                {
                    _last = Mathf.FloorToInt(phase);
                    _before = source;
                    _after = result;
                    windows++;
                    return;
                }
                steps++;
                before = Mathf.Max(before, Vector3.ProjectOnPlane(source - _before, Vector3.up).magnitude);
                after = Mathf.Max(after, Vector3.ProjectOnPlane(result - _after, Vector3.up).magnitude);
            }
        }

        static Vector3 Direction(string key)
        {
            float z = key.Contains(".B") ? -1 : 1;
            float x = key.EndsWith("90") || key.EndsWith("45") ? (key.Contains(".L4") || key.Contains(".L9") ? -1 : 1) : 0;
            return new Vector3(x, 0f, key.EndsWith("90") ? 0f : z).normalized;
        }

        static Foot Bind(ActorAnimator actor, Animator rig, Set set, int i)
        {
            var foot = new Foot { index = i };
            string path = i == 0 ? set.leftToePath : set.rightToePath;
            if (!string.IsNullOrEmpty(path)) foot.solver.Bind(actor.transform, path);
            if (!foot.solver.IsBound && rig.isHuman && set.referenceLegLength > 0f) foot.solver.Bind(rig, i == 0);
            return foot;
        }

        static void Check(StreamWriter writer, ActorAnimator actor, Set set, GameplayTag key, string label)
        {
            var motion = set.GetMotionSet(key)?.motions?.FirstOrDefault();
            var rig = actor.GetComponentInChildren<Animator>(true);
            var stride = set.GetModelStride(key, rig ? rig.avatar : null);
            if (stride.speed <= 0f) return;
            if (!rig || motion?.motionClip == null || motion.Duration <= 0f)
            {
                writer.WriteLine(label + "\t누락");
                return;
            }
            var model = rig.transform;
            var rotation = model.rotation;
            var position = model.position;
            rig.applyRootMotion = true;
            var left = Bind(actor, rig, set, 0);
            var right = Bind(actor, rig, set, 1);
            bool terrain = actor.transform.root.GetComponentInChildren<FootIKController>(true);
            if (stride.stance.y == 0f || set.maxPlantCorrection <= 0f)
            {
                writer.WriteLine(label + "\t속도");
                return;
            }
            if (!left.solver.IsBound || !right.solver.IsBound)
            {
                writer.WriteLine(label + "\t본 누락");
                return;
            }
            float size = 1f;
            if (set.referenceLegLength > 0f)
            {
                var ankle = left.solver.Toe.parent;
                var knee = ankle.parent;
                size = (Vector3.Distance(ankle.position, knee.position) +
                    Vector3.Distance(knee.position, knee.parent.position)) / set.referenceLegLength;
            }
            var forward = actor.transform.rotation * Direction(key.TagName);
            foreach (int fps in Rates)
            foreach (float rate in new[] { 1f, set.maxStrideRate })
            {
                left.solver.Release();
                right.solver.Release();
                var feet = new[] { new Foot { solver = left.solver }, new Foot { solver = right.solver, index = 1 } };
                int frames = Mathf.CeilToInt(motion.Duration * 2.5f * fps / rate);
                for (int i = 0; i <= frames; i++)
                {
                    float t = i * rate / fps;
                    float cycle = t / motion.Duration;
                    motion.motionClip.SampleAnimation(model.gameObject, motion.ClipStartTime +
                        Mathf.Repeat(cycle, 1f) * (motion.ClipEndTime - motion.ClipStartTime));
                    model.SetPositionAndRotation(position + forward * (t * stride.speed * size), rotation);
                    foreach (var foot in feet)
                        foot.Tick(stride.Contact(cycle * stride.Cycles, foot.index == 0), set.maxPlantCorrection * size, terrain);
                }
                model.SetPositionAndRotation(position, rotation);
                foreach (var f in feet)
                {
                    string mode = terrain ? "IK 목표" : "발끝";
                    writer.WriteLine(FormattableString.Invariant($"{label}\t{mode}\t{fps}\t{rate}\t{f.index}\t{stride.speed * size:F5}\t{f.windows}\t{f.steps}\t{1000 * f.before:F3}\t{1000 * f.after:F3}\t{1000 * f.correction:F3}\t{1000 * f.lengthError:F4}\t{f.bendChange:F3}\t{f.ankleAngle:F3}\t{1000 * f.toeHeight:F4}\t{1000 * f.heelLift:F4}"));
                }
            }
        }

        public static string Run(string[] selected = null, string output = "output/stride/playback.tsv",
            string survey = "output/stride")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("유휴 편집 모드에서 실행하세요.");
            // 같은 골격이어도 지형 IK와 이동 설정이 다르면 별도 프리팹으로 확인한다.
            var profiles = new Dictionary<(string, string), string>();
            foreach (var b in File.ReadLines(Path.Combine(survey, "bones.tsv")).Skip(1).Select(s => s.Split('\t')))
                profiles.TryAdd((b[0], b[1]), string.Join("\t", b, 5, 6));
            var jobs = new Dictionary<(string, string, string, string), string[]>();
            var sets = new Dictionary<string, Set>();
            foreach (var r in File.ReadLines(Path.Combine(survey, "bindings.tsv")).Skip(1).Select(s => s.Split('\t')))
            {
                string guid = r.Length > 20 ? r[20] : r[5];
                if (selected != null && !selected.Contains(guid)) continue;
                if (!sets.TryGetValue(guid, out var set))
                    sets[guid] = set = AssetDatabase.LoadAssetAtPath<Set>(AssetDatabase.GUIDToAssetPath(guid));
                if (!set || set.maxStrideRate <= 0f) continue;
                jobs.TryAdd((guid, r[7], r[2], profiles[(r[0], r[1])]), r);
            }
            using var writer = File.CreateText(output);
            using var skipped = File.CreateText(Path.ChangeExtension(output, "skipped.tsv"));
            skipped.WriteLine("guid\tslot\tshape\tprefab\treason");
            writer.WriteLine("guid\tslot\tshape\tprefab\tmode\tfps\trate\tfoot\tspeed\twindows\tsteps\tbefore_mm\tafter_mm\toffset_mm\tlength_mm\tangle_delta\tankle_delta\theight_mm\theel_mm");
            var scene = EditorSceneManager.NewPreviewScene();
            int done = 0;
            try
            {
                foreach (var group in jobs.GroupBy(pair => pair.Value[0]))
                {
                    string path = group.Key;
                    var template = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var clone = (GameObject)PrefabUtility.InstantiatePrefab(template, scene);
                    try
                    {
                        foreach (var (id, row) in group)
                        {
                            var (guid, tag, shape, _) = id;
                            if (EditorUtility.DisplayCancelableProgressBar("지지 구간 재생", path, (float)done++ / jobs.Count))
                                throw new OperationCanceledException("검사를 취소했습니다.");
                            var actor = (row[1] == "" ? clone.transform : clone.transform.Find(row[1]))?.GetComponent<ActorAnimator>();
                            var set = sets[guid];
                            var key = StrideMotionSurvey.MovementKeys(set, null).FirstOrDefault(k => k.TagName == tag);
                            string label = $"{guid}\t{tag}\t{shape}\t{path}";
                            if (key == default)
                            {
                                skipped.WriteLine(label + "\t슬롯 키 없음");
                                continue;
                            }
                            if (!actor || AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(set.GetMotionSetAsset(key))) != row[8])
                                throw new InvalidDataException("적용 후 방향별 궤적을 다시 내보내세요. " + path + " " + tag);
                            // 같은 모션 에셋 안에서 클립만 교체한 경우에도 구형 표본으로 합격 처리하지 않는다.
                            var clip = set.GetMotionSet(key)?.motions?.FirstOrDefault()?.motionClip;
                            if (!clip || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out string clipId, out long fileId) ||
                                clipId != row[9] || fileId.ToString(CultureInfo.InvariantCulture) != row[10])
                                throw new InvalidDataException("클립 교체 후 표본을 갱신하세요. " + path + " " + tag);
                            if (set.GetStride(key).speed <= 0f)
                            {
                                skipped.WriteLine(label + "\t보폭 미설정");
                                continue;
                            }
                            Check(writer, actor, set, key, label);
                        }
                        writer.Flush();
                    }
                    finally { UnityEngine.Object.DestroyImmediate(clone); }
                }
                writer.WriteLine("# 완료\t" + done.ToString(CultureInfo.InvariantCulture));
                return $"검토한 체형·슬롯 {done}개 / {output}";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
