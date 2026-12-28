using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Stat;

namespace UPlayGround.Data.Party
{
    /// <summary>
    /// PartyManager가 소유하는 캐릭터별 고정 스킬 트리 런타임.
    /// 레벨을 주입받아 순수한 포인트/노드 규칙을 한곳에서 처리한다.
    /// </summary>
    public sealed class CharacterSkillProgressionService
    {
        private const string LegacyBonusPointSourceId = "Legacy.SaveTotal";

        private readonly Dictionary<CharacterActorType, CharacterSkillTreeSO> _trees = new();
        private readonly Dictionary<CharacterActorType, CharacterSkillProgressState> _states = new();
        private readonly Dictionary<CharacterActorType, ResolvedCharacterGrowth> _resolvedGrowth = new();
        private readonly CharacterGrowthResolver _growthResolver = new();
        // 알 수 없는 버전이나 누락된 정의를 만난 인물만 원본을 유지한다.
        private readonly Dictionary<CharacterActorType, CharacterSkillProgressSaveData> _preserved = new();
        private SkillPointRule _pointRule = new();
        private Func<CharacterActorType, int> _levelProvider;
        private int _resolvedGrowthVersion;
        private Func<CharacterActorType, PartyMemberGrowthSO> _growthProvider;

        public event Action<CharacterActorType> OnSkillProgressChanged;

        public void Configure(
            IEnumerable<CharacterSkillTreeSO> trees,
            SkillPointRule pointRule,
            Func<CharacterActorType, int> levelProvider,
            Func<CharacterActorType, PartyMemberGrowthSO> growthProvider = null)
        {
            _growthProvider = growthProvider;
            _trees.Clear();
            if (trees != null)
            {
                foreach (CharacterSkillTreeSO tree in trees)
                {
                    if (tree == null
                        || tree.characterType == CharacterActorType.None
                        || _trees.ContainsKey(tree.characterType))
                        continue;
                    _trees.Add(tree.characterType, tree);
                }
            }

            _pointRule = pointRule ?? new SkillPointRule();
            _levelProvider = levelProvider;
            _resolvedGrowth.Clear();
            ReconcileAllLevels(notify: false);
            // 트리가 교체되면 기존 상태의 노드/포인트 회계가 트리와 어긋날 수 있으므로 재정합한다.
            ReconcileAllAccounting();
        }

        public CharacterSkillTreeSO GetTree(CharacterActorType type) =>
            _trees.TryGetValue(type, out CharacterSkillTreeSO tree) ? tree : null;

        public CharacterSkillProgressState GetState(CharacterActorType type) =>
            EnsureState(type);

        public int GetAvailablePoints(CharacterActorType type)
        {
            CharacterSkillProgressState state = EnsureState(type);
            return state == null
                ? 0
                : Mathf.Max(0, GetTotalPoints(type, state) - state.spentPoints);
        }

        /// <summary>레벨 포인트와 별도 출처로 지급된 포인트를 합산한다.</summary>
        public int GetTotalPoints(CharacterActorType type)
        {
            CharacterSkillProgressState state = EnsureState(type);
            return state == null ? 0 : GetTotalPoints(type, state);
        }

        public int GetNodeRank(CharacterActorType type, string nodeId)
        {
            CharacterSkillTreeSO tree = GetTree(type);
            SkillNodeDefinition node = tree?.FindNode(nodeId);
            CharacterSkillProgressState state = EnsureState(type);
            return GetEffectiveRank(state, node);
        }

        /// <summary>새 게임 선택 보상으로 첫 랭크를 유지하는지 확인한다.</summary>
        public bool IsGrantedAtStart(CharacterActorType type, string nodeId) =>
            FindEntry(EnsureState(type), nodeId)?.grantedAtStart == true;

        /// <summary>실제로 포인트를 소비해 취득한 노드가 하나라도 있는지 반환한다.</summary>
        public bool HasSpentNodes(CharacterActorType type)
        {
            CharacterSkillProgressState state = EnsureState(type);
            if (state?.takenNodes == null)
                return false;
            for (int i = 0; i < state.takenNodes.Count; i++)
                if (state.takenNodes[i] is { } entry && entry.rank > (entry.grantedAtStart ? 1 : 0))
                    return true;
            return false;
        }

        public bool CanTakeNode(
            CharacterActorType type,
            string nodeId,
            out SkillNodeBlockReason reason)
        {
            if (_preserved.ContainsKey(type))
            {
                reason = SkillNodeBlockReason.IncompatibleSave;
                return false;
            }
            CharacterSkillTreeSO tree = GetTree(type);
            if (tree == null)
            {
                reason = SkillNodeBlockReason.MissingTree;
                return false;
            }

            SkillNodeDefinition node = tree.FindNode(nodeId);
            if (node == null)
            {
                reason = SkillNodeBlockReason.MissingNode;
                return false;
            }

            CharacterSkillProgressState state = EnsureState(type);
            int rank = GetEffectiveRank(state, node);
            if (rank >= Mathf.Max(1, node.maxRank))
            {
                reason = SkillNodeBlockReason.MaxRank;
                return false;
            }

            int level = Mathf.Max(1, _levelProvider?.Invoke(type) ?? 1);
            if (level < Mathf.Max(0, node.requiredLevel))
            {
                reason = SkillNodeBlockReason.LevelTooLow;
                return false;
            }

            if (!HasPrerequisites(tree, state, node, tree.nodes.Count))
            {
                reason = SkillNodeBlockReason.MissingPrerequisite;
                return false;
            }

            if (GetAvailablePoints(type) < Mathf.Max(1, node.cost))
            {
                reason = SkillNodeBlockReason.InsufficientPoints;
                return false;
            }

            reason = SkillNodeBlockReason.None;
            return true;
        }

        // 이전에 배운 기술은 유지하되 새 투자에는 변경된 선행 경로 전체를 검사한다.
        private static bool HasPrerequisites(CharacterSkillTreeSO tree, CharacterSkillProgressState state,
            SkillNodeDefinition node, int remaining)
        {
            if (remaining <= 0) return false;
            bool Taken(string id)
            {
                var parent = tree.FindNode(id);
                return parent != null && GetEffectiveRank(state, parent) > 0 &&
                    HasPrerequisites(tree, state, parent, remaining - 1);
            }
            if (node.additionalRequiredNodeIds != null)
                foreach (string id in node.additionalRequiredNodeIds)
                    if (!Taken(id)) return false;
            if (node.requiredNodeIds == null || node.requiredNodeIds.Count == 0) return true;
            foreach (string id in node.requiredNodeIds)
                if (Taken(id) == node.anyParent) return node.anyParent;
            return !node.anyParent;
        }

        public bool TryTakeNode(CharacterActorType type, string nodeId)
        {
            if (!CanTakeNode(type, nodeId, out _))
                return false;

            CharacterSkillTreeSO tree = GetTree(type);
            SkillNodeDefinition node = tree.FindNode(nodeId);
            CharacterSkillProgressState state = EnsureState(type);
            ApplyRank(state, node);
            InvalidateResolvedGrowth(type);
            OnSkillProgressChanged?.Invoke(type);
            return true;
        }

        public SkillPurchasePlan PlanPurchase(CharacterActorType type, string id)
        {
            var tree = GetTree(type);
            if (!tree || _preserved.ContainsKey(type)) return null;
            var state = EnsureState(type);
            return SkillPurchasePlan.Build(tree, tree.FindNode(id), GetLevel(type), key => FindRank(state, key));
        }

        public bool TryTakePath(CharacterActorType type, string id, SkillPurchasePlan preview)
        {
            if (preview == null) return false;
            var current = PlanPurchase(type, id);
            if (current == null || current.Cost != preview.Cost || current.Steps.Count != preview.Steps.Count
                || current.RequiredLevel > GetLevel(type) || current.Cost > GetAvailablePoints(type)) return false;
            for (int i = 0; i < current.Steps.Count; i++)
                if (current.Steps[i] != preview.Steps[i]) return false;

            // 검증이 모두 끝난 뒤 한 번만 갱신해 중간 상태가 전투나 저장에 노출되지 않게 한다.
            var state = EnsureState(type);
            foreach (var step in current.Steps) ApplyRank(state, step);
            InvalidateResolvedGrowth(type);
            OnSkillProgressChanged?.Invoke(type);
            return true;
        }

        private static void ApplyRank(CharacterSkillProgressState state, SkillNodeDefinition node)
        {
            SkillNodeRankEntry entry = FindEntry(state, node.NormalizedId);
            if (entry == null)
            {
                entry = new SkillNodeRankEntry
                {
                    nodeId = node.NormalizedId,
                    rank = 0,
                };
                state.takenNodes.Add(entry);
            }

            entry.rank++;
            state.spentPoints += Mathf.Max(1, node.cost);
        }

        public bool TryRespec(CharacterActorType type)
        {
            if (_preserved.ContainsKey(type)) return false;
            CharacterSkillProgressState state = EnsureState(type);
            if (state == null)
                return false;
            for (int i = state.takenNodes.Count - 1; i >= 0; i--)
            {
                SkillNodeRankEntry entry = state.takenNodes[i];
                if (entry?.grantedAtStart == true)
                    entry.rank = 1;
                else
                    state.takenNodes.RemoveAt(i);
            }
            state.equippedTraits.Clear();
            state.spentPoints = 0;
            InvalidateResolvedGrowth(type);
            // 잠금이 돌아온 기술은 다시 배울 때 예전 칸으로 자동 장착되지 않게 비운다.
            bool anyEquipped = false;
            for (int i = 0; i < state.equippedSkillIds.Count; i++)
            {
                string id = state.equippedSkillIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (IsAbilityUnlocked(type, id)) anyEquipped = true;
                else state.equippedSkillIds[i] = string.Empty;
            }
            if (!anyEquipped) state.equippedSkillIds.Clear();
            OnSkillProgressChanged?.Invoke(type);
            return true;
        }

        /// <summary>새 게임에서 해당 캐릭터 트리에 있는 지정 노드의 첫 랭크를 지급한다.</summary>
        public void GrantStartingNodes(CharacterActorType type, IReadOnlyList<string> nodeIds)
        {
            CharacterSkillTreeSO tree = GetTree(type);
            if (tree == null)
                return;

            CharacterSkillProgressState state = EnsureState(type);
            bool changed = false;
            for (int i = 0; i < nodeIds.Count; i++)
            {
                SkillNodeDefinition node = tree.FindNode(nodeIds[i]);
                if (node == null || node.IsGrantedByDefault || FindEntry(state, node.NormalizedId) != null)
                    continue;

                state.takenNodes.Add(new SkillNodeRankEntry
                {
                    nodeId = node.NormalizedId,
                    rank = 1,
                    grantedAtStart = true,
                });
                changed = true;
            }

            if (changed)
                InvalidateResolvedGrowth(type);
        }

        public void ReconcileLevel(CharacterActorType type, bool notify = true)
        {
            if (type == CharacterActorType.None)
                return;
            CharacterSkillProgressState state = EnsureState(type, reconcile: false);
            int level = Mathf.Max(1, _levelProvider?.Invoke(type) ?? 1);
            int oldGrantedLevel = Mathf.Max(1, state.grantedUpToLevel);
            if (level == oldGrantedLevel)
                return;

            InvalidateResolvedGrowth(type);
            state.grantedUpToLevel = level;
            if (_preserved.TryGetValue(type, out var saved) && saved.skillTreeVersion < (GetTree(type)?.skillTreeVersion ?? 1))
            {
                ImportSaveState(type, saved);
                if (notify) OnSkillProgressChanged?.Invoke(type);
                return;
            }
            state.totalPoints = GetTotalPoints(type, state);
            if (notify)
                OnSkillProgressChanged?.Invoke(type);
        }

        public GrowthChallenge GetGrowthChallenge(CharacterActorType type, int index)
        {
            var goals = _pointRule?.challengeGoals;
            if (goals == null || (uint)index >= goals.Length || goals[index] <= 0 || GetTree(type) == null)
                return default;
            var counts = EnsureState(type).challengeProgress;
            if (counts == null || index >= counts.Length) return default;
            string action = index switch
            {
                0 => $"정밀 회피 후 {_pointRule.traits.dodgeWindow:0.##}초 내 강공격",
                1 => "브레이크로 공격 끊기",
                2 => "브레이크 중 궁극기 적중",
                _ => null
            };
            if (action == null) return default;
            int reward = _pointRule.challengePoints;
            return new GrowthChallenge(action, Mathf.Clamp(counts[index], 0, goals[index]), goals[index],
                GetGrowthRewardRoom(type, "challenge") >= reward ? reward : 0);
        }

        // 횟수는 실제 수행자에게만 기록한다. 마지막 보상 지급에 실패하면 다시 도전할 수 있다.
        public bool TryAdvanceChallenge(CharacterActorType type, int index, out GrowthChallenge progress)
        {
            progress = GetGrowthChallenge(type, index);
            if (progress.Points <= 0 || progress.Complete) return false;
            var counts = EnsureState(type).challengeProgress;
            counts[index] = progress.Count + 1;
            if (counts[index] == progress.Goal &&
                !TryGrantGrowthReward(type, "challenge", index.ToString(), progress.Points))
            {
                counts[index] = progress.Count;
                return false;
            }
            progress = new GrowthChallenge(progress.Action, counts[index], progress.Goal, progress.Points);
            return true;
        }

        /// <summary>수련약과 반복 의뢰는 같은 누적 한도를 사용한다.</summary>
        public int GetGrowthRewardRoom(CharacterActorType type, string source)
        {
            if (GetTree(type) == null || _preserved.ContainsKey(type)) return 0;
            int room = _pointRule.Limit(source, GetLevel(type));
            if (room <= 0) return 0;
            string prefix = source + ":";
            foreach (var grant in EnsureState(type).bonusPointGrants)
            {
                string key = grant?.sourceId;
                if (key == null) continue;
                if (source is "training" or "potion"
                    ? key.StartsWith("training:", StringComparison.Ordinal) || key.StartsWith("potion:", StringComparison.Ordinal)
                    : key.StartsWith(prefix, StringComparison.Ordinal))
                    room -= Mathf.Max(0, grant.amount);
            }
            return Mathf.Max(0, room);
        }

        /// <summary>약은 사용 요청별로, 반복 의뢰는 회차별로 고유한 식별자를 요구한다.</summary>
        public bool TryGrantGrowthReward(CharacterActorType type, string source, string receipt, int amount)
        {
            if (string.IsNullOrWhiteSpace(receipt) || amount <= 0 || amount > GetGrowthRewardRoom(type, source))
                return false;
            string id = source + ":" + receipt.Trim();
            var grants = EnsureState(type).bonusPointGrants;
            if (FindGrant(grants, id) != null || FindGrant(grants, receipt.Trim()) != null) return false;
            GrantBonusPoints(type, id, amount);
            return true;
        }

        public bool IsTraitEquipped(CharacterActorType type, string id) =>
            EnsureState(type)?.equippedTraits.Contains(id) == true;

        public GrowthTraitEffect Trait(CharacterActorType type, string id)
        {
            var effects = GetTree(type)?.FindNode(id)?.effects;
            if (effects != null)
                foreach (var effect in effects)
                    if (effect is GrowthTraitEffect trait) return trait;
            return null;
        }

        public bool TryToggleTrait(CharacterActorType type, string id)
        {
            var trait = Trait(type, id);
            if (trait == null || GetNodeRank(type, id) < 1 || _preserved.ContainsKey(type)) return false;
            var slots = EnsureState(type).equippedTraits;
            if (!slots.Remove(id))
            {
                if (slots.Count >= (GetLevel(type) >= _pointRule.secondTraitLevel ? 2 : 1)) return false;
                foreach (string other in slots)
                    if (Trait(type, other)?.trait == trait.trait) return false;
                slots.Add(id);
            }
            OnSkillProgressChanged?.Invoke(type);
            return true;
        }

        public void GrantBonusPoints(
            CharacterActorType type,
            string sourceId,
            int amount)
        {
            string normalizedSourceId = sourceId?.Trim();
            if (type == CharacterActorType.None
                || string.IsNullOrEmpty(normalizedSourceId)
                || amount <= 0)
            {
                return;
            }
            CharacterSkillProgressState state = EnsureState(type);
            SkillPointGrantEntry grant = FindGrant(
                state.bonusPointGrants,
                normalizedSourceId);
            if (grant == null)
            {
                grant = new SkillPointGrantEntry
                {
                    sourceId = normalizedSourceId,
                };
                state.bonusPointGrants.Add(grant);
            }
            else return;
            grant.amount = amount;
            state.totalPoints = GetTotalPoints(type, state);
            OnSkillProgressChanged?.Invoke(type);
        }

        public IReadOnlyList<SkillStatModifierEntry> GetStatModifiers(
            CharacterActorType type) =>
            GetResolvedGrowth(type).AttributeModifiers;

        public float GetAbilityScalar(
            CharacterActorType type,
            string abilityId,
            AbilityScalarKind kind) =>
            GetResolvedGrowth(type).GetAbilityScalar(abilityId, kind);

        public bool IsAbilityUnlocked(CharacterActorType type, string abilityId) =>
            GetResolvedGrowth(type).IsAbilityUnlocked(abilityId);

        /// <summary>기본 타수 이후에는 스킬 트리 해금 구간만 순서대로 연다.</summary>
        public int GetUnlockedComboCount(
            CharacterActorType type,
            PlayerCombatAbilitySlot slot,
            IReadOnlyList<GameplayAbilitySO> abilities)
        {
            int abilityCount = abilities?.Count ?? 0;
            if (abilityCount == 0)
                return 0;

            CharacterSkillTreeSO tree = GetTree(type);
            if (tree == null)
                return abilityCount;

            int unlockedCount = Mathf.Clamp(
                tree.GetInitiallyUnlockedComboCount(slot),
                0,
                abilityCount);
            CharacterSkillProgressState state = EnsureState(type);
            bool hasOpenedExtension = false;
            for (int i = unlockedCount; i < abilityCount; i++)
            {
                GameplayAbilitySO ability = abilities[i];
                if (TryGetProgressionUnlockState(
                        tree,
                        state,
                        ability?.abilityId,
                        out bool isUnlocked))
                {
                    if (!isUnlocked)
                        return unlockedCount;
                    hasOpenedExtension = true;
                }

                if (hasOpenedExtension)
                    unlockedCount = i + 1;
            }
            return unlockedCount;
        }

        public float GetDodgeCooldownMultiplier(CharacterActorType type) =>
            GetResolvedGrowth(type).DodgeCooldownMultiplier;

        public IReadOnlyList<PassiveAbilitySO> GetGrantedPassives(
            CharacterActorType type) =>
            GetResolvedGrowth(type).GrantedPassives;

        /// <summary>전투와 UI가 공유하는 캐릭터 성장 최종 결과를 반환한다.</summary>
        public ResolvedCharacterGrowth GetResolvedGrowth(CharacterActorType type)
        {
            ReconcileLevel(type, notify: false);
            if (_resolvedGrowth.TryGetValue(type, out ResolvedCharacterGrowth resolved))
                return resolved;

            CharacterSkillTreeSO tree = GetTree(type);
            CharacterSkillProgressState state = EnsureState(type);
            resolved = _growthResolver.Resolve(
                type,
                tree,
                node => GetEffectiveRank(state, node),
                ++_resolvedGrowthVersion, _growthProvider?.Invoke(type), GetLevel(type));
            _resolvedGrowth[type] = resolved;
            return resolved;
        }

        /// <summary>초기 편성과 직접 편성 모두 해당 인물의 해금 여부를 적용한다.</summary>
        public GameplayAbilitySO ResolveSkill(CharacterActorType type, AbilitySetSO set, PlayerSkillSlot slot)
        {
            if (set == null) return null;
            int index = PlayerSkillLayout.EquippedIndex(slot);
            if (index < 0 || set.GetSkillPool().Count == 0 ||
                !_states.TryGetValue(type, out var state) || state.equippedSkillIds.Count == 0)
            {
                var initial = set.GetPlayerAbility(slot);
                return initial != null && IsAbilityUnlocked(type, initial.abilityId) ? initial : null;
            }
            if (index >= state.equippedSkillIds.Count) return null;
            string id = state.equippedSkillIds[index];
            if (string.IsNullOrEmpty(id) || state.equippedSkillIds.IndexOf(id) != index) return null;
            int count = set.GetSkillPool().Count;
            for (int i = 0; i < count; i++)
            {
                var skill = set.GetPoolSkill(i);
                if (skill != null && skill.abilityId == id && IsAbilityUnlocked(type, id)) return skill;
            }
            return null;
        }

        public bool SwapSkillSlots(CharacterActorType type, AbilitySetSO set, int first, int second)
        {
            if (_preserved.ContainsKey(type)) return false;
            if (type == CharacterActorType.None || set == null || first == second ||
                (uint)first >= PlayerSkillLayout.EquippedCount || (uint)second >= PlayerSkillLayout.EquippedCount)
                return false;
            var ids = new List<string>(PlayerSkillLayout.EquippedCount);
            for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
                ids.Add(ResolveSkill(type, set, PlayerSkillLayout.At(i))?.abilityId ?? string.Empty);
            if (ids[first] == ids[second]) return false;
            (ids[first], ids[second]) = (ids[second], ids[first]);
            EnsureState(type).equippedSkillIds = ids;
            OnSkillProgressChanged?.Invoke(type);
            return true;
        }

        /// <summary>이미 배치된 기술은 같은 칸에서 해제하고 다른 칸에서 서로 바꾼다.</summary>
        public bool PlaceSkill(CharacterActorType type, AbilitySetSO set, int index, int poolIndex)
        {
            if (type == CharacterActorType.None || set == null || _preserved.ContainsKey(type) ||
                (uint)index >= PlayerSkillLayout.EquippedCount) return false;
            var skill = set.GetPoolSkill(poolIndex);
            if (skill == null || !IsAbilityUnlocked(type, skill.abilityId)) return false;
            for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
            {
                if (ResolveSkill(type, set, PlayerSkillLayout.At(i)) != skill) continue;
                if (i != index) return SwapSkillSlots(type, set, i, index);
                var ids = new List<string>(PlayerSkillLayout.EquippedCount);
                for (int j = 0; j < PlayerSkillLayout.EquippedCount; j++)
                    ids.Add(j == index ? string.Empty :
                        ResolveSkill(type, set, PlayerSkillLayout.At(j))?.abilityId ?? string.Empty);
                EnsureState(type).equippedSkillIds = ids;
                OnSkillProgressChanged?.Invoke(type);
                return true;
            }
            return TryEquipSkill(type, set, index, poolIndex);
        }

        public bool TryEquipSkill(CharacterActorType type, AbilitySetSO set, int index, int poolIndex)
        {
            if (_preserved.ContainsKey(type)) return false;
            if (type == CharacterActorType.None || set == null || (uint)index >= PlayerSkillLayout.EquippedCount)
                return false;
            var skill = set.GetPoolSkill(poolIndex);
            if (skill == null || string.IsNullOrEmpty(skill.abilityId) || !IsAbilityUnlocked(type, skill.abilityId))
                return false;
            var next = new List<string>(PlayerSkillLayout.EquippedCount);
            for (int i = 0; i < PlayerSkillLayout.EquippedCount; i++)
            {
                var equipped = ResolveSkill(type, set, PlayerSkillLayout.At(i));
                if (equipped == skill) return false;
                next.Add(equipped?.abilityId ?? string.Empty);
            }
            next[index] = skill.abilityId;
            EnsureState(type).equippedSkillIds = next;
            OnSkillProgressChanged?.Invoke(type);
            return true;
        }

        public CharacterSkillProgressSaveData ExportSaveState(CharacterActorType type)
        {
            CharacterSkillProgressState state = EnsureState(type);
            if (_preserved.TryGetValue(type, out var original))
                return CopySave(original, state.bonusPointGrants);
            return new CharacterSkillProgressSaveData
            {
                skillTreeVersion = Mathf.Max(1, GetTree(type)?.skillTreeVersion ?? 1),
                bonusPointGrants = CloneGrants(state?.bonusPointGrants),
                takenNodes = CloneRanks(state?.takenNodes),
                equippedTraits = new(state?.equippedTraits ?? new List<string>()),
                challengeProgress = CopyChallenges(state?.challengeProgress),
                equippedSkillIds = state?.equippedSkillIds != null ? new List<string>(state.equippedSkillIds) : new(),
            };
        }

        private static CharacterSkillProgressSaveData CopySave(CharacterSkillProgressSaveData original,
            IReadOnlyList<SkillPointGrantEntry> grants) => new()
        {
            skillTreeVersion = original.skillTreeVersion,
            bonusPointGrants = CloneGrants(grants),
            takenNodes = CloneRanks(original.takenNodes),
            equippedTraits = new(original.equippedTraits ?? new List<string>()),
            challengeProgress = CopyChallenges(original.challengeProgress),
            equippedSkillIds = original.equippedSkillIds == null ? new() : new(original.equippedSkillIds),
        };

        /// <summary>원인 기반 저장값을 현재 레벨·트리 비용 규칙으로 다시 계산한다.</summary>
        public void ImportSaveState(
            CharacterActorType type,
            CharacterSkillProgressSaveData source)
        {
            if (type == CharacterActorType.None || source == null)
                return;

            int level = GetLevel(type);
            var state = new CharacterSkillProgressState
            {
                characterType = type,
                grantedUpToLevel = level,
                bonusPointGrants = CloneGrants(source.bonusPointGrants),
                takenNodes = CloneRanks(source.takenNodes),
                equippedTraits = new(source.equippedTraits ?? new List<string>()),
                challengeProgress = CopyChallenges(source.challengeProgress),
                equippedSkillIds = source.equippedSkillIds != null ? new List<string>(source.equippedSkillIds) : new(),
            };
            var tree = GetTree(type);
            if (tree?.skillReplacements?.Count > 0)
            {
                // 한 기술로 합쳐진 슬롯은 앞의 배치를 유지하고 뒤만 비운다.
                var slots = state.equippedSkillIds;
                for (int i = 0; i < slots.Count; i++)
                {
                    string current = tree.ResolveSavedSkill(slots[i]);
                    slots[i] = !string.IsNullOrEmpty(current) && slots.IndexOf(current, 0, i) >= 0
                        ? string.Empty : current;
                }
            }
            MigrateRanks(tree, source.skillTreeVersion, state.takenNodes);
            bool compatible = source.skillTreeVersion <= (tree?.skillTreeVersion ?? 1);
            foreach (var entry in state.takenNodes)
                if (!string.IsNullOrEmpty(entry.nodeId) && tree?.FindNode(entry.nodeId) == null)
                    compatible = false;
            if (!compatible)
            {
                _preserved[type] = CopySave(source, source.bonusPointGrants);
                state.takenNodes.Clear();
                state.equippedSkillIds.Clear();
            }
            else _preserved.Remove(type);
            state.totalPoints = GetTotalPoints(type, state);
            SanitizeRanks(state);
            RecalculateSpent(state);
            if (compatible && tree != null && tree.skillTreeVersion >= 3 && source.skillTreeVersion < 3)
            {
                var originalRanks = CloneRanks(state.takenNodes);
                bool restored = RestorePaths(tree, state);
                RecalculateSpent(state);
                if (!restored || state.spentPoints > state.totalPoints)
                {
                    // 구입한 기술은 계속 사용할 수 있지만, 원본을 덮어쓰는 투자는 중지한다.
                    _preserved[type] = CopySave(source, source.bonusPointGrants);
                    state.takenNodes = originalRanks;
                    RecalculateSpent(state);
                }
            }
            _states[type] = state;
            var savedSlots = state.equippedTraits;
            state.equippedTraits = new();
            foreach (var id in savedSlots)
            {
                var trait = Trait(type, id);
                if (trait == null || GetNodeRank(type, id) < 1) continue;
                if (state.equippedTraits.Exists(other => Trait(type, other)?.trait == trait.trait)) continue;
                state.equippedTraits.Add(id);
                if (state.equippedTraits.Count >= (level >= _pointRule.secondTraitLevel ? 2 : 1)) break;
            }
            InvalidateResolvedGrowth(type);
        }

        /// <summary>3.3 이하 세이브의 결과값에서 보너스 포인트 원인을 복원한다.</summary>
        public void ImportLegacyStates(IEnumerable<CharacterSkillProgressState> states)
        {
            _preserved.Clear();
            _states.Clear();
            _resolvedGrowth.Clear();
            if (states != null)
            {
                foreach (CharacterSkillProgressState source in states)
                    ImportLegacyState(source);
            }
            ReconcileAllLevels(notify: false);
        }

        /// <summary>혼합 또는 부분 세이브에서 누락된 캐릭터 한 명의 구형 진행도를 보완한다.</summary>
        public void ImportLegacyState(CharacterSkillProgressState source)
        {
            if (source == null
                || source.characterType == CharacterActorType.None
                || _states.ContainsKey(source.characterType))
            {
                return;
            }

            CharacterSkillProgressState state = Clone(source);
            int savedLevel = Mathf.Max(1, state.grantedUpToLevel);
            int migratedBonusPoints = Mathf.Max(
                0,
                state.totalPoints - _pointRule.TotalPointsAtLevel(savedLevel));
            state.bonusPointGrants.Clear();
            if (migratedBonusPoints > 0)
            {
                state.bonusPointGrants.Add(new SkillPointGrantEntry
                {
                    sourceId = LegacyBonusPointSourceId,
                    amount = migratedBonusPoints,
                });
            }
            ImportSaveState(state.characterType, new CharacterSkillProgressSaveData
            {
                skillTreeVersion = 1,
                bonusPointGrants = state.bonusPointGrants,
                takenNodes = state.takenNodes,
                equippedSkillIds = state.equippedSkillIds,
            });
        }

        public void Clear()
        {
            _preserved.Clear();
            _states.Clear();
            _resolvedGrowth.Clear();
        }

        private void ReconcileAllLevels(bool notify)
        {
            var types = new HashSet<CharacterActorType>(_trees.Keys);
            foreach (CharacterActorType type in _states.Keys)
                types.Add(type);
            foreach (CharacterActorType type in types)
                ReconcileLevel(type, notify);
        }

        private void ReconcileAllAccounting()
        {
            foreach (CharacterSkillProgressState state in _states.Values)
            {
                state.totalPoints = GetTotalPoints(state.characterType, state);
                SanitizeRanks(state);
                RecalculateSpent(state);
            }
        }

        private int GetTotalPoints(
            CharacterActorType type,
            CharacterSkillProgressState state) =>
            _pointRule.TotalPointsAtLevel(GetLevel(type))
            + SumBonusPoints(state?.bonusPointGrants);

        private int GetLevel(CharacterActorType type) =>
            Mathf.Max(1, _levelProvider?.Invoke(type) ?? 1);

        private void InvalidateResolvedGrowth(CharacterActorType type)
        {
            _resolvedGrowth.Remove(type);
        }

        private CharacterSkillProgressState EnsureState(
            CharacterActorType type,
            bool reconcile = true)
        {
            if (type == CharacterActorType.None)
                return null;
            if (!_states.TryGetValue(type, out CharacterSkillProgressState state))
            {
                int level = Mathf.Max(1, _levelProvider?.Invoke(type) ?? 1);
                state = new CharacterSkillProgressState
                {
                    characterType = type,
                    grantedUpToLevel = level,
                    totalPoints = _pointRule.TotalPointsAtLevel(level),
                    spentPoints = 0,
                    bonusPointGrants = new List<SkillPointGrantEntry>(),
                    takenNodes = new List<SkillNodeRankEntry>(),
                };
                _states.Add(type, state);
            }
            if (reconcile)
                ReconcileLevel(type, notify: false);
            return state;
        }

        private void SanitizeRanks(CharacterSkillProgressState state)
        {
            state.takenNodes ??= new List<SkillNodeRankEntry>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = state.takenNodes.Count - 1; i >= 0; i--)
            {
                SkillNodeRankEntry entry = state.takenNodes[i];
                string id = entry?.nodeId?.Trim();
                SkillNodeDefinition node = GetTree(state.characterType)?.FindNode(id);
                if (entry == null
                    || string.IsNullOrEmpty(id)
                    || node == null
                    || node.IsGrantedByDefault
                    || !seen.Add(id))
                {
                    state.takenNodes.RemoveAt(i);
                    continue;
                }
                entry.nodeId = id;
                int minimumRank = entry.grantedAtStart ? 1 : 0;
                int limit = Mathf.Max(Mathf.Max(1, node.maxRank), node.legacyRankLimit);
                entry.rank = Mathf.Clamp(entry.rank, minimumRank, limit);
            }
        }

        private void RecalculateSpent(CharacterSkillProgressState state)
        {
            int spent = 0;
            CharacterSkillTreeSO tree = GetTree(state.characterType);
            if (state.takenNodes != null)
            {
                for (int i = 0; i < state.takenNodes.Count; i++)
                {
                    SkillNodeRankEntry entry = state.takenNodes[i];
                    SkillNodeDefinition node = tree?.FindNode(entry?.nodeId);
                    if (node != null)
                        spent += Mathf.Max(0, entry.rank - (entry.grantedAtStart ? 1 : 0)) * Mathf.Max(1, node.cost);
                }
            }
            state.spentPoints = Mathf.Max(0, spent);
        }

        private static SkillNodeRankEntry FindEntry(
            CharacterSkillProgressState state,
            string nodeId)
        {
            if (state?.takenNodes == null || string.IsNullOrWhiteSpace(nodeId))
                return null;
            string normalized = nodeId.Trim();
            for (int i = 0; i < state.takenNodes.Count; i++)
                if (state.takenNodes[i] != null
                    && string.Equals(
                        state.takenNodes[i].nodeId?.Trim(),
                        normalized,
                        StringComparison.Ordinal))
                    return state.takenNodes[i];
            return null;
        }

        private static int FindRank(
            CharacterSkillProgressState state,
            string nodeId) =>
            Mathf.Max(0, FindEntry(state, nodeId)?.rank ?? 0);

        private static int GetEffectiveRank(
            CharacterSkillProgressState state,
            SkillNodeDefinition node)
        {
            if (node == null)
                return 0;
            int acquiredRank = FindRank(state, node.NormalizedId);
            return node.IsGrantedByDefault
                ? Mathf.Max(1, acquiredRank)
                : acquiredRank;
        }

        private bool TryGetProgressionUnlockState(
            CharacterSkillTreeSO tree,
            CharacterSkillProgressState state,
            string abilityId,
            out bool isUnlocked)
        {
            isUnlocked = false;
            if (string.IsNullOrWhiteSpace(abilityId))
                return false;

            bool isGated = false;
            if (tree?.nodes == null)
                return false;
            string normalizedAbilityId = abilityId.Trim();
            for (int i = 0; i < tree.nodes.Count; i++)
            {
                SkillNodeDefinition node = tree.nodes[i];
                if (node?.effects == null)
                    continue;
                for (int j = 0; j < node.effects.Count; j++)
                {
                    if (node.effects[j] is not AbilityUnlockEffect effect
                        || effect.grantedByDefault
                        || !string.Equals(
                            effect.abilityId?.Trim(),
                            normalizedAbilityId,
                            StringComparison.Ordinal))
                        continue;
                    isGated = true;
                    isUnlocked |= GetEffectiveRank(state, node) > 0;
                }
            }
            return isGated;
        }

        private static CharacterSkillProgressState Clone(
            CharacterSkillProgressState source)
        {
            var clone = new CharacterSkillProgressState
            {
                characterType = source.characterType,
                grantedUpToLevel = source.grantedUpToLevel,
                totalPoints = source.totalPoints,
                spentPoints = source.spentPoints,
                bonusPointGrants = CloneGrants(source.bonusPointGrants),
                takenNodes = CloneRanks(source.takenNodes),
                equippedTraits = new(source.equippedTraits ?? new List<string>()),
                challengeProgress = CopyChallenges(source.challengeProgress),
                equippedSkillIds = source.equippedSkillIds != null ? new List<string>(source.equippedSkillIds) : new(),
            };
            return clone;
        }

        private static List<SkillNodeRankEntry> CloneRanks(
            IReadOnlyList<SkillNodeRankEntry> source)
        {
            var result = new List<SkillNodeRankEntry>(source?.Count ?? 0);
            for (int i = 0; i < (source?.Count ?? 0); i++)
            {
                SkillNodeRankEntry entry = source[i];
                if (entry != null)
                    result.Add(new SkillNodeRankEntry
                    {
                        nodeId = entry.nodeId,
                        rank = entry.rank,
                        grantedAtStart = entry.grantedAtStart,
                    });
            }
            return result;
        }

        private static List<SkillPointGrantEntry> CloneGrants(
            IReadOnlyList<SkillPointGrantEntry> source)
        {
            var result = new List<SkillPointGrantEntry>(source?.Count ?? 0);
            for (int i = 0; i < (source?.Count ?? 0); i++)
            {
                SkillPointGrantEntry grant = source[i];
                string sourceId = grant?.sourceId?.Trim();
                if (string.IsNullOrEmpty(sourceId) || grant.amount <= 0)
                    continue;

                SkillPointGrantEntry existing = FindGrant(result, sourceId);
                if (existing != null)
                {
                    existing.amount += grant.amount;
                    continue;
                }

                result.Add(new SkillPointGrantEntry
                {
                    sourceId = sourceId,
                    amount = grant.amount,
                });
            }
            return result;
        }

        private static SkillPointGrantEntry FindGrant(
            IReadOnlyList<SkillPointGrantEntry> grants,
            string sourceId)
        {
            for (int i = 0; i < (grants?.Count ?? 0); i++)
            {
                SkillPointGrantEntry grant = grants[i];
                if (grant != null
                    && string.Equals(
                        grant.sourceId,
                        sourceId,
                        StringComparison.Ordinal))
                {
                    return grant;
                }
            }
            return null;
        }

        private static int[] CopyChallenges(int[] source)
        {
            var result = new int[3];
            if (source != null) Array.Copy(source, result, Math.Min(source.Length, result.Length));
            return result;
        }

        private static int SumBonusPoints(
            IReadOnlyList<SkillPointGrantEntry> grants)
        {
            int total = 0;
            for (int i = 0; i < (grants?.Count ?? 0); i++)
                total += Mathf.Max(0, grants[i]?.amount ?? 0);
            return total;
        }

        /// <summary>이전 버전에서 보유한 노드의 새 선행 경로를 한 번만 복원한다.</summary>
        private static bool RestorePaths(CharacterSkillTreeSO tree, CharacterSkillProgressState state)
        {
            var seen = new HashSet<string>();
            var visiting = new HashSet<string>();
            bool Visit(string id)
            {
                if (seen.Contains(id)) return true;
                var node = tree.FindNode(id);
                if (node == null || !visiting.Add(id)) return false;
                if (node.additionalRequiredNodeIds != null)
                    foreach (var other in node.additionalRequiredNodeIds)
                        if (!Visit(other)) return false;
                if (node.requiredNodeIds is { Count: > 0 } parents)
                {
                    if (node.anyParent)
                    {
                        string best = null;
                        int min = int.MaxValue;
                        foreach (var parent in parents)
                        {
                            int cost = PathCost(parent, tree.nodes.Count);
                            if (cost < min) { min = cost; best = parent; }
                        }
                        if (best == null || !Visit(best)) return false;
                    }
                    else foreach (var parent in parents) if (!Visit(parent)) return false;
                }
                if (GetEffectiveRank(state, node) == 0)
                    state.takenNodes.Add(new SkillNodeRankEntry { nodeId = id, rank = 1 });
                visiting.Remove(id);
                seen.Add(id);
                return true;
            }
            int PathCost(string id, int depth)
            {
                var n = tree.FindNode(id);
                if (n == null || depth <= 0) return int.MaxValue;
                int cost = GetEffectiveRank(state, n) > 0 ? 0 : n.cost;
                if (n.requiredNodeIds is not { Count: > 0 }) return cost;
                int previous = n.anyParent ? int.MaxValue : 0;
                foreach (string p in n.requiredNodeIds)
                {
                    int step = PathCost(p, depth - 1);
                    if (step == int.MaxValue) return step;
                    previous = n.anyParent ? Math.Min(previous, step) : previous + step;
                }
                return cost + previous;
            }
            for (int i = state.takenNodes.Count - 1; i >= 0; i--)
            {
                var rank = state.takenNodes[i];
                if (!rank.grantedAtStart && rank.rank > 0 && !Visit(rank.nodeId)) return false;
            }
            return true;
        }

        private static void MigrateRanks(
            CharacterSkillTreeSO tree,
            int savedVersion,
            List<SkillNodeRankEntry> ranks)
        {
            if (tree == null || ranks == null)
                return;
            for (int version = Mathf.Max(1, savedVersion); version < tree.skillTreeVersion; version++)
            {
                for (int i = ranks.Count - 1; i >= 0; i--)
                {
                    SkillNodeRankEntry rank = ranks[i];
                    var rule = tree.FindMigration(rank?.nodeId, version);
                    if (rule == null) continue;
                    rank.nodeId = rule.newNodeId?.Trim();
                    if (rank.rank <= 1 || string.IsNullOrWhiteSpace(rule.remainingRanksNodeId)) continue;
                    // 첫 단계에만 시작 지급을 유지한다. 남은 단계는 모두 직접 투자한 점수다.
                    ranks.Add(new SkillNodeRankEntry
                    {
                        nodeId = rule.remainingRanksNodeId.Trim(),
                        rank = rank.rank - 1,
                    });
                    rank.rank = 1;
                }
            }
        }
    }
}
