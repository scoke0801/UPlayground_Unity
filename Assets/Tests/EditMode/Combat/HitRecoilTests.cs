using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Combat.Tests
{
    public sealed class HitRecoilTests
    {
        private const float Stiffness = 21f;
        private const float Damping = 0.42f;

        [TestCase("Spike", "LanceTip", false)]
        [TestCase("Drive", "LanceTip", false)]
        [TestCase("Quake", "EarthBreak", true)]
        [TestCase("Split", "AxeSunder", true)]
        [TestCase("Cross", "MoonCross", false)]
        [TestCase("Flurry", "BladeNick", false)]
        [TestCase("Bash", "ShieldBash", false)]
        [TestCase("Flash", "DrawCut", false)]
        [TestCase("Arrow", "ArrowBloom", false)]
        [TestCase("Burst", "AstralHit", false)]
        public void 명중_효과는_접촉점과_창대_판정을_따른다(string key, string expected, bool ground)
        {
            var contact = AssetDatabase.LoadAssetAtPath<ContactFeedbackSO>(
                "Assets/10.Datas/Combat/Contact/" + key + ".asset");
            Assert.AreEqual(expected, contact.ParticlesAt(false).name);
            Assert.AreEqual(ground, contact.groundImpact);
            var haft = contact.ParticlesAt(true);
            Assert.AreEqual(key is "Spike" or "Drive" ? "LanceHaft" : expected, haft.name);
            foreach (var prefab in new[] { contact.particles, haft })
            {
                Assert.IsTrue(prefab.TryGetComponent<ParticleSystem>(out _));
                foreach (var ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Assert.IsFalse(ps.main.loop || ps.main.playOnAwake, ps.name);
                    var renderer = ps.GetComponent<ParticleSystemRenderer>();
                    Assert.IsTrue(renderer.sharedMaterial && renderer.sharedMaterial.shader, ps.name);
                    if (renderer.renderMode == ParticleSystemRenderMode.Mesh) Assert.IsTrue(renderer.mesh, ps.name);
                }
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void 휘청임은_프레임과_무관하게_저작한_각까지_갔다가_돌아온다(int fps)
        {
            var spring = new HitRecoilSpring();
            spring.Kick(Vector2.up, 10f, 24f, Stiffness, Damping);
            float peak = 0f;
            for (int i = 0; i < fps; i++)
            {
                spring.Step(1f / fps, 24f, Stiffness, Damping);
                peak = Mathf.Max(peak, spring.Angle.y);
            }
            Assert.That(peak, Is.EqualTo(10f).Within(0.6f));
            Assert.That(spring.IsSettled, Is.True);
        }

        [Test]
        public void 연타로_쌓여도_상한을_넘지_않고_반대로_맞으면_반대로_기운다()
        {
            var spring = new HitRecoilSpring();
            for (int i = 0; i < 40; i++)
            {
                spring.Kick(Vector2.right, 14f, 20f, Stiffness, Damping);
                spring.Step(1f / 60f, 20f, Stiffness, Damping);
                Assert.That(spring.Angle.magnitude, Is.LessThanOrEqualTo(20.001f));
            }
            spring.Reset();
            spring.Kick(Vector2.left, 8f, 20f, Stiffness, Damping);
            spring.Step(1f / 60f, 20f, Stiffness, Damping);
            Assert.That(spring.Angle.x, Is.LessThan(0f));
        }

        [Test]
        public void 휘청임을_저작하지_않은_정책은_기존처럼_플린치만_쓴다()
        {
            var policy = ScriptableObject.CreateInstance<CombatReactionPolicySO>();
            try
            {
                var rule = new CombatReactionPolicySO.GradeRule();
                policy.monsterGradeRules.Add(rule);
                Assert.That(CombatPolicyResolver.GetHitRecoil(policy, MonsterActorGrade.Normal), Is.Null);
                rule.hitRecoil.stiffness = Stiffness;
                Assert.That(CombatPolicyResolver.GetHitRecoil(policy, MonsterActorGrade.Normal), Is.SameAs(rule.hitRecoil));
                rule.hitRecoil.disabled = true;
                Assert.That(CombatPolicyResolver.GetHitRecoil(policy, MonsterActorGrade.Normal), Is.Null);
            }
            finally { Object.DestroyImmediate(policy); }
        }

        [TestCase(MonsterActorGrade.Normal)]
        [TestCase(MonsterActorGrade.Elite)]
        [TestCase(MonsterActorGrade.Boss)]
        public void 기본_정책은_모든_등급에서_강공격이_약공격보다_크게_휘청인다(MonsterActorGrade grade)
        {
            var policy = Resources.Load<CombatReactionPolicySO>("DefaultCombatReactionPolicy");
            var recoil = CombatPolicyResolver.GetHitRecoil(policy, grade);
            Assert.That(recoil, Is.Not.Null);
            Assert.That(recoil.peakDegrees.normalAttack, Is.GreaterThan(0f));
            Assert.That(recoil.peakDegrees.heavyAttack, Is.GreaterThan(recoil.peakDegrees.normalAttack));
            Assert.That(recoil.maximumDegrees, Is.GreaterThanOrEqualTo(recoil.peakDegrees.chargeAttack));
        }
    }
}
