using NUnit.Framework;
using UnityEngine;
using UPlayGround.State;

namespace UPlayGround.Movement.Tests
{
    /// <summary>낙하 높이 추적과 피해 구간의 회귀를 확인한다.</summary>
    public sealed class PlayerFallTests
    {
        private const float Teleport = 5f;
        private PlayerFallTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _tracker = default;
            Step(10f, true, FallTrackingMode.Track);
        }

        [Test]
        public void 점프후_낙하높이는_최고점에서_잰다()
        {
            Step(12f, false, FallTrackingMode.Track);
            Step(8f, false, FallTrackingMode.Track);
            Assert.AreEqual(8f, Step(4f, true, FallTrackingMode.Track).LandedHeight, 0.001f);
        }

        [Test]
        public void 능력으로_얻은_고도는_천장에_막혀도_낙하높이에서_뺀다()
        {
            Step(14f, false, FallTrackingMode.Hold);
            Step(18f, false, FallTrackingMode.Hold);
            Step(18f, false, FallTrackingMode.Track);
            Step(14f, false, FallTrackingMode.Track);
            Assert.AreEqual(0f, Step(10f, true, FallTrackingMode.Track).LandedHeight, 0.001f);
        }

        [Test]
        public void 활공을_놓치면_놓은_높이부터_다시_잰다()
        {
            Step(14f, false, FallTrackingMode.Hold);
            Step(18f, false, FallTrackingMode.Reset);
            Step(16f, false, FallTrackingMode.Reset);
            Step(12f, false, FallTrackingMode.Track);
            Step(8f, false, FallTrackingMode.Track);
            Assert.AreEqual(10f, Step(6f, true, FallTrackingMode.Track).LandedHeight, 0.001f);
        }

        [Test]
        public void 순간이동은_낙하로_세지_않는다()
        {
            Step(11f, false, FallTrackingMode.Track);
            FallStep teleported = Step(-40f, false, FallTrackingMode.Track);
            Assert.IsTrue(teleported.IsTeleported);
            Assert.AreEqual(0f, Step(-40f, true, FallTrackingMode.Track).LandedHeight);
        }

        [Test]
        public void 같은_높이의_순간이동도_감지한다() =>
            Assert.IsTrue(_tracker.Step(new Vector3(100f, 10f, 0f), true, FallTrackingMode.Track, Teleport)
                .IsTeleported);

        [TestCase(8f, FallSeverity.None)]
        [TestCase(8.1f, FallSeverity.Damage)]
        [TestCase(22f, FallSeverity.Fatal)]
        public void 높이에_따라_결과가_갈린다(float height, FallSeverity expected) =>
            Assert.AreEqual(expected, PlayerFallRules.Classify(height, 8f, 22f));

        [TestCase(5f, 0f)]
        [TestCase(15f, 0.3f)]
        [TestCase(22f, 0.5f)]
        public void 피해는_안전과_치명_사이에서_선형이다(float height, float expected) =>
            Assert.AreEqual(expected, PlayerFallRules.ResolveDamageRatio(height, 8f, 22f, 0.1f, 0.5f), 0.001f);

        private FallStep Step(float y, bool isGrounded, FallTrackingMode mode) =>
            _tracker.Step(new Vector3(0f, y, 0f), isGrounded, mode, Teleport);
    }
}
