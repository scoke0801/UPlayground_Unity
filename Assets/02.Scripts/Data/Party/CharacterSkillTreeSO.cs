using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Ability;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Stat;

namespace UPlayGround.Data.Party
{
    public readonly struct GrowthChallenge
    {
        public readonly string Action;
        public readonly int Count, Goal, Points;
        public bool Complete => Goal > 0 && Count >= Goal;

        public GrowthChallenge(string action, int count, int goal, int points)
        {
            Action = action;
            Count = count;
            Goal = goal;
            Points = points;
        }
    }

    [Serializable]
    public sealed class SkillPointRule
    {
        [Min(0)] public int perLevel = 1;
        [Min(0)] public int regionCap = 6;
        [Min(0)] public int personalCap = 6;
        [Min(0)] public int challengeCap = 6;
        public int[] trainingLevels = { 1, 10, 25, 50 };
        public int[] trainingCaps = { 2, 5, 8, 12 };
        [Min(1)] public int secondTraitLevel = 35;
        [Min(1)] public int challengePoints = 2;
        public int[] challengeGoals = { 3, 2, 1 };
        public GrowthTraitRules traits = new();

        public int Limit(string source, int level)
        {
            switch (source)
            {
                case "region": return regionCap;
                case "personal": return personalCap;
                case "challenge": return challengeCap;
                case "training":
                case "potion":
                    for (int i = Math.Min(trainingLevels?.Length ?? 0, trainingCaps?.Length ?? 0) - 1; i >= 0; i--)
                        if (level >= trainingLevels[i]) return trainingCaps[i];
                    break;
            }
            return 0;
        }

        public int TotalPointsAtLevel(int level)
        {
            int completedLevelUps = Mathf.Max(0, level - 1);
            return completedLevelUps * Mathf.Max(0, perLevel);
        }
    }

    /// <summary>재사용 시간은 트리의 특성 번호 순서다.</summary>
    [Serializable]
    public sealed class GrowthTraitRules
    {
        public float[] cooldowns = { 5, 6, 8, 8, 12, 0 };
        public float dodgeWindow = 2, breakBonus = .25f;
        public float cooldownRefund = 1;
        public float lowStamina = .3f, staminaGain = 15;
        public int requiredHits = 3;
        public float guardWindow = 3, costReduction = .2f;
        public float breakWindow = 4, damageBonus = .1f;
        public float lowHealth = .3f, protectionWindow = 5, reduction = .15f;
    }

    /// <summary>한 인물의 전투 상태. 장착 칸이 바뀌어도 발동 시각은 유지한다.</summary>
    public sealed class GrowthCombatState
    {
        public readonly GrowthTraitRules rules;
        private readonly float[] _ready = new float[6];
        private readonly Action<int> _activated;
        private readonly Action<int> _challenge;
        private int _equipped;
        private int _attempted;
        private float _dodgeUntil, _guardUntil, _bonusUntil, _protectedUntil;
        private bool _rescued, _hit;
        private int _hits;

        public GrowthCombatState(GrowthTraitRules config, Action<int> activated, Action<int> challenge)
        {
            rules = config;
            _activated = activated;
            _challenge = challenge;
        }

        public void Equip(int mask)
        {
            if (_equipped == mask) return;
            _equipped = mask;
            _hits = 0;
            _guardUntil = _bonusUntil = _protectedUntil = 0;
        }

        public void EndBattle()
        {
            _rescued = false;
            _attempted = _hits = 0;
            _dodgeUntil = _guardUntil = _bonusUntil = _protectedUntil = 0;
        }

        private bool Ready(int index, float now) => (_equipped & (1 << index)) != 0 && now >= _ready[index];

        private void Activate(int index, float now)
        {
            _ready[index] = now + rules.cooldowns[index];
            _activated?.Invoke(index);
        }

        public void Challenge(int index)
        {
            if ((_attempted & (1 << index)) != 0) return;
            _attempted |= 1 << index;
            _challenge?.Invoke(index);
        }

        public void Dodge(float now) => _dodgeUntil = now + rules.dodgeWindow;
        public void Guard(float now) => _guardUntil = now + rules.guardWindow;
        public float Cost(float now) => Ready(3, now) && now < _guardUntil ? 1f - rules.costReduction : 1f;
        public float Damage(float now) => now < _bonusUntil ? 1f + rules.damageBonus : 1f;
        public float Taken(float now) => now < _protectedUntil ? 1f - rules.reduction : 1f;

        public void Commit(bool skill, float now)
        {
            _hit = false;
            if (!skill || Cost(now) >= 1f) return;
            _guardUntil = 0;
            Activate(3, now);
        }

        public void Hurt(float before, float after, float now)
        {
            if (_rescued || !Ready(5, now) || after <= 0 || before < rules.lowHealth || after >= rules.lowHealth) return;
            _rescued = true;
            _protectedUntil = now + rules.protectionWindow;
            Activate(5, now);
        }

        public void Break(bool interrupted, float now)
        {
            if (interrupted) Challenge(1);
            if (!Ready(4, now)) return;
            _bonusUntil = now + rules.breakWindow;
            Activate(4, now);
        }

        public float Strike(bool heavy, bool basic, bool finisher, float stamina, float now,
            out float recover, out float refund)
        {
            recover = refund = 0;
            if (_hit) return 1f;
            _hit = true;
            if (finisher && Ready(1, now))
            {
                refund = rules.cooldownRefund;
                Activate(1, now);
            }
            if (basic && Ready(2, now))
            {
                if (stamina > rules.lowStamina) _hits = 0;
                else if (++_hits >= rules.requiredHits)
                {
                    _hits = 0;
                    recover = rules.staminaGain;
                    Activate(2, now);
                }
            }
            if (!heavy || now >= _dodgeUntil) return 1f;
            _dodgeUntil = 0;
            Challenge(0);
            if (!Ready(0, now)) return 1f;
            Activate(0, now);
            return 1f + rules.breakBonus;
        }
    }

    /// <summary>표시와 결제에서 같은 순서와 비용으로 검증하는 일괄 습득 경로.</summary>
    public sealed class SkillPurchasePlan
    {
        public readonly int Cost, RequiredLevel;
        public readonly IReadOnlyList<SkillNodeDefinition> Steps;

        private SkillPurchasePlan(List<SkillNodeDefinition> steps, int cost, int requiredLevel)
        {
            Steps = steps.ToArray();
            Cost = cost;
            RequiredLevel = requiredLevel;
        }

        public static SkillPurchasePlan Build(CharacterSkillTreeSO tree, SkillNodeDefinition target,
            int level, Func<string, int> rank)
        {
            if (!tree || target == null || target.IsGrantedByDefault || rank(target.NormalizedId) >= target.maxRank)
                return null;
            var choices = new Dictionary<SkillNodeDefinition, string>();
            var visited = new HashSet<SkillNodeDefinition>();
            var visiting = new HashSet<SkillNodeDefinition>();
            var steps = new List<SkillNodeDefinition>();
            SkillPurchasePlan best = null;
            SkillNodeDefinition fork = null;
            int cost = 0, required = 0;
            Search();
            return best;

            // 여러 필수 경로가 한 선행을 공유할 수 있어 합류마다 따로 최솟값을 더하지 않는다.
            void Search()
            {
                visited.Clear();
                visiting.Clear();
                steps.Clear();
                cost = required = 0;
                fork = null;
                if (Visit(target))
                {
                    bool usable = required <= level;
                    if (best == null || (usable && best.RequiredLevel > level)
                        || (usable == (best.RequiredLevel <= level) && cost < best.Cost))
                        best = new SkillPurchasePlan(steps, cost, required);
                    return;
                }
                var split = fork;
                if (split == null) return;
                foreach (var parent in split.requiredNodeIds)
                {
                    choices[split] = parent;
                    Search();
                }
                choices.Remove(split);
            }

            bool Visit(SkillNodeDefinition node)
            {
                if (node == null) return false;
                if (visited.Contains(node)) return true;
                if (!visiting.Add(node)) return false;
                if (node.additionalRequiredNodeIds != null)
                    foreach (var id in node.additionalRequiredNodeIds)
                        if (!Visit(tree.FindNode(id))) return false;
                if (node.anyParent && node.requiredNodeIds is { Count: > 1 })
                {
                    if (!choices.TryGetValue(node, out var chosen))
                    {
                        fork = node;
                        return false;
                    }
                    if (!Visit(tree.FindNode(chosen))) return false;
                }
                else if (node.requiredNodeIds != null)
                    foreach (var id in node.requiredNodeIds)
                        if (!Visit(tree.FindNode(id))) return false;

                visiting.Remove(node);
                visited.Add(node);
                if (node != target && (node.IsGrantedByDefault || rank(node.NormalizedId) > 0)) return true;
                if (node.cost <= 0 || node.maxRank < 1 || node.cost > int.MaxValue - cost) return false;
                cost += node.cost;
                required = Math.Max(required, node.requiredLevel);
                steps.Add(node);
                return true;
            }
        }
    }

    public enum SkillNodeBlockReason
    {
        None,
        InsufficientPoints,
        MissingPrerequisite,
        LevelTooLow,
        MaxRank,
        MissingTree,
        MissingNode,
        IncompatibleSave,
    }

    public enum AbilityScalarKind
    {
        Damage,
        BreakDamage,
        Cooldown,
        Cost,
    }

    [CreateAssetMenu(
        fileName = "CharacterSkillTree_",
        menuName = "UPlayGround/파티/Character Skill Tree")]
    public sealed class CharacterSkillTreeSO : ScriptableObject
    {
        public CharacterActorType characterType;

        [Tooltip("저장된 노드 ID를 해석하는 스킬 트리 스키마 버전입니다. 노드 ID를 삭제하거나 의미를 바꿀 때 증가시킵니다.")]
        [Min(1)] public int skillTreeVersion = 1;

        /// <summary>이 캐릭터가 저장한 이전 기술을 현재 등록 가능한 기술로 연결한다.</summary>
        [Serializable]
        public sealed class SkillReplacement
        {
            public string previous;
            public string current;
        }

        public List<SkillReplacement> skillReplacements = new();

        /// <summary>이미 이행한 ID와 미확인 ID는 그대로 보존한다.</summary>
        public string ResolveSavedSkill(string id)
        {
            if (string.IsNullOrEmpty(id) || skillReplacements == null) return id;
            foreach (var replacement in skillReplacements)
                if (replacement != null && replacement.previous == id)
                    return replacement.current;
            return id;
        }

        [Tooltip("이전 버전의 노드 ID를 현재 ID로 옮기는 순차 마이그레이션 규칙입니다.")]
        public List<SkillNodeIdMigration> nodeIdMigrations = new();

        [Header("기본 전투 해금")]
        [Min(0)] public int initiallyUnlockedLightComboCount = 6;
        [Min(0)] public int initiallyUnlockedHeavyComboCount = 2;

        public List<SkillNodeDefinition> nodes = new();

        /// <summary>공격 체인별로 캐릭터 획득 즉시 사용할 수 있는 타수를 반환한다.</summary>
        public int GetInitiallyUnlockedComboCount(
            PlayerCombatAbilitySlot slot) =>
            slot switch
            {
                PlayerCombatAbilitySlot.LightCombo =>
                    Mathf.Max(0, initiallyUnlockedLightComboCount),
                PlayerCombatAbilitySlot.HeavyCombo =>
                    Mathf.Max(0, initiallyUnlockedHeavyComboCount),
                _ => 0,
            };

        public SkillNodeDefinition FindNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || nodes == null)
                return null;
            string normalized = nodeId.Trim();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null
                    && string.Equals(
                        nodes[i].NormalizedId,
                        normalized,
                        StringComparison.Ordinal))
                    return nodes[i];
            return null;
        }

        /// <summary>저장 버전 이후의 이름 변경을 순서대로 적용해 현재 노드 ID를 반환한다.</summary>
        public string MigrateNodeId(string nodeId, int savedVersion)
        {
            string migratedId = nodeId?.Trim();
            if (string.IsNullOrEmpty(migratedId))
                return string.Empty;

            int currentVersion = Mathf.Max(1, savedVersion);
            int targetVersion = Mathf.Max(1, skillTreeVersion);
            while (currentVersion < targetVersion)
            {
                var migration = FindMigration(migratedId, currentVersion);
                if (migration != null)
                    migratedId = migration.newNodeId?.Trim() ?? string.Empty;
                currentVersion++;
            }
            return migratedId;
        }

        internal SkillNodeIdMigration FindMigration(string id, int version)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            for (int i = 0; i < (nodeIdMigrations?.Count ?? 0); i++)
            {
                var rule = nodeIdMigrations[i];
                if (rule != null && rule.fromVersion == version &&
                    string.Equals(rule.oldNodeId?.Trim(), id.Trim(), StringComparison.Ordinal))
                    return rule;
            }
            return null;
        }
    }

    [Serializable]
    public sealed class GrowthTraitEffect : SkillNodeEffect
    {
        [Range(0, 5)] public int trait;
        public override string Describe(int rank) => "전투 특성";
    }

    [Serializable]
    public sealed class SkillNodeDefinition
    {
        public string nodeId;
        public string displayNameKey;
        [Tooltip("성장 화면에서 같은 세로 가지로 묶어 표시할 분류 이름입니다.")]
        public string categoryName;
        public string descriptionKey;
        public Sprite icon;
        [Min(1)] public int cost = 1;
        [Min(1)] public int maxRank = 1;
        [Tooltip("이전 세이브에 한해 유지할 기존 투자 상한. 재분배 후에는 현재 상한을 적용한다.")]
        [Min(0)] public int legacyRankLimit;
        public List<string> requiredNodeIds = new();
        public bool anyParent;
        public List<string> additionalRequiredNodeIds = new();
        [Min(0)] public int requiredLevel;
        public Vector2 layoutPosition;
        [SerializeReference] public List<SkillNodeEffect> effects = new();

        public string NormalizedId => nodeId?.Trim();

        /// <summary>비용 없이 기본 지급되는 단일 해금 노드인지 반환한다.</summary>
        public bool IsGrantedByDefault =>
            Mathf.Max(1, maxRank) == 1
            && effects?.Count == 1
            && effects[0] is AbilityUnlockEffect
            {
                grantedByDefault: true,
            };
    }

    [Serializable]
    public abstract class SkillNodeEffect
    {
        public abstract string Describe(int rank);
    }

    [Serializable]
    public sealed class StatDeltaEffect : SkillNodeEffect
    {
        [AttributeIdSelector] public string attributeId;
        public AttributeModifierOperation operation = AttributeModifierOperation.Add;
        public float valuePerRank;

        public AttributeId AttributeId => new(attributeId);

        public override string Describe(int rank) =>
            StatDisplayFormatter.FormatModifier(
                AttributeId,
                operation,
                valuePerRank * Mathf.Max(0, rank));
    }

    [Serializable]
    public sealed class AbilityScalarEffect : SkillNodeEffect
    {
        public string abilityId;
        public AbilityScalarKind kind;
        public ModifierType operation = ModifierType.Percent;
        public float valuePerRank;

        public override string Describe(int rank)
        {
            string label = kind switch
            {
                AbilityScalarKind.Damage => "스킬 피해",
                AbilityScalarKind.BreakDamage => "스킬 브레이크 피해",
                AbilityScalarKind.Cooldown => "스킬 재사용 대기",
                AbilityScalarKind.Cost => "스킬 소모량",
                _ => "스킬 효과",
            };
            float value = valuePerRank * Mathf.Max(0, rank);
            string sign = value >= 0f ? "+" : string.Empty;
            return operation == ModifierType.Percent
                ? $"{label} {sign}{value * 100f:0.#}%"
                : $"{label} {sign}{value:0.###}";
        }
    }

    [Serializable]
    public sealed class AbilityUnlockEffect : SkillNodeEffect
    {
        public string abilityId;
        public string unlockedLabel = "기술";
        [Tooltip("캐릭터 획득 즉시 비용 없이 해금하고, 이 노드를 후속 노드의 충족된 선행 조건으로 취급합니다.")]
        public bool grantedByDefault;

        public override string Describe(int rank) =>
            rank > 0
                ? $"{ResolveLabel()} 해금"
                : $"{ResolveLabel()} 잠김";

        private string ResolveLabel() =>
            string.IsNullOrWhiteSpace(unlockedLabel)
                ? "기술"
                : unlockedLabel.Trim();
    }

    [Serializable]
    public sealed class DodgeCooldownEffect : SkillNodeEffect
    {
        [Range(0f, 0.8f)] public float reductionPerRank = 0.08f;

        public override string Describe(int rank)
        {
            float reduction = reductionPerRank * Mathf.Max(0, rank);
            return $"회피 재사용 대기 -{reduction * 100f:0.#}%";
        }
    }

    [Serializable]
    public sealed class PassiveGrantEffect : SkillNodeEffect
    {
        public PassiveAbilitySO passive;

        public override string Describe(int rank)
        {
            string displayName = passive?.presentation?.displayName;
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = "패시브";
            return rank > 0 && passive != null
                ? $"{displayName.Trim()} 활성"
                : $"{displayName.Trim()} 잠김";
        }
    }

    public readonly struct SkillStatModifierEntry
    {
        public AttributeId AttributeId { get; }
        public AttributeModifierOperation Operation { get; }
        public float Value { get; }

        public SkillStatModifierEntry(
            AttributeId attributeId,
            AttributeModifierOperation operation,
            float value)
        {
            AttributeId = attributeId;
            Operation = operation;
            Value = value;
        }

        public AttributeModifierValue ToRuntimeValue() =>
            new(AttributeId, Operation, Value);
    }

    [Serializable]
    public sealed class CharacterSkillProgressState
    {
        public CharacterActorType characterType;
        public int grantedUpToLevel;
        public int totalPoints;
        public int spentPoints;
        public List<SkillPointGrantEntry> bonusPointGrants = new();
        public List<SkillNodeRankEntry> takenNodes = new();
        public List<string> equippedSkillIds = new();
        public List<string> equippedTraits = new();
        public int[] challengeProgress = new int[3];
    }

    /// <summary>레벨에서 다시 계산할 수 없는 스킬 트리 원인 데이터만 저장한다.</summary>
    [Serializable]
    public sealed class CharacterSkillProgressSaveData
    {
        public int skillTreeVersion;
        public List<SkillPointGrantEntry> bonusPointGrants = new();
        public List<SkillNodeRankEntry> takenNodes = new();
        public List<string> equippedSkillIds = new();
        public List<string> equippedTraits = new();
        public int[] challengeProgress = new int[3];
    }

    /// <summary>한 스킬 트리 버전 단계에서 변경된 노드 ID를 다음 버전 ID로 연결한다.</summary>
    [Serializable]
    public sealed class SkillNodeIdMigration
    {
        [Min(1)] public int fromVersion = 1;
        public string oldNodeId;
        public string newNodeId;
        [Tooltip("첫 랭크와 반복 강화를 분리할 때 두 번째 랭크부터 옮길 노드")]
        public string remainingRanksNodeId;
    }

    /// <summary>레벨 외 출처에서 지급된 스킬 포인트의 원인을 보존한다.</summary>
    [Serializable]
    public sealed class SkillPointGrantEntry
    {
        public string sourceId;
        public int amount;
    }

    [Serializable]
    public sealed class SkillNodeRankEntry
    {
        public string nodeId;
        public int rank;
        public bool grantedAtStart;
    }
}
