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
        public void 급반전은_속도가_상쇄돼도_발을_떼고_정면_감속과_무입력은_보존한다(int fps)
        {
            var method = typeof(PlayerGroundMoveState).GetMethod("TurnSpeed", BindingFlags.Static | BindingFlags.NonPublic);
            float Choose(float speed, float requested, Vector3 forward, Vector3 look) =>
                (float)method.Invoke(null, new object[] { speed, requested, forward, look });

            Vector3 body = Vector3.forward;
            Assert.AreEqual(6.5f, Choose(.15f, 6.5f, body, Vector3.back));
            Assert.AreEqual(.75f, Choose(.15f, .75f, body, Vector3.left));
            Assert.AreEqual(.15f, Choose(.15f, 6.5f, body, body));
            Assert.AreEqual(.15f, Choose(.15f, 0f, body, Vector3.back));
            Assert.AreEqual(.15f, Choose(.15f, 6.5f, body, Vector3.zero));
            float prior = 6.5f;
            for (int i = 1; i <= fps; ++i)
            {
                body = Quaternion.AngleAxis(180f * i / fps, Vector3.up) * Vector3.forward;
                float speed = Choose(.15f, 6.5f, body, Vector3.back);
                Assert.That(speed, Is.InRange(.15f, prior));
                prior = speed;
            }
            Assert.AreEqual(.15f, prior);
        }

        [TestCase(-.19f, -.10f, -.10f)]
        [TestCase(-.06f, -.10f, -.06f)]
        [TestCase(-.08f, .02f, -.08f)]
        public void 밑창이_닿을_때만_발목에서_발끝까지_길이를_유지하며_든다(float height, float floor, float expected)
        {
            var method = typeof(FootIKController).GetMethod("SoleRotation", BindingFlags.Static | BindingFlags.NonPublic);
            var offset = new Vector3(.05f, height, .12f);
            var rotation = (Quaternion)method.Invoke(null, new object[] { offset, floor });
            var result = rotation * offset;
            Assert.That(result.y, Is.EqualTo(expected).Within(.0001f));
            Assert.That(result.magnitude, Is.EqualTo(offset.magnitude).Within(.0001f));
        }

        [TestCase(-.03f, .13f, 1f)]
        [TestCase(.03f, .12f, .75f)]
        [TestCase(.13f, .12f, 0f)]
        [TestCase(-.13f, 0f, 0f)]
        public void 계단에_닿는_발끝만_발목과_별도로_편다(float clearance, float drop, float expected)
        {
            var method = typeof(FootIKController).GetMethod("ToeWeight", BindingFlags.Static | BindingFlags.NonPublic);
            float actual = (float)method.Invoke(null, new object[] { clearance, drop });
            Assert.That(actual, Is.EqualTo(expected).Within(.0001f));
        }

        [TestCase(0f, 0f, 0f)]
        [TestCase(.18f, 0f, .18f)]
        [TestCase(-.18f, 0f, 0f)]
        [TestCase(.41f, 0f, 0f)]
        [TestCase(.04f, .04f, 0f)]
        [TestCase(.22f, .04f, .18f)]
        public void 발끝_단차에서_경사분과_넘을_수_없는_높이를_제외한다(float toe, float rise, float expected)
        {
            var method = typeof(FootIKController).GetMethod("SupportHeight", BindingFlags.Static | BindingFlags.NonPublic);
            var offset = Vector3.forward * .16f;
            var normal = new Vector3(0f, offset.z, -rise).normalized;
            var result = method.Invoke(null, new object[] { 2f, 2f + toe, offset, normal, .4f });
            Assert.That((float)result, Is.EqualTo(2f + expected).Within(.0001f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 급강하_착지에서_공중_높이를_버리고_내려가는_계단은_보간한다(int fps)
        {
            var method = typeof(FootIKController).GetMethod("TrackFootHeight", BindingFlags.Static | BindingFlags.NonPublic);
            float blend = 1f - Mathf.Exp(-12f / fps);
            float Track(float previous, float target, bool hit) =>
                (float)method.Invoke(null, new object[] { previous, target, blend, hit, 36.58f });

            float airborne = Track(49.08f, 39.08f, false);
            Assert.That(airborne, Is.GreaterThan(39.08f));
            Assert.AreEqual(36.08f, Track(airborne, 36.08f, true));
            Assert.AreEqual(Mathf.Lerp(36.28f, 36.08f, blend), Track(36.28f, 36.08f, true));
        }

        [TestCase(.04f, .26f, .08f, .26f, 1f)]
        [TestCase(.34f, .26f, .08f, .26f, .3f)]
        [TestCase(.34f, .08f, .26f, .26f, .3f)]
        public void 상승_디딤면에_발이_묻힐_때만_무게를_즉시_적용한다(
            float ankle, float target, float filtered, float height, float weight)
        {
            var method = typeof(FootIKController).GetMethod("ClearFloor", BindingFlags.Static | BindingFlags.NonPublic);
            var args = new object[] { ankle, target, filtered, .3f };
            method.Invoke(null, args);
            Assert.AreEqual(height, (float)args[2], .0001f);
            Assert.AreEqual(weight, (float)args[3], .0001f);
        }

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

        [TestCase(6.5f, 10f, .02f)]
        [TestCase(1.5f, 10f, .02f)]
        [TestCase(6.5f, 15f, .01f)]
        [TestCase(6.5f, 0f, .02f)]
        public void 벽_앞_첫_입력은_첫_물리_스텝_이동만큼만_멀리_검사한다(float speed, float sharpness, float dt)
        {
            var method = typeof(global::UPlayGround.MovementController.PlayerMovementController)
                .GetMethod("StartProbeDistance", BindingFlags.Static | BindingFlags.NonPublic);
            float Distance(float v) => (float)method.Invoke(null, new object[] { v, sharpness, dt });
            float start = Distance(0f);
            float first = Mathf.Lerp(0f, speed, 1f - Mathf.Exp(-sharpness * dt)) * dt;
            Assert.That(Distance(speed), Is.EqualTo(start + first).Within(.000001f));
            if (sharpness == 10f && speed > 6f)
                Assert.That(Distance(speed), Is.InRange(.04f, .06f));
        }

        [Test]
        public void 벽_앞_재출발은_접선_입력만_남기고_경사와_이탈은_보존한다()
        {
            var method = typeof(global::UPlayGround.MovementController.PlayerMovementController)
                .GetMethod("ProjectStartOnWall", BindingFlags.Static | BindingFlags.NonPublic);
            void Check(Vector3 input, Vector3 normal, bool blocked, Vector3 expected)
            {
                var args = new object[] { input, normal.normalized, Vector3.up, 50f };
                Assert.AreEqual(blocked, method.Invoke(null, args));
                Assert.Less(Vector3.Distance(expected, (Vector3)args[0]), .0001f);
            }
            var diagonal = new Vector3(.26f, 0f, .966f);
            Check(Vector3.forward, Vector3.back, true, Vector3.zero);
            Check(diagonal, Vector3.back, true, Vector3.right * .26f);
            Check(diagonal, Vector3.up + Vector3.back, false, diagonal);
            Check(-diagonal, Vector3.back, false, -diagonal);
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
