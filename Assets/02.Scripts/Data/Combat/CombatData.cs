using System;
using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Data.Projectile;

namespace UPlayGround.Data
{
    /// <summary>
    /// MotionSet/HitPhase 기반 자동 분석 결과.
    /// 1차 구현은 AnimationClip 샘플링 없이 Collision 타이밍과 공격 카테고리 기반 초안값을 저장한다.
    /// </summary>
    [Serializable]
    public class AttackMotionAnalysisResult
    {
        [Tooltip("true면 실제 AnimationClip 샘플링이 아니라 MotionSet 타이밍/공격 카테고리 기반 추정값이다.")]
        public bool isEstimated = true;

        [Range(0f, 1f)] public float weaponSpeedScore;
        [Range(0f, 1f)] public float rootMotionScore;
        [Range(0f, 1f)] public float bodyRotationScore;
        [Range(0f, 1f)] public float attackWeightScore;
        [Range(0f, 1f)] public float impactScore;

        public float activeStart;
        public float activeEnd;
        public float activeDuration;
        public float startupDuration;
        public float recoveryDuration;
    }

    /// <summary>
    /// 적중/허공 공격 피드백에 사용할 확정 반응 데이터.
    /// HitStop은 실제 적중 시점에서만 사용하고, FakeImpact는 허공 공격 연출에 사용한다.
    /// </summary>
    [Serializable]
    public class AttackReactionData
    {
        public float impactTime;

        [Header("Hit Confirm")]
        public float hitStopDuration;
        [HideInInspector] public bool hasExplicitHitStop;
        [Range(0.01f, 1f)] public float hitStopScale = 0.1f;

        [Header("Camera")]
        public float cameraShakeAmplitude;
        public float cameraShakeDuration;
        public float fovKickAmount;
        public float fovKickDuration;

        [Header("Air Swing")]
        public float trailIntensity;
        [Range(0.01f, 1f)] public float fakeImpactSlowScale = 0.9f;
        public float fakeImpactDuration;
    }

    [Serializable]
    public class ManualReactionOverride
    {
        public bool overrideImpactTime;
        public float impactTime;

        public bool overrideHitStop;
        public float hitStopDuration;
        [Range(0.01f, 1f)] public float hitStopScale = 0.1f;

        public bool overrideCamera;
        public float cameraShakeAmplitude;
        public float cameraShakeDuration;

        public bool overrideFov;
        public float fovKickAmount;
        public float fovKickDuration;

        public bool overrideTrail;
        public float trailIntensity;

        public bool overrideFakeImpact;
        [Range(0.01f, 1f)] public float fakeImpactSlowScale = 0.9f;
        public float fakeImpactDuration;
    }

    [Serializable]
    public class AttackReactionProfile
    {
        [Tooltip("실측 운동 데이터가 있는 부착형 근접 공격에만 적용한다. 비어 있으면 기존 수치를 사용한다.")]
        public MotionImpactResponseSO motionResponse;
        public bool useAutoReaction = true;
        public bool hasAutoReactionGenerated;
        public AttackMotionAnalysisResult analysis = new AttackMotionAnalysisResult();
        public AttackReactionData autoData = new AttackReactionData();

        public bool useManualOverride;
        public ManualReactionOverride manualOverride = new ManualReactionOverride();

        [NonSerialized] private AttackReactionData _resolvedCache;

        public AttackReactionData Resolve()
        {
            if (!useAutoReaction)
                return null;

            AttackReactionData source = autoData ?? new AttackReactionData();
            if (!useManualOverride || manualOverride == null)
                return source;

            _resolvedCache ??= new AttackReactionData();
            _resolvedCache.impactTime = manualOverride.overrideImpactTime ? manualOverride.impactTime : source.impactTime;
            _resolvedCache.hitStopDuration = manualOverride.overrideHitStop ? manualOverride.hitStopDuration : source.hitStopDuration;
            _resolvedCache.hitStopScale = manualOverride.overrideHitStop ? manualOverride.hitStopScale : source.hitStopScale;
            _resolvedCache.hasExplicitHitStop = source.hasExplicitHitStop || manualOverride.overrideHitStop;
            _resolvedCache.cameraShakeAmplitude = manualOverride.overrideCamera ? manualOverride.cameraShakeAmplitude : source.cameraShakeAmplitude;
            _resolvedCache.cameraShakeDuration = manualOverride.overrideCamera ? manualOverride.cameraShakeDuration : source.cameraShakeDuration;
            _resolvedCache.fovKickAmount = manualOverride.overrideFov ? manualOverride.fovKickAmount : source.fovKickAmount;
            _resolvedCache.fovKickDuration = manualOverride.overrideFov ? manualOverride.fovKickDuration : source.fovKickDuration;
            _resolvedCache.trailIntensity = manualOverride.overrideTrail ? manualOverride.trailIntensity : source.trailIntensity;
            _resolvedCache.fakeImpactSlowScale = manualOverride.overrideFakeImpact ? manualOverride.fakeImpactSlowScale : source.fakeImpactSlowScale;
            _resolvedCache.fakeImpactDuration = manualOverride.overrideFakeImpact ? manualOverride.fakeImpactDuration : source.fakeImpactDuration;
            return _resolvedCache;
        }
    }

    public enum TelegraphShape
    {
        Circle,
        Cone,
        Line
    }

    public enum TelegraphAnchorType
    {
        CasterOffset,
        TargetPosition
    }

    /// <summary>타격 순간의 페이즈가 정한 관통과 적중 보상. 발사 후 무기를 바꿔도 유지한다.</summary>
    [Serializable]
    public struct WeaponImpact
    {
        [Min(0)] public int marks, stars, tally, burstLimit;
        [Min(0)] public int fervor, momentum;
        public bool thrust, wound;
        public bool shieldShove, shieldLift;
        public bool pinBlade;
        [Tooltip("이 타격에 지정된 상승 속도로 띄우기를 요청한다. 적 등급별 면역은 그대로 적용한다.")]
        public bool launch;
        [Tooltip("정면 공격을 받아낸 뒤 원래 공격자에게만 적용하는 방패 올려치기")]
        public bool counterLift;
        [Min(0)] public float openGuardSeconds;
        [Min(0)] public float ruptureDelay, extraWoundDamage, snapDamage;
        [Min(0)] public float damagePerBloom;
        [Min(0)] public float burstDamage, burstBreak, lastBonus, preciseBonus;
        public bool pierce;
        [Range(0, 1)] public float falloff, minimum;

        public float NextScale(float current) =>
            falloff > 0 ? Mathf.Max(minimum, current * falloff) : current;

        public float Burst(int count, int capacity, bool precise) =>
            count < 1 ? 0 : burstDamage * (count + (count == capacity ? lastBonus : 0))
                * (precise ? 1 + preciseBonus : 1);
    }

    /// <summary>
    /// 하나의 공격 애니메이션 안에서 발생하는 개별 히트 구간 데이터.
    /// BeginCollisionEvent의 hitPhaseIndex와 1:1 매칭된다.
    /// </summary>
    [Serializable]
    public class HitPhaseData
    {
        public WeaponImpact weaponHit;
        [Tooltip("직전 판정의 범위 확장. 이미 맞은 대상과 대표 타격 연출을 공유한다.")]
        public bool continuesPreviousContact;
        public PlayerImpactRole impactRole;
        public ContactFeedbackSO contactFeedback;
        public UPlayGround.Data.ReactiveEnvironment.EnvironmentHitPayload environment;
        [Tooltip("이 명중이 불 부여 열량을 수신합니다. 기본값은 기존 데이터의 열 입력을 바꾸지 않습니다.")]
        public bool receivesImbuedHeat;
        [Min(0f)] public float imbuedHeatWeight;

        /// <summary>명시 열과 부여 열은 중복 가산하지 않고 큰 값을 사용한다.</summary>
        public UPlayGround.Data.ReactiveEnvironment.EnvironmentHitPayload ResolveEnvironment(float imbuedHeat)
        {
            var payload = environment;
            if (receivesImbuedHeat && float.IsFinite(imbuedHeat) && imbuedHeat >= 0f
                && float.IsFinite(imbuedHeatWeight) && imbuedHeatWeight >= 0f)
            {
                float heat = imbuedHeat * imbuedHeatWeight;
                if (float.IsFinite(heat)) payload.heatImpulse = Mathf.Max(payload.heatImpulse, heat);
            }
            return payload;
        }

        [Header("Damage")]
        public float damage = 10f;
        [Tooltip("적중 시 Poise를 깎는 양. 0이면 Poise를 깎지 않음")]
        public float poiseDamage = 30f;
        [Tooltip("몬스터 Break Gauge 잔량을 깎는 양. 0이면 Break 피해 없음")]
        public float breakDamage = 10f;
        [Tooltip("이 히트 페이즈가 발사할 조합형 투사체 정의. 비어 있으면 레거시 투사체 경로를 사용한다.")]
        public ProjectileDefinitionSO projectileDefinition;
        public AttackReactionType reactionType = AttackReactionType.Hit;
        [Tooltip("0이면 상태/애니메이션 기본 지속시간을 사용한다.")]
        public float reactionDuration = 0f;
        [Tooltip("true면 Poise가 남아 있어도 해당 리액션 상태 전환을 강제한다.")]
        public bool forceReaction = false;
        [Tooltip("true면 Break Gauge 잔량과 무관하게 즉시 노출(브레이크 공격 가능) 상태로 만든다.")]
        public bool forceBreakExpose = false;

        [Header("Attached HitBox")]
        [Tooltip("BeginCollisionEvent에 그룹이 없을 때 사용할 CombatHitbox.groupId")]
        public string hitboxGroupId = "Default";

        [Header("Telegraph (Generated — HitBox에서 베이크)")]
        [Tooltip("적 텔레그래프/위협존 기준 위치. attackOrigin 상대 좌표. 직접 수정 금지 — 부착형 HitBox impact 포즈에서 베이크된다.")]
        public Vector3 impactOffset = new Vector3(0, 1, 1.5f);
        [Min(0f)]
        [Tooltip("적 텔레그래프/위협존 반경. 직접 수정 금지 — 부착형 HitBox impact 포즈에서 베이크된다.")]
        public float targetingRange = 1.5f;

        [Header("FX")]
        public string hitParticleName = "LiteHit";

        [Header("Reaction Forces")]
        public float pullForce      = 10f;
        public float airborneForce  = 8f;
        public float knockBackForce = 10f;
        [Tooltip("넉백 감속 강도. 높을수록 빠르게 멈춤\nKnockBack 권장: 20 / Airborne 권장: 5")]
        public float knockBackDrag  = 20f;
        [Tooltip("이미 띄워진 적을 내리꽂는 하강 속도(m/s). 0이면 내리꽂지 않는다. 지상의 적에게는 영향이 없다.")]
        [Min(0f)] public float airborneSlamSpeed;

        [Header("Grab")]
        [Tooltip("Grab 지속 시간 (초)")]
        public float grabDuration = 1.5f;

        [Header("Forced Motion")]
        [Tooltip("피격자에게 강제할 리액션 모션 슬롯. 비어 있으면 공격 반응 종류와 방향에 따른 기본 슬롯을 사용합니다.")]
        public GameplayTag victimForcedMotionSlot;
        [Tooltip("true면 등급 리액션 정책(allowHit/requirePoiseBreak 등)을 무시하고 피격 리액션을 보장한다. 보스 등 강인한 적도 확실히 흔들린다.")]
        public bool guaranteedReaction = false;

        [Header("Auto Reaction")]
        public AttackReactionProfile reactionProfile = new AttackReactionProfile();

        /// <summary>
        /// 히트 페이즈가 없는 모션 전용 Ability용 무피해 페이즈.
        /// 기본 생성자는 damage 10 / poise 30 / break 10을 가지므로, 페이즈 부재를
        /// 기본 인스턴스로 대체하면 의도하지 않은 유령 피해가 발생한다.
        /// 텔레그래프·위협 UI가 쓰는 impactOffset/targetingRange는 기본값을 유지한다.
        /// </summary>
        public static HitPhaseData CreateNonDamaging() => new()
        {
            damage = 0f,
            poiseDamage = 0f,
            breakDamage = 0f,
        };
    }

    /// <summary>
    /// 기본 공격 정보. 히트 판정 수치만 소유하며 모션 참조는 포함하지 않는다.
    /// 실행 모션은 형제 필드인 <see cref="AbilityAttackInfo.motionKey"/>가 소유한다.
    /// hitPhases[0]이 기본값이며, 멀티 히트 공격은 hitPhases를 추가한다.
    /// </summary>
    [Serializable]
    public class AttackInfoBase
    {
        [Header("Basic Info")]
        public AttackType attackType = AttackType.Melee;

        [Header("Hit Phases")]
        [Tooltip("히트 구간 별 데이터. BeginCollisionEvent의 hitPhaseIndex와 인덱스가 일치해야 한다.")]
        public List<HitPhaseData> hitPhases = new List<HitPhaseData> { new HitPhaseData() };

        /// <summary>
        /// 히트 페이즈가 하나라도 있는지. 공격 Ability와 모션 전용 Ability를 구분하는 파생 술어로,
        /// 손으로 켜는 플래그보다 이쪽이 권위 있다. 런타임 BT 공격 선택도 이 값을 쓴다.
        /// </summary>
        public bool HasHitPhases => hitPhases != null && hitPhases.Count > 0;

        /// <summary>
        /// 인덱스가 범위를 벗어나면 마지막 Phase를 반환 (안전 폴백).
        /// 페이즈가 아예 없으면 무피해 페이즈를 반환한다 — 부재를 알리지 않고 값을 만들어
        /// 주므로, 공격 여부 판정에는 이 메서드가 아니라 <see cref="HasHitPhases"/>를 쓴다.
        /// </summary>
        public HitPhaseData GetHitPhase(int index)
        {
            if (!HasHitPhases) return HitPhaseData.CreateNonDamaging();
            return hitPhases[Mathf.Clamp(index, 0, hitPhases.Count - 1)];
        }

        public AttackReactionType reactionType => GetHitPhase(0).reactionType;
        public string hitParticleName          => GetHitPhase(0).hitParticleName;
        public Vector3 impactOffset            => GetHitPhase(0).impactOffset;
        public float targetingRange            => GetHitPhase(0).targetingRange;
        public float damage                    => GetHitPhase(0).damage;
        public float poiseDamage               => GetHitPhase(0).poiseDamage;
        public float breakDamage               => GetHitPhase(0).breakDamage;
    }

    /// <summary>
    /// 차지 단계별 공격 데이터.
    /// AnimKey는 AbilitySetSO의 차지 단계 Ability Payload가 소유한다.
    /// </summary>
    [Serializable]
    public class ChargeStageData
    {
        [Header("Hit Phases")]
        [Tooltip("히트 구간 별 데이터. BeginCollisionEvent의 hitPhaseIndex와 인덱스가 일치해야 한다.")]
        public List<HitPhaseData> hitPhases = new List<HitPhaseData> { new HitPhaseData() };

        [Tooltip("공격 중 캔슬 가능한 입력 액션 마스크 (None이면 캔슬 불가).\n허용 구간은 캔슬 윈도우(콜리전 비활성 구간)가 결정 — 액티브 히트 중엔 캔슬 불가.\n공격타입(Light/Heavy/Skill)은 '다른 타입'으로의 전환용. 같은 타입 연계는 ComboWindow 사용.")]
        public PlayerInterruptAction interruptActions = PlayerInterruptAction.None;

        public bool HasHitPhases => hitPhases != null && hitPhases.Count > 0;

        /// <summary>페이즈가 없으면 무피해 페이즈를 반환한다. 근거는 AttackInfoBase.GetHitPhase와 같다.</summary>
        public HitPhaseData GetHitPhase(int index)
        {
            if (!HasHitPhases) return HitPhaseData.CreateNonDamaging();
            return hitPhases[Mathf.Clamp(index, 0, hitPhases.Count - 1)];
        }
    }

    /// <summary>적을 띄우는 데 성공한 순간 공격자도 함께 솟는 탄도. 빗나가거나 띄울 수 없는 적이면 발동하지 않는다.</summary>
    [Serializable]
    public class SelfLaunchProfile
    {
        [Tooltip("함께 솟는 속도(m/s). 0이면 솟지 않는다.")]
        [Min(0f)] public float upwardSpeed;
        [Tooltip("이 공격이 끝나거나 공중 공격으로 이어질 때까지의 중력 배율 보정")]
        [Min(0f)] public float gravityScale = 1f;

        public bool IsEnabled => upwardSpeed > 0f;
    }

    [Serializable]
    public class AerialMovementProfile
    {
        [Tooltip("진입 순간 상승 속도가 이 값보다 작으면 보정한다. 0이면 기존 탄도를 그대로 보존한다.")]
        [Min(0f)] public float minimumEntryUpwardSpeed;

        [Tooltip("공격 시작 구간의 중력 배율 보정")]
        [Min(0f)] public float startupGravityScale = 1f;
        [Min(0f)] public float startupDuration = 0.1f;

        [Tooltip("정점 부근의 중력 배율 보정")]
        [Min(0f)] public float apexGravityScale = 1f;
        [Min(0f)] public float apexVelocityThreshold;
        [Min(0f)] public float maximumApexDuration;

        [Tooltip("시작/정점 구간 이후 중력 배율 보정")]
        [Min(0f)] public float recoveryGravityScale = 1f;
        [Tooltip("0이면 종단 낙하 속도를 제한하지 않는다.")]
        [Min(0f)] public float terminalFallSpeed;

        [Tooltip("공중 공격 중 수평 루트모션 반영률. 수직 루트모션은 항상 물리 탄도에서 제외한다.")]
        [Range(0f, 1f)] public float horizontalRootMotionInfluence;
    }

    /// <summary>
    /// 캐릭터 공격 정보, 에디터 타임 사전 설정
    /// </summary>
    [Serializable]
    public class AbilityAttackInfo
    {
        public BossPatternSO pattern;
        [Header("Motion")]
        [Tooltip("Ability/Variant를 액터 소유 모션에 연결하는 실행 키입니다.\n"
                 + "공격 수치(baseInfo)와 형제 관계이며, 모션 교체와 밸런스 조정을 서로 독립적으로 편집합니다.")]
        public MotionKey motionKey;

        [Tooltip("모션 콘텐츠가 아직 확정되지 않은 공격입니다. 켜져 있으면 AI 자동 선택에서 제외되고, "
                 + "연결 검사는 Motion Key 미해석을 실패 대신 보류로 다룹니다.\n"
                 + "모션을 연결하면 끕니다. Key가 해석되는데 켜져 있으면 연결 검사가 실패합니다.")]
        public bool isMotionContentPending;

        [Header("Attack")]
        [Tooltip("히트 판정 수치입니다. 모션 참조를 포함하지 않습니다.")]
        public AttackInfoBase baseInfo;

        [Tooltip("공격 중 캔슬 가능한 입력 액션 마스크 (None이면 캔슬 불가).\n허용 구간은 캔슬 윈도우(콜리전 비활성 구간)가 결정 — 액티브 히트 중엔 캔슬 불가.\n공격타입(Light/Heavy/Skill)은 '다른 타입'으로의 전환용. 같은 타입 연계는 ComboWindow 사용.")]
        public PlayerInterruptAction interruptActions = PlayerInterruptAction.None;

        [Min(0f)]
        [Tooltip("마지막 히트 판정이 끝난 뒤 이동 후딜 캔슬을 허용하기까지의 지연 시간(초). 0이면 기존처럼 조건 충족 즉시 이동 캔슬.")]
        public float moveCancelDelayAfterLastHit = 0f;

        [Header("AI Selection")]
        [Tooltip("몬스터 AI가 AbilitySet 후보 중 이 공격을 자동 선택할 수 있는지 지정합니다.\n"
                 + "false인 Ability는 연출·명시 실행에는 사용할 수 있지만 BT/Intent 자동 선택 후보에서는 제외됩니다.")]
        public bool aiSelectable;
        public SkillType skillType = SkillType.Attack;
        [Tooltip("BT가 특정 공격 카테고리를 요청할 때 필터링에 사용한다. "
                 + "None은 미설정 오류이며, 모든 요청에 참여해야 하면 Any를 사용한다.")]
        public AbilityAttackCategory attackCategory = AbilityAttackCategory.None;
        [Tooltip("BT가 대표기·응징·카운터처럼 전술 역할을 요청할 때 필터링한다. "
                 + "복수 역할을 함께 지정할 수 있다.")]
        public AbilityAIRole aiRoles = AbilityAIRole.None;
        [Min(1)] public int requiredLevel = 1;
        [Range(0f, 100f)] public float selectionWeight = 10f;

        [Header("Telegraph")]
        [Tooltip("바닥에 공격 범위를 그린다. 기본 공격(Basic)에는 켜도 그리지 않는다. 돌진·급강하처럼 기본 분류로 고르는 특수 공격은 AI 역할에 Signature를 함께 지정한다.")]
        public bool useTelegraph;
        public TelegraphShape telegraphShape = TelegraphShape.Circle;
        public float telegraphRadiusScale = 1f;
        public string telegraphFXKey;
        public bool useMotionEventTelegraph;
        public TelegraphAnchorType telegraphAnchorType = TelegraphAnchorType.CasterOffset;
        public bool useTelegraphPositionForHit;
        [Tooltip("장판이 있는 공격의 판정이 열릴 때 장판 위치에 재생할 FX 키. 비우면 재생하지 않는다.")]
        public string telegraphImpactFXKey;

        [Header("Channel · 브레이크 저지")]
        [Tooltip("true면 시전 중 브레이크 게이지를 모두 깎아 이 공격을 끊을 수 있다.")]
        public bool interruptibleByBreak;
        [Tooltip("시전 시작 시 브레이크 게이지를 최대치의 이 비율로 맞춘다. 낮을수록 끊기 쉽다.")]
        [Range(0.05f, 1f)] public float interruptGaugeRatio = 0.5f;
        [Tooltip("시전이 끊겼을 때의 기절 시간(초).")]
        [Min(0f)] public float interruptStunSeconds = 4f;
        [Tooltip("끊기지 않고 시전을 끝냈을 때 회복하는 최대 체력 비율.")]
        [Range(0f, 1f)] public float channelCompleteHealRatio;

        [Header("Danger Ring")]
        public bool useDangerRing;
        public float dangerRingDuration;
        public string dangerRingPrefabKey;

        [Header("Defense")]
        public AttackDefenseType defenseType = AttackDefenseType.Parryable;
        [Tooltip("켜면 패리할 수 없는 등급(정예·보스)이 써도 이 공격은 패리할 수 있다. 방어 대응이 Parryable일 때만 쓰인다.")]
        public bool parryableAtAnyGrade;

        [Header("Aerial")]
        public bool isAerialSkill;
        public bool isDiveAttack;
        public float diveDescentSpeed = 15f;
        [Tooltip("내려찍기 전 공중에 멈춰 힘을 모으는 시간(초). 0이면 진입 즉시 떨어진다. 이 동안 startupGravityScale을 쓴다.")]
        [Min(0f)] public float diveDelay;
        public float aerialSkillWeight = 1f;
        public AerialMovementProfile aerialMovement = new();
        public SelfLaunchProfile selfLaunch = new();

        [Header("AI Conditions")]
        public SkillConditionGroup conditionGroup = new();

        public bool IsUnlockedForLevel(int level) => level >= requiredLevel;

        /// <summary>베기·물기·할퀴기처럼 늘 쓰는 공격인지 여부. 대표기로 지정한 돌진·급강하는 기본 분류여도 특수 공격으로 본다.</summary>
        public bool IsOrdinaryAttack =>
            attackCategory == AbilityAttackCategory.Basic && (aiRoles & AbilityAIRole.Signature) == 0;

        /// <summary>바닥 범위 표시를 그리는 공격인지 여부. 기본 공격은 몸의 준비 동작과 위협 링으로만 알린다.</summary>
        public bool ShowsGroundTelegraph => useTelegraph && !IsOrdinaryAttack;

        public bool CheckCondition(SkillConditionContext context) =>
            conditionGroup == null || conditionGroup.CheckAll(context);
    }

}
