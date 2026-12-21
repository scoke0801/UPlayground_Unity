using NUnit.Framework;
using UPlayGround.Components;

namespace UPlayGround.AI.Tests
{
    public sealed class EnemyAggroPolicyTests
    {
        [TestCase(2, 0, true)]
        [TestCase(2, 1, false)]
        [TestCase(1, 1, false)]
        [TestCase(3, 1, true)]
        public void 추격자가_이동해도_쏠림만_반대로_바뀌면_유지한다(int current, int other, bool change)
        {
            Assert.AreEqual(change, EnemyAggroPolicy.CanRedistribute(current, other));
        }

        [TestCase(2, 1, 0)]
        [TestCase(3, 0, 0)]
        [TestCase(3, 1, 8)]
        [TestCase(4, 2, 16)]
        public void 대규모_교전에서만_이미_붙은_아군_수만큼_분산한다(int monsters, int engaged, int cost)
        {
            Assert.AreEqual(cost, EnemyAggroPolicy.CrowdCost(monsters, 3, engaged, 8));
        }

        [Test]
        public void 직접_감지한_타겟은_추적_반경을_벗어나면_해제한다()
        {
            Assert.That(Evaluate(targetDistance: 15.1f), Is.True);
        }

        [Test]
        public void 외부_경보_타겟은_유예시간_동안_먼_거리에서도_유지한다()
        {
            Assert.That(Evaluate(targetDistance: 40f, external: true, externalElapsed: 5f), Is.False);
            Assert.That(Evaluate(targetDistance: 40f, external: true, externalElapsed: 6.1f), Is.True);
        }

        [Test]
        public void 시야_상실은_유예시간_후_해제한다()
        {
            Assert.That(Evaluate(hasLineOfSight: false, lostSightElapsed: 2.9f), Is.False);
            Assert.That(Evaluate(hasLineOfSight: false, lostSightElapsed: 3.1f), Is.True);
        }

        [Test]
        public void 스폰_앵커_추격_한계를_넘으면_즉시_해제한다()
        {
            Assert.That(Evaluate(distanceFromAnchor: 30.1f), Is.True);
        }

        private static bool Evaluate(
            float targetDistance = 5f,
            float distanceFromAnchor = 5f,
            bool external = false,
            float externalElapsed = 0f,
            bool hasLineOfSight = true,
            float lostSightElapsed = 0f)
        {
            return EnemyAggroPolicy.ShouldLoseTarget(
                targetAlive: true,
                targetDistance,
                distanceFromAnchor,
                external,
                externalElapsed,
                hasLineOfSight,
                lostSightElapsed,
                lostTargetRadius: 15f,
                maxChaseDistanceFromAnchor: 30f,
                externalTargetMaxDuration: 6f,
                lostSightGraceDuration: 3f);
        }
    }
}
