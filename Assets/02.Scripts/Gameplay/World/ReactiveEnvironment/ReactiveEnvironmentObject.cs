using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Core.ReactiveEnvironment;
using UPlayGround.Data.ReactiveEnvironment;
using UPlayGround.Gameplay.World.LivingWorld;
using UPlayGround.Manager;
using UPlayGround.Data.Save;

namespace UPlayGround.Gameplay.World.ReactiveEnvironment
{
    /// <summary>기존 피격 경계를 환경 상태 작성자에 연결하고 저장된 표현만 적용한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SceneEntityId))]
    public sealed class ReactiveEnvironmentObject : MonoBehaviour, IDamageable, IEnvironmentReactionTarget, IReactiveGatheringTarget, IEnvironmentColliderFilter, IEnvironmentRainBatchTarget, IEnvironmentHitRedirect
    {
        [SerializeField] private ReactiveEnvironmentDefinitionSO _definition;
        [SerializeField] private EnvironmentController _weather;
        [SerializeField] private GameObject _intact;
        [SerializeField] private GameObject _remnant;
        [SerializeField] private Transform[] _rainSamples;
        [SerializeField] private Transform[] _heatSamples;
        [SerializeField] private Renderer[] _surfaces;
        [SerializeField] private GameObject _flame;
        [SerializeField] private EnvironmentSurfaceBinding[] _surfaceBindings;
        [SerializeField] private Renderer[] _excludedSurfaces;
        [SerializeField] private Collider[] _hitColliders;
        [SerializeField] private bool _ownsGathering;
        [SerializeField] private Transform[] _burnAnchors;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Transform _impactAnchor;
        [SerializeField] private Transform _landingAnchor;
        private EnvironmentCombustionPresentation[] _combustionEffects;
        private Quaternion _visualRotation;
        private Vector3 _hitAxis;
        private float _hitRemaining, _hitCooldown;
        private bool _wasFalling;
        private bool _hasPendingCombustion;
        public bool HasPendingFixedTick => _hasPendingCombustion || _hitRemaining > 0 || _hitCooldown > 0
            || _wasFalling || _appliedDestruction != null && (_appliedDestruction.isFalling
                || _appliedDestruction.completion != null
                    && _appliedDestruction.completion.phase >= EnvironmentCompletionPhase.Falling
                    && _appliedDestruction.completion.phase < EnvironmentCompletionPhase.Cleared);
        private Collider[] _remnantColliders;
        private bool[] _remnantColliderEnabled;
        [System.NonSerialized] private Collider[] _collapseColliders;
        private bool[] _collapseColliderEnabled;
        private Quaternion _collapseRotation;
        private EnvironmentCompletionPhase _appliedPhase;
        /// <summary>움직이는 수관 대신 고정 절단점을 보상의 기준으로 사용한다.</summary>
        public Vector3 RewardPosition => _destruction != null ? _destruction.RewardPosition : transform.position;
        private bool _hasImpactPoint;
        private Vector3 _impactPoint;
        public bool IsAvailable => this != null;
        public int RainSampleCapacity => _rainSamples != null ? _rainSamples.Length : 0;
        public string PersistenceSignature { get; private set; }
        IDamageable IEnvironmentHitRedirect.HitTarget => _promotedTree ?? (IDamageable)this;
        private IDamageable _promotedTree;
        public Transform OcclusionRoot => transform;
        /// <summary>명시한 피격 Collider만 전투 검출기에 허용한다.</summary>
        public bool CanReceiveCollider(Collider collider)
        {
            if (_appliedDestruction?.completion?.phase >= EnvironmentCompletionPhase.Settled) return false;
            if (_hitColliders == null) return false;
            foreach (var candidate in _hitColliders) if (candidate == collider) return true;
            return false;
        }
        public bool OwnsGathering => _ownsGathering;
        public bool CanGather => _isBound && !State.isBroken;
        public float GatheringHealth => State.durability;
        public float GatheringMaximumHealth => _definition != null ? _definition.reaction.maxDurability : 0;
        /// <summary>채집도 환경 내구도·원인별 보상 원장 한 경로로 전달한다.</summary>
        public bool TryGather(float damage)
        {
            float before = State.durability;
            bool accepted = CanGather && _world.ApplyEnvironmentCombatHit(this, damage);
            if (accepted && State.durability < before)
                PresentImpact(_impactAnchor != null ? _impactAnchor.position : ReactionPosition, transform.forward, -transform.forward);
            return accepted;
        }
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock _surfaceProperties;
        private Color[][] _surfaceColors;
        private WorldStateManager _world;
        internal void AttachWorldState(WorldStateManager owner) => _world = owner;

        [System.NonSerialized] private EnvironmentRainBatch _rainPositionOwner;
        [System.NonSerialized] private EnvironmentRainPositions.Registration _rainPositions;
        internal void AttachRainPositions(EnvironmentRainBatch batch)
        {
            if (ReferenceEquals(_rainPositionOwner, batch) && _rainPositions != null && _rainPositions.live) return;
            if (!ReferenceEquals(_rainPositionOwner, null)) DetachRainPositions(_rainPositionOwner);
            _rainPositionOwner = batch;
            _rainPositions = batch.RegisterPositions(_rainSamples);
        }
        internal void DetachRainPositions(EnvironmentRainBatch batch)
        {
            if (!ReferenceEquals(_rainPositionOwner, batch)) return;
            batch.ReleasePositions(_rainPositions); _rainPositions = null; _rainPositionOwner = null;
        }

        private void RequestFixedTickIfNeeded()
        {
            if (HasPendingFixedTick && _world != null) _world.RequestEnvironmentFixedTick();
        }
        private GatheringActor _gathering;
        public System.Collections.Generic.List<UPlayGround.Data.Item.ItemDropList> GatheringDrops => _gathering != null ? _gathering.GetData()?.dropItems : null;
        private SceneEntityId _identity;
        private Transform _rainReceiver;
        private EnvironmentRainBatch.Sample[] _batchRainSamples;
        private GameObject[] _rainSampleObjects;
        private int _batchRainSampleCount;
        private float _batchRain;
        private uint _rainEpoch;
        private bool _hasStarted;
        private bool _hasActorOwner;
        private bool _isBound;
        private ReactiveEnvironmentSurface _reactiveSurface;
        private ReactiveEnvironmentDestruction _destruction;
        private MeshFilter _fragmentFilter;
        private EnvironmentFragmentBurst _burst;
        private Coroutine _burstRoutine;
        private float _fragmentHeight;
        private bool _hasAppliedSnapshot;
        private EnvironmentDestructionSaveState _appliedDestruction;
        public ReactiveEnvironmentDefinitionSO Definition => _definition;
        public string StableId => _identity != null ? _identity.Guid : null;
        public EnvironmentReactionState State { get; private set; }
        public Vector3 ReactionPosition
        {
            get
            {
                Transform[] samples = _heatSamples != null && _heatSamples.Length > 0 ? _heatSamples : _rainSamples;
                if (samples != null)
                    foreach (Transform sample in samples)
                        if (sample != null && sample.gameObject.activeInHierarchy) return sample.position;
                return transform.position;
            }
        }
        public Vector2 Wind => _weather != null && _weather.IsReady ? _weather.Current.Wind : Vector2.zero;

        /// <summary>에디터 요청 때만 실제 날씨 연결과 활성 샘플별 차폐를 조회한다.</summary>
        public string DescribeRain()
        {
            var text = new System.Text.StringBuilder();
            text.Append($"weather={(_weather != null ? _weather.name : "없음")} ready={(_weather != null && _weather.IsReady)} rain={(_weather != null ? _weather.Current.Rain : 0):F3}\n");
            if (_rainSamples != null)
                foreach (var sample in _rainSamples)
                {
                    if (sample == null) { text.AppendLine("누락 sample"); continue; }
                    bool active = sample.gameObject.activeInHierarchy;
                    text.AppendLine($"{sample.name} {sample.position} active={active} sheltered={(active && _weather != null && _weather.IsRainSheltered(sample.position, transform))}");
                }
            SampleRain(out float rain, out float exposure);
            text.Append($"exposure={exposure:F3} contact={rain * exposure * (_definition != null ? _definition.reaction.rainAcceptance : 0):F3} heatPoint={ReactionPosition}");
            return text.ToString();
        }

        private void Awake()
        {
            _rainReceiver = transform;
            _batchRainSamples = new EnvironmentRainBatch.Sample[_rainSamples != null ? _rainSamples.Length : 0];
            _rainSampleObjects = new GameObject[_batchRainSamples.Length];
            for (int i = 0; i < _rainSampleObjects.Length; i++)
                _rainSampleObjects[i] = _rainSamples[i] != null ? _rainSamples[i].gameObject : null;
            _identity = GetComponent<SceneEntityId>();
            _hasActorOwner = GetComponentInParent<GameActor>(true) != null;
            _gathering = GetComponent<GatheringActor>();
            _destruction = GetComponent<ReactiveEnvironmentDestruction>();
            _destruction?.Initialize();
            if (_definition?.destruction != null && _definition.destruction.scatterFragments && _remnant != null)
            {
                _fragmentFilter = _remnant.GetComponent<MeshFilter>();
                if (_intact != null && _intact.TryGetComponent<MeshFilter>(out var source) && source.sharedMesh != null)
                    _fragmentHeight = source.sharedMesh.bounds.size.y;
            }
            _remnantColliders = _remnant != null ? _remnant.GetComponentsInChildren<Collider>(true) : System.Array.Empty<Collider>();
            _remnantColliderEnabled = new bool[_remnantColliders.Length];
            for (int i = 0; i < _remnantColliders.Length; i++) _remnantColliderEnabled[i] = _remnantColliders[i].enabled;
            // 일반 교체형은 빈 배열과 무관하게 원형 전체를 비활성화한다.
            _collapseColliders = null;
            if (_intact != null && _definition?.destruction != null && _definition.destruction.swapCollapseAngle > 0)
            {
                _collapseRotation = _intact.transform.localRotation;
                _collapseColliders = _intact.GetComponentsInChildren<Collider>(true);
                _collapseColliderEnabled = new bool[_collapseColliders.Length];
                for (int i = 0; i < _collapseColliders.Length; i++) _collapseColliderEnabled[i] = _collapseColliders[i].enabled;
            }
            if (_visualRoot != null) _visualRotation = _visualRoot.localRotation;
            _surfaceProperties = new MaterialPropertyBlock();
            _surfaces ??= System.Array.Empty<Renderer>();
            _surfaceColors = new Color[_surfaces.Length][];
            for (int i = 0; i < _surfaces.Length; i++)
            {
                var materials = _surfaces[i] != null ? _surfaces[i].sharedMaterials : System.Array.Empty<Material>();
                _surfaceColors[i] = new Color[materials.Length];
                for (int slot = 0; slot < materials.Length; slot++)
                    _surfaceColors[i][slot] = materials[slot] != null && materials[slot].HasProperty(BaseColor)
                        ? materials[slot].GetColor(BaseColor) : Color.white;
            }
        }
        private void Start() { _hasStarted = true; if (!_isBound && _promotedTree == null) Bind(); }
        private void OnEnable() { if (_hasStarted) Bind(); }
        private void OnDisable()
        {
            StopFragments();
            if (_world != null && _isBound) _world.UnregisterEnvironment(this);
            _isBound = false;
            _reactiveSurface?.Release();
            if (_combustionEffects != null) foreach (var effect in _combustionEffects) effect.Release();
            _hitRemaining = _hitCooldown = 0; _wasFalling = false; _hasImpactPoint = false;
            _hasPendingCombustion = false;
            if (_visualRoot != null) _visualRoot.localRotation = _visualRotation;
            _hasAppliedSnapshot = false;
        }
        private void OnDestroy() => _reactiveSurface?.Release();
        internal bool ActivateTerrainTree(string id, IDamageable tree, EnvironmentController weather, WorldStateManager world)
        {
            _promotedTree = tree;
            PersistenceSignature = TerrainTreePromotion.PersistenceSignature;
            _weather = weather;
            gameObject.SetActive(true);
            _identity.RuntimeSetGuid(id);
            _world = world;
            _isBound = world.RegisterEnvironment(this);
            return _isBound;
        }

        private void Bind()
        {
            if (_promotedTree != null) return;
            if (_weather == null && Services.TryGet<UPlayGround.UI.IUIWeatherService>(out var weather))
                _weather = weather as EnvironmentController;
            _world = WorldStateManager.Instance;
            _isBound = _world != null && _world.RegisterEnvironment(this);
        }

        /// <summary>씬 배치와 명시 프로필의 누락·보상 이중 소유를 거부한다.</summary>
        public bool IsAuthoringValid()
        {
            if (_definition == null || !_definition.IsValid() || _identity == null || !_identity.HasGuid
                || !IsGatheringValid() || _weather == null
                || _flame == gameObject || _rainSamples == null || _rainSamples.Length == 0) return false;
            if (_definition.reaction.canBreak && (_intact == null || _remnant == null || _intact == _remnant
                || _intact == gameObject || _remnant == gameObject || _definition.destruction == null
                || !_intact.transform.IsChildOf(transform) || !_remnant.transform.IsChildOf(transform)
                || _intact.transform.IsChildOf(_remnant.transform) || _remnant.transform.IsChildOf(_intact.transform))) return false;
            if (_hitColliders != null)
                foreach (var collider in _hitColliders)
                    if (collider == null || collider.GetComponentInParent<ReactiveEnvironmentObject>(true) != this) return false;
            if (_flame != null && (_flame.transform.parent != transform || _flame == _intact || _flame == _remnant))
                return false;
            foreach (Transform sample in _rainSamples)
                if (sample == null || !sample.IsChildOf(transform)) return false;
            if (_visualRoot != null && (_visualRoot == transform || !_visualRoot.IsChildOf(transform)
                || _visualRoot.GetComponentsInChildren<Collider>(true).Length > 0)) return false;
            if (_burnAnchors != null)
                foreach (var anchor in _burnAnchors) if (anchor == null || !anchor.IsChildOf(transform)) return false;
            if (_impactAnchor != null && !_impactAnchor.IsChildOf(transform)
                || _landingAnchor != null && !_landingAnchor.IsChildOf(transform)) return false;
            if (_heatSamples != null)
                foreach (Transform sample in _heatSamples)
                    if (sample == null || !sample.IsChildOf(transform)) return false;
            if (_definition.surfaceBackend == EnvironmentSurfaceBackend.ReactiveToon
                && ReactiveEnvironmentSurface.Validate(transform, GetSurfaceBindings(), _excludedSurfaces) != null) return false;
            if (_definition.destruction != null && (_destruction == null || !_destruction.IsValid(_definition.destruction))) return false;
            if (_definition.destruction != null && _definition.destruction.scatterFragments &&
                (_fragmentFilter == null || _fragmentFilter.sharedMesh == null || !_fragmentFilter.sharedMesh.isReadable ||
                 !_fragmentFilter.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2) ||
                 _fragmentHeight <= 0)) return false;
            if (_destruction?.RetainedStump != null && (_remnant == null || _destruction.RetainedStump.parent != _remnant.transform))
                return false;
            return true;
        }

        private bool IsGatheringValid()
        {
            var gathering = GetComponent<GatheringActor>();
            _gathering = gathering;
            if (gathering == null) return !_ownsGathering;
            var data = gathering.GetData();
            return _ownsGathering && _definition.reaction.canBreak && data != null
                && data.interactionObjectType != UPlayGround.Data.EnumType.InteractionObjectType.FISHING_ZONE
                && data.regrowGameMinutes <= 0;
        }

        private EnvironmentSurfaceBinding[] GetSurfaceBindings() =>
            _surfaceBindings != null && _surfaceBindings.Length > 0 ? _surfaceBindings : ReactiveEnvironmentSurface.BindAll(_surfaces);

        /// <summary>외부 화염·물 명중은 실행 ID와 연타 번호를 유지해 전달한다.</summary>
        public bool TryApplyImpact(ulong attackId, uint sequence, float damage, float heat, float water)
        {
            float before = State.durability;
            bool accepted = _isBound && _world.ApplyEnvironmentImpact(this, attackId, sequence, damage, heat, water);
            if (accepted && State.durability < before)
                PresentImpact(_impactAnchor != null ? _impactAnchor.position : ReactionPosition, transform.forward, -transform.forward);
            return accepted;
        }

        /// <summary>시각 품질·카메라 실내 여부와 독립적인 CPU 강수 입력.</summary>
        public void SampleRain(out float rain, out float exposure)
        {
            var batch = EnvironmentRainBatch.Current;
            if (batch != null && _rainEpoch == batch.Epoch)
            {
                rain = _batchRain; exposure = 0;
                for (int i = 0; i < _batchRainSampleCount; i++)
                    if (!batch.IsSheltered(_batchRainSamples[i])) exposure++;
                if (_batchRainSampleCount > 0) exposure /= _batchRainSampleCount;
                return;
            }
            rain = _weather != null ? _weather.GetRainAt(transform.position) : 0;
            exposure = 0;
            if (rain <= 0 || _rainSamples == null) return;
            int count = 0;
            foreach (Transform sample in _rainSamples)
            {
                if (sample == null || !sample.gameObject.activeInHierarchy) continue;
                count++;
                if (!_weather.IsRainSheltered(sample.position, transform)) exposure++;
            }
            exposure = count > 0 ? exposure / count : 0;
        }

        /// <summary>현재 tick의 위치와 강수를 모아 결과 조회에서 Transform을 다시 읽지 않는다.</summary>
        public void CollectRainSamples(EnvironmentRainBatch batch)
        {
            _rainEpoch = 0;
            if (_batchRainSamples == null || _rainSamples != null && _batchRainSamples.Length < _rainSamples.Length) return;
            _rainEpoch = batch.Epoch;
            _batchRain = batch.GetReceiverRain(_weather, _rainReceiver);
            _batchRainSampleCount = 0;
            if (_batchRain <= 0 || _rainSamples == null) return;
            for (int i = 0; i < _rainSamples.Length; i++)
            {
                if (!batch.TryReadPosition(_rainPositions, i, out var position))
                {
                    if (_rainSampleObjects[i] == null) continue;
                    position = _rainSamples[i].position;
                }
                // 작업이 유효한 앵커임을 확인한 경우 Unity 생존 조회를 반복하지 않는다.
                if (!_rainSampleObjects[i].activeInHierarchy) continue;
                _batchRainSamples[_batchRainSampleCount++] = _weather.CollectRainSample(batch, position, _rainReceiver);
            }
        }

        /// <summary>파괴 후에도 같은 상태와 잔여 연료를 유지하며 root는 살아 있게 둔다.</summary>
        public void ApplySnapshot(EnvironmentReactionState state, EnvironmentDestructionSaveState destruction = null)
        {
            if (_hasAppliedSnapshot && State.HasSameValues(state) && ReferenceEquals(_appliedDestruction, destruction)
                && _appliedPhase == (destruction?.completion?.phase ?? EnvironmentCompletionPhase.Standing))
            { State = state; RequestFixedTickIfNeeded(); return; }
            // 평상시 젖음/건조는 구조·상처·연소 연출을 다시 연결할 필요가 없다.
            if (_hasAppliedSnapshot && _reactiveSurface != null && _combustionEffects == null
                && State.combustion == EnvironmentCombustion.Inactive && state.combustion == EnvironmentCombustion.Inactive
                && !State.isBroken && !state.isBroken && State.durability == state.durability
                && ReferenceEquals(_appliedDestruction, destruction))
            {
                State = state;
                _reactiveSurface.Apply(state, _definition.reaction.maxDurability, _definition.reaction.initialFuel);
                return;
            }
            bool changed = (_hasAppliedSnapshot && State.isBroken != state.isBroken) || !_hasAppliedSnapshot && state.isBroken;
            bool applyStructure = !_hasAppliedSnapshot || changed || !ReferenceEquals(_appliedDestruction, destruction);
            bool applyFlame = !_hasAppliedSnapshot || State.combustion != state.combustion;
            State = state;
            _appliedDestruction = destruction;
            _hasAppliedSnapshot = true;
            bool ended = destruction?.completion?.phase >= EnvironmentCompletionPhase.Clearing;
            if (!ended && _definition.presentation != null && _burnAnchors != null
                && (state.combustion != EnvironmentCombustion.Inactive || _combustionEffects != null))
            {
                if (_combustionEffects == null)
                {
                    _combustionEffects = new EnvironmentCombustionPresentation[_burnAnchors.Length];
                    for (int i = 0; i < _combustionEffects.Length; i++)
                        _combustionEffects[i] = new EnvironmentCombustionPresentation(_definition.presentation);
                }
                _hasPendingCombustion = false;
                foreach (var effect in _combustionEffects)
                {
                    effect.Apply(state);
                    _hasPendingCombustion |= effect.HasPendingPresentation;
                }
            }
            if (applyStructure && _definition.reaction.canBreak)
            {
                if (_collapseColliders == null) _intact.SetActive(!state.isBroken);
                else
                    for (int i = 0; i < _collapseColliders.Length; i++)
                        if (_collapseColliders[i] != null)
                            _collapseColliders[i].enabled = !state.isBroken && _collapseColliderEnabled[i];
                // 저장 복원은 파괴 여부만 반영하고 일회성 비산은 실제 마지막 타격에서 시작한다.
                if (_fragmentFilter != null) StopFragments();
                _remnant.SetActive(state.isBroken && _fragmentFilter == null);
            }
            if (applyStructure)
            {
                if (state.isBroken && destruction is { initialized: false })
                    TerrainTreePromotion.CommitStandingRemoval(_promotedTree);
                _destruction?.Apply(_definition.destruction, destruction ?? new EnvironmentDestructionSaveState(), state.isBroken);
            }
            if (changed && _world != null)
                _world.NotifyEnvironmentStructureChanged(this, GetReactionBounds());
            if (applyFlame && _flame != null) _flame.SetActive(state.combustion == EnvironmentCombustion.Burning);
            if (destruction?.completion?.phase == EnvironmentCompletionPhase.Cleared)
            { ApplyCompletion(destruction, false); return; }
            RequestFixedTickIfNeeded();
            if (_definition.surfaceBackend == EnvironmentSurfaceBackend.ReactiveToon)
            {
                // 액터의 색/피격 표현을 공유하는 모델은 기존 슬롯 갱신 경로를 유지한다.
                _reactiveSurface ??= new ReactiveEnvironmentSurface(GetAnimatedSurfaceBindings(), !_hasActorOwner);
                _reactiveSurface.Apply(state, _definition.reaction.maxDurability, _definition.reaction.initialFuel);
                ApplyCompletion(destruction, false);
                if (_impactAnchor != null && _definition.presentation != null)
                {
                    float radius = _definition.presentation.GetWoundRadius(1 - GetHealthPercent());
                    if (radius > 0 || _reactiveSurface.HasWound)
                        _reactiveSurface.ApplyWound(_hasImpactPoint ? _impactPoint : _impactAnchor.position, radius);
                }
                return;
            }
            Color tint = Color.Lerp(Color.white, _definition.wetTint, state.wetness);
            tint = Color.Lerp(tint, _definition.charTint, state.charAmount);
            for (int i = 0; i < _surfaces.Length; i++)
            {
                if (_surfaces[i] == null) continue;
                for (int slot = 0; slot < _surfaceColors[i].Length; slot++)
                {
                    _surfaces[i].GetPropertyBlock(_surfaceProperties, slot);
                    _surfaceProperties.SetColor(BaseColor, _surfaceColors[i][slot] * tint);
                    _surfaces[i].SetPropertyBlock(_surfaceProperties, slot);
                }
            }
            ApplyCompletion(destruction, false);
        }

        /// <summary>중앙 작성자가 확정한 단계만 표현하고 복원 시 지나간 burst를 재생하지 않는다.</summary>
        internal void ApplyCompletion(EnvironmentDestructionSaveState pose, bool playEffects)
        {
            var completion = pose?.completion;
            if (completion == null) return;
            _appliedPhase = completion.phase;
            bool settled = completion.phase >= EnvironmentCompletionPhase.Settled;
            bool ended = completion.phase >= EnvironmentCompletionPhase.Clearing;
            bool cleared = completion.phase == EnvironmentCompletionPhase.Cleared;
            if (_collapseColliders != null)
            {
                var recipe = _definition.destruction;
                float progress = settled ? 1 : Mathf.Clamp01(completion.elapsed / recipe.fallSeconds);
                float angle = recipe.swapCollapseAngle * progress * progress;
                _intact.transform.localRotation = _collapseRotation * Quaternion.AngleAxis(angle, Vector3.right);
                _intact.SetActive(!cleared);
            }
            if (_remnantColliders != null)
                for (int i = 0; i < _remnantColliders.Length; i++)
                    if (_remnantColliders[i] != null) _remnantColliders[i].enabled = !State.isBroken && _remnantColliderEnabled[i];
            _destruction?.ApplyCompletion(settled, cleared);
            if (_remnant != null)
                _remnant.SetActive(State.isBroken && (!cleared || _destruction?.RetainedStump != null));
            if (ended)
            {
                if (_combustionEffects != null) foreach (var effect in _combustionEffects) effect.Release();
                _hasPendingCombustion = false;
                if (_flame != null) _flame.SetActive(false);
                _hitRemaining = _hitCooldown = 0;
            }
            if (cleared)
            {
                _reactiveSurface?.Release();
                _wasFalling = false;
            }
            else if (_reactiveSurface != null)
            {
                var visual = State;
                if (ended) { visual.combustion = EnvironmentCombustion.Inactive; visual.heat = 0; }
                float clearing = completion.phase == EnvironmentCompletionPhase.Clearing
                    ? Mathf.Clamp01(completion.elapsed / _definition.destruction.clearingSeconds) : 0;
                _reactiveSurface.Apply(visual, _definition.reaction.maxDurability, _definition.reaction.initialFuel, clearing);
            }
            if (playEffects && _definition.presentation != null)
            {
                var profile = _definition.presentation;
                Vector3 point = WorldCoordinates.ToWorld(UPlayGround.Manager.World.RegionOwnership.Resolve(transform),
                    completion.rewardPosition.ToVector3());
                if (completion.phase == EnvironmentCompletionPhase.Settled)
                {
                    Vector3 landing = _landingAnchor != null ? _landingAnchor.position : point;
                    if (Physics.Raycast(landing + Vector3.up * profile.landingProbeDistance, Vector3.down,
                        out var ground, profile.landingProbeDistance * 2, profile.landingGroundLayers, QueryTriggerInteraction.Ignore))
                        PlayBurst(profile.landing, ground.point, ground.normal, profile.landingParticles, profile.landingSound);
                }
                if (completion.phase == EnvironmentCompletionPhase.Clearing)
                {
                    PlayBurst(profile.clearingChips, point, Vector3.up, profile.clearingParticles, profile.clearingSound);
                    PlayBurst(profile.clearingDust, point, Vector3.up, profile.clearingParticles, null);
                    if (_landingAnchor != null) PlayBurst(profile.leaves, _landingAnchor.position, Vector3.up, profile.clearingParticles, null);
                }
            }
            RequestFixedTickIfNeeded();
        }

        private EnvironmentSurfaceBinding[] GetAnimatedSurfaceBindings()
        {
            var bindings = GetSurfaceBindings();
            var stump = _destruction?.RetainedStump;
            return stump == null ? bindings : System.Array.FindAll(bindings, binding => !binding.renderer.transform.IsChildOf(stump));
        }

        private Bounds GetReactionBounds()
        {
            var bounds = new Bounds(transform.position, Vector3.zero);
            foreach (var binding in GetSurfaceBindings())
                if (binding.renderer != null) bounds.Encapsulate(binding.renderer.bounds);
            return bounds;
        }

        /// <summary>기존 근접·투사체의 기계적 피해만 즉시 전달한다. 원소는 추측하지 않는다.</summary>
        public CombatResult ReceiveHit(in HitRequest request)
        {
            float before = State.durability;
            Vector3 normal = ResolveImpactNormal(request);
            Vector3 fallDirection = request.AttackDirection;
            if (_destruction?.RetainedStump != null && !request.IsProjectile && request.Attacker != null)
            {
                // 무기의 횡베기 방향 대신 타격을 받은 쪽에서 바깥으로 넘어간다.
                var away = Vector3.ProjectOnPlane(transform.position - request.Attacker.transform.position, Vector3.up);
                if (away.sqrMagnitude > 0.001f) fallDirection = away;
            }
            _destruction?.SetImpactDirection(fallDirection);
            bool accepted = CanTakeDamage() && _world.ApplyEnvironmentCombatHit(this, request.Damage, request.EnvironmentHit);
            float damage = accepted ? before - State.durability : 0;
            if (damage > 0)
            {
                Vector3 direction = request.AttackDirection;
                if (_fragmentFilter != null && request.Attacker != null &&
                    Vector3.ProjectOnPlane(direction, Vector3.up).sqrMagnitude < 0.0001f)
                    direction = transform.position - request.Attacker.transform.position;
                PresentImpact(request.HitPoint, direction, normal);
            }
            return new CombatResult(new HitContext(request, null), new DefenseResult(DefenseOutcome.None, accepted),
                new DamageResult(request.Damage, damage, 1, 0, 1, 1, false, default), default, default);
        }
        public bool IsAlive() => _isBound;
        public bool CanTakeDamage() => IsAlive() && !(_appliedDestruction?.completion?.phase >= EnvironmentCompletionPhase.Settled);
        public Transform GetTransform() => transform;
        public void LockOn() { }
        public void UnLockOn() { }
        public float GetHealthPercent() => _definition != null && _definition.reaction != null
            && _definition.reaction.maxDurability > 0 ? State.durability / _definition.reaction.maxDurability : 0;
        public float GetCurrentHealth() => State.durability;
        public void ApplyHealingEffect(float healAmount) { }

        /// <summary>중앙 물리 갱신에서만 방향성 파괴를 진행한다.</summary>
        public void FixedTick(float deltaTime)
        {
            bool falling = _appliedDestruction != null && _appliedDestruction.isFalling;
            _destruction?.FixedTick(deltaTime);
            if (_appliedDestruction?.completion == null && _wasFalling && !falling && _landingAnchor != null)
            {
                Vector3 point = _landingAnchor.position;
                var profile = _definition.presentation;
                if (profile != null && Physics.Raycast(point + Vector3.up * profile.landingProbeDistance, Vector3.down,
                    out var ground, profile.landingProbeDistance * 2, profile.landingGroundLayers, QueryTriggerInteraction.Ignore))
                {
                    PlayBurst(profile.landing, ground.point, ground.normal, profile.landingParticles, profile.landingSound);
                    PlayBurst(profile.leaves, ground.point, ground.normal, profile.landingParticles, null);
                }
            }
            _wasFalling = falling;
            _hitCooldown = Mathf.Max(0, _hitCooldown - deltaTime);
            if (_visualRoot != null && _hitRemaining > 0)
            {
                _hitRemaining = Mathf.Max(0, _hitRemaining - deltaTime);
                float phase = 1 - _hitRemaining / _definition.presentation.hitSeconds;
                float angle = Mathf.Sin(phase * Mathf.PI * 2) * (1 - phase) * _definition.presentation.hitDegrees;
                _visualRoot.localRotation = Quaternion.AngleAxis(angle, _hitAxis) * _visualRotation;
            }
            if (_combustionEffects == null) return;
            if (!_hasPendingCombustion) return;
            _hasPendingCombustion = false;
            int active = 0;
            foreach (var anchor in _burnAnchors) if (anchor != null && anchor.gameObject.activeInHierarchy) active++;
            Vector2 wind = Wind;
            for (int i = 0; i < _combustionEffects.Length; i++)
            {
                if (!_combustionEffects[i].HasPendingPresentation) continue;
                var anchor = _burnAnchors[i];
                if (anchor == null || !anchor.gameObject.activeInHierarchy) { _combustionEffects[i].Release(); continue; }
                _combustionEffects[i].Tick(deltaTime, anchor.position, wind, 1f / Mathf.Max(1, active));
                _hasPendingCombustion |= _combustionEffects[i].HasPendingPresentation;
            }
        }

        private Vector3 ResolveImpactNormal(in HitRequest request)
        {
            Vector3 direction = request.AttackDirection.normalized;
            var profile = _definition.presentation;
            if (profile != null && _hitColliders != null && direction.sqrMagnitude > 0.5f)
                foreach (var collider in _hitColliders)
                    if (collider != null && collider.gameObject == request.HitTarget
                        && collider.Raycast(new Ray(request.HitPoint - direction * profile.contactProbeDistance, direction),
                            out var hit, profile.contactProbeDistance * 2)) return hit.normal;
            return -direction;
        }

        private void StopFragments()
        {
            if (_burst == null) return;
            if (_burstRoutine != null) StopCoroutine(_burstRoutine);
            else if (_world != null) _world.ForgetDebris(this);
            _burstRoutine = null;
            ReleaseSettledFragments();
        }

        internal void SettleFragments(EnvironmentFragmentBurst burst)
        {
            if (!ReferenceEquals(_burst, burst)) return;
            _burstRoutine = null;
            if (_isBound && _world != null) _world.RetainDebris(this);
            else ReleaseSettledFragments();
        }

        internal void ReleaseSettledFragments()
        {
            _burst?.Release();
            _burst = null;
        }

        private void PresentImpact(Vector3 point, Vector3 direction, Vector3 normal)
        {
            if (State.isBroken && _fragmentFilter != null && _burst == null)
            {
                _burst = new EnvironmentFragmentBurst(_fragmentFilter, _definition.destruction);
                _burstRoutine = StartCoroutine(_burst.Play(direction, _fragmentHeight, this));
            }
            var profile = _definition.presentation;
            if (profile == null || _hitCooldown > 0) return;
            _hasImpactPoint = true; _impactPoint = point;
            _hitCooldown = profile.hitCooldown;
            if (_world != null) _world.RequestEnvironmentFixedTick();
            if (!State.isBroken && _visualRoot != null)
            {
                _hitAxis = _visualRoot.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, direction));
                _hitRemaining = profile.hitSeconds;
            }
            _reactiveSurface?.ApplyWound(point, profile.GetWoundRadius(1 - GetHealthPercent()));
            PlayBurst(profile.impact, point, normal, profile.impactParticles, profile.impactSound);
            if (_burnAnchors != null)
                foreach (var anchor in _burnAnchors)
                    if (anchor != null && anchor.gameObject.activeInHierarchy)
                    { PlayBurst(profile.leaves, anchor.position, Vector3.up, profile.impactParticles, null); break; }
        }

        private void PlayBurst(GameObject prefab, Vector3 point, Vector3 normal, int count, AudioClip sound)
        {
            var profile = _definition.presentation;
            if (profile == null) return;
            if (Services.TryGet<IActorQueryService>(out var actors) && actors.PlayerTransform != null
                && (point - actors.PlayerTransform.position).sqrMagnitude > profile.maximumDistance * profile.maximumDistance) return;
            if (prefab != null && Services.TryGet<IParticleEffectService>(out var effects))
            {
                var particles = effects.RentParticles(prefab, profile.instancesPerEffect);
                if (particles != null)
                {
                    particles.transform.SetPositionAndRotation(point, normal.sqrMagnitude > 0.001f
                        ? Quaternion.FromToRotation(Vector3.forward, normal) : Quaternion.identity);
                    particles.Emit(count);
                    effects.ReturnParticles(particles, false);
                }
            }
            if (sound != null && Services.TryGet<ISoundService>(out var audio))
                audio.PlayClip(sound, UPlayGround.Data.Sound.SoundBusType.SFX, point);
        }
    }
}
