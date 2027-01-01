using NUnit.Framework;

namespace UPlayGround.Camera.Tests
{
    /// <summary>한 번의 명중으로 생기는 확대와 중단 시 복귀를 검증한다.</summary>
    public sealed class ContactFocusTests
    {
        [Test]
        public void 동시_피격은_첫_프레임부터_가장_큰_배율만_적용한다()
        {
            var manager = new CameraEffectManager(null);
            Assert.AreEqual(1f, manager.PlayHitFocus(1f, .15f));
            Assert.AreEqual(2f, manager.PlayHitFocus(3f, .15f));
            Assert.AreEqual(0f, manager.PlayHitFocus(1f, .15f));
            manager.PlayHitFocus(5f, 0f);
            Assert.That(manager.UpdateAndComputeState(0f).fovDelta, Is.EqualTo(-3f));
            manager.StopAll(true);
            Assert.That(manager.UpdateAndComputeState(0f).fovDelta, Is.Zero);
            Assert.IsFalse(manager.HasActiveEffects);
        }
    }
}
