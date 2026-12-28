#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UPlayGround.Ability.Core;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;

namespace UPlayGround.Data.Editor.Party
{
    public static class CharacterSkillTreeValidator
    {
        private static readonly CharacterActorType[] RequiredPlayableCharacters =
        {
            CharacterActorType.Arin,
            CharacterActorType.Mukhwa,
            CharacterActorType.Cheongun,
            CharacterActorType.Geumhwi,
            CharacterActorType.Woryeong,
            CharacterActorType.Danhong,
            CharacterActorType.Yeohwa,
            CharacterActorType.Bom,
            CharacterActorType.Eunseol,
            CharacterActorType.Yawol,
            CharacterActorType.Raon,
            CharacterActorType.Hwarin,
            CharacterActorType.Reine,
            CharacterActorType.Lian,
            CharacterActorType.SeolA,
            CharacterActorType.Sera,
            CharacterActorType.YeonHoa,
            CharacterActorType.Yura,
            CharacterActorType.MyoRyeong,
            CharacterActorType.Myomyo,
            CharacterActorType.Lili,
        };

        [UPlayGround.EditorTools.UPlaygroundTool(
            "UPlayGround/검증/Character Skill Trees")]
        public static void ValidateAllMenu()
        {
            List<string> issues = ValidateAll();
            if (issues.Count == 0)
            {
                Debug.Log("[CharacterSkillTreeValidator] 검증 성공");
                return;
            }

            for (int i = 0; i < issues.Count; i++)
                Debug.LogError($"[CharacterSkillTreeValidator] {issues[i]}");
            Debug.LogError($"[CharacterSkillTreeValidator] 오류 {issues.Count}건");
        }

        public static List<string> ValidateAll()
        {
            var issues = new List<string>();
            List<CharacterSkillTreeSO> trees = LoadAll<CharacterSkillTreeSO>();
            var byCharacter = new Dictionary<CharacterActorType, CharacterSkillTreeSO>();
            var abilityIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameplayAbilitySO ability in LoadAll<GameplayAbilitySO>())
                if (ability != null && !string.IsNullOrWhiteSpace(ability.abilityId))
                    abilityIds.Add(ability.abilityId.Trim());

            for (int i = 0; i < trees.Count; i++)
            {
                CharacterSkillTreeSO tree = trees[i];
                if (tree.characterType == CharacterActorType.None)
                    issues.Add($"{AssetDatabase.GetAssetPath(tree)}: characterType이 None입니다.");
                else if (!byCharacter.TryAdd(tree.characterType, tree))
                    issues.Add($"{tree.characterType}: 스킬 트리가 중복입니다.");
                ValidateTree(tree, abilityIds, issues);
            }

            for (int i = 0; i < RequiredPlayableCharacters.Length; i++)
                if (!byCharacter.ContainsKey(RequiredPlayableCharacters[i]))
                    issues.Add(
                        $"플레이어블 캐릭터 {RequiredPlayableCharacters[i]}의 " +
                        "CharacterSkillTreeSO가 없습니다.");

            ValidatePartyConfigs(byCharacter, issues);
            return issues;
        }

        private static void ValidateTree(
            CharacterSkillTreeSO tree,
            HashSet<string> abilityIds,
            List<string> issues)
        {
            string path = AssetDatabase.GetAssetPath(tree);
            var nodes = new Dictionary<string, SkillNodeDefinition>(StringComparer.Ordinal);
            if (tree.nodes == null || tree.nodes.Count == 0)
            {
                issues.Add($"{path}: 노드가 없습니다.");
                return;
            }
            if (tree.skillTreeVersion < 1)
                issues.Add($"{path}: skillTreeVersion은 1 이상이어야 합니다.");
            if (tree.nodes.Count < 12)
                issues.Add($"{path}: 성장 노드가 부족합니다.");
            if (tree.initiallyUnlockedLightComboCount < 0
                || tree.initiallyUnlockedHeavyComboCount < 0)
            {
                issues.Add($"{path}: 기본 해금 콤보 타수는 0 이상이어야 합니다.");
            }

            for (int i = 0; i < tree.nodes.Count; i++)
            {
                SkillNodeDefinition node = tree.nodes[i];
                string id = node?.NormalizedId;
                if (node == null || string.IsNullOrWhiteSpace(id))
                {
                    issues.Add($"{path}: {i}번 nodeId가 비어 있습니다.");
                    continue;
                }
                if (!nodes.TryAdd(id, node))
                    issues.Add($"{path}: nodeId '{id}'가 중복입니다.");
                if (node.cost < 0 || node.cost == 0 && !node.IsGrantedByDefault)
                    issues.Add($"{path}/{id}: cost는 1 이상이어야 합니다.");
                if (node.maxRank <= 0)
                    issues.Add($"{path}/{id}: maxRank는 1 이상이어야 합니다.");
                if (node.maxRank != 1 && HasSingleRankEffect(node.effects))
                    issues.Add(
                        $"{path}/{id}: Ability 해금과 Passive 부여 노드는 maxRank가 1이어야 합니다.");
                ValidateEffects(path, id, node.effects, abilityIds, issues);
                ValidateDefaultGrantNode(path, id, node, issues);
            }
            ValidateMigrations(path, tree, nodes, issues);

            var roots = new HashSet<string>();
            var branches = new HashSet<string>();
            var unlocks = new Dictionary<string, SkillNodeDefinition>();
            var prerequisiteIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, SkillNodeDefinition> pair in nodes)
            {
                var node = pair.Value;
                foreach (var effect in node.effects ?? new List<SkillNodeEffect>())
                    if (effect is AbilityUnlockEffect unlock && !string.IsNullOrEmpty(unlock.abilityId)
                        && !unlocks.TryAdd(unlock.abilityId, node))
                        issues.Add($"{path}: 기술 해금 중복 {unlock.abilityId}");
                if (!node.IsGrantedByDefault) branches.Add(node.categoryName);
                var prerequisites = new List<string>(node.requiredNodeIds ?? new());
                if (node.additionalRequiredNodeIds != null) prerequisites.AddRange(node.additionalRequiredNodeIds);
                if (prerequisites == null || prerequisites.Count == 0)
                {
                    if (tree.skillTreeVersion < 3 && !node.IsGrantedByDefault && (!roots.Add(node.categoryName) || node.cost != 1))
                        issues.Add($"{path}/{pair.Key}: 각 분기는 1점짜리 입구가 하나 필요합니다.");
                    continue;
                }
                for (int i = 0; i < prerequisites.Count; i++)
                {
                    string required = prerequisites[i]?.Trim();
                    if (string.IsNullOrEmpty(required) || !nodes.ContainsKey(required))
                        issues.Add($"{path}/{pair.Key}: 존재하지 않는 선행 노드 '{prerequisites[i]}'.");
                    else
                    {
                        prerequisiteIds.Add(required);
                        if (pair.Value.IsGrantedByDefault && !nodes[required].IsGrantedByDefault)
                            issues.Add($"{path}/{pair.Key}: 기본 해금 노드 위에 잠길 수 있는 선행 노드 '{required}'가 있습니다.");
                    }
                }
            }
            if (tree.skillTreeVersion >= 3) ValidateLayout(path, nodes, issues);
            else if (roots.Count != 3 || !roots.SetEquals(branches))
                issues.Add($"{path}: 생존·공격·특수의 루트가 각각 하나씩 필요합니다. 현재 {roots.Count}개입니다.");

            var ends = new HashSet<string>();
            foreach (KeyValuePair<string, SkillNodeDefinition> pair in nodes)
            {
                if (tree.skillTreeVersion >= 3 || pair.Value.IsGrantedByDefault || prerequisiteIds.Contains(pair.Key))
                    continue;
                if (!ends.Add(pair.Value.categoryName))
                    issues.Add($"{path}/{pair.Key}: 같은 분기에 말단이 중복됩니다.");
                if (pair.Value.effects?.Exists(effect =>
                    effect is AbilityUnlockEffect or PassiveGrantEffect or AbilityScalarEffect) != true)
                    issues.Add($"{path}/{pair.Key}: 말단에는 기술 해금·강화 또는 패시브가 필요합니다.");
            }
            if (tree.skillTreeVersion < 3 && !ends.SetEquals(branches))
                issues.Add($"{path}: 세 분기 말단 핵심 노드가 각각 하나씩 필요합니다.");
            ValidateLoadout(tree, unlocks, issues);

            var visiting = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in nodes.Keys)
                DetectCycle(path, id, nodes, visiting, visited, issues);
        }

        private static void ValidateLayout(string path, Dictionary<string, SkillNodeDefinition> nodes, List<string> issues)
        {
            var paid = new List<SkillNodeDefinition>();
            var edges = new List<(Vector2 a, Vector2 b)>();
            var traits = new HashSet<int>();
            int roots = 0;
            foreach (var node in nodes.Values)
            {
                if (node.IsGrantedByDefault) continue;
                if (node.effects != null)
                    foreach (var effect in node.effects)
                        if (effect is GrowthTraitEffect t && (t.trait < 0 || t.trait >= 6 || !traits.Add(t.trait)))
                            issues.Add($"{path}/{node.nodeId}: 잘못되거나 중복된 특성");
                Vector2 b = node.layoutPosition;
                foreach (var other in paid)
                    if (Vector2.Distance(b, other.layoutPosition) < 120f)
                        issues.Add($"{path}/{node.nodeId}: {other.nodeId}와 위치 중첩");
                paid.Add(node);
                if (node.requiredNodeIds == null || node.requiredNodeIds.Count == 0) { roots++; continue; }
                foreach (string id in node.requiredNodeIds)
                {
                    if (id == null || !nodes.TryGetValue(id, out var parent)) continue;
                    var a = parent.layoutPosition;
                    if (a.y >= b.y) issues.Add($"{path}/{node.nodeId}: 아래로 내려가지 않는 경로");
                    foreach (var edge in edges)
                        if (Side(a,b,edge.a) * Side(a,b,edge.b) < 0 && Side(edge.a,edge.b,a) * Side(edge.a,edge.b,b) < 0)
                            issues.Add($"{path}/{node.nodeId}: 연결선 교차");
                    edges.Add((a,b));
                }
            }
            if (roots == 0) issues.Add($"{path}: 진입 경로가 없습니다.");
            static float Side(Vector2 a, Vector2 b, Vector2 c) =>
                (b.x-a.x)*(c.y-a.y) - (b.y-a.y)*(c.x-a.x);
        }

        private static void ValidateLoadout(CharacterSkillTreeSO tree,
            Dictionary<string, SkillNodeDefinition> unlocks, List<string> issues)
        {
            foreach (var definition in LoadAll<PlayerCharacterDefinitionSO>())
            {
                if (definition.characterType != tree.characterType) continue;
                var set = definition.abilitySet;
                var ultimate = set?.GetPlayerAbility(PlayerSkillSlot.Ultimate);
                if (ultimate == null || !unlocks.TryGetValue(ultimate.abilityId, out var entry)
                    || !entry.IsGrantedByDefault || entry.requiredNodeIds.Count != 0)
                    issues.Add($"{tree.name}: 실제 궁극기 슬롯과 기본 지급을 확인하세요.");
                if (set == null) continue;
                var pool = new HashSet<string>();
                for (int i = 0; i < set.GetSkillPool().Count; i++)
                {
                    var skill = set.GetPoolSkill(i);
                    if (skill == null || !pool.Add(skill.abilityId) || !unlocks.ContainsKey(skill.abilityId))
                        issues.Add($"{tree.name}: 장착 기술 {i}번의 중복 또는 해금 정보 누락.");
                }
                if (pool.Count <= PlayerSkillLayout.EquippedCount)
                    issues.Add($"{tree.name}: 장착 기술 선택지가 부족합니다.");
                return;
            }
            issues.Add($"{tree.name}: 플레이어 정의가 없습니다.");
        }

        private static void ValidateEffects(
            string path,
            string nodeId,
            List<SkillNodeEffect> effects,
            HashSet<string> abilityIds,
            List<string> issues)
        {
            if (effects == null) return;
            for (int i = 0; i < effects.Count; i++)
            {
                switch (effects[i])
                {
                    case null:
                        issues.Add($"{path}/{nodeId}: {i}번 효과가 null입니다.");
                        break;
                    case StatDeltaEffect stat when !stat.AttributeId.IsValid:
                        issues.Add($"{path}/{nodeId}: StatDeltaEffect Attribute ID가 비어 있습니다.");
                        break;
                    case StatDeltaEffect stat when stat.operation == AttributeModifierOperation.Override:
                        issues.Add($"{path}/{nodeId}: 스킬 트리는 base 오염 방지를 위해 Override를 사용할 수 없습니다.");
                        break;
                    case AbilityScalarEffect scalar when string.IsNullOrWhiteSpace(scalar.abilityId)
                                                       || !abilityIds.Contains(scalar.abilityId.Trim()):
                        issues.Add($"{path}/{nodeId}: AbilityScalarEffect abilityId '{scalar.abilityId}'를 해석할 수 없습니다.");
                        break;
                    case AbilityUnlockEffect unlock when string.IsNullOrWhiteSpace(unlock.abilityId)
                                                       || !abilityIds.Contains(unlock.abilityId.Trim()):
                        issues.Add($"{path}/{nodeId}: AbilityUnlockEffect abilityId '{unlock.abilityId}'를 해석할 수 없습니다.");
                        break;
                    case DodgeCooldownEffect dodge when dodge.reductionPerRank < 0f
                                                         || dodge.reductionPerRank > 0.8f:
                        issues.Add($"{path}/{nodeId}: DodgeCooldownEffect 감소율은 0~0.8 범위여야 합니다.");
                        break;
                    case PassiveGrantEffect grant when grant.passive == null:
                        issues.Add($"{path}/{nodeId}: PassiveGrantEffect passive가 비어 있습니다.");
                        break;
                }
            }
        }

        private static bool HasSingleRankEffect(List<SkillNodeEffect> effects)
        {
            for (int i = 0; i < (effects?.Count ?? 0); i++)
            {
                if (effects[i] is AbilityUnlockEffect
                    || effects[i] is PassiveGrantEffect)
                {
                    return true;
                }
            }
            return false;
        }

        private static void ValidateMigrations(
            string path,
            CharacterSkillTreeSO tree,
            Dictionary<string, SkillNodeDefinition> nodes,
            List<string> issues)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < (tree.nodeIdMigrations?.Count ?? 0); i++)
            {
                SkillNodeIdMigration migration = tree.nodeIdMigrations[i];
                string oldId = migration?.oldNodeId?.Trim();
                if (migration == null || string.IsNullOrEmpty(oldId))
                {
                    issues.Add($"{path}: {i}번 노드 ID 마이그레이션의 이전 ID가 비어 있습니다.");
                    continue;
                }
                if (migration.fromVersion < 1
                    || migration.fromVersion >= Mathf.Max(1, tree.skillTreeVersion))
                {
                    issues.Add(
                        $"{path}/{oldId}: fromVersion은 1 이상이고 현재 버전보다 작아야 합니다.");
                }
                string key = $"{migration.fromVersion}:{oldId}";
                if (!keys.Add(key))
                    issues.Add($"{path}/{oldId}: 같은 버전의 마이그레이션이 중복입니다.");

                string currentId = tree.MigrateNodeId(oldId, migration.fromVersion);
                if (!string.IsNullOrWhiteSpace(migration.remainingRanksNodeId)
                    && tree.MigrateNodeId(migration.remainingRanksNodeId, migration.fromVersion + 1) is { Length: > 0 } remaining
                    && !nodes.ContainsKey(remaining))
                    issues.Add($"{path}/{oldId}: 분리한 반복 강화 노드가 없습니다.");
                if (!string.IsNullOrEmpty(currentId) && !nodes.ContainsKey(currentId))
                {
                    issues.Add(
                        $"{path}/{oldId}: 마이그레이션 결과 '{currentId}'가 현재 트리에 없습니다.");
                }
            }
        }

        private static void ValidateDefaultGrantNode(
            string path,
            string nodeId,
            SkillNodeDefinition node,
            List<string> issues)
        {
            bool hasDefaultGrant = false;
            for (int i = 0; i < (node.effects?.Count ?? 0); i++)
            {
                if (node.effects[i] is AbilityUnlockEffect
                    {
                        grantedByDefault: true,
                    })
                {
                    hasDefaultGrant = true;
                    break;
                }
            }

            if (!hasDefaultGrant)
                return;
            if (!node.IsGrantedByDefault)
            {
                issues.Add(
                    $"{path}/{nodeId}: 기본 해금 노드는 maxRank 1의 단일 "
                    + "AbilityUnlockEffect만 가져야 합니다.");
            }
        }

        private static void DetectCycle(
            string path,
            string id,
            Dictionary<string, SkillNodeDefinition> nodes,
            HashSet<string> visiting,
            HashSet<string> visited,
            List<string> issues)
        {
            if (visited.Contains(id)) return;
            if (!visiting.Add(id))
            {
                issues.Add($"{path}: '{id}'에서 선행 노드 순환 참조가 발견됐습니다.");
                return;
            }

            var required = new List<string>(nodes[id].requiredNodeIds ?? new());
            if (nodes[id].additionalRequiredNodeIds != null) required.AddRange(nodes[id].additionalRequiredNodeIds);
            if (required != null)
                for (int i = 0; i < required.Count; i++)
                {
                    string next = required[i]?.Trim();
                    if (!string.IsNullOrEmpty(next) && nodes.ContainsKey(next))
                        DetectCycle(path, next, nodes, visiting, visited, issues);
                }
            visiting.Remove(id);
            visited.Add(id);
        }

        private static void ValidatePartyConfigs(
            Dictionary<CharacterActorType, CharacterSkillTreeSO> trees,
            List<string> issues)
        {
            foreach (PartyConfigSO config in LoadAll<PartyConfigSO>())
            {
                if (config == null) continue;
                var linkedCharacters = new HashSet<CharacterActorType>();
                if (config.characterSkillTrees != null)
                    for (int i = 0; i < config.characterSkillTrees.Count; i++)
                    {
                        CharacterSkillTreeSO linked = config.characterSkillTrees[i];
                        if (linked != null)
                            linkedCharacters.Add(linked.characterType);
                    }
                for (int i = 0; i < RequiredPlayableCharacters.Length; i++)
                    if (!linkedCharacters.Contains(RequiredPlayableCharacters[i]))
                        issues.Add(
                            $"{AssetDatabase.GetAssetPath(config)}: 플레이어블 캐릭터 " +
                            $"{RequiredPlayableCharacters[i]} 스킬 트리가 연결되지 않았습니다.");
                int levelCap = 0;
                if (config.growthData != null && config.growthData.Count > 0)
                    for (int i = 0; i < config.growthData.Count; i++)
                        if (config.growthData[i] != null)
                            levelCap = Mathf.Max(levelCap, config.growthData[i].levelCap);
                if (levelCap <= 0)
                    levelCap = 100;
                int totalPoints = (config.skillPointRule ?? new SkillPointRule())
                    .TotalPointsAtLevel(levelCap);
                foreach (CharacterSkillTreeSO tree in trees.Values)
                {
                    int totalCost = 0;
                    int cheapestRootCost = int.MaxValue;
                    if (tree.nodes != null)
                        for (int i = 0; i < tree.nodes.Count; i++)
                            if (tree.nodes[i] != null && !tree.nodes[i].IsGrantedByDefault)
                            {
                                totalCost += Mathf.Max(1, tree.nodes[i].cost)
                                             * Mathf.Max(1, tree.nodes[i].maxRank);
                                if (tree.nodes[i].requiredNodeIds == null
                                    || tree.nodes[i].requiredNodeIds.Count == 0)
                                    cheapestRootCost = Mathf.Min(
                                        cheapestRootCost,
                                        Mathf.Max(1, tree.nodes[i].cost));
                            }
                    if (cheapestRootCost == int.MaxValue
                        || totalPoints < cheapestRootCost)
                        issues.Add(
                            $"{tree.name}: 레벨 상한 포인트({totalPoints})로 취득 가능한 루트 노드가 없습니다.");
                    var rule = config.skillPointRule ?? new SkillPointRule();
                    int budget = totalPoints + rule.regionCap + rule.personalCap + rule.challengeCap + rule.Limit("training", levelCap);
                    if (tree.skillTreeVersion >= 3 && totalCost != budget)
                        issues.Add($"{tree.name}: 총 비용 {totalCost}점, 획득 가능 {budget}점이 다릅니다.");
                    else if (tree.skillTreeVersion < 3 && totalCost > totalPoints)
                        issues.Add(
                            $"{tree.name}: 레벨 상한 포인트({totalPoints})로 전체 노드({totalCost})를 " +
                            "취득할 수 없습니다.");
                }
            }
        }

        private static List<T> LoadAll<T>() where T : UnityEngine.Object
        {
            var result = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(
                    AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) result.Add(asset);
            }
            return result;
        }
    }
}
#endif
