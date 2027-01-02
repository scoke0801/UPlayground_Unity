using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.AI.BehaviorTree.Editor;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.EditorTools;
using UPlayGround.Gameplay.Tag;
using Motion = UPlayGround.Animation.Motion;

namespace UPlayGround.Tool.Editor.Combat
{
    /// <summary>
    /// 그리핀 보스 데이터를 정예 그리핀 에셋을 복제해 만든다. 지상 AI·체력 구간·보스 BT·3연속 돌진을 연결한다.
    /// 돌풍은 정예 AbilitySet을 상속해 그대로 쓰므로, 돌풍이 바뀌면 다시 실행해 모션 매핑과 착지 대기 시간을 맞춘다.
    /// 원본 그리핀 에셋은 수정하지 않는다. 설계: Assets/docs/design/combat/monster/GRIFFIN_BOSS_DESIGN.md
    /// </summary>
    public static class GriffinBossAuthoring
    {
        private const string Root = "Assets/10.Datas/Actor/Boss/Griffin";
        private const string AbilityRoot = "Assets/10.Datas/Ability/Actor/Boss/Griffin";
        private const string PrefabPath = "Assets/03.Prefabs/Actor/Monster/MonsterActor_GriffinBoss.prefab";
        private const string BtJsonPath = "Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_Griffin.json";
        private const string BtAssetPath = "Assets/10.Datas/AI/BehaviorTree/Generated/BT_Boss_Griffin.asset";

        private const string SourceDefinition = "Assets/10.Datas/Actor/DataBase/Griffin_Elite.asset";
        private const string SourceBehavior = "Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_griffin.asset";
        private const string GriffinAbilityRoot = "Assets/10.Datas/Ability/Actor/griffin";
        private const string GriffinMotionRoot = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Griffin";
        private const string ChargeTelegraphPrefab = "Assets/03.Prefabs/Effects/Griffin/Griffin_ChargeTelegraph.prefab";
        private const string FXDatabasePath = "Assets/10.Datas/Path/FXPrefabDatabase.asset";
        private const string TagRegistryPath = "Assets/Resources/GameplayTagRegistry.asset";

        private const string ActorId = "Boss_Griffin";
        private const string RushMotionKey = "GriffinBoss.GaleRush";
        private const string ChargeTelegraphFXKey = "Griffin_ChargeTelegraph";
        private const string GustSpentTag = "State.Encounter.Griffin.GustSpent";
        private const string RushSpentTag = "State.Encounter.Griffin.RushSpent";

        // 설계 "강한 돌진": 첫 예고 1.0초, 이후 예고 0.8초, 돌진 0.4초, 방향 전환 0.45초, 마지막 접지부터 반격 4.0초.
        private const float FirstAimDuration = 1.0f;
        private const float LaterAimLockLead = 0.8f;
        private const float TurnDuration = 0.45f;
        private const float DashDuration = 0.4f;
        private const float RushRecoveryDuration = 4.0f;
        private const int RushCount = 3;
        private const float RushWidth = 2f;
        private const float RushMaxDistance = 12f;
        private const float RushMinDistance = 4f;
        private const float RushOvershoot = 4f;
        // 마지막 회차는 대상 바로 뒤에 내려앉아, 옆으로 피한 플레이어가 짧게 달려 닿는다.
        private const float LastRushOvershoot = 1.5f;
        private const float RushDamage = 40f;
        private const float RushPoiseDamage = 45f;
        // 설계 "돌풍": 착지 공격 기회 3.0초. BT는 돌풍 시작부터 (돌풍 모션 길이 + 이 값) 동안 제자리에서 기다린다.
        private const float GustLandingWindow = 3.0f;

        [UPlaygroundTool("Combat.AuthorGriffinBoss")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play Mode에서는 보스 데이터를 저작하지 않습니다.");

            EnsureFolder(Root);
            EnsureFolder(AbilityRoot);

            EnsureTag(RushSpentTag, "이번 전투에서 그리핀 보스의 연속 돌진을 사용했다.");
            RegisterFX(ChargeTelegraphFXKey, Load<GameObject>(ChargeTelegraphPrefab), "그리핀 직선 돌진 예고(폭 2m, 길이 12m 기준)");

            MotionSetAsset rushMotion = BuildRushMotion();
            List<GameplayAbilitySO> melee = BuildMeleeAbilities();
            GameplayAbilitySO rush = BuildRushAbility();
            AbilitySetSO abilitySet = BuildAbilitySet(melee, rush);
            GameplayAbilitySO gust = FindSingleGust(abilitySet);
            ScriptableObject motionMap = BuildMotionMap(rushMotion);
            float gustDuration = ResolveMotionDuration(motionMap, ReadMotionKey(gust));
            WriteGustLandingCooldown(gustDuration + GustLandingWindow);
            EnemyBehaviorSO behavior = BuildBehavior();
            BuildActor(abilitySet, motionMap, behavior);

            AssetDatabase.SaveAssets();
            Debug.Log($"[GriffinBossAuthoring] 그리핀 보스 데이터 저작을 마쳤습니다. 돌풍={gust.abilityId}, 돌풍 모션 {gustDuration:0.00}초.");
        }

        // ── 연속 돌진 모션 ──

        /// <summary>도약 → (조준·돌진) × 3 → 착지·반격 기회. 조준과 돌진의 시점은 이 모션이 소유한다.</summary>
        private static MotionSetAsset BuildRushMotion()
        {
            MotionSetAsset asset = CopyOrLoad<MotionSetAsset>(
                $"{GriffinMotionRoot}/Griffin_FlyMove.asset", $"{Root}/GriffinBoss_GaleRush.asset");

            AnimationClip takeOff = FirstClip("Griffin_Jump");
            AnimationClip glide = FirstClip("Griffin_FlyMove");
            AnimationClip hover = FirstClip("Griffin_FlyIdle");
            AnimationClip land = FirstClip("Griffin_Land");
            AnimationClip idle = FirstClip("Griffin_Idle");

            float landDuration = Mathf.Clamp(land.length, 0.4f, 1.2f);
            var motions = new List<Motion> { CreateMotion("도약 준비", takeOff, FirstAimDuration) };
            for (int i = 0; i < RushCount; i++)
            {
                if (i > 0) motions.Add(CreateMotion($"방향 전환·예고 {i + 1}", hover, TurnDuration + LaterAimLockLead));
                motions.Add(CreateMotion($"돌진 {i + 1}", glide, DashDuration));
            }

            motions.Add(CreateMotion("착지", land, landDuration));
            motions.Add(CreateMotion("숨 고르기", idle, RushRecoveryDuration - landDuration));
            asset.motionSet.motions = motions;
            asset.motionSet.globalEvents = new List<MotionEventBase>();

            float time = 0f;
            for (int i = 0; i < RushCount; i++)
            {
                float aimDuration = i == 0 ? FirstAimDuration : TurnDuration + LaterAimLockLead;
                float lockLead = i == 0 ? FirstAimDuration : LaterAimLockLead;
                float overshoot = i == RushCount - 1 ? LastRushOvershoot : RushOvershoot;
                AddRushStage(asset.motionSet, i, time, aimDuration, lockLead, overshoot);
                time += aimDuration + DashDuration;
            }

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void AddRushStage(
            UPlayGround.Animation.MotionSet motionSet, int hitPhase, float aimStart, float aimDuration,
            float lockLead, float overshoot)
        {
            float dashStart = aimStart + aimDuration;
            float dashEnd = dashStart + DashDuration;
            motionSet.globalEvents.Add(new LinearRushAimEvent
            {
                startTime = aimStart,
                endTime = dashStart,
                hitPhaseIndex = hitPhase,
                lockLeadTime = lockLead,
                path = new LinearRushPathSettings
                {
                    maxDistance = RushMaxDistance,
                    minDistance = RushMinDistance,
                    overshootDistance = overshoot,
                    width = RushWidth,
                    telegraphFXKey = ChargeTelegraphFXKey,
                    telegraphBaseWidth = 2f,
                    telegraphBaseLength = 12f,
                },
            });
            motionSet.globalEvents.Add(new LinearRushMoveEvent
            {
                startTime = dashStart,
                endTime = dashEnd,
                hitPhaseIndex = hitPhase,
            });

            // 판정 폭은 예고 폭과 같다. 이동 경로를 이어서 검사하는 방식은 구형만 지원하므로 상자는 몸을 따라가게 한다.
            // 길이 3m가 한 프레임 이동량(30fps에서 약 0.5m)보다 길어 사이를 건너뛰지 않는다.
            motionSet.globalEvents.Add(new BeginCollisionEvent
            {
                startTime = dashStart,
                endTime = dashEnd,
                hitPhaseIndex = hitPhase,
                suppressWeaponAim = true,
                collisionSource = CollisionSourceType.ExplicitShape,
                explicitShape = new ExplicitCollisionShapeData
                {
                    shapeType = CollisionShapeType.Box,
                    anchor = CollisionAnchorType.ActorRoot,
                    anchorSampling = CollisionAnchorSampling.FollowDuringWindow,
                    evaluation = CollisionEvaluationType.Window,
                    direction = CollisionDirectionType.ShapeCenterToTarget,
                    localOffset = new Vector3(0f, 1.2f, 0.5f),
                    boxSize = new Vector3(RushWidth, 2.4f, 3f),
                },
            });
        }

        private static Motion CreateMotion(string name, AnimationClip clip, float duration) => new()
        {
            id = Guid.NewGuid().ToString("N"),
            motionName = name,
            motionClip = clip,
            clipStartTime = -1f,
            clipEndTime = -1f,
            playbackSpeed = clip.length / Mathf.Max(0.05f, duration),
        };

        private static AnimationClip FirstClip(string motionSetName)
        {
            var set = Load<MotionSetAsset>($"{GriffinMotionRoot}/{motionSetName}.asset");
            AnimationClip clip = set.motionSet?.motions?.FirstOrDefault()?.motionClip;
            return clip != null ? clip : throw new InvalidOperationException($"클립이 없습니다: {motionSetName}");
        }

        // ── Ability ──

        private sealed class MeleeSpec
        {
            public string Source;
            public string Name;
            public string DisplayName;
            public AbilityAttackCategory Category;
            public AbilityAIRole Role;
        }

        /// <summary>
        /// 근접 3종은 역할만 보스용으로 바꾼다. 원본 날개 공격이 돌풍과 같은 Heavy/Signature라
        /// 그대로 두면 BT가 둘을 구분하지 못한다.
        /// </summary>
        private static List<GameplayAbilitySO> BuildMeleeAbilities()
        {
            var specs = new[]
            {
                new MeleeSpec { Source = "GA_griffin_01_Attack_1", Name = "Claw", DisplayName = "앞발 할퀴기",
                    Category = AbilityAttackCategory.Basic, Role = AbilityAIRole.Opener },
                new MeleeSpec { Source = "GA_griffin_02_Attack_2", Name = "Peck", DisplayName = "부리 쪼기",
                    Category = AbilityAttackCategory.Basic, Role = AbilityAIRole.Punish },
                new MeleeSpec { Source = "GA_griffin_03_Attack_3", Name = "WingSweep", DisplayName = "날개 치기",
                    Category = AbilityAttackCategory.Heavy, Role = AbilityAIRole.GapCloser },
            };

            return specs.Select(spec =>
            {
                GameplayAbilitySO ability = CopyAbilityWithFreshPayload(spec.Source, spec.Name, out AbilityAttackInfo info);
                ability.presentation.displayName = spec.DisplayName;
                info.attackCategory = spec.Category;
                info.aiRoles = spec.Role;
                info.aiSelectable = true;
                EditorUtility.SetDirty(ability);
                return ability;
            }).ToList();
        }

        private static GameplayAbilitySO BuildRushAbility()
        {
            GameplayAbilitySO ability = CopyAbilityWithFreshPayload(
                "GA_griffin_03_Attack_3", "GaleRush", out AbilityAttackInfo info);
            ability.presentation.displayName = "돌풍 돌진";
            ability.presentation.description = "세 번 연속으로 낮게 돌진한 뒤 내려앉는다.";
            ability.cooldown.durationSeconds = 0f;
            ability.activation.minDistance = 0f;
            ability.activation.maxDistance = 25f;

            HitPhaseData template = info.baseInfo.hitPhases[0];
            info.baseInfo.attackType = AttackType.Melee;
            info.baseInfo.hitPhases = Enumerable.Range(0, RushCount).Select(_ =>
            {
                var phase = JsonUtility.FromJson<HitPhaseData>(JsonUtility.ToJson(template));
                phase.damage = RushDamage;
                phase.poiseDamage = RushPoiseDamage;
                phase.reactionType = AttackReactionType.KnockBack;
                phase.targetingRange = RushMaxDistance;
                phase.impactOffset = Vector3.zero;
                phase.projectileDefinition = null;
                return phase;
            }).ToList();
            info.attackCategory = AbilityAttackCategory.Skill;
            info.aiRoles = AbilityAIRole.Finisher;
            info.aiSelectable = true;
            info.useTelegraph = false;
            info.useMotionEventTelegraph = true;
            info.useDangerRing = false;
            info.defenseType = AttackDefenseType.Unblockable;

            var serialized = new SerializedObject(ability);
            SetTags(serialized.FindProperty("activation.requiredTagIds"), GustSpentTag);
            SetTags(serialized.FindProperty("activation.blockedTagIds"), RushSpentTag);
            SerializedProperty commit = serialized.FindProperty("commitEffects");
            commit.arraySize = 1;
            commit.GetArrayElementAtIndex(0).objectReferenceValue = BuildRushSpentEffect(ability);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // 체력 35% 이하에서만 후보가 된다. 돌풍 사용 태그가 있어야 하므로 두 체력선을 한 번에 넘어도 돌풍이 먼저다.
            var payload = (ScriptableObject)ability.variants[0].executionPayload;
            var payloadObject = new SerializedObject(payload);
            payloadObject.FindProperty("attackInfo.motionKey.value").stringValue = RushMotionKey;
            SerializedProperty conditions = payloadObject.FindProperty("attackInfo.conditionGroup.conditions");
            conditions.arraySize = 1;
            SerializedProperty condition = conditions.GetArrayElementAtIndex(0);
            condition.FindPropertyRelative("type").intValue = (int)ConditionType.SelfHealthBased;
            condition.FindPropertyRelative("minHealthPercent").floatValue = 0f;
            condition.FindPropertyRelative("maxHealthPercent").floatValue = 0.35f;
            condition.FindPropertyRelative("includeMaxHealth").boolValue = true;
            condition.FindPropertyRelative("minRange").floatValue = 0f;
            condition.FindPropertyRelative("maxRange").floatValue = 25f;
            condition.FindPropertyRelative("maxAllyCount").intValue = 99;
            condition.FindPropertyRelative("minLevel").intValue = 1;
            condition.FindPropertyRelative("maxLevel").intValue = 99;
            payloadObject.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(payload);
            EditorUtility.SetDirty(ability);
            return ability;
        }

        /// <summary>원본을 한 번 복제하고, 실행 데이터는 매번 원본에서 다시 복사해 재실행해도 누적되지 않게 한다.</summary>
        private static GameplayAbilitySO CopyAbilityWithFreshPayload(
            string source, string name, out AbilityAttackInfo info)
        {
            string sourcePath = $"{GriffinAbilityRoot}/{source}.asset";
            GameplayAbilitySO ability = CopyOrLoad<GameplayAbilitySO>(sourcePath, $"{AbilityRoot}/GA_GriffinBoss_{name}.asset");
            GameplayAbilitySO original = Load<GameplayAbilitySO>(sourcePath);

            ability.name = $"GA_GriffinBoss_{name}";
            ability.abilityId = $"Boss.Griffin.{name}";
            ability.presentation.description = string.Empty;

            var payload = (ScriptableObject)ability.variants[0].executionPayload;
            EditorUtility.CopySerialized((ScriptableObject)original.variants[0].executionPayload, payload);
            payload.name = $"Payload_GriffinBoss_{name}";
            info = ((UPlayGroundMotionAbilityPayloadSO)payload).attackInfo;
            info.isMotionContentPending = false;
            EditorUtility.SetDirty(payload);
            return ability;
        }

        private static GameplayEffectSO BuildRushSpentEffect(GameplayAbilitySO owner)
        {
            string ownerPath = AssetDatabase.GetAssetPath(owner);
            const string effectName = "GE_GriffinBoss_RushSpent";
            GameplayEffectSO effect = AssetDatabase.LoadAllAssetsAtPath(ownerPath)
                .OfType<GameplayEffectSO>().FirstOrDefault(e => e.name == effectName);
            if (effect == null)
            {
                effect = ScriptableObject.CreateInstance<GameplayEffectSO>();
                effect.name = effectName;
                AssetDatabase.AddObjectToAsset(effect, owner);
            }

            var serialized = new SerializedObject(effect);
            serialized.FindProperty("effectId").stringValue = "GriffinBoss.RushSpent";
            serialized.FindProperty("presentation.displayName").stringValue = "돌풍 돌진 사용";
            serialized.FindProperty("durationType").intValue = (int)GameplayEffectDurationType.Infinite;
            SetTags(serialized.FindProperty("grantedTagIds"), RushSpentTag);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(effect);
            return effect;
        }

        private static void SetTags(SerializedProperty list, params string[] tags)
        {
            list.arraySize = tags.Length;
            for (int i = 0; i < tags.Length; i++)
                list.GetArrayElementAtIndex(i).FindPropertyRelative("_tagName").stringValue = tags[i];
        }

        /// <summary>정예 Set을 상속해 돌풍 교체를 그대로 따라가고, 근접은 보스용으로 바꾸며 비행 공격은 뺀다.</summary>
        private static AbilitySetSO BuildAbilitySet(List<GameplayAbilitySO> melee, GameplayAbilitySO rush)
        {
            AbilitySetSO elite = Load<AbilitySetSO>($"{GriffinAbilityRoot}/AbilitySet_griffin_Elite.asset");
            AbilitySetSO set = CopyOrLoad<AbilitySetSO>(
                AssetDatabase.GetAssetPath(elite), $"{AbilityRoot}/AbilitySet_GriffinBoss.asset");

            set.baseSet = elite;
            set.abilityOverrides = new List<AbilitySetSO.AbilityOverrideEntry>
            {
                Replace("GA_griffin_01_Attack_1", melee[0]),
                Replace("GA_griffin_02_Attack_2", melee[1]),
                Replace("GA_griffin_03_Attack_3", melee[2]),
                Remove("GA_griffin_04_Fly_Move"),
                Remove("GA_griffin_05_Fly_Bolt"),
                Remove("GA_griffin_06_WingSpin"),
            };
            set.additionalAbilities = new List<GameplayAbilitySO> { rush };
            set.editorMemo = "그리핀 보스. GriffinBossAuthoring으로 재생성한다. 돌풍은 정예 Set에서 상속한다.";
            EditorUtility.SetDirty(set);
            return set;
        }

        private static AbilitySetSO.AbilityOverrideEntry Replace(string source, GameplayAbilitySO replacement) => new()
        {
            sourceAbility = Load<GameplayAbilitySO>($"{GriffinAbilityRoot}/{source}.asset"),
            operation = AbilitySetOverrideOperation.Replace,
            replacementAbility = replacement,
        };

        private static AbilitySetSO.AbilityOverrideEntry Remove(string source) => new()
        {
            sourceAbility = Load<GameplayAbilitySO>($"{GriffinAbilityRoot}/{source}.asset"),
            operation = AbilitySetOverrideOperation.Remove,
        };

        /// <summary>보스 BT는 돌풍을 Signature 역할로 고른다. 그 역할의 공격이 정확히 하나여야 한다.</summary>
        private static GameplayAbilitySO FindSingleGust(AbilitySetSO set)
        {
            List<GameplayAbilitySO> signatures = EnumerateEffective(set, new HashSet<AbilitySetSO>())
                .Where(ability => ReadAttackInfo(ability) is { } info
                                  && (info.aiRoles & AbilityAIRole.Signature) != 0)
                .Distinct()
                .ToList();
            if (signatures.Count != 1)
                throw new InvalidOperationException(
                    $"보스 Set에서 Signature 역할 공격이 {signatures.Count}개입니다(돌풍 1개여야 함): "
                    + string.Join(", ", signatures.Select(a => a.abilityId)));
            return signatures[0];
        }

        private static IEnumerable<GameplayAbilitySO> EnumerateEffective(AbilitySetSO set, HashSet<AbilitySetSO> visited)
        {
            if (set == null || !visited.Add(set)) yield break;
            foreach (GameplayAbilitySO inherited in EnumerateEffective(set.baseSet, visited))
            {
                GameplayAbilitySO resolved = set.ResolveInheritedAbility(inherited);
                if (resolved != null) yield return resolved;
            }

            foreach (GameplayAbilitySO ability in set.additionalAbilities.Where(a => a != null))
                yield return ability;
        }

        private static AbilityAttackInfo ReadAttackInfo(GameplayAbilitySO ability) =>
            (ability?.variants?.FirstOrDefault()?.executionPayload as UPlayGroundMotionAbilityPayloadSO)?.attackInfo;

        private static string ReadMotionKey(GameplayAbilitySO ability)
        {
            var payload = (ScriptableObject)ability.variants[0].executionPayload;
            return new SerializedObject(payload).FindProperty("attackInfo.motionKey.value").stringValue;
        }

        // ── 모션 매핑 ──

        /// <summary>정예 그리핀 매핑을 매번 다시 복사해 돌풍 모션 교체를 따라가고 돌진 키만 더한다.</summary>
        private static ScriptableObject BuildMotionMap(MotionSetAsset rushMotion)
        {
            string sourcePath = $"{GriffinMotionRoot}/Griffin_MotionAsset.asset";
            string mapPath = $"{Root}/GriffinBoss_MotionAsset.asset";
            ScriptableObject map = CopyOrLoad<ScriptableObject>(sourcePath, mapPath);
            EditorUtility.CopySerialized(Load<ScriptableObject>(sourcePath), map);
            map.name = Path.GetFileNameWithoutExtension(mapPath);

            var serialized = new SerializedObject(map);
            SerializedProperty list = serialized.FindProperty("abilityMotions._serializedList");
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            SerializedProperty entry = list.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("Key.value").stringValue = RushMotionKey;
            entry.FindPropertyRelative("Value").objectReferenceValue = rushMotion;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(map);
            return map;
        }

        private static float ResolveMotionDuration(ScriptableObject map, string motionKey)
        {
            SerializedProperty list = new SerializedObject(map).FindProperty("abilityMotions._serializedList");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("Key.value").stringValue != motionKey) continue;
                if (entry.FindPropertyRelative("Value").objectReferenceValue is MotionSetAsset motion)
                    return motion.motionSet.TotalDuration;
            }

            throw new InvalidOperationException($"돌풍 모션 매핑을 찾지 못했습니다: {motionKey}");
        }

        /// <summary>BT의 착지 대기 시간은 돌풍 모션 길이에 따라 달라지므로 원본 JSON의 해당 값만 고쳐 쓴다.</summary>
        private static void WriteGustLandingCooldown(float seconds)
        {
            string path = Path.GetFullPath(BtJsonPath);
            string json = File.ReadAllText(path);
            var pattern = new Regex("(\"cooldownId\": \"Griffin\\.GustLanding\", \"cooldownDuration\": )[0-9.]+");
            if (!pattern.IsMatch(json))
                throw new InvalidOperationException("보스 BT에서 돌풍 착지 대기 항목을 찾지 못했습니다.");
            string value = seconds.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            File.WriteAllText(path, pattern.Replace(json, "${1}" + value));
        }

        // ── AI · 액터 ──

        private static EnemyBehaviorSO BuildBehavior()
        {
            EnemyBehaviorSO behavior = CopyOrLoad<EnemyBehaviorSO>(SourceBehavior, $"{Root}/BehaviorData_GriffinBoss.asset");
            // 할퀴기의 앞발이 닿는 한계가 2.4m다. 더 멀리서 멈추면 제자리에서 헛친다.
            behavior.optimalCombatDistance = 2.3f;
            behavior.enablePatrol = false;
            // UpdatePhase는 앞에서부터 처음 만족하는 구간을 고르므로 낮은 체력 구간을 먼저 둔다.
            behavior.phases = new[]
            {
                new BehaviorPhase { phaseName = "Desperation", hpThreshold = 0.35f },
                new BehaviorPhase { phaseName = "Gale", hpThreshold = 0.7f },
                new BehaviorPhase { phaseName = "Opening", hpThreshold = 1f },
            };

            AssetDatabase.ImportAsset(BtJsonPath);
            behavior.behaviorTree = MonsterBehaviorTreeJsonImporter.ImportFromMonsterBehaviorJson(
                Path.GetFullPath(BtJsonPath), BtAssetPath);
            EditorUtility.SetDirty(behavior);
            return behavior;
        }

        private static void BuildActor(AbilitySetSO abilitySet, ScriptableObject motionMap, EnemyBehaviorSO behavior)
        {
            var source = Load<ActorDefinitionSO>(SourceDefinition);
            ActorDefinitionSO definition = CopyOrLoad<ActorDefinitionSO>(SourceDefinition, $"{Root}/ActorDef_GriffinBoss.asset");

            var sourceObject = new SerializedObject(source);
            UnityEngine.Object sourceAttribute = sourceObject.FindProperty("attributeProfile").objectReferenceValue;
            UnityEngine.Object sourceProfile = sourceObject.FindProperty("monsterProfile").objectReferenceValue;
            UnityEngine.Object sourceGauge = sourceObject.FindProperty("breakGaugeData").objectReferenceValue;

            var attributes = CopyOrLoad<ScriptableObject>(
                AssetDatabase.GetAssetPath(sourceAttribute), $"{Root}/AttributeProfile_GriffinBoss.asset");
            var gauge = CopyOrLoad<ScriptableObject>(
                AssetDatabase.GetAssetPath(sourceGauge), $"{Root}/BreakGauge_GriffinBoss.asset");
            var profile = CopyOrLoad<ScriptableObject>(
                AssetDatabase.GetAssetPath(sourceProfile), $"{Root}/MonsterProfile_GriffinBoss.asset");
            Edit(profile, so =>
            {
                SetEnum(so.FindProperty("grade"), nameof(MonsterActorGrade.Boss));
                so.FindProperty("breakGaugeData").objectReferenceValue = gauge;
                so.FindProperty("abilitySet").objectReferenceValue = abilitySet;
                so.FindProperty("behaviorData").objectReferenceValue = behavior;
            });

            BuildGroundPrefab(source, definition, abilitySet, motionMap, behavior);

            Edit(definition, so =>
            {
                so.FindProperty("actorId").stringValue = ActorId;
                so.FindProperty("displayName").stringValue = "그리핀";
                SetEnum(so.FindProperty("grade"), nameof(MonsterActorGrade.Boss));
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                so.FindProperty("attributeProfile").objectReferenceValue = attributes;
                so.FindProperty("monsterProfile").objectReferenceValue = profile;
                so.FindProperty("breakGaugeData").objectReferenceValue = gauge;
                so.FindProperty("abilitySet").objectReferenceValue = abilitySet;
                so.FindProperty("behaviorData").objectReferenceValue = behavior;
            });

            var database = Load<ActorDatabase>("Assets/10.Datas/Actor/DataBase/ActorDatabase.asset");
            if (!database.Contains(ActorId))
            {
                database.AddDefinition(definition);
                EditorUtility.SetDirty(database);
            }
        }

        /// <summary>
        /// 정예 프리팹을 복제해 비행 AI를 지상 AI로 바꾼다. 비행 의사결정은 체력 구간·공격 역할 선택·지면 예고 갱신을 지원하지 않는다.
        /// </summary>
        private static void BuildGroundPrefab(
            ActorDefinitionSO source, ActorDefinitionSO definition, AbilitySetSO abilitySet,
            ScriptableObject motionMap, EnemyBehaviorSO behavior)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null
                && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(
                    new SerializedObject(source).FindProperty("prefab").objectReferenceValue), PrefabPath))
                throw new InvalidOperationException("보스 프리팹 복제에 실패했습니다.");

            var replacements = new Dictionary<string, UnityEngine.Object>
            {
                [SourceDefinition] = definition,
                [$"{GriffinMotionRoot}/Griffin_MotionAsset.asset"] = motionMap,
                [$"{GriffinAbilityRoot}/AbilitySet_griffin_Elite.asset"] = abilitySet,
                [$"{GriffinAbilityRoot}/AbilitySet_griffin.asset"] = abilitySet,
                [SourceBehavior] = behavior,
            };

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (EnemyFlyingAIController flying in root.GetComponentsInChildren<EnemyFlyingAIController>(true))
                    UnityEngine.Object.DestroyImmediate(flying, true);

                if (!root.TryGetComponent(out EnemyAIController ground))
                    ground = root.AddComponent<EnemyAIController>();
                Edit(ground, so => so.FindProperty("_behaviorData").objectReferenceValue = behavior);

                foreach (Component component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null) continue;
                    var serialized = new SerializedObject(component);
                    SerializedProperty property = serialized.GetIterator();
                    bool changed = false;
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference
                            || property.objectReferenceValue == null) continue;
                        string path = AssetDatabase.GetAssetPath(property.objectReferenceValue);
                        if (!replacements.TryGetValue(path, out UnityEngine.Object replacement)) continue;
                        property.objectReferenceValue = replacement;
                        changed = true;
                    }

                    if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ── 공용 등록 ──

        private static void EnsureTag(string tagName, string description)
        {
            var registry = Load<GameplayTagRegistrySO>(TagRegistryPath);
            if (registry.IsRegistered(tagName)) return;

            Edit(registry, so =>
            {
                SerializedProperty tags = so.FindProperty("tags");
                int index = tags.arraySize;
                tags.InsertArrayElementAtIndex(index);
                SerializedProperty entry = tags.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("tagName").stringValue = tagName;
                entry.FindPropertyRelative("description").stringValue = description;
            });
            registry.RebuildLookup();
        }

        /// <summary>기존 FX 항목이 속한 목록에 같은 형식으로 한 항목만 추가·갱신한다.</summary>
        private static void RegisterFX(string key, GameObject prefab, string description)
        {
            var database = Load<ScriptableObject>(FXDatabasePath);
            var serialized = new SerializedObject(database);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.name != "key" || property.propertyType != SerializedPropertyType.String) continue;

                string elementPath = property.propertyPath.Substring(0, property.propertyPath.Length - ".key".Length);
                int arrayMarker = elementPath.LastIndexOf(".Array.data[", StringComparison.Ordinal);
                if (arrayMarker < 0) continue;
                SerializedProperty list = serialized.FindProperty(elementPath.Substring(0, arrayMarker));

                int index = -1;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue == key) index = i;
                if (index < 0)
                {
                    index = list.arraySize;
                    list.InsertArrayElementAtIndex(index);
                }

                SerializedProperty entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("key").stringValue = key;
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                entry.FindPropertyRelative("description").stringValue = description;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(database);
                return;
            }

            throw new InvalidOperationException("FX DB에서 항목 목록을 찾지 못했습니다.");
        }

        // ── 공통 ──

        private static void SetEnum(SerializedProperty property, string name)
        {
            int index = Array.IndexOf(property.enumNames, name);
            if (index < 0) throw new InvalidOperationException($"enum 값을 찾지 못했습니다: {name}");
            property.enumValueIndex = index;
        }

        private static void Edit(UnityEngine.Object target, Action<SerializedObject> change)
        {
            var serialized = new SerializedObject(target);
            change(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException($"에셋을 찾지 못했습니다: {path}");
        }

        private static T CopyOrLoad<T>(string source, string destination) where T : UnityEngine.Object
        {
            if (AssetDatabase.LoadAssetAtPath<T>(destination) == null
                && !AssetDatabase.CopyAsset(source, destination))
                throw new InvalidOperationException($"에셋 복제에 실패했습니다: {source} → {destination}");
            return Load<T>(destination);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
