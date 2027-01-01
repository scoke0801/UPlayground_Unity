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
        [System.Serializable]
        public struct DualBladeReach
        {
            [Min(0)] public float height, reach, radius;
            [Range(0, 90)] public float halfAngle;
            [Min(0)] public float followSeconds, turnDegreesPerSecond;
            public LayerMask obstacles;

            public readonly bool ContainsDirection(Vector3 forward, Vector3 offset)
            {
                offset.y = 0f;
                return Vector3.Dot(forward, offset) >= offset.magnitude * Mathf.Cos(halfAngle * Mathf.Deg2Rad);
            }
        }

        [Tooltip("쌍검 연타에서 양손 사이를 메우는 전방 캡슐. 길이와 반경은 미터 단위")]
        public DualBladeReach dualBlade;
        [Min(0)] public float searchRange;
        [Range(0, 180)] public float searchAngle;
        [Range(0, 1)] public float normalHealthRate;
        [Range(0, 1)] public float eliteHealthRate;
        public bool requireBreak;
        [Min(0)] public float perfectGuardBreakDamage;

        /// <summary>
        /// 방어 자세로 걷는 규칙. speed가 0이면 규칙 전체를 쓰지 않고 기존처럼 제자리에서만 막는다.
        /// 막는 각도, 막기 횟수, 퍼펙트 가드 판정에는 영향을 주지 않는다.
        /// </summary>
        [System.Serializable]
        public class GuardMoveRule
        {
            [Tooltip("끄면 수치를 남겨 둔 채 방어 중 제자리에 선다. 전후 비교용.")]
            public bool disabled;
            [Tooltip("방어 걷기 속도(m/s). 0이면 이 규칙을 쓰지 않는다.")]
            [Min(0f)] public float speed;
            [Tooltip("뒤로 걸을 때 속도 비율. 물러나며 막기만 하는 것이 가장 쉬운 답이 되지 않게 한다.")]
            [Range(0.1f, 1f)] public float backwardRate = 1f;
            [Tooltip("옆으로 걸을 때 속도 비율. 옆걸음 클립은 보폭이 짧아 앞걸음과 같은 속도를 내면 발이 미끄러지거나 종종거린다.")]
            [Range(0.1f, 1f)] public float sideRate = 1f;
            [Tooltip("방어 걷기 클립이 원속도에서 나아가는 속도(m/s). 발이 미끄러지지 않게 재생 속도를 맞추는 기준이다.")]
            [Min(0.1f)] public float clipSpeed = 2f;
            [Tooltip("방어를 시작하고 발을 떼기까지의 시간(초)")]
            [Min(0f)] public float startDelay;
            [Tooltip("막아 낸 뒤 발을 떼지 못하고 버티는 시간(초)")]
            [Min(0f)] public float blockHold;
            [Tooltip("출발 반응. 높을수록 빨리 속도가 붙는다.")]
            [Min(0.1f)] public float acceleration = 9f;
            [Tooltip("정지 반응. 높을수록 빨리 멈춘다.")]
            [Min(0.1f)] public float braking = 14f;
            [Tooltip("이 거리(m) 안에서 방어를 시작할 때 앞에 있던 적을 바라보며 걷는다. 0이면 락온한 적만 바라본다.")]
            [Min(0f)] public float facingRange;
            [Tooltip("바라보는 적을 따라 도는 최대 속도(도/초). 빠르게 옆으로 도는 적까지 따라가면 측면이 뚫리는 규칙이 무너진다.")]
            [Min(0f)] public float turnSpeed;
            [Tooltip("방어 걷기 클립이 없는 무기는 하체는 걷고 상체는 방어 자세를 겹친다. 끄면 제자리에 선다.")]
            public bool splitPose;

            public bool IsEnabled => !disabled && speed > 0f;

            /// <summary>몸이 보는 방향 기준의 진행 방향(전후, 좌우)에 맞는 속도 비율</summary>
            public float DirectionRate(float forward, float side) =>
                forward * forward * (forward < 0f ? backwardRate : 1f) + side * side * sideRate;
        }

        [Header("방어 걷기")]
        public GuardMoveRule guardMove = new();

        [Header("벤 자세의 여운")]
        [Tooltip("켜면 모션의 AttackPoseLinger 구간에서 입력이 없을 때 벤 자세를 느리게 보여 준다. 구간과 배율은 모션마다 정한다.")]
        public bool attackPoseLinger;

        /// <summary>
        /// 이어지는 공격 사이를 페이드 대신 관성 전환으로 잇는 시험 규칙.
        /// 앞뒤 모션이 모두 목록에 있을 때만 쓰므로 다른 공격과 캐릭터에는 영향을 주지 않는다.
        /// </summary>
        [System.Serializable]
        public class InertialAttackRule
        {
            [Tooltip("켜면 목록 안의 모션끼리 이어질 때 지금 자세와 속도를 이어받아 넘어간다.")]
            public bool enabled;
            [Tooltip("자세 차이를 줄이는 시간(초)")]
            [Range(0.04f, 0.4f)] public float blendSeconds = 0.14f;
            public System.Collections.Generic.List<UPlayGround.Animation.MotionSetAsset> motions = new();

            /// <summary>두 모션 사이에 관성 전환을 쓰는지 반환한다.</summary>
            public bool Connects(UPlayGround.Animation.MotionSetAsset from, UPlayGround.Animation.MotionSetAsset to)
                => enabled && from != null && to != null && from != to && motions != null
                   && motions.Contains(from) && motions.Contains(to);
        }

        [Header("관성 전환 (시험)")]
        public InertialAttackRule inertialAttack = new();

        [System.Serializable]
        public struct Impact
        {
            [Min(0)] public float duration;
            [Min(0)] public float minDuration;
            [Min(0)] public float maxDuration;
            [Tooltip("수동 저작한 정지만 별도로 허용하는 상한. 0이면 자동 상한을 공유한다.")]
            [Min(0)] public float manualLimit;
            [Min(0)] public float victimDurationScale;
            public bool skipCamera;
            [Range(0, 1)] public float lowMotor;
            [Range(0, 1)] public float highMotor;
            [Min(0)] public float hapticDuration;
            [Range(0, 1)] public float timeScale;
            [Min(0)] public float pulse;
            [Min(0)] public float punch;
            [Min(0)] public float punchDuration;
            [Tooltip("명중 직후 줄일 시야각(도). 펀치 시간 동안 복귀하며 연속 적중에는 가장 큰 값만 사용한다.")]
            [Min(0)] public float focusDegrees;
            public CameraShakeIdType shake;
            public string sound;

            /// <summary>명시한 0도 보존한다. 운동 표본만 역할의 하한까지 끌어올린다.</summary>
            public readonly float StopDuration(bool manual, bool measured, float seconds)
            {
                float limit = maxDuration > 0f ? maxDuration : float.MaxValue;
                if (manual) return Mathf.Clamp(seconds, 0f, manualLimit > 0f ? manualLimit : limit);
                return measured ? Mathf.Clamp(seconds, Mathf.Min(minDuration, limit), limit)
                    : Mathf.Clamp(duration, 0f, limit);
            }

            public readonly float VictimDuration(float seconds)
                => seconds * (victimDurationScale > 0f ? victimDurationScale : 1f);
        }

        [Header("명중 강도와 결정타")]
        [Tooltip("가로축은 정지 시간(초). 세로축은 카메라·파편·상체 반동의 배율")]
        public AnimationCurve contactGain;
        [Min(0)] public float decisiveThreshold;
        [Min(0)] public float decisiveSlowDuration;
        [Range(0, 1)] public float decisiveSlowScale;

        public float ContactGain(float seconds) => seconds > 0f && contactGain is { length: > 0 }
            ? Mathf.Max(0f, contactGain.Evaluate(seconds)) : 1f;

        [Header("단발 기본 공격")]
        [Tooltip("첫 접촉까지 남은 시간(초)에 따른 재생 배율")]
        public AnimationCurve approachSpeed;
        [Min(0)] public float lingerDuration;
        [Min(0)] public float settleDuration;
        [Range(0.1f, 1f)] public float lingerRate;
        [Min(1)] public float catchUpRate;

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
