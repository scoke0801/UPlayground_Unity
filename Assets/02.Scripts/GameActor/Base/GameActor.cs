using System;
using AYellowpaper.SerializedCollections;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Event;
using UPlayGround.Animation;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Gameplay.Tag;
using UPlayGround.Gameplay.Ability;
using UPlayGround.Gameplay.Effect;

namespace UPlayGround
{
    /// <summary>월드에 존재하는 모든 액터의 공통 베이스.</summary>
    /// <remarks>
    /// SelectionBase는 Scene 뷰에서 메시·콜라이더 등 자식을 클릭해도 액터 루트가 선택되게 한다.
    /// 자식을 직접 잡으려면 Ctrl(또는 Cmd) + 클릭을 사용한다.
    /// </remarks>
    [SelectionBase]
    public abstract class GameActor : MonoBehaviour, IWorldActor, ICombatAffiliationView, IHealthRatioProvider,
        IMotionEventTargetProvider, IMotionEventExecutionScope
    {
        private const string PlayerDefaultTargetLayerName = "Enemy";
        private const string MonsterDefaultTargetLayerName = "Player";

        [HideInInspector, SerializeField] protected ActorType _actorType = ActorType.None;
        [HideInInspector, SerializeField] protected CharacterActorType _characterActorType = CharacterActorType.None;

        [Header("Actor Definition")]
        [SerializeField] private ActorDefinitionSO _definition;

        [Header("Actor Identity")]
        [HideInInspector, SerializeField] private string _actorId = "";

        [SerializeField] protected SerializedDictionary<ActorSocketType, Transform> _socketDict;

        protected ActorMovementController MovementController;
        protected ActorAnimator _animator;
        
        protected ActorColorChanger _colorChanger;
        protected DissolveController _dissolveController;
        protected ActorCameraProximityDither _cameraProximityDither;

        private float _localTimeScale = 1.0f;
        private readonly System.Collections.Generic.Dictionary<ulong, ElementOverride>
            _elementOverrides = new();
        private CombatElement _currentElement;
        private CombatElement? _runtimeBaseElement;

        private readonly struct ElementOverride
        {
            public readonly CombatElement Element;
            public readonly int Priority;
            public readonly float EnvironmentHeat;

            public ElementOverride(CombatElement element, int priority, float environmentHeat)
            {
                Element = element;
                Priority = priority;
                EnvironmentHeat = environmentHeat;
            }
        }

        /// <summary>런타임 태그 컨테이너. 상태 진입/이탈 시 태그를 추가/제거한다.</summary>
        public GameplayTagContainer Tags { get; private set; }

        /// <summary>액터별 Ability 활성화/쿨다운 런타임.</summary>
        public ActorAbilitySystem Abilities { get; private set; }

        /// <summary>액터별 지속 Effect 런타임.</summary>
        public GameplayEffectController Effects { get; private set; }

        /// <summary>GAS 기반 Ability/Effect/Tag/Attribute 단일 집합 루트.</summary>
        public AbilitySystemComponent AbilitySystem { get; private set; }

        /// <summary>Definition 기본값과 활성 GameplayEffect를 합성한 현재 전투 속성.</summary>
        public CombatElement CurrentElement => _currentElement;
        /// <summary>우선순위로 선택된 실제 부여 출처의 열량. 기본 속성에는 열 보너스가 없다.</summary>
        public float ImbuedEnvironmentHeat { get; private set; }
        public ulong ElementOverrideSourceId { get; private set; }
        public bool HasElementOverride => _elementOverrides.Count > 0;

        /// <summary>유리한 속성 공격에 적용되는 Definition 기반 피해 배율.</summary>
        public float ElementalAdvantageMultiplier =>
            _definition != null
                ? Mathf.Max(1f, _definition.elementalAdvantageMultiplier)
                : CombatElementRules.DefaultAdvantageMultiplier;

        public event Action<CombatElement> ElementChanged;
        public event Action ElementOverrideChanged;

        GameObject IMotionEventTargetProvider.MotionEventTarget => gameObject;
        bool IMotionEventExecutionScope.IsEnemyMotionEventTarget =>
            (_actorType & ActorType.Monster) != 0;

        /// <summary>
        /// 액터 개별 타임 스케일 (기본 1.0)
        /// </summary>
        public float LocalTimeScale
        {
            get => _localTimeScale;
            set
            {
                _localTimeScale = float.IsNaN(value) || float.IsInfinity(value)
                    ? 1f
                    : Mathf.Max(0.001f, value);
                if (_animator != null)
                {
                    _animator.Speed = _localTimeScale;
                }
            }
        }

        /// <summary>
        /// 로컬 타임 스케일이 적용된 DeltaTime
        /// </summary>
        public float DeltaTime => Time.deltaTime * _localTimeScale;

        /// <summary>LocalTimeScale이 누적 반영된 액터 고유 시각.</summary>
        public float ActorTime { get; private set; }
        internal WeaponTechniqueState Techniques { get; private set; }

        internal void BindTechniques(PlayerGuardRulesSO rules, PlayerActor leader)
        {
            var next = rules != null && leader != null ? leader.GetTechniques(CharacterType) : null;
            if (Techniques != null && Techniques != next && Techniques.Owner == this) Techniques.Detach();
            if (next?.Owner != null && next.Owner != this)
            {
                // 들어오는 동료는 같은 프레임 말까지 남아 있어도 더 이상 효과를 진행하지 않는다.
                next.Owner.Techniques = null;
                next.Detach();
            }
            Techniques = next;
            next?.Attach(this, rules);
        }

        public virtual ActorAnimator Animator => _animator;
        public BaseMoveAnimType MoveAnimType { get; set; } = BaseMoveAnimType.Run;

        public ActorType ActorType => _actorType;
        public CharacterActorType CharacterType => _characterActorType;
        public int CombatantRuntimeId => GetInstanceID();
        public string CombatFactionId =>
            _definition != null
            && _definition.combatFaction != null
            && !string.IsNullOrWhiteSpace(_definition.combatFaction.FactionId)
                ? _definition.combatFaction.FactionId
                : CombatFactionRules.ResolveDefaultFactionId(_actorType);
        public CombatCreditOwner CombatCreditOwner =>
            _definition != null && _definition.combatFaction != null
                ? _definition.combatFaction.DefaultCreditOwner
                : CombatFactionRules.ResolveDefaultCreditOwner(_actorType);
        public bool IsCombatAvailable =>
            _combatExclusionHolds == 0
            && this is IDamageable damageable
            && damageable.IsAlive();

        // 연출 전용으로 세워둔 액터를 전투 판정에서 빼는 홀드. 중첩을 허용해 리스로 관리한다.
        private int _combatExclusionHolds;

        /// <summary>연출 전용으로 전투에서 배제된 상태인지. 전투 컴포넌트 정규화를 건너뛰는 판단에 쓴다.</summary>
        public bool IsCombatExcluded => _combatExclusionHolds > 0;

        /// <summary>
        /// 이 액터를 전투 대상 판정에서 제외한다(락온·적 어그로·HP 바·피해 대상).
        /// 대화 연출용 임시 액터처럼 "보이지만 싸우지 않는" 존재를 만들 때 쓰고, Dispose하면 복귀한다.
        /// </summary>
        public IDisposable ExcludeFromCombat()
        {
            _combatExclusionHolds++;
            return new ActorRuntimeLease(() =>
                _combatExclusionHolds = Mathf.Max(0, _combatExclusionHolds - 1));
        }

        MonsterActorGrade IWorldActor.Grade =>
            this is MonsterActor monster ? monster.Grade : MonsterActorGrade.Normal;
        Transform IWorldActor.Transform => transform;
        bool IWorldActor.IsAlive => this is IDamageable damageable && damageable.IsAlive();
        float IHealthRatioProvider.HealthRatio =>
            this is IDamageable damageable ? damageable.GetHealthPercent() : 0f;

        void IWorldActor.LockOn()
        {
            if (this is IDamageable damageable)
                damageable.LockOn();
        }

        void IWorldActor.UnLockOn()
        {
            if (this is IDamageable damageable)
                damageable.UnLockOn();
        }

        /// <summary>런타임 고유 ID. 스폰 시 ActorDefinitionSO에서 주입되거나 Inspector에서 직접 설정.</summary>
        public string ActorId => _actorId;

        /// <summary>이 액터를 정의하는 ScriptableObject. 런타임 스폰 시 주입됨.</summary>
        public ActorDefinitionSO Definition => _definition;

        /// <summary>전투 액션 실행 런타임. CombatActionRunner.Awake에서 자신을 등록한다(같은 GameObject).</summary>
        public CombatActionRunner ActionRunner { get; private set; }

        /// <summary>CombatActionRunner가 init 시 호출해 placement 의존 없이 참조를 캐시한다.</summary>
        public void RegisterActionRunner(CombatActionRunner runner) => ActionRunner = runner;

        /// <summary>
        /// 플래그 조합 체크. 예: actor.HasActorType(ActorType.Talkable)
        /// </summary>
        public bool HasActorType(ActorType flag) => (_actorType & flag) != 0;

        public LayerMask GetAttackTargetLayerMask()
        {
            int combatantLayers = LayerMask.GetMask(
                PlayerDefaultTargetLayerName,
                MonsterDefaultTargetLayerName);

            if (_definition != null && _definition.targetLayerMask.value != 0)
                return _definition.targetLayerMask.value | combatantLayers;

            // 파티에서 생성한 동료는 별도 액터 정의가 없어도 투사체가 적을 감지해야 한다.
            if (HasActorType(ActorType.Companion))
                return LayerMask.GetMask(PlayerDefaultTargetLayerName);

            if (HasActorType(ActorType.Player) || HasActorType(ActorType.Monster))
                return combatantLayers;

            return 0;
        }

        /// <summary>
        /// ActorDefinitionSO를 주입한다. ActorSpawnManager가 스폰 직후 호출.
        /// 서브클래스에서 오버라이드해 스탯 등 추가 적용 가능.
        /// </summary>
        public virtual void SetDefinition(ActorDefinitionSO definition)
        {
            _definition = definition;
            ApplyBaseDefinition();
            RefreshCurrentElement();
        }

        public ActorMovementController ActorController => MovementController;

        /// <summary>피격 연출 컴포넌트를 자동 부착해야 하는 액터인지 여부.</summary>
        protected virtual bool RequiresCombatVisuals => true;

        /// <summary>플레이 카메라 기준으로 재질을 바꾸는 근접 페이드 사용 여부.</summary>
        protected virtual bool UsesCameraProximityDither => true;

        /// <summary>연출처럼 카메라가 몸에 붙어도 액터를 온전히 보여야 하는 동안 참.</summary>
        internal virtual bool IsCameraProximityDitherSuppressed => false;

        protected virtual void Awake()
        {
            AbilitySystem = gameObject.GetOrAddComponent<AbilitySystemComponent>();
            AbilitySystem.EnsureInitialized();
            Tags = AbilitySystem.ProjectTags;
            Effects = AbilitySystem.ProjectEffects;
            Abilities = AbilitySystem.ProjectAbilities;
            ApplyBaseDefinition();
            MovementController = GetComponent<ActorMovementController>();
            _animator = GetComponentInChildren<ActorAnimator>();
            if (_animator != null)
                _animator.Init(this);
            
            if (RequiresCombatVisuals)
            {
                _colorChanger = gameObject.GetOrAddComponent<ActorColorChanger>();
                _dissolveController = gameObject.GetOrAddComponent<DissolveController>();
                if (UsesCameraProximityDither)
                    _cameraProximityDither = gameObject.GetOrAddComponent<ActorCameraProximityDither>();
            }
            RefreshCurrentElement();
            
            // 매니저에 등록
            ActorSvc.Objects?.RegisterActor(this);
        }

        private void ApplyBaseDefinition()
        {
            if (_definition == null) return;

            if (!string.IsNullOrEmpty(_definition.actorId))
                _actorId = _definition.actorId;

            _actorType = _definition.actorType;
            _characterActorType = _definition.characterType;
        }

        protected virtual void Update()
        {
            ActorTime += DeltaTime;
            Techniques?.Tick();
        }

        public void AddElementOverride(
            ulong sourceId,
            CombatElement element,
            int priority = 0,
            float environmentHeat = 0f)
        {
            if (sourceId == 0 || element == CombatElement.None)
                return;

            _elementOverrides[sourceId] = new ElementOverride(element, priority,
                float.IsFinite(environmentHeat) ? Mathf.Max(0f, environmentHeat) : 0f);
            RefreshCurrentElement();
            ElementOverrideChanged?.Invoke();
        }

        public void RemoveElementOverride(ulong sourceId)
        {
            if (sourceId == 0 || !_elementOverrides.Remove(sourceId))
                return;
            RefreshCurrentElement();
            ElementOverrideChanged?.Invoke();
        }

        public void ResolveDefinitionElement(int newGameSeed)
        {
            _runtimeBaseElement = _definition != null
                ? _definition.ResolveCombatElement(newGameSeed)
                : CombatElement.None;
            RefreshCurrentElement();
        }

        protected void SetCharacterBaseElement(CombatElement element)
        {
            _runtimeBaseElement = element;
            RefreshCurrentElement();
        }

        private void RefreshCurrentElement()
        {
            CombatElement resolved = _runtimeBaseElement
                ?? (_definition != null
                    ? _definition.combatElement
                    : CombatElement.None);
            int bestPriority = int.MinValue;
            ulong bestSourceId = 0;

            foreach (var pair in _elementOverrides)
            {
                ElementOverride candidate = pair.Value;
                if (candidate.Priority < bestPriority
                    || candidate.Priority == bestPriority
                    && pair.Key <= bestSourceId)
                {
                    continue;
                }

                resolved = candidate.Element;
                bestPriority = candidate.Priority;
                bestSourceId = pair.Key;
            }

            ElementOverrideSourceId = bestSourceId;
            ImbuedEnvironmentHeat = resolved == CombatElement.Fire && bestSourceId != 0
                ? _elementOverrides[bestSourceId].EnvironmentHeat : 0f;
            if (_currentElement == resolved)
                return;
            _currentElement = resolved;
            ElementChanged?.Invoke(resolved);
        }

        
        protected virtual void OnDestroy()
        {
            // 매니저에서 제거
            if (Services.TryGet<IActorObjectService>(out var objects))
                objects.UnregisterActor(this);
        }
        
        protected virtual void Start()
        {
            // SpawnActor를 거치지 않고 생성된 Actor(스킬 소환 등)를 추적 목록에 등록.
            // AfterInit 스캔 또는 SpawnActor에서 이미 등록된 경우 무시된다.
            if (!string.IsNullOrEmpty(_actorId))
                ActorSvc.SpawnTracking?.RegisterActor(this);
        }

        /// <summary>
        /// Grab 공격으로 피격자를 잡고 있는 동안, 공격자가 모션 해제를 알릴 때 발화.
        /// 피격자의 GrabbedState가 구독하여 즉시 탈출한다.
        /// </summary>
        public event Action OnForcedMotionReleased;

        /// <summary>
        /// 공격자가 모션 종료 시점에 호출. MotionEvent 또는 AttackState.OnExit에서 호출한다.
        /// </summary>
        public void FireForcedMotionReleased()
        {
            OnForcedMotionReleased?.Invoke();
            OnForcedMotionReleased = null;
        }

        // ── 연출 배치·등장/소멸 ───────────────────────────────────────

        /// <summary>KCC 위치 권위를 유지하며 연출용 포즈로 액터를 배치한다.</summary>
        public void PlaceAtPose(Vector3 position, Quaternion rotation)
        {
            if (MovementController?.Motor != null)
            {
                MovementController.Motor.SetPositionAndRotation(position, rotation);
                return;
            }

            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>수평면에서 대상을 바라보게 회전시킨다. 대상이 겹쳐 있으면 현재 방향을 유지한다.</summary>
        public void FaceTargetHorizontally(Vector3 targetPosition)
        {
            Vector3 lookDirection = targetPosition - transform.position;
            lookDirection.y = 0f;
            if (lookDirection.sqrMagnitude < 0.0001f)
                return;

            PlaceAtPose(
                transform.position,
                Quaternion.LookRotation(lookDirection.normalized, Vector3.up));
        }

        /// <summary>등장 디졸브. 디졸브를 쓰지 않는 액터에서는 조용히 무시된다.</summary>
        public void PlayReveal(float duration)
        {
            if (duration <= 0f)
                return;

            _dissolveController?.StartReveal(duration);
        }

        /// <summary>
        /// 소멸 디졸브 후 파괴. 디졸브 도중 이동으로 밀리지 않게 KCC 권위를 먼저 끊는다.
        /// 디졸브 컨트롤러가 없으면 즉시 파괴한다 — 호출부가 "사라짐"을 보장받아야 한다.
        /// </summary>
        public void PlayDissolveAndDestroy(float duration, bool preferSurfaceDissolve = false)
        {
            if (MovementController?.Motor != null)
                MovementController.Motor.enabled = false;

            if (_dissolveController == null || duration <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (!preferSurfaceDissolve || !_dissolveController.TryStartSurfaceDeathDissolve(duration))
                _dissolveController.StartDissolve(duration);
        }

        public bool HasSocket(ActorSocketType socketType)
        {
            return _socketDict.ContainsKey(socketType);
        }
        
        public Transform GetSocket(ActorSocketType socketType)
        {
            if (_socketDict.TryGetValue(socketType, out var result))
            {
                return result;
            }

            return null;
        }

        public bool TryGetSocket(ActorSocketType socketType, out Transform socket)
        {
            if (_socketDict.TryGetValue(socketType, out socket))
            {
                return true;
            }
            
            return false;
        }
    }
}
