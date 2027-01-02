using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Enemy;

namespace UPlayGround.Combat.Tests
{
    /// <summary>특수 브레이크 공격의 능력치 기반 피해와 반복 브레이크, 저지 창의 계약.</summary>
    public sealed class BossBreakTests
    {
        private GameObject _go;
        private MonsterBreakGauge _gauge;
        private MonsterBreakGaugeSO _rules;
        private float _current, _max;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("브레이크 게이지");
            _gauge = _go.AddComponent<MonsterBreakGauge>();
            _gauge.OnGaugeChanged += (current, max) => { _current = current; _max = max; };
            _rules = ScriptableObject.CreateInstance<MonsterBreakGaugeSO>();
            _rules.maxGauge = 600f;
            _rules.repeatBreakCooldown = 20f;
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
            UnityEngine.Object.DestroyImmediate(_rules);
        }

        private void BreakAndConsume()
        {
            _gauge.ForceExpose();
            Assert.IsTrue(_gauge.IsExposed);
            _gauge.ConsumeBySpecialAttack();
        }

        private void Restart()
        {
            // 재사용 대기만 건너뛴다. 저지 창을 열지 않아 성장 횟수에 영향이 없다.
            typeof(MonsterBreakGauge).GetField("_repeatCooldownTimer",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(_gauge, 0f);
        }

        [Test]
        public void 기본값은_기존처럼_게이지가_커지거나_무너지지_않는다()
        {
            _gauge.Init(_rules);
            BreakAndConsume();
            Assert.AreEqual(600f, _max);
            Assert.AreEqual(600f, _current);
            Assert.IsFalse(_gauge.TryGetCollapse(out _, out _));
        }

        [Test]
        public void 특수공격에_성공할_때마다_상한까지_커지고_초기화하면_돌아온다()
        {
            _rules.gaugeGrowthPerBreak = .25f;
            _rules.gaugeGrowthCap = 2f;
            _gauge.Init(_rules);
            foreach (float expected in new[] { 750f, 900f, 1050f, 1200f, 1200f })
            {
                BreakAndConsume();
                Assert.AreEqual(expected, _max);
                Assert.AreEqual(expected, _current);
                Restart();
            }
            _gauge.Init(_rules);
            Assert.AreEqual(600f, _max);
        }

        [Test]
        public void 노출을_놓치거나_저지로_열면_게이지가_커지지_않는다()
        {
            _rules.gaugeGrowthPerBreak = .25f;
            _rules.gaugeGrowthCap = 2f;
            _gauge.Init(_rules);
            _gauge.ForceExpose();
            _gauge.RecoverFromExpose(false);
            Assert.AreEqual(600f, _max);
            Assert.IsTrue(_gauge.TryPrepareInterruptWindow(.2f));
            _gauge.ApplyBreakDamage(120f, null);
            Assert.IsTrue(_gauge.IsExposed);
            _gauge.EndInterruptWindow();
            Assert.IsTrue(_gauge.IsExposed);
            _gauge.ConsumeBySpecialAttack();
            Assert.AreEqual(600f, _max);
        }

        [Test]
        public void 저지에_실패하면_시전_전_게이지에서_그동안_깎은_양만_줄어든다()
        {
            _gauge.Init(_rules);
            Assert.IsTrue(_gauge.TryPrepareInterruptWindow(.2f));
            Assert.AreEqual(120f, _current, .01f);
            _gauge.ApplyBreakDamage(50f, null);
            _gauge.EndInterruptWindow();
            Assert.AreEqual(550f, _current, .01f);
            _gauge.EndInterruptWindow();
            Assert.AreEqual(550f, _current, .01f);
        }

        [Test]
        public void 저지에_필요한_양은_커진_게이지와_무관하고_재사용_대기는_되돌아온다()
        {
            _rules.gaugeGrowthPerBreak = 1f;
            _rules.gaugeGrowthCap = 2f;
            _gauge.Init(_rules);
            BreakAndConsume();
            Assert.IsTrue(_gauge.IsRepeatCooldown);
            Assert.IsTrue(_gauge.TryPrepareInterruptWindow(.2f));
            Assert.AreEqual(120f, _current, .01f);
            Assert.IsFalse(_gauge.IsRepeatCooldown);
            _gauge.EndInterruptWindow();
            Assert.IsTrue(_gauge.IsRepeatCooldown);
        }

        [Test]
        public void 무너진_동안만_피해_배율이_오른다()
        {
            _rules.collapseSeconds = 5f;
            _rules.collapseDamageMultiplier = 1.5f;
            _gauge.Init(_rules);
            BreakAndConsume();
            Assert.AreEqual(1f, _gauge.DamageTakenMultiplier);
            Assert.IsTrue(_gauge.TryGetCollapse(out float seconds, out _));
            Assert.AreEqual(5f, seconds);
            _gauge.BeginCollapse();
            Assert.AreEqual(1.5f, _gauge.DamageTakenMultiplier);
            _gauge.TickExposure(4.9f);
            Assert.AreEqual(1.5f, _gauge.DamageTakenMultiplier);
            _gauge.TickExposure(.2f);
            Assert.AreEqual(1f, _gauge.DamageTakenMultiplier);
        }

        [Test]
        public void 특수공격_피해는_적의_최대_체력이_아니라_공격_데이터에서_온다()
        {
            var asset = AssetDatabase.LoadAssetAtPath<SpecialBreakAttackAsset>(
                "Assets/10.Datas/Actor/Player/SpecialBreakAttack.asset");
            Assert.Greater(asset.damage, 0f);
            HitRequest request = HitRequest.CreateSpecialBreak(null, null, asset.damage, Vector3.zero);
            Assert.IsTrue(request.IsSpecialBreak);
            Assert.AreEqual(asset.damage, request.Damage);
        }

        [Test]
        public void 흑기사는_자세가_연결된_무너짐과_성장_게이지를_쓴다()
        {
            var data = AssetDatabase.LoadAssetAtPath<MonsterBreakGaugeSO>(
                "Assets/10.Datas/Actor/Boss/DarkKnight/BreakGauge_BossDarkKnight.asset");
            Assert.Greater(data.collapseSeconds, 0f);
            Assert.Greater(data.collapseDamageMultiplier, data.damageTakenMultiplierWhileExposed);
            Assert.IsNotNull(data.collapseMotion);
            Assert.Greater(data.gaugeGrowthPerBreak, 0f);
            Assert.Greater(data.gaugeGrowthCap, 1f);
        }
    }
}
