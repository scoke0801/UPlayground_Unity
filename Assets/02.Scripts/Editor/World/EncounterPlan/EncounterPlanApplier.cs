using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UPlayGround.Data.Balance;
using UPlayGround.Data.World;

namespace UPlayGround.Editor.World.EncounterPlan
{
    /// <summary>
    /// 몬스터 배치 확장 계획을 적용한다. 권역 레벨 구간 재조정, 종 계열 갱신, 신규 조우 생성을 한 Undo 묶음으로 처리하고
    /// 도중에 실패하면 전부 되돌린다. 같은 계획을 다시 적용하면 이전에 만든 조우를 지우고 새로 만든다.
    /// 사람용 반복 도구가 아니라 저작 작업용이라 툴 런처에 올리지 않는다. MCP execute_code로 Run을 호출한다.
    /// </summary>
    public static class EncounterPlanApplier
    {
        public const string DefaultPlanPath = "Assets/10.Datas/Map/Placement/Plans/RiverBasin4km_MonsterExpansion.json";

        /// <summary>write가 false면 에셋을 바꾸지 않고 결과만 보고한다.</summary>
        public static string Run(string planPath, bool write)
        {
            EncounterPlanData plan = JsonUtility.FromJson<EncounterPlanData>(File.ReadAllText(planPath, Encoding.UTF8));
            RequireEditableWorldScene(plan);

            var context = new EncounterPlanContext(plan);
            Vector3 navProbe = context.ExistingPoints.Count > 0 ? context.ExistingPoints[0] : Vector3.zero;
            var finder = new EncounterSiteFinder(navProbe, plan.rules.requireNavMesh);
            var generator = new EncounterPlanGenerator(context, finder);
            generator.Generate();

            var report = new StringBuilder();
            AppendSummary(report, context, finder, generator);
            if (!write)
                return "[미리보기 · 저장 안 함]\n" + report;

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName($"몬스터 배치 계획 적용 {plan.planId}");
            try
            {
                report.AppendLine(RemapLevels(context));
                report.AppendLine(UpdateSpeciesFamilies(context));
                WritePlacements(context, generator.Placed);
                AssetDatabase.SaveAssets();
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                throw;
            }

            Undo.CollapseUndoOperations(undoGroup);
            return "[저장함]\n" + report;
        }

        private static void RequireEditableWorldScene(EncounterPlanData plan)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play 중에는 적용할 수 없습니다.");
            var scene = EditorSceneManager.GetSceneByPath(plan.worldScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                throw new InvalidOperationException($"월드 씬을 먼저 여세요: {plan.worldScenePath}");
        }

        // ── 레벨 구간 재조정 ──────────────────────────────────────

        /// <summary>
        /// 권역 목표 레벨을 새 구간으로 바꾸고 기존 배치 레벨을 같은 비율로 옮긴다.
        /// 프로필이 이전 구간 그대로일 때만 옮겨 두 번 적용되지 않게 한다. 레벨 0 레코드는 그대로 둔다.
        /// </summary>
        private static string RemapLevels(EncounterPlanContext context)
        {
            RegionProgressionProfileSO profile = context.Profile;
            EncounterPlanData plan = context.Plan;
            if (MatchesBands(profile, plan.bands))
                return "레벨 구간: 이미 새 구간이라 재조정을 건너뜀";
            if (!MatchesBands(profile, plan.previousBands))
                throw new InvalidOperationException("권역 목표 레벨이 계획의 이전 구간·새 구간 어느 쪽과도 다릅니다. 계획을 먼저 고치세요.");

            int changed = 0;
            foreach (string path in plan.remapAssetPaths)
            {
                var data = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(path)
                           ?? throw new InvalidOperationException($"배치 데이터를 찾지 못했습니다: {path}");
                Undo.RecordObject(data, "레벨 구간 재조정");
                foreach (WorldPlacementRecord record in data.Records)
                {
                    if (record == null || context.IsPlanRecord(record) || string.IsNullOrEmpty(record.actorId) || record.monsterBaseLevel <= 0)
                        continue;

                    RegionProgressionRegion region = RegionProgressionSimulator.AssignRegion(profile, record.cellId, record.position.x, record.position.z);
                    if (region == null)
                        continue;

                    int remapped = Remap(record.monsterBaseLevel, FindBand(plan.previousBands, region.regionId), FindBand(plan.bands, region.regionId));
                    if (remapped != record.monsterBaseLevel)
                    {
                        record.monsterBaseLevel = remapped;
                        changed++;
                    }
                }
                EditorUtility.SetDirty(data);
            }

            Undo.RecordObject(profile, "레벨 구간 재조정");
            foreach (RegionProgressionRegion region in profile.regions)
            {
                PlanBand band = FindBand(plan.bands, region.regionId);
                region.targetLevelMin = band.min;
                region.targetLevelMax = band.max;
            }
            EditorUtility.SetDirty(profile);
            return $"레벨 구간: 권역 {profile.regions.Count}곳 목표 레벨 교체, 기존 배치 레벨 {changed}건 이동";
        }

        /// <summary>구간 안의 상대 위치를 유지하고, 구간 밖 개체(의도한 강적)도 같은 배율로 옮긴다.</summary>
        public static int Remap(int level, PlanBand from, PlanBand to)
        {
            float scale = from.max > from.min ? (float)(to.max - to.min) / (from.max - from.min) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(to.min + (level - from.min) * scale));
        }

        private static bool MatchesBands(RegionProgressionProfileSO profile, PlanBand[] bands)
        {
            foreach (RegionProgressionRegion region in profile.regions)
            {
                PlanBand band = FindBand(bands, region.regionId);
                if (band.min != region.targetLevelMin || band.max != region.targetLevelMax)
                    return false;
            }

            return true;
        }

        private static PlanBand FindBand(PlanBand[] bands, string regionId)
        {
            foreach (PlanBand band in bands)
            {
                if (band.region == regionId)
                    return band;
            }

            throw new InvalidOperationException($"권역 '{regionId}'의 구간이 계획에 없습니다.");
        }

        // ── 종 계열 ───────────────────────────────────────────────

        private static string UpdateSpeciesFamilies(EncounterPlanContext context)
        {
            RegionProgressionProfileSO profile = context.Profile;
            Undo.RecordObject(profile, "종 계열 갱신");
            int added = 0, replaced = 0;
            foreach (PlanSpeciesFamily update in context.Plan.speciesFamilyUpdates)
            {
                RegionSpeciesFamily family = profile.speciesFamilies.Find(f => f != null && f.label == update.label);
                if (family == null)
                {
                    profile.speciesFamilies.Add(family = new RegionSpeciesFamily { label = update.label });
                    added++;
                }
                else
                {
                    replaced++;
                }

                family.actorIdPrefixes = new List<string>(update.actorIdPrefixes);
                family.allowedRegionIds = new List<string>(update.allowedRegionIds);
            }

            EditorUtility.SetDirty(profile);
            return $"종 계열: 추가 {added}, 교체 {replaced}";
        }

        // ── 배치 데이터 쓰기 ──────────────────────────────────────

        private static void WritePlacements(EncounterPlanContext context, List<PlacedEncounter> placed)
        {
            string planId = context.Plan.planId;
            foreach (string path in new[] { context.Plan.fieldAssetPath, context.Plan.bossAssetPath, context.Plan.interiorAssetPath })
            {
                var data = AssetDatabase.LoadAssetAtPath<WorldPlacementDataSO>(path)
                           ?? throw new InvalidOperationException($"배치 데이터를 찾지 못했습니다: {path}");

                var records = new List<WorldPlacementRecord>();
                foreach (WorldPlacementRecord record in data.Records)
                {
                    if (!context.IsPlanRecord(record))
                        records.Add(record);
                }

                var groups = new List<WorldPlacementGroup>();
                foreach (WorldPlacementGroup group in data.RuntimeGroups)
                {
                    if (group != null && !(group.displayName ?? string.Empty).StartsWith(planId + ":", StringComparison.Ordinal))
                        groups.Add(group);
                }

                foreach (PlacedEncounter encounter in placed)
                {
                    if (encounter.TargetAssetPath != path)
                        continue;
                    records.AddRange(encounter.Records);
                    if (encounter.Group != null)
                        groups.Add(encounter.Group);
                }

                Undo.RecordObject(data, "몬스터 배치 계획 적용");
                data.SetRecords(records);
                data.SetRuntimeGroups(groups);
                EditorUtility.SetDirty(data);
            }
        }

        // ── 보고 ──────────────────────────────────────────────────

        private static void AppendSummary(StringBuilder report, EncounterPlanContext context, EncounterSiteFinder finder, EncounterPlanGenerator generator)
        {
            int monsters = 0;
            var byRegion = new SortedDictionary<string, (int Sites, int Monsters, int MinLevel, int MaxLevel)>(StringComparer.Ordinal);
            foreach (PlacedEncounter encounter in generator.Placed)
            {
                monsters += encounter.Records.Count;
                byRegion.TryGetValue(encounter.RegionId, out var entry);
                byRegion[encounter.RegionId] = (entry.Sites + 1, entry.Monsters + encounter.Records.Count,
                    entry.Sites == 0 ? encounter.Level : Mathf.Min(entry.MinLevel, encounter.Level),
                    Mathf.Max(entry.MaxLevel, encounter.Level));
            }

            report.AppendLine($"후보 지점 {generator.CandidateCount} · 지형 나무 {finder.TreeCount} · 길찾기 검사 {(finder.HasNavMesh ? "사용" : "끔")}");
            report.AppendLine($"기존 배치 {context.ExistingPoints.Count} · 제외 지점 {context.SettlementPoints.Count}");
            report.AppendLine($"신규 조우 {generator.Placed.Count}곳 · 몬스터 {monsters} · 실패 {generator.Failures.Count}");
            foreach (var pair in byRegion)
                report.AppendLine($"  {pair.Key}: {pair.Value.Sites}곳 {pair.Value.Monsters}마리 Lv.{pair.Value.MinLevel}~{pair.Value.MaxLevel}");
            foreach (string line in generator.DescribeCandidates())
                report.AppendLine(line);
            foreach (string failure in generator.Failures)
                report.AppendLine($"  자리 없음: {failure}");
            foreach (PlacedEncounter encounter in generator.Placed)
            {
                var members = new List<string>();
                foreach (WorldPlacementRecord record in encounter.Records)
                    members.Add(record.actorId);
                report.AppendLine($"  {encounter.CellId} {encounter.Kind} Lv.{encounter.Level} ({encounter.Center.x:0},{encounter.Center.y:0},{encounter.Center.z:0}) {string.Join(",", members)}");
            }
        }
    }
}
