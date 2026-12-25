using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Animancer;
using KinematicCharacterController;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Ability.UPlayGround;
using UPlayGround.AI.BehaviorTree;
using UPlayGround.AI.BehaviorTree.Editor;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.EditorTools;
using UPlayGround.Gameplay.Tag;
using UPlayGround.MovementController;

namespace UPlayGround.Tool.Editor.Combat
{
    /// <summary>Blender에서 제작한 미믹 모델에 전투 데이터와 부착형 판정을 연결한다.</summary>
    public static class MimicAuthoring
    {
        private const string ActorId = "Mimic";
        private const string DataRoot = "Assets/10.Datas/Actor/Enemy/Mimic";
        private const string DatabasePath = "Assets/10.Datas/Actor/DataBase/ActorDatabase.asset";
        private const string DefinitionPath = "Assets/10.Datas/Actor/DataBase/Mimic.asset";
        private const string ModelPath = "Assets/08.Models/Characters/Runtime/Monster/Mimic/Mimic.fbx";
        private const string PrefabPath = "Assets/03.Prefabs/Actor/Monster/Monster_Mimic.prefab";
        private const string SourceDefinitionPath = "Assets/10.Datas/Actor/DataBase/SpiderMinion_1.asset";
        private const string SourceAbilityRoot = "Assets/10.Datas/Ability/Actor/Spider_Minion/";
        private const string RulesPath = "Assets/10.Datas/AI/BehaviorTree/SourceJson/EnemyBehavior_Mimic.json";
        private const string TreePath = "Assets/10.Datas/AI/BehaviorTree/Generated/BT_EnemyBehavior_Mimic.asset";
        private const float ClipFrameRate = 30f;

        private static readonly (
            string Id, string DisplayName, string Description, AbilityAttackCategory Category,
            int StartFrame, int EndFrame, int ImpactFrame,
            float MinRange, float MaxRange, float Cooldown, float Damage, float PoiseDamage,
            float HitStop, AttackReactionType Reaction)[] Attacks =
        {
            ("Bite", "깨물기", "뚜껑을 크게 벌렸다가 내리닫는다.", AbilityAttackCategory.Basic,
                12, 15, 13, 0f, 1.18f, 2.1f, 12f, 30f, 0.045f, AttackReactionType.Hit),
            ("TongueLash", "혀 채찍", "혀를 길게 뻗어 앞을 후려친다.", AbilityAttackCategory.Skill,
                16, 20, 18, 0.95f, 2.38f, 3.2f, 10f, 24f, 0.035f, AttackReactionType.Hit),
            ("BodySlam", "몸통박치기", "몸을 낮췄다가 상자째 뛰어든다.", AbilityAttackCategory.Heavy,
                20, 25, 23, 1.25f, 2.22f, 5.1f, 18f, 45f, 0.065f, AttackReactionType.Heavy),
        };

        /// <summary>업무용 생성기를 실행하고 연결 검사 요약을 돌려준다.</summary>
        [UPlaygroundTool("Combat.AuthorMimic")]
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("편집 모드에서 실행해야 합니다.");

            var database = Require<ActorDatabase>(DatabasePath);
            EnsureOutputsAreNew(database);
            var model = Require<GameObject>(ModelPath);
            var sourceDefinition = Require<ActorDefinitionSO>(SourceDefinitionPath);
            var sourceSet = Require<AbilitySetSO>(SourceAbilityRoot + "AbilitySet_Spider_Minion.asset");
            var sourceAttack = Require<GameplayAbilitySO>(SourceAbilityRoot + "GA_Spider_Minion_01_Attack_1.asset");
            var sourcePayload = sourceAttack.variants.Single().executionPayload as UPlayGroundMotionAbilityPayloadSO;
            var reactionPolicy = Resources.Load<CombatReactionPolicySO>(CombatPolicyResolver.DefaultPolicyResourceKey);
            if (sourceDefinition.attributeProfile == null || sourceDefinition.poiseData == null
                || sourceAttack.taskGraph == null || sourcePayload?.attackInfo?.baseInfo?.hitPhases?.Count != 1
                || reactionPolicy == null || reactionPolicy.GetRule(MonsterActorGrade.Normal) == null)
                throw new InvalidOperationException("소형 적의 스탯·공격과 기본 피격 정책을 확인하세요.");

            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(clip => clip.name.StartsWith("Mimic_", StringComparison.Ordinal))
                .ToDictionary(clip => clip.name.Substring("Mimic_".Length), StringComparer.Ordinal);
            foreach (string name in new[] { "Disguise", "Reveal", "CombatIdle", "Hop" }.Concat(Attacks.Select(a => a.Id)))
                if (!clips.TryGetValue(name, out var clip) || !Mathf.Approximately(clip.frameRate, ClipFrameRate))
                    throw new InvalidOperationException($"30fps 미믹 모션을 찾을 수 없습니다. {name}");

            var modelAnimator = model.GetComponent<Animator>();
            if (modelAnimator == null || modelAnimator.avatar == null || !modelAnimator.avatar.isValid || modelAnimator.avatar.isHuman)
                throw new InvalidOperationException("유효한 Generic Avatar가 필요합니다.");
            foreach (string name in new[] { "MimicRoot", "Body", "Tongue01", "Tongue02", "Tongue03", "Tongue04", "Tongue05", "Tongue06", "Tongue07" })
                FindBone(model, name);
            foreach (var attack in Attacks)
                if (attack.EndFrame / ClipFrameRate > clips[attack.Id].length)
                    throw new InvalidOperationException($"판정 구간이 클립 밖입니다. {attack.Id}");

            var absoluteRules = Path.GetFullPath(RulesPath);
            MonsterBehaviorTreeJsonImporter.PreflightJsonInputs(new[] { absoluteRules });
            var preview = EditorSceneManager.NewPreviewScene();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("미믹 전투 에셋 생성");
            var created = new List<string>();
            try
            {
                created.Add(TreePath);
                var tree = MonsterBehaviorTreeJsonImporter.ImportFromMonsterBehaviorJson(absoluteRules, TreePath);
                created.Add(DataRoot);
                if (string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/10.Datas/Actor/Enemy", ActorId)))
                    throw new InvalidOperationException($"데이터 폴더를 만들 수 없습니다. {DataRoot}");

                var root = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
                root.name = "Monster_Mimic";
                var centers = ConfigureHitboxes(root, clips);
                var set = CreateAbilitySet(sourceSet, sourceAttack, sourcePayload, centers);
                var motionMap = CreateMotionMap(clips, set);
                var behavior = CreateBehavior(tree, clips);

                var profile = ScriptableObject.CreateInstance<MonsterActorProfileSO>();
                profile.abilitySet = set;
                profile.behaviorData = behavior;
                profile.combatReactionPolicy = reactionPolicy;
                profile.level = sourceDefinition.EffectiveLevel;
                SaveNew(profile, DataRoot + "/Mimic_Profile.asset");

                var definition = ScriptableObject.CreateInstance<ActorDefinitionSO>();
                definition.actorId = ActorId;
                definition.displayName = "미믹";
                definition.description = "보물상자로 몸을 숨기고 지나가는 모험가를 노린다.";
                definition.actorType = ActorType.Monster | ActorType.Combat;
                definition.attributeProfile = sourceDefinition.attributeProfile;
                definition.poiseData = sourceDefinition.poiseData;
                definition.targetLayerMask = LayerMask.GetMask("Player");
                definition.monsterProfile = profile;
                created.Add(DefinitionPath);
                SaveNew(definition, DefinitionPath);

                ConfigureActor(root, definition, behavior, set, motionMap);
                created.Add(PrefabPath);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
                if (!saved || prefab == null)
                    throw new InvalidOperationException($"프리팹 저장에 실패했습니다. {PrefabPath}");

                definition.prefab = prefab;
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssetIfDirty(definition);
                ValidateBindings(prefab, definition, motionMap);

                Undo.RegisterCompleteObjectUndo(database, "미믹 등록");
                database.AddDefinition(definition);
                AssetDatabase.SaveAssetIfDirty(database);
                Undo.CollapseUndoOperations(undoGroup);
                string summary = $"미믹 생성 완료. {clips.Count}개 클립, {Attacks.Length}종 공격, " +
                                 $"{prefab.GetComponentsInChildren<CombatHitbox>(true).Length}개 판정. {PrefabPath}";
                Debug.Log(summary, prefab);
                return summary;
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                database.InvalidateLookup();
                AssetDatabase.SaveAssetIfDirty(database);
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    string path = created[i];
                    if ((File.Exists(path) || Directory.Exists(path)) && !AssetDatabase.DeleteAsset(path))
                        Debug.LogError($"미믹 생성 롤백에서 지우지 못한 경로입니다. {path}");
                }
                throw;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void EnsureOutputsAreNew(ActorDatabase database)
        {
            if (database.All.Any(definition => definition != null && definition.actorId == ActorId))
                throw new InvalidOperationException("미믹이 ActorDatabase에 이미 등록되어 있습니다.");
            foreach (string path in new[] { DataRoot, DefinitionPath, TreePath, PrefabPath })
                if (File.Exists(path) || File.Exists(path + ".meta") || Directory.Exists(path))
                    throw new InvalidOperationException($"기존 산출물을 덮어쓸 수 없습니다. {path}");
            foreach (string layer in new[] { "Enemy", "Player", "Ground", "InteractableObject", "HitBox" })
                if (LayerMask.NameToLayer(layer) == -1)
                    throw new InvalidOperationException($"프로젝트 레이어를 찾을 수 없습니다. {layer}");
        }

        private static AbilitySetSO CreateAbilitySet(AbilitySetSO sourceSet, GameplayAbilitySO sourceAttack,
            UPlayGroundMotionAbilityPayloadSO sourcePayload, IReadOnlyDictionary<string, Vector3> centers)
        {
            var set = ScriptableObject.CreateInstance<AbilitySetSO>();
            set.tagTriggerMigrationVersion = sourceSet.tagTriggerMigrationVersion;
            set.additionalAbilities.AddRange(sourceSet.EnumerateAll().Where(ability => ability != sourceAttack
                && ability.triggers.Count > 0));

            foreach (var attack in Attacks)
            {
                string key = "Mimic." + attack.Id;
                var payload = UnityEngine.Object.Instantiate(sourcePayload);
                payload.attackInfo.motionKey = new MotionKey(key);
                payload.attackInfo.isMotionContentPending = false;
                payload.attackInfo.aiSelectable = true;
                payload.attackInfo.attackCategory = attack.Category;
                var phase = payload.attackInfo.baseInfo.hitPhases[0];
                phase.damage = attack.Damage;
                phase.poiseDamage = attack.PoiseDamage;
                phase.reactionType = attack.Reaction;
                phase.hitboxGroupId = attack.Id;
                phase.impactOffset = centers[attack.Id];
                phase.targetingRange = attack.MaxRange;
                phase.reactionProfile.useAutoReaction = true;
                phase.reactionProfile.autoData.impactTime = attack.ImpactFrame / ClipFrameRate;
                phase.reactionProfile.autoData.hitStopDuration = attack.HitStop;
                phase.reactionProfile.autoData.hitStopScale = 0.15f;
                SaveNew(payload, $"{DataRoot}/Payload_Mimic_{attack.Id}.asset");

                var ability = UnityEngine.Object.Instantiate(sourceAttack);
                ability.abilityId = "Monster." + key;
                ability.presentation.displayName = attack.DisplayName;
                ability.presentation.description = attack.Description;
                ability.activation.minDistance = attack.MinRange;
                ability.activation.maxDistance = attack.MaxRange;
                ability.cooldown.durationSeconds = attack.Cooldown;
                ability.balance.expectedDamage = attack.Damage;
                ability.variants[0].executionPayload = payload;
                SaveNew(ability, $"{DataRoot}/GA_Mimic_{attack.Id}.asset");
                set.additionalAbilities.Add(ability);
            }

            return SaveNew(set, DataRoot + "/AbilitySet_Mimic.asset");
        }

        private static ActorAnimationMotionSet CreateMotionMap(IReadOnlyDictionary<string, AnimationClip> clips, AbilitySetSO set)
        {
            var map = ScriptableObject.CreateInstance<ActorAnimationMotionSet>();
            map.attackAbilitySet = set;
            map.motionSlots = new();
            var disguise = CreateMotion(clips["Disguise"], true);
            var hop = CreateMotion(clips["Hop"], true);
            map.motionSlots.Add(GameplayTagRegistry.GetRequired("Motion.Locomotion.Idle"), disguise);
            foreach (string name in new[] { "Walk", "Run", "Sprint" })
                map.motionSlots.Add(GameplayTagRegistry.GetRequired("Motion.Locomotion." + name), hop);

            foreach (var attack in Attacks)
            {
                var motion = CreateMotion(clips[attack.Id], false, new BeginCollisionEvent
                {
                    startTime = attack.StartFrame / ClipFrameRate,
                    endTime = attack.EndFrame / ClipFrameRate,
                    hitPhaseIndex = 0,
                    hitboxGroupId = attack.Id,
                });
                map.SetAbilityMotionAsset(new MotionKey("Mimic." + attack.Id), motion);
            }

            return SaveNew(map, DataRoot + "/Mimic_Motions.asset");
        }

        private static EnemyBehaviorSO CreateBehavior(BehaviorTreeAsset tree, IReadOnlyDictionary<string, AnimationClip> clips)
        {
            var behavior = ScriptableObject.CreateInstance<EnemyBehaviorSO>();
            behavior.behaviorTree = tree;
            behavior.engagementMotion = CreateMotion(clips["Reveal"], false);
            behavior.combatIdleMotion = CreateMotion(clips["CombatIdle"], true);
            behavior.enablePatrol = false;
            behavior.chaseSpeedMultiplier = 1f;
            behavior.optimalCombatDistance = 1.04f;
            behavior.chaseStopDistance = 0.9f;
            behavior.minCombatDistance = 0.75f;
            behavior.personalSpaceDistance = 0.48f;
            behavior.maintainDistance = false;
            behavior.faceTargetWhileIdle = true;
            behavior.continueAttackChance = 0f;
            behavior.guardChance = 0f;
            behavior.retreatChance = 0f;
            behavior.actionDelayMin = 0.7f;
            behavior.actionDelayMax = 1.15f;
            return SaveNew(behavior, DataRoot + "/Mimic_Behavior.asset");
        }

        private static MotionSetAsset CreateMotion(AnimationClip clip, bool loop, BeginCollisionEvent collision = null)
        {
            var asset = ScriptableObject.CreateInstance<MotionSetAsset>();
            var motionSet = MotionSet.CreateAuthored(clip.name,
                loop ? MotionSectionEndPolicy.LoopSelf : MotionSectionEndPolicy.Stop);
            motionSet.motions.Add(new UPlayGround.Animation.Motion
            {
                id = Guid.NewGuid().ToString("N"),
                motionName = clip.name,
                motionClip = clip,
            });
            if (collision != null)
                motionSet.globalEvents.Add(collision);
            asset.motionSet = motionSet;
            return SaveNew(asset, $"{DataRoot}/{clip.name}.asset");
        }

        private static Dictionary<string, Vector3> ConfigureHitboxes(GameObject root, IReadOnlyDictionary<string, AnimationClip> clips)
        {
            foreach (var entry in root.GetComponentsInChildren<Transform>(true))
                entry.gameObject.layer = LayerMask.NameToLayer("Enemy");

            var body = FindBone(root, "Body");
            var tongue = Enumerable.Range(1, 7).Select(i => FindBone(root, $"Tongue{i:00}")).ToArray();
            var centers = new Dictionary<string, Vector3>(StringComparer.Ordinal);
            foreach (var attack in Attacks)
            {
                clips[attack.Id].SampleAnimation(root, attack.ImpactFrame / ClipFrameRate);
                if (attack.Id == "TongueLash")
                {
                    // 혀 관절 구간을 따로 붙여 궤적이 지나간 신체 공간만 판정한다.
                    for (int i = 0; i < tongue.Length - 1; i++)
                    {
                        Vector3 start = tongue[i].position;
                        Vector3 segment = tongue[i + 1].position - start;
                        float width = Mathf.Lerp(0.27f, 0.15f, i / (float)(tongue.Length - 2));
                        CreateHitbox(tongue[i], $"TongueHitbox{i + 1}", attack.Id, start + segment * 0.5f,
                            Quaternion.LookRotation(segment, root.transform.up), new Vector3(width, width, segment.magnitude + width));
                    }
                    centers.Add(attack.Id, root.transform.InverseTransformPoint((tongue[0].position + tongue[^1].position) * 0.5f));
                    continue;
                }

                bool slam = attack.Id == "BodySlam";
                Vector3 center = slam ? new(0f, 0.44f, 0.53f) : new(0f, 0.57f, 0.65f);
                Vector3 dimensions = slam ? new(1.02f, 0.62f, 0.58f) : new(0.91f, 0.49f, 0.63f);
                var sampleRoot = FindBone(root, "MimicRoot");
                CreateHitbox(body, attack.Id + "Hitbox", attack.Id, sampleRoot.position + root.transform.TransformVector(center),
                    root.transform.rotation, dimensions);
                centers.Add(attack.Id, center);
            }
            clips["Disguise"].SampleAnimation(root, 0f);
            return centers;
        }

        private static void CreateHitbox(Transform parent, string name, string group, Vector3 position, Quaternion rotation, Vector3 size)
        {
            var hitbox = CreateChild(parent, name);
            hitbox.gameObject.layer = LayerMask.NameToLayer("HitBox");
            hitbox.SetPositionAndRotation(position, rotation);
            var scale = parent.lossyScale;
            hitbox.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
            var box = hitbox.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            hitbox.gameObject.AddComponent<CombatHitbox>().Configure(group, box, true, 0.1f, 8);
        }

        private static void ConfigureActor(GameObject root, ActorDefinitionSO definition, EnemyBehaviorSO behavior,
            AbilitySetSO set, ActorAnimationMotionSet motionMap)
        {
            var unityAnimator = root.GetComponent<Animator>();
            unityAnimator.applyRootMotion = true;
            root.AddComponent<AnimancerComponent>().Animator = unityAnimator;
            SetReference(root.AddComponent<ActorAnimator>(), "_motionSet", motionMap);

            var motor = root.AddComponent<KinematicCharacterMotor>();
            motor.SetCapsuleDimensions(0.45f, 0.96f, 0.48f);
            motor.StableGroundLayers = LayerMask.GetMask("Default", "Ground", "InteractableObject");
            var movement = root.AddComponent<EnemyMovementController>();
            movement.MaxWalkMoveSpeed = 1.12f;
            movement.MaxRunMoveSpeed = 1.75f;
            movement.MaxSprintMoveSpeed = 1.75f;

            var actor = root.AddComponent<MonsterActor>();
            SetReference(actor, "_definition", definition);
            SetReference(root.AddComponent<PoiseStat>(), "_data", definition.poiseData);

            var detection = new SerializedObject(root.AddComponent<EnemyDetection>());
            detection.FindProperty("_detectionRadius").floatValue = 2.4f;
            detection.FindProperty("_lostTargetRadius").floatValue = 9f;
            detection.FindProperty("_maxChaseDistanceFromAnchor").floatValue = 12f;
            detection.FindProperty("_fieldOfView").floatValue = 360f;
            detection.FindProperty("_requireLocalDetection").boolValue = true;
            detection.FindProperty("_targetLayer").intValue = LayerMask.GetMask("Player");
            detection.FindProperty("_obstacleLayer").intValue = LayerMask.GetMask("Default", "Ground", "InteractableObject");
            detection.ApplyModifiedPropertiesWithoutUndo();

            SetReference(root.AddComponent<EnemyAIController>(), "_behaviorData", behavior);
            root.AddComponent<BehaviorTreeRunner>();

            var combat = new SerializedObject(root.AddComponent<EnemyCombat>());
            combat.FindProperty("_abilitySet").objectReferenceValue = set;
            combat.FindProperty("_attackOrigin").objectReferenceValue = root.transform;
            combat.FindProperty("_aimCommitLeadTime").floatValue = 0.25f;
            combat.ApplyModifiedPropertiesWithoutUndo();

            var center = CreateChild(root.transform, "Center");
            center.localPosition = Vector3.up * 0.47f;
            var hpBar = CreateChild(root.transform, "HPBar");
            hpBar.localPosition = Vector3.up * 1.23f;
            var sockets = new SerializedObject(actor);
            var list = sockets.FindProperty("_socketDict._serializedList");
            list.arraySize = 2;
            var centerEntry = list.GetArrayElementAtIndex(0);
            centerEntry.FindPropertyRelative("Key").intValue = (int)ActorSocketType.Center;
            centerEntry.FindPropertyRelative("Value").objectReferenceValue = center;
            var hpBarEntry = list.GetArrayElementAtIndex(1);
            hpBarEntry.FindPropertyRelative("Key").intValue = (int)ActorSocketType.UI_HpBar;
            hpBarEntry.FindPropertyRelative("Value").objectReferenceValue = hpBar;
            sockets.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ValidateBindings(GameObject prefab, ActorDefinitionSO definition, ActorAnimationMotionSet motionMap)
        {
            var actor = prefab.GetComponent<MonsterActor>();
            if (actor == null || new SerializedObject(actor).FindProperty("_definition").objectReferenceValue != definition
                || definition.EffectiveBehaviorData.behaviorTree == null)
                throw new InvalidOperationException("프리팹의 액터 정의 또는 BT 연결이 비어 있습니다.");
            var boxes = prefab.GetComponentsInChildren<CombatHitbox>(true);
            var selectable = definition.EffectiveAbilitySet.EnumerateAll().SelectMany(ability => ability.variants)
                .Select(variant => variant.executionPayload).OfType<UPlayGroundMotionAbilityPayloadSO>()
                .Where(payload => payload.attackInfo.aiSelectable).ToArray();
            if (selectable.Length != Attacks.Length)
                throw new InvalidOperationException("선택 가능한 공격 수가 모델의 공격 클립 수와 다릅니다.");
            foreach (var payload in selectable)
            {
                var attack = payload.attackInfo;
                var phase = attack.baseInfo.hitPhases.Single();
                var motion = motionMap.GetAbilityMotionAsset(attack.motionKey);
                var collision = motion?.motionSet.globalEvents.OfType<BeginCollisionEvent>().Single();
                if (collision == null || collision.hitPhaseIndex != 0 || collision.hitboxGroupId != phase.hitboxGroupId
                    || !boxes.Any(box => box.GroupId == phase.hitboxGroupId && box.IsSupported))
                    throw new InvalidOperationException($"공격 모션과 판정 연결을 확인하세요. {attack.motionKey}");
            }
        }

        private static Transform CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name) { layer = parent.gameObject.layer };
            SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static Transform FindBone(GameObject model, string name) =>
            model.GetComponentsInChildren<Transform>(true).Single(bone => bone.name == name);

        private static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Require<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"에셋을 찾을 수 없습니다. {path}");

        private static T SaveNew<T>(T asset, string path) where T : ScriptableObject
        {
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
