using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components.LivingWorld;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using UPlayGround.MovementController;
using UPlayGround.State;

namespace UPlayGround.Ability.Tests
{
    public sealed class NpcGroundMotionTests
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _body;
        private ActorAnimator _animator;
        private ActorAnimationMotionSet _set;

        [SetUp]
        public void SetUp()
        {
            _body = new GameObject("주민 이동 검사");
            _body.SetActive(false);
            _animator = _body.AddComponent<ActorAnimator>();
            _set = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ActorAnimationMotionSet>(
                "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/MotionSet_Npc_Male.asset"));
            typeof(ActorAnimator).GetField("_motionSet", Fields).SetValue(_animator, _set);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_body);
            UnityEngine.Object.DestroyImmediate(_set);
        }

        [Test]
        public void 대화_뒷걸음에_전진_슬롯을_사용하지_않는다()
        {
            var method = typeof(NpcTalkState).GetMethod("ResolveStepMotion", BindingFlags.NonPublic | BindingFlags.Static);
            GameplayTag Resolve(bool forward) => (GameplayTag)method.Invoke(null, new object[] { _animator, forward });
            var slots = (IDictionary)typeof(ActorAnimationMotionSet).GetField("motionSlots").GetValue(_set);
            _set.fallbackMotionSet = null;
            Assert.That(Resolve(false), Is.EqualTo(MotionTags.Walk_B));
            slots[MotionTags.Run_B] = slots[MotionTags.Walk_B];
            slots.Remove(MotionTags.Walk_B);
            Assert.That(Resolve(false), Is.EqualTo(MotionTags.Run_B));
            slots.Remove(MotionTags.Run_B);
            Assert.That(Resolve(false), Is.EqualTo(default(GameplayTag)));
            Assert.That(Resolve(true), Is.EqualTo(MotionTags.Walk));
        }

        [Test]
        public void 일과_운반은_태그와_실제_클립이_일치할_때만_전용_보폭을_쓴다()
        {
            Assert.That(GameplayTagRegistry.TryResolve("Motion.Locomotion.Walk.Carry", out var slot), Is.True);
            Assert.That(slot, Is.EqualTo(MotionTags.Walk_Carry));
            Assert.That(slot.IsChildOf(MotionTags.Walk), Is.True);
            var carry = _set.GetMotionSetAsset(slot);
            var walk = _set.GetMotionSetAsset(MotionTags.Walk);
            Assert.That(carry, Is.Not.Null.And.Not.SameAs(walk));
            Assert.That(_set.GetStride(slot).speed, Is.Positive);

            // NpcActor의 필수 Collider는 추상형이므로 실제 프리팹과 같은 캡슐을 먼저 제공한다.
            _body.AddComponent<CapsuleCollider>();
            var controller = _body.AddComponent<NpcMovementController>();
            var actor = _body.AddComponent(typeof(GameActor).Assembly.GetType("UPlayGround.NpcActor", true));
            Assert.That(actor, Is.Not.Null);
            typeof(GameActor).GetField("_animator", Fields).SetValue(actor, _animator);
            var routine = _body.AddComponent<NpcRoutine>();
            var state = new NpcRoutineState(controller, routine);
            typeof(GameActorState).GetField("gameActor", Fields).SetValue(state, actor);
            var resolve = typeof(NpcRoutineState).GetMethod("ResolveTravelSlot", Fields);
            GameplayTag Resolve() => (GameplayTag)resolve.Invoke(state, null);

            var target = new GameObject("운반 작업점 검사");
            try
            {
                var point = target.AddComponent<NpcWorkPoint>();
                typeof(NpcWorkPoint).GetField("_pointId", Fields).SetValue(point, "carry.test.point");
                typeof(NpcWorkPoint).GetField("_mapId", Fields).SetValue(point, "carry.test");
                typeof(NpcRoutine).GetField("_mapId", Fields).SetValue(routine, "carry.test");
                var step = new NpcRoutine.Step { point = point, travelMotion = carry };
                Assert.That(Resolve(), Is.EqualTo(MotionTags.Walk));
                Assert.That(typeof(NpcRoutine).GetMethod("TryReserve", Fields).Invoke(routine, new object[] { step }), Is.True);
                // 체형을 아직 초기화하지 못한 경우에 전용 모션을 일반 보폭으로 덮지 않는다.
                Assert.That(Resolve().IsValid(), Is.False);
                typeof(ActorAnimator).GetField("_legLength", Fields).SetValue(_animator, _set.referenceLegLength);
                Assert.That(Resolve(), Is.EqualTo(slot));
                step.travelMotion = walk;
                Assert.That(Resolve().IsValid(), Is.False);
                step.travelMotion = null;
                Assert.That(Resolve(), Is.EqualTo(MotionTags.Walk));
            }
            finally { UnityEngine.Object.DestroyImmediate(target); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void 발_고정이_없어도_재생_중인_지상_보행에만_보폭을_반영한다(bool run)
        {
            var controller = _body.AddComponent<NpcMovementController>();
            var motorField = typeof(GameActorState).GetField("motor", Fields);
            var motor = _body.AddComponent(motorField.FieldType);
            var actor = _body.AddComponent(typeof(GameActor).Assembly.GetType("UPlayGround.NpcActor", true));
            typeof(GameActor).GetField("_animator", Fields).SetValue(actor, _animator);
            var state = new NpcTalkState(controller);
            typeof(GameActorState).GetField("gameActor", Fields).SetValue(state, actor);
            motorField.SetValue(state, motor);
            var slot = run ? MotionTags.Run : MotionTags.Walk;
            _set.slotStrides = null;
            _set.referenceLegLength = 0f;
            _set.maxStrideRate = 1.25f;
            _set.walkStride = new ActorAnimationMotionSet.Stride { speed = 2f };
            _set.runStride = new ActorAnimationMotionSet.Stride { speed = 4f };
            typeof(ActorAnimator).GetField("_isPlayingMotionSet", Fields).SetValue(_animator, true);
            var playing = typeof(ActorAnimator).GetField("_lastPlayedSlot", Fields);
            var rate = typeof(ActorAnimator).GetField("_strideRate", Fields);
            var method = typeof(NpcActorState).GetMethod("MatchTravel", Fields);
            float Match()
            {
                method.Invoke(state, new object[] { slot });
                return (float)rate.GetValue(_animator);
            }
            var velocity = motor.GetType().GetField("BaseVelocity");
            velocity.SetValue(motor, Vector3.forward * (run ? 2f : 1f));
            playing.SetValue(_animator, slot);
            Assert.That(Match(), Is.EqualTo(1f));
            var grounding = motor.GetType().GetField("GroundingStatus");
            var status = grounding.GetValue(motor);
            status.GetType().GetField("IsStableOnGround").SetValue(status, true);
            grounding.SetValue(motor, status);
            playing.SetValue(_animator, default(GameplayTag));
            Assert.That(Match(), Is.EqualTo(1f));
            playing.SetValue(_animator, slot);
            Assert.That(Match(), Is.EqualTo(0.5f));
            velocity.SetValue(motor, Vector3.forward * 7f);
            Assert.That(Match(), Is.EqualTo(1.25f));
        }
    }
}
