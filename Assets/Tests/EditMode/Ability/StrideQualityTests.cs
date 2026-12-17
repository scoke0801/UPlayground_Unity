using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.Ability.Tests
{
    /// <summary>실측 이동 설정의 슬롯, 제동 거리, 급반전과 양발 지지의 경계 조건을 검사한다.</summary>
    public sealed class StrideQualityTests
    {
        private const string Sword = "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Skeleton/Skeleton_Sword_MotionAsset.asset";

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 짧은_공격_접근은_달리기_한_발을_끼우지_않는다(int fps)
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(Sword);
            var dt = 1f / fps;
            var velocity = Vector3.zero;
            float distance = 1.05f;
            bool running = false;
            for (int frame = 0; frame < 2 * fps; frame++)
            {
                float desired = set.LimitApproach(7.8f, distance, velocity.magnitude, running);
                Vector3 before = velocity;
                velocity = set.AdvanceStride(velocity, Vector3.forward * desired, dt);
                float change = velocity.magnitude - before.magnitude;
                Assert.LessOrEqual(Mathf.Abs(change), dt * (change < 0f ? set.strideBraking : set.strideAcceleration) + .0001f);
                running = set.ShouldRun(velocity.magnitude, running);
                Assert.IsFalse(running, $"프레임 {frame}");
                distance -= velocity.z * dt;
            }
            Assert.That(velocity, Is.EqualTo(Vector3.zero));
            Assert.That(distance, Is.InRange(-set.gaitThresholds.x * dt * 2f, .001f));
            Assert.Greater(set.LimitApproach(7.8f, 7f, 0f, false), set.gaitThresholds.y);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 전진_전용은_뒤를_본_상태에서_가속하지_않고_선회하면_즉시_따라붙는다(int fps)
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(Sword);
            var desired = Vector3.forward * set.LimitTravelSpeed(7.8f, true);
            var v = Vector3.zero;
            var rotation = Quaternion.Euler(0, 150, 0);
            float dt = 1f / fps;
            for (int i = 0; i < fps; i++)
            {
                rotation = Quaternion.Slerp(rotation, Quaternion.identity, 1 - Mathf.Exp(-10f * dt));
                var heading = rotation * Vector3.forward;
                var request = set.AlignTravel(heading, desired);
                v = set.AdvanceStride(v, request, dt);
                if (Vector3.Dot(heading, desired) <= 0f) Assert.AreEqual(0f, v.magnitude);
                Assert.GreaterOrEqual(Vector3.Dot(heading, v), 0f);
                if (i == fps / 2) Assert.Greater(v.magnitude, desired.magnitude * .9f);
            }
            Assert.That(v.z, Is.EqualTo(desired.z).Within(.001f));
        }

        [Test]
        public void 전용_왼발_착지와_기존_반주기_계약을_구분한다()
        {
            var stride = new ActorAnimationMotionSet.Stride { stance = new Vector2(.28f, .37f) };
            Assert.That(stride.Left.x, Is.EqualTo(.78f).Within(.0001f));
            Assert.That(stride.Left.y, Is.EqualTo(.37f));
            Assert.That(stride.Cycles, Is.EqualTo(1));
            stride.leftStance = new Vector2(.91f, .21f);
            stride.cycles = 2;
            Assert.That(stride.Left, Is.EqualTo(stride.leftStance));
            Assert.That(stride.Cycles, Is.EqualTo(2));
        }

        [Test]
        public void 지지_중_수평만_고정하고_발을_들면_부드럽게_해제한다()
        {
            var type = typeof(ActorAnimator).Assembly.GetType("UPlayGround.Animation.StrideFoot", true);
            object foot = Activator.CreateInstance(type);
            var offset = type.GetMethod("Horizontal", BindingFlags.Public | BindingFlags.Instance);
            Vector3 At(float phase, Vector3 pos) => (Vector3)offset.Invoke(foot, new object[] { pos, phase, .4f, .1f });
            Assert.AreEqual(Vector3.zero, At(.01f, Vector3.zero));
            var v = new Vector3(.03f, .15f, .04f);
            Vector3 lockOffset = At(.3f, v);
            Assert.That(lockOffset.y, Is.Zero);
            Assert.That(lockOffset.magnitude, Is.EqualTo(.05f).Within(.00001f));
            Assert.That(At(.39f, v * 10f).magnitude, Is.EqualTo(.1f).Within(.00001f));
            Assert.That(At(.55f, v * 10f).magnitude, Is.EqualTo(.05f).Within(.00001f));
            Assert.AreEqual(Vector3.zero, At(.85f, v));
            Assert.AreEqual(Vector3.zero, At(1.05f, v * 3f));
        }

        [Test]
        public void 두_번째_걸음의_착지와_해제는_첫_걸음과_다를_수_있다()
        {
            var stride = new ActorAnimationMotionSet.Stride
            {
                stance = new Vector2(.25f, .20f), leftStance = new Vector2(.8f, .33f), cycles = 2,
                extra = new[] { new ActorAnimationMotionSet.Footfall
                    { left = new Vector2(.7f, .24f), right = new Vector2(.4f, .16f) } }
            };
            bool Planted(float time, bool left)
            {
                var c = stride.Contact(time, left);
                return Mathf.Repeat(c.x, 1) < c.y;
            }
            Assert.IsTrue(Planted(.26f, false));
            Assert.IsFalse(Planted(1.26f, false));
            Assert.IsTrue(Planted(1.55f, false));
            Assert.IsFalse(Planted(1.57f, false));
            Assert.IsTrue(Planted(1.12f, true));
            Assert.IsFalse(Planted(2.12f, true));
            Assert.IsTrue(Planted(2.26f, false));
            for (int i = 1; i < 20; i++)
            {
                float phase = i / 20f;
                float clip = stride.StartAtPhase(phase);
                Assert.That(stride.Contact(clip * 2, false).x, Is.EqualTo(phase).Within(.00001f));
            }
        }

        [Test]
        public void 보행_루프_이외의_슬롯과_공격_타임라인은_이어재생하지_않는다()
        {
            var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(Sword);
            var motion = set.GetMotionSet(MotionTags.Run);
            var method = typeof(ActorAnimator).GetMethod("CanContinueGait", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method);
            Assert.IsFalse((bool)method.Invoke(null, new object[] { MotionTags.Idle, motion }));
            Assert.IsFalse((bool)method.Invoke(null, new object[] { MotionTags.Run, null }));
            Assert.IsTrue((bool)method.Invoke(null, new object[] { MotionTags.Run, motion }));
        }

        [Test]
        public void 보행_슬롯의_클립과_보폭은_현재_원본과_일치한다()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:ActorAnimationMotionSet"))
            {
                var set = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(AssetDatabase.GUIDToAssetPath(guid));
                if (!set || set.slotStrides == null) continue;
                foreach (var value in set.slotStrides)
                {
                    var stride = set.GetStride(value.slot);
                    Assert.That(stride.speed, Is.GreaterThan(0f), set.name);
                    Assert.That(set.GetMotionSet(value.slot).motions[0].motionClip, Is.EqualTo(value.clip), set.name);
                    Assert.That(stride.stance.y, Is.InRange(0f, .7f), set.name);
                    Assert.That(stride.Left.y, Is.InRange(0f, .7f), set.name);
                    count++;
                }
            }
            TestContext.WriteLine($"슬롯별 보폭 {count}건");
        }
    }
}
