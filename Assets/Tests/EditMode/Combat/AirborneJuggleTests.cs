using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.MovementController;
using UPlayGround.State;

namespace UPlayGround.Combat.Tests
{
    /// <summary>띄우기·재부양·내리꽂기의 판정 규칙과 저작 데이터를 확인한다.</summary>
    public sealed class AirborneJuggleTests
    {
        private const string PolicyPath = "Assets/10.Datas/Combat/Resources/DefaultCombatReactionPolicy.asset";
        private const string KatanaFolder = "Assets/10.Datas/Ability/Migrated/PlayerKatanaAttackData/";
        private const float RequiredLaunchForce = 10f;

        private static CombatReactionPolicySO Policy
            => AssetDatabase.LoadAssetAtPath<CombatReactionPolicySO>(PolicyPath);

        private static HitContext Hit(AttackReactionType reaction, bool force = true, float slam = 0f)
            => HitContext.Create(HitRequest.FromAttackData(new AttackData
            {
                reactionType = reaction,
                forceReaction = force,
                airborneForce = RequiredLaunchForce,
                airborneSlamSpeed = slam,
            }), null);

        private static ReactionDecision Resolve(
            MonsterActorGrade grade, bool poiseBroken, bool canReact = true, bool force = true)
            => ReactionResolver.ResolveMonsterReaction(
                new MonsterReactionQuery(poiseBroken, canReact, true, false, grade, Policy),
                Hit(AttackReactionType.Airborne, force));

        [TestCase(AttackReactionType.Light, false)]
        [TestCase(AttackReactionType.Hit, false)]
        [TestCase(AttackReactionType.Heavy, false)]
        [TestCase(AttackReactionType.KnockBack, false)]
        [TestCase(AttackReactionType.Pull, false)]
        [TestCase(AttackReactionType.Airborne, true)]
        [TestCase(AttackReactionType.Knockdown, true)]
        [TestCase(AttackReactionType.Grab, true)]
        [TestCase(AttackReactionType.Stun, true)]
        public void 스킬_중에는_제압만_피격_반응을_허용한다(AttackReactionType reaction, bool allowed)
        {
            var root = new GameObject("스킬 피격 검사");
            root.SetActive(false);
            try
            {
                var controller = root.AddComponent<PlayerMovementController>();
                var ground = new PlayerAttackState(controller);
                var air = new PlayerJumpAttackState(controller);
                var enemy = new EnemyAttackState(controller, root.AddComponent<EnemyCombat>(), null, null);
                var attack = new AttackData { attackKind = AttackKind.SkillAttack };
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.NonPublic;
                typeof(PlayerAttackState).GetField("_currentAttack", flags).SetValue(ground, attack);
                typeof(PlayerJumpAttackState).GetField("_attackData", flags).SetValue(air, attack);
                typeof(EnemyAttackState).GetField("_currentSkill", flags).SetValue(enemy, new AbilityAttackInfo());
                typeof(EnemyAttackState).GetField("_isAttackActive", flags).SetValue(enemy, true);

                var hit = Hit(reaction);
                Assert.That(ground.CanPlayHitReaction(hit), Is.EqualTo(allowed));
                Assert.That(air.CanPlayHitReaction(hit), Is.EqualTo(allowed));
                Assert.That(enemy.CanPlayHitReaction(hit), Is.EqualTo(allowed));

                attack.attackKind = AttackKind.NormalAttack;
                Assert.That(ground.CanPlayHitReaction(hit), Is.True);
                Assert.That(air.CanPlayHitReaction(hit), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void 스킬_보호_중에도_경직치가_무너지면_기절한다()
        {
            var decision = ReactionResolver.ResolveMonsterReaction(
                new MonsterReactionQuery(true, false, false, false), Hit(AttackReactionType.Light));
            Assert.That(decision.ShouldEnterState, Is.True);
            Assert.That(decision.TargetState, Is.EqualTo(CombatReactionState.Stun));
        }

        [TestCase(MonsterActorGrade.Normal)]
        [TestCase(MonsterActorGrade.Weak)]
        public void 일반_등급은_경직이_남아도_무너져도_뜬다(MonsterActorGrade grade)
        {
            foreach (bool broken in new[] { false, true })
            {
                ReactionDecision decision = Resolve(grade, broken);
                Assert.That(decision.ShouldEnterState, Is.True, $"경직 무너짐={broken}");
                Assert.That(decision.TargetState, Is.EqualTo(CombatReactionState.Airborne), $"경직 무너짐={broken}");
            }
        }

        [TestCase(MonsterActorGrade.Elite)]
        [TestCase(MonsterActorGrade.Boss)]
        public void 정예와_보스는_뜨지_않고_무너지면_기절한다(MonsterActorGrade grade)
        {
            Assert.That(Resolve(grade, false).ShouldEnterState, Is.False);
            Assert.That(Resolve(grade, true).TargetState, Is.EqualTo(CombatReactionState.Stun));
        }

        [Test]
        public void 이미_다른_반응_중이면_새로_뜨지_않는다()
        {
            Assert.That(Resolve(MonsterActorGrade.Normal, false, canReact: false).ShouldEnterState, Is.False);
            Assert.That(Resolve(MonsterActorGrade.Normal, true, canReact: false).TargetState,
                Is.EqualTo(CombatReactionState.Stun));
        }

        [Test]
        public void 맞을수록_덜_뜨고_더_무거워진다()
        {
            var rule = CombatPolicyResolver.GetAirborneJuggle(Policy, MonsterActorGrade.Normal);
            Assert.That(rule, Is.Not.Null);
            for (int hit = 2; hit <= 20; hit++)
            {
                Assert.That(rule.GetRefloatSpeed(hit), Is.LessThanOrEqualTo(rule.GetRefloatSpeed(hit - 1)));
                Assert.That(rule.GetGravityScale(hit), Is.GreaterThanOrEqualTo(rule.GetGravityScale(hit - 1)));
                Assert.That(rule.GetGravityScale(hit), Is.LessThanOrEqualTo(1f));
            }

            Assert.That(rule.GetRefloatSpeed(20), Is.LessThan(rule.GetRefloatSpeed(1) * 0.5f),
                "계속 맞는 적은 결국 떨어져야 한다.");
        }

        [Test]
        public void 띄울_수_없는_등급과_빈_규칙은_공중_피격을_쓰지_않는다()
        {
            Assert.That(CombatPolicyResolver.GetAirborneJuggle(Policy, MonsterActorGrade.Elite), Is.Null);
            Assert.That(CombatPolicyResolver.GetAirborneJuggle(Policy, MonsterActorGrade.Boss), Is.Null);

            var empty = ScriptableObject.CreateInstance<CombatReactionPolicySO>();
            empty.monsterGradeRules.Add(new CombatReactionPolicySO.GradeRule { grade = MonsterActorGrade.Normal });
            try
            {
                Assert.That(CombatPolicyResolver.GetAirborneJuggle(empty, MonsterActorGrade.Normal), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void 내리꽂는_속도는_복제와_피격_문맥까지_보존된다()
        {
            var source = new AttackData();
            PlayerAttackController.ApplyHitPhase(source, new HitPhaseData { airborneSlamSpeed = 17f }, 0);
            Assert.That(PlayerAttackController.Copy(source).airborneSlamSpeed, Is.EqualTo(17f));
            Assert.That(Hit(AttackReactionType.Hit, slam: 17f).AirborneSlamSpeed, Is.EqualTo(17f));
        }

        [Test]
        public void 카타나_공중_콤보_데이터가_연결돼_있다()
        {
            SerializedProperty rising = AttackInfo("GA_PlayerKatanaAttackData_Rising");
            SerializedProperty phases = rising.FindPropertyRelative("baseInfo.hitPhases");
            SerializedProperty launch = phases.GetArrayElementAtIndex(phases.arraySize - 1);
            Assert.That(launch.FindPropertyRelative("reactionType").intValue, Is.EqualTo((int)AttackReactionType.Airborne));
            Assert.That(launch.FindPropertyRelative("forceReaction").boolValue, Is.True);
            Assert.That(launch.FindPropertyRelative("airborneForce").floatValue, Is.GreaterThanOrEqualTo(RequiredLaunchForce));
            Assert.That(rising.FindPropertyRelative("selfLaunch.upwardSpeed").floatValue, Is.GreaterThan(0f));
            for (int i = 0; i < phases.arraySize - 1; i++)
                Assert.That(phases.GetArrayElementAtIndex(i).FindPropertyRelative("poiseDamage").floatValue, Is.Zero,
                    "띄우기 직전 타격이 경직을 무너뜨리면 기절한 적은 뜨지 않는다.");

            for (int i = 0; i < 3; i++)
            {
                SerializedProperty light = AttackInfo($"GA_PlayerKatanaAttackData_Jump_0{i}");
                Assert.That(light.FindPropertyRelative("aerialMovement.apexGravityScale").floatValue, Is.LessThan(0.5f));
                Assert.That(light.FindPropertyRelative("aerialMovement.maximumApexDuration").floatValue, Is.GreaterThan(0f));
            }

            SerializedProperty slam = AttackInfo("GA_PlayerKatanaAttackData_Jump_06");
            Assert.That(slam.FindPropertyRelative("isDiveAttack").boolValue, Is.True);
            Assert.That(slam.FindPropertyRelative("baseInfo.hitPhases").GetArrayElementAtIndex(0)
                .FindPropertyRelative("airborneSlamSpeed").floatValue, Is.GreaterThan(0f));
        }

        private static SerializedProperty AttackInfo(string ability)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(KatanaFolder + ability + ".asset"))
            {
                SerializedProperty info = asset != null ? new SerializedObject(asset).FindProperty("attackInfo") : null;
                if (info != null) return info;
            }

            Assert.Fail(ability + "의 공격 정보를 찾지 못했습니다.");
            return null;
        }
    }
}
