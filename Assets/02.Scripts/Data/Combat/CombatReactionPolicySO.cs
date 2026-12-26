using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Data.Combat
{
    [CreateAssetMenu(fileName = "CombatReactionPolicy", menuName = "UPlayGround/전투/Reaction Policy")]
    public class CombatReactionPolicySO : ScriptableObject
    {
        /// <summary>
        /// 공격 종류별 Poise 피해 배율 표. 0은 "배율 없음(1)" 센티넬이라
        /// 기존 에셋과 신규 필드는 동작이 바뀌지 않는다.
        /// </summary>
        [Serializable]
        public class PoiseEfficiencyTable
        {
            [Range(0f, 3f)] public float normalAttack;
            [Range(0f, 3f)] public float heavyAttack;
            [Range(0f, 3f)] public float jumpAttack;
            [Range(0f, 3f)] public float dashAttack;
            [Range(0f, 3f)] public float finishAttack;
            [Range(0f, 3f)] public float skillAttack;
            [Range(0f, 3f)] public float chargeAttack;

            /// <summary>센티넬 해석 전의 저작값을 반환한다.</summary>
            public float GetRaw(AttackKind kind) => kind switch
            {
                AttackKind.NormalAttack => normalAttack,
                AttackKind.HeavyAttack => heavyAttack,
                AttackKind.JumpAttack => jumpAttack,
                AttackKind.DashAttack => dashAttack,
                AttackKind.FinishAttack => finishAttack,
                AttackKind.SkillAttack => skillAttack,
                AttackKind.ChargeAttack => chargeAttack,
                _ => 0f,
            };
        }

        /// <summary>
        /// 공격 종류별 밀림 거리(m) 표. 0이면 밀지 않는다.
        /// Poise가 깨지지 않은 일반 피격에서도 "맞았다"는 정보를 주는 데이터 축이다.
        /// </summary>
        [Serializable]
        public class HitPushTable
        {
            [Min(0f)] public float normalAttack;
            [Min(0f)] public float heavyAttack;
            [Min(0f)] public float jumpAttack;
            [Min(0f)] public float dashAttack;
            [Min(0f)] public float finishAttack;
            [Min(0f)] public float skillAttack;
            [Min(0f)] public float chargeAttack;

            public float Get(AttackKind kind) => kind switch
            {
                AttackKind.NormalAttack => normalAttack,
                AttackKind.HeavyAttack => heavyAttack,
                AttackKind.JumpAttack => jumpAttack,
                AttackKind.DashAttack => dashAttack,
                AttackKind.FinishAttack => finishAttack,
                AttackKind.SkillAttack => skillAttack,
                AttackKind.ChargeAttack => chargeAttack,
                _ => 0f,
            };
        }

        /// <summary>공격 종류별 휘청임 최대 각(도) 표. 0이면 그 공격에는 휘청이지 않는다.</summary>
        [Serializable]
        public class HitRecoilTable
        {
            [Range(0f, 30f)] public float normalAttack;
            [Range(0f, 30f)] public float heavyAttack;
            [Range(0f, 30f)] public float jumpAttack;
            [Range(0f, 30f)] public float dashAttack;
            [Range(0f, 30f)] public float finishAttack;
            [Range(0f, 30f)] public float skillAttack;
            [Range(0f, 30f)] public float chargeAttack;

            public float Get(AttackKind kind) => kind switch
            {
                AttackKind.NormalAttack => normalAttack,
                AttackKind.HeavyAttack => heavyAttack,
                AttackKind.JumpAttack => jumpAttack,
                AttackKind.DashAttack => dashAttack,
                AttackKind.FinishAttack => finishAttack,
                AttackKind.SkillAttack => skillAttack,
                AttackKind.ChargeAttack => chargeAttack,
                _ => 0f,
            };
        }

        /// <summary>
        /// 맞은 방향으로 상체가 튕겼다 돌아오는 규칙. 피격 상태로 바꾸지 않으므로 경직되지 않는 정예·보스에게도 보인다.
        /// stiffness가 0이면 규칙 전체를 쓰지 않아 기존 에셋의 동작은 바뀌지 않는다.
        /// </summary>
        [Serializable]
        public class HitRecoilRule
        {
            [Tooltip("끄면 수치를 남겨 둔 채 이 등급의 휘청임만 쓰지 않는다. 전후 비교용.")]
            public bool disabled;
            [Tooltip("돌아오는 빠르기(rad/s). 높을수록 짧고 단단하다. 0이면 이 규칙을 쓰지 않는다.")]
            [Range(0f, 40f)] public float stiffness;
            [Tooltip("흔들림이 잦아드는 정도. 낮으면 여러 번 출렁이고 1에 가까우면 한 번에 돌아온다.")]
            [Range(0.05f, 0.95f)] public float damping = 0.42f;
            [Tooltip("연타로 쌓여도 넘지 않는 각(도)")]
            [Range(0f, 45f)] public float maximumDegrees = 22f;
            [Tooltip("머리가 몸보다 늦게 따라오는 시간(초). 0이면 머리는 가슴과 함께 움직인다.")]
            [Range(0f, 0.08f)] public float headLagSeconds;
            [Tooltip("히트스톱으로 몸이 멈춘 동안 흔들림이 진행되는 비율")]
            [Range(0f, 1f)] public float hitStopRate;
            [Tooltip("켜면 앞에서 맞은 플린치 모션을 정면 타격에만 얹는다. 옆과 뒤에서 맞았을 때 반대로 움직이는 것을 막는다.")]
            public bool flinchOnlyFromFront;
            public HitRecoilTable peakDegrees = new();

            public bool IsEnabled => !disabled && stiffness > 0f;
        }

        /// <summary>
        /// 약공격만 이어 맞은 적이 빛나며 버티고 되받아치는 규칙. 언제 버틸지는 BT가 정한다.
        /// warningSeconds가 0이면 규칙 전체를 쓰지 않아 기존 에셋의 동작은 바뀌지 않는다.
        /// </summary>
        [Serializable]
        public class DefianceRule
        {
            [Tooltip("끄면 수치를 남겨 둔 채 이 등급은 버티지 않는다. 전후 비교용.")]
            public bool disabled;
            [Tooltip("빛나기 시작한 뒤 첫 타격까지 주는 시간(초). 0이면 이 규칙을 쓰지 않는다.")]
            [Min(0f)] public float warningSeconds;
            [Tooltip("이 레벨부터 버틴다. 0이면 레벨과 관계없이 버틴다.")]
            [Min(0)] public int minimumLevel;
            [Tooltip("방패를 든 적(EnemyBehaviorSO.carriesShield)이 버티기 시작하는 레벨. 0이면 레벨과 관계없이 버틴다.")]
            [Min(0)] public int shieldMinimumLevel;
            [Tooltip("버티기까지 이어 맞아야 하는 약공격 횟수")]
            [Min(1)] public int requiredLightHits = 5;
            [Tooltip("버티기를 시작한 뒤 다시 버틸 수 있을 때까지의 시간(초). 약공격 연타 뒤 강공격으로 끊기를 되풀이해 계속 기절시키지 못하게 한다.")]
            [Min(0f)] public float cooldownSeconds;
            [Tooltip("버티는 동안 약공격이 주는 Poise 피해 배율")]
            [Range(0f, 1f)] public float lightPoiseRate = 0.25f;
            [Tooltip("켜면 버티는 공격은 약공격으로 쳐낼 수 없다. 끄면 연타하다가 우연히 쳐내도 적이 기절한다.")]
            public bool deniesLightClash = true;
            [Tooltip("강공격이나 기술로 끊었을 때의 기절 시간(초)")]
            [Min(0f)] public float shatterStunSeconds = 2.5f;
            [Tooltip("버티는 동안의 몸빛")]
            [ColorUsage(false, true)] public Color glowColor = new(2.2f, 0.75f, 0.12f);
            [Range(0f, 1f)] public float glowPulse = 0.28f;
            [Min(0f)] public float glowPulseSpeed = 18f;
            public string startFxKey;
            public string startSoundKey;
            public string shatterFxKey;
            public string shatterSoundKey;

            public bool IsEnabled => !disabled && warningSeconds > 0f;

            /// <summary>이 레벨의 적이 버틸 수 있는지. 방패를 든 적은 둘 중 낮은 기준을 쓴다.</summary>
            public bool AllowsLevel(int level, bool carriesShield)
                => level >= minimumLevel || (carriesShield && level >= shieldMinimumLevel);
        }

        /// <summary>
        /// 띄워진 적이 공중에서 맞을 때의 탄도 규칙. refloatSpeed가 0이면 규칙 전체를 쓰지 않고
        /// 기존처럼 점프·낙하·착지로 처리하므로 기존 에셋의 동작은 바뀌지 않는다.
        /// </summary>
        [Serializable]
        public class AirborneJuggleRule
        {
            [Tooltip("띄워진 뒤 공중에서 맞기 전까지의 중력 배율 보정. 띄우기 높이를 정한다. 0이면 1로 본다.")]
            [Min(0f)] public float launchGravityScale;
            [Tooltip("공중에서 맞은 뒤의 중력 배율 보정. 낮을수록 오래 떠 있다. 0이면 1로 본다.")]
            [Min(0f)] public float gravityScale;
            [Tooltip("공중에서 맞을 때마다 중력 배율에 더하는 값")]
            [Min(0f)] public float gravityPerHit;

            [Tooltip("공중 첫 피격에서 다시 떠오르는 속도(m/s). 0이면 이 규칙을 쓰지 않는다.")]
            [Min(0f)] public float refloatSpeed;
            [Tooltip("맞을 때마다 줄어드는 재부양 속도(m/s). 무한 콤보를 막는다.")]
            [Min(0f)] public float refloatDecay;
            [Tooltip("재부양 속도의 하한(m/s). 0이면 계속 맞은 적은 더 이상 떠오르지 않는다.")]
            [Min(0f)] public float refloatMinimumSpeed;
            [Tooltip("재부양할 때 공격 방향으로 밀리는 속도(m/s)")]
            [Min(0f)] public float refloatPush;

            [Tooltip("내리꽂힐 때 공격 방향으로 밀리는 속도(m/s)")]
            [Min(0f)] public float slamPush;
            [Tooltip("내리꽂혀 바닥에 닿은 속도 중 되튀는 비율")]
            [Range(0f, 1f)] public float bounceRatio;
            [Tooltip("되튀는 속도의 상한(m/s)")]
            [Min(0f)] public float bounceMaximumSpeed;

            [Tooltip("내리꽂힌 뒤 누워 있는 시간(초)")]
            [Min(0f)] public float slamDownDuration;
            [Tooltip("내리꽂히지 않고 떨어졌을 때 누워 있는 시간(초)")]
            [Min(0f)] public float landDownDuration;

            public bool IsEnabled => refloatSpeed > 0f;

            /// <summary>hitCount번째(1부터) 공중 피격의 재부양 속도. 아래로 끌어내리지는 않는다.</summary>
            public float GetRefloatSpeed(int hitCount)
                => Mathf.Max(refloatMinimumSpeed, refloatSpeed - refloatDecay * Mathf.Max(0, hitCount - 1));

            /// <summary>공중 피격 횟수를 반영한 중력 배율. 원래 중력보다 무거워지지는 않는다.</summary>
            public float GetGravityScale(int hitCount)
            {
                if (hitCount <= 0)
                    return launchGravityScale <= 0f ? 1f : Mathf.Min(1f, launchGravityScale);
                return gravityScale <= 0f ? 1f : Mathf.Min(1f, gravityScale + gravityPerHit * (hitCount - 1));
            }
        }

        [Serializable]
        public class GradeRule
        {
            public MonsterActorGrade grade = MonsterActorGrade.Normal;
            public bool requirePoiseBreakForState;
            public bool allowForceReaction = true;
            public bool allowHit = true;
            public bool allowStun = true;
            public bool allowKnockdown = true;
            public bool allowAirborne = true;
            public bool allowGrab = true;

            [Header("이 등급이 하는 공격")]
            [Tooltip("켜면 이 등급의 공격은 패리할 수 없다(가드와 회피는 가능). 공격 데이터에서 '등급과 관계없이 패리 가능'을 켠 공격만 예외다.")]
            public bool attacksDenyParry;

            [Header("취약 배율 (행동불능 상태에서 받는 피해 배율)")]
            [Tooltip("0이면 기본값 사용. 1보다 작은 값은 1(보너스 없음)로 처리. Break 노출 배율은 MonsterBreakGaugeSO에서 따로 관리하며 데미지 적용 시 더 큰 쪽 하나만 반영된다.")]
            [Min(0f)] public float hitVulnerabilityMultiplier = 0f;
            [Min(0f)] public float stunVulnerabilityMultiplier = 0f;
            [Min(0f)] public float knockdownVulnerabilityMultiplier = 0f;
            [Min(0f)] public float airborneVulnerabilityMultiplier = 0f;
            [Min(0f)] public float grabbedVulnerabilityMultiplier = 0f;

            [Header("Poise 피해 효율 (공격 종류별 배율)")]
            [Tooltip("이 등급이 받는 Poise 피해에 공격 종류별로 곱하는 배율. 0이면 1(변화 없음).\n"
                     + "약공격을 낮추고 강공을 높이면 종류를 섞어 쓸 이유가 생긴다. 0.5 미만은 약공격 단독 클리어를 막으므로 피한다.")]
            public PoiseEfficiencyTable poiseEfficiency = new();

            [Header("일반 피격 반응 (Poise가 깨지지 않은 타격)")]
            [Tooltip("공격 종류별 밀림 거리(m). 0이면 밀리지 않는다. 약공은 연타 흐름이 끊기지 않게 작게, 강공·스킬은 크게 둔다.")]
            public HitPushTable hitPush = new();
            [Tooltip("켜면 피격 시 상체 플린치를 얹는다. 이동·공격 판단은 끊지 않는다.")]
            public bool useHitFlinch;
            [Tooltip("맞은 방향과 세기에 따라 상체가 튕겼다 돌아온다. 이동·공격 판단은 끊지 않는다.")]
            public HitRecoilRule hitRecoil = new();

            [Header("버티며 되받아치기 (약공격 연타)")]
            public DefianceRule defiance = new();

            [Header("공중 피격 (띄워진 뒤)")]
            public AirborneJuggleRule airborneJuggle = new();
        }

        [Tooltip("등급별 피격 리액션 정책. 같은 등급이 여러 번 있으면 먼저 발견된 항목을 사용한다.")]
        public List<GradeRule> monsterGradeRules = new();

        public GradeRule GetRule(MonsterActorGrade grade)
        {
            if (monsterGradeRules == null)
                return null;

            for (int i = 0; i < monsterGradeRules.Count; i++)
            {
                GradeRule rule = monsterGradeRules[i];
                if (rule != null && rule.grade == grade)
                    return rule;
            }

            return null;
        }
    }
}
