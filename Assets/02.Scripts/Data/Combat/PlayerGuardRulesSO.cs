using UnityEngine;

namespace UPlayGround.Data.Combat
{
    /// <summary>캐릭터 모델이 교체될 때 함께 바뀌는 무기 방어 규칙.</summary>
    [CreateAssetMenu(menuName = "UPlayGround/전투/플레이어 방어 규칙")]
    public sealed class PlayerGuardRulesSO : ScriptableObject
    {
        [Range(0, Mathf.PI)] public float halfAngleRadians;
        [Range(0, 1)] public float chip;
        [Min(0)] public float perfectWindow;
        [Min(0)] public float counterWindow;
        [Min(0)] public float dodgeInvulnerability;
        [Min(0)] public float perfectDodgeWindow;
        [Range(0, 1)] public float bossBreakFraction;
        [Min(0)] public float bossStaggerSeconds;
        [System.Serializable]
        public sealed class RotationRules
        {
            public bool enabled;
            public float[] periods, radii, speeds, steering;
            public float warmup, spread, drain, recovery, delay, minimum, tired, weak;
            public float prime, lend, refund, hardCost, repelDistance, repelGauge;
            public int replyPhase;
            public float groupRange, hookGap, biteGap;
            public string[] wind;
            public string sparks, pillar;
            [Tooltip("균열의 폭, 좌우 굴곡, 지면에서 띄울 높이(m)")]
            public Vector3 fissureProfile;
            public Color[] colors;
            [Tooltip("날의 폭과 지나온 각도(도)")]
            public Vector2[] bladeProfiles;
            public Material bladeLight;

            // 한 프레임이 여러 바퀴에 걸치면 호출자가 남은 시간을 다음 단에 넘긴다.
            public bool Advance(int index, ref float remaining, ref float elapsed, float breath, out float after)
            {
                float step = Mathf.Min(remaining, periods[index] - elapsed);
                remaining -= step;
                elapsed += step;
                after = Mathf.Max(0f, breath - step / drain);
                return elapsed + 1e-6f >= periods[index];
            }

            public int Level(int completeTurns) => completeTurns >= 3 ? 3 : completeTurns >= 1 ? 2 : 1;

            public float Repel(int level, float breath, EnumType.AttackReactionType reaction, bool projectile, bool unblockable)
            {
                if (unblockable || level < 2 || reaction >= EnumType.AttackReactionType.Stun) return 0;
                if (projectile || reaction <= EnumType.AttackReactionType.Hit) return refund;
                return level == 3 && breath > hardCost ? -hardCost : 0;
            }
        }

        public RotationRules rotation;
        public enum Resource { None, Mark, Momentum, Star, Fervor }
        [Header("적중 보상")]
        public Resource resource;
        [Min(0)] public int maxResource, hitsPerCell;
        [Min(0)] public int stepLimit;
        [Min(0)] public float stepReset, stepSafe, stepSpent, directionThreshold;
        [Header("비껴 베기와 난무")]
        [Min(0)] public float stepHold, slipRewardSeconds;
        [Min(0)] public float flurryCellSeconds, flurryAcceleration;
        [Range(0, 1)] public float flurryGrace;
        [Min(0)] public float flurryReach, flurryChase, flurryStand, flurrySteer;

        // 기세는 모션 반복 횟수가 아니라 경과 시간으로 소모한다. 남은 일부는 다음 적중에 이어진다.
        public float BurnMomentum(float available, float elapsed, ref float spent)
        {
            if (elapsed <= 0 || flurryCellSeconds <= 0) return available;
            float cost = Mathf.Min(available, Mathf.Min(Mathf.Max(0, maxResource - spent), elapsed / flurryCellSeconds));
            spent += cost;
            return Mathf.Max(0, available - cost);
        }

        public int CrossTier(float spent) =>
            Mathf.Clamp(Mathf.FloorToInt(spent + 1 - flurryGrace + 1e-5f), 0, maxResource);

        public float FlurrySpeed(float spent) =>
            1 + flurryAcceleration * Mathf.Clamp(Mathf.FloorToInt(spent + 1e-5f), 0, Mathf.Max(0, maxResource - 1));

        [Min(0)] public float quickDrawWindow, dodgeGift;
        public float[] drawTimes;

        // 완벽 회피는 연사 깊이에 따라 달라진 시위 길이의 일정 비율을 미리 당긴다.
        public float RemainingDrawTime(int depth, bool rewarded)
        {
            if (drawTimes == null || drawTimes.Length == 0) return 0f;
            return drawTimes[Mathf.Clamp(depth, 0, drawTimes.Length - 1)]
                * (rewarded ? 1f - Mathf.Clamp01(dodgeGift) : 1f);
        }
        [Min(0)] public float coolAfter, coolEvery, rearAngle, echoRange, tipDistance;
        [Min(0)] public int rearBonus, hawkGain, tipGain, perfectGain;
        [Min(0)] public float snapEarly, snapLate, snapScale;
        [Header("꿰뚫기")]
        [Min(0)] public float thrustReach, thrustCone, repeatSkew, flankAngle, flankClearance;
        [Min(0)] public float baitDuration, crossWindow, crossLate, crossSafe, exitSafe;
        [Min(1)] public float answerScale, crossDamage, crossBreak;
        public bool IsThrustBeat(float secondsFromExit) =>
            secondsFromExit >= -snapEarly && secondsFromExit <= snapLate;

        [Min(0)] public float markLife;
        public ContactFeedbackSO markBurstContact;
        public string cellEarnedSound;
        [Header("회피 중 약공격")]
        [Min(0)] public float dodgeStrikeDistance, dodgeStrikeSeconds, dodgeStrikeSafe;
        [Min(1)] public float dodgeStrikeEase;
        public bool dodgeStrikeRetreat;

        public float DodgeStrikeStep(float elapsed, float seconds)
        {
            if (dodgeStrikeSeconds <= 0f || seconds <= 0f) return 0f;
            float t = Mathf.Clamp01(elapsed / dodgeStrikeSeconds);
            float next = Mathf.Clamp01((elapsed + seconds) / dodgeStrikeSeconds);
            return dodgeStrikeDistance * (Mathf.Pow(1f - t, dodgeStrikeEase) - Mathf.Pow(1f - next, dodgeStrikeEase));
        }

        [Header("조준 이동")]
        [Min(0)] public float aimWalkSpeed;
        [Min(0)] public float aimTurnRate;
        [Header("연속 일반 방어")]
        [Min(0)] public float repeatWindow;
        [Range(0, 1)] public float repeatChip;
        [Min(0)] public float staggerSeconds;
        [Header("방패")]
        [Min(0)] public int blockLimit;
        [Min(0)] public float lowerReset;
        [Min(0)] public float perfectRearm;
        [Min(0)] public int maxPower;
        [Min(0)] public int blockPower;
        [Min(0)] public int perfectPower;
        [Min(0)] public float replyWindow, replyRange, pursuitWindow, liftWindow, finishRange;
        [Min(0)] public float discThrust, discGlint, discCatch, dropEarly, dropLate, dropBonus;
    }
}
