using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Animation;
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
