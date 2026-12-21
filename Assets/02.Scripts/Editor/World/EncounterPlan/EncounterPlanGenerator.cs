using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UPlayGround.Data.Balance;
using UPlayGround.Data.World;

namespace UPlayGround.Editor.World.EncounterPlan
{
    /// <summary>계획 한 건을 실제 자리에 놓은 결과. 어느 배치 데이터에 들어갈지와 레코드·그룹을 담는다.</summary>
    public sealed class PlacedEncounter
    {
        public string TargetAssetPath;
        public string CellId;
        public string RegionId;
        public string Kind;
        public int Level;
        public Vector3 Center;
        public WorldPlacementGroup Group;
        public readonly List<WorldPlacementRecord> Records = new();
    }

    /// <summary>
    /// 계획의 조우를 권역 안 빈자리에 배치한다. 같은 권역 안에서 이미 고른 자리와 기존 조우에서 가장 먼 곳부터 고르므로
    /// 조우가 한쪽에 몰리지 않는다. 난수는 계획 ID로 고정해 다시 실행해도 같은 결과가 나온다.
    /// </summary>
    public sealed class EncounterPlanGenerator
    {
        private sealed class Candidate
        {
            public Vector3 Ground;
            public string RegionId;
            public float DistanceToOrigin;
            public bool? GroupFlat;
            public bool? BossFlat;
            public bool Used;
        }

        private readonly EncounterPlanContext _context;
        private readonly EncounterSiteFinder _finder;
        private readonly EncounterPlanData _plan;
        private readonly System.Random _random;
        private readonly Dictionary<string, List<Candidate>> _candidatesByRegion = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector2> _regionDistanceRange = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _cellCounters = new(StringComparer.Ordinal);
        private readonly List<Vector2> _chosenSites = new();
        private readonly List<Vector2> _chosenBosses = new();
        private readonly List<Vector3> _chosenInterior = new();

        public readonly List<PlacedEncounter> Placed = new();
        public readonly List<string> Failures = new();

        public EncounterPlanGenerator(EncounterPlanContext context, EncounterSiteFinder finder)
        {
            _context = context;
            _finder = finder;
            _plan = context.Plan;
            _random = new System.Random(StableHash(_plan.planId));
        }

        public int CandidateCount { get; private set; }

        public void Generate()
        {
            BuildCandidates();
            foreach (string kind in new[] { "boss", "humanoid", "pack", "interior" })
            {
                foreach (PlanEncounter encounter in _plan.encounters)
                {
                    if (encounter == null || encounter.kind != kind)
                        continue;
                    for (int i = 0; i < Mathf.Max(1, encounter.count); i++)
                    {
                        PlacedEncounter placed = kind == "interior" ? PlaceInterior(encounter) : PlaceSurface(encounter);
                        if (placed != null)
                            Placed.Add(placed);
                        else
                            Failures.Add($"{encounter.region} {encounter.kind} {DescribeMembers(encounter)} #{i + 1}");
                    }
                }
            }
        }

        // ── 후보 자리 ─────────────────────────────────────────────

        /// <summary>격자 지점 중 지형 위이고, 가장 가까운 권역 기준점과 가장 가까운 기존 조우가 같은 권역을 가리키는 곳만 후보로 둔다.</summary>
        private void BuildCandidates()
        {
            Bounds bounds = TerrainBounds();
            float step = Mathf.Max(8f, _plan.rules.gridStep);
            float margin = Mathf.Max(0f, _plan.rules.edgeMargin);
            var origin = new Vector2(_plan.levelOrigin.x, _plan.levelOrigin.z);

            for (float x = bounds.min.x + margin; x < bounds.max.x - margin; x += step)
            for (float z = bounds.min.z + margin; z < bounds.max.z - margin; z += step)
            {
                if (!_finder.TryProbeTerrain(x, z, out float y))
                    continue;

                RegionProgressionRegion region = RegionProgressionSimulator.AssignRegion(_context.Profile, null, x, z);
                if (region == null || !IsInsideRegion(region.regionId, new Vector2(x, z)))
                    continue;

                if (!_candidatesByRegion.TryGetValue(region.regionId, out List<Candidate> list))
                    _candidatesByRegion.Add(region.regionId, list = new List<Candidate>());
                float distance = Vector2.Distance(origin, new Vector2(x, z));
                list.Add(new Candidate { Ground = new Vector3(x, y, z), RegionId = region.regionId, DistanceToOrigin = distance });
                CandidateCount++;
            }

            foreach (var pair in _candidatesByRegion)
            {
                float min = float.MaxValue, max = float.MinValue;
                foreach (Candidate candidate in pair.Value)
                {
                    min = Mathf.Min(min, candidate.DistanceToOrigin);
                    max = Mathf.Max(max, candidate.DistanceToOrigin);
                }
                _regionDistanceRange[pair.Key] = new Vector2(min, max);
            }
        }

        /// <summary>
        /// 권역 소속 판정. 그 권역의 기존 조우가 가까이 있고, 다른 권역 조우보다 일정 거리 이상 더 가까워야 한다.
        /// 경계에서 섬 맞은편 본토처럼 레벨이 크게 다른 권역이 맞붙는 자리를 걸러낸다.
        /// </summary>
        private bool IsInsideRegion(string regionId, Vector2 point)
        {
            float own = float.MaxValue, other = float.MaxValue;
            foreach (EncounterPlanContext.ExistingCell cell in _context.ExistingCells)
            {
                float d = Vector2.Distance(cell.Position, point);
                if (cell.RegionId == regionId) own = Mathf.Min(own, d);
                else other = Mathf.Min(other, d);
            }

            PlanBand band = _context.FindBand(regionId);
            float reach = band.reach > 0f ? band.reach : _plan.rules.regionReach;
            return own <= reach && other - own >= _plan.rules.regionBoundaryMargin;
        }

        /// <summary>권역별로 후보가 어느 단계에서 걸러지는지 센다. 자리를 못 찾은 원인을 계획에서 고칠 수 있게 한다.</summary>
        public IEnumerable<string> DescribeCandidates()
        {
            foreach (var pair in _candidatesByRegion)
            {
                int free = 0, spaced = 0, flat = 0;
                foreach (Candidate candidate in pair.Value)
                {
                    if (candidate.Used) continue;
                    free++;
                    if (!PassesSpacing(candidate, false)) continue;
                    spaced++;
                    if (IsFlat(candidate, false)) flat++;
                }
                yield return $"  후보 {pair.Key}: 전체 {pair.Value.Count} · 남음 {free} · 간격 통과 {spaced} · 평탄·건조 {flat}";
            }
        }

        private static Bounds TerrainBounds()
        {
            Terrain[] terrains = Terrain.activeTerrains;
            if (terrains.Length == 0)
                throw new InvalidOperationException("열린 씬에 지형이 없습니다. 월드 씬을 먼저 여세요.");

            Bounds bounds = default;
            for (int i = 0; i < terrains.Length; i++)
            {
                Vector3 position = terrains[i].transform.position;
                var tile = new Bounds(position + terrains[i].terrainData.size * 0.5f, terrains[i].terrainData.size);
                if (i == 0) bounds = tile;
                else bounds.Encapsulate(tile);
            }

            return bounds;
        }

        // ── 지표 조우 ─────────────────────────────────────────────

        private PlacedEncounter PlaceSurface(PlanEncounter encounter)
        {
            if (!_candidatesByRegion.TryGetValue(encounter.region, out List<Candidate> candidates))
                return null;

            bool isBoss = encounter.kind == "boss";
            var ranked = new List<(Candidate Candidate, float Score)>();
            foreach (Candidate candidate in candidates)
            {
                if (candidate.Used || !PassesSpacing(candidate, isBoss))
                    continue;
                ranked.Add((candidate, SpreadScore(candidate)));
            }
            ranked.Sort((a, b) => b.Score.CompareTo(a.Score));

            foreach (var (candidate, _) in ranked)
            {
                if (!IsFlat(candidate, isBoss))
                    continue;

                int level = ResolveLevel(encounter, candidate);
                List<string> actorIds = encounter.kind == "humanoid" ? ComposeHumanoids(encounter, level) : ExpandMembers(encounter);
                List<(string ActorId, Vector3 Ground, float Yaw)> slots = ArrangeSurface(candidate.Ground, actorIds);
                if (slots == null)
                    continue;

                candidate.Used = true;
                var xz = new Vector2(candidate.Ground.x, candidate.Ground.z);
                _chosenSites.Add(xz);
                if (isBoss)
                    _chosenBosses.Add(xz);
                return Build(encounter, isBoss ? _plan.bossAssetPath : _plan.fieldAssetPath, candidate.Ground, level, slots, interior: false);
            }

            return null;
        }

        private bool PassesSpacing(Candidate candidate, bool isBoss)
        {
            PlanRules rules = _plan.rules;
            var p = new Vector2(candidate.Ground.x, candidate.Ground.z);
            if (IsWithin(p, _context.SettlementPoints, rules.settlementSpacing)
                || IsWithin(p, _context.OpeningPoints, rules.openingSpacing)
                || IsWithin(p, _chosenSites, rules.siteSpacing))
                return false;

            foreach (Vector3 existing in _context.ExistingPoints)
            {
                if ((new Vector2(existing.x, existing.z) - p).sqrMagnitude < rules.existingSpacing * rules.existingSpacing)
                    return false;
            }

            float bossGap = isBoss ? rules.bossSpacing : rules.existingSpacing * 1.5f;
            return !IsWithin(p, _context.BossPoints, bossGap) && !IsWithin(p, _chosenBosses, bossGap);
        }

        /// <summary>
        /// 기존 조우·이미 고른 자리에서 떨어진 곳을 고르되 상한을 둔다. 상한이 없으면 맵 가장자리·권역 끝으로 몰린다.
        /// 상한에 닿은 후보끼리는 권역 기존 조우의 중심에 가까운 곳을 우선하고, 남은 동점은 고정 난수로 가른다.
        /// </summary>
        private float SpreadScore(Candidate candidate)
        {
            var p = new Vector2(candidate.Ground.x, candidate.Ground.z);
            float nearest = float.MaxValue;
            Vector2 centroid = Vector2.zero;
            int cells = 0;
            foreach (EncounterPlanContext.ExistingCell cell in _context.ExistingCells)
            {
                if (cell.RegionId != candidate.RegionId)
                    continue;
                nearest = Mathf.Min(nearest, Vector2.Distance(cell.Position, p));
                centroid += cell.Position;
                cells++;
            }
            foreach (Vector2 chosen in _chosenSites)
                nearest = Mathf.Min(nearest, Vector2.Distance(chosen, p));

            float spread = Mathf.Min(nearest, _plan.rules.spreadCap);
            float core = cells > 0 ? Vector2.Distance(centroid / cells, p) : 0f;
            return spread - core * 0.15f + (StableHash($"{p.x:0}:{p.y:0}") % 1000) * 0.005f;
        }

        private bool IsFlat(Candidate candidate, bool isBoss)
        {
            PlanRules rules = _plan.rules;
            if (isBoss)
            {
                candidate.BossFlat ??= _finder.IsFlatDryArea(candidate.Ground.x, candidate.Ground.z, candidate.Ground.y, rules.bossFlatRadius, rules.bossMaxHeightDelta);
                return candidate.BossFlat.Value;
            }

            candidate.GroupFlat ??= _finder.IsFlatDryArea(candidate.Ground.x, candidate.Ground.z, candidate.Ground.y, rules.groupFlatRadius, rules.groupMaxHeightDelta);
            return candidate.GroupFlat.Value;
        }

        /// <summary>첫 개체를 중심에, 나머지는 바깥으로 둘러 세운다. 한 개체라도 설 자리가 없으면 이 중심을 버린다.</summary>
        private List<(string, Vector3, float)> ArrangeSurface(Vector3 center, List<string> actorIds)
        {
            var slots = new List<(string, Vector3, float)>();
            var occupied = new List<(Vector3 Position, float Radius)>();
            float angleOffset = (float)_random.NextDouble() * 360f;
            for (int i = 0; i < actorIds.Count; i++)
            {
                EncounterPlanContext.ActorShape shape = _context.RequireActor(actorIds[i]);
                if (!TryFindSurfaceSlot(center, i, shape, occupied, angleOffset, out Vector3 ground, out float yaw))
                    return null;
                occupied.Add((ground, shape.Radius));
                slots.Add((actorIds[i], ground, yaw));
            }

            return slots;
        }

        private bool TryFindSurfaceSlot(
            Vector3 center, int index, EncounterPlanContext.ActorShape shape,
            List<(Vector3 Position, float Radius)> occupied, float angleOffset,
            out Vector3 ground, out float yaw)
        {
            float leaderRadius = occupied.Count > 0 ? occupied[0].Radius : 0f;
            float ring = index == 0 ? 0f : leaderRadius + shape.Radius + 1.8f + (index - 1) / 4 * 2.4f;
            int attempts = index == 0 ? 1 : 16;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                float angle = (angleOffset + index * 97f + attempt * 22.5f) * Mathf.Deg2Rad;
                float radius = ring + (attempt / 8) * 1.5f;
                float x = center.x + Mathf.Cos(angle) * radius;
                float z = center.z + Mathf.Sin(angle) * radius;
                if (!_finder.TryProbeTerrain(x, z, out float y) || Mathf.Abs(y - center.y) > 1.4f || _finder.IsSubmerged(x, y, z))
                    continue;

                var point = new Vector3(x, y, z);
                if (!IsApart(point, shape.Radius, occupied)
                    || !_finder.IsStandable(point, shape.Radius, shape.Height, _plan.rules.treeClearance, null))
                    continue;

                ground = point;
                yaw = index == 0 ? (float)_random.NextDouble() * 360f : Mathf.Atan2(x - center.x, z - center.z) * Mathf.Rad2Deg;
                return true;
            }

            ground = default;
            yaw = 0f;
            return false;
        }

        // ── 실내(갱도) 조우 ───────────────────────────────────────

        /// <summary>기존 갱도 조우 둘레에서 같은 층 바닥을 찾는다. 지표 격자로는 실내 바닥을 알 수 없어서다.</summary>
        private PlacedEncounter PlaceInterior(PlanEncounter encounter)
        {
            var anchors = new List<Vector3>();
            foreach (Vector3 anchor in _context.InteriorAnchors)
            {
                RegionProgressionRegion region = RegionProgressionSimulator.AssignRegion(_context.Profile, null, anchor.x, anchor.z);
                if (region != null && region.regionId == encounter.region)
                    anchors.Add(anchor);
            }

            List<string> actorIds = ExpandMembers(encounter);
            foreach (Vector3 anchor in anchors)
            {
                foreach (float radius in new[] { 14f, 18f, 22f, 26f, 30f })
                {
                    for (int step = 0; step < 12; step++)
                    {
                        float angle = (step * 30f + radius * 7f) * Mathf.Deg2Rad;
                        var near = new Vector3(anchor.x + Mathf.Cos(angle) * radius, anchor.y, anchor.z + Mathf.Sin(angle) * radius);
                        if (!_finder.TryProbeFloor(near, 2.5f, out Vector3 floor, out Collider floorCollider)
                            || IsNearInterior(floor, _plan.rules.interiorSpacing, _plan.rules.interiorSpacing))
                            continue;

                        List<(string, Vector3, float)> slots = ArrangeInterior(floor, floorCollider, actorIds);
                        if (slots == null)
                            continue;

                        _chosenInterior.Add(floor);
                        int level = ResolveLevel(encounter, null);
                        return Build(encounter, _plan.interiorAssetPath, floor, level, slots, interior: true);
                    }
                }
            }

            return null;
        }

        private bool IsNearInterior(Vector3 floor, float existingGap, float chosenGap)
        {
            foreach (Vector3 anchor in _context.InteriorAnchors)
            {
                if ((anchor - floor).sqrMagnitude < existingGap * existingGap)
                    return true;
            }
            foreach (Vector3 chosen in _chosenInterior)
            {
                if ((chosen - floor).sqrMagnitude < chosenGap * chosenGap)
                    return true;
            }

            return false;
        }

        private List<(string, Vector3, float)> ArrangeInterior(Vector3 center, Collider floorCollider, List<string> actorIds)
        {
            var slots = new List<(string, Vector3, float)>();
            var occupied = new List<(Vector3 Position, float Radius)>();
            for (int i = 0; i < actorIds.Count; i++)
            {
                EncounterPlanContext.ActorShape shape = _context.RequireActor(actorIds[i]);
                bool found = false;
                for (int attempt = 0; attempt < (i == 0 ? 1 : 12) && !found; attempt++)
                {
                    float angle = (i * 120f + attempt * 30f) * Mathf.Deg2Rad;
                    float radius = i == 0 ? 0f : 2.2f + attempt / 6 * 1.2f;
                    var near = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    if (!_finder.TryProbeFloor(near, 1.2f, out Vector3 floor, out Collider collider)
                        || !IsApart(floor, shape.Radius, occupied)
                        || !_finder.IsStandable(floor, shape.Radius, shape.Height, 0f, collider))
                        continue;

                    occupied.Add((floor, shape.Radius));
                    slots.Add((actorIds[i], floor, Mathf.Atan2(floor.x - center.x, floor.z - center.z) * Mathf.Rad2Deg));
                    found = true;
                }

                if (!found)
                    return null;
            }

            return slots;
        }

        // ── 구성·레벨·레코드 ──────────────────────────────────────

        private int ResolveLevel(PlanEncounter encounter, Candidate candidate)
        {
            PlanBand band = _context.FindBand(encounter.region);
            float t = encounter.levelT;
            if (t < 0f)
            {
                t = 0.5f;
                if (candidate != null && _regionDistanceRange.TryGetValue(encounter.region, out Vector2 range) && range.y > range.x)
                    t = Mathf.InverseLerp(range.x, range.y, candidate.DistanceToOrigin);
            }

            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(band.min, band.max, Mathf.Clamp01(t))));
        }

        /// <summary>
        /// 대장은 레벨에 맞는 갑옷(정예 이상일 수 있음), 대원은 일반 갑옷까지만 쓴다.
        /// 정예만으로 짠 편대는 처치 시간이 정책 목표를 크게 넘기 때문이다.
        /// </summary>
        private List<string> ComposeHumanoids(PlanEncounter encounter, int level)
        {
            PlanHumanoidRules rules = _plan.humanoid;
            int minSize = encounter.size.Length > 0 ? encounter.size[0] : 3;
            int maxSize = encounter.size.Length > 1 ? encounter.size[1] : minSize;
            int size = _random.Next(minSize, maxSize + 1);

            string leaderArmor = ArmorFor(level);
            string memberArmor = string.CompareOrdinal(leaderArmor, rules.memberArmorMax) > 0 ? rules.memberArmorMax : leaderArmor;
            var ids = new List<string>(size)
            {
                string.Format(rules.idFormat, leaderArmor, rules.leaderWeapons[_random.Next(rules.leaderWeapons.Length)]),
            };

            int offset = _random.Next(rules.memberWeapons.Length);
            for (int i = 1; i < size; i++)
                ids.Add(string.Format(rules.idFormat, memberArmor, rules.memberWeapons[(offset + i - 1) % rules.memberWeapons.Length]));

            if (!string.IsNullOrEmpty(rules.spearActorId) && level <= rules.spearMaxLevel && size >= 3 && _random.NextDouble() < 0.6)
                ids[1] = rules.spearActorId;

            return ids;
        }

        private string ArmorFor(int level)
        {
            foreach (PlanArmorTier tier in _plan.humanoid.armorByLevel)
            {
                if (level <= tier.maxLevel)
                    return tier.armor;
            }

            return _plan.humanoid.armorByLevel[^1].armor;
        }

        private static List<string> ExpandMembers(PlanEncounter encounter)
        {
            var ids = new List<string>();
            foreach (PlanMember member in encounter.members)
            {
                for (int i = 0; i < Mathf.Max(1, member.count); i++)
                    ids.Add(member.actorId);
            }

            return ids;
        }

        private PlacedEncounter Build(
            PlanEncounter encounter, string assetPath, Vector3 center, int level,
            List<(string ActorId, Vector3 Ground, float Yaw)> slots, bool interior)
        {
            PlanRules rules = _plan.rules;
            string cellId = NextCellId(encounter.region);
            bool isBoss = encounter.kind == "boss";
            var placed = new PlacedEncounter
            {
                TargetAssetPath = assetPath,
                CellId = cellId,
                RegionId = encounter.region,
                Kind = encounter.kind,
                Level = level,
                Center = center,
            };

            string groupGuid = null;
            if (slots.Count > 1)
            {
                groupGuid = StableGuid($"{_plan.planId}|{cellId}|group");
                placed.Group = new WorldPlacementGroup
                {
                    groupGuid = groupGuid,
                    displayName = $"{_plan.planId}:{cellId}",
                    position = center,
                };
            }

            for (int i = 0; i < slots.Count; i++)
            {
                string guid = StableGuid($"{_plan.planId}|{cellId}|{i}");
                placed.Records.Add(new WorldPlacementRecord
                {
                    placementGuid = guid,
                    sceneEntityGuid = guid,
                    sourceKind = WorldPlacementSourceKind.ActorDefinition,
                    actorId = slots[i].ActorId,
                    position = EncounterSiteFinder.Lift(slots[i].Ground),
                    rotation = Quaternion.Euler(0f, slots[i].Yaw, 0f),
                    scale = Vector3.one,
                    groupGuid = groupGuid,
                    groupPresetId = _plan.planId,
                    cellId = cellId,
                    initiallyActive = true,
                    spawnWhenNearby = true,
                    monsterActivationRadius = interior ? rules.interiorActivationRadius : isBoss ? rules.bossActivationRadius : rules.activationRadius,
                    monsterActivationHeight = interior ? rules.interiorActivationHeight : ActivationHeight(encounter.region),
                    monsterBaseLevel = level,
                    monsterChaseDistance = interior ? rules.interiorChaseDistance : isBoss ? rules.bossChaseDistance : rules.chaseDistance,
                });
            }

            return placed;
        }

        private float ActivationHeight(string regionId)
        {
            foreach (PlanActivationHeight entry in _plan.rules.activationHeights)
            {
                if (entry.region == regionId)
                    return entry.height;
            }

            return 0f;
        }

        private string NextCellId(string regionId)
        {
            PlanBand band = _context.FindBand(regionId);
            _cellCounters.TryGetValue(regionId, out int count);
            _cellCounters[regionId] = ++count;
            return $"{band.cellPrefix}x{count:00}";
        }

        private static bool IsApart(Vector3 point, float radius, List<(Vector3 Position, float Radius)> occupied)
        {
            foreach (var (position, otherRadius) in occupied)
            {
                float gap = radius + otherRadius + 0.6f;
                if ((new Vector2(position.x, position.z) - new Vector2(point.x, point.z)).sqrMagnitude < gap * gap)
                    return false;
            }

            return true;
        }

        private static bool IsWithin(Vector2 point, List<Vector2> others, float distance)
        {
            float sqr = distance * distance;
            foreach (Vector2 other in others)
            {
                if ((other - point).sqrMagnitude < sqr)
                    return true;
            }

            return false;
        }

        private static string DescribeMembers(PlanEncounter encounter)
        {
            if (encounter.members.Length == 0)
                return encounter.kind;
            var parts = new List<string>();
            foreach (PlanMember member in encounter.members)
                parts.Add($"{member.actorId}×{member.count}");
            return string.Join("+", parts);
        }

        /// <summary>계획 ID·셀·순번에서 만든 고정 GUID. 다시 생성해도 같은 자리의 저장 기록이 이어진다.</summary>
        public static string StableGuid(string key)
        {
            using var md5 = MD5.Create();
            byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(key));
            var builder = new StringBuilder(32);
            foreach (byte b in hash)
                builder.Append(b.ToString("x2"));
            return builder.ToString();
        }

        private static int StableHash(string key)
        {
            unchecked
            {
                int hash = 23;
                foreach (char c in key)
                    hash = hash * 31 + c;
                return hash & 0x7fffffff;
            }
        }
    }
}
