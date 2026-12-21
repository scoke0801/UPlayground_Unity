using System;
using System.Collections.Generic;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.World;

namespace UPlayGround.Data.Balance
{
    /// <summary>권역 도착 레벨과 배치 레벨 차이의 판정.</summary>
    public enum RegionDifficultyVerdict
    {
        Empty = 0,
        Comfortable,
        Hard,
        Wall,
        Trivial,
    }

    /// <summary>시뮬레이션에 넣는 조우 한 개체. 에디터 로더가 배치 레코드와 액터 정의를 합쳐 만든다.</summary>
    public sealed class RegionEncounter
    {
        public string CellId;
        public string RegionId;
        public string ActorId;
        public int PlacementLevel;
        public int DefinitionLevel;
        public MonsterActorGrade Grade;
        public long BaseExp;
        public float X;
        public float Y;
        public float Z;
        /// <summary>레코드 레벨이 0이라 권역 기본값이나 정의 레벨로 대신 채웠다.</summary>
        public bool LevelFromFallback;
        /// <summary>몬스터 성장 규칙이 없어 배치 레벨이 능력치에 반영되지 않는다.</summary>
        public bool LevelIsLabelOnly;
        /// <summary>처치 플래그가 있거나 보스라 재생성되지 않는다.</summary>
        public bool IsPermanent;
        /// <summary>드랍 표 기대값(1회 처치). 재료·소모품 등 장비가 아닌 아이템 개수. 로더가 채우며 없으면 0.</summary>
        public float ExpectedMaterials;
        /// <summary>드랍 표 기대값(1회 처치). 장비 개수.</summary>
        public float ExpectedEquipment;

        public string GroupKey => string.IsNullOrEmpty(CellId)
            ? $"{ActorId}@{(int)X},{(int)Z}"
            : CellId;
    }

    /// <summary>한 권역을 지나는 동안의 레벨 변화와 난이도 판정.</summary>
    public sealed class RegionStepResult
    {
        public RegionProgressionRegion Region;
        /// <summary>레벨 통계에 쓴 개체 수. 레벨이 비어 있는 레코드는 빠진다.</summary>
        public int EncounterCount;
        public int ArrivalLevel;
        public int ExitLevel;
        public long ExpGained;
        public long QuestExpGained;
        public int MinLevel;
        public int MedianLevel;
        public int MaxLevel;
        public RegionDifficultyVerdict Verdict;
        public bool ArrivesBelowTarget;
        public bool LeavesBelowTarget;
        /// <summary>전투 모델이 없으면 null.</summary>
        public RegionCombatSummary Combat;
        /// <summary>권역을 떠나는 시점의 전투 요약. 전투 모델이 없으면 null.</summary>
        public RegionCombatSummary ExitCombat;
        /// <summary>일반 몬스터의 단독 처치 시간과 위험도가 도착 시점보다 말미에 모두 줄었는가(톱니 곡선).</summary>
        public bool SawtoothHolds;
        /// <summary>재생성 한 바퀴 경험치 ÷ 첫 처치 경험치(조작 캐릭터 레벨 차 보정 근사). 재생성 대상이 없으면 0.</summary>
        public float RespawnExpRatio;
        /// <summary>이 성향의 조우 소화율을 반영한 첫 처치 드랍 기대값.</summary>
        public float ExpectedMaterials;
        public float ExpectedEquipment;
        /// <summary>말미 조작 캐릭터 전투력의 요소별 비율(합 1). 기여 분해를 지원하는 모델일 때만 채워진다.</summary>
        public bool HasPowerShare;
        public float SkillShare;
        public float EquipmentShare;
        public float CompanionShare;
        /// <summary>설계 기대값 골드로 방어구 한 세트 사슬을 채우는 데 필요한 20분 세션 수. 골드 구간이 없으면 0.</summary>
        public float SetChainSessions;
        public readonly List<RegionMemberLevel> Members = new();

        public int LevelsGained => ExitLevel - ArrivalLevel;
        public int MedianGap => MedianLevel - ArrivalLevel;
        public int MaxGap => MaxLevel - ArrivalLevel;
    }

    /// <summary>경로 하나 × 플레이 성향 하나의 결과.</summary>
    public sealed class RegionRouteResult
    {
        public RegionProgressionRoute Route;
        public RegionProgressionPlayStyle Style;
        public readonly List<RegionStepResult> Steps = new();
        public int FinalLevel;
        public long TotalExp;
    }

    /// <summary>가까이 붙은 두 조우 묶음의 레벨 차.</summary>
    public sealed class RegionAdjacencyFinding
    {
        public string GroupA;
        public string GroupB;
        public string RegionA;
        public string RegionB;
        public int LevelA;
        public int LevelB;
        public float Distance;

        public int LevelGap => Math.Abs(LevelA - LevelB);
    }

    /// <summary>시뮬레이션 전체 결과.</summary>
    public sealed class RegionSimulationReport
    {
        public RegionExpRewardModel Model;
        public readonly List<RegionRouteResult> Routes = new();
        public readonly List<RegionAdjacencyFinding> Adjacency = new();
        public readonly List<RegionSpeciesFinding> Species = new();
        public readonly List<string> Warnings = new();
    }

    /// <summary>권역 종 구성 문제 한 건.</summary>
    public sealed class RegionSpeciesFinding
    {
        public string RegionId;
        public string Family;
        public int Count;
        public int RegionTotal;
        /// <summary>true면 허용 권역 밖 배치, false면 한 계열 과다.</summary>
        public bool OutsideAllowedRegion;
        public readonly List<string> Groups = new();
    }

    /// <summary>
    /// 권역 배치 레벨·처치 경험치·레벨 곡선으로 경로별 도착 레벨을 계산하는 순수 시뮬레이터.
    /// 전투는 모델링하지 않고 "도착 레벨 대비 배치 레벨 차"만 판정한다. 같은 입력이면 항상 같은 결과다.
    /// </summary>
    public static class RegionProgressionSimulator
    {
        public const int DefaultLevelCap = 100;

        /// <summary>cellId 접두가 가장 길게 일치하는 권역, 없으면 가장 가까운 기준점의 권역을 고른다.</summary>
        public static RegionProgressionRegion AssignRegion(RegionProgressionProfileSO profile, string cellId, float x, float z)
        {
            if (profile == null || profile.regions == null)
                return null;

            RegionProgressionRegion best = null;
            int bestLength = 0;
            if (!string.IsNullOrEmpty(cellId))
            {
                foreach (RegionProgressionRegion region in profile.regions)
                {
                    if (region?.cellIdPrefixes == null)
                        continue;
                    foreach (string prefix in region.cellIdPrefixes)
                    {
                        if (string.IsNullOrEmpty(prefix) || prefix.Length <= bestLength)
                            continue;
                        if (cellId.StartsWith(prefix, StringComparison.Ordinal))
                        {
                            best = region;
                            bestLength = prefix.Length;
                        }
                    }
                }
            }

            return best ?? FindNearestRegion(profile, x, z);
        }

        /// <summary>
        /// 배치 레코드의 실제 레벨. 레코드 값이 있으면 그 값, 없으면 권역 기본값, 그것도 없으면 정의 레벨이다.
        /// 성장 시뮬레이터와 진행 지도가 같은 규칙을 쓰도록 한곳에 둔다.
        /// </summary>
        public static int ResolvePlacementLevel(RegionProgressionRegion region, int recordLevel, int definitionLevel, out bool isFallback)
        {
            isFallback = recordLevel <= 0;
            int level = recordLevel;
            if (isFallback)
                level = region != null && region.defaultPlacementLevel > 0 ? region.defaultPlacementLevel : definitionLevel;
            return Math.Max(1, level);
        }

        public static RegionSimulationReport Run(
            RegionProgressionProfileSO profile,
            IReadOnlyList<RegionEncounter> encounters,
            Func<int, long> requiredExp,
            int levelCap = DefaultLevelCap)
            => Run(profile, encounters, requiredExp, profile != null ? profile.rewardModel : RegionExpRewardModel.LevelCurve, levelCap);

        /// <summary>프로필 값을 바꾸지 않고 보상 모델만 바꿔 비교할 때 쓴다. 전투 모델이 있으면 도착 시점 전투 요약도 계산한다.</summary>
        public static RegionSimulationReport Run(
            RegionProgressionProfileSO profile,
            IReadOnlyList<RegionEncounter> encounters,
            Func<int, long> requiredExp,
            RegionExpRewardModel model,
            int levelCap = DefaultLevelCap,
            IRegionCombatModel combat = null,
            Func<int, int, int, float> levelGapMultiplier = null)
        {
            var report = new RegionSimulationReport { Model = model };
            if (profile == null || encounters == null || requiredExp == null)
            {
                report.Warnings.Add("프로필·조우·레벨 곡선 중 비어 있는 입력이 있습니다.");
                return report;
            }

            Dictionary<string, List<RegionEncounter>> byRegion = GroupByRegion(encounters, report);
            CollectDataWarnings(encounters, report);

            foreach (RegionProgressionRoute route in profile.routes)
            {
                if (route == null)
                    continue;
                foreach (RegionProgressionPlayStyle style in profile.playStyles)
                {
                    if (style != null)
                        report.Routes.Add(SimulateRoute(profile, model, route, style, byRegion, requiredExp, levelCap, combat, levelGapMultiplier, report));
                }
            }

            FindAdjacencySpikes(profile, encounters, report);
            FindSpeciesIssues(profile, byRegion, report);
            return report;
        }

        /// <summary>선택한 보상 모델로 첫 처치 경험치를 계산한다.</summary>
        public static double GetFirstKillExp(
            RegionProgressionProfileSO profile,
            RegionExpRewardModel model,
            RegionEncounter encounter,
            Func<int, long> requiredExp)
        {
            switch (model)
            {
                case RegionExpRewardModel.PlacementLevelScaled:
                    int delta = Math.Max(0, encounter.PlacementLevel - Math.Max(1, encounter.DefinitionLevel));
                    return encounter.BaseExp * Math.Pow(1.0 + profile.placementExpPerLevelRate, delta);
                case RegionExpRewardModel.LevelCurve:
                    return ResolveSettings(profile).CalculateKillExp(encounter.Grade, encounter.PlacementLevel);
                default:
                    return encounter.BaseExp;
            }
        }

        private static MonsterRespawnSettingsSO s_defaultSettings;

        /// <summary>프로필에 설정 에셋이 없으면 런타임 폴백과 같은 코드 기본값 인스턴스를 쓴다.</summary>
        private static MonsterRespawnSettingsSO ResolveSettings(RegionProgressionProfileSO profile)
        {
            if (profile.respawnSettings != null)
                return profile.respawnSettings;
            if (s_defaultSettings == null)
                s_defaultSettings = UnityEngine.ScriptableObject.CreateInstance<MonsterRespawnSettingsSO>();
            return s_defaultSettings;
        }

        /// <summary>재생성 개체 처치 경험치. 런타임 재생성 경로는 등급 배율을 곱한다.</summary>
        public static double GetRespawnKillExp(
            RegionProgressionProfileSO profile,
            RegionExpRewardModel model,
            RegionEncounter encounter,
            Func<int, long> requiredExp)
        {
            double first = GetFirstKillExp(profile, model, encounter, requiredExp);
            if (model == RegionExpRewardModel.LevelCurve)
                return first;

            return first * ResolveSettings(profile).GetRewardMultiplier(encounter.Grade);
        }

        private static RegionRouteResult SimulateRoute(
            RegionProgressionProfileSO profile,
            RegionExpRewardModel model,
            RegionProgressionRoute route,
            RegionProgressionPlayStyle style,
            Dictionary<string, List<RegionEncounter>> byRegion,
            Func<int, long> requiredExp,
            int levelCap,
            IRegionCombatModel combat,
            Func<int, int, int, float> levelGapMultiplier,
            RegionSimulationReport report)
        {
            var result = new RegionRouteResult { Route = route, Style = style };
            List<MemberState> members = CreateMembers(profile);

            foreach (string regionId in route.regionOrder)
            {
                RegionProgressionRegion region = profile.FindRegion(regionId);
                if (region == null)
                {
                    AddWarningOnce(report, $"경로 '{route.routeName}'의 권역 '{regionId}'가 프로필에 없습니다.");
                    continue;
                }

                JoinMembers(profile, members, region.regionId, levelCap);
                MemberState main = members[0];
                byRegion.TryGetValue(region.regionId, out List<RegionEncounter> list);
                RegionStepResult step = BuildStep(profile, region, list, main.Level);
                if (combat != null && list != null)
                {
                    step.Combat = RegionCombatEvaluator.Evaluate(
                        profile, combat, list, SnapshotParty(members), style.damageUptime, style.damageTakenMultiplier);
                }

                var arrivals = new List<int>(members.Count);
                foreach (MemberState member in members)
                    arrivals.Add(member.Level);

                // 레벨 차 보정 때문에 처치 순서가 결과에 영향을 준다. 쉬운 조우부터 처치하는 것으로 본다.
                long mainBefore = main.TotalExp;
                GrantRegionKills(profile, model, style, list, requiredExp, levelGapMultiplier, members, levelCap);
                double questExp = region.questExp * (double)style.questCompletionRatio;
                foreach (MemberState member in members)
                    GrantExp(profile, member, questExp, requiredExp, levelCap);

                step.ExpGained = main.TotalExp - mainBefore;
                step.QuestExpGained = (long)Math.Round(questExp * profile.battleMemberExpRate, MidpointRounding.AwayFromZero);
                step.ExitLevel = main.Level;
                step.LeavesBelowTarget = main.Level < region.targetLevelMin;
                if (combat != null && list != null)
                {
                    step.ExitCombat = RegionCombatEvaluator.Evaluate(
                        profile, combat, list, SnapshotParty(members), style.damageUptime, style.damageTakenMultiplier);
                    step.SawtoothHolds = HoldsSawtooth(profile, step.Combat, step.ExitCombat);
                    ApplyPowerBreakdown(profile, combat, main.Character, main.Level, step.ExitCombat, step);
                }

                step.SetChainSessions = CalculateSetChainSessions(profile, main.Level);

                step.RespawnExpRatio = CalculateRespawnRatio(profile, model, list, requiredExp, levelGapMultiplier, step.ArrivalLevel, step.ExitLevel);
                AccumulateDrops(style, list, step);
                for (int i = 0; i < members.Count; i++)
                {
                    if (members[i].Joined)
                        step.Members.Add(new RegionMemberLevel(members[i].Character, arrivals[i], members[i].Level, members[i].BattleMember));
                }

                result.TotalExp += step.ExpGained;
                result.Steps.Add(step);
            }

            result.FinalLevel = members[0].Level;
            return result;
        }

        /// <summary>일반 몬스터 기준으로 도착보다 말미에 단독 처치 시간과 위험도가 모두 줄었는지 본다. 일반이 없으면 약체로 대신한다.</summary>
        private static bool HoldsSawtooth(RegionProgressionProfileSO profile, RegionCombatSummary arrival, RegionCombatSummary exit)
        {
            if (arrival == null || exit == null)
                return false;

            RegionGradeCombat before = arrival.FindGrade(MonsterActorGrade.Normal) ?? arrival.FindGrade(MonsterActorGrade.Weak);
            RegionGradeCombat after = exit.FindGrade(before?.Grade ?? MonsterActorGrade.Normal);
            if (before == null || after == null)
                return false;

            float keep = 1f - profile.sawtoothMinDrop;
            return after.MedianSoloTtk < before.MedianSoloTtk * keep + 1e-6f && after.MedianSoloTtk < before.MedianSoloTtk
                && after.MedianDanger < before.MedianDanger * keep + 1e-6f && after.MedianDanger < before.MedianDanger;
        }

        /// <summary>
        /// 조작 캐릭터 전투력(√(DPS×유효체력))을 스킬 투자·장비 밴드·동료 기여의 곱으로 나눠 로그 비율로 환산한다.
        /// 레벨 자체는 자동 능력치가 없어 스킬 포인트로만 반영된다. 숙련은 모델이 없어 제외한다.
        /// </summary>
        private static void ApplyPowerBreakdown(
            RegionProgressionProfileSO profile,
            IRegionCombatModel combat,
            CharacterActorType character,
            int level,
            RegionCombatSummary exit,
            RegionStepResult step)
        {
            if (!(combat is IRegionPowerBreakdownModel breakdown) || exit == null || exit.SoloDps <= 0f)
                return;

            RegionCombatantPower full = breakdown.GetMember(character, level, true, true);
            RegionCombatantPower noSkills = breakdown.GetMember(character, level, false, true);
            RegionCombatantPower noEquipment = breakdown.GetMember(character, level, true, false);
            double skill = Math.Log(Math.Max(1e-6, Power(full) / Math.Max(1e-6, Power(noSkills))));
            double equipment = Math.Log(Math.Max(1e-6, Power(full) / Math.Max(1e-6, Power(noEquipment))));
            double companion = 0.5 * Math.Log(Math.Max(1e-6, exit.PartyDps / exit.SoloDps));
            double total = skill + equipment + companion;
            if (total <= 1e-9)
                return;

            step.HasPowerShare = true;
            step.SkillShare = (float)(skill / total);
            step.EquipmentShare = (float)(equipment / total);
            step.CompanionShare = (float)(companion / total);
        }

        private static double Power(RegionCombatantPower power) => Math.Sqrt(Math.Max(0.0, power.Dps) * Math.Max(0.0, power.EffectiveHealth));

        /// <summary>종료 레벨의 골드 구간으로 방어구 한 세트(5부위) 사슬을 채우는 데 걸리는 세션 수. 구간이 없으면 0.</summary>
        private static float CalculateSetChainSessions(RegionProgressionProfileSO profile, int level)
        {
            RegionGoldBand band = null;
            if (profile.goldBands != null)
            {
                foreach (RegionGoldBand candidate in profile.goldBands)
                {
                    if (candidate != null && candidate.levelMin <= level && (band == null || candidate.levelMin > band.levelMin))
                        band = candidate;
                }
            }

            return band == null || band.sessionIncome <= 0f ? 0f : 5f * band.slotChainGold / band.sessionIncome;
        }

        /// <summary>
        /// 권역을 떠난 뒤 재생성 조우를 한 바퀴 처치한 경험치를 첫 처치 경험치와 비교한다.
        /// 조작 캐릭터 레벨만으로 레벨 차 보정을 근사한다(파티 최고 레벨 상한은 조작 캐릭터를 최고로 가정).
        /// </summary>
        private static float CalculateRespawnRatio(
            RegionProgressionProfileSO profile,
            RegionExpRewardModel model,
            List<RegionEncounter> list,
            Func<int, long> requiredExp,
            Func<int, int, int, float> levelGapMultiplier,
            int arrivalLevel,
            int exitLevel)
        {
            if (list == null)
                return 0f;

            double first = 0;
            double respawn = 0;
            foreach (RegionEncounter encounter in list)
            {
                first += GetFirstKillExp(profile, model, encounter, requiredExp)
                    * (levelGapMultiplier?.Invoke(encounter.PlacementLevel, arrivalLevel, arrivalLevel) ?? 1f);
                if (!encounter.IsPermanent)
                {
                    RegionEncounter respawned = profile.respawnExpUsesBaseLevel ? encounter : WithRespawnLevel(profile, encounter);
                    respawn += GetRespawnKillExp(profile, model, respawned, requiredExp) * profile.respawnExpMultiplier
                        * (levelGapMultiplier?.Invoke(respawned.PlacementLevel, exitLevel, exitLevel) ?? 1f);
                }
            }

            return first > 0 ? (float)(respawn / first) : 0f;
        }

        /// <summary>
        /// 첫 재생성 개체의 레벨을 런타임 MonsterRespawnManager.ComputeTargetLevel과 같은 식으로 올린 사본을 만든다.
        /// respawnGameDaysPerCycle이 0이면 원본을 그대로 쓴다.
        /// </summary>
        private static RegionEncounter WithRespawnLevel(RegionProgressionProfileSO profile, RegionEncounter encounter)
        {
            if (profile.respawnGameDaysPerCycle <= 0f)
                return encounter;

            MonsterRespawnSettingsSO settings = ResolveSettings(profile);
            int byDays = (int)Math.Floor(Math.Floor(profile.respawnGameDaysPerCycle) * settings.levelUpPerGameDay);
            int byCount = 1 / Math.Max(1, settings.respawnCountPerLevel);
            int bonus = Math.Min(byDays + byCount, settings.maxRespawnLevelBonus);
            return new RegionEncounter
            {
                CellId = encounter.CellId,
                RegionId = encounter.RegionId,
                ActorId = encounter.ActorId,
                PlacementLevel = Math.Max(1, encounter.PlacementLevel + bonus),
                DefinitionLevel = encounter.DefinitionLevel,
                Grade = encounter.Grade,
                BaseExp = encounter.BaseExp,
                X = encounter.X,
                Y = encounter.Y,
                Z = encounter.Z,
                LevelFromFallback = encounter.LevelFromFallback,
                LevelIsLabelOnly = encounter.LevelIsLabelOnly,
                IsPermanent = encounter.IsPermanent,
            };
        }

        private static void AccumulateDrops(RegionProgressionPlayStyle style, List<RegionEncounter> list, RegionStepResult step)
        {
            if (list == null)
                return;

            foreach (RegionEncounter encounter in list)
            {
                bool isBoss = encounter.Grade == MonsterActorGrade.Boss;
                if (isBoss && !style.fightsBosses)
                    continue;
                float share = isBoss ? 1f : style.encounterClearRatio;
                step.ExpectedMaterials += encounter.ExpectedMaterials * share;
                step.ExpectedEquipment += encounter.ExpectedEquipment * share;
            }
        }

        private sealed class MemberState
        {
            public CharacterActorType Character;
            public string JoinRegionId;
            public bool BattleMember;
            public bool Joined;
            public int Level;
            public long Exp;
            public long TotalExp;
        }

        /// <summary>파티 목록이 비어 있으면 조작 캐릭터 한 명만 시작부터 있는 것으로 본다.</summary>
        private static List<MemberState> CreateMembers(RegionProgressionProfileSO profile)
        {
            int startLevel = Math.Max(1, profile.initialPlayerLevel);
            var members = new List<MemberState>();
            if (profile.party != null)
            {
                foreach (RegionPartyMember member in profile.party)
                {
                    if (member == null)
                        continue;
                    members.Add(new MemberState
                    {
                        Character = member.character,
                        JoinRegionId = member.joinRegionId,
                        BattleMember = member.battleMember || members.Count == 0,
                        Joined = members.Count == 0 || string.IsNullOrEmpty(member.joinRegionId),
                        Level = startLevel,
                    });
                }
            }

            if (members.Count == 0)
                members.Add(new MemberState { Character = CharacterActorType.None, BattleMember = true, Joined = true, Level = startLevel });
            return members;
        }

        /// <summary>영입 캐릭터는 영입 전 경험치를 받지 않고 시작 레벨로 합류한다(PartyManager.InitializeLevelIfMissing).</summary>
        private static void JoinMembers(RegionProgressionProfileSO profile, List<MemberState> members, string regionId, int levelCap)
        {
            // 같은 권역에서 여럿이 합류해도 이미 합류한 사람만 최고 레벨 기준에 넣는다(런타임 로스터 최고 레벨과 같다).
            int topLevel = 1;
            foreach (MemberState member in members)
            {
                if (member.Joined)
                    topLevel = Math.Max(topLevel, member.Level);
            }

            foreach (MemberState member in members)
            {
                if (member.Joined || !string.Equals(member.JoinRegionId, regionId, StringComparison.Ordinal))
                    continue;

                member.Joined = true;
                member.Level = PartyJoinLevelPolicy.ResolveJoinLevel(member.Level, levelCap, topLevel, profile.joinLevelBelowTop);
            }
        }

        private static List<(CharacterActorType character, int level, bool battle)> SnapshotParty(List<MemberState> members)
        {
            var party = new List<(CharacterActorType, int, bool)>(members.Count);
            foreach (MemberState member in members)
            {
                if (member.Joined)
                    party.Add((member.Character, member.Level, member.BattleMember));
            }

            return party;
        }

        private static RegionStepResult BuildStep(
            RegionProgressionProfileSO profile,
            RegionProgressionRegion region,
            List<RegionEncounter> list,
            int arrivalLevel)
        {
            var step = new RegionStepResult
            {
                Region = region,
                ArrivalLevel = arrivalLevel,
                ArrivesBelowTarget = arrivalLevel < region.targetLevelMin,
            };

            // 레벨이 비어 있는 레코드는 실제 의도 레벨을 알 수 없으므로 경험치에만 넣고 레벨 통계에서 뺀다.
            var levels = new List<int>(list?.Count ?? 0);
            if (list != null)
            {
                foreach (RegionEncounter encounter in list)
                {
                    if (!encounter.LevelFromFallback)
                        levels.Add(encounter.PlacementLevel);
                }
            }

            if (levels.Count == 0)
            {
                step.Verdict = RegionDifficultyVerdict.Empty;
                return step;
            }

            levels.Sort();
            step.EncounterCount = levels.Count;
            step.MinLevel = levels[0];
            step.MaxLevel = levels[levels.Count - 1];
            step.MedianLevel = levels[levels.Count / 2];
            step.Verdict = Judge(profile, step);
            return step;
        }

        private static RegionDifficultyVerdict Judge(RegionProgressionProfileSO profile, RegionStepResult step)
        {
            if (step.ArrivalLevel - step.MaxLevel >= profile.trivialGap)
                return RegionDifficultyVerdict.Trivial;
            if (step.MedianGap > profile.wallGap)
                return RegionDifficultyVerdict.Wall;
            if (step.MedianGap > profile.comfortableGap)
                return RegionDifficultyVerdict.Hard;
            return RegionDifficultyVerdict.Comfortable;
        }

        private static void GrantRegionKills(
            RegionProgressionProfileSO profile,
            RegionExpRewardModel model,
            RegionProgressionPlayStyle style,
            List<RegionEncounter> list,
            Func<int, long> requiredExp,
            Func<int, int, int, float> levelGapMultiplier,
            List<MemberState> members,
            int levelCap)
        {
            if (list == null)
                return;

            var kills = new List<RegionEncounter>(list);
            kills.Sort((a, b) => a.PlacementLevel.CompareTo(b.PlacementLevel));
            foreach (RegionEncounter encounter in kills)
            {
                bool isBoss = encounter.Grade == MonsterActorGrade.Boss;
                if (isBoss && !style.fightsBosses)
                    continue;

                double first = GetFirstKillExp(profile, model, encounter, requiredExp);
                double exp = isBoss ? first : first * style.encounterClearRatio;
                if (!encounter.IsPermanent && style.respawnClears > 0f)
                    exp += GetRespawnKillExp(profile, model, encounter, requiredExp) * style.respawnClears;

                // 런타임 PartyManager처럼 지급 전 파티 최고 레벨을 보너스 상한 기준으로 고정한다.
                int topLevel = 1;
                foreach (MemberState member in members)
                {
                    if (member.Joined)
                        topLevel = Math.Max(topLevel, member.Level);
                }

                foreach (MemberState member in members)
                {
                    float gap = levelGapMultiplier?.Invoke(encounter.PlacementLevel, member.Level, topLevel) ?? 1f;
                    GrantExp(profile, member, exp * gap, requiredExp, levelCap);
                }
            }
        }

        private static void GrantExp(RegionProgressionProfileSO profile, MemberState member, double amount, Func<int, long> requiredExp, int levelCap)
        {
            if (!member.Joined || amount <= 0)
                return;
            float rate = member.BattleMember ? profile.battleMemberExpRate : profile.reserveMemberExpRate;
            long granted = (long)Math.Round(amount * rate, MidpointRounding.AwayFromZero);
            member.TotalExp += granted;
            ApplyExp(ref member.Level, ref member.Exp, granted, requiredExp, levelCap);
        }

        private static void ApplyExp(ref int level, ref long exp, long amount, Func<int, long> requiredExp, int levelCap)
        {
            if (amount <= 0 || level >= levelCap)
                return;

            exp += amount;
            while (level < levelCap)
            {
                long required = Math.Max(1, requiredExp(level));
                if (exp < required)
                    break;
                exp -= required;
                level++;
            }

            if (level >= levelCap)
                exp = 0;
        }

        private static Dictionary<string, List<RegionEncounter>> GroupByRegion(
            IReadOnlyList<RegionEncounter> encounters,
            RegionSimulationReport report)
        {
            var map = new Dictionary<string, List<RegionEncounter>>(StringComparer.Ordinal);
            foreach (RegionEncounter encounter in encounters)
            {
                if (encounter == null)
                    continue;
                if (string.IsNullOrEmpty(encounter.RegionId))
                {
                    report.Warnings.Add($"권역 미지정: {encounter.GroupKey} ({encounter.ActorId})");
                    continue;
                }

                if (!map.TryGetValue(encounter.RegionId, out List<RegionEncounter> list))
                {
                    list = new List<RegionEncounter>();
                    map.Add(encounter.RegionId, list);
                }

                list.Add(encounter);
            }

            return map;
        }

        private static void CollectDataWarnings(IReadOnlyList<RegionEncounter> encounters, RegionSimulationReport report)
        {
            foreach (RegionEncounter encounter in encounters)
            {
                if (encounter == null)
                    continue;
                if (encounter.LevelFromFallback)
                    AddWarningOnce(report, $"배치 레벨 0 → Lv.{encounter.PlacementLevel}로 가정: {encounter.GroupKey} ({encounter.ActorId})");
                if (encounter.LevelIsLabelOnly && encounter.PlacementLevel != encounter.DefinitionLevel)
                    AddWarningOnce(report, $"성장 규칙 없음 → Lv.{encounter.PlacementLevel} 표기지만 능력치는 Lv.{encounter.DefinitionLevel}: {encounter.ActorId}");
                if (encounter.BaseExp <= 0)
                    AddWarningOnce(report, $"처치 경험치 0: {encounter.ActorId}");
            }
        }

        private static void FindAdjacencySpikes(
            RegionProgressionProfileSO profile,
            IReadOnlyList<RegionEncounter> encounters,
            RegionSimulationReport report)
        {
            var groups = new List<EncounterGroup>();
            var index = new Dictionary<string, EncounterGroup>(StringComparer.Ordinal);
            foreach (RegionEncounter encounter in encounters)
            {
                // 보스는 의도된 결전 지점(E6)이라 주변과의 레벨 차를 급등으로 보지 않는다.
                if (encounter == null || encounter.LevelFromFallback || encounter.Grade == MonsterActorGrade.Boss)
                    continue;
                string key = encounter.GroupKey;
                if (!index.TryGetValue(key, out EncounterGroup group))
                {
                    group = new EncounterGroup { Key = key, RegionId = encounter.RegionId };
                    index.Add(key, group);
                    groups.Add(group);
                }

                group.Add(encounter);
            }

            float radiusSquared = profile.adjacencyRadius * profile.adjacencyRadius;
            for (int i = 0; i < groups.Count; i++)
            {
                for (int j = i + 1; j < groups.Count; j++)
                {
                    EncounterGroup a = groups[i];
                    EncounterGroup b = groups[j];
                    float dx = a.CenterX - b.CenterX;
                    float dz = a.CenterZ - b.CenterZ;
                    float distanceSquared = dx * dx + dz * dz;
                    if (distanceSquared > radiusSquared)
                        continue;
                    if (profile.adjacencyMaxHeightDifference > 0f
                        && Math.Abs(a.CenterY - b.CenterY) > profile.adjacencyMaxHeightDifference)
                        continue;
                    if (Math.Abs(a.MaxLevel - b.MaxLevel) < profile.adjacencyLevelGap)
                        continue;

                    report.Adjacency.Add(new RegionAdjacencyFinding
                    {
                        GroupA = a.Key,
                        GroupB = b.Key,
                        RegionA = a.RegionId,
                        RegionB = b.RegionId,
                        LevelA = a.MaxLevel,
                        LevelB = b.MaxLevel,
                        Distance = (float)Math.Sqrt(distanceSquared),
                    });
                }
            }

            report.Adjacency.Sort((x, y) =>
            {
                int byGap = y.LevelGap.CompareTo(x.LevelGap);
                return byGap != 0 ? byGap : x.Distance.CompareTo(y.Distance);
            });
        }

        /// <summary>허용 권역 밖의 종 계열과, 한 계열이 권역 대부분을 차지하는 단조로운 편성을 찾는다.</summary>
        private static void FindSpeciesIssues(
            RegionProgressionProfileSO profile,
            Dictionary<string, List<RegionEncounter>> byRegion,
            RegionSimulationReport report)
        {
            foreach (KeyValuePair<string, List<RegionEncounter>> pair in byRegion)
            {
                var counts = new Dictionary<string, RegionSpeciesFinding>(StringComparer.Ordinal);
                var groups = new HashSet<string>(StringComparer.Ordinal);
                int total = 0;
                foreach (RegionEncounter encounter in pair.Value)
                {
                    if (encounter.Grade == MonsterActorGrade.Boss)
                        continue;
                    total++;
                    groups.Add(encounter.GroupKey);
                    RegionSpeciesFamily family = ResolveFamily(profile, encounter.ActorId);
                    string label = family?.label ?? encounter.ActorId;
                    if (!counts.TryGetValue(label, out RegionSpeciesFinding finding))
                    {
                        bool allowed = family == null
                            || family.allowedRegionIds == null
                            || family.allowedRegionIds.Count == 0
                            || family.allowedRegionIds.Contains(pair.Key);
                        finding = new RegionSpeciesFinding { RegionId = pair.Key, Family = label, OutsideAllowedRegion = !allowed };
                        counts.Add(label, finding);
                    }

                    finding.Count++;
                    if (!finding.Groups.Contains(encounter.GroupKey))
                        finding.Groups.Add(encounter.GroupKey);
                }

                foreach (RegionSpeciesFinding finding in counts.Values)
                {
                    finding.RegionTotal = total;
                    // 조우 묶음이 하나뿐인 권역은 단조로움을 판단할 비교 대상이 없다.
                    bool dominant = groups.Count >= 2 && total >= 3 && finding.Count > total * profile.maxDominantFamilyShare;
                    if (finding.OutsideAllowedRegion || dominant)
                        report.Species.Add(finding);
                }
            }

            report.Species.Sort((a, b) => string.CompareOrdinal(a.RegionId, b.RegionId));
        }

        private static RegionSpeciesFamily ResolveFamily(RegionProgressionProfileSO profile, string actorId)
        {
            if (profile.speciesFamilies == null || string.IsNullOrEmpty(actorId))
                return null;

            RegionSpeciesFamily best = null;
            int bestLength = 0;
            foreach (RegionSpeciesFamily family in profile.speciesFamilies)
            {
                if (family?.actorIdPrefixes == null)
                    continue;
                foreach (string prefix in family.actorIdPrefixes)
                {
                    if (!string.IsNullOrEmpty(prefix) && prefix.Length > bestLength && actorId.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        best = family;
                        bestLength = prefix.Length;
                    }
                }
            }

            return best;
        }

        private static RegionProgressionRegion FindNearestRegion(RegionProgressionProfileSO profile, float x, float z)
        {
            RegionProgressionRegion nearest = null;
            float best = float.MaxValue;
            foreach (RegionProgressionRegion region in profile.regions)
            {
                if (region == null)
                    continue;
                float dx = region.anchorXZ.x - x;
                float dz = region.anchorXZ.y - z;
                float distanceSquared = dx * dx + dz * dz;
                if (distanceSquared < best)
                {
                    best = distanceSquared;
                    nearest = region;
                }
            }

            return nearest;
        }

        private static void AddWarningOnce(RegionSimulationReport report, string message)
        {
            if (!report.Warnings.Contains(message))
                report.Warnings.Add(message);
        }

        private sealed class EncounterGroup
        {
            public string Key;
            public string RegionId;
            public int MaxLevel;
            public float CenterX;
            public float CenterY;
            public float CenterZ;
            private int _count;

            public void Add(RegionEncounter encounter)
            {
                _count++;
                CenterX += (encounter.X - CenterX) / _count;
                CenterY += (encounter.Y - CenterY) / _count;
                CenterZ += (encounter.Z - CenterZ) / _count;
                MaxLevel = Math.Max(MaxLevel, encounter.PlacementLevel);
            }
        }
    }
}
