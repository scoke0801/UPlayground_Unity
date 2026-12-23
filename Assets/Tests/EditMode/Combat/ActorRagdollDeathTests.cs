using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Combat.Tests
{
    /// <summary>피격 도중 사망한 액터의 목표 회전이 이후 모션으로 덮이지 않는지 검사한다.</summary>
    public class ActorRagdollDeathTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void MonsterPrefabsSupportRepeatedImpactDeathAndReset()
        {
            var database = AssetDatabase.LoadAssetAtPath<ActorDatabase>("Assets/10.Datas/Actor/DataBase/ActorDatabase.asset");
            Assert.That(database, Is.Not.Null);
            var registered = new HashSet<ActorDefinitionSO>(database.All);
            var paths = new HashSet<string>();
            var failures = new List<string>();
            var definitions = new HashSet<ActorDefinitionSO>(registered);
            foreach (string guid in AssetDatabase.FindAssets("t:ActorDefinitionSO", new[] { "Assets/10.Datas" }))
                definitions.Add(AssetDatabase.LoadAssetAtPath<ActorDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid)));
            foreach (var definition in definitions)
            {
                if (definition == null || (definition.actorType & ActorType.Monster) == 0)
                    continue;

                if (definition.prefab == null && !registered.Contains(definition))
                {
                    TestContext.WriteLine($"{definition.actorId} 미등록 정의의 원본 프리팹 누락으로 검사 불가");
                    continue;
                }

                if (definition.prefab == null || !definition.prefab.TryGetComponent<MonsterActor>(out _))
                {
                    failures.Add(definition.actorId + " 스폰 프리팹 또는 MonsterActor 누락");
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(definition.prefab);
                if (!paths.Add(path))
                    continue;

                try
                {
                    CheckMonsterPrefab(path);
                }
                catch (System.Exception e)
                {
                    failures.Add(definition.actorId + " " + e.Message);
                }
            }

            TestContext.WriteLine($"몬스터 프리팹 {paths.Count}개, 각 2회 피격·사망·복원 검사");
            Assert.That(paths, Is.Not.Empty);
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        private static void CheckMonsterPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var actor = root.GetComponent<ActorRagdoll>();
                Assert.That(actor != null && actor.HasBones && actor.UseHitImpact && actor.UseDeathRagdoll, Is.True);
                Assert.That(root.GetComponents<ActorRagdoll>().Length, Is.EqualTo(1));
                Assert.That(actor.ProxyRoot, Is.EqualTo(root.transform.Find("RagdollProxy")));
                Assert.That(actor.Bones.Count, Is.GreaterThanOrEqualTo(3));
                Assert.That(actor.ProxyRoot.childCount, Is.EqualTo(actor.Bones.Count));
                var sources = new HashSet<Transform>();
                var bodies = new HashSet<Rigidbody>();
                for (int i = 0; i < actor.Bones.Count; i++)
                {
                    RagdollBone bone = actor.Bones[i];
                    Assert.That(bone.source != null && sources.Add(bone.source) && bone.source.IsChildOf(root.transform), Is.True);
                    Assert.That(bone.body != null && bodies.Add(bone.body) && bone.body.transform.parent == actor.ProxyRoot, Is.True);
                    Assert.That(bone.body.isKinematic && bone.body.TryGetComponent<Collider>(out _), Is.True);
                    Assert.That(bone.parentIndex, Is.InRange(i == 0 ? -1 : 0, i - 1));
                    if (i == 0)
                        Assert.That(bone.joint == null, Is.True);
                    else
                        Assert.That(bone.joint.connectedBody, Is.EqualTo(actor.Bones[bone.parentIndex].body));
                }

                // 미리보기 씬에서는 전역 레이어와 실제 액터 모터를 수정하는 초기화를 생략한다.
                typeof(ActorRagdoll).GetMethod("AllocateBoneState", Instance).Invoke(actor, null);
                typeof(ActorRagdoll).GetField("_initialized", Instance).SetValue(actor, true);
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    RagdollBone target = actor.Bones[cycle == 0 ? 1 : actor.Bones.Count - 1];
                    Vector3 point = target.source.TransformPoint(target.localCenter);
                    Vector3 direction = cycle == 0 ? Vector3.right : Vector3.up;
                    Assert.That(actor.ApplyHitImpact(point, direction, 1f), Is.True);
                    Assert.That(actor.Mode, Is.EqualTo(RagdollMode.Impact));
                    Assert.That(target.body.useGravity, Is.False);
                    Assert.That(actor.BeginDeath(point, direction, 1f), Is.True);
                    Assert.That(actor.Mode, Is.EqualTo(RagdollMode.Dead));
                    Assert.That(target.body.useGravity, Is.True);
                    Assert.That(actor.Bones[0].body.isKinematic, Is.EqualTo(actor.AnchorRootOnDeath));
                    Assert.That(actor.Bones[1].body.isKinematic, Is.False);
                    if (cycle == 0)
                    {
                        typeof(ActorRagdoll).GetMethod("FreezeCorpse", Instance).Invoke(actor, null);
                        Assert.That(actor.Mode, Is.EqualTo(RagdollMode.Frozen));
                    }
                    actor.ResetToAnimated();
                    Assert.That(actor.Mode, Is.EqualTo(RagdollMode.Off));
                    Assert.That(actor.ProxyRoot.gameObject.activeSelf, Is.False);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void DeathKeepsLastPoseWhenAnimationChanges()
        {
            var root = new GameObject("렉돌 검사");
            try
            {
                var actor = root.AddComponent<ActorRagdoll>();
                var source = new GameObject("척추").transform;
                source.SetParent(root.transform);
                var proxy = new GameObject("프록시").transform;
                proxy.SetParent(root.transform);
                var joint = proxy.gameObject.AddComponent<ConfigurableJoint>();
                var body = proxy.GetComponent<Rigidbody>();
                body.isKinematic = true;
                actor.EditorAssignProxy(proxy, new List<RagdollBone>
                {
                    new RagdollBone { source = root.transform },
                    new RagdollBone { source = source, body = body, joint = joint, parentIndex = 0 }
                });

                // 전역 레이어 설정과 플레이어 모터를 건드리지 않고 피격 중 전환만 재현한다.
                var type = typeof(ActorRagdoll);
                type.GetMethod("AllocateBoneState", Instance).Invoke(actor, null);
                type.GetField("_mode", Instance).SetValue(actor, RagdollMode.Impact);
                source.localRotation = Quaternion.Euler(22f, 0f, 0f);
                var expected = Quaternion.Inverse(source.localRotation);
                body.rotation = Quaternion.Euler(80f, 0f, 0f);
                type.GetMethod("StartDeathNow", Instance).Invoke(actor, null);
                Assert.That(Quaternion.Angle(joint.targetRotation, expected), Is.LessThan(0.1f));
                Assert.That(Quaternion.Angle(body.rotation, source.rotation), Is.LessThan(0.1f), "가려진 물리 자세에서 사망을 시작함");

                source.localRotation = Quaternion.Euler(-60f, 0f, 0f);
                type.GetMethod("LateUpdate", Instance).Invoke(actor, null);
                Assert.That(Quaternion.Angle(joint.targetRotation, expected), Is.LessThan(0.1f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [TestCase(RagdollMode.Dead)]
        [TestCase(RagdollMode.Frozen)]
        public void ResetRestoresOriginalSpineLimits(RagdollMode mode)
        {
            var root = new GameObject("척추 제한 검사");
            try
            {
                var actor = root.AddComponent<ActorRagdoll>();
                var proxy = new GameObject("프록시");
                proxy.transform.SetParent(root.transform);
                var joint = proxy.AddComponent<ConfigurableJoint>();
                joint.lowAngularXLimit = new SoftJointLimit { limit = -22f };
                joint.highAngularXLimit = new SoftJointLimit { limit = 8f };
                joint.angularYLimit = new SoftJointLimit { limit = 20f, bounciness = 0.2f };
                joint.angularZLimit = new SoftJointLimit { limit = 24f };
                actor.EditorAssignProxy(proxy.transform, new List<RagdollBone>
                {
                    new RagdollBone { region = RagdollRegion.Spine, joint = joint }
                });
                var type = typeof(ActorRagdoll);
                type.GetMethod("CacheSpineLimits", Instance).Invoke(actor, null);
                type.GetField("_initialized", Instance).SetValue(actor, true);
                type.GetField("_mode", Instance).SetValue(actor, mode);
                type.GetMethod("SetSpineLimits", Instance).Invoke(actor, new object[] { 11f });
                Assert.That(joint.lowAngularXLimit.limit, Is.EqualTo(-11f).Within(0.01f));
                Assert.That(joint.highAngularXLimit.limit, Is.EqualTo(8f).Within(0.01f));
                Assert.That(joint.angularYLimit.limit, Is.EqualTo(11f).Within(0.01f));
                Assert.That(joint.angularYLimit.bounciness, Is.EqualTo(0.2f).Within(0.01f));
                Assert.That(joint.angularZLimit.limit, Is.EqualTo(11f).Within(0.01f));

                actor.ResetToAnimated();
                Assert.That(joint.lowAngularXLimit.limit, Is.EqualTo(-22f).Within(0.01f));
                Assert.That(joint.highAngularXLimit.limit, Is.EqualTo(8f).Within(0.01f));
                Assert.That(joint.angularYLimit.limit, Is.EqualTo(20f).Within(0.01f));
                Assert.That(joint.angularZLimit.limit, Is.EqualTo(24f).Within(0.01f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SettlingWaitsForSlowTorsoAndResetsOnRevive()
        {
            var root = new GameObject("잔동작 검사");
            var settings = ScriptableObject.CreateInstance<RagdollDeathSettingsSO>();
            try
            {
                settings.settleDelaySeconds = 0.66f;
                settings.settleSpeed = 1.2f;
                settings.settleRampSeconds = 0.3f;
                settings.settledAngularDamping = 18f;
                var actor = root.AddComponent<ActorRagdoll>();
                var hips = root.AddComponent<Rigidbody>();
                var proxy = new GameObject("척추");
                proxy.transform.SetParent(root.transform);
                var spine = proxy.AddComponent<Rigidbody>();
                var joint = proxy.AddComponent<ConfigurableJoint>();
                actor.EditorAssignProxy(proxy.transform, new List<RagdollBone>
                {
                    new RagdollBone { body = hips },
                    new RagdollBone { parentIndex = 0, body = spine, region = RagdollRegion.Spine, joint = joint }
                });

                var type = typeof(ActorRagdoll);
                type.GetMethod("AllocateBoneState", Instance).Invoke(actor, null);
                type.GetMethod("CacheSpineLimits", Instance).Invoke(actor, null);
                type.GetField("_initialized", Instance).SetValue(actor, true);
                type.GetField("_mode", Instance).SetValue(actor, RagdollMode.Dead);
                float original = (float)type.GetField("_bodyAngularDrag", Instance).GetValue(actor);
                hips.angularDamping = spine.angularDamping = original;
                var update = type.GetMethod("UpdateSettling", Instance);
                void Step() => update.Invoke(actor, new object[] { settings, 0.15f });

                Step();
                Assert.That(hips.angularDamping, Is.EqualTo(original));
                type.GetField("_deadAge", Instance).SetValue(actor, 1f);
                spine.linearVelocity = Vector3.down * 3f;
                Step();
                Assert.That(spine.angularDamping, Is.EqualTo(original));
                spine.linearVelocity = Vector3.zero;
                Step();
                float middle = (original + settings.settledAngularDamping) * 0.5f;
                Assert.That(spine.angularDamping, Is.EqualTo(middle).Within(0.001f));
                hips.linearVelocity = Vector3.forward * 2f;
                Step();
                Assert.That(hips.angularDamping, Is.EqualTo(middle).Within(0.001f));
                hips.linearVelocity = Vector3.zero;
                Step();
                Assert.That(hips.angularDamping, Is.EqualTo(settings.settledAngularDamping));
                actor.ResetToAnimated();
                Assert.That(spine.angularDamping, Is.EqualTo(original));
                Assert.That(hips.angularDamping, Is.EqualTo(original));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void RepeatedHitKeepsVisiblePose()
        {
            var root = new GameObject("재피격 자세 검사");
            try
            {
                var actor = root.AddComponent<ActorRagdoll>();
                var body = root.AddComponent<Rigidbody>();
                actor.EditorAssignProxy(root.transform, new List<RagdollBone> { new RagdollBone { body = body } });
                var type = typeof(ActorRagdoll);
                type.GetMethod("AllocateBoneState", Instance).Invoke(actor, null);
                ((bool[])type.GetField("_dynamic", Instance).GetValue(actor))[0] = true;
                ((Quaternion[])type.GetField("_animRot", Instance).GetValue(actor))[0] = Quaternion.identity;
                body.rotation = Quaternion.Euler(0f, 80f, 0f);
                body.linearVelocity = Vector3.right * 4f;
                const float blend = 0.2f;
                const float ceiling = 0.8f;
                Quaternion visible = Quaternion.Slerp(Quaternion.identity, body.rotation, blend);

                type.GetMethod("ResumeFromVisiblePose", Instance).Invoke(actor, new object[] { 0, blend / ceiling });

                Quaternion resumed = Quaternion.Slerp(Quaternion.identity, body.rotation, ceiling);
                Assert.That(Quaternion.Angle(visible, resumed), Is.LessThan(0.1f));
                Assert.That(body.linearVelocity.x, Is.EqualTo(1f).Within(0.001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LegHitKeepsLegsPlantedOnlyOnGround(bool grounded)
        {
            const string path = "Assets/03.Prefabs/Actor/Monster/Monster_Imp.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var actor = root.GetComponent<ActorRagdoll>();
                var motor = root.GetComponent<KinematicCharacterController.KinematicCharacterMotor>();
                motor.GroundingStatus.IsStableOnGround = grounded;
                var type = typeof(ActorRagdoll);
                type.GetMethod("AllocateBoneState", Instance).Invoke(actor, null);
                type.GetField("_ownMotor", Instance).SetValue(actor, motor);
                type.GetField("_initialized", Instance).SetValue(actor, true);
                RagdollBone leg = null;
                foreach (RagdollBone bone in actor.Bones)
                    if (leg == null && bone.region == RagdollRegion.Leg)
                        leg = bone;

                Assert.That(actor.ApplyHitImpact(leg.source.TransformPoint(leg.localCenter), Vector3.back, 1f), Is.True);

                bool spineReacts = false;
                foreach (RagdollBone bone in actor.Bones)
                    spineReacts |= bone.region == RagdollRegion.Spine && !bone.body.isKinematic;
                Assert.That(leg.body.isKinematic, Is.EqualTo(grounded));
                Assert.That(spineReacts, Is.True);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void CorpseRestsOnlyAfterEveryBoneStaysSlow()
        {
            var root = new GameObject("조기 정지 검사");
            var settings = ScriptableObject.CreateInstance<RagdollDeathSettingsSO>();
            try
            {
                settings.settleDelaySeconds = 0.66f;
                settings.restSpeed = 0.3f;
                settings.restHoldSeconds = 0.2f;
                var actor = root.AddComponent<ActorRagdoll>();
                var body = root.AddComponent<Rigidbody>();
                actor.EditorAssignProxy(root.transform, new List<RagdollBone> { new RagdollBone { body = body } });
                var type = typeof(ActorRagdoll);
                type.GetMethod("AllocateBoneState", Instance).Invoke(actor, null);
                var rest = type.GetMethod("HasComeToRest", Instance);
                bool Step() => (bool)rest.Invoke(actor, new object[] { settings, 0.15f });

                Assert.That(Step() || Step(), Is.False);
                type.GetField("_deadAge", Instance).SetValue(actor, 1f);
                Assert.That(Step(), Is.False);
                body.linearVelocity = Vector3.right;
                Assert.That(Step(), Is.False);
                body.linearVelocity = Vector3.zero;
                Assert.That(Step(), Is.False);
                Assert.That(Step(), Is.True);
                settings.restSpeed = 0f;
                Assert.That(Step(), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void PowerUsesOnlyActiveReactionAndCapsCriticalLaunch()
        {
            var settings = Resources.Load<RagdollDeathSettingsSO>("RagdollDeathSettings");
            float force = settings.fullPowerForce;
            Assert.That(settings.ResolvePower(null, AttackReactionType.Hit, force, force, force, false), Is.Zero);
            Assert.That(settings.ResolvePower(0.2f, AttackReactionType.Airborne, force, force / 2f, force, false),
                Is.EqualTo(0.5f));
            Assert.That(settings.ResolvePower(null, AttackReactionType.KnockBack, force * 2f, 0f, 0f, true),
                Is.EqualTo(1f));
            Assert.That(settings.ResolvePower(0.5f, AttackReactionType.Hit, 0f, 0f, 0f, true),
                Is.GreaterThan(0.5f));
        }

        [Test]
        public void DeathSettingsProvidePartialDrive()
        {
            var settings = Resources.Load<RagdollDeathSettingsSO>("RagdollDeathSettings");
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.deadMuscleWeight, Is.GreaterThan(0f).And.LessThan(1f));
        }
    }
}
