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

        public global::UPlayGround.Data.Actor.Animation.MotionKey GetSkillPreviewKey(CharacterActorType type, string abilityId)
        {
            var abilities = GetCharacterDefinition(type)?.abilitySet?.GetRuntimeAbilities();
            if (abilities != null)
                foreach (var ability in abilities)
                    if (ability != null && ability.abilityId == abilityId && ability.variants != null)
                        foreach (var variant in ability.variants)
                            if (global::UPlayGround.Ability.UPlayGround.UPlayGroundAbilityPayloadResolver.TryResolve(
                                    variant, out var key, out var attack) && !attack.isMotionContentPending)
                                return key;
            return default;
        }

        public bool IsTraitEquipped(CharacterActorType type, string nodeId) =>
            _skillProgression.IsTraitEquipped(type, nodeId);

        public bool TryToggleTrait(CharacterActorType type, string nodeId) =>
            CanEditGrowth(type) && _skillProgression.TryToggleTrait(type, nodeId);

        private readonly Dictionary<CharacterActorType, GrowthCombatState> _combatGrowth = new();

        public void EndGrowthBattle()
        {
            foreach (var state in _combatGrowth.Values) state.EndBattle();
        }

        public GrowthCombatState GetGrowthCombat(CharacterActorType type)
        {
            if (_combatGrowth.TryGetValue(type, out var state)) return state;
            if (_config == null || GetSkillTree(type) == null) return null;
            state = new GrowthCombatState(_config.skillPointRule.traits,
                index => ShowTrait(type, index), index => RecordChallenge(type, index));
            _combatGrowth.Add(type, state);
            RefreshTraits(type);
            return state;
        }

        private void RefreshTraits(CharacterActorType type)
        {
            if (!_combatGrowth.TryGetValue(type, out var runtime)) return;
            int mask = 0;
            foreach (string id in _skillProgression.GetState(type).equippedTraits)
                if (_skillProgression.Trait(type, id) is { } trait) mask |= 1 << trait.trait;
            runtime.Equip(mask);
        }

        private void ShowTrait(CharacterActorType type, int index)
        {
            if (type != ActiveCharacterType) return;
            foreach (string id in _skillProgression.GetState(type).equippedTraits)
                if (_skillProgression.Trait(type, id)?.trait == index)
                {
                    float delay = _config.skillPointRule.traits.cooldowns[index];
                    global::UPlayGround.UI.HUD.Notification.UI_Scene_Notification.ShowSystemMessage(
                        GetSkillTree(type).FindNode(id).displayNameKey, delay > 0 ? $"다시 사용까지 {delay}초" : "이번 전투에서 사용했습니다");
                    break;
                }
        }

        public GrowthChallenge GetGrowthChallenge(CharacterActorType type, int index) =>
            _skillProgression.GetGrowthChallenge(type, index);

        private void RecordChallenge(CharacterActorType type, int index)
        {
            if (!IsCharacterUnlocked(type) || !_skillProgression.TryAdvanceChallenge(type, index, out var progress)) return;
            if (!progress.Complete && type != ActiveCharacterType) return;
            string name = PartyMemberDataSO?.GetName(type);
            global::UPlayGround.UI.HUD.Notification.UI_Scene_Notification.ShowSystemMessage(
                $"{name}   {progress.Action}", progress.Complete
                    ? $"도전 달성   성장 포인트 +{progress.Points}"
                    : $"전투 도전   {progress.Count} / {progress.Goal}     달성 시 +{progress.Points}점");
        }

        public int GetNextTrainingLevel(CharacterActorType type)
        {
            var rule = _config?.skillPointRule;
            if (rule?.trainingLevels == null) return 0;
            int current = GetLevel(type);
            foreach (var level in rule.trainingLevels)
                if (level > current && rule.Limit("training", level) > rule.Limit("training", current)) return level;
            return 0;
        }

        public int GetGrowthRewardRoom(CharacterActorType type, string source) =>
            IsCharacterUnlocked(type) ? _skillProgression.GetGrowthRewardRoom(type, source) : 0;

        public bool TryGrantGrowthReward(CharacterActorType type, string source, string receipt, int amount)
        {
            if (!IsCharacterUnlocked(type) || !_skillProgression.TryGrantGrowthReward(type, source, receipt, amount))
                return false;
            if (source == "region")
                foreach (var member in _roster)
                    if (member != type) _skillProgression.TryGrantGrowthReward(member, source, receipt, amount);
            return true;
        }

        private void RestoreRegionalRewards(CharacterActorType type)
        {
            foreach (var member in _roster)
            {
                if (member == type) continue;
                var grants = _skillProgression.GetState(member)?.bonusPointGrants;
                if (grants == null) continue;
                foreach (var grant in grants)
                    if (grant?.sourceId?.StartsWith("region:", System.StringComparison.Ordinal) == true)
                        _skillProgression.TryGrantGrowthReward(type, "region", grant.sourceId.Substring(7), grant.amount);
            }
        }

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

        public SkillPurchasePlan PlanSkillPurchase(CharacterActorType type, string nodeId) =>
            _skillProgression.PlanPurchase(type, nodeId);

        public bool TryTakeSkillPath(CharacterActorType type, string nodeId, SkillPurchasePlan preview) =>
            nodeId != null && preview != null && CanEditGrowth(type) && ChangeInvestment(type, nodeId, preview);

        public bool TryTakeSkillNode(CharacterActorType type, string nodeId) =>
            nodeId != null && CanEditGrowth(type) && ChangeInvestment(type, nodeId);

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
            return poolIndex >= 0 && _skillProgression.PlaceSkill(type, set, index, poolIndex);
        }

#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
        // 촬영 중에만 슬롯을 빌린다. 성장 데이터와 저장된 장착 목록은 그대로 둔다.
        private CharacterActorType _filmCharacter;
        private GameplayAbilitySO[] _filmSkills;

        public void SetFilmSkills(CharacterActorType type, string[] ids)
        {
            _filmSkills = null;
            if (ids == null) return;
            if (ids.Length > PlayerSkillLayout.EquippedCount) throw new System.ArgumentException("촬영 기술 수 초과");
            var set = GetCharacterDefinition(type)?.abilitySet;
            var skills = new GameplayAbilitySO[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                int index = FindPoolIndex(set, ids[i]);
                if (index < 0) throw new System.ArgumentException($"촬영 기술 없음 {type} {ids[i]}");
                skills[i] = set.GetPoolSkill(index);
            }
            _filmCharacter = type;
            _filmSkills = skills;
        }
#endif

        public GameplayAbilitySO ResolveSkill(CharacterActorType type, AbilitySetSO set, PlayerSkillSlot slot)
        {
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
            if (_filmSkills != null && type == _filmCharacter)
            {
                int index = PlayerSkillLayout.EquippedIndex(slot);
                if ((uint)index < (uint)_filmSkills.Length) return _filmSkills[index];
            }
#endif
            return _skillProgression.ResolveSkill(type, set, slot);
        }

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
            CanEditGrowth(type) && ChangeInvestment(type, null);

        private float _beforeGrowthMax;
        private bool _applyingLevel;

        private bool ChangeInvestment(CharacterActorType type, string nodeId, SkillPurchasePlan preview = null)
        {
            _beforeGrowthMax = _player?.GetMaxHealthForCharacter(type) ?? 0f;
            try
            {
                if (nodeId == null) return _skillProgression.TryRespec(type);
                return preview == null ? _skillProgression.TryTakeNode(type, nodeId)
                    : _skillProgression.TryTakePath(type, nodeId, preview);
            }
            finally { _beforeGrowthMax = 0f; }
        }

        private void UpdateGrowthLevel(CharacterActorType type, int level)
        {
            int old = GetLevel(type);
            if (old == level) { _levels[type] = level; return; }
            _skillProgression.GetState(type);
            _beforeGrowthMax = _player?.GetMaxHealthForCharacter(type) ?? 0f;
            _applyingLevel = level > old;
            _levels[type] = level;
            try { _skillProgression.ReconcileLevel(type); }
            finally { _applyingLevel = false; _beforeGrowthMax = 0f; }
        }

        public IReadOnlyList<SkillStatModifierEntry> GetSkillStatModifiers(
            CharacterActorType type) =>
            _skillProgression.GetStatModifiers(type);

        public ResolvedCharacterGrowth GetResolvedGrowth(CharacterActorType type) =>
            _skillProgression.GetResolvedGrowth(type);

        public float GetAbilityScalar(
            CharacterActorType type,
            string abilityId,
            AbilityScalarKind kind) =>
            _skillProgression.GetAbilityScalar(type, abilityId, kind) * SkillDamageBonus(type, abilityId, kind);

        private float SkillDamageBonus(CharacterActorType type, string id, AbilityScalarKind kind)
        {
            if (kind != AbilityScalarKind.Damage || !_combatGrowth.TryGetValue(type, out var combat)) return 1f;
            float multiplier = combat.Damage(UnityEngine.Time.time);
            if (multiplier == 1f) return 1f;
            return FindPoolIndex(GetCharacterDefinition(type)?.abilitySet, id) >= 0 ? multiplier : 1f;
        }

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
                GetLevel, GetGrowthData);
        }

        private void HandleSkillProgressChanged(CharacterActorType type)
        {
            RefreshTraits(type);
            _player?.RefreshSkillTreeStatsForCharacter(type, _beforeGrowthMax, _applyingLevel);
            if (_beforeGrowthMax > 0f && _companions.TryGetValue(type, out var fieldActor) && fieldActor)
                fieldActor.RefreshGrowthStats();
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
