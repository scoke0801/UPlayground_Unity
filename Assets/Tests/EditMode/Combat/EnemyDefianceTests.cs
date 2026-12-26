using NUnit.Framework;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Combat.Tests
{
    /// <summary>약공격 연타에 버티는 규칙의 시간 계산과 끊는 공격의 구분을 확인한다.</summary>
    public sealed class EnemyDefianceTests
    {
        [TestCase(AttackKind.NormalAttack, false)]
        [TestCase(AttackKind.JumpAttack, false)]
        [TestCase(AttackKind.DashAttack, false)]
        [TestCase(AttackKind.HeavyAttack, true)]
        [TestCase(AttackKind.SkillAttack, true)]
        [TestCase(AttackKind.ChargeAttack, true)]
        [TestCase(AttackKind.FinishAttack, true)]
        public void 강공격과_기술만_버티기를_끊는다(AttackKind kind, bool expected)
            => Assert.That(EnemyDefiance.Shatters(kind, false), Is.EqualTo(expected));

        [Test]
        public void 방어_반격은_약공격이어도_버티기를_끊는다()
            => Assert.That(EnemyDefiance.Shatters(AttackKind.NormalAttack, true), Is.True);

        [TestCase(0.3f, 1.4f)] // 방패병의 빠른 베기처럼 앞동작이 짧은 공격
        [TestCase(0.5f, 1.4f)]
        [TestCase(0.8f, 1.4f)]
        public void 빛난_뒤_첫_타격까지_예고_시간을_지킨다(float untilHit, float warning)
        {
            const float swing = 0.15f;
            float rate = EnemyDefiance.ResolveWindupRate(untilHit, swing, warning, 0.1f);
            Assert.That((untilHit - swing) / rate + swing, Is.EqualTo(warning).Within(0.001f));
        }

        [TestCase(1.6f, 1.4f)] // 원래 충분히 느린 공격은 더 늦추지 않는다.
        [TestCase(0.1f, 1.4f)] // 앞부분이 없는 공격은 늦출 곳이 없다.
        public void 늦출_필요가_없으면_원래_빠르기다(float untilHit, float warning)
            => Assert.That(EnemyDefiance.ResolveWindupRate(untilHit, 0.15f, warning, 0.3f), Is.EqualTo(1f));

        [Test]
        public void 새_정책의_기본값은_버티지_않는다()
        {
            var rule = new CombatReactionPolicySO.GradeRule();
            Assert.That(rule.defiance.IsEnabled, Is.False);
            rule.defiance.warningSeconds = 1.4f;
            Assert.That(rule.defiance.IsEnabled, Is.True);
            rule.defiance.disabled = true;
            Assert.That(rule.defiance.IsEnabled, Is.False);
        }

        [TestCase(19, false, false)]
        [TestCase(20, false, true)]
        [TestCase(1, true, true)] // 방패를 든 적은 레벨이 낮아도 버틴다.
        public void 레벨이_높거나_방패를_들면_버틴다(int level, bool carriesShield, bool expected)
        {
            var rule = new CombatReactionPolicySO.DefianceRule { warningSeconds = 1.4f, minimumLevel = 20, shieldMinimumLevel = 0 };
            Assert.That(rule.AllowsLevel(level, carriesShield), Is.EqualTo(expected));
        }

        [TestCase(MonsterActorGrade.Elite)]
        [TestCase(MonsterActorGrade.Boss)]
        public void 정예와_보스는_레벨과_관계없이_버틴다(MonsterActorGrade grade)
        {
            foreach (string path in new[]
                     {
                         "Assets/10.Datas/Combat/Resources/DefaultCombatReactionPolicy.asset",
                         $"Assets/10.Datas/Combat/Policy/{grade}CombatReactionPolicy.asset",
                     })
            {
                var policy = UnityEditor.AssetDatabase.LoadAssetAtPath<CombatReactionPolicySO>(path);
                CombatReactionPolicySO.DefianceRule rule = CombatPolicyResolver.GetDefiance(policy, grade);
                Assert.That(rule, Is.Not.Null, path);
                Assert.That(rule.AllowsLevel(1, false), Is.True, path);
                Assert.That(rule.cooldownSeconds, Is.GreaterThan(rule.warningSeconds + rule.shatterStunSeconds), path);
            }
        }

        [Test]
        public void 몸빛은_해제하면_원래_색으로_돌아온다()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var renderer = cube.GetComponent<Renderer>();
                var changer = cube.AddComponent<ActorColorChanger>();
                changer.InitializeRendererData();
                changer.SetSustainedColor(Color.yellow);
                Assert.That(renderer.HasPropertyBlock(), Is.True);
                changer.ClearSustainedColor();
                Assert.That(renderer.HasPropertyBlock(), Is.False);
            }
            finally { Object.DestroyImmediate(cube); }
        }

        [Test]
        public void 버티는_동안에만_약공격_쳐내기를_막는다()
        {
            var go = new GameObject("Defiance");
            try
            {
                var defiance = go.AddComponent<EnemyDefiance>();
                Assert.That(defiance.DeniesLightClash, Is.False);
                defiance.Begin(new CombatReactionPolicySO.DefianceRule { warningSeconds = 1.4f });
                Assert.That(defiance.DeniesLightClash, Is.True);
                defiance.End();
                Assert.That(defiance.DeniesLightClash, Is.False);
                defiance.Begin(new CombatReactionPolicySO.DefianceRule { warningSeconds = 1.4f, deniesLightClash = false });
                Assert.That(defiance.DeniesLightClash, Is.False);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
