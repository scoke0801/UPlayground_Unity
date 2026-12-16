#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Balance;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.World;

namespace UPlayGround.Tool.Editor.Balance
{
    /// <summary>
    /// 권역 성장 시뮬레이션 입력을 에셋에서 읽는다. 배치 레코드와 ActorDefinitionSO를 합쳐
    /// <see cref="RegionEncounter"/> 목록을 만들고, 레벨 곡선과 레벨별 몬스터 능력치 배율을 제공한다. 에셋을 수정하지 않는다.
    /// </summary>
    public sealed class RegionProgressionDataLoader
    {
        private const double FallbackBaseExp = 100.0;
        private const double FallbackExponent = 1.5;

        private readonly Dictionary<string, ActorDefinitionSO> _definitions = new(StringComparer.Ordinal);

        public readonly List<RegionEncounter> Encounters = new();
        public readonly List<string> LoadWarnings = new();
        public LevelCurveSO LevelCurve { get; private set; }

        private RegionCombatModelProvider _combatModel;

        /// <summary>배치에 쓰인 액터 정의로 레벨별 전투 수치 모델을 만든다. 한 번 만들면 재사용한다.</summary>
        public RegionCombatModelProvider GetCombatModel(RegionProgressionProfileSO profile)
            => _combatModel ??= new RegionCombatModelProvider(profile, _definitions);

        public static RegionProgressionDataLoader Load(RegionProgressionProfileSO profile)
        {
            var loader = new RegionProgressionDataLoader();
            if (profile == null)
                return loader;

            loader.LoadDefinitions(CollectActorIds(profile));
            loader.LevelCurve = profile.levelCurve != null ? profile.levelCurve : FindGrowthCurve();
            loader.ReadPlacements(profile);
            return loader;
        }

        /// <summary>런타임 PartyManager와 같은 성장 곡선의 레벨 차 경험치 배율.</summary>
        public float GetLevelGapMultiplier(int sourceLevel, int memberLevel, int partyTopLevel)
            => LevelCurve != null ? LevelCurve.GetLevelGapMultiplier(sourceLevel, memberLevel, partyTopLevel) : 1f;

        public long GetRequiredExp(int level)
        {
            if (LevelCurve != null)
                return LevelCurve.GetRequiredExp(level);

            double required = FallbackBaseExp * Math.Pow(Math.Max(1, level), FallbackExponent);
            return (long)Math.Max(1.0, Math.Round(required, MidpointRounding.AwayFromZero));
        }

        /// <summary>
        /// 배치에 쓰인 액터 정의만 읽는다. 전체 정의를 읽으면 참조 프리팹까지 끌려와 수십 초가 걸리므로
        /// 파일명에 actorId가 들어간 후보를 먼저 읽고, 못 찾은 ID만 전체 후보에서 찾는다.
        /// </summary>
        private void LoadDefinitions(HashSet<string> actorIds)
        {
            string[] paths = Array.ConvertAll(AssetDatabase.FindAssets("t:ActorDefinitionSO"), AssetDatabase.GUIDToAssetPath);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                foreach (string actorId in actorIds)
                {
                    if (fileName.StartsWith(actorId, StringComparison.Ordinal))
                    {
                        TryRegister(path, actorIds);
                        visited.Add(path);
                        break;
                    }
                }
            }

            foreach (string path in paths)
            {
                if (_definitions.Count >= actorIds.Count)
                    return;
                if (visited.Add(path))
                    TryRegister(path, actorIds);
            }
        }

        private void TryRegister(string path, HashSet<string> actorIds)
        {
            var definition = AssetDatabase.LoadAssetAtPath<ActorDefinitionSO>(path);
            if (definition == null || !actorIds.Contains(definition.actorId))
                return;
            if (!_definitions.ContainsKey(definition.actorId))
                _definitions.Add(definition.actorId, definition);
        }

        private static HashSet<string> CollectActorIds(RegionProgressionProfileSO profile)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldPlacementDataSO data in profile.placementData)
            {
                if (data == null)
                    continue;
                foreach (WorldPlacementRecord record in data.Records)
                {
                    if (record != null && !string.IsNullOrEmpty(record.actorId))
                        ids.Add(record.actorId);
                }
            }

            return ids;
        }

        private void ReadPlacements(RegionProgressionProfileSO profile)
        {
            foreach (WorldPlacementDataSO data in profile.placementData)
            {
                if (data == null)
                    continue;

                IReadOnlyList<WorldPlacementRecord> records = data.Records;
                for (int i = 0; i < records.Count; i++)
                {
                    WorldPlacementRecord record = records[i];
                    if (record == null
                        || !record.initiallyActive
                        || record.sourceKind != WorldPlacementSourceKind.ActorDefinition
                        || string.IsNullOrEmpty(record.actorId))
                        continue;

                    if (!_definitions.TryGetValue(record.actorId, out ActorDefinitionSO definition))
                    {
                        LoadWarnings.Add($"{data.name}: 액터 정의 없음 '{record.actorId}'");
                        continue;
                    }

                    if ((definition.actorType & ActorType.Monster) == 0)
                        continue;

                    Encounters.Add(BuildEncounter(profile, record, definition));
                }
            }
        }

        private static RegionEncounter BuildEncounter(
            RegionProgressionProfileSO profile,
            WorldPlacementRecord record,
            ActorDefinitionSO definition)
        {
            RegionProgressionRegion region = RegionProgressionSimulator.AssignRegion(
                profile, record.cellId, record.position.x, record.position.z);

            int definitionLevel = definition.EffectiveLevel;
            bool fallback = record.monsterBaseLevel <= 0;
            int level = record.monsterBaseLevel;
            if (fallback)
                level = region != null && region.defaultPlacementLevel > 0 ? region.defaultPlacementLevel : definitionLevel;

            MonsterActorGrade grade = definition.EffectiveGrade;
            RegionDropEstimator.Estimate(definition.EffectiveDropTable, out float materials, out float equipment);
            return new RegionEncounter
            {
                CellId = record.cellId,
                RegionId = region?.regionId,
                ActorId = record.actorId,
                PlacementLevel = Mathf.Max(1, level),
                DefinitionLevel = definitionLevel,
                Grade = grade,
                BaseExp = definition.EffectiveExpReward,
                X = record.position.x,
                Y = record.position.y,
                Z = record.position.z,
                LevelFromFallback = fallback,
                LevelIsLabelOnly = definition.EffectiveMonsterScaling == null,
                IsPermanent = grade == MonsterActorGrade.Boss || !string.IsNullOrEmpty(record.monsterDefeatedFlag),
                ExpectedMaterials = materials,
                ExpectedEquipment = equipment,
            };
        }

        private static LevelCurveSO FindGrowthCurve()
        {
            string[] guids = AssetDatabase.FindAssets("t:PartyMemberGrowthSO");
            Array.Sort(guids, StringComparer.Ordinal);
            for (int i = 0; i < guids.Length; i++)
            {
                var growth = AssetDatabase.LoadAssetAtPath<PartyMemberGrowthSO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (growth != null && growth.levelCurve != null)
                    return growth.levelCurve;
            }

            return null;
        }
    }
}
#endif
