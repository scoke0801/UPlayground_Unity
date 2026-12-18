using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.State;

namespace UPlayGround.Ability.Tests
{
    public sealed class PartyGroundMotionTests
    {
        [TestCase(true, .113f)]
        [TestCase(false, .722f)]
        public void 벽에_닿을_때_두_걸음_클립의_실측_착지보다_한_전환_앞서_시작한다(bool left, float expected)
        {
            var stride = new ActorAnimationMotionSet.Stride
            {
                cycles = 2, leftStance = new Vector2(.113f, .33f), stance = new Vector2(.722f, .28f)
            };
            float start = stride.BeforeContact(left, .16f);
            Assert.That(start, Is.InRange(0f, 1f));
            Assert.AreEqual(expected, Mathf.Repeat(start * stride.Cycles + .16f, stride.Cycles), .0001f);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 전력_출발과_약한_입력_경계에서_걸음이_반복_전환되지_않는다(int fps)
        {
            var method = typeof(PlayerGroundMoveState).GetMethod("ShouldWalk", BindingFlags.Static | BindingFlags.NonPublic);
            bool walking = false;
            bool Step(float requested, float speed, BaseMoveAnimType mode = BaseMoveAnimType.Run)
            {
                walking = (bool)method.Invoke(null, new object[] { mode, walking, requested, speed, 2f, 5f, 1.25f });
                return walking;
            }
            Assert.IsFalse(Step(5f, 0f));
            Assert.IsFalse(Step(1f, 4f));
            Assert.IsTrue(Step(1f, 1f));
            for (int i = 0; i < fps; i++)
                Assert.IsTrue(Step(i % 2 == 0 ? 1.95f : 2.05f, 2f));
            Assert.IsFalse(Step(2.51f, 2.5f));
            Assert.IsFalse(Step(1f, 1f, BaseMoveAnimType.Sprint));
            Assert.IsTrue(Step(5f, 5f, BaseMoveAnimType.Walk));
        }

        [Test]
        public void 벽과_경사면을_구분하고_벽에서_떨어지면_배율을_강제하지_않는다()
        {
            var method = typeof(global::UPlayGround.MovementController.ActorMovementController)
                .GetMethod("OpposesGroundMotion", BindingFlags.Static | BindingFlags.NonPublic);
            bool Blocked(Vector3 velocity, Vector3 normal) => (bool)method.Invoke(null,
                new object[] { velocity, normal.normalized, Vector3.up, 50f });
            Assert.IsTrue(Blocked(Vector3.forward, Vector3.back));
            Assert.IsTrue(Blocked(Vector3.forward + Vector3.right, Vector3.back));
            Assert.IsFalse(Blocked(Vector3.forward, Vector3.up + Vector3.back));
            Assert.IsFalse(Blocked(Vector3.forward, Vector3.down));
            Assert.IsFalse(Blocked(Vector3.forward, Vector3.right));
            Assert.IsFalse(Blocked(Vector3.forward, Vector3.forward));
            Assert.IsFalse(Blocked(Vector3.zero, Vector3.back));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 사선으로_벽을_밀면_달리기_반속을_피하고_이탈과_감속에는_실제_속도를_쓴다(int fps)
        {
            var method = typeof(PlayerGroundMoveState).GetMethod("ContactSpeed", BindingFlags.Static | BindingFlags.NonPublic);
            var choose = typeof(PlayerGroundMoveState).GetMethod("ShouldWalk", BindingFlags.Static | BindingFlags.NonPublic);
            float Pace(float speed, float input, float basis, float scale, bool blocked) =>
                (float)method.Invoke(null, new object[] { speed, input, basis, scale, blocked });
            bool walking = false;
            for (int i = 0; i < fps; i++)
            {
                float tangent = i % 2 == 0 ? 1.69f : 2.15f;
                walking = (bool)choose.Invoke(null,
                    new object[] { BaseMoveAnimType.Run, walking, tangent, tangent, 1.99f, 4.34f, 1.58f });
                Assert.IsTrue(walking);
                Assert.That(Pace(tangent, 6.5f, 1.99f, 1f, true), Is.InRange(1.99f, 2.15f));
            }
            Assert.AreEqual(4.34f, Pace(1.7f, 6.5f, 4.34f, 1f, true));
            Assert.AreEqual(1.7f, Pace(1.7f, 6.5f, 4.34f, 1f, false));
            Assert.AreEqual(.75f, Pace(.1f, 1.5f, 1.99f, .5f, true));
            Assert.AreEqual(0f, Pace(0f, 0f, 4.34f, 1f, true));
        }

        [Test]
        public void 발소리만_있는_보행은_연속_재생하고_지속_이벤트는_기존_계약을_따른다()
        {
            var source = AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(
                "Assets/10.Datas/Actor/Footsteps/Motions/Set_NoWeapon.asset");
            var original = source.GetMotionSet(MotionTags.Run);
            var method = typeof(ActorAnimator).GetMethod("CanContinueGait", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsTrue((bool)method.Invoke(null, new object[] { MotionTags.Run, original }));
            var clone = Object.Instantiate(source.GetMotionSetAsset(MotionTags.Run));
            try
            {
                clone.motionSet.motions[0].events[0].endTime += .1f;
                Assert.IsFalse((bool)method.Invoke(null, new object[] { MotionTags.Run, clone.motionSet }));
            }
            finally { Object.DestroyImmediate(clone); }
        }

        [Test]
        public void 발도하면_같은_달리기_슬롯의_소유자를_재검사한다()
        {
            var set = AssetDatabase.LoadAssetAtPath<PlayerActorAnimationMotionSet>(
                "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/UltimateRedesign/Bindings/Lian_PlayerMotions.asset");
            var body = new GameObject("발도 전환");
            body.SetActive(false);
            try
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var animator = body.AddComponent<PlayerActorAnimator>();
                var equipment = body.AddComponent<PlayerEquipment>();
                typeof(PlayerEquipment).GetField("_mainWeaponType", flags).SetValue(equipment, WeaponType.Staff);
                typeof(PlayerActorAnimator).GetField("_playerEquipment", flags).SetValue(animator, equipment);
                typeof(PlayerActorAnimator).GetField("_playerActorAnimationMotionSet", flags).SetValue(animator, set);
                typeof(ActorAnimator).GetField("_isPlayingMotionSet", flags).SetValue(animator, true);
                typeof(ActorAnimator).GetField("_lastPlayedSlot", flags).SetValue(animator, MotionTags.Run);
                var unarmed = set.GetMotionSetAsset(WeaponType.NoWeapon, MotionTags.Run);
                Assert.IsNotNull(unarmed);
                typeof(ActorAnimator).GetField("_currentMotionAsset", flags).SetValue(animator, unarmed);
                var source = typeof(PlayerActorAnimator).GetMethod("IsPlayingMoveSource", flags);
                Assert.IsTrue((bool)source.Invoke(animator, new object[] { MotionTags.Run }));
                typeof(PlayerEquipment).GetProperty("IsMainWeaponEquipped").SetValue(equipment, true);
                Assert.IsFalse((bool)source.Invoke(animator, new object[] { MotionTags.Run }));
                Assert.IsTrue(animator.HasMotion(MotionTags.Run, true));
                Assert.IsTrue(animator.HasMotion(MotionTags.Sprint, true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(body);
            }
        }
    }
}
