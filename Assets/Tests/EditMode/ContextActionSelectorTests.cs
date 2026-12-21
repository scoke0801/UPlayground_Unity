using NUnit.Framework;
using UPlayGround.Core.Input;
using Kind = UPlayGround.Core.Input.ContextActionKind;

namespace UPlayGround.Core.Tests
{
    public sealed class ContextActionSelectorTests
    {
        private readonly ContextActionRules _rules = new();

        private static int Mask(params Kind[] kinds)
        {
            int mask = 0;
            foreach (var kind in kinds) mask |= ContextActionSelector.Bit(kind);
            return mask;
        }

        private Kind Step(ContextActionSelector selector, int mask, bool held = false, float crisis = 1f,
            float delta = .02f) => selector.Update(mask, held, crisis, delta, _rules);

        [Test]
        public void 연계는_구조_다음이며_줍기보다_앞선다()
        {
            Assert.That(Step(new(), Mask(Kind.LinkBreak, Kind.Revive)), Is.EqualTo(Kind.Revive));
            Assert.That(Step(new(), Mask(Kind.LinkBreak, Kind.Pickup)), Is.EqualTo(Kind.LinkBreak));
        }

        [Test]
        public void 브레이크_구조_대화_줍기_순서로_고른다()
        {
            var selector = new ContextActionSelector();
            Assert.That(Step(selector, Mask(Kind.Break, Kind.Revive, Kind.Pickup, Kind.Interact)), Is.EqualTo(Kind.Break));
            selector.Reset();
            Assert.That(Step(selector, Mask(Kind.Revive, Kind.Pickup, Kind.Interact)), Is.EqualTo(Kind.Revive));
            selector.Reset();
            Assert.That(Step(selector, Mask(Kind.Pickup, Kind.Interact)), Is.EqualTo(Kind.Interact));
            Assert.That(Step(selector, Mask(Kind.Pickup), delta: .2f), Is.EqualTo(Kind.Pickup));
        }

        [Test]
        public void 전멸_직전에는_구조가_앞선다()
        {
            var selector = new ContextActionSelector();
            Assert.That(Step(selector, Mask(Kind.Break, Kind.Revive), crisis: .2f), Is.EqualTo(Kind.Revive));
        }

        [Test]
        public void 길게_구조하는_중에는_브레이크가_버튼을_뺏지_않는다()
        {
            var selector = new ContextActionSelector();
            Step(selector, Mask(Kind.Revive));
            Step(selector, Mask(Kind.Revive), held: true);
            Assert.That(Step(selector, Mask(Kind.Revive, Kind.Break), held: true), Is.EqualTo(Kind.Revive));
            Assert.That(Step(selector, Mask(Kind.Revive, Kind.Break)), Is.EqualTo(Kind.Break));
        }

        [Test]
        public void 브레이크에_쓴_입력은_뗄_때까지_구조에_쓰이지_않는다()
        {
            var selector = new ContextActionSelector();
            Step(selector, Mask(Kind.Break, Kind.Revive));
            Step(selector, Mask(Kind.Break, Kind.Revive), held: true);
            Assert.That(Step(selector, Mask(Kind.Revive), held: true, delta: 1f), Is.EqualTo(Kind.None));
            Assert.That(Step(selector, Mask(Kind.Revive)), Is.EqualTo(Kind.Revive));
        }

        [Test]
        public void 누른_순간에_보이던_행동이_소유한다()
        {
            var selector = new ContextActionSelector();
            Step(selector, Mask(Kind.Interact));
            Assert.That(Step(selector, Mask(Kind.Interact, Kind.Break), held: true), Is.EqualTo(Kind.Interact));
        }

        [Test]
        public void 후보가_잠깐_사라지면_낮은_순위로_바로_바꾸지_않는다()
        {
            var selector = new ContextActionSelector();
            Step(selector, Mask(Kind.Break, Kind.Interact));
            Assert.That(Step(selector, Mask(Kind.Interact), delta: .1f), Is.EqualTo(Kind.Break));
            Assert.That(Step(selector, Mask(Kind.Interact), delta: .1f), Is.EqualTo(Kind.Interact));
        }

        [Test]
        public void 빈손으로_누른_채_다가가면_새_후보를_받는다()
        {
            var selector = new ContextActionSelector();
            Step(selector, 0, held: true);
            Assert.That(Step(selector, Mask(Kind.Revive), held: true), Is.EqualTo(Kind.Revive));
            Assert.That(Step(selector, Mask(Kind.Revive, Kind.Break), held: true), Is.EqualTo(Kind.Revive));
        }
    }
}
