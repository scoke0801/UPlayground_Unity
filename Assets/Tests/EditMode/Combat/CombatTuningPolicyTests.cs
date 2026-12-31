using NUnit.Framework;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Components;

namespace UPlayGround.Combat.Tests
{
    public sealed class CombatTuningPolicyTests
    {
        [TestCase(0f, 1.6f, true)]
        [TestCase(-.85f, 1.45f, true)]
        [TestCase(.85f, 1.45f, true)]
        [TestCase(1f, 0f, false)]
        [TestCase(.1f, -1f, false)]
        public void 쌍검은_높이와_무관하게_전방_부채꼴만_허용한다(float x, float z, bool expected)
        {
            var reach = new PlayerExecutionPolicySO.DualBladeReach { halfAngle = 78 };
            Assert.AreEqual(expected, reach.ContainsDirection(Vector3.forward, new Vector3(x, .85f, z)));
        }

        [TestCase(-0.081f, false)]
        [TestCase(-0.08f, true)]
        [TestCase(0f, true)]
        [TestCase(0.14f, true)]
        [TestCase(0.141f, false)]
        public void 관통의_연계는_돌진을_마친_순간의_앞뒤_경계를_포함한다(float time, bool reward)
        {
            var rules = ScriptableObject.CreateInstance<PlayerGuardRulesSO>();
            try
            {
                rules.snapEarly = 0.08f;
                rules.snapLate = 0.14f;
                Assert.AreEqual(reward, rules.IsThrustBeat(time));
            }
            finally { Object.DestroyImmediate(rules); }
        }

        [TestCase(0f, DefenseOutcome.PerfectGuard, 0f)]
        [TestCase(7f, DefenseOutcome.PerfectGuard, 7f)]
        [TestCase(12f, DefenseOutcome.Ward, 12f)]
        [TestCase(16f, DefenseOutcome.Ward, 12f)]
        public void 나눔의_방벽에_전부_막히면_저스트와_투사체_반사_보상은_없다(
            float capacity, DefenseOutcome expected, float absorbed)
        {
            var guard = new DefenseResult(DefenseOutcome.PerfectGuard, false, ProjectileDefenseSource.Guard, 77);
            var result = guard.WithWard(12f, capacity);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(absorbed, result.WardAbsorbed);
            Assert.AreEqual(expected == DefenseOutcome.Ward ? 0UL : 77UL, result.DefenseActionId);
            Assert.AreEqual(expected == DefenseOutcome.Ward ? ProjectileDefenseSource.None : ProjectileDefenseSource.Guard,
                result.ProjectileSource);
            Assert.IsFalse(result.ShouldApplyDamage);
        }

        [Test]
        public void 동료는_스킬_다음에_기본_연계를_시도한다()
        {
            var rhythm = new CompanionAttackRhythm();
            Assert.IsTrue(rhythm.PreferSkill(0, true));
            rhythm.Complete(AttackKind.SkillAttack, true);
            Assert.IsFalse(rhythm.PreferSkill(0, true));
            Assert.IsTrue(rhythm.PreferSkill(0, false));
            rhythm.Complete(AttackKind.NormalAttack, true);
            Assert.IsFalse(rhythm.PreferSkill(1, true));
            Assert.IsTrue(rhythm.PreferSkill(0, true));
        }

        [Test]
        public void 동료는_빗나간_뒤에만_더_다가가고_적중하면_복귀한다()
        {
            var rhythm = new CompanionAttackRhythm();
            rhythm.Complete(AttackKind.SkillAttack, false);
            Assert.That(rhythm.ApproachRange(1.9f, 0.5f), Is.EqualTo(1.4f).Within(0.001f));
            Assert.That(rhythm.ApproachRange(0.6f, 0.5f), Is.EqualTo(0.5f));
            rhythm.Complete(AttackKind.NormalAttack, true);
            Assert.That(rhythm.ApproachRange(1.9f, 0.5f), Is.EqualTo(1.9f));
        }

        [Test]
        public void 협공은_연타를_강조하되_강타와_노출과_처치를_덮지_않는다()
        {
            Assert.AreEqual(PlayerImpactRole.Accent, PlayerImpactWindow.ContactRole(PlayerImpactRole.Flurry, true));
            Assert.AreEqual(PlayerImpactRole.Accent, PlayerImpactWindow.ContactRole(PlayerImpactRole.Light, true));
            Assert.AreEqual(PlayerImpactRole.Heavy, PlayerImpactWindow.ContactRole(PlayerImpactRole.Heavy, true));
            Assert.AreEqual(PlayerImpactRole.Light, PlayerImpactWindow.ContactRole(PlayerImpactRole.Light, false));
            int rank = PlayerImpactWindow.Rank(false, false, true, false);
            Assert.Greater(rank, PlayerImpactWindow.Rank(false, false, false, true));
            Assert.Less(rank, PlayerImpactWindow.Rank(false, true, false, false));
            Assert.Less(rank, PlayerImpactWindow.Rank(true, false, false, false));
        }

        [Test]
        public void 한_창에서_늦은_적중은_공통_충격을_재시작하지_않는다()
        {
            var window = new PlayerImpactWindow();
            Assert.That(window.Consider(0, true, 0, 1), Is.False);
            Assert.That(window.TrySpend(), Is.False);
            Assert.That(window.Consider(1, false, 1, 1), Is.True);
            Assert.That(window.Consider(1, true, 4, 8), Is.True);
            Assert.That(window.Consider(1, false, 0, 2), Is.False);
            Assert.That(window.Consider(3, false, 9, 7), Is.True);
            Assert.That(window.Consider(3, false, 9, 3), Is.True);
            Assert.That(window.Consider(3, false, 9, 4), Is.False);
            Assert.That(window.TrySpend(), Is.True);
            Assert.That(window.Consider(4, true, 0, 1), Is.False);
            Assert.That(window.TrySpend(), Is.False);
            window = default;
            Assert.That(window.Consider(1, true, 0, 1) && window.TrySpend(), Is.True);
        }

        [TestCase(DefenseOutcome.Block, false)]
        [TestCase(DefenseOutcome.PerfectGuard, false)]
        [TestCase(DefenseOutcome.Invincible, false)]
        [TestCase(DefenseOutcome.GuardBreak, true)]
        [TestCase(DefenseOutcome.None, true)]
        public void 방어_잔여피해로_일반_접촉을_중복하지_않는다(DefenseOutcome outcome, bool expected)
        {
            var result = new CombatResult(default, new DefenseResult(outcome, true),
                new DamageResult(10, 2, 1, 1, 1, 1, false, default), default, default);
            Assert.AreEqual(expected, CombatFeedbackDispatcher.IsDamageContact(result));
        }

        [Test]
        public void 전용음이_없을_때는_단계_기본음을_사용한다()
        {
            Assert.AreEqual("기본", CombatFeedbackDispatcher.ContactSound(null, "누락", "기본", true));
        }

        [Test]
        public void 접촉_정지는_수동_영점과_운동_상하한을_구별한다()
        {
            var tier = new PlayerExecutionPolicySO.Impact { duration = 0.035f, minDuration = 0.025f, maxDuration = 0.04f };
            Assert.That(tier.StopDuration(true, true, 0f), Is.Zero);
            Assert.That(tier.StopDuration(false, true, 0f), Is.EqualTo(0.025f));
            Assert.That(tier.StopDuration(false, true, 0.2f), Is.EqualTo(0.04f));
            Assert.That(tier.StopDuration(false, false, 0.2f), Is.EqualTo(0.035f));
            Assert.That(tier.VictimDuration(0.04f), Is.EqualTo(0.04f));
            tier.manualLimit = 0.12f;
            tier.victimDurationScale = 1.5f;
            Assert.That(tier.StopDuration(true, false, 0.2f), Is.EqualTo(0.12f));
            Assert.That(tier.StopDuration(false, true, 0.2f), Is.EqualTo(0.04f));
            Assert.That(tier.VictimDuration(0f), Is.Zero);
            Assert.That(tier.VictimDuration(0.04f), Is.EqualTo(0.06f).Within(0.00001f));
        }

        [Test]
        public void 회피_복귀는_적중한_한_회차만_허용하고_유예를_연장하지_않는다()
        {
            var memory = new DodgeComboMemory();
            var key = new global::UPlayGround.Data.Actor.Animation.MotionKey("Katana.Light.01");
            memory.Capture(new ComboRouteContext(key, false), 1, 0.3f);
            memory.Return(2f);
            Assert.That(memory.Available(2f), Is.False);
            memory.Capture(new ComboRouteContext(key, true), 1, 0.3f);
            Assert.That(memory.Available(2f), Is.False);
            memory.Return(3f);
            memory.Return(3.2f);
            Assert.That(memory.Available(3.29f), Is.True);
            Assert.That(memory.Index, Is.EqualTo(1));
            Assert.That(memory.Source, Is.EqualTo(key));
            Assert.That(memory.Available(3.31f), Is.False);
            memory = default;
            Assert.That(memory.Available(3.1f), Is.False);
        }

        [Test]
        public void 동료가_마지막_게이지를_깎고_현재_노출에만_링크를_남긴다()
        {
            var go = new GameObject("동료 브레이크");
            go.SetActive(false);
            var rules = ScriptableObject.CreateInstance<global::UPlayGround.Data.Enemy.MonsterBreakGaugeSO>();
            try
            {
                var ally = go.AddComponent<CompanionActor>();
                var config = UnityEditor.AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Party.PartyConfigSO>(
                    "Assets/10.Datas/Party/PartyConfig.asset");
                typeof(CompanionActor).GetField("_settings",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(ally, config.companions);
                var gauge = go.AddComponent<MonsterBreakGauge>();
                rules.useBreakGauge = true;
                rules.maxGauge = 10f;
                rules.breakResist = 0f;
                gauge.Init(rules);
                gauge.ApplyBreakDamage(10f, ally);
                Assert.That(gauge.IsExposed, Is.True);
                Assert.That(gauge.LinkPartner, Is.SameAs(ally));
                gauge.ConsumeLinkBonus(gauge.ExposureSequence - 1);
                var attack = new AttackData { damage = 100 };
                float Damage() => HitRequest.FromAttackData(attack, true, gauge.LinkDamageScale).Damage;
                Assert.AreEqual(160f, Damage());
                gauge.ConsumeLinkBonus(gauge.ExposureSequence);
                Assert.AreEqual(100f, Damage());
                Assert.That(gauge.LinkPartner, Is.SameAs(ally));
                Assert.IsTrue(gauge.HasLink);
                Assert.IsTrue(gauge.CanCallCompanion);
                gauge.ConsumeBySpecialAttack();
                Assert.IsNull(gauge.LinkPartner);
                Assert.IsFalse(gauge.HasLink);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void 합동_배율은_공유_공격이나_다음_대상에_누적되지_않는다()
        {
            var data = new AttackData { damage = 100f };
            Assert.That(HitRequest.FromAttackData(data, true, 1.75f).Damage, Is.EqualTo(175f));
            Assert.That(HitRequest.FromAttackData(data).Damage, Is.EqualTo(100f));
        }

        [Test]
        public void 연계는_노출만_멈추고_한도와_중단과_새_노출에서_해제된다()
        {
            var go = new GameObject("연계 시간");
            var rules = ScriptableObject.CreateInstance<global::UPlayGround.Data.Enemy.MonsterBreakGaugeSO>();
            try
            {
                var gauge = go.AddComponent<MonsterBreakGauge>();
                rules.useBreakGauge = rules.allowRepeatBreak = true;
                rules.exposedDuration = 4;
                gauge.Init(rules);
                gauge.ForceExpose();
                ulong seq = gauge.ExposureSequence;
                Assert.IsTrue(gauge.TryBeginLink(seq, 1.5f));
                gauge.TickExposure(1);
                Assert.AreEqual(1f, gauge.ExposureRemaining);
                Assert.IsFalse(gauge.ExposureLocked);
                Assert.IsTrue(gauge.TryLockExposure(seq));
                gauge.UnlockExposure(seq);
                gauge.TickExposure(1);
                Assert.AreEqual(.875f, gauge.ExposureRemaining);
                Assert.IsFalse(gauge.LinkPaused);
                Assert.IsFalse(gauge.TryBeginLink(seq, 1.5f));
                gauge.RecoverFromExpose(false);
                gauge.ForceExpose();
                Assert.IsTrue(gauge.TryBeginLink(gauge.ExposureSequence, 1.5f));
                gauge.EndLink(seq);
                Assert.IsTrue(gauge.LinkPaused);
                gauge.EndLink(gauge.ExposureSequence);
                gauge.TickExposure(1);
                Assert.AreEqual(.75f, gauge.ExposureRemaining);
                gauge.RecoverFromExpose(false);
                Assert.IsFalse(gauge.LinkPaused);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void 연계는_가드를_통과하고_일반_타격과_마무리_판정을_바꾸지_않는다()
        {
            var defense = new MonsterDefenseQuery(true, true, Vector3.forward);
            var data = new AttackData { damage = 18f, attackDirection = Vector3.back };
            var ordinary = HitContext.Create(HitRequest.FromAttackData(data), null);
            var link = HitContext.Create(HitRequest.FromCompanionLink(data), null);
            Assert.AreEqual(DefenseOutcome.Block, DefenseResolver.ResolveMonsterDefense(defense, ordinary).Outcome);
            Assert.IsTrue(DefenseResolver.ResolveMonsterDefense(defense, link).ShouldApplyDamage);
            Assert.IsFalse(link.IsSpecialBreak);
        }

        [Test]
        public void 동료_응답은_동일_노출에서_한_명만_선점한다()
        {
            var go = new GameObject("브레이크 응답 검사");
            var rules = ScriptableObject.CreateInstance<global::UPlayGround.Data.Enemy.MonsterBreakGaugeSO>();
            try
            {
                var gauge = go.AddComponent<MonsterBreakGauge>();
                rules.useBreakGauge = true;
                rules.allowRepeatBreak = true;
                gauge.Init(rules);
                Assert.That(gauge.TryBeginLink(0, 1.5f), Is.False);
                gauge.ForceExpose();
                ulong first = gauge.ExposureSequence;
                Assert.That(gauge.TryBeginLink(first, 1.5f), Is.True);
                Assert.That(gauge.TryBeginLink(first, 1.5f), Is.False);
                gauge.Init(rules);
                gauge.ForceExpose();
                Assert.That(gauge.TryBeginLink(first, 1.5f), Is.False);
                Assert.That(gauge.TryBeginLink(gauge.ExposureSequence, 1.5f), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rules);
            }
        }

        [TestCase(-0.001f, false)]
        [TestCase(0f, true)]
        [TestCase(0.1799f, true)]
        [TestCase(0.18f, true)]
        [TestCase(0.1801f, false)]
        public void 투사체_가드창은_접촉시각을_사용한다(float contactTime, bool expected)
        {
            var defense = new PlayerDefenseController(null, 3, 3f, 1f, 1f, 1f, 1f, 0.3f, 0.25f);
            defense.SetProjectileGuardInput(true);
            defense.BeginProjectileGuard(0f, _policy);
            Assert.That(defense.IsProjectileGuardWindow(contactTime), Is.EqualTo(expected));
        }

        [Test]
        public void 유지_재진입_조기입력은_창을_갱신하지_않는다()
        {
            var defense = new PlayerDefenseController(null, 3, 3f, 1f, 1f, 1f, 1f, 0.3f, 0.25f);
            defense.SetProjectileGuardInput(true);
            defense.BeginProjectileGuard(0f, _policy);
            ulong first = defense.ProjectileGuardActionId;
            Assert.That(defense.ConsumeProjectileReward(first), Is.True);
            Assert.That(defense.ConsumeProjectileReward(first), Is.False);
            defense.BeginProjectileGuard(0.1f, _policy);
            Assert.That(defense.IsProjectileGuardWindow(0.1f), Is.False);
            defense.SetProjectileGuardInput(false);
            defense.SetProjectileGuardInput(true);
            defense.BeginProjectileGuard(0.349f, _policy);
            Assert.That(defense.IsProjectileGuardWindow(0.349f), Is.False);
            defense.BeginProjectileGuard(0.35f, _policy);
            Assert.That(defense.IsProjectileGuardWindow(0.35f), Is.False);
            defense.SetProjectileGuardInput(false);
            defense.SetProjectileGuardInput(true);
            defense.BeginProjectileGuard(0.35f, _policy);
            Assert.That(defense.IsProjectileGuardWindow(0.35f), Is.True);
        }

        [TestCase(0f, true)]
        [TestCase(69.99f, true)]
        [TestCase(70.01f, false)]
        [TestCase(180f, false)]
        public void 투사체_정면은_몸과_입사방향의_수평각이다(float angle, bool expected)
        {
            Vector3 incoming = Quaternion.Euler(0f, angle, 0f) * Vector3.back;
            Assert.That(DefenseResolver.IsProjectileInFront(Vector3.forward, incoming, 140f), Is.EqualTo(expected));
            Assert.That(DefenseResolver.IsProjectileInFront(Vector3.forward, Vector3.down, 140f), Is.False);
        }

        private CombatDefensePolicySO _policy;

        [Test]
        public void 받아친_브레이크는_저항과_무관하게_최대치의_십이_퍼센트다()
        {
            var data = ScriptableObject.CreateInstance<UPlayGround.Data.Enemy.MonsterBreakGaugeSO>();
            var root = new GameObject();
            try
            {
                data.breakResist = 0.5f;
                data.maxGauge = 200f;
                var gauge = root.AddComponent<MonsterBreakGauge>();
                gauge.Init(data);
                Assert.AreEqual(24f, gauge.ApplyParryFraction(0.12f, null), 0.001f);
                Assert.AreEqual(0.88f, gauge.GaugePercent, 0.001f);
                Assert.AreEqual(12f, gauge.ApplyBreakDamage(24f, null), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(data);
            }
        }

        [TestCase(108f, true)]
        [TestCase(110f, false)]
        [TestCase(180f, false)]
        public void 일반_가드의_좌우_범위와_잔여_피해(float degrees, bool blocked)
        {
            var rules = ScriptableObject.CreateInstance<PlayerGuardRulesSO>();
            try
            {
                rules.halfAngleRadians = 1.9f;
                rules.chip = 0.18f;
                foreach (int sign in new[] { -1, 1 })
                {
                    var attack = new AttackData
                    {
                        defenseType = AttackDefenseType.Parryable,
                        attackDirection = Quaternion.Euler(0, degrees * sign, 0) * Vector3.back
                    };
                    var query = new PlayerDefenseQuery(true, true, true, true, true, false, false,
                        true, false, true, policy: _policy, forward: Vector3.forward, rules: rules);
                    var hit = HitContext.Create(HitRequest.FromAttackData(attack), null);
                    var result = DefenseResolver.ResolvePlayerDefense(query, hit);
                    Assert.That(result.Outcome, Is.EqualTo(blocked ? DefenseOutcome.Block : DefenseOutcome.None));
                    Assert.IsTrue(result.ShouldApplyDamage);
                    Assert.AreEqual(DefenseOutcome.UnblockableHit,
                        ResolveDefense(query, AttackDefenseType.Unblockable).Outcome);
                }
            }
            finally { Object.DestroyImmediate(rules); }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void 쌍검_난무는_재생횟수와_무관하게_반초마다_한칸을_소모한다(int fps)
        {
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<PlayerGuardRulesSO>(
                "Assets/10.Datas/Combat/PlayerGuard_Dual.asset");
            Assert.IsNotNull(rules);
            float spent = 0f, left = 3f;
            for (int i = 1; i <= fps * 2; i++)
            {
                left = rules.BurnMomentum(left, 1f / fps, ref spent);
                float elapsed = (float)i / fps;
                Assert.That(left, Is.EqualTo(Mathf.Max(0, 3f - elapsed * 2f)).Within(0.0001f));
                int expected = i * 10 < fps * 3 ? 0 : i * 10 < fps * 8 ? 1 : i * 10 < fps * 13 ? 2 : 3;
                Assert.AreEqual(expected, rules.CrossTier(spent), $"유지 {elapsed}초");
                Assert.That(rules.FlurrySpeed(spent), Is.EqualTo(i * 2 < fps ? 1f : i < fps ? 1.09f : 1.18f).Within(0.0001f));
            }
            Assert.That(spent, Is.EqualTo(3f).Within(0.0001f));
        }

        [Test]
        public void 강공격_유지와_모으기_진입을_구분하고_입력_초기화로_둘_다_해제한다()
        {
            var inputs = new MovementController.PlayerCharacterInputs { HeavyHeld = true };
            inputs.ClearInputConditions();
            Assert.IsTrue(inputs.HeavyHeld);
            Assert.IsFalse(inputs.ChargeAttackHeld);
            inputs.ChargeAttackHeld = true;
            inputs.ClearAll();
            Assert.IsFalse(inputs.HeavyHeld);
            Assert.IsFalse(inputs.ChargeAttackHeld);
        }

        [Test]
        public void 난무는_보유량을_넘겨_태우지_않고_빈_기세로는_기본_교차베기를_쓴다()
        {
            var rules = UnityEditor.AssetDatabase.LoadAssetAtPath<PlayerGuardRulesSO>(
                "Assets/10.Datas/Combat/PlayerGuard_Dual.asset");
            Assert.IsNotNull(rules);
            float spent = 0;
            Assert.AreEqual(0, rules.BurnMomentum(0, 1f, ref spent));
            Assert.AreEqual(0, rules.CrossTier(spent));
            Assert.AreEqual(0, rules.BurnMomentum(1.4f, 2f, ref spent));
            Assert.AreEqual(1.4f, spent);
            Assert.AreEqual(1, rules.CrossTier(spent));
        }

        [Test]
        public void 쌍검은_일반_방어만_누적하고_교대하면_초기화한다()
        {
            var rules = ScriptableObject.CreateInstance<PlayerGuardRulesSO>();
            try
            {
                rules.repeatWindow = 1.5f;
                var defense = new PlayerDefenseController(null, 3, 3f, 1f, 1f, 1f, 1f, 0.3f, 0.25f);
                defense.BindRules(rules);
                defense.BeginGuard();
                defense.CommitGuardOutcome(DefenseOutcome.PerfectGuard);
                Assert.AreEqual(DefenseOutcome.Block, defense.PreviewGuardOutcome(false));
                defense.CommitGuardOutcome(DefenseOutcome.Block);
                defense.EndGuard();
                defense.BeginGuard();
                Assert.AreEqual(DefenseOutcome.PerfectGuard, defense.PreviewGuardOutcome(true));
                Assert.AreEqual(DefenseOutcome.GuardBreak, defense.PreviewGuardOutcome(false));
                defense.BindRules(rules);
                Assert.AreEqual(DefenseOutcome.Block, defense.PreviewGuardOutcome(false));
            }
            finally { Object.DestroyImmediate(rules); }
        }

        [Test]
        public void 방패는_여섯번째까지_방어하고_다시_들기를_제한한다()
        {
            var rules = ScriptableObject.CreateInstance<PlayerGuardRulesSO>();
            try
            {
                rules.halfAngleRadians = Mathf.PI / 2;
                rules.blockLimit = 6;
                rules.perfectRearm = 0.25f;
                rules.perfectWindow = 0.2f;
                rules.lowerReset = 0.8f;
                rules.maxPower = 3;
                rules.perfectPower = 2;
                rules.blockPower = 1;
                var defense = new PlayerDefenseController(null, 3, 3f, 1f, 1f, 1f, 1f, 0.3f, 0.25f);
                defense.BindRules(rules);
                defense.BeginGuard();
                Assert.AreEqual(0.2f, defense.PerfectGuardWindowDuration);
                defense.CommitGuardOutcome(DefenseOutcome.PerfectGuard);
                Assert.AreEqual(2, defense.ShieldPower);
                defense.EndGuard();
                defense.BeginGuard();
                Assert.AreEqual(0f, defense.PerfectGuardWindowDuration);
                for (int i = 1; i < 6; i++)
                {
                    Assert.IsTrue(defense.CanGuard());
                    Assert.AreEqual(DefenseOutcome.Block, defense.PreviewGuardOutcome(false));
                    defense.CommitGuardOutcome(DefenseOutcome.Block);
                }
                Assert.AreEqual(3, defense.ShieldPower);
                Assert.IsFalse(defense.CanGuard());
            }
            finally { Object.DestroyImmediate(rules); }
        }

        [Test]
        public void 반사피해는_발사공격력을_고정하고_현재_대상방어를_사용한다()
        {
            var sourceObject = new GameObject("발사 수치 검사"); sourceObject.SetActive(false);
            var reflectorObject = new GameObject("반사 수치 검사"); reflectorObject.SetActive(false);
            var targetObject = new GameObject("현재 방어 검사"); targetObject.SetActive(false);
            try
            {
                var source = sourceObject.AddComponent<MonsterActor>();
                var reflector = reflectorObject.AddComponent<PlayerActor>();
                var target = targetObject.AddComponent<MonsterActor>();
                foreach (var actor in new GameActor[] { source, reflector, target })
                {
                    var ability = actor.gameObject.AddComponent<UPlayGround.Gameplay.Ability.AbilitySystemComponent>();
                    ability.EnsureInitialized();
                    typeof(GameActor).GetProperty(nameof(GameActor.AbilitySystem)).SetValue(actor, ability);
                    ability.Attributes.SetBase(global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower, 3f);
                }
                var attack = new AttackData { attacker = source, damage = 10f, criticalMultiplier = 2f };
                var snapshot = new ProjectileDamageSource(attack).ReflectedBy(reflector);
                attack.attacker = reflector; attack.projectileDamageSource = snapshot;
                source.AbilitySystem.Attributes.SetBase(global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower, 99f);
                reflector.AbilitySystem.Attributes.SetBase(global::UPlayGround.Data.Stat.Attributes.Combat.AttackPower, 999f);
                target.AbilitySystem.Attributes.SetBase(global::UPlayGround.Data.Stat.Attributes.Combat.Defense, 0.5f);
                UnityEngine.Object.DestroyImmediate(sourceObject);
                HitRequest request = HitRequest.FromAttackData(attack);
                DamageResult result = DamageResolver.ResolveMonsterDamage(target, HitContext.Create(request, target), null);
                Assert.That(result.AttackerPower, Is.EqualTo(3f));
                Assert.That(result.FinalDamage, Is.EqualTo(30f).Within(0.001f));
                target.AbilitySystem.Attributes.SetBase(global::UPlayGround.Data.Stat.Attributes.Combat.Defense, 0f);
                result = DamageResolver.ResolveMonsterDamage(target, HitContext.Create(request, target), null);
                Assert.That(result.FinalDamage, Is.EqualTo(60f).Within(0.001f));
                UnityEngine.Object.DestroyImmediate(reflectorObject);
                var ledger = new CombatContributionLedger(); ledger.Record(request, result.FinalDamage);
                Assert.That(ledger.CreateKillContext(target).TotalRecordedDamage, Is.EqualTo(60f));
            }
            finally
            {
                if (sourceObject != null) UnityEngine.Object.DestroyImmediate(sourceObject);
                if (reflectorObject != null) UnityEngine.Object.DestroyImmediate(reflectorObject);
                UnityEngine.Object.DestroyImmediate(targetObject);
            }
        }

        [Test]
        public void 투사체_세경로와_방어타입은_배타적이고_마지막내구도도_소모하지않는다()
        {
            var go = new GameObject("투사체 방어 후보");
            try
            {
                var runtime = go.AddComponent<ProjectileRuntime>();
                for (int source = 0; source < 3; source++)
                for (int type = 0; type < 3; type++)
                for (int eligible = 0; eligible < 2; eligible++)
                {
                    var attack = new AttackData
                    {
                        isProjectile = true, isReflectableProjectile = eligible == 1,
                        defenseType = (AttackDefenseType)type, attackDirection = Vector3.back,
                        projectileContact = new ProjectileContact(runtime, 1, 1, 1, 0f, Vector3.zero),
                    };
                    var query = new PlayerDefenseQuery(source == 0, source == 0, true, true, true,
                        false, false, true, true, source == 1, DefenseOutcome.GuardBreak, _policy,
                        true, false, Vector3.forward, 7, 8, 9);
                    DefenseResult result = DefenseResolver.ResolvePlayerDefense(query,
                        HitContext.Create(HitRequest.FromAttackData(attack), null));
                    bool success = type == 0 && eligible == 1;
                    Assert.That(result.ProjectileSource != ProjectileDefenseSource.None, Is.EqualTo(success));
                    if (success)
                    {
                        Assert.That(result.ShouldApplyDamage, Is.False);
                        Assert.That(result.Outcome, Is.EqualTo(source == 0 ? DefenseOutcome.PerfectGuard : DefenseOutcome.AttackClash));
                        Assert.That(result.ProjectileSource, Is.EqualTo(source == 0 ? ProjectileDefenseSource.Guard
                            : source == 1 ? ProjectileDefenseSource.Assist : ProjectileDefenseSource.Attack));
                        Assert.That(result.DefenseActionId, Is.EqualTo(source == 0 ? 7ul : source == 1 ? 9ul : 8ul));
                    }
                    else if (source == 0 && type != 2) Assert.That(result.Outcome, Is.EqualTo(DefenseOutcome.GuardBreak));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [TestCase(0f, 1f, true)]
        [TestCase(1f, 0f, false)]
        [TestCase(0f, -1f, false)]
        public void 플레이어_가드는_정면에서_온_공격만_막는다(float x, float z, bool isFront)
        {
            _policy.guardFrontAngle = 140f;
            var query = new PlayerDefenseQuery(true, true, false, false, false, false, false, true, false,
                policy: _policy, forward: Vector3.forward);
            var attack = new AttackData { attackDirection = -new Vector3(x, 0f, z) };

            DefenseResult result = DefenseResolver.ResolvePlayerDefense(query,
                HitContext.Create(HitRequest.FromAttackData(attack), null));

            Assert.That(result.Outcome, Is.EqualTo(isFront ? DefenseOutcome.Block : DefenseOutcome.None));
            Assert.That(result.ShouldApplyDamage, Is.EqualTo(!isFront));
        }

        [TestCase(1f, 30f, AttackReactionType.Hit, DefenseOutcome.Block)]
        [TestCase(1f, 36f, AttackReactionType.Hit, DefenseOutcome.GuardBreak)]
        [TestCase(1f, 30f, AttackReactionType.Heavy, DefenseOutcome.GuardBreak)]
        [TestCase(-1f, 100f, AttackReactionType.Heavy, DefenseOutcome.None)]
        public void 몬스터_가드는_정면만_막고_강한_공격에_깨진다(
            float sourceZ, float poiseDamage, AttackReactionType reaction, DefenseOutcome expected)
        {
            _policy.guardFrontAngle = 140f;
            _policy.monsterGuardBreakPoiseDamage = CombatDefensePolicySO.DefaultMonsterGuardBreakPoiseDamage;
            _policy.monsterGuardBreakOnHeavyReaction = true;
            var query = new MonsterDefenseQuery(true, true, Vector3.forward, _policy);
            var attack = new AttackData
            {
                attackDirection = new Vector3(0f, 0f, -sourceZ),
                poiseDamage = poiseDamage,
                reactionType = reaction,
            };

            DefenseResult result = DefenseResolver.ResolveMonsterDefense(query,
                HitContext.Create(HitRequest.FromAttackData(attack), null));

            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.ShouldApplyDamage, Is.EqualTo(expected != DefenseOutcome.Block));
        }

        [SetUp]
        public void SetUp()
        {
            _policy = ScriptableObject.CreateInstance<CombatDefensePolicySO>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_policy != null)
                Object.DestroyImmediate(_policy);
        }

        [Test]
        public void 미설정_오버라이드는_기존값을_보존한다()
        {
            Assert.That(_policy.ResolvePerfectGuardWindow(0.3f), Is.EqualTo(0.3f));
            Assert.That(_policy.ResolvePerfectDodgeWindow(0.25f), Is.EqualTo(0.25f));
            Assert.That(_policy.ResolveMaxGuardCount(3), Is.EqualTo(3));
            Assert.That(_policy.ResolveGuardResetDelay(3f), Is.EqualTo(3f));
            Assert.That(_policy.ResolveAssistParryWindow(0.4f), Is.EqualTo(0.4f));
        }

        [Test]
        public void 설정된_오버라이드만_방어튜닝값을_교체한다()
        {
            _policy.perfectGuardWindowSeconds = 0.18f;
            _policy.perfectDodgeWindowSeconds = 0.12f;
            _policy.maxGuardCount = 5;
            _policy.guardResetDelaySeconds = 1.75f;
            _policy.assistParryWindowSeconds = 0.55f;

            Assert.That(_policy.ResolvePerfectGuardWindow(0.3f), Is.EqualTo(0.18f));
            Assert.That(_policy.ResolvePerfectDodgeWindow(0.25f), Is.EqualTo(0.12f));
            Assert.That(_policy.ResolveMaxGuardCount(3), Is.EqualTo(5));
            Assert.That(_policy.ResolveGuardResetDelay(3f), Is.EqualTo(1.75f));
            Assert.That(_policy.ResolveAssistParryWindow(0.4f), Is.EqualTo(0.55f));
        }

        [Test]
        public void 성공유형에_맞는_피드백프로필을_반환한다()
        {
            var parry = DefenseSuccessFeedbackProfile.CreateDefault(DefenseSuccessType.Parry);
            var guard = DefenseSuccessFeedbackProfile.CreateDefault(DefenseSuccessType.PerfectGuard);
            var dodge = DefenseSuccessFeedbackProfile.CreateDefault(DefenseSuccessType.PerfectDodge);
            _policy.parryFeedback = parry;
            _policy.perfectGuardFeedback = guard;
            _policy.perfectDodgeFeedback = dodge;

            Assert.That(_policy.GetFeedbackProfile(DefenseSuccessType.Parry), Is.SameAs(parry));
            Assert.That(_policy.GetFeedbackProfile(DefenseSuccessType.PerfectGuard), Is.SameAs(guard));
            Assert.That(_policy.GetFeedbackProfile(DefenseSuccessType.PerfectDodge), Is.SameAs(dodge));
        }

        [Test]
        public void 공격출처는_CombatResult입력까지_보존된다()
        {
            var attack = new AttackData
            {
                abilityId = "Boss.Golem.Smash",
                abilityVariantId = "Phase2",
                motionKey = "Golem.Smash",
                attackKind = AttackKind.SkillAttack,
                damage = 42f,
            };

            HitRequest request = HitRequest.FromAttackData(attack);
            HitContext context = HitContext.Create(request, null);

            Assert.That(context.AbilityId, Is.EqualTo("Boss.Golem.Smash"));
            Assert.That(context.AbilityVariantId, Is.EqualTo("Phase2"));
            Assert.That(context.MotionKey, Is.EqualTo("Golem.Smash"));
            Assert.That(context.AttackKind, Is.EqualTo(AttackKind.SkillAttack));
        }

        [Test]
        public void 피니시_MotionEvent는_일반_브레이크공격과_구분되는_요청을_만든다()
        {
            HitRequest request = HitRequest.CreateFinishAttack(
                null,
                null,
                Vector3.forward);

            Assert.That(request.AttackKind, Is.EqualTo(AttackKind.FinishAttack));
            Assert.That(request.IsSpecialBreak, Is.False);
            Assert.That(request.AttackDirection, Is.EqualTo(Vector3.forward));
        }

        [TestCase(DefenseOutcome.Block, false)]
        [TestCase(DefenseOutcome.PerfectGuard, false)]
        [TestCase(DefenseOutcome.GuardBreak, true)]
        public void 가드_세부결과가_최종_방어결과로_보존된다(
            DefenseOutcome guardOutcome,
            bool shouldApplyDamage)
        {
            PlayerDefenseQuery query = CreateDefenseQuery(
                isGuarding: true,
                isGuardState: true,
                guardOutcome: guardOutcome);

            DefenseResult result = ResolveDefense(query, AttackDefenseType.Parryable);

            Assert.That(result.Outcome, Is.EqualTo(guardOutcome));
            Assert.That(result.ShouldApplyDamage, Is.EqualTo(shouldApplyDamage));
        }

        [Test]
        public void 공격중_충돌방어는_공격쳐내기로_구분된다()
        {
            PlayerDefenseQuery query = CreateDefenseQuery(
                isAttackState: true,
                isAttackCollisionActive: true,
                isCurrentAttackParryCapable: true);

            DefenseResult result = ResolveDefense(query, AttackDefenseType.Parryable);

            Assert.That(result.Outcome, Is.EqualTo(DefenseOutcome.AttackClash));
            Assert.That(result.ShouldApplyDamage, Is.False);
        }

        [Test]
        public void 퍼펙트도지창의_무적피격은_퍼펙트도지로_확정된다()
        {
            PlayerDefenseQuery query = CreateDefenseQuery(
                isPerfectDodgeState: true,
                isPerfectDodgeWindow: true,
                canTakeDamage: false);

            DefenseResult result = ResolveDefense(query, AttackDefenseType.Parryable);

            Assert.That(result.Outcome, Is.EqualTo(DefenseOutcome.PerfectDodge));
            Assert.That(result.ShouldApplyDamage, Is.False);
        }

        [Test]
        public void 일반투사체는_강제쳐내기설정이어도_공격쳐내기가_성립하지않는다()
        {
            PlayerDefenseQuery query = CreateDefenseQuery(alwaysParry: true);

            DefenseResult result = ResolveDefense(
                query,
                AttackDefenseType.Parryable,
                isProjectile: true,
                isReflectableProjectile: false);

            Assert.That(result.Outcome, Is.EqualTo(DefenseOutcome.None));
            Assert.That(result.ShouldApplyDamage, Is.True);
        }

        [Test]
        public void 언블로커블은_가드보다_우선해_피해결과가_된다()
        {
            PlayerDefenseQuery query = CreateDefenseQuery(
                isGuarding: true,
                isGuardState: true,
                guardOutcome: DefenseOutcome.PerfectGuard);

            DefenseResult result = ResolveDefense(query, AttackDefenseType.Unblockable);

            Assert.That(result.Outcome, Is.EqualTo(DefenseOutcome.UnblockableHit));
            Assert.That(result.ShouldApplyDamage, Is.True);
        }

        [Test]
        public void 가드내구도_미리보기는_상태를_바꾸지않고_브레이크를_예측한다()
        {
            var controller = new PlayerDefenseController(
                owner: null,
                maxGuardCount: 2,
                guardResetDelay: 3f,
                perfectGuardCounterWindow: 1f,
                parryCounterWindow: 1f,
                dodgeCounterWindow: 1f,
                assistParryWindow: 1f,
                perfectGuardWindow: 0.3f,
                perfectDodgeWindow: 0.25f);

            Assert.That(controller.PreviewGuardOutcome(false), Is.EqualTo(DefenseOutcome.Block));
            Assert.That(controller.GuardHitCount, Is.Zero);

            controller.CommitGuardOutcome(DefenseOutcome.Block);

            Assert.That(controller.GuardHitCount, Is.EqualTo(1));
            Assert.That(controller.PreviewGuardOutcome(true), Is.EqualTo(DefenseOutcome.GuardBreak));
            Assert.That(controller.GuardHitCount, Is.EqualTo(1));

            controller.CommitGuardOutcome(DefenseOutcome.GuardBreak);
            controller.ConfirmGuardBreak();

            Assert.That(controller.GuardHitCount, Is.Zero);
            Assert.That(controller.CanGuard(), Is.False);
        }

        private PlayerDefenseQuery CreateDefenseQuery(
            bool isGuarding = false,
            bool isGuardState = false,
            bool isAttackState = false,
            bool isAttackCollisionActive = false,
            bool isCurrentAttackParryCapable = false,
            bool isPerfectDodgeState = false,
            bool isPerfectDodgeWindow = false,
            bool canTakeDamage = true,
            bool alwaysParry = false,
            DefenseOutcome guardOutcome = DefenseOutcome.Block)
        {
            return new PlayerDefenseQuery(
                isGuarding,
                isGuardState,
                isAttackState,
                isAttackCollisionActive,
                isCurrentAttackParryCapable,
                isPerfectDodgeState,
                isPerfectDodgeWindow,
                canTakeDamage,
                alwaysParry,
                guardOutcome: guardOutcome,
                policy: _policy);
        }

        private static DefenseResult ResolveDefense(
            in PlayerDefenseQuery query,
            AttackDefenseType defenseType,
            bool isProjectile = false,
            bool isReflectableProjectile = false)
        {
            var attack = new AttackData
            {
                defenseType = defenseType,
                isProjectile = isProjectile,
                isReflectableProjectile = isReflectableProjectile,
            };
            HitRequest request = HitRequest.FromAttackData(attack);
            HitContext hit = HitContext.Create(request, null);
            return DefenseResolver.ResolvePlayerDefense(query, hit);
        }
    }
}
