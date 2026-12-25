using NUnit.Framework;
using UnityEngine;
using UPlayGround.MovementController;

namespace UPlayGround.AI.Tests
{
    /// <summary>보행자 간 통행 방향과 서로 다른 캡슐 크기를 검증한다.</summary>
    public sealed class NpcFootTrafficTests
    {
        [TestCase(false, false, -1f, true)]
        [TestCase(true, true, 1f, false)]
        [TestCase(false, true, 1f, true)]
        [TestCase(true, false, -1f, false)]
        public void 교차로에서_운반자가_우선이고_동급은_오른쪽에_양보한다(
            bool carrying, bool otherCarrying, float across, bool yield)
        {
            Assert.That(NpcFootTraffic.YieldsAtCrossing(carrying, otherCarrying, across), Is.EqualTo(yield));
            Assert.That(NpcFootTraffic.YieldsAtCrossing(otherCarrying, carrying, -across), Is.Not.EqualTo(yield));
        }

        [TestCase(.25f, .6f, .4f)]
        [TestCase(.5f, .5f, 0f)]
        [TestCase(.75f, .6f, -.5f)]
        public void 회피_접선이_두_캡슐의_반경을_확보한다(float self, float other, float lateral)
        {
            var offset = new Vector3(lateral, 0, 2f);
            var direction = NpcFootTraffic.PassDirection(Vector3.forward, Vector3.right, offset, self + other);
            Assert.That(direction.magnitude, Is.EqualTo(1f).Within(.0001f));
            Assert.That(direction.z, Is.Positive);
            Assert.That(Vector3.Cross(offset, direction).magnitude, Is.GreaterThan(self + other));
            Assert.That(direction.x * lateral, Is.LessThanOrEqualTo(0f));
        }

        [Test]
        public void 정면에서는_각자_오른쪽으로_피하고_막히면_반대쪽을_쓴다()
        {
            var a = NpcFootTraffic.PassDirection(Vector3.forward, Vector3.right, Vector3.forward * 2f, 1f);
            var b = NpcFootTraffic.PassDirection(Vector3.back, Vector3.left, Vector3.back * 2f, 1f);
            var alternate = NpcFootTraffic.PassDirection(Vector3.forward, Vector3.right, Vector3.forward * 2f, 1f, true);
            Assert.That(a.x, Is.Positive);
            Assert.That(b, Is.EqualTo(-a));
            Assert.That(alternate.x, Is.Negative);
        }

        [Test]
        public void 지나간_주민_때문에_후진하지_않는다()
        {
            var dir = NpcFootTraffic.PassDirection(Vector3.forward, Vector3.right, Vector3.back, 1f);
            Assert.That(dir, Is.EqualTo(Vector3.zero));
        }
    }
}
