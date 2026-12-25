using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UPlayGround.Tool.Editor.Map
{
    /// <summary>비활성 배치를 포함해 렌더러 단위로 조사하며 미술 인수와 구분할 기술 후보 등급을 기록한다.</summary>
    public static class CitadelAssetAudit
    {
        // LakeLife/check-craft.mjs의 폐기 메시 2종, 구매 프리팹 8종과 연결 해제된 원본 모델 8종.
        private static readonly HashSet<string> s_legacy = new(StringComparer.OrdinalIgnoreCase)
        {
            "74577c80e1d77684aa859782b39fd1c5", "082eaaf165df0b7489727da318707849",
            "d118f81e891e50b4486b0ddab15f36d1", "8c0950d86645f7045a28896aaafc1b59",
            "5fae904f7ec0a6b408fe06006ec4b680", "fd0b7b64ec0b6e2428654e037490ca8d",
            "30ac00b6fee507e459067f6744e10d21", "08667c40d7bcf2046b43561e5509e440",
            "6f0108e2caa90a543af8024a56008694", "f103af06a47ad6f4d940873811f4cba6",
            "6879df8831dcfd64b8f8d7573a19572e", "faca49e350731f740ab4cc822b69238f",
            "78570aa614b7806419ae8c44240ad8bc", "4af10f4042007424db40f51d92597d34",
            "a3e8a3ce7d285f84ba7df9dd372f4d64", "265312743a5d15a4884eebda79b87a5f",
            "409dcffe053a4ee4badf8849bb6d1716", "63374239a093f41469691f8d007ca33b",
            "12a8dbfb9fba9794cb90eabc82178b9c", "5009e73677d8d3f429ad7a071dff832e" // 성채의 48삼각형 화물 상자
        };

        /// <summary>배치 전에 프리팹과 연결된 구형 원본을 함께 확인한다.</summary>
        public static void CheckSource(string path)
        {
            foreach (var dependency in AssetDatabase.GetDependencies(path, true))
            {
                if (s_legacy.Contains(AssetDatabase.AssetPathToGUID(dependency)))
                    throw new InvalidDataException($"구형 생활 소품 참조 {path} → {dependency}");
            }
        }

        /// <summary>지정한 계층의 CSV를 작성하고 구형 원본을 사용하는 행 수를 반환한다.</summary>
        public static int Write(GameObject root, string csvPath)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            using var writer = Open(csvPath);
            return Inspect(root, writer);
        }

        /// <summary>지정한 에셋 폴더의 프리팹을 조사하고 구형 원본을 사용하는 행 수를 반환한다.</summary>
        public static int WriteCatalog(string csvPath, params string[] folders)
        {
            if (folders.Length == 0)
                folders = new[] { "Assets/ExternalAssets/Environment", "Assets/ExternalAssets/Prop",
                    "Assets/ExternalAssets/FX", "Assets/03.Prefabs/Environment", "Assets/WorldBuilder" };
            if (folders.Any(path => !AssetDatabase.IsValidFolder(path)))
                throw new DirectoryNotFoundException(string.Join(", ", folders));
            string[] paths = AssetDatabase.FindAssets("t:Prefab", folders)
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal).ToArray();
            using var writer = Open(csvPath);
            int count = 0;
            foreach (string path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset) throw new InvalidDataException(path);
                count += Inspect(asset, writer);
            }
            return count;
        }

        private static StreamWriter Open(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".csv", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("CSV 경로 필요", nameof(path));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var writer = new StreamWriter(path, false, new UTF8Encoding(true));
            writer.WriteLine("원본,원본GUID,계층,종류,자체활성,프리팹,프리팹GUID,메시,메시경로,메시GUID,세계AABB크기m,정점,삼각형,UV0속성,LOD@화면비,같은객체충돌체,원본계층충돌체수,재질과셰이더,텍스처,구형GUID,기술후보,후속확인");
            return writer;
        }

        private static int Inspect(GameObject root, TextWriter writer)
        {
            string path = EditorUtility.IsPersistent(root) ? AssetDatabase.GetAssetPath(root) : root.scene.path;
            string guid = GuidOf(path);
            int colliders = root.GetComponentsInChildren<Collider>(true).Length;
            var lods = new Dictionary<Renderer, string>();
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = group.GetLODs();
                for (int i = 0; i < levels.Length; i++)
                {
                    foreach (var renderer in levels[i].renderers)
                    {
                        if (renderer) lods[renderer] = FormattableString.Invariant($"{i}@{levels[i].screenRelativeTransitionHeight:G5}");
                    }
                }
            }

            int legacy = 0;
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Row(writer, path, guid, root.name, "렌더러 없음", root.activeSelf, "", "", "", "", "", "", "", "", "", "", "",
                    colliders, "", "", s_legacy.Contains(guid) ? guid : "", "보류", "비시각 자산 여부 확인");
                return s_legacy.Contains(guid) ? 1 : 0;
            }
            foreach (var renderer in renderers)
            {
                var mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh :
                    renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                string prefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(renderer.gameObject);
                string source = GuidOf(prefab);
                string model = mesh ? AssetDatabase.GetAssetPath(mesh) : "";
                string meshGuid = GuidOf(model);
                string old = new[] { guid, source, meshGuid }.FirstOrDefault(s_legacy.Contains);
                if (old != null) legacy++;

                var materials = renderer.sharedMaterials;
                string textures = string.Join(" | ", materials.Where(m => m && m.shader).SelectMany(Textures));
                bool hasUv = mesh && mesh.HasVertexAttribute(VertexAttribute.TexCoord0);
                lods.TryGetValue(renderer, out string lod);
                var (grade, note) = Classify(renderer, mesh, hasUv, materials, textures, old, lod);
                var hierarchy = AnimationUtility.CalculateTransformPath(renderer.transform, root.transform);
                string colliderTypes = string.Join("|", renderer.GetComponents<Collider>().Select(c => c.GetType().Name));
                Row(writer, path, guid, root.name + "/" + hierarchy, renderer.GetType().Name, renderer.gameObject.activeSelf,
                    prefab, source, mesh ? mesh.name : "", model, meshGuid, renderer.bounds.size.ToString("F4", CultureInfo.InvariantCulture),
                    mesh ? mesh.vertexCount.ToString() : "", mesh ? Triangles(mesh).ToString() : "", mesh ? hasUv.ToString() : "",
                    lod, colliderTypes, colliders, string.Join(" | ", materials.Select(Describe)), textures, old, grade, note);
            }
            return legacy;
        }

        private static (string, string) Classify(Renderer renderer, Mesh mesh, bool hasUv, Material[] materials,
            string textures, string old, string lod)
        {
            if (old != null) return ("D", "구형 원본 교체");
            if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) return ("보류", "효과·특수 렌더러 별도 검수");
            if (!mesh) return ("D", "메시 누락 확인");
            if (!hasUv) return ("C", "UV 또는 월드 투영 확인");
            if (materials.Length < mesh.subMeshCount || materials.Any(m => !m || !m.shader || m.shader.name == "Hidden/InternalErrorShader")
                || textures.Length == 0) return ("B", "재질과 텍스처 확인");
            if (lod == null) return ("C", "LOD 또는 거리 컬링 필요성 확인");
            return ("A", "근접 화면·UV 왜곡·충돌체 대조 필요");
        }

        private static string Describe(Material material) => material && material.shader
            ? $"{material.name} [{material.shader.name}] {AssetDatabase.GetAssetPath(material)}" : "누락";

        private static IEnumerable<string> Textures(Material material)
        {
            foreach (string property in material.GetTexturePropertyNames())
            {
                var texture = material.GetTexture(property);
                if (texture) yield return $"{material.name}.{property}={texture.name} {texture.width}x{texture.height} {AssetDatabase.GetAssetPath(texture)}";
            }
        }

        private static long Triangles(Mesh mesh)
        {
            long count = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
                if (mesh.GetTopology(i) == MeshTopology.Triangles) count += mesh.GetIndexCount(i) / 3;
            return count;
        }

        private static string GuidOf(string path) => string.IsNullOrEmpty(path) ? "" : AssetDatabase.AssetPathToGUID(path);

        private static void Row(TextWriter writer, params object[] fields) =>
            writer.WriteLine(string.Join(",", fields.Select(value => "\"" + (value?.ToString() ?? "").Replace("\"", "\"\"") + "\"")));
    }
}
