using NUnit.Framework;
using UnityEditor;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Combat.Tests
{
    /// <summary>등급별 패리 금지와 공격별 예외가 데이터만으로 정해지는지 확인한다.</summary>
    public sealed class GradeParryRuleTests
    {
        private CombatReactionPolicySO _policy;

        [SetUp]
        public void SetUp()
            => _policy = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<CombatReactionPolicySO>(
                "Assets/10.Datas/Combat/Resources/DefaultCombatReactionPolicy.asset"));

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_policy);

        [TestCase(MonsterActorGrade.Weak, AttackDefenseType.Parryable)]
        [TestCase(MonsterActorGrade.Normal, AttackDefenseType.Parryable)]
        [TestCase(MonsterActorGrade.Elite, AttackDefenseType.GuardableOnly)]
        [TestCase(MonsterActorGrade.Boss, AttackDefenseType.GuardableOnly)]
        public void 정예와_보스의_공격은_기본으로_패리할_수_없다(MonsterActorGrade grade, AttackDefenseType expected)
            => Assert.That(CombatPolicyResolver.ResolveDefenseType(_policy, grade, new AbilityAttackInfo()),
                Is.EqualTo(expected));

        [TestCase("Elite", MonsterActorGrade.Elite)]
        [TestCase("Boss", MonsterActorGrade.Boss)]
        public void 개별_정책을_쓰는_정예와_보스도_같다(string file, MonsterActorGrade grade)
        {
            var policy = AssetDatabase.LoadAssetAtPath<CombatReactionPolicySO>(
                $"Assets/10.Datas/Combat/Policy/{file}CombatReactionPolicy.asset");
            Assert.That(policy.GetRule(grade).attacksDenyParry, Is.True);
        }

        [Test]
        public void 따로_지정한_공격은_보스가_써도_패리할_수_있다()
            => Assert.That(CombatPolicyResolver.ResolveDefenseType(_policy, MonsterActorGrade.Boss,
                    new AbilityAttackInfo { parryableAtAnyGrade = true }),
                Is.EqualTo(AttackDefenseType.Parryable));

        [Test]
        public void 등급_규칙을_끄면_보스의_공격도_패리할_수_있다()
        {
            _policy.GetRule(MonsterActorGrade.Boss).attacksDenyParry = false;
            Assert.That(CombatPolicyResolver.ResolveDefenseType(_policy, MonsterActorGrade.Boss, new AbilityAttackInfo()),
                Is.EqualTo(AttackDefenseType.Parryable));
        }

        [Test]
        public void 막을_수_없는_공격은_예외로_지정해도_그대로다()
            => Assert.That(CombatPolicyResolver.ResolveDefenseType(_policy, MonsterActorGrade.Normal,
                    new AbilityAttackInfo { defenseType = AttackDefenseType.Unblockable, parryableAtAnyGrade = true }),
                Is.EqualTo(AttackDefenseType.Unblockable));

        [TestCase(true)]
        [TestCase(false)]
        public void 패리_불가_공격은_쳐내기와_교대_패리에_막히지_않는다(bool assist)
        {
            DefenseResult result = Resolve(new PlayerDefenseQuery(false, false, !assist, !assist, !assist,
                false, false, true, false, assist, DefenseOutcome.Block));
            Assert.That(result.Outcome, Is.EqualTo(DefenseOutcome.None));
        }

        [TestCase(DefenseOutcome.Block)]
        [TestCase(DefenseOutcome.PerfectGuard)]
        public void 패리_불가_공격도_가드로는_막는다(DefenseOutcome guard)
        {
            DefenseResult result = Resolve(new PlayerDefenseQuery(true, true, false, false, false,
                false, false, true, false, false, guard));
            Assert.That(result.Outcome, Is.EqualTo(guard));
            Assert.That(result.ShouldApplyDamage, Is.False);
        }

        private static DefenseResult Resolve(in PlayerDefenseQuery query)
            => DefenseResolver.ResolvePlayerDefense(query, HitContext.Create(
                HitRequest.FromAttackData(new AttackData { defenseType = AttackDefenseType.GuardableOnly }), null));
    }
}
