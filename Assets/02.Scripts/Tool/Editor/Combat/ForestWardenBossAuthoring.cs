using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    /// 장판 기믹 보스 "숲의 수호자"의 데이터를 엔트 에셋을 복제해 만든다.
    /// 다시 실행하면 보스 전용 에셋만 같은 값으로 덮어쓰며, 원본 엔트 에셋은 수정하지 않는다.
    /// 설계: Assets/docs/design/combat/monster/FOREST_WARDEN_BOSS_DESIGN.md
    /// </summary>
    public static class ForestWardenBossAuthoring
    {
        private const string Root = "Assets/10.Datas/Actor/Boss/ForestWarden";
        private const string AbilityRoot = "Assets/10.Datas/Ability/Actor/Boss/ForestWarden";
        private const string PrefabPath = "Assets/03.Prefabs/Actor/Monster/MonsterActor_ForestWarden.prefab";
        private const string BtJsonPath = "Assets/10.Datas/AI/BehaviorTree/SourceJson/Boss/Boss_ForestWarden.json";
        private const string BtAssetPath = "Assets/10.Datas/AI/BehaviorTree/Generated/BT_Boss_ForestWarden.asset";

        private const string EntDefinition = "Assets/10.Datas/Actor/DataBase/Ent_Elite.asset";
        private const string EntAbilityRoot = "Assets/10.Datas/Ability/Actor/Ent";
        private const string EntMotionRoot = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Ent";
        private const string LuciaStompMotion =
            "Assets/10.Datas/World/ScenarioMaps/LakeOfLifeScenario/RedTree/R07R08/Lucia_Stomp.asset";

        private const float EruptionRadius = 2.5f;
        private const float BlastRadius = 7f;
        // 좌우 근접기의 발동 거리가 다르면 한쪽이 거의 선택되지 않아 패턴이 단조로워진다.
        private const float SwingMinDistance = 0.85f;
        private const float SwingMaxDistance = 2.3f;
        private const float StompMaxDistance = 1.8f;
        private const string ImpactFXKey = "GriffinDiveImpact";
        private const string TelegraphZoneFXKey = "ForestWarden_TelegraphZone";
        private const string DefaultTelegraphFXKey = "EnemyHeavyAttackTelegraph_Circle";
        private const string ChannelFXKey = "HealAura";

        [UPlaygroundTool("Combat.AuthorForestWardenBoss")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Play Mode에서는 보스 데이터를 저작하지 않습니다.");

            EnsureFolder(Root);
            EnsureFolder(AbilityRoot);

            BuildTelegraphZone();
            Dictionary<string, MotionSetAsset> motions = BuildMotions();
            List<GameplayAbilitySO> abilities = BuildAbilities();
            AbilitySetSO abilitySet = BuildAbilitySet(abilities);
            ScriptableObject motionMap = BuildMotionMap(motions);
            EnemyBehaviorSO behavior = BuildBehavior();
            BuildActor(abilitySet, motionMap, behavior);

            AssetDatabase.SaveAssets();
            Debug.Log("[ForestWardenBossAuthoring] 숲의 수호자 데이터 저작을 마쳤습니다.");
        }

        // ── 장판 표시 ──

        /// <summary>반지름 1의 장판 프리팹을 만들고 FX 키로 등록한다.</summary>
        private static void BuildTelegraphZone()
        {
            Mesh disc = BuildRingMesh("TelegraphDisc", 0f);
            Mesh rim = BuildRingMesh("TelegraphRim", 0.93f);
            Material area = BuildZoneMaterial("TelegraphArea", new Color(0.76f, 0.015f, 0.018f, 0.13f), 3000);
            Material fill = BuildZoneMaterial("TelegraphFill", new Color(0.84f, 0.012f, 0.019f, 0.51f), 3001);
            Material edge = BuildZoneMaterial("TelegraphEdge", new Color(1f, 0.24f, 0.13f, 0.95f), 3002);

            // 열린 씬에 임시 객체를 만들면 지운 뒤에도 씬이 수정 상태로 남아 저장 확인 창이 뜬다.
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject root = CreateInScene(previewScene, "ForestWarden_TelegraphZone");
                CreateZoneLayer(previewScene, root.transform, "Area", disc, area, 0f);
                Transform fillLayer = CreateZoneLayer(previewScene, root.transform, "Fill", disc, fill, 0.005f);
                CreateZoneLayer(previewScene, root.transform, "Rim", rim, edge, 0.01f);

                var view = root.AddComponent<GroundTelegraphZoneView>();
                Edit(view, so => so.FindProperty("_fill").objectReferenceValue = fillLayer);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/ForestWarden_TelegraphZone.prefab");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }

            RegisterFX(TelegraphZoneFXKey, Load<GameObject>($"{Root}/ForestWarden_TelegraphZone.prefab"));
        }

        private static GameObject CreateInScene(Scene scene, string name, params Type[] components)
        {
            GameObject instance = EditorUtility.CreateGameObjectWithHideFlags(
                name, HideFlags.HideAndDontSave, components);
            SceneManager.MoveGameObjectToScene(instance, scene);
            instance.hideFlags = HideFlags.None;
            return instance;
        }

        private static Transform CreateZoneLayer(
            Scene scene, Transform parent, string name, Mesh mesh, Material material, float height)
        {
            GameObject layer = CreateInScene(scene, name, typeof(MeshFilter), typeof(MeshRenderer));
            layer.transform.SetParent(parent, false);
            layer.transform.localPosition = new Vector3(0f, height, 0f);
            layer.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = layer.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return layer.transform;
        }

        private static Mesh BuildRingMesh(string name, float innerRadius)
        {
            const int segments = 72;
            string path = $"{Root}/{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = direction * innerRadius;
                vertices[i * 2 + 1] = direction;
            }

            for (int i = 0; i < segments; i++)
            {
                int v = i * 2;
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            mesh.Clear();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material BuildZoneMaterial(string name, Color color, int renderQueue)
        {
            string path = $"{Root}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.SetColor("_BaseColor", color);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.renderQueue = renderQueue;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void RegisterFX(string key, GameObject prefab)
        {
            var database = Load<ScriptableObject>("Assets/10.Datas/Path/FXPrefabDatabase.asset");
            var serialized = new SerializedObject(database);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.name != "key" || property.propertyType != SerializedPropertyType.String
                    || property.stringValue != DefaultTelegraphFXKey) continue;

                // 기본 장판 항목이 속한 목록에 같은 형식으로 추가한다.
                string elementPath = property.propertyPath.Substring(0, property.propertyPath.Length - ".key".Length);
                SerializedProperty list = serialized.FindProperty(
                    elementPath.Substring(0, elementPath.LastIndexOf(".Array.data[", StringComparison.Ordinal)));
                int index = Enumerable.Range(0, list.arraySize).FirstOrDefault(
                    i => list.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue == key);
                bool exists = list.GetArrayElementAtIndex(index).FindPropertyRelative("key").stringValue == key;
                if (!exists)
                {
                    index = list.arraySize;
                    list.InsertArrayElementAtIndex(index);
                }

                SerializedProperty entry = list.GetArrayElementAtIndex(index);
                entry.FindPropertyRelative("key").stringValue = key;
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                entry.FindPropertyRelative("description").stringValue = "숲의 수호자 장판 표시(반지름 1)";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(database);
                return;
            }

            throw new InvalidOperationException("FX DB에서 기본 장판 항목을 찾지 못했습니다.");
        }

        // ── MotionSet ──

        private static Dictionary<string, MotionSetAsset> BuildMotions()
        {
            return new Dictionary<string, MotionSetAsset>
            {
                ["ForestWarden.Eruption"] = BuildEruptionMotion(),
                ["ForestWarden.GrandBlast"] = BuildGrandBlastMotion(),
                ["ForestWarden.Regrowth"] = BuildRegrowthMotion(),
            };
        }

        /// <summary>팔 내려찍기 두 번과 발 구르기로 플레이어 위치에 세 번 솟구친다.</summary>
        private static MotionSetAsset BuildEruptionMotion()
        {
            MotionSetAsset asset = CopyOrLoad<MotionSetAsset>(
                $"{EntMotionRoot}/Ent_Attack_L.asset", $"{Root}/ForestWarden_Eruption.asset");
            ResetMotions(asset.motionSet,
                CreateMotion("Slam_L", "Ent_Attack_L", 0f, 2f, 1f),
                CreateMotion("Slam_R", "Ent_Attack_R", 0f, 2f, 1f),
                CreateMotion("Stomp", "Ent_Attack_Leg_L", -1f, -1f, 1f));

            // 각 장판은 시작 시점의 플레이어 위치에 고정되고, 타격 순간까지 0.85초 이상 남긴다.
            AddZone(asset.motionSet, 0, 0.30f, 1.19f, EruptionRadius);
            AddZone(asset.motionSet, 1, 2.00f + 0.40f, 2.00f + 1.31f, EruptionRadius);
            AddZone(asset.motionSet, 2, 4.00f + 0.15f, 4.00f + 1.06f, EruptionRadius);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>발을 들어 올린 구간을 느리게 재생해 보스 중심 대폭발의 이탈 시간을 만든다.</summary>
        private static MotionSetAsset BuildGrandBlastMotion()
        {
            MotionSetAsset asset = CopyOrLoad<MotionSetAsset>(
                $"{EntMotionRoot}/Ent_Attack_Leg_R.asset", $"{Root}/ForestWarden_GrandBlast.asset");
            const float windupClipEnd = 0.8f;
            const float windupSpeed = 0.32f;
            ResetMotions(asset.motionSet,
                CreateMotion("Windup", "Ent_Attack_Leg_R", 0f, windupClipEnd, windupSpeed),
                CreateMotion("Stomp", "Ent_Attack_Leg_R", windupClipEnd, -1f, 1f));

            float impact = windupClipEnd / windupSpeed + (1.03f - windupClipEnd);
            AddZone(asset.motionSet, 0, 0.10f, impact, BlastRadius);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>회복 동작을 늘려 브레이크로 끊을 시간을 만든다.</summary>
        private static MotionSetAsset BuildRegrowthMotion()
        {
            MotionSetAsset asset = CopyOrLoad<MotionSetAsset>(
                $"{EntMotionRoot}/Ent_Heal.asset", $"{Root}/ForestWarden_Regrowth.asset");
            ResetMotions(asset.motionSet, CreateMotion("Regrowth", "Ent_Heal", -1f, -1f, 0.5f));

            GameObject aura = FindFXPrefab(ChannelFXKey);
            asset.motionSet.globalEvents.Add(new BeginParticleEvent
            {
                startTime = 0.3f,
                endTime = asset.motionSet.TotalDuration - 0.2f,
                particlePrefab = aura,
                attachToTarget = true,
                destroyOnFinish = true,
                useSpawnRotation = false,
            });
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Motion CreateMotion(string name, string sourceSet, float clipStart, float clipEnd, float speed)
        {
            var source = Load<MotionSetAsset>($"{EntMotionRoot}/{sourceSet}.asset");
            return new Motion
            {
                id = Guid.NewGuid().ToString("N"),
                motionName = name,
                motionClip = source.motionSet.motions[0].motionClip,
                clipStartTime = clipStart,
                clipEndTime = clipEnd,
                playbackSpeed = speed,
            };
        }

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

            BeginCollisionEvent template = Load<MotionSetAsset>(LuciaStompMotion)
                .motionSet.motions[0].events.OfType<BeginCollisionEvent>().First();
            var shape = JsonUtility.FromJson<ExplicitCollisionShapeData>(
                JsonUtility.ToJson(template.explicitShape));
            shape.anchor = CollisionAnchorType.WorldPosition;
            shape.localOffset = Vector3.zero;
            shape.worldPosition = Vector3.zero;
            shape.radius = radius;

            motionSet.globalEvents.Add(new BeginCollisionEvent
            {
                startTime = impactTime,
                endTime = impactTime + 0.05f,
                hitPhaseIndex = hitPhase,
                suppressWeaponAim = true,
                collisionSource = CollisionSourceType.ExplicitShape,
                explicitShape = shape,
            });
        }

        // ── Ability ──

        private sealed class AbilitySpec
        {
            public string Source;
            public string Name;
            public string DisplayName;
            public string MotionKey;
            public AbilityAttackCategory Category;
            public AbilityAIRole Role;
            public float Cooldown;
            public float MinDistance;
            public float MaxDistance;
            public Action<AbilityAttackInfo> Configure;
        }

        private static List<GameplayAbilitySO> BuildAbilities()
        {
            var specs = new List<AbilitySpec>
            {
                Melee("GA_Ent_01_Attack_1", "Swing_L", "가지 휘두르기", "Ent.Attack.1.01",
                    AbilityAttackCategory.Basic, AbilityAIRole.Opener, 2f, SwingMinDistance, SwingMaxDistance),
                Melee("GA_Ent_02_Attack_2", "Swing_R", "가지 후려치기", "Ent.Attack.2.02",
                    AbilityAttackCategory.Basic, AbilityAIRole.Opener, 2f, SwingMinDistance, SwingMaxDistance),
                Melee("GA_Ent_03_Attack_3", "Stomp_L", "뿌리 밟기", "Ent.Attack.3.03",
                    AbilityAttackCategory.Heavy, AbilityAIRole.Punish, 5f, 0f, StompMaxDistance),
                Melee("GA_Ent_04_Attack_4", "Stomp_R", "뿌리 짓밟기", "Ent.Attack.4.04",
                    AbilityAttackCategory.Heavy, AbilityAIRole.Punish, 5f, 0f, StompMaxDistance),
                new AbilitySpec
                {
                    Source = "GA_Ent_01_Attack_1", Name = "Eruption", DisplayName = "솟구치는 뿌리",
                    MotionKey = "ForestWarden.Eruption",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.Signature,
                    Cooldown = 18f, MinDistance = 0f, MaxDistance = 16f,
                    // 플레이어 기준 체력 120에서 세 번 모두 맞아도 죽지 않는 값이다.
                    Configure = info => ConfigureZone(info, 3, 24f, 20f, EruptionRadius,
                        TelegraphAnchorType.TargetPosition, AttackReactionType.Heavy),
                },
                new AbilitySpec
                {
                    Source = "GA_Ent_03_Attack_3", Name = "GrandBlast", DisplayName = "대지의 분노",
                    MotionKey = "ForestWarden.GrandBlast",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.Finisher,
                    Cooldown = 22f, MinDistance = 0f, MaxDistance = 6f,
                    Configure = info => ConfigureZone(info, 1, 60f, 60f, BlastRadius,
                        TelegraphAnchorType.CasterOffset, AttackReactionType.Knockdown),
                },
                new AbilitySpec
                {
                    Source = "GA_Ent_05_Skill_1", Name = "Regrowth", DisplayName = "되살아나는 숲",
                    MotionKey = "ForestWarden.Regrowth",
                    Category = AbilityAttackCategory.Skill, Role = AbilityAIRole.Counter,
                    Cooldown = 34f, MinDistance = 0f, MaxDistance = 30f,
                    Configure = info =>
                    {
                        info.baseInfo.attackType = AttackType.Ranged;
                        info.useTelegraph = false;
                        info.useDangerRing = false;
                        info.interruptibleByBreak = true;
                        // 필요량 120: 라온 약공격(타당 약 10) 12타, 강공격(약 18) 7타.
                        info.interruptGaugeRatio = 0.4f;
                        info.interruptStunSeconds = 4f;
                        info.channelCompleteHealRatio = 0.2f;
                    },
                },
            };

            return specs.Select(BuildAbility).ToList();
        }

        private static AbilitySpec Melee(
            string source, string name, string displayName, string motionKey,
            AbilityAttackCategory category, AbilityAIRole role, float cooldown,
            float minDistance, float maxDistance)
            => new()
            {
                Source = source, Name = name, DisplayName = displayName, MotionKey = motionKey,
                Category = category, Role = role, Cooldown = cooldown,
                MinDistance = minDistance, MaxDistance = maxDistance,
            };

        private static void ConfigureZone(
            AbilityAttackInfo info, int phaseCount, float damage, float poise, float radius,
            TelegraphAnchorType anchor, AttackReactionType reaction)
        {
            HitPhaseData template = info.baseInfo.hitPhases[0];
            info.baseInfo.hitPhases = Enumerable.Range(0, phaseCount).Select(_ =>
            {
                var phase = JsonUtility.FromJson<HitPhaseData>(JsonUtility.ToJson(template));
                phase.damage = damage;
                phase.poiseDamage = poise;
                phase.reactionType = reaction;
                phase.targetingRange = radius;
                phase.impactOffset = Vector3.zero;
                phase.projectileDefinition = null;
                return phase;
            }).ToList();

            info.baseInfo.attackType = AttackType.Ranged;
            info.useTelegraph = true;
            info.telegraphShape = TelegraphShape.Circle;
            info.telegraphRadiusScale = 1f;
            info.telegraphFXKey = TelegraphZoneFXKey;
            info.useMotionEventTelegraph = true;
            info.telegraphAnchorType = anchor;
            info.useTelegraphPositionForHit = true;
            info.telegraphImpactFXKey = ImpactFXKey;
            info.useDangerRing = true;
            info.defenseType = AttackDefenseType.Unblockable;
        }

        private static GameplayAbilitySO BuildAbility(AbilitySpec spec)
        {
            GameplayAbilitySO ability = CopyOrLoad<GameplayAbilitySO>(
                $"{EntAbilityRoot}/{spec.Source}.asset", $"{AbilityRoot}/GA_ForestWarden_{spec.Name}.asset");
            GameplayAbilitySO source = Load<GameplayAbilitySO>($"{EntAbilityRoot}/{spec.Source}.asset");

            ability.name = $"GA_ForestWarden_{spec.Name}";
            ability.abilityId = $"Boss.ForestWarden.{spec.Name}";
            ability.presentation.displayName = spec.DisplayName;
            ability.presentation.description = $"숲의 수호자 전용 Ability: {spec.DisplayName}";
            ability.cooldown.durationSeconds = spec.Cooldown;
            if (spec.MinDistance >= 0f)
            {
                ability.activation.minDistance = spec.MinDistance;
                ability.activation.maxDistance = spec.MaxDistance;
            }

            // 재실행해도 누적되지 않도록 실행 데이터는 매번 원본에서 다시 복사한다.
            ScriptableObject payload = (ScriptableObject)ability.variants[0].executionPayload;
            EditorUtility.CopySerialized((ScriptableObject)source.variants[0].executionPayload, payload);
            payload.name = $"Payload_ForestWarden_{spec.Name}";

            AbilityAttackInfo info = ((UPlayGround.Ability.UPlayGround.UPlayGroundMotionAbilityPayloadSO)payload).attackInfo;
            // 근접기는 엔트 모션을 그대로 쓰고, 기믹은 보스 전용 모션 키를 쓴다.
            string motionKey = spec.Configure == null ? "ForestWarden." + spec.Name : spec.MotionKey;
            var serializedKey = new SerializedObject(payload);
            info.attackCategory = spec.Category;
            info.aiRoles = spec.Role;
            info.aiSelectable = true;
            info.isMotionContentPending = false;
            spec.Configure?.Invoke(info);
            serializedKey.Update();
            serializedKey.FindProperty("attackInfo.motionKey.value").stringValue = motionKey;
            // 원본의 발동 조건(회복 스킬의 "부상 아군" 등)은 보스 BT의 페이즈 판단을 가리므로 비운다.
            serializedKey.FindProperty("attackInfo.conditionGroup.conditions").arraySize = 0;
            serializedKey.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(payload);
            EditorUtility.SetDirty(ability);
            return ability;
        }

        private static AbilitySetSO BuildAbilitySet(List<GameplayAbilitySO> bossAbilities)
        {
            AbilitySetSO set = CopyOrLoad<AbilitySetSO>(
                $"{EntAbilityRoot}/AbilitySet_Ent.asset", $"{AbilityRoot}/AbilitySet_ForestWarden.asset");
            AbilitySetSO source = Load<AbilitySetSO>($"{EntAbilityRoot}/AbilitySet_Ent.asset");

            // 공용 트리거·피격 Ability는 공유하고 엔트 공격만 보스 전용으로 교체한다.
            var serialized = new SerializedObject(set);
            SerializedProperty list = serialized.FindProperty("additionalAbilities");
            var sourceList = new SerializedObject(source).FindProperty("additionalAbilities");
            var shared = new List<UnityEngine.Object>();
            for (int i = 0; i < sourceList.arraySize; i++)
            {
                UnityEngine.Object value = sourceList.GetArrayElementAtIndex(i).objectReferenceValue;
                if (value != null && !value.name.StartsWith("GA_Ent_", StringComparison.Ordinal))
                    shared.Add(value);
            }

            List<UnityEngine.Object> all = bossAbilities.Cast<UnityEngine.Object>().Concat(shared).ToList();
            list.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return set;
        }

        private static ScriptableObject BuildMotionMap(Dictionary<string, MotionSetAsset> gimmickMotions)
        {
            ScriptableObject map = CopyOrLoad<ScriptableObject>(
                $"{EntMotionRoot}/Ent_MotionAsset.asset", $"{Root}/ForestWarden_MotionAsset.asset");

            var entries = new List<KeyValuePair<string, UnityEngine.Object>>();
            AddEntMotion(entries, "ForestWarden.Swing_L", "Ent.Attack.1.01");
            AddEntMotion(entries, "ForestWarden.Swing_R", "Ent.Attack.2.02");
            AddEntMotion(entries, "ForestWarden.Stomp_L", "Ent.Attack.3.03");
            AddEntMotion(entries, "ForestWarden.Stomp_R", "Ent.Attack.4.04");
            entries.AddRange(gimmickMotions.Select(
                pair => new KeyValuePair<string, UnityEngine.Object>(pair.Key, pair.Value)));

            var serialized = new SerializedObject(map);
            SerializedProperty list = serialized.FindProperty("abilityMotions._serializedList");
            list.arraySize = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Key.value").stringValue = entries[i].Key;
                element.FindPropertyRelative("Value").objectReferenceValue = entries[i].Value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return map;
        }

        private static void AddEntMotion(
            List<KeyValuePair<string, UnityEngine.Object>> entries, string bossKey, string entKey)
        {
            var serialized = new SerializedObject(Load<ScriptableObject>($"{EntMotionRoot}/Ent_MotionAsset.asset"));
            SerializedProperty list = serialized.FindProperty("abilityMotions._serializedList");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.FindPropertyRelative("Key.value").stringValue != entKey) continue;
                entries.Add(new KeyValuePair<string, UnityEngine.Object>(
                    bossKey, element.FindPropertyRelative("Value").objectReferenceValue));
                return;
            }

            throw new InvalidOperationException($"엔트 모션 매핑을 찾지 못했습니다: {entKey}");
        }

        // ── AI · 액터 ──

        private static EnemyBehaviorSO BuildBehavior()
        {
            EnemyBehaviorSO behavior = CopyOrLoad<EnemyBehaviorSO>(
                "Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_ent.asset",
                $"{Root}/BehaviorData_ForestWarden.asset");
            behavior.optimalCombatDistance = 2.3f;
            behavior.actionDelayMin = 0.9f;
            behavior.actionDelayMax = 1.6f;
            // UpdatePhase는 앞에서부터 처음 만족하는 구간을 고르므로 낮은 체력 구간을 먼저 둔다.
            behavior.phases = new[]
            {
                new BehaviorPhase { phaseName = "Desperation", hpThreshold = 0.4f },
                new BehaviorPhase { phaseName = "Overgrowth", hpThreshold = 0.7f },
                new BehaviorPhase { phaseName = "Opening", hpThreshold = 1f },
            };

            behavior.behaviorTree = MonsterBehaviorTreeJsonImporter.ImportFromMonsterBehaviorJson(
                Path.GetFullPath(BtJsonPath), BtAssetPath);
            EditorUtility.SetDirty(behavior);
            return behavior;
        }

        private static void BuildActor(AbilitySetSO abilitySet, ScriptableObject motionMap, EnemyBehaviorSO behavior)
        {
            var source = Load<ActorDefinitionSO>(EntDefinition);
            ActorDefinitionSO definition = CopyOrLoad<ActorDefinitionSO>(EntDefinition, $"{Root}/ActorDef_ForestWarden.asset");

            var sourceObject = new SerializedObject(source);
            UnityEngine.Object sourceAttribute = sourceObject.FindProperty("attributeProfile").objectReferenceValue;
            UnityEngine.Object sourceProfile = sourceObject.FindProperty("monsterProfile").objectReferenceValue;
            UnityEngine.Object sourceGauge = sourceObject.FindProperty("breakGaugeData").objectReferenceValue;

            var attributes = CopyOrLoad<ScriptableObject>(
                AssetDatabase.GetAssetPath(sourceAttribute), $"{Root}/AttributeProfile_ForestWarden.asset");
            SetAttribute(attributes, "Vital.MaxHealth", 7000f);

            var gauge = CopyOrLoad<ScriptableObject>(
                AssetDatabase.GetAssetPath(sourceGauge), $"{Root}/BreakGauge_ForestWarden.asset");
            Edit(gauge, so =>
            {
                so.FindProperty("allowRepeatBreak").boolValue = true;
                so.FindProperty("maxGauge").floatValue = 300f;
                so.FindProperty("repeatBreakCooldown").floatValue = 8f;
                so.FindProperty("exposedDuration").floatValue = 4f;
                so.FindProperty("damageTakenMultiplierWhileExposed").floatValue = 1.3f;
            });

            var profile = CopyOrLoad<ScriptableObject>(
                AssetDatabase.GetAssetPath(sourceProfile), $"{Root}/MonsterProfile_ForestWarden.asset");
            Edit(profile, so =>
            {
                SetEnum(so.FindProperty("grade"), nameof(MonsterActorGrade.Boss));
                so.FindProperty("breakGaugeData").objectReferenceValue = gauge;
                so.FindProperty("abilitySet").objectReferenceValue = abilitySet;
                so.FindProperty("behaviorData").objectReferenceValue = behavior;
            });

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null
                && !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(
                    sourceObject.FindProperty("prefab").objectReferenceValue), PrefabPath))
                throw new InvalidOperationException("보스 프리팹 복제에 실패했습니다.");

            var replacements = new Dictionary<string, UnityEngine.Object>
            {
                [EntDefinition] = definition,
                [$"{EntMotionRoot}/Ent_MotionAsset.asset"] = motionMap,
                [$"{EntAbilityRoot}/AbilitySet_Ent.asset"] = abilitySet,
                ["Assets/10.Datas/Actor/Enemy/BehaviorData/BehaviorData_ent.asset"] = behavior,
            };
            ReplacePrefabReferences(replacements);

            Edit(definition, so =>
            {
                so.FindProperty("actorId").stringValue = "Boss_ForestWarden";
                so.FindProperty("displayName").stringValue = "숲의 수호자";
                SetEnum(so.FindProperty("grade"), nameof(MonsterActorGrade.Boss));
                so.FindProperty("prefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                so.FindProperty("attributeProfile").objectReferenceValue = attributes;
                so.FindProperty("monsterProfile").objectReferenceValue = profile;
                so.FindProperty("breakGaugeData").objectReferenceValue = gauge;
                so.FindProperty("abilitySet").objectReferenceValue = abilitySet;
                so.FindProperty("behaviorData").objectReferenceValue = behavior;
            });

            var database = Load<ActorDatabase>("Assets/10.Datas/Actor/DataBase/ActorDatabase.asset");
            if (!database.Contains("Boss_ForestWarden"))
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

        private static GameObject FindFXPrefab(string key)
        {
            var database = new SerializedObject(
                Load<ScriptableObject>("Assets/10.Datas/Path/FXPrefabDatabase.asset"));
            SerializedProperty property = database.GetIterator();
            while (property.Next(true))
            {
                if (property.name != "key" || property.propertyType != SerializedPropertyType.String
                    || property.stringValue != key) continue;
                string prefabPath = property.propertyPath.Substring(0, property.propertyPath.Length - 3) + "prefab";
                if (database.FindProperty(prefabPath)?.objectReferenceValue is GameObject prefab)
                    return prefab;
            }

            throw new InvalidOperationException($"FX 키를 찾지 못했습니다: {key}");
        }

        private static void SetAttribute(ScriptableObject profile, string attributeId, float value)
        {
            Edit(profile, so =>
            {
                SerializedProperty entries = so.FindProperty("_entries");
                for (int i = 0; i < entries.arraySize; i++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                    if (entry.FindPropertyRelative("_attributeId").stringValue == attributeId)
                        entry.FindPropertyRelative("_baseValue").floatValue = value;
                }
            });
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
