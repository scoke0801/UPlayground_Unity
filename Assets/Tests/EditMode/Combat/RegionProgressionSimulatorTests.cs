using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UPlayGround.Data.Balance;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.World;

namespace UPlayGround.Combat.Tests
{
    /// <summary>권역 성장 시뮬레이터의 권역 귀속·레벨 진행·보상 모델·인접 판정을 고정 입력으로 검증한다.</summary>
    public sealed class RegionProgressionSimulatorTests
    {
        private static readonly Func<int, long> FlatCurve = _ => 100;
        private RegionProgressionProfileSO _profile;

        [SetUp]
        public void SetUp()
        {
            _profile = ScriptableObject.CreateInstance<RegionProgressionProfileSO>();
            _profile.regions.Add(new RegionProgressionRegion
            {
                regionId = "A", displayName = "시작", tier = 0, targetLevelMin = 1, targetLevelMax = 3,
                cellIdPrefixes = new List<string> { "A" }, anchorXZ = new Vector2(0f, 0f),
            });
            _profile.regions.Add(new RegionProgressionRegion
            {
                regionId = "W", displayName = "숲", tier = 1, targetLevelMin = 5, targetLevelMax = 8,
                cellIdPrefixes = new List<string> { "W" }, anchorXZ = new Vector2(1000f, 0f), questExp = 100,
            });
            _profile.routes.Add(new RegionProgressionRoute { routeName = "기본", regionOrder = new List<string> { "A", "W" } });
            _profile.playStyles.Add(new RegionProgressionPlayStyle
            {
                styleName = "전부", encounterClearRatio = 1f, fightsBosses = true, respawnClears = 0f, questCompletionRatio = 1f,
            });
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_profile);
        }

        [Test]
        public void AssignRegion_UsesLongestPrefixThenNearestAnchor()
        {
            _profile.regions[1].cellIdPrefixes.Add("AW");

            Assert.AreEqual("A", RegionProgressionSimulator.AssignRegion(_profile, "A01", 900f, 0f).regionId);
            Assert.AreEqual("W", RegionProgressionSimulator.AssignRegion(_profile, "AW1", 0f, 0f).regionId);
            Assert.AreEqual("W", RegionProgressionSimulator.AssignRegion(_profile, "", 950f, 10f).regionId);
        }

        [Test]
        public void Run_DefinitionFlat_LevelsFromFlatExpAndJudgesWall()
        {
            var encounters = new List<RegionEncounter>
            {
                Encounter("A01", "A", 1, 150),
                Encounter("A02", "A", 2, 150),
                Encounter("W01", "W", 12, 50),
            };

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            RegionRouteResult route = report.Routes[0];
            Assert.AreEqual(1, route.Steps[0].ArrivalLevel);
            Assert.AreEqual(4, route.Steps[0].ExitLevel, "300 EXP / 100 per level");
            Assert.AreEqual(RegionDifficultyVerdict.Wall, route.Steps[1].Verdict, "Lv.12 vs arrival Lv.4");
            Assert.IsTrue(route.Steps[1].ArrivesBelowTarget);
            Assert.AreEqual(150, route.Steps[1].ExpGained, "kill 50 + quest 100");
            Assert.AreEqual(5, route.FinalLevel);
        }

        [Test]
        public void RewardModels_ScaleWithPlacementLevel()
        {
            RegionEncounter encounter = Encounter("W01", "W", 11, 10);
            encounter.Grade = MonsterActorGrade.Elite;
            _profile.placementExpPerLevelRate = 0.1f;
            var settings = ScriptableObject.CreateInstance<MonsterRespawnSettingsSO>();
            settings.sameLevelKillExpRatio = 0.2f;
            settings.eliteKillExpMultiplier = 2f;
            settings.eliteRewardMultiplier = 1.5f;
            _profile.respawnSettings = settings;

            try
            {
                double flat = RegionProgressionSimulator.GetFirstKillExp(_profile, RegionExpRewardModel.DefinitionFlat, encounter, FlatCurve);
                double scaled = RegionProgressionSimulator.GetFirstKillExp(_profile, RegionExpRewardModel.PlacementLevelScaled, encounter, FlatCurve);
                double curve = RegionProgressionSimulator.GetFirstKillExp(_profile, RegionExpRewardModel.LevelCurve, encounter, FlatCurve);
                double flatRespawn = RegionProgressionSimulator.GetRespawnKillExp(_profile, RegionExpRewardModel.DefinitionFlat, encounter, FlatCurve);
                double curveRespawn = RegionProgressionSimulator.GetRespawnKillExp(_profile, RegionExpRewardModel.LevelCurve, encounter, FlatCurve);

                Assert.AreEqual(10.0, flat, 1e-6);
                Assert.AreEqual(10.0 * Math.Pow(1.1, 10), scaled, 1e-6);
                // 곡선 미지정 → 폴백 round(100 * 11^1.5) = 3648, × 0.2 × 정예 2 = 1459.2 → 1459
                Assert.AreEqual(1459.0, curve, 1e-6);
                Assert.AreEqual(15.0, flatRespawn, 1e-6, "정의 보상은 재생성 시 등급 배율");
                Assert.AreEqual(curve, curveRespawn, 1e-6, "곡선 보상은 등급이 이미 들어 있어 재생성 배율을 다시 곱하지 않음");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void CalculateKillExp_UsesAssignedCurveAndGrade()
        {
            var settings = ScriptableObject.CreateInstance<MonsterRespawnSettingsSO>();
            var curve = ScriptableObject.CreateInstance<LevelCurveSO>();
            try
            {
                curve.explicitTable = new List<int> { 100, 200, 400 };
                settings.killExpLevelCurve = curve;
                settings.sameLevelKillExpRatio = 0.1f;
                settings.bossKillExpMultiplier = 5f;

                Assert.AreEqual(40, settings.CalculateKillExp(MonsterActorGrade.Normal, 3));
                Assert.AreEqual(100, settings.CalculateKillExp(MonsterActorGrade.Boss, 2));
                Assert.AreEqual(6, settings.CalculateKillExp(MonsterActorGrade.Weak, 0), "레벨 0은 1로 보정: 100 × 0.1 × 약체 0.6");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(curve);
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void RespawnDecay_DefaultsAreIdentity_AndConfiguredCurveFloorsAndClamps()
        {
            var settings = ScriptableObject.CreateInstance<MonsterRespawnSettingsSO>();
            try
            {
                for (int n = 0; n <= 5; n++)
                {
                    Assert.AreEqual(1f, settings.GetRespawnExpMultiplier(n), 1e-6f, "기본값은 감쇠 없음");
                    Assert.AreEqual(1f, settings.GetRespawnDropScale(n), 1e-6f);
                }

                settings.respawnExpFirst = 0.5f;
                settings.respawnExpDecayPerCount = 0.8f;
                settings.respawnExpFloor = 0.2f;
                settings.respawnDropScaleFirst = 0.8f;
                settings.respawnDropScaleDecayPerCount = 0.9f;
                settings.respawnDropScaleFloor = 0.5f;

                Assert.AreEqual(1f, settings.GetRespawnExpMultiplier(0), 1e-6f, "횟수 0은 첫 처치");
                Assert.AreEqual(0.5f, settings.GetRespawnExpMultiplier(1), 1e-6f);
                Assert.AreEqual(0.4f, settings.GetRespawnExpMultiplier(2), 1e-6f);
                Assert.AreEqual(0.32f, settings.GetRespawnExpMultiplier(3), 1e-6f);
                Assert.AreEqual(0.2f, settings.GetRespawnExpMultiplier(10), 1e-6f, "하한");
                Assert.AreEqual(0.8f, settings.GetRespawnDropScale(1), 1e-6f);
                Assert.AreEqual(0.5f, settings.GetRespawnDropScale(20), 1e-6f, "드랍 하한");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Run_ExcludesBossesWhenStyleSkipsThem_AndCountsRespawnOnlyForNonPermanent()
        {
            _profile.playStyles[0].fightsBosses = false;
            _profile.playStyles[0].respawnClears = 2f;
            var boss = Encounter("A09", "A", 3, 1000);
            boss.Grade = MonsterActorGrade.Boss;
            boss.IsPermanent = true;
            var normal = Encounter("A01", "A", 1, 10);

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, new List<RegionEncounter> { boss, normal }, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            Assert.AreEqual(30, report.Routes[0].Steps[0].ExpGained, "first 10 + respawn 10 x 2, boss skipped");
        }

        [Test]
        public void Run_FlagsAdjacentLevelSpikeOnlyWithinRadius()
        {
            _profile.adjacencyRadius = 100f;
            _profile.adjacencyLevelGap = 5;
            var encounters = new List<RegionEncounter>
            {
                Encounter("A01", "A", 2, 10, 0f, 0f),
                Encounter("W01", "W", 9, 10, 60f, 0f),
                Encounter("W02", "W", 20, 10, 900f, 0f),
            };

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            Assert.AreEqual(1, report.Adjacency.Count);
            Assert.AreEqual(7, report.Adjacency[0].LevelGap);
        }

        [Test]
        public void Run_FallbackLevelGivesExpButSkipsLevelStatsAndAdjacency()
        {
            _profile.adjacencyRadius = 100f;
            RegionEncounter fallback = Encounter("", "W", 1, 40, 10f, 0f);
            fallback.LevelFromFallback = true;
            var encounters = new List<RegionEncounter>
            {
                Encounter("A01", "A", 1, 0, 5000f, 0f),
                Encounter("W01", "W", 9, 10, 0f, 0f),
                fallback,
            };

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            RegionStepResult forest = report.Routes[0].Steps[1];
            Assert.AreEqual(1, forest.EncounterCount);
            Assert.AreEqual(9, forest.MinLevel);
            Assert.AreEqual(150, forest.ExpGained, "10 + fallback 40 + quest 100");
            Assert.AreEqual(0, report.Adjacency.Count);
        }

        [Test]
        public void LevelGapMultiplier_ClampsAndIgnoresLevellessRewards()
        {
            var curve = ScriptableObject.CreateInstance<LevelCurveSO>();
            try
            {
                curve.levelGapExpStep = 0.1f;
                curve.minLevelGapExpMultiplier = 0.3f;
                curve.maxLevelGapExpMultiplier = 2f;
                curve.maxBonusLevelGap = -1;

                Assert.AreEqual(1f, curve.GetLevelGapMultiplier(0, 10), 1e-5f, "퀘스트 등 레벨 없는 보상");
                Assert.AreEqual(1.5f, curve.GetLevelGapMultiplier(15, 10), 1e-5f);
                Assert.AreEqual(0.5f, curve.GetLevelGapMultiplier(5, 10), 1e-5f);
                Assert.AreEqual(2f, curve.GetLevelGapMultiplier(30, 1), 1e-5f);
                Assert.AreEqual(0.3f, curve.GetLevelGapMultiplier(1, 30), 1e-5f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(curve);
            }
        }

        [Test]
        public void LevelGapMultiplier_CapsFarAboveLevelMonstersAtBonusGap()
        {
            var curve = ScriptableObject.CreateInstance<LevelCurveSO>();
            try
            {
                curve.explicitTable = new List<int> { 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000 };
                curve.levelGapExpStep = 0.1f;
                curve.minLevelGapExpMultiplier = 0.3f;
                curve.maxLevelGapExpMultiplier = 3f;
                curve.maxBonusLevelGap = 3;

                // Lv.2가 Lv.10 몬스터를 잡으면 Lv.5 몬스터 가치(500/1000)에 +3레벨 보정 1.3을 곱한다.
                Assert.AreEqual(0.5f * 1.3f, curve.GetLevelGapMultiplier(10, 2), 1e-5f);
                Assert.AreEqual(1.3f, curve.GetLevelGapMultiplier(5, 2), 1e-5f, "상한 안쪽은 그대로");
                // 파티 최고 Lv.7이면 상한은 Lv.10이라 Lv.2 동료는 Lv.10 몬스터 가치 그대로 최대 배율(3)까지 받는다.
                Assert.AreEqual(1.8f, curve.GetLevelGapMultiplier(10, 2, 7), 1e-5f, "후발 동료 따라잡기 유지");
                Assert.AreEqual(0.5f * 1.3f, curve.GetLevelGapMultiplier(10, 2, 2), 1e-5f, "파티 전체가 낮으면 돌진 제한");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(curve);
            }
        }

        [Test]
        public void Run_LateJoinerCatchesUpFasterWithLevelGapBonus()
        {
            _profile.party.Add(new RegionPartyMember { character = CharacterActorType.Raon, battleMember = true });
            _profile.party.Add(new RegionPartyMember { character = CharacterActorType.Lili, joinRegionId = "W", battleMember = true });
            var encounters = new List<RegionEncounter>
            {
                Encounter("A01", "A", 3, 600),
                Encounter("W01", "W", 6, 400),
            };
            Func<int, int, int, float> gap = (source, member, top) => Mathf.Clamp(1f + 0.1f * (source - member), 0.3f, 2f);

            RegionSimulationReport withGap = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat, RegionProgressionSimulator.DefaultLevelCap, null, gap);
            RegionSimulationReport withoutGap = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            RegionMemberLevel lateWith = withGap.Routes[0].Steps[1].Members[1];
            RegionMemberLevel lateWithout = withoutGap.Routes[0].Steps[1].Members[1];
            Assert.AreEqual(1, lateWith.Arrival, "합류 시 시작 레벨");
            Assert.Greater(lateWith.Exit, lateWithout.Exit, "낮은 레벨 동료가 더 빨리 따라잡는다");
        }

        [Test]
        public void Run_AdjacencyIgnoresOtherFloorsAndBosses()
        {
            _profile.adjacencyRadius = 100f;
            _profile.adjacencyLevelGap = 5;
            _profile.adjacencyMaxHeightDifference = 10f;
            RegionEncounter underground = Encounter("W01", "W", 15, 10, 20f, 0f);
            underground.Y = -30f;
            RegionEncounter boss = Encounter("W02", "W", 20, 10, 40f, 0f);
            boss.Grade = MonsterActorGrade.Boss;
            var encounters = new List<RegionEncounter> { Encounter("A01", "A", 2, 10), underground, boss };

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            Assert.AreEqual(0, report.Adjacency.Count);
        }

        [Test]
        public void Run_FlagsSpeciesOutsideAllowedRegionsAndDominance()
        {
            _profile.speciesFamilies.Add(new RegionSpeciesFamily
            {
                label = "인간형",
                actorIdPrefixes = new List<string> { "Enemy_Random" },
                allowedRegionIds = new List<string> { "A" },
            });
            RegionEncounter Make(string cell, string region, string actor)
            {
                RegionEncounter e = Encounter(cell, region, 5, 10);
                e.ActorId = actor;
                return e;
            }

            var encounters = new List<RegionEncounter>
            {
                Make("A01", "A", "Enemy_Random_M_A"),
                Make("W01", "W", "Enemy_Random_M_B"),
                Make("W02", "W", "Skeleton_X"),
                Make("W03", "W", "Imp_Y"),
            };

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            Assert.AreEqual(1, report.Species.Count);
            Assert.AreEqual("W", report.Species[0].RegionId);
            Assert.IsTrue(report.Species[0].OutsideAllowedRegion);
        }

        [Test]
        public void Run_WarnsWhenLevelIsLabelOnlyOrFallback()
        {
            RegionEncounter labelOnly = Encounter("W01", "W", 8, 10);
            labelOnly.LevelIsLabelOnly = true;
            RegionEncounter fallback = Encounter("A01", "A", 1, 0);
            fallback.LevelFromFallback = true;

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, new List<RegionEncounter> { labelOnly, fallback }, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            Assert.AreEqual(3, report.Warnings.Count, "label-only, fallback level, zero exp");
        }

        /// <summary>레벨에 비례해 강해지는 파티원과 고정 몬스터. 체력 100·방어 0·공격 1, Lv.1 파티원 유효 체력 100이 위험도 1이다.</summary>
        private sealed class LinearCombatModel : IRegionCombatModel
        {
            public float ReferenceDanger => 0.01f;

            public RegionCombatantPower GetMember(CharacterActorType character, int level)
                => new RegionCombatantPower(10f * level, 100f * level);

            public bool TryGetMonster(RegionEncounter encounter, int level, out RegionMonsterPower power)
            {
                power = new RegionMonsterPower(100f, 0f, 1f);
                return true;
            }
        }

        private RegionStepResult RunFirstStep(float uptime = 1f, float taken = 1f, bool withCompanion = false)
        {
            _profile.playStyles[0].damageUptime = uptime;
            _profile.playStyles[0].damageTakenMultiplier = taken;
            if (withCompanion)
            {
                _profile.party.Add(new RegionPartyMember { character = CharacterActorType.Raon, battleMember = true });
                _profile.party.Add(new RegionPartyMember { character = CharacterActorType.Lili, battleMember = true });
            }

            var encounters = new List<RegionEncounter> { Encounter("A01", "A", 1, 250) };
            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat,
                RegionProgressionSimulator.DefaultLevelCap, new LinearCombatModel());
            return report.Routes[0].Steps[0];
        }

        [Test]
        public void Run_ExitCombatIsStrongerThanArrival_SoSawtoothHolds()
        {
            RegionStepResult step = RunFirstStep();

            Assert.AreEqual(1, step.ArrivalLevel);
            Assert.AreEqual(3, step.ExitLevel);
            Assert.AreEqual(10f, step.Combat.FindGrade(MonsterActorGrade.Normal).MedianSoloTtk, 1e-3f);
            Assert.AreEqual(100f / 30f, step.ExitCombat.FindGrade(MonsterActorGrade.Normal).MedianSoloTtk, 1e-3f);
            Assert.IsTrue(step.SawtoothHolds);
        }

        /// <summary>스킬 ×2 DPS, 장비 ×1.5 DPS·×2 체력으로 분해가 기대 비율을 내는지 확인하는 모델.</summary>
        private sealed class BreakdownCombatModel : IRegionCombatModel, IRegionPowerBreakdownModel
        {
            public float ReferenceDanger => 0.01f;

            public RegionCombatantPower GetMember(CharacterActorType character, int level) => GetMember(character, level, true, true);

            public RegionCombatantPower GetMember(CharacterActorType character, int level, bool includeSkills, bool includeEquipment)
                => new RegionCombatantPower(10f * level * (includeSkills ? 2f : 1f) * (includeEquipment ? 1.5f : 1f), 100f * level * (includeEquipment ? 2f : 1f));

            public bool TryGetMonster(RegionEncounter encounter, int level, out RegionMonsterPower power)
            {
                power = new RegionMonsterPower(100f, 0f, 1f);
                return true;
            }
        }

        [Test]
        public void Run_PowerBreakdown_SplitsSkillEquipmentAndCompanionByLogRatio()
        {
            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, new List<RegionEncounter> { Encounter("A01", "A", 1, 250) }, FlatCurve, RegionExpRewardModel.DefinitionFlat,
                RegionProgressionSimulator.DefaultLevelCap, new BreakdownCombatModel());
            RegionStepResult step = report.Routes[0].Steps[0];

            Assert.IsTrue(step.HasPowerShare);
            Assert.AreEqual(0.3869f, step.SkillShare, 1e-3f, "ln√2 ÷ (ln√2 + ln√3)");
            Assert.AreEqual(0.6131f, step.EquipmentShare, 1e-3f);
            Assert.AreEqual(0f, step.CompanionShare, 1e-4f, "동료 없음");
            Assert.AreEqual(1f, step.SkillShare + step.EquipmentShare + step.CompanionShare, 1e-4f);
        }

        [Test]
        public void Run_ModelWithoutBreakdown_LeavesPowerShareEmpty()
        {
            Assert.IsFalse(RunFirstStep().HasPowerShare);
        }

        [Test]
        public void Run_SawtoothRequiresMinimumRelativeDrop()
        {
            var encounters = new List<RegionEncounter> { Encounter("A01", "A", 1, 100) };
            _profile.sawtoothMinDrop = 0.1f;
            Assert.IsTrue(RegionProgressionSimulator.Run(_profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat,
                RegionProgressionSimulator.DefaultLevelCap, new LinearCombatModel()).Routes[0].Steps[0].SawtoothHolds, "Lv.1→2: 처치 시간 −50%");

            _profile.sawtoothMinDrop = 0.6f;
            Assert.IsFalse(RegionProgressionSimulator.Run(_profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat,
                RegionProgressionSimulator.DefaultLevelCap, new LinearCombatModel()).Routes[0].Steps[0].SawtoothHolds, "−50%는 −60% 요구에 못 미침");
        }

        [Test]
        public void JoinLevelPolicy_FollowsRosterTopWithoutLoweringInitialOrExceedingCap()
        {
            Assert.AreEqual(1, PartyJoinLevelPolicy.ResolveJoinLevel(1, 100, 18, 0), "0이면 현행");
            Assert.AreEqual(15, PartyJoinLevelPolicy.ResolveJoinLevel(1, 100, 18, 3));
            Assert.AreEqual(5, PartyJoinLevelPolicy.ResolveJoinLevel(5, 100, 3, 3), "시작 레벨보다 낮추지 않는다");
            Assert.AreEqual(10, PartyJoinLevelPolicy.ResolveJoinLevel(1, 10, 18, 3), "상한 클램프");
            Assert.AreEqual(1, PartyJoinLevelPolicy.ResolveJoinLevel(1, 100, 0, 3), "최고 레벨이 없으면 1");
        }

        [Test]
        public void Run_JoinLevelBelowTop_LiftsLateJoinerAndKeepsDefaultBehavior()
        {
            _profile.party.Add(new RegionPartyMember { character = CharacterActorType.Raon, battleMember = true });
            _profile.party.Add(new RegionPartyMember { character = CharacterActorType.Lili, joinRegionId = "W", battleMember = false });
            var encounters = new List<RegionEncounter> { Encounter("A01", "A", 1, 600), Encounter("W01", "W", 5, 0) };

            int Joiner() => RegionProgressionSimulator.Run(_profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat)
                .Routes[0].Steps[1].Members[1].Arrival;

            Assert.AreEqual(1, Joiner(), "기본값은 시작 레벨");
            _profile.joinLevelBelowTop = 2;
            Assert.AreEqual(5, Joiner(), "주인공 Lv.7 − 2");
        }

        [Test]
        public void Run_RespawnLevelModel_RaisesRespawnExpAndAppliesMultiplier()
        {
            var settings = ScriptableObject.CreateInstance<MonsterRespawnSettingsSO>();
            try
            {
                settings.sameLevelKillExpRatio = 0.1f;
                settings.levelUpPerGameDay = 0.5f;
                settings.respawnCountPerLevel = 3;
                settings.maxRespawnLevelBonus = 20;
                _profile.respawnSettings = settings;
                var encounters = new List<RegionEncounter> { Encounter("A01", "A", 10, 1) };

                float Ratio() => RegionProgressionSimulator.Run(_profile, encounters, FlatCurve, RegionExpRewardModel.LevelCurve)
                    .Routes[0].Steps[0].RespawnExpRatio;

                Assert.AreEqual(1f, Ratio(), 1e-4f, "기본: 같은 레벨");
                _profile.respawnGameDaysPerCycle = 10f;
                Assert.AreEqual(581f / 316f, Ratio(), 0.02f, "Lv.10→15: 필요 경험치 비 (15/10)^1.5");
                _profile.respawnExpMultiplier = 0.5f;
                Assert.AreEqual(0.5f * 581f / 316f, Ratio(), 0.02f);
                _profile.respawnExpUsesBaseLevel = true;
                Assert.AreEqual(0.5f, Ratio(), 1e-3f, "배치 레벨 기준이면 레벨 상승이 경험치를 올리지 않는다");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Run_SetChainSessions_UsesGoldBandAtExitLevel()
        {
            _profile.goldBands.Add(new RegionGoldBand { levelMin = 1, sessionIncome = 1000f, slotChainGold = 190f });
            _profile.goldBands.Add(new RegionGoldBand { levelMin = 3, sessionIncome = 1500f, slotChainGold = 620f });

            RegionStepResult step = RegionProgressionSimulator.Run(
                _profile, new List<RegionEncounter> { Encounter("A01", "A", 1, 250) }, FlatCurve, RegionExpRewardModel.DefinitionFlat).Routes[0].Steps[0];

            Assert.AreEqual(3, step.ExitLevel);
            Assert.AreEqual(5f * 620f / 1500f, step.SetChainSessions, 1e-4f);
        }

        [Test]
        public void Run_WithoutLeveling_SawtoothDoesNotHold()
        {
            var encounters = new List<RegionEncounter> { Encounter("A01", "A", 1, 0) };
            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat,
                RegionProgressionSimulator.DefaultLevelCap, new LinearCombatModel());

            Assert.IsFalse(report.Routes[0].Steps[0].SawtoothHolds, "레벨이 그대로면 진입과 말미가 같다");
        }

        [Test]
        public void Run_CompanionGap_MatchesSoloOverPartyAndJudgesLimit()
        {
            _profile.companionDamageUptime = 0.35f;
            _profile.companionGapNormalMax = 1.3f;
            RegionGradeCombat tight = RunFirstStep(withCompanion: true).Combat.FindGrade(MonsterActorGrade.Normal);
            Assert.AreEqual(1.35f, tight.CompanionRatio, 1e-3f);
            Assert.IsFalse(tight.CompanionGapWithinLimit, "1.35 > 한도 1.3");

            _profile.party.Clear();
            _profile.companionGapNormalMax = 1.35f;
            Assert.IsTrue(RunFirstStep(withCompanion: true).Combat.FindGrade(MonsterActorGrade.Normal).CompanionGapWithinLimit, "한도와 같으면 통과");

            _profile.party.Clear();
            _profile.companionGapNormalMax = 1.4f;
            RegionGradeCombat loose = RunFirstStep(withCompanion: true).Combat.FindGrade(MonsterActorGrade.Normal);
            Assert.IsTrue(loose.CompanionGapWithinLimit);
        }

        [Test]
        public void Run_DefaultStyleKeepsCombatBaseline_AndLowSkillStyleOnlyChangesCombat()
        {
            RegionGradeCombat baseline = RunFirstStep().Combat.FindGrade(MonsterActorGrade.Normal);
            RegionStepResult lowSkill = RunFirstStep(uptime: 0.5f, taken: 2f);
            RegionGradeCombat low = lowSkill.Combat.FindGrade(MonsterActorGrade.Normal);

            Assert.AreEqual(baseline.MedianSoloTtk * 2f, low.MedianSoloTtk, 1e-3f, "딜 가동률 절반 → 처치 시간 2배");
            Assert.AreEqual(baseline.MedianDanger * 2f, low.MedianDanger, 1e-3f);
            Assert.AreEqual(3, lowSkill.ExitLevel, "숙련 가정은 경험치를 바꾸지 않는다");
        }

        [Test]
        public void Run_RespawnRatio_ExcludesPermanentEncountersFromRespawn()
        {
            var boss = Encounter("A09", "A", 1, 100);
            boss.Grade = MonsterActorGrade.Boss;
            boss.IsPermanent = true;
            var encounters = new List<RegionEncounter> { Encounter("A01", "A", 1, 100), boss };

            RegionSimulationReport report = RegionProgressionSimulator.Run(
                _profile, encounters, FlatCurve, RegionExpRewardModel.DefinitionFlat);

            Assert.AreEqual(0.5f, report.Routes[0].Steps[0].RespawnExpRatio, 1e-4f, "일반 100 ÷ (일반 100 + 보스 100)");
        }

        [Test]
        public void Run_ExpectedDrops_FollowClearRatioAndSkippedBosses()
        {
            _profile.playStyles[0].encounterClearRatio = 0.5f;
            _profile.playStyles[0].fightsBosses = false;
            RegionEncounter normal = Encounter("A01", "A", 1, 10);
            normal.ExpectedMaterials = 4f;
            normal.ExpectedEquipment = 2f;
            RegionEncounter boss = Encounter("A09", "A", 1, 10);
            boss.Grade = MonsterActorGrade.Boss;
            boss.ExpectedMaterials = 100f;

            RegionStepResult step = RegionProgressionSimulator.Run(
                _profile, new List<RegionEncounter> { normal, boss }, FlatCurve, RegionExpRewardModel.DefinitionFlat).Routes[0].Steps[0];

            Assert.AreEqual(2f, step.ExpectedMaterials, 1e-4f);
            Assert.AreEqual(1f, step.ExpectedEquipment, 1e-4f);
        }

        [Test]
        public void DropEstimator_SplitsEquipmentAndMaterialsByExpectedCount()
        {
            var table = ScriptableObject.CreateInstance<UPlayGround.Data.Enemy.EnemyDropTableSO>();
            var material = ScriptableObject.CreateInstance<UPlayGround.Data.Item.ItemSO>();
            var equipment = ScriptableObject.CreateInstance<UPlayGround.Data.Item.EquipmentSO>();
            try
            {
                table.dropItems.Add(new UPlayGround.Data.Item.ItemDropList { itemData = material, rate = 50f, minimumDropCount = 1, maximumDropCount = 3 });
                table.weightedGroups.Add(new UPlayGround.Data.Item.WeightedItemDropGroup
                {
                    rolls = 2,
                    noDropWeight = 1f,
                    entries = new List<UPlayGround.Data.Item.WeightedItemDropEntry>
                    {
                        new() { itemData = equipment, weight = 1f },
                    },
                });

                RegionDropEstimator.Estimate(table, out float materials, out float equipments);

                Assert.AreEqual(1f, materials, 1e-4f, "50% × 평균 2개");
                Assert.AreEqual(1f, equipments, 1e-4f, "2회 × 1/(1+1)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(table);
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(equipment);
            }
        }

        private static RegionEncounter Encounter(string cell, string region, int level, long exp, float x = 0f, float z = 0f)
        {
            return new RegionEncounter
            {
                CellId = cell,
                RegionId = region,
                ActorId = "Test_" + cell,
                PlacementLevel = level,
                DefinitionLevel = 1,
                Grade = MonsterActorGrade.Normal,
                BaseExp = exp,
                X = x,
                Z = z,
            };
        }
    }
}
