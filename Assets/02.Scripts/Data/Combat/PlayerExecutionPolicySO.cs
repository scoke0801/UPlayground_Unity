using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;

namespace UPlayGround.Data.Combat
{
    /// <summary>공격의 타격 단계마다 선택하는 표현 강도. 미지정 시 기존 공격 종류를 따른다.</summary>
    public enum PlayerImpactRole { Default, Light, Flurry, Accent, Heavy }

    [CreateAssetMenu(menuName = "UPlayGround/전투/처형과 타격 반응")]
    public sealed class PlayerExecutionPolicySO : ScriptableObject
    {
        [Tooltip("플레이어·동료·교대 잔상의 부착형 공격 판정 여유 거리(m)")]
        [Min(0)] public float weaponHitPadding;
        [Min(0)] public float searchRange;
        [Range(0, 180)] public float searchAngle;
        [Range(0, 1)] public float normalHealthRate;
        [Range(0, 1)] public float eliteHealthRate;
        public bool requireBreak;
        [Min(0)] public float perfectGuardBreakDamage;

        [System.Serializable]
        public struct Impact
        {
            [Min(0)] public float duration;
            [Min(0)] public float minDuration;
            [Min(0)] public float maxDuration;
            public bool skipCamera;
            [Range(0, 1)] public float lowMotor;
            [Range(0, 1)] public float highMotor;
            [Min(0)] public float hapticDuration;
            [Range(0, 1)] public float timeScale;
            [Min(0)] public float pulse;
            [Min(0)] public float punch;
            [Min(0)] public float punchDuration;
            public CameraShakeIdType shake;
            public string sound;

            /// <summary>명시한 0도 보존한다. 운동 표본만 역할의 하한까지 끌어올린다.</summary>
            public readonly float StopDuration(bool manual, bool measured, float seconds)
            {
                float limit = maxDuration > 0f ? maxDuration : float.MaxValue;
                if (manual) return Mathf.Clamp(seconds, 0f, limit);
                return measured ? Mathf.Clamp(seconds, Mathf.Min(minDuration, limit), limit)
                    : Mathf.Clamp(duration, 0f, limit);
            }
        }

        public Impact light;
        public Impact heavy;
        public Impact decisive;
        public Impact contact;
        public Impact flurry;
        public Impact accent;
        public Impact finisher;
        public Impact exposure;
        public string perfectSound;
        [Min(0)] public float perfectFlashSeconds;
        [Min(0)] public float perfectFlashLevels;

        public Impact ResolveContact(AttackKind kind, bool counter, PlayerImpactRole role, bool exposed)
        {
            if (exposed && exposure.maxDuration > 0f) return exposure;
            var selected = (counter ? PlayerImpactRole.Heavy : role) switch
            {
                PlayerImpactRole.Light => contact,
                PlayerImpactRole.Flurry => flurry,
                PlayerImpactRole.Accent => accent,
                PlayerImpactRole.Heavy => finisher,
                _ => default
            };
            return selected.maxDuration > 0f ? selected : Resolve(kind, counter);
        }

        public bool CanExecute(MonsterActorGrade grade, float hp, float maxHp, bool broken)
        {
            if (hp <= 0 || maxHp <= 0 || (requireBreak && !broken)) return false;
            return grade switch
            {
                MonsterActorGrade.Normal => hp <= maxHp * normalHealthRate,
                MonsterActorGrade.Elite => hp <= maxHp * eliteHealthRate,
                _ => false,
            };
        }

        public Impact Resolve(AttackKind kind, bool counter) =>
            counter || kind is AttackKind.FinishAttack or AttackKind.ChargeAttack
                ? decisive
                : kind is AttackKind.HeavyAttack or AttackKind.DashAttack or AttackKind.SkillAttack
                    ? heavy : light;
    }
}
