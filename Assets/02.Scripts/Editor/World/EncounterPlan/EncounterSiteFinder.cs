using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UPlayGround.Components;

namespace UPlayGround.Editor.World.EncounterPlan
{
    /// <summary>
    /// 열린 월드 씬에서 몬스터를 세울 자리를 검사한다. 지형 위인지, 물에 잠기지 않았는지, 평탄한지,
    /// 건물·바위·나무와 겹치지 않는지, 길찾기 영역 위인지를 본다. 씬과 에셋을 바꾸지 않는다.
    /// </summary>
    public sealed class EncounterSiteFinder
    {
        private const float ProbeTop = 2000f;
        private const float ProbeLength = 3000f;
        private const float TreeCellSize = 8f;
        private const float GroundLift = 0.08f;

        private readonly Dictionary<Vector2Int, List<Vector2>> _treeCells = new();
        private readonly Collider[] _overlapBuffer = new Collider[16];
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[32];
        private readonly bool _hasNavMesh;

        /// <summary>requireNavMesh가 꺼져 있으면 길찾기 검사를 하지 않는다. 길찾기 영역이 일부 권역에만 구워진 월드가 있어서다.</summary>
        public EncounterSiteFinder(Vector3 navMeshProbe, bool requireNavMesh)
        {
            IndexTrees();
            _hasNavMesh = requireNavMesh && NavMesh.SamplePosition(navMeshProbe, out _, 6f, NavMesh.AllAreas);
        }

        public bool HasNavMesh => _hasNavMesh;
        public int TreeCount { get; private set; }

        /// <summary>지표의 지형 높이. 가장 위에 맞은 것이 지형이 아니면(지붕·다리·바위) 자리로 쓰지 않는다.</summary>
        public bool TryProbeTerrain(float x, float z, out float groundY)
        {
            groundY = 0f;
            int count = Physics.RaycastNonAlloc(new Vector3(x, ProbeTop, z), Vector3.down, _hitBuffer, ProbeLength, ~0, QueryTriggerInteraction.Ignore);
            if (count == 0)
                return false;

            RaycastHit top = _hitBuffer[0];
            for (int i = 1; i < count; i++)
            {
                if (_hitBuffer[i].distance < top.distance)
                    top = _hitBuffer[i];
            }

            if (top.collider is not TerrainCollider)
                return false;
            groundY = top.point.y;
            return true;
        }

        /// <summary>기준 높이 근처의 실내 바닥. 머리 위 2.4m가 비어 있어야 한다.</summary>
        public bool TryProbeFloor(Vector3 near, float maxStep, out Vector3 floor, out Collider floorCollider)
        {
            floor = default;
            floorCollider = null;
            Vector3 origin = near + Vector3.up * (maxStep + 0.5f);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, maxStep * 2f + 1f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            if (Mathf.Abs(hit.point.y - near.y) > maxStep)
                return false;
            if (Physics.Raycast(hit.point + Vector3.up * 0.2f, Vector3.up, 2.4f, ~0, QueryTriggerInteraction.Ignore))
                return false;

            floor = hit.point;
            floorCollider = hit.collider;
            return true;
        }

        public bool IsSubmerged(float x, float groundY, float z)
            => FootstepWaterSurface.TryGetSurfaceHeight(new Vector3(x, groundY, z), out float surfaceY) && surfaceY > groundY - 0.05f;

        /// <summary>둘레 8점이 모두 지형이고 높이 차가 한도 안이며 물에 잠기지 않았는지.</summary>
        public bool IsFlatDryArea(float x, float z, float groundY, float radius, float maxDelta)
        {
            if (IsSubmerged(x, groundY, z))
                return false;

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                float px = x + Mathf.Cos(angle) * radius;
                float pz = z + Mathf.Sin(angle) * radius;
                if (!TryProbeTerrain(px, pz, out float y) || Mathf.Abs(y - groundY) > maxDelta || IsSubmerged(px, y, pz))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 몬스터 한 개체 자리. 캡슐이 지형·바닥 밖 충돌체와 겹치지 않고, 지형 나무와 떨어져 있고,
        /// 길찾기 영역이 있으면 그 위에 있어야 한다.
        /// </summary>
        public bool IsStandable(Vector3 ground, float radius, float height, float treeClearance, Collider ignoredFloor)
        {
            float r = Mathf.Max(0.2f, radius);
            Vector3 bottom = ground + Vector3.up * (r + 0.25f);
            Vector3 top = ground + Vector3.up * Mathf.Max(r + 0.3f, height - r + 0.25f);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, r, _overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = _overlapBuffer[i];
                if (other is TerrainCollider || other == ignoredFloor)
                    continue;
                return false;
            }

            if (ignoredFloor == null && !IsClearOfTrees(ground, treeClearance + r))
                return false;

            if (_hasNavMesh)
            {
                if (!NavMesh.SamplePosition(ground, out NavMeshHit navHit, 1.5f, NavMesh.AllAreas))
                    return false;
                Vector3 delta = navHit.position - ground;
                if (new Vector2(delta.x, delta.z).magnitude > 1.0f)
                    return false;
            }

            return true;
        }

        public static Vector3 Lift(Vector3 ground) => ground + Vector3.up * GroundLift;

        private bool IsClearOfTrees(Vector3 position, float clearance)
        {
            var p = new Vector2(position.x, position.z);
            Vector2Int cell = TreeCell(p);
            float sqr = clearance * clearance;
            for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!_treeCells.TryGetValue(new Vector2Int(cell.x + dx, cell.y + dz), out List<Vector2> trees))
                    continue;
                foreach (Vector2 tree in trees)
                {
                    if ((tree - p).sqrMagnitude < sqr)
                        return false;
                }
            }

            return true;
        }

        private void IndexTrees()
        {
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                TerrainData data = terrain != null ? terrain.terrainData : null;
                if (data == null)
                    continue;

                Vector3 origin = terrain.transform.position;
                foreach (TreeInstance tree in data.treeInstances)
                {
                    var world = new Vector2(origin.x + tree.position.x * data.size.x, origin.z + tree.position.z * data.size.z);
                    Vector2Int cell = TreeCell(world);
                    if (!_treeCells.TryGetValue(cell, out List<Vector2> list))
                        _treeCells.Add(cell, list = new List<Vector2>());
                    list.Add(world);
                    TreeCount++;
                }
            }
        }

        private static Vector2Int TreeCell(Vector2 p) => new(Mathf.FloorToInt(p.x / TreeCellSize), Mathf.FloorToInt(p.y / TreeCellSize));
    }
}
