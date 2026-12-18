using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PreviewScene = UnityEngine.SceneManagement.Scene;
using static System.FormattableString;

namespace UPlayGround.Animation.Editor
{
    /// <summary>비휴머노이드의 말단 관절 대신 변형된 스킨의 같은 정점을 두 주기 추적한다.</summary>
    public static class StrideSurfaceSurvey
    {
        const int Samples = 96;
        const float MinimumWeight = 0.6f;
        static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        sealed class Skin
        {
            public SkinnedMeshRenderer Renderer;
            public string Path;
            public readonly List<Vector3> Positions = new();
            public Matrix4x4 Matrix;
            public string Space { get; private set; }
            public float Error { get; private set; }

            // 스킨 렌더러 행렬은 루트 본의 스케일을 포함할 수 있다. 정점과 같은 단위인지 직접 대조한다.
            readonly List<(int index, (Transform bone, Vector3 local, float weight)[] bind)> _checks = new();
            int _blendCount;

            public void SetChecks(Transform[] bones, Vector3[] vertices, BoneWeight[] weights, Matrix4x4[] poses)
            {
                int step = Math.Max(1, weights.Length / 24);
                for (int start = 0; start < weights.Length; start += step)
                {
                    int end = Math.Min(weights.Length, start + step);
                    for (int i = start; i < end; i++)
                    {
                        var w = weights[i];
                        int index = w.boneIndex0;
                        if (w.weight0 < .99999f || (uint)index >= (uint)bones.Length || !bones[index]) continue;
                        _checks.Add((i, new[] { (bones[index], poses[index].MultiplyPoint3x4(vertices[i]), 1f) }));
                        break;
                    }
                }
                if (_checks.Count >= 3) return;

                // 전신을 부드럽게 스키닝한 리그에는 단일 가중치 정점이 없을 수 있다.
                // BakeMesh와 별도로 바인드 포즈에서 각 본의 월드 좌표를 복원한 뒤 가중합을 대조한다.
                _checks.Clear();
                _blendCount = Renderer.quality == SkinQuality.Auto
                    ? Mathf.Min((int)QualitySettings.skinWeights, 4) : (int)Renderer.quality;
                for (int i = 0; i < weights.Length; i += step)
                {
                    var w = weights[i];
                    var indices = new[] { w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3 };
                    var parts = new[] { w.weight0, w.weight1, w.weight2, w.weight3 };
                    int n = 0;
                    float sum = 0f;
                    while (n < _blendCount && parts[n] > 0f && (uint)indices[n] < (uint)bones.Length && bones[indices[n]])
                        sum += parts[n++];
                    if (n == 0 || n < _blendCount && parts[n] > 0f || !float.IsFinite(sum)) continue;
                    var bind = new (Transform, Vector3, float)[n];
                    for (int j = 0; j < n; j++)
                    {
                        int index = indices[j];
                        bind[j] = (bones[index], poses[index].MultiplyPoint3x4(vertices[i]), parts[j] / sum);
                    }
                    _checks.Add((i, bind));
                }
            }

            float MaxDistance(Matrix4x4 matrix)
            {
                float max = 0f;
                foreach (var check in _checks)
                {
                    var expected = Vector3.zero;
                    foreach (var part in check.bind)
                        expected += part.bone.TransformPoint(part.local) * part.weight;
                    var actual = matrix.MultiplyPoint3x4(Positions[check.index]);
                    max = Mathf.Max(max, (actual - expected).sqrMagnitude);
                }
                return Mathf.Sqrt(max);
            }

            public void Bake(Mesh buffer)
            {
                // 스케일은 정점과 행렬 중 한 번만 적용한다.
                Renderer.BakeMesh(buffer, false);
                buffer.GetVertices(Positions);
                if (_checks.Count < 3) throw new InvalidDataException($"스케일 검증용 바인드 정점 부족 {Path}");
                var tr = Renderer.transform;
                Matrix = tr.localToWorldMatrix;
                float error = MaxDistance(Matrix);
                Space = "Transform";
                if (error > .001f)
                {
                    // 본 계층의 배율을 정점에 이미 포함한 모델도 있다.
                    var unscaled = Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
                    float other = MaxDistance(unscaled);
                    if (other < error) { Matrix = unscaled; error = other; Space = "TR"; }
                }
                if (!float.IsFinite(error) || error > .001f)
                    throw new InvalidDataException($"바인드·스킨 정점 불일치 {Path} {error * 1000:F3}mm");
                if (_blendCount > 0) Space += $"+W{_blendCount}";
                Error = Mathf.Max(Error, error);
            }

            public Vector3 World(int vertex) => Matrix.MultiplyPoint3x4(Positions[vertex]);
        }

        sealed class Point
        {
            public Skin Skin;
            public int Vertex;
            public float Weight;
            public string Bone;
            public int ParentDepth;
            public Vector3 Bind;
            public float[] Heights;
        }

        sealed class Marker
        {
            public int Index;
            public string Path;
            public Transform Bone;
            public readonly List<Point> Candidates = new();
            public Point Selected;
            public string Status = "missing", Reason = "";
            public float Near, Gap, LowY, FloorGap;

            public string Metadata(int sample)
            {
                string prefix = $"{sample}\t{Index}\t{Path}\t{Status}\tBakeMesh\t";
                var p = Selected;
                if (p == null) return prefix + $"\t\t\t{Candidates.Count}\t0\t\t\t\t\t\t\t{Clean(Reason)}\t\t\t\t\t";
                var b = p.Bind;
                return prefix + Invariant($"{p.Skin.Path}\t{p.Vertex}\t{p.Weight:F6}\t{Candidates.Count}\t{p.Heights.Length}\t{Near:F6}\t{LowY:F6}\t{Gap:F6}\t{b.x:F6}\t{b.y:F6}\t{b.z:F6}\t{Clean(Reason)}\t{p.Bone}\t{FloorGap:F6}\t{p.Skin.Space}\t{p.Skin.Error:F7}\t{p.ParentDepth}");
            }

            public void Choose(float[] lowest)
            {
                int probes = lowest.Length;
                if (Candidates.Count > 0)
                {
                    int bestDepth = Candidates.Min(p => p.ParentDepth);
                    Candidates.RemoveAll(p => p.ParentDepth != bestDepth);
                }
                if (Candidates.Count == 0)
                {
                    if (Reason == "") Reason = "해당 본과 자식의 가중치가 충분한 정점 없음";
                    return;
                }
                // 발이 낮아진 표본의 하위 1/3에서 매번 다른 최저점을 고르면 발 구름이 미끄러짐으로 잡힌다.
                var floor = new float[probes];
                for (int i = 0; i < probes; i++)
                    floor[i] = Candidates.Min(p => p.Heights[i]);
                var contact = Enumerable.Range(0, probes).OrderBy(i => floor[i]).Take(probes / 3).ToArray();
                float best = float.PositiveInfinity;
                foreach (var p in Candidates)
                {
                    float sum = 0f;
                    foreach (int i in contact) sum += p.Heights[i] - floor[i];
                    if (sum >= best) continue;
                    best = sum;
                    Selected = p;
                }
                if (Selected == null)
                {
                    Reason = "정점 좌표 비정상";
                    return;
                }
                Gap = best / contact.Length;
                LowY = Selected.Heights.Min();
                FloorGap = contact.Average(i => Selected.Heights[i] - lowest[i]);
                // 1cm는 지면 판정이 아니라 선정한 정점의 최저점 근접도 검사 기준이다.
                Near = (float)contact.Count(i => Selected.Heights[i] - floor[i] <= 0.01f) / contact.Length;
                if (FloorGap > 0.05f) Reason += "스킨 전체 저점보다 높음. ";
                if (Near < 0.75f) Reason += "저점 일관성 낮음. ";
                if (Selected.ParentDepth > 0) Reason += "끝 본 대신 상위 본 정점. ";
                if (Selected.Weight < 0.8f) Reason += "본 가중치 낮음. ";
                if (Candidates.Count < 3) Reason += "후보 수 적음. ";
                Status = Reason.Length > 0 ? "review" : "ok";
            }
        }

        /// <summary>StrideMotionSurvey가 기록한 비휴머노이드 표본과 같은 좌표계로 스킨 정점 및 선정 근거를 출력한다.</summary>
        public static string Export(string folder = "output/stride")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("유휴 편집 모드에서 실행하세요.");
            string status = Path.Combine(folder, "surface.txt");
            File.WriteAllText(status, "INCOMPLETE");
            var bones = Read(folder, "bones").Where(r => r["human"] == "False")
                .ToLookup(Key);
            var rows = Read(folder, "bindings").Where(r => int.Parse(r["sample"], Culture) > 0 && bones.Contains(Key(r)))
                .GroupBy(r => r["sample"]).Select(g => g.First()).ToArray();
            if (rows.Length == 0) throw new InvalidDataException("비휴머노이드 표본을 찾지 못했습니다.");
            using var data = File.CreateText(Path.Combine(folder, "surface.tsv"));
            using var meta = File.CreateText(Path.Combine(folder, "surface-markers.tsv"));
            data.WriteLine("sample\tindex\tframe\tx\ty\tz\tax\tay\taz");
            meta.WriteLine("sample\tindex\tpath\tstatus\tmethod\trenderer\tvertex\tweight\tcandidates\tprobes\tnear\tlowY\tgap\tbindX\tbindY\tbindZ\treason\tbindBone\tfloorGap\tspace\tcheckError\tparentDepth");
            var scene = EditorSceneManager.NewPreviewScene();
            int ok = 0, review = 0, missing = 0;
            try
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    var row = rows[i];
                    int id = int.Parse(row["sample"], Culture);
                    if (EditorUtility.DisplayCancelableProgressBar("스킨 접점 추적", row["prefab"], (float)i / rows.Length))
                        throw new OperationCanceledException("접점 추적을 취소했습니다.");
                    var markers = bones[Key(row)].Select(b => new Marker
                        { Index = int.Parse(b["index"], Culture), Path = b["path"] }).ToArray();
                    var frames = new StringBuilder();
                    try
                    {
                        Survey(row, id, scene, markers, frames);
                    }
                    catch (Exception e) when (e is not OperationCanceledException && e is not OutOfMemoryException)
                    {
                        frames.Clear();
                        foreach (var marker in markers)
                        {
                            marker.Selected = null;
                            marker.Status = "missing";
                            marker.Reason = e.Message;
                        }
                    }
                    data.Write(frames.ToString());
                    foreach (var marker in markers)
                    {
                        meta.WriteLine(marker.Metadata(id));
                        if (marker.Status == "ok") ok++;
                        else if (marker.Status == "review") review++;
                        else missing++;
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                EditorSceneManager.ClosePreviewScene(scene);
            }
            data.Flush();
            meta.Flush();
            string result = $"OK samples={rows.Length} ok={ok} review={review} missing={missing}";
            File.WriteAllText(status, result);
            return result;
        }

        static void Survey(Dictionary<string, string> row, int id, PreviewScene scene, Marker[] markers, StringBuilder frames)
        {
            long fileId = long.Parse(row["fileId"], Culture);
            var clip = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(row["clip"]))
                .OfType<AnimationClip>().SingleOrDefault(c =>
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(c, out string guid, out long local) &&
                    guid == row["clip"] && local == fileId);
            if (!clip) throw new InvalidDataException("클립 GUID 또는 로컬 ID 불일치");
            float begin = float.Parse(row["start"], Culture);
            float end = float.Parse(row["end"], Culture);
            if (!(end > begin)) throw new InvalidDataException("클립 범위 오류");
            int count = Samples * Math.Max(1, Mathf.CeilToInt((end - begin) / 1.5f));
            int probes = count / 4;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(row["prefab"]);
            if (!prefab) throw new InvalidDataException("프리팹 경로 불일치");
            var clone = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var buffer = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var root = row["actor"] == "" ? clone.transform : clone.transform.Find(row["actor"]);
                if (!root || !root.GetComponent<ActorAnimator>()) throw new InvalidDataException("액터 경로 불일치");
                var rig = root.GetComponentInChildren<Animator>(true);
                if (!rig || rig.isHuman) throw new InvalidDataException("비휴머노이드 리그 불일치");
                rig.applyRootMotion = true;
                var model = rig.transform;
                var orientation = Quaternion.Inverse(root.rotation) * model.rotation;
                foreach (var marker in markers)
                {
                    marker.Bone = marker.Path.Length > 0 ? root.Find(marker.Path) : null;
                    if (!marker.Bone || !marker.Bone.parent || !marker.Bone.IsChildOf(model))
                    {
                        marker.Bone = null;
                        marker.Reason = "발끝 본 경로 불일치";
                    }
                }
                var skins = FindSkins(root, markers, probes);
                if (skins.Count == 0)
                {
                    foreach (var marker in markers)
                        if (marker.Reason.Length == 0) marker.Reason = "가중치가 충분한 활성 스킨 없음";
                    return;
                }

                // 탐색 자세의 영향을 없애고 원래 프리팹의 루트·로컬 스케일에서 두 바퀴를 시작한다.
                var rest = model.GetComponentsInChildren<Transform>(true)
                    .Select(t => (bone: t, pos: t.localPosition, rot: t.localRotation, scale: t.localScale)).ToArray();
                var lowest = new float[probes];
                for (int frame = 0; frame < probes; frame++)
                {
                    clip.SampleAnimation(rig.gameObject, begin + (end - begin) * frame / probes);
                    var inv = orientation * Quaternion.Inverse(model.rotation);
                    lowest[frame] = float.PositiveInfinity;
                    var local = Matrix4x4.Rotate(inv) * Matrix4x4.Translate(-model.position);
                    foreach (var skin in skins)
                    {
                        skin.Bake(buffer);
                        // 마커가 있는 스킨 전체와 대조한다. 손 자체의 저점이 발보다 높을 수도 있다.
                        var m = local * skin.Matrix;
                        foreach (var v in skin.Positions)
                            lowest[frame] = Mathf.Min(lowest[frame], m.m10*v.x + m.m11*v.y + m.m12*v.z + m.m13);
                    }
                    foreach (var marker in markers)
                    foreach (var point in marker.Candidates)
                        point.Heights[frame] = (inv * (point.Skin.World(point.Vertex) - model.position)).y;
                }
                foreach (var entry in rest)
                {
                    entry.bone.SetLocalPositionAndRotation(entry.pos, entry.rot);
                    entry.bone.localScale = entry.scale;
                }
                foreach (var marker in markers) marker.Choose(lowest);
                var selected = markers.Where(m => m.Selected != null).ToArray();
                var used = selected.Select(m => m.Selected.Skin).Distinct().ToArray();
                if (used.Length == 0) return;
                for (int frame = 0; frame < count * 2; frame++)
                {
                    clip.SampleAnimation(rig.gameObject, begin + (end - begin) * (frame % count) / count);
                    var inv = orientation * Quaternion.Inverse(model.rotation);
                    foreach (var skin in used) skin.Bake(buffer);
                    foreach (var marker in selected)
                    {
                        var p = marker.Selected;
                        var v = inv * (p.Skin.World(p.Vertex) - model.position);
                        var a = inv * (marker.Bone.parent.position - model.position);
                        if (!float.IsFinite(v.sqrMagnitude) || !float.IsFinite(a.sqrMagnitude))
                            throw new InvalidDataException("비정상 스킨 좌표");
                        frames.AppendLine(Invariant($"{id}\t{marker.Index}\t{frame}\t{v.x:F6}\t{v.y:F6}\t{v.z:F6}\t{a.x:F6}\t{a.y:F6}\t{a.z:F6}"));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(buffer);
                UnityEngine.Object.DestroyImmediate(clone);
            }
        }

        static List<Skin> FindSkins(Transform root, Marker[] markers, int probes)
        {
            var skins = new List<Skin>();
            var lowerLods = new HashSet<Renderer>();
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = group.GetLODs();
                for (int i = 1; i < levels.Length; i++) lowerLods.UnionWith(levels[i].renderers);
                if (levels.Length > 0) lowerLods.ExceptWith(levels[0].renderers);
            }
            foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!renderer.enabled || !renderer.sharedMesh || lowerLods.Contains(renderer)) continue;
                bool active = true;
                for (var t = renderer.transform; t && t != root; t = t.parent)
                    if (!t.gameObject.activeSelf) active = false;
                if (!active) continue;
                var mesh = renderer.sharedMesh;
                var bones = renderer.bones;
                var weights = mesh.boneWeights;
                var poses = mesh.bindposes;
                var vertices = mesh.vertices;
                if (weights.Length != vertices.Length || poses.Length != bones.Length || weights.Length == 0)
                {
                    foreach (var m in markers) m.Reason += "일부 스킨의 바인드 또는 가중치 불일치. ";
                    continue;
                }
                var skin = new Skin { Renderer = renderer, Path = AnimationUtility.CalculateTransformPath(renderer.transform, root) };
                bool used = false;
                foreach (var marker in markers)
                {
                    if (!marker.Bone) continue;
                    var target = marker.Bone;
                    bool[] included = bones.Select(b => b && b.IsChildOf(target)).ToArray();
                    int depth = 0;
                    bool HasWeight()
                    {
                        foreach (var w in weights)
                            if (w.weight0 >= MinimumWeight && (uint)w.boneIndex0 < (uint)included.Length && included[w.boneIndex0]) return true;
                        return false;
                    }
                    if (!HasWeight())
                    {
                        // 일부 모델의 발끝은 정점이 없는 종단 본이다. 상위의 직접 가중치만 보조 표본으로 남긴다.
                        for (depth = 1; depth <= 2; depth++)
                        {
                            target = target.parent;
                            if (!target || target == root) break;
                            included = bones.Select(b => b && b == target).ToArray();
                            if (included.Contains(true) && HasWeight()) break;
                        }
                        if (!target || target == root || depth > 2) continue;
                    }
                    var paths = bones.Select(b => b ? AnimationUtility.CalculateTransformPath(b, root) : "").ToArray();
                    for (int i = 0; i < weights.Length; i++)
                    {
                        var w = weights[i];
                        int best = -1;
                        float total = 0f, maximum = 0f;
                        void Add(int bone, float weight)
                        {
                            if (weight <= 0f || (uint)bone >= (uint)bones.Length || !included[bone]) return;
                            total += weight;
                            if (weight <= maximum) return;
                            best = bone;
                            maximum = weight;
                        }
                        Add(w.boneIndex0, w.weight0);
                        Add(w.boneIndex1, w.weight1);
                        Add(w.boneIndex2, w.weight2);
                        Add(w.boneIndex3, w.weight3);
                        if (total < MinimumWeight || best < 0) continue;
                        // 바인드 좌표는 재현용이다. 추적은 전체 가중치가 적용된 BakeMesh 결과로 한다.
                        marker.Candidates.Add(new Point
                        {
                            Skin = skin, Vertex = i, Weight = total, Bone = paths[best], ParentDepth = depth,
                            Bind = poses[best].MultiplyPoint3x4(vertices[i]), Heights = new float[probes]
                        });
                        used = true;
                    }
                }
                if (!used) continue;
                skin.SetChecks(bones, vertices, weights, poses);
                skins.Add(skin);
            }
            return skins;
        }

        static string Clean(string value) => value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');

        static (string, string, string) Key(Dictionary<string, string> row) =>
            (row["prefab"], row["actor"], row["shape"]);

        static IEnumerable<Dictionary<string, string>> Read(string folder, string name)
        {
            using var reader = File.OpenText(Path.Combine(folder, name + ".tsv"));
            string[] fields = reader.ReadLine().Split('\t');
            while (reader.ReadLine() is string line)
            {
                var values = line.Split('\t');
                if (values.Length != fields.Length) throw new InvalidDataException(name + " 열 개수 불일치");
                var row = new Dictionary<string, string>(fields.Length);
                for (int i = 0; i < fields.Length; i++) row.Add(fields[i], values[i]);
                yield return row;
            }
        }
    }
}
