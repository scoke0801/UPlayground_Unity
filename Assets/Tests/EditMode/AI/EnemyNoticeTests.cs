using NUnit.Framework;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Tests.AI
{
    public sealed class EnemyNoticeTests
    {
        private EnemyNoticeProfileSO _profile;

        [SetUp] public void SetUp() => _profile = ScriptableObject.CreateInstance<EnemyNoticeProfileSO>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_profile);

        [Test]
        public void 자세와_빠르기에_따라_들리는_거리가_달라진다()
        {
            float still = _profile.NoiseRadius(false, false, 0f);
            float creep = _profile.NoiseRadius(true, false, 1.5f);
            float walk = _profile.NoiseRadius(false, false, 3f);
            float run = _profile.NoiseRadius(false, false, 6.5f);
            float sprint = _profile.NoiseRadius(false, false, 9f);

            Assert.That(new[] { still, creep, walk, run, sprint }, Is.Ordered.Ascending);
            Assert.That(_profile.NoiseRadius(false, true, 0f), Is.EqualTo(run), "휘두르는 소리는 달리기만큼 들린다");
        }

        [Test]
        public void 몸을_낮추면_같은_거리에서도_훨씬_더디게_찬다()
        {
            for (float distance = 1f; distance < 7f; distance += 0.5f)
                Assert.That(_profile.GainPerSecond(distance, true, false, 10f),
                    Is.LessThan(_profile.GainPerSecond(distance, false, false, 10f)));
        }

        [Test]
        public void 돌아보고_살피러_온_뒤에_확신한다()
        {
            var notice = new EnemyNotice();
            float look = -1f, approach = -1f, found = -1f;
            for (float t = 0.2f; t < 5f && found < 0f; t += 0.2f)
            {
                bool confirmed = notice.Step(_profile, 0.2f, 0.75f, Vector3.forward, true);
                if (look < 0f && notice.IsInvestigating) look = t;
                if (approach < 0f && notice.WantsApproach) approach = t;
                if (confirmed) found = t;
            }

            Assert.That(look, Is.GreaterThan(0f));
            Assert.That(approach, Is.GreaterThan(look));
            Assert.That(found, Is.GreaterThan(approach));
        }

        [Test]
        public void 확인하지_못한_소리만으로는_표적이_되지_않는다()
        {
            var notice = new EnemyNotice();
            for (int i = 0; i < 50; i++)
                Assert.That(notice.Step(_profile, 0.2f, 1.8f, Vector3.one, false), Is.False);
            Assert.That(notice.Amount, Is.LessThan(1f));
            Assert.That(notice.WantsApproach, Is.True, "대신 소리가 난 곳으로 살피러 온다");
        }

        [Test]
        public void 낌새가_끊기면_잠시_더_살피다_가라앉는다()
        {
            var notice = new EnemyNotice();
            notice.Step(_profile, 1f, 0.8f, Vector3.one, false);
            notice.Step(_profile, 1.5f, 0f, Vector3.zero, false);
            Assert.That(notice.IsInvestigating, Is.True);
            Assert.That(notice.Focus, Is.EqualTo(Vector3.one), "마지막으로 낌새를 챈 자리를 기억한다");

            for (int i = 0; i < 30; i++) notice.Step(_profile, 0.2f, 0f, Vector3.zero, false);
            Assert.That(notice.Amount, Is.Zero);
            Assert.That(notice.IsInvestigating, Is.False);
            Assert.That(notice.WantsApproach, Is.False);
        }

        [Test]
        public void 놓친_뒤에는_낌새가_조금_남는다()
        {
            var notice = new EnemyNotice();
            notice.Remain(_profile, Vector3.right);
            Assert.That(notice.Amount, Is.EqualTo(_profile.remainAfterLost));
            Assert.That(notice.IsInvestigating, Is.True);
            Assert.That(notice.WantsApproach, Is.False);
        }

        [Test]
        public void 보스에게는_적용하지_않는다()
        {
            _profile.includeElite = true;
            Assert.That(_profile.AppliesTo(MonsterActorGrade.Boss), Is.False);
            Assert.That(_profile.AppliesTo(MonsterActorGrade.Elite), Is.True);
            Assert.That(_profile.AppliesTo(MonsterActorGrade.Weak), Is.True);
            _profile.includeElite = false;
            Assert.That(_profile.AppliesTo(MonsterActorGrade.Elite), Is.False);
        }
    }
}
