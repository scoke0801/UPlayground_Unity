using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.AI.BehaviorTree.Editor;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.EditorTools;
using Motion = UPlayGround.Animation.Motion;

namespace UPlayGround.Tool.Editor.Combat
{
    /// <summary>
    /// 3페이즈 보스 "만개한 드라이어드"의 데이터를 드라이어드 에셋을 복제해 만든다.
    /// 다시 실행하면 보스 전용 에셋만 같은 값으로 덮어쓰며, 원본 드라이어드 에셋은 수정하지 않는다.
    /// 설계: Assets/docs/design/combat/monster/DRYAD_BOSS_DESIGN.md
    /// </summary>
    public static class DryadBossAuthoring
    {
        private const string Root = "Assets/10.Datas/Actor/Boss/Dryad";
        private const string AbilityRoot = "Assets/10.Datas/Ability/Actor/Boss/Dryad";
        private const string PrefabPath = "Assets/03.Prefabs/Actor/Monster/MonsterActor_BossDryad.prefab";
        private const string BtJsonPath = "Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_Dryad.json";
        private const string BtAssetPath = "Assets/10.Datas/AI/BehaviorTree/Generated/BT_Boss_Dryad.asset";

        private const string SourceDefinition = "Assets/10.Datas/Actor/DataBase/Dryad.asset";
        private const string SourceBehavior = "Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_dryad.asset";
        private const string SourceAbilityRoot = "Assets/10.Datas/Ability/Actor/dryad";
        private const string SourceMotionRoot = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Dryad";
        private const string ActorId = "Boss_Dryad";

        private const float MaxHealth = 6000f;
        private const float MaxPoise = 300f;
        private const float BreakGauge = 300f;

        private const float ZoneRadius = 2.5f;
        private const float BlastRadius = 6f;
        // 원본 범위 공격 클립에서 타격 자세가 나오는 시각.
        private const float ClipImpactTime = 2.5f;
        // 연속 폭발의 후속 타격은 이 구간만 다시 재생한다. 앞 장판이 터진 뒤에 다음 장판이 뜨도록 1초 간격을 둔다.
        private const float ChainRepeatStart = 1.5f;
        private const float BlastWindupClipEnd = 2f;
        private const float BlastWindupSpeed = 0.7f;

        [UPlaygroundTool("Combat.AuthorDryadBoss")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play Mode에서는 보스 데이터를 저작하지 않습니다.");

            EnsureFolder(Root);
            EnsureFolder(AbilityRoot);

            MotionSetAsset chain = BuildChainMotion();
            MotionSetAsset blast = BuildBlastMotion();
            AbilitySetSO abilitySet = BuildAbilitySet(BuildAbilities());
            ScriptableObject motionMap = BuildMotionMap(chain, blast);
            EnemyBehaviorSO behavior = BuildBehavior();
            BuildActor(abilitySet, motionMap, behavior);

            AssetDatabase.SaveAssets();
            Debug.Log("[DryadBossAuthoring] 만개한 드라이어드 데이터 저작을 마쳤습니다.");
        }

        // ── 모션 ──

        /// <summary>플레이어 발밑에 장판을 세 번 차례로 터뜨린다.</summary>
        private static MotionSetAsset BuildChainMotion()
        {
            MotionSetAsset asset = CopyOrLoad<MotionSetAsset>(
                $"{SourceMotionRoot}/Dryad_skill_AOE.asset", $"{Root}/BossDryad_FloralChain.asset");
            AnimationClip clip = LoadSourceAoe().motionSet.motions[0].motionClip;
            float repeat = ClipImpactTime - ChainRepeatStart;

            ResetMotions(asset.motionSet,
                CreateMotion("Bloom_1", clip, 0f, ClipImpactTime, 1f),
                CreateMotion("Bloom_2", clip, ChainRepeatStart, ClipImpactTime, 1f),
                CreateMotion("Bloom_3", clip, ChainRepeatStart, ClipImpactTime, 1f),
                CreateMotion("Recover", clip, ClipImpactTime, -1f, 1f));

            float first = ClipImpactTime;
            float second = first + repeat;
            float third = second + repeat;
            AddZone(asset.motionSet, 0, 1.15f, first, ZoneRadius);
            AddZone(asset.motionSet, 1, first + 0.05f, second, ZoneRadius);
            AddZone(asset.motionSet, 2, second + 0.05f, third, ZoneRadius);
            AddWindup(asset.motionSet, 1.15f, third);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>시전 동작을 늘려 보스 중심 대폭발의 이탈 시간을 만든다.</summary>
        private static MotionSetAsset BuildBlastMotion()
        {
            MotionSetAsset asset = CopyOrLoad<MotionSetAsset>(
                $"{SourceMotionRoot}/Dryad_skill_AOE.asset", $"{Root}/BossDryad_FullBloom.asset");
            AnimationClip clip = LoadSourceAoe().motionSet.motions[0].motionClip;

            ResetMotions(asset.motionSet,
                CreateMotion("Gather", clip, 0f, BlastWindupClipEnd, BlastWindupSpeed),
                CreateMotion("Burst", clip, BlastWindupClipEnd, -1f, 1f));

            float impact = BlastWindupClipEnd / BlastWindupSpeed + (ClipImpactTime - BlastWindupClipEnd);
            AddZone(asset.motionSet, 0, 0.4f, impact, BlastRadius);
            AddWindup(asset.motionSet, 0.4f, impact);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static MotionSetAsset LoadSourceAoe()
            => Load<MotionSetAsset>($"{SourceMotionRoot}/Dryad_skill_AOE.asset");

        private static Motion CreateMotion(
            string name, AnimationClip clip, float clipStart, float clipEnd, float speed)
            => new()
            {
                id = Guid.NewGuid().ToString("N"),
                motionName = name,
                motionClip = clip,
                clipStartTime = clipStart,
                clipEndTime = clipEnd,
                playbackSpeed = speed,
            };

        private static void ResetMotions(UPlayGround.Animation.MotionSet motionSet, params Motion[] motions)
        {
            motionSet.motions = motions.ToList();
            motionSet.globalEvents = new List<MotionEventBase>();
        }

        /// <summary>장판 예고와 같은 위치·반경의 범위 판정을 한 쌍으로 추가한다.</summary>
        private static void AddZone(
            UPlayGround.Animation.MotionSet motionSet, int hitPhase, float warnTime, float impactTime, float radius)
        {
            motionSet.globalEvents.Add(new TelegraphEvent
            {
                startTime = warnTime,
                endTime = impactTime,
                hitPhaseIndex = hitPhase,
                lockPositionOnStart = true,
            });

            BeginCollisionEvent template = LoadSourceAoe()
                .motionSet.globalEvents.OfType<BeginCollisionEvent>().First();
            var shape = JsonUtility.FromJson<ExplicitCollisionShapeData>(
                JsonUtility.ToJson(template.explicitShape));
            shape.radius = radius;

            motionSet.globalEvents.Add(new BeginCollisionEvent
            {
                startTime = impactTime,
                endTime = impactTime + 0.08f,
                hitPhaseIndex = hitPhase,
                suppressWeaponAim = true,
                collisionSource = template.collisionSource,
                explicitShape = shape,
            });
        }

        private static void AddWindup(UPlayGround.Animation.MotionSet motionSet, float start, float end)
        {
            BodyWindupEvent template = LoadSourceAoe()
                .motionSet.globalEvents.OfType<BodyWindupEvent>().First();
            motionSet.globalEvents.Add(new BodyWindupEvent
            {
                startTime = start,
                endTime = end,
                sequencePrefab = template.sequencePrefab,
                bodyOverlay = template.bodyOverlay,
                auraOverlay = template.auraOverlay,
            });
        }

        // ── Ability ──

        private sealed class AbilitySpec
        {
            public string Source;
            public string Name;
            public string DisplayName;
            public AbilityAttackCategory Category;
            public AbilityAIRole Role;
            public float Cooldown;
            public float MinDistance;
            public float MaxDistance;
            public int PhaseCount = 1;
            public float Damage;
            public AttackReactionType Reaction;
            public float Radius;
            public Action<AbilityAttackInfo> Configure;
        }

        private static List<GameplayAbilitySO> BuildAbilities()
        {
            var specs = new[]
            {
                new AbilitySpec
                {
                    Source = "GA_dryad_01_Attack_1", Name = "SweepLeft", DisplayName = "덩굴 휘두르기",
                    Category = AbilityAttackCategory.Basic, Role = AbilityAIRole.Opener,
                    Cooldown = 2f, MaxDistance = 3f, Damage = 40f, Reaction = AttackReactionType.Hit,
                },
                new AbilitySpec
                {
                    Source = "GA_dryad_02_Attack_2", Name = "SlamRight", DisplayName = "덩굴 내려치기",
                    Category = AbilityAttackCategory.Heavy, Role = AbilityAIRole.Punish,
                    Cooldown = 4f, MaxDistance = 3f, Damage = 55f, Reaction = AttackReactionType.Knockdown,
                },
                new AbilitySpec
                {
                    Source = "GA_dryad_03_Attack_3", Name = "Beam", DisplayName = "꽃술 광선",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.Finisher,
                    Cooldown = 7f, MinDistance = 2.5f, MaxDistance = 6.5f,
                    Damage = 50f, Reaction = AttackReactionType.KnockBack,
                },
                new AbilitySpec
                {
                    Source = "GA_dryad_05_TargetAOE", Name = "FloralBurst", DisplayName = "꽃밭 폭발",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.Signature,
                    Cooldown = 9f, MaxDistance = 12f, Damage = 45f, Reaction = AttackReactionType.KnockBack,
                },
                new AbilitySpec
                {
                    Source = "GA_dryad_05_TargetAOE", Name = "FloralChain", DisplayName = "연속 개화",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.GapCloser,
                    Cooldown = 16f, MaxDistance = 12f, PhaseCount = 3,
                    Damage = 35f, Reaction = AttackReactionType.KnockBack,
                },
                new AbilitySpec
                {
                    Source = "GA_dryad_05_TargetAOE", Name = "FullBloom", DisplayName = "만개",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.Counter,
                    Cooldown = 22f, MaxDistance = 6f, Damage = 65f,
                    Reaction = AttackReactionType.Knockdown, Radius = BlastRadius,
                    Configure = info =>
                    {
                        info.telegraphAnchorType = TelegraphAnchorType.CasterOffset;
                        info.defenseType = AttackDefenseType.Unblockable;
                    },
                },
            };

            return specs.Select(BuildAbility).ToList();
        }

        private static GameplayAbilitySO BuildAbility(AbilitySpec spec)
        {
            string sourcePath = $"{SourceAbilityRoot}/{spec.Source}.asset";
            GameplayAbilitySO ability = CopyOrLoad<GameplayAbilitySO>(
                sourcePath, $"{AbilityRoot}/GA_BossDryad_{spec.Name}.asset");
            GameplayAbilitySO source = Load<GameplayAbilitySO>(sourcePath);

            ability.name = $"GA_BossDryad_{spec.Name}";
            ability.abilityId = $"Boss.Dryad.{spec.Name}";
            ability.presentation.displayName = spec.DisplayName;
            ability.presentation.description = $"만개한 드라이어드 전용 Ability: {spec.DisplayName}";
            ability.cooldown.durationSeconds = spec.Cooldown;
            ability.activation.minDistance = spec.MinDistance;
            ability.activation.maxDistance = spec.MaxDistance;
            ability.balance.expectedDamage = spec.Damage * spec.PhaseCount;

            // 재실행해도 누적되지 않도록 실행 데이터는 매번 원본에서 다시 복사한다.
            var payload = (ScriptableObject)ability.variants[0].executionPayload;
            EditorUtility.CopySerialized((ScriptableObject)source.variants[0].executionPayload, payload);
            payload.name = $"Payload_BossDryad_{spec.Name}";

            AbilityAttackInfo info =
                ((UPlayGround.Ability.UPlayGround.UPlayGroundMotionAbilityPayloadSO)payload).attackInfo;
            HitPhaseData template = info.baseInfo.hitPhases[0];
            info.baseInfo.hitPhases = Enumerable.Range(0, spec.PhaseCount).Select(_ =>
            {
                var phase = JsonUtility.FromJson<HitPhaseData>(JsonUtility.ToJson(template));
                phase.damage = spec.Damage;
                phase.reactionType = spec.Reaction;
                if (spec.Radius > 0f) phase.targetingRange = spec.Radius;
                return phase;
            }).ToList();
            info.attackCategory = spec.Category;
            info.aiRoles = spec.Role;
            info.aiSelectable = true;
            info.isMotionContentPending = false;
            spec.Configure?.Invoke(info);

            var serialized = new SerializedObject(payload);
            serialized.FindProperty("attackInfo.motionKey.value").stringValue = "Dryad." + spec.Name;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(payload);
            EditorUtility.SetDirty(ability);
            return ability;
        }

        private static AbilitySetSO BuildAbilitySet(List<GameplayAbilitySO> bossAbilities)
        {
            var source = Load<ActorDefinitionSO>(SourceDefinition);
            UnityEngine.Object sourceSet =
                new SerializedObject(source).FindProperty("abilitySet").objectReferenceValue;
            AbilitySetSO set = CopyOrLoad<AbilitySetSO>(
                AssetDatabase.GetAssetPath(sourceSet), $"{AbilityRoot}/AbilitySet_BossDryad.asset");

            // 공용 트리거·피격 Ability는 공유하고 드라이어드 공격만 보스 전용으로 교체한다.
            SerializedProperty sourceList = new SerializedObject(sourceSet).FindProperty("additionalAbilities");
            var shared = new List<UnityEngine.Object>();
            for (int i = 0; i < sourceList.arraySize; i++)
            {
                UnityEngine.Object value = sourceList.GetArrayElementAtIndex(i).objectReferenceValue;
                if (value != null && !value.name.StartsWith("GA_dryad_", StringComparison.Ordinal))
                    shared.Add(value);
            }

            List<UnityEngine.Object> all = bossAbilities.Cast<UnityEngine.Object>().Concat(shared).ToList();
            Edit(set, so =>
            {
                SerializedProperty list = so.FindProperty("additionalAbilities");
                list.arraySize = all.Count;
                for (int i = 0; i < all.Count; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            });
            return set;
        }

        private static ScriptableObject BuildMotionMap(MotionSetAsset chain, MotionSetAsset blast)
        {
            ScriptableObject map = CopyOrLoad<ScriptableObject>(
                $"{SourceMotionRoot}/Dryad_MotionSet.asset", $"{Root}/BossDryad_MotionSet.asset");
            var entries = new (string key, UnityEngine.Object motion)[]
            {
                ("Dryad.SweepLeft", LoadMotion("Dryad_Sweep_Left")),
                ("Dryad.SlamRight", LoadMotion("Dryad_Sweep_Right")),
                ("Dryad.Beam", LoadMotion("Dryad_skill_beamcannon")),
                ("Dryad.FloralBurst", LoadMotion("Dryad_skill_AOE")),
                ("Dryad.FloralChain", chain),
                ("Dryad.FullBloom", blast),
            };

            Edit(map, so =>
            {
                SerializedProperty list = so.FindProperty("abilityMotions._serializedList");
                list.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    SerializedProperty element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("Key.value").stringValue = entries[i].key;
                    element.FindPropertyRelative("Value").objectReferenceValue = entries[i].motion;
                }
            });
            return map;
        }

        private static MotionSetAsset LoadMotion(string name)
            => Load<MotionSetAsset>($"{SourceMotionRoot}/{name}.asset");

        // ── 행동·액터 ──

        private static EnemyBehaviorSO BuildBehavior()
        {
            EnemyBehaviorSO behavior = CopyOrLoad<EnemyBehaviorSO>(
                SourceBehavior, $"{Root}/BehaviorData_BossDryad.asset");
            behavior.optimalCombatDistance = 2.6f;
            behavior.actionDelayMin = 0.7f;
            behavior.actionDelayMax = 1.3f;
            behavior.enablePatrol = false;
            // UpdatePhase는 앞에서부터 처음 만족하는 구간을 고르므로 낮은 체력 구간을 먼저 둔다.
            behavior.phases = new[]
            {
                new BehaviorPhase { phaseName = "FullBloom", hpThreshold = 0.35f, chaseSpeedMultiplier = 1.4f },
                new BehaviorPhase { phaseName = "Bloom", hpThreshold = 0.7f, chaseSpeedMultiplier = 1.3f },
                new BehaviorPhase { phaseName = "Opening", hpThreshold = 1f },
            };

            behavior.behaviorTree = MonsterBehaviorTreeJsonImporter.ImportFromMonsterBehaviorJson(
                Path.GetFullPath(BtJsonPath), BtAssetPath);
            EditorUtility.SetDirty(behavior);
            return behavior;
        }

        private static void BuildActor(AbilitySetSO abilitySet, ScriptableObject motionMap, EnemyBehaviorSO behavior)
        {
            var source = new SerializedObject(Load<ActorDefinitionSO>(SourceDefinition));
            string PathOf(string field)
                => AssetDatabase.GetAssetPath(source.FindProperty(field).objectReferenceValue);

            ActorDefinitionSO definition = CopyOrLoad<ActorDefinitionSO>(
                SourceDefinition, $"{Root}/ActorDef_BossDryad.asset");

            var attributes = CopyOrLoad<ScriptableObject>(
                PathOf("attributeProfile"), $"{Root}/AttributeProfile_BossDryad.asset");
            SetAttribute(attributes, "Vital.MaxHealth", MaxHealth);
            SetAttribute(attributes, "Vital.MaxPoise", MaxPoise);

            var gauge = CopyOrLoad<ScriptableObject>(
                PathOf("breakGaugeData"), $"{Root}/BreakGauge_BossDryad.asset");
            Edit(gauge, so =>
            {
                so.FindProperty("allowRepeatBreak").boolValue = true;
                so.FindProperty("maxGauge").floatValue = BreakGauge;
                so.FindProperty("repeatBreakCooldown").floatValue = 8f;
                so.FindProperty("exposedDuration").floatValue = 4f;
                so.FindProperty("damageTakenMultiplierWhileExposed").floatValue = 1.3f;
            });

            var profile = CopyOrLoad<ScriptableObject>(
                PathOf("monsterProfile"), $"{Root}/MonsterProfile_BossDryad.asset");
            Edit(profile, so =>
            {
                SetEnum(so.FindProperty("grade"), nameof(MonsterActorGrade.Boss));
                so.FindProperty("breakGaugeData").objectReferenceValue = gauge;
                so.FindProperty("abilitySet").objectReferenceValue = abilitySet;
                so.FindProperty("behaviorData").objectReferenceValue = behavior;
                so.FindProperty("expReward").intValue = 600;
            });

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null
                && !AssetDatabase.CopyAsset(PathOf("prefab"), PrefabPath))
                throw new InvalidOperationException("보스 프리팹 복제에 실패했습니다.");

            ReplacePrefabReferences(new Dictionary<string, UnityEngine.Object>
            {
                [SourceDefinition] = definition,
                [$"{SourceMotionRoot}/Dryad_MotionSet.asset"] = motionMap,
                [PathOf("abilitySet")] = abilitySet,
                [SourceBehavior] = behavior,
            });

            Edit(definition, so =>
            {
                so.FindProperty("actorId").stringValue = ActorId;
                so.FindProperty("displayName").stringValue = "만개한 드라이어드";
                SetEnum(so.FindProperty("grade"), nameof(MonsterActorGrade.Boss));
                so.FindProperty("prefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                so.FindProperty("attributeProfile").objectReferenceValue = attributes;
                so.FindProperty("monsterProfile").objectReferenceValue = profile;
                so.FindProperty("breakGaugeData").objectReferenceValue = gauge;
                so.FindProperty("abilitySet").objectReferenceValue = abilitySet;
                so.FindProperty("behaviorData").objectReferenceValue = behavior;
                so.FindProperty("expReward").intValue = 600;
            });

            var database = Load<ActorDatabase>("Assets/10.Datas/Actor/DataBase/ActorDatabase.asset");
            if (!database.Contains(ActorId))
            {
                database.AddDefinition(definition);
                EditorUtility.SetDirty(database);
            }
        }

        private static void ReplacePrefabReferences(Dictionary<string, UnityEngine.Object> replacements)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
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

        // ── 공통 ──

        private static void SetAttribute(ScriptableObject profile, string attributeId, float value)
        {
            bool found = false;
            Edit(profile, so =>
            {
                SerializedProperty entries = so.FindProperty("_entries");
                for (int i = 0; i < entries.arraySize; i++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                    if (entry.FindPropertyRelative("_attributeId").stringValue != attributeId) continue;
                    entry.FindPropertyRelative("_baseValue").floatValue = value;
                    found = true;
                }
            });
            if (!found) throw new InvalidOperationException($"속성을 찾지 못했습니다: {attributeId}");
        }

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
