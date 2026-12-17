using NUnit.Framework;
using UPlayGround.Data.Story;

namespace UPlayGround.FlowGraph.Tests
{
    /// <summary>호송 대상의 따라가기·기다리기·복귀 판정 규칙을 검사한다.</summary>
    public sealed class EscortFollowPolicyTests
    {
        private const float Start = 6f;
        private const float Stop = 2.5f;
        private const float Abandon = 40f;

        private static EscortAction Decide(float distance, bool wasFollowing)
            => EscortFollowPolicy.Decide(distance, wasFollowing, Start, Stop, Abandon);

        [Test]
        public void 시작_거리보다_멀면_따라가고_멈춤_거리_안이면_기다린다()
        {
            Assert.That(Decide(10f, false), Is.EqualTo(EscortAction.Follow));
            Assert.That(Decide(1f, true), Is.EqualTo(EscortAction.Wait));
        }

        [Test]
        public void 두_거리_사이에서는_이전_행동을_유지한다()
        {
            Assert.That(Decide(4f, true), Is.EqualTo(EscortAction.Follow));
            Assert.That(Decide(4f, false), Is.EqualTo(EscortAction.Wait));
        }

        [Test]
        public void 포기_거리를_넘으면_출발_지점으로_복귀한다()
        {
            Assert.That(Decide(41f, true), Is.EqualTo(EscortAction.ReturnToAnchor));
            Assert.That(Decide(40f, true), Is.EqualTo(EscortAction.Follow), "경계는 포기가 아니다");
        }

        [Test]
        public void 거리_설정_순서가_뒤바뀌어도_멈춤_시작_포기_순으로_정렬해_판정한다()
        {
            EscortAction action = EscortFollowPolicy.Decide(5f, false, startFollowDistance: 2f, stopDistance: 8f, abandonDistance: 1f);

            // 정렬 후 stop 8 ≤ start 8 ≤ abandon 8: 5는 멈춤 거리 안이다.
            Assert.That(action, Is.EqualTo(EscortAction.Wait));
        }
    }
}
