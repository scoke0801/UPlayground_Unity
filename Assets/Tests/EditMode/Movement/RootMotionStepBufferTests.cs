using NUnit.Framework;
using UnityEngine;
using UPlayGround.Animation;

namespace UPlayGround.Movement.Tests
{
    public class RootMotionStepBufferTests
    {
        [Test]
        public void BeginStep_여러Animator델타를합산하고_한번만소비한다()
        {
            var buffer = RootMotionStepBuffer.Create();
            buffer.Accumulate(Vector3.right, Quaternion.Euler(0f, 30f, 0f));
            buffer.Accumulate(Vector3.forward * 2f, Quaternion.Euler(0f, 15f, 0f));

            buffer.BeginStep();

            Assert.That(buffer.StepPosition, Is.EqualTo(new Vector3(1f, 0f, 2f)));
            Assert.That(Quaternion.Angle(buffer.StepRotation, Quaternion.Euler(0f, 45f, 0f)),
                Is.LessThan(0.01f));

            buffer.EndStep();
            buffer.BeginStep();
            Assert.That(buffer.StepPosition, Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(buffer.StepRotation, Quaternion.identity), Is.LessThan(0.01f));
        }

        [Test]
        public void ConsumePending_잔류소비자는_같은델타를재사용하지않는다()
        {
            var buffer = RootMotionStepBuffer.Create();
            buffer.Accumulate(Vector3.up * 3f, Quaternion.Euler(10f, 0f, 0f));

            buffer.ConsumePending(out Vector3 firstPosition, out Quaternion firstRotation);
            buffer.ConsumePending(out Vector3 secondPosition, out Quaternion secondRotation);

            Assert.That(firstPosition, Is.EqualTo(Vector3.up * 3f));
            Assert.That(Quaternion.Angle(firstRotation, Quaternion.Euler(10f, 0f, 0f)),
                Is.LessThan(0.01f));
            Assert.That(secondPosition, Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(secondRotation, Quaternion.identity), Is.LessThan(0.01f));
        }

        [Test]
        public void Flush_대기중델타와활성스텝을모두제거한다()
        {
            var buffer = RootMotionStepBuffer.Create();
            buffer.Accumulate(Vector3.one, Quaternion.Euler(0f, 90f, 0f), 0.03f);
            buffer.BeginStep();
            buffer.Accumulate(Vector3.right, Quaternion.Euler(0f, 30f, 0f), 0.01f);

            buffer.Flush();

            Assert.That(buffer.PendingDuration, Is.Zero);
            Assert.That(buffer.StepDuration, Is.Zero);

            Assert.That(buffer.PendingPosition, Is.EqualTo(Vector3.zero));
            Assert.That(buffer.StepPosition, Is.EqualTo(Vector3.zero));
            Assert.That(Quaternion.Angle(buffer.PendingRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(buffer.StepRotation, Quaternion.identity), Is.LessThan(0.01f));
        }

        [Test]
        public void 평가시간은_받은위치와_같은단계에서_소비한다()
        {
            var buffer = RootMotionStepBuffer.Create();
            buffer.Accumulate(Vector3.right, Quaternion.identity, 0.01f);
            buffer.Accumulate(Vector3.forward, Quaternion.identity, 0.03f);
            buffer.BeginStep();

            Assert.That(buffer.StepDuration, Is.EqualTo(0.04f).Within(0.000001f));
            Assert.That(buffer.PendingDuration, Is.Zero);
            buffer.Accumulate(Vector3.left, Quaternion.identity, 0.02f);
            buffer.EndStep();
            Assert.That(buffer.StepDuration, Is.Zero);
            Assert.That(buffer.PendingDuration, Is.EqualTo(0.02f));
            buffer.ConsumePending(out _, out _);
            buffer.BeginStep();
            Assert.That(buffer.StepDuration, Is.Zero);
        }

        [TestCase(24, 50)]
        [TestCase(30, 50)]
        [TestCase(30, 60)]
        [TestCase(60, 50)]
        [TestCase(120, 50)]
        public void 구르기는_한번의_평가를_여러_물리스텝에_나누고_총거리를_보존한다(int fps, int hz)
        {
            var buffer = RootMotionStepBuffer.Create();
            var travel = new RootMotionStepDistributor();
            var direction = new Vector3(1f, 0f, -2f);
            Vector3 total = Vector3.zero;
            int tick = 0;
            for (int frame = 1; frame <= fps; frame++)
            {
                buffer.Accumulate(direction / fps, Quaternion.identity, 1f / fps);
                while (tick < frame * hz / fps)
                {
                    buffer.BeginStep();
                    var step = travel.Consume(buffer.StepPosition, buffer.StepDuration, 1f / hz);
                    Assert.That(Vector3.Dot(step, direction), Is.GreaterThan(0f));
                    Assert.That(step.magnitude, Is.LessThanOrEqualTo(direction.magnitude / hz + 0.00001f));
                    total += step;
                    buffer.EndStep();
                    ++tick;
                }
            }
            Assert.That(tick, Is.EqualTo(hz));
            Assert.That((total - direction).magnitude, Is.LessThan(0.00001f));
            Assert.That(travel.Consume(Vector3.zero, 0f, 1f / hz).magnitude, Is.LessThan(0.00001f));
        }

        [Test]
        public void 일시정지는_잔량을_보존하고_구르기_재진입은_이전_잔량을_버린다()
        {
            var travel = new RootMotionStepDistributor();
            Assert.That(travel.Consume(Vector3.back, 0.04f, 0f), Is.EqualTo(Vector3.zero));
            Assert.That(travel.Consume(Vector3.zero, 0f, 0.02f), Is.EqualTo(Vector3.back * 0.5f));
            travel = default;
            Assert.That(travel.Consume(Vector3.left, 0f, 0.02f), Is.EqualTo(Vector3.left));
            Assert.That(travel.Consume(Vector3.zero, 0f, 0.02f), Is.EqualTo(Vector3.zero));
        }
    }
}
