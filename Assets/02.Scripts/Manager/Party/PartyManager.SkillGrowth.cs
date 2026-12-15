using System.Collections.Generic;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;

namespace UPlayGround.Manager
{
    public partial class PartyManager
    {
        private readonly CharacterSkillProgressionService _skillProgression = new();
        private readonly List<PassiveAbilitySO> _passiveCalculationBuffer = new();
        private readonly HashSet<PassiveAbilitySO> _passiveCalculationSeen = new();

        public event System.Action<CharacterActorType> OnSkillProgressChanged;

        public CharacterSkillTreeSO GetSkillTree(CharacterActorType type) =>
            _skillProgression.GetTree(type);

        public int GetAvailableSkillPoints(CharacterActorType type) =>
            _skillProgression.GetAvailablePoints(type);

        public int GetSkillNodeRank(CharacterActorType type, string nodeId) =>
            _skillProgression.GetNodeRank(type, nodeId);

        public bool HasSpentSkillNodes(CharacterActorType type) =>
            _skillProgression.HasSpentNodes(type);

        public bool CanTakeSkillNode(
            CharacterActorType type,
            string nodeId,
            out SkillNodeBlockReason reason) =>
            _skillProgression.CanTakeNode(type, nodeId, out reason);

        public bool TryTakeSkillNode(CharacterActorType type, string nodeId) =>
            CanEditGrowth(type) && _skillProgression.TryTakeNode(type, nodeId);

        private bool CanEditGrowth(CharacterActorType type) =>
            IsCharacterUnlocked(type) && ActiveCharacter != null && !ActiveCharacter.IsInCombat;

        public bool IsSkillGrantedAtStart(CharacterActorType type, string nodeId) =>
            _skillProgression.IsGrantedAtStart(type, nodeId);

        public string GetEquippedSkillId(CharacterActorType type, int index) =>
            (uint)index < PlayerSkillLayout.EquippedCount
                ? ResolveSkill(type, GetCharacterDefinition(type)?.abilitySet, PlayerSkillLayout.At(index))?.abilityId
                : null;

        private static int FindPoolIndex(AbilitySetSO set, string abilityId)
        {
            if (set == null || string.IsNullOrWhiteSpace(abilityId)) return -1;
            int count = set.GetSkillPool().Count;
            for (int i = 0; i < count; i++)
                if (set.GetPoolSkill(i)?.abilityId == abilityId) return i;
            return -1;
        }

        public string GetPoolSkillName(CharacterActorType type, string abilityId)
        {
            var set = GetCharacterDefinition(type)?.abilitySet;
            int index = FindPoolIndex(set, abilityId);
            return index < 0 ? null : GetSkillDisplayName(type, set.GetPoolSkill(index));
        }

        private string GetSkillDisplayName(CharacterActorType type, GameplayAbilitySO skill)
        {
            if (skill == null) return "비어 있음";
            var tree = GetSkillTree(type);
            if (tree?.nodes != null)
                foreach (var node in tree.nodes)
                    if (node?.IsGrantedByDefault == true &&
                        node.effects[0] is AbilityUnlockEffect unlock && unlock.abilityId == skill.abilityId &&
                        !string.IsNullOrWhiteSpace(node.displayNameKey))
                        return node.displayNameKey;
            return skill.presentation.displayName;
        }

        public bool TryEquipSkill(CharacterActorType type, int index, string abilityId)
        {
            if (!CanEditGrowth(type)) return false;
            var set = GetCharacterDefinition(type)?.abilitySet;
            int poolIndex = FindPoolIndex(set, abilityId);
            return poolIndex >= 0 && _skillProgression.TryEquipSkill(type, set, index, poolIndex);
        }

        public GameplayAbilitySO ResolveSkill(CharacterActorType type, AbilitySetSO set, PlayerSkillSlot slot) =>
            _skillProgression.ResolveSkill(type, set, slot);

        public string GetEquippedSkillName(CharacterActorType type, int index)
        {
            var set = GetCharacterDefinition(type)?.abilitySet;
            if (set == null || set.GetSkillPool().Count == 0) return null;
            return GetSkillDisplayName(type, ResolveSkill(type, set, PlayerSkillLayout.At(index)));
        }

        public bool CycleEquippedSkill(CharacterActorType type, int index)
        {
            if (!CanEditGrowth(type) || (uint)index >= PlayerSkillLayout.EquippedCount)
                return false;
            var set = GetCharacterDefinition(type)?.abilitySet;
            if (set == null) return false;
            int count = set.GetSkillPool().Count;
            var current = ResolveSkill(type, set, PlayerSkillLayout.At(index));
            int start = 0;
            for (int i = 0; i < count; i++)
                if (set.GetPoolSkill(i) == current) start = i + 1;
            for (int i = 0; i < count; i++)
                if (_skillProgression.TryEquipSkill(type, set, index, (start + i) % count)) return true;
            // 여분이 없으면 다음 장착 기술과 자리를 바꾼다. 비어 있는 칸으로도 옮길 수 있다.
            for (int i = 1; i < PlayerSkillLayout.EquippedCount; i++)
            {
                int other = (index + i) % PlayerSkillLayout.EquippedCount;
                if (ResolveSkill(type, set, PlayerSkillLayout.At(other)) != null)
                    return _skillProgression.SwapSkillSlots(type, set, index, other);
            }
            return false;
        }

        public bool TryRespecSkillTree(CharacterActorType type) =>
            CanEditGrowth(type) && _skillProgression.TryRespec(type);

        public IReadOnlyList<SkillStatModifierEntry> GetSkillStatModifiers(
            CharacterActorType type) =>
            _skillProgression.GetStatModifiers(type);

        public ResolvedCharacterGrowth GetResolvedGrowth(CharacterActorType type) =>
            _skillProgression.GetResolvedGrowth(type);

        public float GetAbilityScalar(
            CharacterActorType type,
            string abilityId,
            AbilityScalarKind kind) =>
            _skillProgression.GetAbilityScalar(type, abilityId, kind);

        /// <summary>
        /// 훈련장 연습용 전체 해금 여부. 스킬트리 진행과 세이브에는 기록하지 않는 일시 상태이며
        /// 훈련장을 떠날 때 훈련 세션이 해제한다.
        /// </summary>
        public bool IsPracticeUnlockAll { get; private set; }

        /// <summary>훈련장에서 아직 배우지 않은 Ability와 연계 구간을 임시로 허용하거나 되돌린다.</summary>
        public void SetPracticeUnlockAll(bool value)
        {
            if (IsPracticeUnlockAll == value) return;
            IsPracticeUnlockAll = value;
            OnPartyProgressionChanged?.Invoke(ActiveCharacterType);
        }

        public bool IsAbilityUnlocked(CharacterActorType type, string abilityId) =>
            IsPracticeUnlockAll || _skillProgression.IsAbilityUnlocked(type, abilityId);

        public int GetUnlockedComboCount(
            CharacterActorType type,
            PlayerCombatAbilitySlot slot,
            IReadOnlyList<GameplayAbilitySO> abilities) =>
            IsPracticeUnlockAll
                ? abilities?.Count ?? 0
                : _skillProgression.GetUnlockedComboCount(type, slot, abilities);

        public float GetDodgeCooldownMultiplier(CharacterActorType type) =>
            _skillProgression.GetDodgeCooldownMultiplier(type);

        public int GetSkillPointsGrantedAtLevel(int level)
        {
            SkillPointRule rule = _config?.skillPointRule ?? new SkillPointRule();
            int current = rule.TotalPointsAtLevel(level);
            int previous = rule.TotalPointsAtLevel(level - 1);
            return System.Math.Max(0, current - previous);
        }

        public IReadOnlyList<PassiveAbilitySO> GetGrantedPassives(
            CharacterActorType type) =>
            _skillProgression.GetGrantedPassives(type);

        private void ConfigureSkillProgression()
        {
            _skillProgression.Configure(
                _config?.characterSkillTrees,
                _config?.skillPointRule,
                GetLevel);
        }

        private void HandleSkillProgressChanged(CharacterActorType type)
        {
            _player?.RefreshSkillTreeStatsForCharacter(type);
            OnSkillProgressChanged?.Invoke(type);
            OnPartyProgressionChanged?.Invoke(type);
        }

        private List<PassiveAbilitySO> GetAllPassives(CharacterActorType type)
        {
            // 반환 버퍼는 바로 이어지는 배율 계산에서만 사용하며 외부에 보관하지 않는다.
            var result = _passiveCalculationBuffer;
            var seen = _passiveCalculationSeen;
            result.Clear();
            seen.Clear();
            CharacterPassiveSetSO fixedSet = GetPassiveSet(type);
            if (fixedSet?.passives != null)
                for (int i = 0; i < fixedSet.passives.Count; i++)
                {
                    PassiveAbilitySO passive = fixedSet.passives[i];
                    if (passive != null && seen.Add(passive))
                        result.Add(passive);
                }
            IReadOnlyList<PassiveAbilitySO> granted = GetGrantedPassives(type);
            for (int i = 0; i < granted.Count; i++)
                if (granted[i] != null && seen.Add(granted[i]))
                    result.Add(granted[i]);
            return result;
        }
    }
}
