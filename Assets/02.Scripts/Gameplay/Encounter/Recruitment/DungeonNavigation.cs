using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace UPlayGround.Gameplay.Encounter
{
    [DisallowMultipleComponent]
    public sealed class DungeonNavigation : MonoBehaviour
    {
        [SerializeField] private BoxCollider[] _floors;
        private NavMeshData _data;
        private NavMeshDataInstance _instance;

        private void OnEnable()
        {
            if (_data == null)
            {
                var sources = new List<NavMeshBuildSource>(_floors.Length);
                var bounds = new Bounds(_floors[0].bounds.center, Vector3.zero);
                foreach (var floor in _floors)
                {
                    bounds.Encapsulate(floor.bounds);
                    sources.Add(new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Box,
                        transform = Matrix4x4.TRS(floor.transform.TransformPoint(floor.center),
                            floor.transform.rotation, Vector3.one),
                        size = Vector3.Scale(floor.size, floor.transform.lossyScale),
                        area = 0,
                    });
                }
                bounds.Expand(new Vector3(2f, 4f, 2f));
                // 실내 바닥만 굽고 월드 지형과 지붕은 제외한다.
                _data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),
                    sources, bounds, Vector3.zero, Quaternion.identity);
            }
            if (_data != null) _instance = NavMesh.AddNavMeshData(_data);
        }

        private void OnDisable() => _instance.Remove();

        private void OnDestroy()
        {
            if (_data != null) Destroy(_data);
        }
    }
}
