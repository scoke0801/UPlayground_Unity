using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Gameplay.Encounter;
using Trial = UPlayGround.Gameplay.World.SealHallTrial;

namespace UPlayGround.Editor
{
    public sealed partial class SealHallAuthoring
    {
        /// <summary>배치와 저장 식별자는 유지하고 건물의 외피와 회랑 천장만 교체한다.</summary>
        public static string FitVaults(bool apply)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("플레이 중에는 건물을 바꿀 수 없다.");

            GameObject root = null;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            try
            {
                var saved = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                root = PrefabUtility.LoadPrefabContents(Path);
                var hub = root.transform.Find("네 수호문");
                var halls = hub.Find("Halls");
                var passages = hub.Find("Passages");
                var bannerModel = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "SealVaultBannerDecor.fbx");
                if (!bannerModel) throw new InvalidOperationException("깃발 장식 모델 누락");
                var bannerDecor = bannerModel.GetComponentsInChildren<MeshFilter>().ToDictionary(part => part.name);
                BindShell(halls, "SealVaultHalls", 5, bannerDecor);
                BindShell(passages, "SealVaultPassages", 4, bannerDecor);
                FitCourtLights(passages);
                LimitCourtHeight(hub);
                Physics.SyncTransforms();
                var summary = CheckVaults(passages);
                PreservePropIds(saved, root);
                if (apply && (!PrefabUtility.SaveAsPrefabAsset(root, Path, out bool ok) || !ok))
                    throw new InvalidOperationException("미궁 저장 실패");
                Undo.CollapseUndoOperations(group);
                return $"{summary}, 저장 {apply}";
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                throw;
            }
            finally
            {
                if (root) PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 편집용 씬에서 OnValidate가 소유 키를 새로 계산해도 기존 파괴물 식별자는 바꾸지 않는다.
        private static void PreservePropIds(GameObject source, GameObject draft)
        {
            var original = source.GetComponentsInChildren<SceneEntityId>(true);
            var props = draft.GetComponentsInChildren<SceneEntityId>(true);
            if (original.Length != props.Length || original.Any(id => !id.HasGuid) ||
                original.Select(id => id.Guid).Distinct().Count() != original.Length)
                throw new InvalidOperationException("원본 파괴물 식별자 확인 필요");

            for (int i=0; i<original.Length; i++)
            {
                var a = original[i];
                var b = props[i];
                if (a.name != b.name || a.transform.position != b.transform.position)
                    throw new InvalidOperationException("파괴물 배치 변경 감지");
                if (a.Guid != b.Guid) b.EditorSetGuid(a.Guid);
            }
        }

        private static void BindShell(Transform assembly, string id, int sections,
            System.Collections.Generic.Dictionary<string, MeshFilter> bannerDecor)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Art + id + ".fbx");
            if (!source) throw new InvalidOperationException(id + " 모델 누락");
            var parts = source.GetComponentsInChildren<MeshFilter>().ToDictionary(m => m.name);
            if (parts.Count != sections * 4)
                throw new InvalidOperationException(id + " 구성 확인 필요");
            foreach (var part in parts.Values)
            {
                bool decor = part.name.StartsWith("Decor_", StringComparison.Ordinal);
                bool roof = part.name.StartsWith("Roof_", StringComparison.Ordinal);
                string name = decor ? part.name : "StoneMaze" + part.name;
                var target = assembly.Find(name);
                if (!target)
                {
                    if (!roof)
                        throw new InvalidOperationException(name + " 기존 조립 위치 누락");
                    target = Node(name, assembly, Vector3.zero);
                    target.gameObject.AddComponent<MeshFilter>();
                    target.gameObject.AddComponent<MeshRenderer>();
                    target.gameObject.AddComponent<MeshCollider>();
                }
                var renderPart = bannerDecor.TryGetValue(part.name, out var replacement) ? replacement : part;
                var mesh = renderPart.sharedMesh;
                // 면적이 넓은 채광창은 등불보다 낮은 발광량으로 창살과 유리 색을 보인다.
                var materials = renderPart.GetComponent<MeshRenderer>().sharedMaterials.Select(m =>
                    AssetDatabase.LoadAssetAtPath<Material>(Art + (roof && m.name == "SH_Glass"
                        ? "SH_Skylight" : m.name) + ".mat")).ToArray();
                if (!mesh || materials.Length != mesh.subMeshCount || materials.Any(m => !m))
                    throw new InvalidOperationException(name + " 메시 또는 재질 누락");

                target.GetComponent<MeshFilter>().sharedMesh = mesh;
                target.GetComponent<MeshRenderer>().sharedMaterials = materials;
                if (decor) continue;
                target.gameObject.layer = LayerMask.NameToLayer("Ground");
                target.GetComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        private static void FitCourtLights(Transform passages)
        {
            if (passages.Find("채광창 반사광")) return;
            var lights = Node("채광창 반사광", passages, Vector3.zero);
            foreach (var p in new[] { P(3,42), P(-44,-3.5f), P(40,0), P(0,-38) })
                Lamp(lights, p + Vector3.up * 5.2f, new Color(1f,.82f,.59f), 16f, 7f);
        }

        private static void LimitCourtHeight(Transform hub)
        {
            // 낮은 처마에 착지한 플레이어가 실내 전투를 시작하지 않게 한다.
            var arenas = hub.GetComponentsInChildren<DungeonBossEncounter>(true)
                .Where(e => e.DefeatedFlag.StartsWith(Trial.NorthCourt + ".kill.", StringComparison.Ordinal)
                         || e.DefeatedFlag.StartsWith(Trial.WestCourt + ".kill.", StringComparison.Ordinal))
                .Select(e => e.transform.parent.GetComponent<BoxCollider>()).Distinct().ToArray();
            if (arenas.Length != 2) throw new InvalidOperationException("안뜰 전장 확인 필요");
            foreach (var box in arenas)
            {
                box.center = Vector3.up * 2.25f;
                box.size = new Vector3(box.size.x, 6.5f, box.size.z);
            }
        }

        private static string CheckVaults(Transform passages)
        {
            int samples = 0;
            string[] wings = { "North", "East", "South", "West" };
            for (int i=0; i<wings.Length; i++)
            {
                var roof = passages.Find("StoneMazeRoof_" + wings[i]).GetComponent<MeshCollider>();
                var rotation = Quaternion.Euler(0, i*90, 0);
                for (float r=24.1f; r<Radii[i]-24; r+=.5f)
                for (int x=-2; x<=2; x+=2)
                {
                    var p = passages.TransformPoint(rotation * P(x,r));
                    if (!roof.Raycast(new Ray(p + Vector3.up*50, Vector3.down),out _,45)
                        || !roof.Raycast(new Ray(p + Vector3.up*2, Vector3.up),out var ceiling,48)
                        || ceiling.distance < 3.5f)
                        throw new InvalidOperationException($"{wings[i]} 통로 천장 이음 확인 필요 ({x}, {r})");
                    samples++;
                }
            }
            return $"회랑 천장 양면 {samples}점";
        }
    }
}
