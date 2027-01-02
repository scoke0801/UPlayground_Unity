using System.Collections.Generic;
using UnityEngine;
using UPlayGround.Data.Path;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Ability;
using UPlayGround.Data.Combat;

namespace UPlayGround.Data.Party
{
    /// <summary>동료가 장착 기술을 언제 쓸지 판별하는 용도. 효과와 비용은 원본 기술에서 읽는다.</summary>
    [System.Flags]
    public enum CompanionSkillUse
    {
        Normal = 0, Heal = 1, Ward = 2, OpenGuard = 4, Displace = 8, Gather = 16,
        Area = 32, Punish = 64, Counter = 128, Provoke = 256, Retreat = 512,
        Sustain = 1024, SpendCells = 2048
    }

    /// <summary>장착 기술이 파티에서 할 수 있는 일.</summary>
    [System.Serializable]
    public struct CompanionSkillRule
    {
        public GameplayAbilitySO ability;
        public CompanionSkillUse use;
    }

    /// <summary>협공으로 부른 동료의 무기가 타격과 함께 일으키는 일.</summary>
    public enum CompanionLinkKind { None, Crush, Gather, Heal, Weaken, Ward, Surge }

    /// <summary>협공 공격 하나가 맡는 효과. 같은 무기의 공격은 같은 효과를 가리킨다.</summary>
    [System.Serializable]
    public struct CompanionLinkRule
    {
        public GameplayAbilitySO ability;
        public CompanionLinkKind kind;
    }

    /// <summary>협공 효과의 세기와 화면 표시.</summary>
    [System.Serializable]
    public struct CompanionLinkEffect
    {
        public CompanionLinkKind kind;
        [Tooltip("호출 안내 옆에 붙는 그림")]
        public Sprite icon;
        [Tooltip("명중했을 때 적 위에 뜨는 짧은 말")]
        public string label;
        [Tooltip("자세 무너뜨리기: 브레이크 최대치 비율 / 모으기: 대상과 남길 거리(m) / 회복·보호막: 최대 체력 비율 / 약점: 추가 피해 비율 / 기세: 궁극기 게이지 비율")]
        [Min(0)] public float amount;
        [Tooltip("자세 무너뜨리기: 이미 무너진 적의 노출 연장 시간 / 모으기: 끌려오는 시간 / 약점·보호막: 유지 시간")]
        [Min(0)] public float seconds;
        [Tooltip("모으기가 닿는 반경(m)")]
        [Min(0)] public float radius;
    }

    [System.Serializable]
    public struct ElementalImbueAbilityEntry
    {
        public CombatElement element;
        public GameplayAbilitySO ability;
    }

    /// <summary>
    /// 파티 구성 정보를 정의하는 ScriptableObject.
    /// Resources/Data/PartyConfig.asset 에 배치해 PartyManager가 로드한다.
    /// </summary>
    [CreateAssetMenu(fileName = "PartyConfig", menuName = "UPlayGround/파티/Config")]
    public class PartyConfigSO : ScriptableObject
    {
        [Header("Player Actor")]
        [Tooltip("씬에 PlayerActor가 없을 때 월드 배치 Bake 데이터에서 찾아 스폰할 ActorDatabase actorId.")]
        public string playerActorId = "Player";
        public PlayerExecutionPolicySO executionPolicy;
        public CompanionSettings companions = new();
        [Tooltip("상호작용 버튼이 겹칠 때의 우선순위")]
        public UPlayGround.Core.Input.ContextActionRules contextActions = new();

        [System.Serializable]
        public sealed class CompanionSettings
        {
            [Header("동료의 협공과 구조")]
            public CompanionSkillRule[] skillRules = System.Array.Empty<CompanionSkillRule>();
            [Range(0f, 1f)] public float healBelow;
            [Range(0f, 1f)] public float rescueUrgency;
            [Min(0)] public float rescueMinGain;
            [Min(0)] public float conserveCooldown;
            [Min(0)] public float supportRadius;
            [Min(0)] public float effectSpacing;
            [Min(0)] public float interventionWindow;

            /// <summary>실제로 장착한 기술에 해당하는 전술만 허용한다.</summary>
            public CompanionSkillUse SkillUse(GameplayAbilitySO ability)
            {
                if (ability != null && skillRules != null)
                    foreach (var rule in skillRules)
                        if (rule.ability == ability) return rule.use;
                return CompanionSkillUse.Normal;
            }

            [Header("브레이크 연계")]
            public AbilitySetSO breakLinkSet;
            [Min(0)] public float linkRange;
            [Min(0)] public float linkPauseSeconds;
            [Min(.01f)] public float linkSpeed;
            [Min(.01f)] public float linkReach;
            [Min(.01f)] public float linkDashMinSeconds;
            [Min(.01f)] public float linkShotSpeed;
            public GameObject linkDashFx, linkShotFx, linkLaunchFx, linkImpactFx;
            [Min(1)] public int linkFxCapacity;

            /// <summary>짧은 거리에서도 대시 자세와 이동이 보이도록 진입 시간을 확보한다.</summary>
            public float LinkDashDuration(float distance) => distance <= linkReach ? 0f :
                Mathf.Max(linkDashMinSeconds, (distance - linkReach) / Mathf.Max(.01f, linkSpeed));
            [Min(.01f)] public float linkStrikeDelay;
            [Min(.01f)] public float linkRecovery;
            [Min(0)] public float linkBonus;

            [Header("협공 효과")]
            [Tooltip("퍼펙트 가드·쳐내기·퍼펙트 회피 직후 동료를 부를 수 있는 시간(초). 0이면 쓰지 않는다.")]
            [Min(0)] public float replySeconds;
            [Tooltip("방어 성공 협공을 쓴 뒤 다시 부를 수 있을 때까지의 시간(초)")]
            [Min(0)] public float replyCooldown;
            public CompanionLinkRule[] linkRules = System.Array.Empty<CompanionLinkRule>();
            public CompanionLinkEffect[] linkEffects = System.Array.Empty<CompanionLinkEffect>();

            /// <summary>협공 공격에 연결된 효과를 찾는다. 연결이 없으면 타격만 남는다.</summary>
            public bool TryGetLinkEffect(GameplayAbilitySO ability, out CompanionLinkEffect effect)
            {
                effect = default;
                if (ability == null || linkRules == null || linkEffects == null) return false;
                foreach (var rule in linkRules)
                {
                    if (rule.ability != ability) continue;
                    foreach (var candidate in linkEffects)
                    {
                        if (candidate.kind != rule.kind || candidate.kind == CompanionLinkKind.None) continue;
                        effect = candidate;
                        return true;
                    }
                    return false;
                }
                return false;
            }

            [Header("동료 타격과 피격의 표현")]
            [Tooltip("동료 약공격의 충돌음 크기. 조작 인물의 충돌음이 1이다.")]
            [Range(0, 1)] public float impactVolume;
            [Tooltip("동료 강공격과 기술의 충돌음 크기")]
            [Range(0, 1)] public float heavyImpactVolume;
            [Tooltip("막을 수 없는 공격이나 장판 예고가 있는 동안 동료 소리에 곱하는 크기")]
            [Range(0, 1)] public float warningVolume;
            [Tooltip("동료 전체가 약공격 충돌음을 다시 낼 수 있는 간격(초). 강공격은 약공격을 기다리지 않는다.")]
            [Min(0)] public float impactInterval;
            [Tooltip("동료의 무기별 명중 효과 크기. 조작 인물의 효과가 1이다.")]
            [Range(0, 1)] public float contactScale;
            [Tooltip("동료가 맞았을 때의 충돌음 크기")]
            [Range(0, 1)] public float hurtVolume;
            [Tooltip("동료가 맞은 방향으로 상체가 휘청이는 정도")]
            public CombatReactionPolicySO.HitRecoilRule hurtRecoil = new();
            [Tooltip("강한 공격에 비틀거리는 최대 시간(초). 0이면 비틀거리지 않는다.")]
            [Min(0)] public float staggerSeconds;
            [Tooltip("한 번 비틀거린 뒤 다시 비틀거리지 않는 시간(초)")]
            [Min(0)] public float staggerImmunity;
            [Tooltip("조작 인물이 때린 적을 동료의 타격이 밀지 않는 시간(초)")]
            [Min(0)] public float holdTargetSeconds;

            [Header("연쇄 궁극기")]
            [Min(0.01f)] public float chainWindowSeconds;
            [Range(.001f, 1f)] public float chainTimeScale;
            [Min(0f)] public float chainFreezeRadius;
            [Min(0f)] public float burstRadius;
            [Tooltip("완주 인원 2·3·4명 순서의 마무리 공격력 배율")]
            public Vector3 burstMultipliers;
            [Tooltip("완주 인원 2·3·4명 순서의 연계 궁극기 이름")]
            public string[] finaleNames = new string[3];

            public float BurstMultiplier(int completed) =>
                completed is >= 2 and <= 4 ? Mathf.Max(0f, burstMultipliers[completed - 2]) : 0f;

            [Header("오의 컷인과 마무리 배너 (실시간 초)")]
            [Min(0)] public float cutInDuration = 1.35f;
            [Min(0)] public float linkDuration = 1.5f;
            [Min(0)] public float bandEntry = .3f;
            [Min(0)] public float captionDelay = .12f;
            [Min(0)] public float captionEntry = .5f;
            [Min(0)] public float bannerEntry = .28f;
            [Min(0)] public float bannerDuration = 1.9f;
            [Min(0)] public float bannerFlash = .6f;

            [Header("연쇄 합동 마무리 (실시간 초)")]
            [Tooltip("마지막 시전이 끝난 뒤 첫 일격까지")]
            [Min(0)] public float finaleLead;
            [Tooltip("참여자 일격 사이 간격. 초상도 같은 간격으로 들어온다")]
            [Min(0.01f)] public float finaleStrikeInterval;
            [Tooltip("마지막 일격 뒤 모든 얼굴이 모인 채 폭발까지 기다리는 시간")]
            [Min(0)] public float finaleBlastDelay;
            [Tooltip("폭발 뒤 처음 캐릭터로 복귀하고 조작을 돌려주기까지")]
            [Min(0)] public float finaleRecover;
            [Tooltip("일격 구간의 전투 시간 배율. 폭발 순간 원래 속도로 돌아온다")]
            [Range(.01f, 1f)] public float finaleTimeScale;
            [Tooltip("참여자 일격 효과. 참여자 게이지 색으로 물든다")]
            public GameObject finaleStrikeVfx;
            [Tooltip("마무리 폭발 효과")]
            public GameObject finaleBlastVfx;
            [Min(0)] public float finaleVfxLifetime;
            [Tooltip("대상 깊이에서 화면 세로가 이 길이(m)를 넘으면 마무리 효과를 확대한다. 0이면 보정하지 않는다")]
            [Min(0)] public float finaleReferenceHeight;
            [Tooltip("원거리 일격과 폭발의 최대 확대 배율. 근거리는 원본 크기를 유지한다")]
            [Min(1)] public float finaleStrikeMaxScale;
            [Min(1)] public float finaleBlastMaxScale;

            public float FinaleScale(float viewHeight, bool blast)
            {
                float limit = blast ? finaleBlastMaxScale : finaleStrikeMaxScale;
                return finaleReferenceHeight > 0f && limit > 1f
                    ? Mathf.Clamp(viewHeight / finaleReferenceHeight, 1f, limit)
                    : 1f;
            }

            [Tooltip("일격 효과를 대상 둘레에 흩뜨리는 반경(m)")]
            [Min(0)] public float finaleStrikeSpread;
            [Tooltip("마무리 대상 쪽으로 카메라를 돌리는 실시간 초. 0이면 돌리지 않는다")]
            [Min(0)] public float finaleCameraTurn;
            [Tooltip("합동 마무리 후 첫 캐릭터의 추적 구도로 이어지는 실시간 초. 0이면 즉시 전환")]
            [Min(0)] public float finaleReturnBlend;
            [Tooltip("카메라 방향과 대상 방향의 차이가 이 각도(도) 미만이면 돌리지 않는다")]
            [Range(0, 180)] public float finaleCameraMinAngle;
            [Min(0)] public float targetRetention;
            [Min(0)] public float sheatheDelay;
            public ScriptableObject behaviorTree;
            [Min(0)] public float radius;
            [Min(0)] public float reach;
            [Tooltip("기본 연계가 직접 사격인 동료의 교전 거리(m)")]
            [Min(0)] public float projectileReach;
            [Range(0, 90)] public float approachAngle;
            [Min(0)] public float rest;
            [Min(0)] public float linkDelay;
            [Min(0)] public int comboLength;
            [Tooltip("동료 1·2·3명 순서의 피해 합계. 적 체력 보정보다 빨리 늘어야 합류할수록 전투가 빨라진다.")]
            public Vector3 damageShares;
            [Tooltip("동료 전체의 경직·브레이크 피해 합계. 인원수로 나눈다.")]
            [UnityEngine.Serialization.FormerlySerializedAs("damageShare")]
            [Min(0)] public float breakShare;

            /// <summary>동료 한 명의 피해 배율. 합계를 인원수로 나눈다.</summary>
            public float DamageScale(int allies) => allies <= 0 ? 0f
                : Mathf.Max(0f, damageShares[Mathf.Min(allies, 3) - 1]) / allies;

            /// <summary>동료 한 명의 경직·브레이크 피해 배율.</summary>
            public float BreakScale(int allies) => breakShare / Mathf.Max(1, allies);
            [Min(0)] public float dodgeChance;
            [Min(0)] public float warning;
            [Min(0)] public float areaReactionDelay;
            [Range(0, 1)] public float areaEvadeChance;
            [Tooltip("켜면 구조와 복귀보다 먼저, 끄면 일반 회피 직전에 판단한다.")]
            public bool prioritizeAreaEvade;
            [Min(0)] public float dodgeDistance;
            [Min(0)] public float blend;
            [Tooltip("자율 교전에서 표적 분산을 시작할 몬스터 수")]
            [Min(2)] public int spreadFrom;
            [Min(0)] public float retaliationSeconds;
            [Min(0)] public float retaliationBonus;
            [Min(0)] public float spreadPenalty;
            [Min(0)] public float focusBonus;
            [Min(0)] public float threatScale;
            [Min(0)] public float exchangeRange;
            [Min(0)] public float recoverSeconds;
            [Min(0)] public float holdSeconds;
            [Min(0)] public float rescueSeconds;
            [Min(0)] public float groupSeconds;
            [Min(0)] public float rescueRange;
            [Min(0)] public float crisisSeconds;
            [Min(0)] public float extraDrain;
            [Min(0)] public float reviveFraction;
            [Min(0)] public int medicine;
            [Min(0)] public float enemyHealthPerMember;
            [Min(0)] public float clothDistance;
            [Min(0)] public float stuckSeconds;
            [Min(0.1f)] public float bodyRadius;
            [Min(0)] public float meleeSpacing;
            [Min(0)] public float indoorClearance;

            public float RecoveryRate(int helpers, bool held)
            {
                float seconds = helpers >= 2 ? groupSeconds : helpers == 1 ? rescueSeconds : recoverSeconds;
                float rate = 1f / Mathf.Max(0.01f, seconds);
                if (!held) return rate;
                // 구조가 시작돼도 직접 누르는 동안의 추가 회복량은 유지한다.
                float bonus = 1f / Mathf.Max(0.01f, holdSeconds) - 1f / Mathf.Max(0.01f, recoverSeconds);
                return rate + Mathf.Max(0f, bonus);
            }

            public float CrisisRate(int down) => down <= 0 ? 0 :
                (1 + (down - 1) * extraDrain) / Mathf.Max(0.01f, crisisSeconds);
            [Min(0)] public float spacing;
            [Min(0)] public float runSpeed;
            [Min(0)] public float stopDistance;
            [Min(0)] public float restartMargin;
            [Min(0)] public float locomotionHold;
            [Min(0)] public float motionStartSpeed;
            [Min(0)] public float motionStopSpeed;
            [Min(0)] public float resumeDistance;
            [Min(0)] public float courseDistance;
            [Min(0)] public float followDelay;
            [Header("동행과 주변 관찰")]
            public Vector2 departureRange;
            public Vector2 strideRange;
            public Vector2 pauseRange;
            public Vector2 gazeSeconds;
            [Min(0)] public float pauseConfirmation;
            [Min(0)] public float extraStride;
            [Range(0, 60)] public float coastAngle;
            [Min(0)] public float shoulderRoom;
            [Min(0)] public float curiosityDistance;
            [Min(0)] public float interestRadius;
            [Min(0)] public float gazeSpeed;
            [Range(0, 80)] public float gazeAngle;
            public LayerMask interests;
            [Min(0)] public float brakeDistance;
            [Min(0)] public float walkSpeed;
            [Min(0)] public float acceleration;
            [Min(0)] public float followBlend;

            /// <summary>짧은 발걸음은 무시하되, 교대 등으로 멀어진 경우에는 바로 합류한다.</summary>
            public bool ShouldDepart(float gap, float displacement, float threshold, float elapsed)
            {
                return gap >= exchangeRange || (gap > threshold && displacement > resumeDistance
                    && elapsed >= followDelay);
            }

            /// <summary>감속에 필요한 거리와 남아 있는 걸음을 합쳐 멈출 곳을 정한다.</summary>
            public float CoastDistance(float speed, float commitment)
            {
                float braking = speed * speed / (2 * Mathf.Max(acceleration, 0.01f));
                return braking + extraStride * Mathf.Clamp01(commitment)
                    * Mathf.Clamp01(speed / Mathf.Max(walkSpeed, 0.01f));
            }

            /// <summary>남은 보폭이 짧아질수록 목표 속도를 낮춘다.</summary>
            public float CoastSpeed(float remaining, float entrySpeed)
            {
                float safeSpeed = Mathf.Sqrt(2 * Mathf.Max(0, remaining) * acceleration);
                return Mathf.Min(Mathf.Min(entrySpeed, safeSpeed), ApproachSpeed(remaining + stopDistance));
            }

            public float ApproachSpeed(float distance)
            {
                float remaining = Mathf.Max(0, distance - stopDistance);
                if (remaining <= 0) return 0;
                return Mathf.Lerp(walkSpeed, runSpeed, Mathf.InverseLerp(0, brakeDistance, remaining));
            }
            [Min(0)] public float regroupDistance;
            [Min(0)] public float turnSpeed;
            public LayerMask ground;
        }

        [Header("Battle Order")]
        [Tooltip("조작 캐릭터를 포함한 출전 인원 상한. 신규 합류 시 이 수보다 적게 차있으면 자동 편입된다.")]
        [Min(1)]
        public int maxBattleSize = 4;

        [Header("Swap")]
        [Tooltip("다른 출전 파티원으로 교체한 뒤, 교체되어 나간 캐릭터에게 적용할 개별 스왑 쿨타임.")]
        [Min(0f)]
        public float swapCooldown = 3f;

        [Header("Concerto / Swap Special")]
        [Tooltip("일반 공격이 적중할 때 대기 중인 출전 캐릭터가 얻는 협주 게이지.")]
        [Min(0f)]
        public float concertoChargePerAttackHit = 6f;

        [Tooltip("퍼펙트 가드 성공 시 대기 중인 출전 캐릭터가 얻는 협주 게이지.")]
        [Min(0f)]
        public float concertoChargeOnPerfectGuard = 20f;

        [Tooltip("패리 성공 시 대기 중인 출전 캐릭터가 얻는 협주 게이지.")]
        [Min(0f)]
        public float concertoChargeOnParry = 25f;

        [Tooltip("퍼펙트 회피 성공 시 대기 중인 출전 캐릭터가 얻는 협주 게이지.")]
        [Min(0f)]
        public float concertoChargeOnPerfectDodge = 25f;

        [Header("Swap Evade")]
        [Tooltip("몬스터 공격 타이밍에 맞춘 캐릭터 교체를 회피/카운터로 인정한다.")]
        public bool enableSwapEvade = true;

        [Tooltip("실제 피격 시점 이전에 스왑 회피 성공으로 인정할 시간.")]
        [Min(0f)]
        public float swapEvadeWindowBeforeHit = 0.25f;

        [Tooltip("충돌 활성 직후에도 입력 지연을 보정해 성공으로 인정할 시간.")]
        [Min(0f)]
        public float swapEvadeGraceAfterHitStart = 0.08f;

        [Tooltip("스왑 회피 성공 직후 플레이어 피격을 막는 시간.")]
        [Min(0f)]
        public float swapEvadeIFrameDuration = 0.35f;

        [Tooltip("스왑 회피 카운터 공격 입력을 유지할 시간.")]
        [Min(0f)]
        public float swapEvadeCounterInputWindow = 0.45f;

        [Tooltip("위협 탐색 범위. 0 이하이면 Entry Attack 기본 검출 반경을 사용한다.")]
        [Min(0f)]
        public float swapEvadeThreatSearchRange = 6f;

        [Tooltip("공격 반경에 더해 회피 성공으로 인정할 여유 거리.")]
        [Min(0f)]
        public float swapEvadeThreatRadiusPadding = 0.5f;

        [Tooltip("스왑 회피 위협으로 탐색할 몬스터 레이어.")]
        public LayerMask swapEvadeThreatLayer = ~0;

        [Header("Swap Evade Feedback")]
        [Tooltip("스왑 회피 성공 시 히트스톱을 재생한다.")]
        public bool swapEvadeEnableHitStop = true;

        [Tooltip("스왑 회피 성공 히트스톱 지속 시간.")]
        [Min(0f)]
        public float swapEvadeHitStopDuration = 0.06f;

        [Tooltip("스왑 회피 성공 히트스톱 타임스케일.")]
        [Range(0.01f, 1f)]
        public float swapEvadeHitStopTimeScale = 0.08f;

        [Tooltip("스왑 회피 성공 시 재생할 카메라 쉐이크.")]
        public CameraShakeIdType swapEvadeCameraShakeKey = CameraShakeIdType.LiteHit;

        [Tooltip("스왑 회피 성공 시 재생할 FX 키. 비워두면 FX를 재생하지 않는다.")]
        public string swapEvadeFxKey = string.Empty;

        [Tooltip("스왑 회피 성공 FX 기준 소켓.")]
        public ActorSocketType swapEvadeFxSocket = ActorSocketType.Center;

        [Tooltip("스왑 회피 성공 FX 위치 오프셋.")]
        public Vector3 swapEvadeFxOffset = Vector3.zero;

        [Tooltip("스왑 회피 성공 시 해당 몬스터의 Danger Ring을 즉시 완료 처리한다.")]
        public bool swapEvadeCompleteDangerRing = true;

        [Tooltip("스왑 회피 성공 시 Dodge 바이탈 오브 보상을 지급한다. 밸런스 영향이 커서 기본값은 false.")]
        public bool swapEvadeSpawnDodgeVitalOrb = false;

        [Header("Residual Attack")]
        [Tooltip("공격 중 교체 시 퇴장 캐릭터 모델 복제본이 남은 공격 타임라인을 실행한다.")]
        public bool enableResidualAttackOnSwap = true;

        [Tooltip("잔류 공격 오브젝트 최대 생존 시간. 이벤트 누락/무한 루프 방지용.")]
        [Min(0.1f)]
        public float residualAttackMaxLifetime = 2.4f;

        [Tooltip("잔류 공격이 아주 짧게 끝나도 최소한 화면에 유지할 시간.")]
        [Min(0f)]
        public float residualAttackMinVisibleLifetime = 0.45f;

        [Tooltip("잔류 공격 종료 후 디졸브로 정리되는 지속 시간.")]
        [Min(0f)]
        public float residualAttackFadeOutDuration = 0.55f;

        [Tooltip("잔류 공격 종료 디졸브 경계 색상. lilToon의 Dissolve Color에 적용된다.")]
        public Color residualAttackDissolveColor = Color.white;

        [Tooltip("잔류 공격 종료 디졸브 노이즈 텍스처. 비워두면 원본 머티리얼 설정을 유지한다.")]
        public Texture2D residualAttackDissolveNoiseMask;

        [Tooltip("잔류 공격 종료 디졸브 노이즈 강도. lilToon의 Dissolve Noise Strength에 적용된다.")]
        [Min(0f)]
        public float residualAttackDissolveNoiseStrength = 0.1f;

        [Tooltip("잔류 공격 종료 디졸브 노이즈 스크롤/회전. lilToon의 Dissolve Noise Mask ScrollRotate에 적용된다.")]
        public Vector4 residualAttackDissolveNoiseScrollRotate = Vector4.zero;

        [Tooltip("잔류 공격 히트 시 히트스톱 피드백을 허용한다.")]
        public bool residualAttackAllowHitStop = true;

        [Tooltip("잔류 모델 루트모션 이동 허용. KCC를 사용하지 않으므로 기본값은 false 권장.")]
        public bool residualAttackUseRootMotion = false;

        [Tooltip("잔류 루트모션 이동 허용 시 최대 누적 이동 거리.")]
        [Min(0f)]
        public float residualAttackRootMotionMaxDistance = 2.5f;

        [Tooltip("잔류 루트모션 이동 중 막히는 레이어. 0이면 충돌 보정을 하지 않는다.")]
        public LayerMask residualAttackRootMotionBlocker = 0;

        [Tooltip("동시에 유지할 수 있는 잔류 공격 모델 수.")]
        [Min(1)]
        public int residualAttackMaxCount = 1;

        [Tooltip("같은 캐릭터 타입 잔류 러너가 남아 있으면 그 위치로 복귀한다.")]
        public bool residualAttackReturnToSameCharacterRunner = true;

        [Tooltip("같은 캐릭터 복귀 위치로 인정할 최대 잔류 러너 나이.")]
        [Min(0f)]
        public float residualAttackReturnPositionMaxAge = 2.4f;

        [Tooltip("잔류 공격 히트스톱 최소 재발동 간격.")]
        [Min(0f)]
        public float residualAttackFeedbackMinInterval = 0.08f;

        [Tooltip("잔류 공격 히트스톱 지속 시간.")]
        [Min(0f)]
        public float residualAttackHitStopDuration = 0.04f;

        [Tooltip("잔류 공격 히트스톱 타임스케일.")]
        [Range(0.01f, 1f)]
        public float residualAttackHitStopTimeScale = 0.2f;

        [Tooltip("잔류 공격 데미지 플로터에 퇴장 캐릭터 타입을 함께 표시한다.")]
        public bool residualAttackShowCharacterOnDamageFloater = false;

        [Tooltip("교체 후 다시 돌아왔을 때 캐릭터별 일반 콤보 진행도를 복원한다.")]
        public bool preserveComboStatePerCharacter = true;

        [Tooltip("저장된 콤보 진행도를 이어갈 수 있는 최대 시간. 0 이하면 시간 제한 없이 저장값을 사용한다.")]
        [Min(0f)]
        public float comboStateMaxCarryTime = 1.8f;

        [Header("Growth")]
        [Tooltip("캐릭터별 레벨 성장 데이터. 누락된 캐릭터는 기본 스탯 기준으로 전투력을 계산한다.")]
        public List<PartyMemberGrowthSO> growthData = new();

        [Tooltip("캐릭터별 고정 스킬 트리. 런/새 게임 시드와 무관한 영구 성장 데이터입니다.")]
        public List<CharacterSkillTreeSO> characterSkillTrees = new();

        [Tooltip("레벨에 따른 스킬 포인트 누적 지급 규칙. 저장 복원 시 이 누적 함수로 소급 정산합니다.")]
        public SkillPointRule skillPointRule = new();

        [Tooltip("몬스터 보상 경험치 중 출전 캐릭터가 획득하는 비율입니다.")]
        [Range(0f, 1f)] public float battleMemberExpRate = 1f;

        [Tooltip("몬스터 보상 경험치 중 벤치 캐릭터가 획득하는 비율입니다. 따라잡기 규칙과 중복 적용하지 않습니다.")]
        [Range(0f, 1f)] public float reserveMemberExpRate = 0.5f;

        [Tooltip("0이면 새로 합류한 캐릭터가 성장 데이터의 시작 레벨로 들어온다. 양수면 합류 시 로스터 최고 레벨에서 이 값을 뺀 레벨로 들어온다(시작 레벨보다 낮추지 않음). 이미 레벨이 있는 캐릭터와 저장 복원에는 적용하지 않는다.")]
        [Min(0)] public int joinLevelBelowTop = 0;

        [Header("Elemental Imbue Ability")]
        [Tooltip("플레이어 캐릭터의 전투 속성별 공통 속성 부여 어빌리티.")]
        public List<ElementalImbueAbilityEntry> elementalImbueAbilities = new();

        public GameplayAbilitySO GetElementalImbueAbility(CombatElement element)
        {
            for (int i = 0; i < elementalImbueAbilities.Count; i++)
            {
                ElementalImbueAbilityEntry entry = elementalImbueAbilities[i];
                if (entry.element == element)
                    return entry.ability;
            }

            return null;
        }

        [Header("Passive Ability")]
        [Tooltip("캐릭터별 패시브 목록과 CharacterSelect 대표 패시브의 단일 데이터베이스.")]
        public CharacterPassiveDatabaseSO characterPassiveDatabase;

        [Header("Entry Attack Defaults")]
        [Tooltip("PlayerCharacterDefinitionSO.entryAttackRange가 0 이하일 때 사용할 기본 검출 반경.")]
        [Min(0f)]
        public float defaultEntryAttackRange = 6f;

        [Tooltip("등장 공격의 적 검출 레이어. 락온/공격 레이어와 동일 권장.")]
        public LayerMask entryAttackTargetLayer = ~0;

        [Tooltip("LOS 검사 시 시야를 가로막는 레이어 (지형 등). requireLineOfSight=true 인 캐릭터에만 사용.")]
        public LayerMask entryAttackLineOfSightBlocker = 0;
        
        [Header("파티원 이미지")]
        public PartyMemberDataSO partyMemberData;
    }
}
