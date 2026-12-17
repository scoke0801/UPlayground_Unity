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
