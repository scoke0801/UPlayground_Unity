using NUnit.Framework;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;

namespace UPlayGround.Combat.Tests
{
    /// <summary>방어 걷기 규칙의 기본값과 데이터 스위치를 확인한다.</summary>
    public sealed class GuardMoveRuleTests
    {
        [Test]
        public void 새_정책의_기본값은_제자리_방어와_여운_없음이다()
        {
            var policy = ScriptableObject.CreateInstance<PlayerExecutionPolicySO>();
            try
            {
                Assert.That(policy.guardMove.IsEnabled, Is.False);
                Assert.That(policy.attackPoseLinger, Is.False);
            }
            finally { Object.DestroyImmediate(policy); }
        }

        [Test]
        public void 수치를_남긴_채_끌_수_있다()
        {
            var rule = new PlayerExecutionPolicySO.GuardMoveRule { speed = 2f };
            Assert.That(rule.IsEnabled, Is.True);
            rule.disabled = true;
            Assert.That(rule.IsEnabled, Is.False);
        }

        [TestCase(1f, 0f, 1f)]
        [TestCase(-1f, 0f, 0.8f)]
        [TestCase(0f, 1f, 0.7f)]
        [TestCase(0f, -1f, 0.7f)]
        [TestCase(0.7071f, 0.7071f, 0.85f)]
        [TestCase(-0.7071f, 0.7071f, 0.75f)]
        public void 진행_방향에_맞는_속도_비율을_쓴다(float forward, float side, float expected)
        {
            var rule = new PlayerExecutionPolicySO.GuardMoveRule { speed = 2f, backwardRate = 0.8f, sideRate = 0.7f };
            Assert.That(rule.DirectionRate(forward, side), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void 비율을_정하지_않으면_모든_방향이_같은_속도다()
        {
            var rule = new PlayerExecutionPolicySO.GuardMoveRule { speed = 2f };
            Assert.That(rule.DirectionRate(-0.6f, 0.8f), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void 대체_세트의_실측을_다리_길이와_함께_물려받는다()
        {
            var weapon = ScriptableObject.CreateInstance<ActorAnimationMotionSet>();
            var middle = ScriptableObject.CreateInstance<ActorAnimationMotionSet>();
            var character = ScriptableObject.CreateInstance<ActorAnimationMotionSet>();
            try
            {
                weapon.referenceLegLength = 0.75f;
                weapon.walkStride = new ActorAnimationMotionSet.Stride { speed = 1.6f };
                middle.fallbackMotionSet = weapon;
                character.fallbackMotionSet = middle;

                Assert.That(character.GetInheritedStride(MotionTags.Walk, out float leg).speed, Is.EqualTo(1.6f));
                Assert.That(leg, Is.EqualTo(0.75f));
                Assert.That(character.GetInheritedStride(MotionTags.Run, out leg).speed, Is.Zero);
                Assert.That(leg, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(character);
                Object.DestroyImmediate(middle);
                Object.DestroyImmediate(weapon);
            }
        }
    }
}
