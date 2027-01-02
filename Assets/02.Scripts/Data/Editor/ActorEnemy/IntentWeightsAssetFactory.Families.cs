#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UPlayGround.AI.CombatDecision;

namespace UPlayGround.Data.Enemy.EditorTools
{
    /// <summary>
    /// 몬스터 계열마다 따로 쓰는 의도 가중치를 만든다.
    /// 공용 프로필과 달리 플레이어에게 빈틈이 없으면 응징을 고르지 않는다.
    /// </summary>
    public static partial class IntentWeightsAssetFactory
    {
        private static readonly (string name, Action<EnemyIntentWeightsSO> build)[] s_families =
        {
            ("IW_Puglin", BuildPuglin),
            ("IW_Imp", BuildImp),
            ("IW_MoonMoth", BuildMoonMoth),
            ("IW_SkeletonFrontline", BuildSkeletonFrontline),
            ("IW_SkeletonDuelist", BuildSkeletonDuelist),
            ("IW_SkeletonArcher", BuildSkeletonArcher),
            ("IW_SpiderMinion", BuildSpiderMinion),
            ("IW_SpiderQueen", BuildSpiderQueen),
            ("IW_Ent", BuildEnt),
            ("IW_StumpTreant", BuildStumpTreant),
            ("IW_Lich", BuildLich),
            ("IW_P09_GreatSword", BuildP09GreatSword),
            ("IW_P09_DoubleAxe", BuildP09DoubleAxe),
            ("IW_P09_DualBlade", BuildP09DualBlade),
            ("IW_P09_SwordShield", BuildP09SwordShield),
            ("IW_P09_Spear", BuildP09Spear),
            ("IW_P09_Bow", BuildP09Bow)
        };

        /// <summary>계열 프로필 중 아직 없는 것만 만든다. 손으로 조정한 에셋은 건드리지 않는다.</summary>
        [UPlayGround.EditorTools.UPlaygroundTool("UPlayGround/적/의도 가중치/계열 프로필 누락분 생성")]
        public static void GenerateMissingFamilies()
        {
            EnsureFolder();
            int created = 0;
            foreach (var (name, build) in s_families)
            {
                if (AssetDatabase.LoadAssetAtPath<EnemyIntentWeightsSO>($"{AssetFolder}/{name}.asset") != null) continue;
                CreateOrUpdate(name, build);
                created++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[IntentWeights] 계열 프로필 {created}개 생성, {s_families.Length - created}개 유지.");
        }

        private static void PunishOnlyOpenings(EnemyIntentWeightsSO so)
            => so.punish.multipliers.Add(Mul("NoOpening", 0f, ConditionMode.All,
                T(IntentConditionId.IsPlayerRecovering, true),
                T(IntentConditionId.IsPlayerStaggered, true)));

        /// <summary>막는 모션이 없는 적은 방어 의도를 고르지 않는다.</summary>
        private static void NeverDefend(EnemyIntentWeightsSO so)
        {
            so.defend.baseScore = 0f;
            so.defend.baseContinuous = new List<ContinuousContribution>();
            so.defend.bonuses = new List<ConditionBonus>();
        }

        /// <summary>물러서지 않는 적. 후퇴와 거리 두기를 고르지 않는다.</summary>
        private static void NeverBackOff(EnemyIntentWeightsSO so)
        {
            so.retreat.baseScore = 0f;
            so.retreat.baseContinuous = new List<ContinuousContribution>();
            so.retreat.bonuses = new List<ConditionBonus>();
            so.keepDistance.baseScore = 0f;
            so.keepDistance.bonuses = new List<ConditionBonus>();
        }

        private static void BuildPuglin(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.14f;
            so.pressure.baseScore = 0.20f;
            so.retreat.bonuses[1].amount = 0.30f; // 맞으면 움츠린다
            so.keepDistance.baseScore = 0.02f;
        }

        private static void BuildImp(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.05f;
            so.punish.bonuses[0].amount = 0.60f;
            so.pressure.baseScore = 0.24f;
            so.pressure.baseContinuous[1] = new ContinuousContribution(ContinuousValueId.CircleWeight, 0.34f);
            so.retreat.baseScore = 0.08f;
            so.keepDistance.baseScore = 0.10f;
        }

        private static void BuildMoonMoth(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.04f;
            so.punish.bonuses[0].amount = 0.60f;
            so.pressure.baseScore = 0.08f;
            so.chase.bonuses[0].amount = 0.30f;
            so.keepDistance.baseScore = 0.24f;
        }

        private static void BuildSkeletonFrontline(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            NeverBackOff(so);
            so.attack.baseScore = 0.20f;
            so.chase.baseScore = 0.10f;
            so.chase.bonuses[0].amount = 0.60f;
            so.pressure.baseScore = 0.08f;
        }

        private static void BuildSkeletonDuelist(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.05f;
            so.attack.bonuses[0].amount = 0.34f;
            so.punish.bonuses[0].amount = 0.62f;
            so.counter.baseScore = 0.12f;
            so.counter.bonuses[0].amount = 0.28f;
            so.keepDistance.baseScore = 0.14f;
        }

        private static void BuildSkeletonArcher(EnemyIntentWeightsSO so)
        {
            BuildRangedCaster(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.counter.baseScore = 0f;
            so.keepDistance.baseScore = 0.16f;
        }

        private static void BuildSpiderMinion(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.22f;
            so.pressure.baseScore = 0.22f;
            so.pressure.baseContinuous[1] = new ContinuousContribution(ContinuousValueId.CircleWeight, 0.30f);
            so.keepDistance.baseScore = 0f;
            so.recover.baseScore = 0f;
        }

        private static void BuildSpiderQueen(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.14f;
            so.punish.bonuses[0].amount = 0.55f;
            so.counter.baseScore = 0.08f;
            so.keepDistance.baseScore = 0.08f;
        }

        private static void BuildEnt(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            so.attack.baseScore = 0.14f;
            so.counter.baseScore = 0.10f;
            so.pressure.baseScore = 0.08f;
            so.retreat.baseScore = 0f;
        }

        private static void BuildStumpTreant(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            NeverBackOff(so);
            so.attack.baseScore = 0.24f;
            so.pressure.baseScore = 0.02f;
            so.chase.baseScore = 0.08f;
        }

        private static void BuildLich(EnemyIntentWeightsSO so)
        {
            BuildRangedCaster(so);
            PunishOnlyOpenings(so);
            NeverDefend(so);
            so.attack.baseScore = 0.12f;
            so.punish.bonuses[0].amount = 0.55f;
            so.keepDistance.baseScore = 0.14f;
        }

        private static void BuildP09GreatSword(EnemyIntentWeightsSO so)
        {
            BuildAggressiveMelee(so);
            PunishOnlyOpenings(so);
            so.attack.baseScore = 0.10f;
            so.punish.bonuses[0].amount = 0.65f;
            so.keepDistance.baseScore = 0.12f;
        }

        private static void BuildP09DoubleAxe(EnemyIntentWeightsSO so)
        {
            BuildAggressiveMelee(so);
            PunishOnlyOpenings(so);
            so.attack.baseScore = 0.24f;
            so.pressure.baseScore = 0.22f;
            so.keepDistance.baseScore = 0f;
        }

        private static void BuildP09DualBlade(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            so.pressure.baseScore = 0.24f;
            so.punish.bonuses[0].amount = 0.52f;
            so.retreat.baseScore = 0.05f;
        }

        private static void BuildP09SwordShield(EnemyIntentWeightsSO so)
        {
            BuildDefensiveShield(so);
            PunishOnlyOpenings(so);
            so.punish.bonuses[0].amount = 0.50f;
        }

        private static void BuildP09Spear(EnemyIntentWeightsSO so)
        {
            BuildDefaultMelee(so);
            PunishOnlyOpenings(so);
            so.punish.bonuses[0].amount = 0.55f;
            so.keepDistance.baseScore = 0.18f;
            so.keepDistance.bonuses[0].amount = 0.42f;
            so.counter.baseScore = 0.08f;
        }

        private static void BuildP09Bow(EnemyIntentWeightsSO so)
        {
            BuildRangedCaster(so);
            PunishOnlyOpenings(so);
        }
    }
}
#endif
