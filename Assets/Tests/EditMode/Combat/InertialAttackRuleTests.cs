using NUnit.Framework;
using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Combat;

namespace UPlayGround.Tests.Combat
{
    public sealed class InertialAttackRuleTests
    {
        private MotionSetAsset _a, _b, _other;

        [SetUp]
        public void SetUp()
        {
            _a = ScriptableObject.CreateInstance<MotionSetAsset>();
            _b = ScriptableObject.CreateInstance<MotionSetAsset>();
            _other = ScriptableObject.CreateInstance<MotionSetAsset>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
            Object.DestroyImmediate(_other);
        }

        [Test]
        public void 새로_만든_정책은_관성_전환을_쓰지_않는다()
        {
            var rule = new PlayerExecutionPolicySO.InertialAttackRule();
            rule.motions.Add(_a);
            rule.motions.Add(_b);
            Assert.That(rule.Connects(_a, _b), Is.False);
        }

        [Test]
        public void 앞뒤_모션이_모두_목록에_있을_때만_잇는다()
        {
            var rule = new PlayerExecutionPolicySO.InertialAttackRule { enabled = true };
            rule.motions.Add(_a);
            rule.motions.Add(_b);
            Assert.That(rule.Connects(_a, _b), Is.True);
            Assert.That(rule.Connects(_a, _other), Is.False);
            Assert.That(rule.Connects(_other, _b), Is.False);
            Assert.That(rule.Connects(null, _b), Is.False);
            Assert.That(rule.Connects(_a, _a), Is.False, "같은 모션을 다시 시작하는 것은 기존 경로가 맡는다");
        }
    }
}
