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

namespace UPlayGround.Tool.Editor.Balance
{
    /// <summary>
    /// 권역 성장 시뮬레이션의 레벨별 전투 수치를 실제 데이터로 계산한다.
    /// 파티원은 기본 프로필 + 레벨까지 받은 스킬 포인트의 기대 투자 + 레벨 구간 장비 밴드를
    /// 런타임과 같은 <see cref="CharacterEffectiveStatCalculator"/>로 접고,
    /// 몬스터는 런타임 <see cref="MonsterStatCalculator.CalculateAtLevel"/> 결과를 쓴다.
    /// </summary>
    public sealed class RegionCombatModelProvider : IRegionCombatModel, IRegionPowerBreakdownModel
    {
        private readonly RegionProgressionProfileSO _profile;
        private readonly Dictionary<string, ActorDefinitionSO> _definitions;
        private readonly Dictionary<CharacterActorType, PartyMemberGrowthSO> _growth = new();
        private readonly Dictionary<CharacterActorType, CharacterSkillTreeSO> _trees = new();
        private readonly Dictionary<(CharacterActorType, int), RegionCombatantPower> _memberCache = new();
        private readonly Dictionary<(string, int), RegionMonsterPower> _monsterCache = new();
        private readonly int _pointsPerLevel;
        private readonly CharacterActorType _mainCharacter;
        private MonsterScalingSO _referenceScaling;

        public float ReferenceDanger { get; }

        public RegionCombatModelProvider(RegionProgressionProfileSO profile, Dictionary<string, ActorDefinitionSO> definitions)
        {
            _profile = profile;
            _definitions = definitions;
            _pointsPerLevel = LoadPartyConfig()?.skillPointRule?.perLevel ?? 1;
            LoadGrowthAndTrees();
            _mainCharacter = profile.party != null && profile.party.Count > 0 ? profile.party[0].character : CharacterActorType.Raon;
            ReferenceDanger = ComputeReferenceDanger();
        }

        public RegionCombatantPower GetMember(CharacterActorType character, int level)
        {
            level = Mathf.Max(1, level);
            if (_memberCache.TryGetValue((character, level), out RegionCombatantPower cached))
                return cached;

            RegionCombatantPower power = ToPower(CalculateMemberStats(character, level));
            _memberCache[(character, level)] = power;
            return power;
        }

        /// <summary>전투력 기여 분해용. 스킬 투자나 장비 밴드를 뺀 능력치를 계산한다(캐시하지 않는다).</summary>
        public RegionCombatantPower GetMember(CharacterActorType character, int level, bool includeSkills, bool includeEquipment)
        {
            level = Mathf.Max(1, level);
            if (includeSkills && includeEquipment)
                return GetMember(character, level);
            return ToPower(CalculateMemberStats(character, level, includeSkills, includeEquipment));
        }

        private RegionCombatantPower ToPower(Dictionary<AttributeId, float> stats)
        {
            float attack = Get(stats, Ids.AttackPower);
            float critRate = Mathf.Clamp01(Get(stats, Ids.CritRate));
            float critMultiplier = Mathf.Max(1f, Get(stats, Ids.CritMultiplier));
            float attackSpeed = Mathf.Max(0.1f, Get(stats, Ids.AttackSpeed));
            float health = Get(stats, Ids.MaxHealth);
            float defense = Mathf.Clamp(Get(stats, Ids.Defense), 0f, 0.9f);

            float dps = _profile.referenceLoopDps * attack * (1f + critRate * (critMultiplier - 1f)) * attackSpeed;
            return new RegionCombatantPower(dps, health / (1f - defense));
        }

        public bool TryGetMonster(RegionEncounter encounter, int level, out RegionMonsterPower power)
        {
            power = default;
            if (encounter == null || !_definitions.TryGetValue(encounter.ActorId, out ActorDefinitionSO definition))
                return false;
            if (_monsterCache.TryGetValue((encounter.ActorId, level), out power))
                return true;

            MonsterScalingSO scaling = definition.EffectiveMonsterScaling;
            float health;
            float defense;
            float attack;
            if (scaling != null)
            {
                Dictionary<AttributeId, float> stats = MonsterStatCalculator.CalculateAtLevel(scaling, definition, level);
                health = Get(stats, Ids.MaxHealth);
                defense = Get(stats, Ids.Defense);
                attack = Get(stats, Ids.AttackPower) * scaling.GetBaseAttackDamage(definition.EffectiveGrade);
            }
            else
            {
                // 성장 규칙이 없으면 런타임도 레벨 표기만 바꾸므로 개별 프로필 값을 그대로 쓴다.
                // 1타 기준 피해는 기준 스케일링 에셋의 등급 값을 빌린다.
                health = ReadOwn(definition, Ids.MaxHealth, 160f);
                defense = ReadOwn(definition, Ids.Defense, 0f);
                float baseDamage = _referenceScaling != null ? _referenceScaling.GetBaseAttackDamage(definition.EffectiveGrade) : DefaultBaseAttackDamage;
                attack = ReadOwn(definition, Ids.AttackPower, 1f) * baseDamage;
            }

            power = new RegionMonsterPower(health, Mathf.Clamp01(defense), attack);
            _monsterCache[(encounter.ActorId, level)] = power;
            return true;
        }

        /// <summary>레벨별 기대 스탯. 포인트는 트리 전체 비용 대비 비율로 모든 스탯 노드에 고르게 투자한 것으로 본다.</summary>
        public Dictionary<AttributeId, float> CalculateMemberStats(CharacterActorType character, int level)
            => CalculateMemberStats(character, level, true, true);

        public Dictionary<AttributeId, float> CalculateMemberStats(CharacterActorType character, int level, bool includeSkills, bool includeEquipment)
        {
            _growth.TryGetValue(character, out PartyMemberGrowthSO growth);
            var modifiers = new List<SkillStatModifierEntry>();
            if (includeSkills)
                AddSkillInvestment(character, level, modifiers);
            if (includeEquipment)
                AddEquipmentBand(level, modifiers);
            return CharacterEffectiveStatCalculator.Calculate(PartyPowerCalculator.CalculateBaseStats(growth), null, modifiers);
        }

        private void AddSkillInvestment(CharacterActorType character, int level, List<SkillStatModifierEntry> modifiers)
        {
            if (!_trees.TryGetValue(character, out CharacterSkillTreeSO tree) || tree?.nodes == null)
                return;

            int totalCost = 0;
            foreach (SkillNodeDefinition node in tree.nodes)
            {
                if (node != null && !node.IsGrantedByDefault)
                    totalCost += Mathf.Max(1, node.cost) * Mathf.Max(1, node.maxRank);
            }

            if (totalCost <= 0)
                return;

            float fraction = Mathf.Clamp01((level - 1) * (float)_pointsPerLevel / totalCost);
            foreach (SkillNodeDefinition node in tree.nodes)
            {
                if (node?.effects == null || node.IsGrantedByDefault)
                    continue;
                foreach (SkillNodeEffect effect in node.effects)
                {
                    if (effect is StatDeltaEffect stat && stat.AttributeId.IsValid)
                        modifiers.Add(new SkillStatModifierEntry(stat.AttributeId, stat.operation, stat.valuePerRank * Mathf.Max(1, node.maxRank) * fraction));
                }
            }
        }

        private void AddEquipmentBand(int level, List<SkillStatModifierEntry> modifiers)
        {
            RegionEquipmentBand band = null;
            foreach (RegionEquipmentBand candidate in _profile.equipmentBands)
            {
                if (candidate != null && candidate.levelMin <= level && (band == null || candidate.levelMin > band.levelMin))
                    band = candidate;
            }

            if (band == null)
                return;

            modifiers.Add(new SkillStatModifierEntry(GrowthAttributeCatalog.Health, AttributeModifierOperation.Multiply, 1f + band.healthBonus));
            modifiers.Add(new SkillStatModifierEntry(GrowthAttributeCatalog.AttackPower, AttributeModifierOperation.Multiply, 1f + band.attackBonus));
            modifiers.Add(new SkillStatModifierEntry(GrowthAttributeCatalog.Defense, AttributeModifierOperation.Add, band.defenseAdd));
            modifiers.Add(new SkillStatModifierEntry(GrowthAttributeCatalog.Critical, AttributeModifierOperation.Add, band.critAdd));
        }

        private float ComputeReferenceDanger()
        {
            RegionCombatantPower main = GetMember(_mainCharacter, 1);
            ActorDefinitionSO reference = null;
            foreach (ActorDefinitionSO definition in _definitions.Values)
            {
                if (definition == null || definition.EffectiveGrade != MonsterActorGrade.Normal || definition.EffectiveMonsterScaling == null)
                    continue;
                // 공용 기본 스케일링을 쓰는 일반 몬스터를 우선해 기준이 로드 순서에 흔들리지 않게 한다.
                if (reference == null || definition.EffectiveMonsterScaling.name == DefaultScalingName)
                    reference = definition;
                if (definition.EffectiveMonsterScaling.name == DefaultScalingName)
                    break;
            }

            float attack = DefaultBaseAttackDamage;
            _referenceScaling = reference != null ? reference.EffectiveMonsterScaling : null;
            if (reference != null)
            {
                Dictionary<AttributeId, float> stats = MonsterStatCalculator.Calculate(reference.EffectiveMonsterScaling, MonsterActorGrade.Normal, 1);
                attack = Get(stats, Ids.AttackPower) * reference.EffectiveMonsterScaling.GetBaseAttackDamage(MonsterActorGrade.Normal);
            }

            return attack / Mathf.Max(1f, main.EffectiveHealth);
        }

        private const float DefaultBaseAttackDamage = 20f;
        private const string DefaultScalingName = "MonsterScaling_Default";

        private static class Ids
        {
            public static readonly AttributeId MaxHealth = new("Vital.MaxHealth");
            public static readonly AttributeId AttackPower = new("Combat.AttackPower");
            public static readonly AttributeId Defense = new("Combat.Defense");
            public static readonly AttributeId CritRate = new("Combat.CritRate");
            public static readonly AttributeId CritMultiplier = new("Combat.CritMultiplier");
            public static readonly AttributeId AttackSpeed = new("Combat.AttackSpeed");
        }

        private void LoadGrowthAndTrees()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:PartyMemberGrowthSO"))
            {
                var growth = AssetDatabase.LoadAssetAtPath<PartyMemberGrowthSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (growth != null && !_growth.ContainsKey(growth.characterType))
                    _growth.Add(growth.characterType, growth);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:CharacterSkillTreeSO"))
            {
                var tree = AssetDatabase.LoadAssetAtPath<CharacterSkillTreeSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (tree != null && !_trees.ContainsKey(tree.characterType))
                    _trees.Add(tree.characterType, tree);
            }
        }

        private static PartyConfigSO LoadPartyConfig()
        {
            string[] guids = AssetDatabase.FindAssets("t:PartyConfigSO");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<PartyConfigSO>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static float ReadOwn(ActorDefinitionSO definition, AttributeId id, float fallback)
            => definition.attributeProfile != null && definition.attributeProfile.TryGetBaseValue(id, out float value) ? value : fallback;

        private static float Get(Dictionary<AttributeId, float> stats, AttributeId id)
            => stats != null && stats.TryGetValue(id, out float value) ? value : 0f;
    }
}
#endif
