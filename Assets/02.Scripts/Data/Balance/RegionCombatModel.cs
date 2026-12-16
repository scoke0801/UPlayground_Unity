using System;
using System.Collections.Generic;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Data.Balance
{
    /// <summary>파티원 한 명의 레벨별 전투력 요약.</summary>
    public readonly struct RegionCombatantPower
    {
        public RegionCombatantPower(float dps, float effectiveHealth)
        {
            Dps = dps;
            EffectiveHealth = effectiveHealth;
        }

        /// <summary>방어 무시 초당 피해.</summary>
        public float Dps { get; }
        /// <summary>최대 체력 ÷ (1 - 방어).</summary>
        public float EffectiveHealth { get; }
    }

    /// <summary>몬스터 한 개체의 레벨별 전투 수치.</summary>
    public readonly struct RegionMonsterPower
    {
        public RegionMonsterPower(float health, float defense, float attackPower)
        {
            Health = health;
            Defense = defense;
            AttackPower = attackPower;
        }

        public float Health { get; }
        public float Defense { get; }
        /// <summary>등급 피해 배율까지 반영한 공격 배율.</summary>
        public float AttackPower { get; }
    }

    /// <summary>
    /// 시뮬레이터가 레벨별 능력치를 묻는 창구. 실제 구현은 에디터 로더가
    /// 스킬 트리·장비·MonsterScaling 계산기로 제공한다(Data 어셈블리는 Actor를 참조하지 않는다).
    /// </summary>
    public interface IRegionCombatModel
    {
        RegionCombatantPower GetMember(CharacterActorType character, int level);
        bool TryGetMonster(RegionEncounter encounter, int level, out RegionMonsterPower power);
        /// <summary>위험도 기준: Lv.1 일반 몬스터 공격 배율 ÷ Lv.1 조작 캐릭터 유효 체력.</summary>
        float ReferenceDanger { get; }
    }

    /// <summary>
    /// 전투력 기여 분해를 지원하는 모델이 추가로 구현하는 선택 계약.
    /// 스킬 투자나 장비 밴드를 뺀 파티원 능력치를 물을 수 있어야 한다.
    /// </summary>
    public interface IRegionPowerBreakdownModel
    {
        RegionCombatantPower GetMember(CharacterActorType character, int level, bool includeSkills, bool includeEquipment);
    }

    /// <summary>등급 하나의 처치 시간·위험도 요약.</summary>
    public sealed class RegionGradeCombat
    {
        public MonsterActorGrade Grade;
        public int Count;
        public float MedianPartyTtk;
        public float MedianSoloTtk;
        public float MaxDanger;
        public float MedianDanger;
        public bool TtkWithinTarget;
        /// <summary>동료 없이 처치하는 시간 ÷ 동료 포함 처치 시간 중앙값. 1이면 동료 기여 없음.</summary>
        public float CompanionRatio;
        /// <summary>CompanionRatio가 프로필 한도 이하인가. 보스는 보스 한도, 나머지는 일반 한도를 쓴다.</summary>
        public bool CompanionGapWithinLimit;
    }

    /// <summary>권역 도착 시점의 전투 요약.</summary>
    public sealed class RegionCombatSummary
    {
        public readonly List<RegionGradeCombat> Grades = new();
        public float PartyDps;
        public float SoloDps;
        public float MedianDanger;
        public float MaxDanger;
        public bool DangerWithinTarget;
        public bool AllTtkWithinTarget;
        /// <summary>모든 등급의 동료 격차가 한도 안인가.</summary>
        public bool AllCompanionGapWithinLimit = true;

        /// <summary>등급의 요약. 없으면 null.</summary>
        public RegionGradeCombat FindGrade(MonsterActorGrade grade) => Grades.Find(g => g.Grade == grade);
    }

    /// <summary>파티원 한 명의 권역 진입·이탈 레벨.</summary>
    public readonly struct RegionMemberLevel
    {
        public RegionMemberLevel(CharacterActorType character, int arrival, int exit, bool battleMember)
        {
            Character = character;
            Arrival = arrival;
            Exit = exit;
            BattleMember = battleMember;
        }

        public CharacterActorType Character { get; }
        public int Arrival { get; }
        public int Exit { get; }
        public bool BattleMember { get; }
    }

    /// <summary>도착 레벨의 파티와 권역 몬스터를 맞세워 처치 시간과 위험도를 계산한다.</summary>
    public static class RegionCombatEvaluator
    {
        private const float CompanionLimitTolerance = 0.005f;

        public static RegionCombatSummary Evaluate(
            RegionProgressionProfileSO profile,
            IRegionCombatModel model,
            IReadOnlyList<RegionEncounter> encounters,
            IReadOnlyList<(CharacterActorType character, int level, bool battle)> party,
            float damageUptime = 1f,
            float damageTakenMultiplier = 1f)
        {
            var summary = new RegionCombatSummary();
            if (model == null || encounters == null || party == null || party.Count == 0)
                return summary;

            RegionCombatantPower main = model.GetMember(party[0].character, party[0].level);
            // 숙련도 가정: 조작 캐릭터의 실제 딜 가동률만 줄이고 동료 AI는 그대로 둔다.
            main = new RegionCombatantPower(main.Dps * damageUptime, main.EffectiveHealth);
            float companionDps = 0f;
            for (int i = 1; i < party.Count; i++)
            {
                if (party[i].battle)
                    companionDps += model.GetMember(party[i].character, party[i].level).Dps * profile.companionDamageUptime;
            }

            summary.SoloDps = main.Dps;
            summary.PartyDps = main.Dps + companionDps;
            float reference = Math.Max(1e-6f, model.ReferenceDanger);

            var byGrade = new Dictionary<MonsterActorGrade, (List<float> party, List<float> solo, List<float> danger)>();
            var allDanger = new List<float>();
            foreach (RegionEncounter encounter in encounters)
            {
                if (encounter == null || encounter.LevelFromFallback)
                    continue;
                if (!model.TryGetMonster(encounter, encounter.PlacementLevel, out RegionMonsterPower monster))
                    continue;

                float mitigation = Math.Max(0.05f, 1f - monster.Defense);
                float partyTtk = monster.Health / Math.Max(1e-3f, summary.PartyDps * mitigation);
                float soloTtk = monster.Health / Math.Max(1e-3f, summary.SoloDps * mitigation);
                float danger = monster.AttackPower / Math.Max(1f, main.EffectiveHealth) / reference * damageTakenMultiplier;

                if (!byGrade.TryGetValue(encounter.Grade, out var lists))
                {
                    lists = (new List<float>(), new List<float>(), new List<float>());
                    byGrade.Add(encounter.Grade, lists);
                }

                lists.party.Add(partyTtk);
                lists.solo.Add(soloTtk);
                lists.danger.Add(danger);
                allDanger.Add(danger);
            }

            summary.AllTtkWithinTarget = true;
            foreach (var pair in byGrade)
            {
                var grade = new RegionGradeCombat
                {
                    Grade = pair.Key,
                    Count = pair.Value.party.Count,
                    MedianPartyTtk = Median(pair.Value.party),
                    MedianSoloTtk = Median(pair.Value.solo),
                    MedianDanger = Median(pair.Value.danger),
                    MaxDanger = Max(pair.Value.danger),
                };
                // 정책 목표(LEVEL_GRADE_COMBAT_BALANCE_POLICY)는 조작 캐릭터 단독 집중 처치 기준이다. 파티 값은 참고로 보인다.
                grade.TtkWithinTarget = GetTarget(profile, pair.Key).Contains(grade.MedianSoloTtk);
                summary.AllTtkWithinTarget &= grade.TtkWithinTarget;
                grade.CompanionRatio = grade.MedianSoloTtk / Math.Max(1e-3f, grade.MedianPartyTtk);
                float limit = pair.Key == MonsterActorGrade.Boss ? profile.companionGapBossMax : profile.companionGapNormalMax;
                // 한도와 같은 값은 통과다. 부동소수 오차가 경계에서 불합격을 만들지 않게 0.005를 허용한다.
                grade.CompanionGapWithinLimit = grade.CompanionRatio <= limit + CompanionLimitTolerance;
                summary.AllCompanionGapWithinLimit &= grade.CompanionGapWithinLimit;
                summary.Grades.Add(grade);
            }

            summary.Grades.Sort((a, b) => a.Grade.CompareTo(b.Grade));
            summary.MedianDanger = Median(allDanger);
            summary.MaxDanger = Max(allDanger);

            // 위험도 목표는 권역의 기본 긴장감인 일반 등급으로만 판정한다. 정예·보스는 원래 더 위험하다.
            RegionGradeCombat normal = summary.Grades.Find(g => g.Grade == MonsterActorGrade.Normal);
            summary.DangerWithinTarget = normal == null
                || (normal.MedianDanger >= profile.minDangerIndex && normal.MedianDanger <= profile.maxDangerIndex);
            return summary;
        }

        public static RegionTimeRange GetTarget(RegionProgressionProfileSO profile, MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Weak => profile.weakTtk,
            MonsterActorGrade.Elite => profile.eliteTtk,
            MonsterActorGrade.Boss => profile.bossTtk,
            _ => profile.normalTtk,
        };

        private static float Median(List<float> values)
        {
            if (values.Count == 0)
                return 0f;
            values.Sort();
            return values[values.Count / 2];
        }

        private static float Max(List<float> values)
        {
            float max = 0f;
            foreach (float value in values)
                max = Math.Max(max, value);
            return max;
        }
    }
}
