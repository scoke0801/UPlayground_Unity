using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Combat;

namespace UPlayGround.Combat.Tests
{
    /// <summary>피격 도중 사망한 액터의 목표 회전이 이후 모션으로 덮이지 않는지 검사한다.</summary>
    public class ActorRagdollDeathTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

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
                type.GetMethod("StartDeathNow", Instance).Invoke(actor, null);
                Assert.That(Quaternion.Angle(joint.targetRotation, expected), Is.LessThan(0.1f));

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
        public void DeathSettingsProvidePartialDrive()
        {
            var settings = Resources.Load<RagdollDeathSettingsSO>("RagdollDeathSettings");
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.deadMuscleWeight, Is.GreaterThan(0f).And.LessThan(1f));
        }
    }
}
