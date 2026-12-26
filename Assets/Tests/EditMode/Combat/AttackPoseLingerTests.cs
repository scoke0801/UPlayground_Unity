using NUnit.Framework;
using UPlayGround.State;

namespace UPlayGround.Combat.Tests
{
    /// <summary>벤 자세의 여운이 콤보 창의 실제 시간을 바꾸지 않고, 입력이 오면 바로 풀리는지 확인한다.</summary>
    public sealed class AttackPoseLingerTests
    {
        private const float Start = 0.25f;
        private const float End = 0.42f;
        private const float Settle = 1.0125f;

        // 타임라인이 settle에 닿을 때까지 걸린 실제 시간을 돌려준다. inputAt이 음수면 입력하지 않는다.
        private static float Play(float step, float inputAt, out float slowest, out float fastest, out float slowAfterInput)
        {
            var linger = new AttackPoseLinger();
            linger.Begin(Start, End, Settle, 0.55f, 1.35f);
            float time = Start, real = 0f;
            slowest = 1f; fastest = 1f; slowAfterInput = 1f;
            while (time < Settle)
            {
                bool input = inputAt >= 0f && real >= inputAt;
                float rate = linger.Step(time, input);
                slowest = UnityEngine.Mathf.Min(slowest, rate);
                fastest = UnityEngine.Mathf.Max(fastest, rate);
                if (input) slowAfterInput = UnityEngine.Mathf.Min(slowAfterInput, rate);
                time += step * rate;
                real += step;
            }
            return real;
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 120f)]
        public void 입력이_없으면_느려졌다가_콤보창이_원래_시각에_닫힌다(float step)
        {
            float real = Play(step, -1f, out float slowest, out float fastest, out _);
            Assert.That(slowest, Is.EqualTo(0.55f).Within(0.001f));
            Assert.That(fastest, Is.LessThanOrEqualTo(1.35f));
            Assert.That(real, Is.EqualTo(Settle - Start).Within(step * 1.5f));
        }

        [Test]
        public void 입력이_들어온_프레임부터_느려지지_않고_창_시각도_그대로다()
        {
            const float step = 1f / 60f;
            float real = Play(step, 0.1f, out _, out _, out float slowAfterInput);
            Assert.That(slowAfterInput, Is.GreaterThanOrEqualTo(1f));
            Assert.That(real, Is.EqualTo(Settle - Start).Within(step * 1.5f));
        }

        [Test]
        public void 처음부터_입력하면_한_번도_느려지지_않는다()
        {
            Play(1f / 60f, 0f, out float slowest, out float fastest, out _);
            Assert.That(slowest, Is.EqualTo(1f));
            Assert.That(fastest, Is.EqualTo(1f));
        }

        [Test]
        public void 한_번_풀린_여운은_입력을_떼도_다시_느려지지_않는다()
        {
            var linger = new AttackPoseLinger();
            linger.Begin(Start, End, Settle, 0.55f, 1.35f);
            linger.Step(Start, false);
            linger.Step(Start + 0.01f, true);
            Assert.That(linger.Step(Start + 0.02f, false), Is.GreaterThanOrEqualTo(1f));
        }

        [Test]
        public void 되갚을_시간이_모자라면_여운을_줄인다()
        {
            var linger = new AttackPoseLinger();
            linger.Begin(0f, 0.9f, 1f, 0.5f, 1.25f);
            float time = 0f, real = 0f;
            while (time < 1f) { time += linger.Step(time, false) / 120f; real += 1f / 120f; }
            Assert.That(real, Is.EqualTo(1f).Within(0.02f));
        }

        [TestCase(1f, 1.35f)]
        [TestCase(0.55f, 1f)]
        public void 배율이_꺼진_값이면_시작하지_않는다(float lingerRate, float catchUpRate)
        {
            var linger = new AttackPoseLinger();
            linger.Begin(Start, End, Settle, lingerRate, catchUpRate);
            Assert.That(linger.IsActive, Is.False);
            Assert.That(linger.Step(Start, false), Is.EqualTo(1f));
        }
    }
}
