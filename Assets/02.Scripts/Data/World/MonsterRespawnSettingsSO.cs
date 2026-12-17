using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;

namespace UPlayGround.Data.World
{
    /// <summary>
    /// 필드 몬스터 재스폰 규칙(등급별 간격/레벨 성장/보상 스케일링).
    /// MonsterRespawnManager가 Addressables 키 "MonsterRespawnSettings"로 로드하며,
    /// 에셋이 없으면 코드 기본값(이 SO의 필드 기본값과 동일)으로 동작한다.
    /// </summary>
    [CreateAssetMenu(fileName = "MonsterRespawnSettings", menuName = "UPlayGround/월드/Monster Respawn Settings")]
    public class MonsterRespawnSettingsSO : ScriptableObject
    {
        [Header("등급별 최소 대기 시간 (인게임 분) — 이 시간이 지난 뒤 도래하는 첫 자정에 리스폰")]
        [Tooltip("약몹 최소 대기. 240 = 인게임 4시간 경과 후 첫 자정.")]
        [Min(1f)] public float weakIntervalMinutes = 4f * 60f;

        [Tooltip("일반 몬스터 최소 대기. 360 = 인게임 6시간 경과 후 첫 자정.")]
        [Min(1f)] public float normalIntervalMinutes = 6f * 60f;

        [Tooltip("엘리트 최소 대기. 720 = 인게임 12시간 경과 후 첫 자정.")]
        [Min(1f)] public float eliteIntervalMinutes = 12f * 60f;

        [Header("등급별 재스폰 허용")]
        public bool respawnWeak = true;
        public bool respawnNormal = true;
        public bool respawnElite = true;
        [Tooltip("보스는 재스폰하지 않는 것이 기본 설계다. 켜지 말 것.")]
        public bool respawnBoss = false;

        [Header("재스폰 레벨 성장")]
        [Tooltip("인게임 1일당 레벨 보너스. 0.5 = 2일마다 +1레벨.")]
        [Min(0f)] public float levelUpPerGameDay = 0.5f;

        [Tooltip("같은 포인트에서 N회 재스폰마다 +1레벨.")]
        [Min(1)] public int respawnCountPerLevel = 3;

        [Tooltip("기준 레벨 대비 최대 레벨 보너스.")]
        [Min(0)] public int maxRespawnLevelBonus = 20;

        [Min(1)] public int minRespawnLevel = 1;

        [Header("보상 스케일링")]
        [Tooltip("레벨 1당 경험치 증가율. runtimeExp = baseExp * gradeMult * (1+rate)^levelDelta")]
        [Min(0f)] public float expPerLevelRate = 0.08f;

        [Tooltip("레벨 1당 골드 증가율.")]
        [Min(0f)] public float goldPerLevelRate = 0.08f;

        [Tooltip("등급별 보상 배율.")]
        [Min(0f)] public float weakRewardMultiplier = 0.8f;
        [Min(0f)] public float normalRewardMultiplier = 1f;
        [Min(0f)] public float eliteRewardMultiplier = 1.35f;

        [Header("레벨 곡선 처치 경험치")]
        [Tooltip("켜면 처치 경험치를 몬스터의 현재 레벨로 계산한다. 끄면 정의 expReward(재생성 시 위 배율)를 쓴다.")]
        public bool useLevelCurveKillExp = true;

        [Tooltip("필요 경험치 곡선. 비어 있으면 PartyManager 폴백과 같은 100·L^1.5를 쓴다. 파티 성장 곡선과 같은 에셋을 지정한다.")]
        public LevelCurveSO killExpLevelCurve;

        [Tooltip("같은 레벨 일반 몬스터 1마리가 주는 경험치 = 그 레벨 필요 경험치 × 이 비율.")]
        [Min(0f)] public float sameLevelKillExpRatio = DefaultSameLevelKillExpRatio;

        [Min(0f)] public float weakKillExpMultiplier = 0.6f;
        [Min(0f)] public float normalKillExpMultiplier = 1f;
        [Min(0f)] public float eliteKillExpMultiplier = 2.75f;
        [Min(0f)] public float bossKillExpMultiplier = 10f;

        [Header("재생성 보상 감쇠")]
        [Tooltip("켜면 재생성 개체의 경험치를 올라간 레벨이 아니라 배치(기준) 레벨로 계산한다. 능력치와 위험은 올라간 레벨 그대로다. 끄면 현행(올라간 레벨 기준).")]
        public bool respawnExpUsesBaseLevel = false;

        [Tooltip("첫 재생성 개체의 경험치 배율. 1이면 감쇠 없음.")]
        [Min(0f)] public float respawnExpFirst = 1f;

        [Tooltip("재생성 횟수가 한 번 늘 때마다 경험치 배율에 곱하는 값. 1이면 감쇠 없음.")]
        [Range(0f, 1f)] public float respawnExpDecayPerCount = 1f;

        [Tooltip("경험치 배율의 하한. 0이면 하한 없음.")]
        [Range(0f, 1f)] public float respawnExpFloor = 0f;

        [Tooltip("첫 재생성 개체의 드랍 확률 배율. 1이면 감쇠 없음.")]
        [Range(0f, 1f)] public float respawnDropScaleFirst = 1f;

        [Tooltip("재생성 횟수가 한 번 늘 때마다 드랍 확률 배율에 곱하는 값. 1이면 감쇠 없음.")]
        [Range(0f, 1f)] public float respawnDropScaleDecayPerCount = 1f;

        [Tooltip("드랍 확률 배율의 하한. 0이면 하한 없음.")]
        [Range(0f, 1f)] public float respawnDropScaleFloor = 0f;

        /// <summary>재생성 횟수(1부터)에 따른 경험치 배율. 횟수가 0 이하이면 첫 처치로 보고 1이다.</summary>
        public float GetRespawnExpMultiplier(int respawnCount)
            => respawnCount <= 0 ? 1f : DecayedScale(respawnExpFirst, respawnExpDecayPerCount, respawnExpFloor, respawnCount);

        /// <summary>재생성 횟수(1부터)에 따른 드랍 확률 배율(0~1). 횟수가 0 이하이면 1이다.</summary>
        public float GetRespawnDropScale(int respawnCount)
            => respawnCount <= 0
                ? 1f
                : Mathf.Clamp01(DecayedScale(respawnDropScaleFirst, respawnDropScaleDecayPerCount, respawnDropScaleFloor, respawnCount));

        private static float DecayedScale(float first, float decay, float floor, int count)
            => Mathf.Max(floor, first * Mathf.Pow(decay, count - 1));

        /// <summary>에셋 로드 전 폴백 인스턴스도 같은 값을 쓰도록 에셋 기본값과 맞춘다.</summary>
        public const float DefaultSameLevelKillExpRatio = 0.1f;

        /// <summary>레벨 곡선 기준 처치 경험치. 런타임 지급과 권역 성장 시뮬레이션이 함께 쓴다.</summary>
        public long CalculateKillExp(MonsterActorGrade grade, int level)
        {
            int clamped = Mathf.Max(1, level);
            double required = killExpLevelCurve != null
                ? killExpLevelCurve.GetRequiredExp(clamped)
                : System.Math.Max(1.0, System.Math.Round(FallbackCurveBaseExp * System.Math.Pow(clamped, FallbackCurveExponent), System.MidpointRounding.AwayFromZero));
            double exp = required * sameLevelKillExpRatio * GetKillExpMultiplier(grade);
            return (long)System.Math.Max(1.0, System.Math.Round(exp, System.MidpointRounding.AwayFromZero));
        }

        public float GetKillExpMultiplier(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Weak => weakKillExpMultiplier,
            MonsterActorGrade.Elite => eliteKillExpMultiplier,
            MonsterActorGrade.Boss => bossKillExpMultiplier,
            _ => normalKillExpMultiplier,
        };

        private const double FallbackCurveBaseExp = 100.0;
        private const double FallbackCurveExponent = 1.5;

        public bool IsGradeRespawnable(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Weak => respawnWeak,
            MonsterActorGrade.Normal => respawnNormal,
            MonsterActorGrade.Elite => respawnElite,
            MonsterActorGrade.Boss => respawnBoss,
            _ => false,
        };

        public float GetIntervalMinutes(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Weak => weakIntervalMinutes,
            MonsterActorGrade.Elite => eliteIntervalMinutes,
            _ => normalIntervalMinutes,
        };

        public float GetRewardMultiplier(MonsterActorGrade grade) => grade switch
        {
            MonsterActorGrade.Weak => weakRewardMultiplier,
            MonsterActorGrade.Elite => eliteRewardMultiplier,
            _ => normalRewardMultiplier,
        };
    }
}
