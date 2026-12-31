using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.Data
{
    /// <summary>
    /// 런타임에 결정되는 공격 정보.
    /// </summary>
    public class AttackData
    {
        public MotionSetAsset motionAsset;
        public string MotionId => motionAsset != null ? motionAsset.name : "-";

        // 밸런스 텔레메트리용 실행 출처 스냅샷. 런타임 Ability가 종료된 뒤에도
        // HitRequest/CombatResult가 원래 데이터 행을 식별할 수 있게 문자열만 보존한다.
        public string abilityId;
        // 같은 시전에서 파생된 접촉과 투사체는 최초 생성 시각을 공유한다.
        public int castFrame = Time.frameCount;
        internal bool canHoldLight, heldLight, fullLight;
        public bool routeFinish, preciseInput, swapAttack, jumpFinish;
        public string abilityVariantId;
        public string motionKey;

        /// <summary>
        /// 무기 서브 Animator가 자기 전용 MotionSet에서 같은 모션을 다시 찾을 때 쓰는 타입 있는 Motion Key.
        /// 캐릭터 본체 에셋(<see cref="motionAsset"/>)은 무기 Animator에서 해석되지 않으므로,
        /// 재생 호출에는 에셋이 아니라 이 키를 함께 넘겨야 무기 모션이 같이 재생된다.
        /// </summary>
        public MotionKey ResolvedMotionKey => new MotionKey(motionKey);

        public float damage;
        public UPlayGround.Data.ReactiveEnvironment.EnvironmentHitPayload environment;
        // 공격 생성 시 확정하며 명중·복제·페이즈 변경 시 공격자를 재조회하지 않는다.
        public float imbuedEnvironmentHeat;
        public ulong imbuedHeatSourceId;
        public float poiseDamage = 30f;
        public float breakDamage = 10f;
        public int bladeEnergyOnHit;

        // 영속 배율: 멀티히트 페이즈 갱신(SetHitPhaseIndex)마다 phase 값에 곱해진다.
        // 연계 라우트 퍼펙트 타이밍 강화처럼 공유 SO(hitPhases)를 변형하지 않고 런타임 한정으로 데미지를 증폭할 때 쓴다.
        public float damageMultiplier = 1f;
        public float poiseMultiplier = 1f;
        public float breakDamageMultiplier = 1f;

        public float reactionDuration = 0f;
        public bool forceReaction = false;
        public bool forceBreakExpose = false;
        public PlayerInterruptAction interruptActions = PlayerInterruptAction.None;
        public float moveCancelDelayAfterLastHit = 0f;
        public AttackKind attackKind = AttackKind.NormalAttack;

        public AttackReactionType reactionType = AttackReactionType.Hit;

        public GameActor attacker;

        public Vector3 hitPoint;
        public GameObject hitTarget;
        public float criticalMultiplier;
        public bool isCounterAttack;

        // 카운터급 타격 피드백(히트스톱/카메라)만 원할 때 사용. isCounterAttack과 달리
        // MonsterActor의 리액션 정책 우회(정책 게이트 없는 shove 단락)를 유발하지 않는다.
        public bool useCounterHitFeedback;
        public Vector3 attackDirection;
        public string hitParticleName = "LiteHit";

        // 방어 대응 분류 — 퍼펙트 가드 카운터 성립 여부 판단에 사용. 기본 Parryable로 기존 동작 유지.
        public AttackDefenseType defenseType = AttackDefenseType.Parryable;

        // 투사체/AOE로 전달되는 공격 여부. defenseType과는 직교하는 전달 방식 플래그다.
        // true면 패리/카운터가 성립하지 않는다. BaseProjectile.Initialize에서 설정한다.
        public bool isProjectile = false;
        public WeaponImpact weaponHit;
        public int spentBladeEnergy;
        public bool isReflectableProjectile = false;
        public UPlayGround.Combat.ProjectileContact projectileContact;
        public UPlayGround.Combat.ProjectileDamageSource projectileDamageSource;

        public float pullForce = 10f;
        public float airborneForce = 8f;
        public float knockbackForce = 10f;
        public float knockbackDrag = 20f;
        public float airborneSlamSpeed;

        public float grabDuration = 1.5f;

        public bool isDiveAttack;
        public float diveDescentSpeed = 15f;
        public float diveDelay;
        public AerialMovementProfile aerialMovement;
        public SelfLaunchProfile selfLaunch;

        public GameplayTag victimForcedMotionSlot;
        public bool guaranteedReaction = false;

        public int hitPhaseIndex = 0;
        public Combat.PlayerImpactRole impactRole;
        public Combat.ContactFeedbackSO contactFeedback;
        public int spentCells;

        public AttackReactionData reactionData;
        public AttackReactionProfile reactionProfile;
        public UPlayGround.Combat.MotionImpactResult motionImpact;
        private readonly AttackReactionData _motionReaction = new();

        public bool HasMotionImpact => !isProjectile && motionImpact.HasValue;
        public bool HasExplicitHitStop => reactionData?.hasExplicitHitStop == true
            || (reactionProfile?.useManualOverride == true && reactionProfile.manualOverride?.overrideHitStop == true);
        public float ResolvedDamage => damage * (HasMotionImpact ? motionImpact.DamageMultiplier : 1f);
        public Vector3 ResolvedAttackDirection => HasMotionImpact && motionImpact.HasDirection
            ? motionImpact.WorldDirection : attackDirection;

        /// <summary>공유 반응 데이터를 수정하지 않고 베이크된 히트스톱을 합성하며 수동 지정은 우선한다.</summary>
        public AttackReactionData ResolveReactionData()
        {
            if (!HasMotionImpact || HasExplicitHitStop) return reactionData;
            _motionReaction.impactTime = reactionData?.impactTime ?? 0f;
            _motionReaction.hitStopDuration = motionImpact.HitStopDuration;
            _motionReaction.hitStopScale = motionImpact.HitStopScale;
            _motionReaction.hasExplicitHitStop = true;
            _motionReaction.cameraShakeAmplitude = reactionData?.cameraShakeAmplitude ?? 0f;
            _motionReaction.cameraShakeDuration = reactionData?.cameraShakeDuration ?? 0f;
            _motionReaction.fovKickAmount = reactionData?.fovKickAmount ?? 0f;
            _motionReaction.fovKickDuration = reactionData?.fovKickDuration ?? 0f;
            _motionReaction.trailIntensity = reactionData?.trailIntensity ?? 0f;
            _motionReaction.fakeImpactSlowScale = reactionData?.fakeImpactSlowScale ?? 1f;
            _motionReaction.fakeImpactDuration = reactionData?.fakeImpactDuration ?? 0f;
            return _motionReaction;
        }
    }
}
