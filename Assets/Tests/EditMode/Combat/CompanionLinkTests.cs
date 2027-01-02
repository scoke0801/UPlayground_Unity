using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Enemy;
using UPlayGround.Data.Party;

namespace UPlayGround.Combat.Tests
{
    public sealed class CompanionLinkTests
    {
        private static PartyConfigSO.CompanionSettings Rules => AssetDatabase.LoadAssetAtPath<PartyConfigSO>(
            "Assets/10.Datas/Party/PartyConfig.asset").companions;

        [Test]
        public void 동료가_늘수록_적_체력_보정보다_전투가_빨라진다()
        {
            var rules = Rules;
            float previous = 1f;
            for (int allies = 1; allies <= 3; allies++)
            {
                float speed = (1f + rules.DamageScale(allies) * allies) / (1f + rules.enemyHealthPerMember * allies);
                Assert.That(speed, Is.GreaterThan(previous), $"동료 {allies}명");
                previous = speed;
            }
            Assert.That(rules.DamageScale(1), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(rules.DamageScale(2) * 2, Is.EqualTo(0.36f).Within(0.0001f));
            Assert.That(rules.DamageScale(3) * 3, Is.EqualTo(0.45f).Within(0.0001f));
            Assert.That(rules.DamageScale(0), Is.Zero);
        }

        [Test]
        public void 브레이크_몫은_인원과_무관하게_같은_합계를_나눈다()
        {
            var rules = Rules;
            for (int allies = 1; allies <= 3; allies++)
                Assert.That(rules.BreakScale(allies) * allies, Is.EqualTo(0.45f).Within(0.0001f));
        }

        [Test]
        public void 모든_협공_공격은_그림이_있는_효과_하나를_가진다()
        {
            var rules = Rules;
            var seen = new HashSet<CompanionLinkKind>();
            foreach (var ability in rules.breakLinkSet.additionalAbilities)
            {
                Assert.IsTrue(rules.TryGetLinkEffect(ability, out var effect), ability.abilityId);
                Assert.IsNotNull(effect.icon, ability.abilityId);
                Assert.That(effect.amount, Is.GreaterThan(0f), ability.abilityId);
                Assert.AreEqual(1, Array.FindAll(rules.linkRules, rule => rule.ability == ability).Length);
                if (effect.kind == CompanionLinkKind.Gather)
                {
                    Assert.That(effect.seconds, Is.GreaterThan(0f), ability.abilityId);
                    Assert.That(effect.radius, Is.GreaterThan(effect.amount), ability.abilityId);
                }
                seen.Add(effect.kind);
            }
            foreach (CompanionLinkKind kind in Enum.GetValues(typeof(CompanionLinkKind)))
                Assert.AreEqual(kind != CompanionLinkKind.None, seen.Contains(kind), kind.ToString());
            Assert.IsFalse(rules.TryGetLinkEffect(null, out _));
        }

        [Test]
        public void 방어_성공_협공은_제한_시간과_재사용_대기를_지킨다()
        {
            var go = new GameObject("막아 낸 적");
            var other = new GameObject("다른 적");
            go.SetActive(false);
            other.SetActive(false);
            try
            {
                var enemy = go.AddComponent<MonsterActor>();
                var stranger = other.AddComponent<MonsterActor>();
                var field = new CompanionBattlefield();
                Assert.IsFalse(field.TryGetReply(10f, out _, out _));
                Assert.IsFalse(field.OpenReply(null, 10f, 2f));
                Assert.IsFalse(field.OpenReply(enemy, 10f, 0f));
                Assert.IsTrue(field.OpenReply(enemy, 10f, 2f));
                Assert.IsTrue(field.TryGetReply(11f, out var open, out float remaining));
                Assert.That(open, Is.SameAs(enemy));
                Assert.That(remaining, Is.EqualTo(0.5f).Within(0.0001f));
                Assert.IsFalse(field.TakeReply(stranger, 11f, 8f));
                Assert.IsTrue(field.TakeReply(enemy, 11f, 8f));
                Assert.IsFalse(field.TakeReply(enemy, 11f, 8f), "한 번 막아 낸 기회는 한 번만 쓴다");
                Assert.IsFalse(field.OpenReply(enemy, 18.9f, 2f), "재사용 대기 중");
                Assert.IsTrue(field.OpenReply(enemy, 19f, 2f));
                Assert.IsFalse(field.TryGetReply(21f, out _, out _), "시간이 지나면 닫힌다");
                Assert.IsTrue(field.OpenReply(stranger, 21f, 2f), "쓰지 않고 지나간 기회는 대기를 만들지 않는다");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void 협공_보호막은_무기_기술이_없는_인물에게도_남는다()
        {
            var go = new GameObject("기술 없는 조작 인물");
            go.SetActive(false);
            try
            {
                var player = go.AddComponent<PlayerActor>();
                Assert.That(player.WardCapacity, Is.Zero);
                Assert.IsTrue(player.GrantLinkWard(12f, 5f));
                Assert.That(player.WardCapacity, Is.EqualTo(12f));
                Assert.IsFalse(player.GrantLinkWard(8f, 5f), "더 작은 보호막으로 바꾸지 않는다");
                Assert.That(player.WardCapacity, Is.EqualTo(12f));
                Assert.IsTrue(player.GrantLinkWard(20f, 5f));
                Assert.That(player.WardCapacity, Is.EqualTo(20f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void 동료_충돌음은_뭉치지_않고_강타는_약타를_기다리지_않는다()
        {
            var field = new CompanionBattlefield();
            Assert.IsTrue(field.TryTakeImpact(1f, false, 0.07f));
            Assert.IsFalse(field.TryTakeImpact(1.03f, false, 0.07f));
            Assert.IsTrue(field.TryTakeImpact(1.03f, true, 0.07f));
            Assert.IsFalse(field.TryTakeImpact(1.05f, true, 0.07f));
            Assert.IsFalse(field.TryTakeImpact(1.08f, false, 0.07f), "강타 직후의 약타는 강타에 묻힌다");
            Assert.IsTrue(field.TryTakeImpact(1.11f, false, 0.07f));
        }

        [Test]
        public void 동료의_표현은_조작_인물보다_작다()
        {
            var rules = Rules;
            Assert.That(rules.impactVolume, Is.InRange(0.2f, 0.35f));
            Assert.That(rules.heavyImpactVolume, Is.GreaterThan(rules.impactVolume).And.LessThan(0.6f));
            Assert.That(rules.warningVolume, Is.LessThan(1f));
            Assert.That(rules.contactScale, Is.InRange(0.6f, 0.7f));
            Assert.IsTrue(rules.hurtRecoil.IsEnabled);
            Assert.That(rules.staggerSeconds, Is.GreaterThan(0f));
            Assert.That(rules.staggerImmunity, Is.GreaterThan(rules.staggerSeconds));
        }

        [Test]
        public void 노출_연장은_무너진_동안에만_남은_시간을_늘린다()
        {
            var go = new GameObject("노출 연장");
            var data = ScriptableObject.CreateInstance<MonsterBreakGaugeSO>();
            try
            {
                var gauge = go.AddComponent<MonsterBreakGauge>();
                data.useBreakGauge = true;
                data.exposedDuration = 4f;
                gauge.Init(data);
                Assert.IsFalse(gauge.ExtendExposure(2f));
                gauge.ForceExpose();
                gauge.TickExposure(3f);
                Assert.That(gauge.ExposureRemaining, Is.EqualTo(0.25f).Within(0.0001f));
                Assert.IsTrue(gauge.ExtendExposure(1f));
                Assert.That(gauge.ExposureRemaining, Is.EqualTo(0.5f).Within(0.0001f));
                Assert.IsTrue(gauge.ExtendExposure(6f));
                Assert.That(gauge.ExposureRemaining, Is.EqualTo(1f));
                gauge.TickExposure(7.9f);
                Assert.IsTrue(gauge.IsExposed);
                gauge.TickExposure(0.2f);
                Assert.IsFalse(gauge.IsExposed);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(data);
            }
        }
    }
}
