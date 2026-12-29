
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UPlayGround.Data.Rendering;
using UPlayGround.Manager;

namespace UPlayGround.Components
{
    public class DissolveController : MonoBehaviour
    {
        private struct RendererInfo
        {
            public Renderer renderer;
            public Material[] originalSharedMaterials; // ResetDissolve 복원용
            public MaterialSlotInfo[] slots;
        }

        private struct MaterialSlotInfo
        {
            public Material originalMaterial;
            public bool supportsSurfaceDissolve;
            public bool isProjectedShadow;
            public Shader surfaceVariant;
            public bool supportsLilToonDissolve;
        }

        private struct RuntimeMaterialInfo
        {
            public Material material;
            public bool supportsLilToonDissolve;
            public Vector4 lilToonDissolvePosition;
            public float lilToonStartRange;
            public float lilToonEndRange;
            public float lilToonBlur;
            public bool isProjectedShadow;
        }
        
        private const string DissolveMaterialAddress = "DissolveMaterial";
        private const string LilToonCutoutShaderName = "Hidden/lilToonCutout";
        private const string LilToonCutoutOutlineShaderName = "Hidden/lilToonCutoutOutline";
        private const string LilToonDissolveKeepAliveResourcePath = "Rendering/LilToonDissolveKeepAlive";
        private const string LilDissolveKeyword = "GEOM_TYPE_BRANCH_DETAIL";
        private static readonly int DissolveAmountID = Shader.PropertyToID("_DissolveAmount");
        private static readonly int ActorDissolveID = Shader.PropertyToID("_ActorDissolve");
        private static readonly int UseActorDissolveID = Shader.PropertyToID("_UseActorDissolve");
        private static readonly int BaseMapID = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexID = Shader.PropertyToID("_MainTex");
        private static readonly int ColorMapID = Shader.PropertyToID("_ColorMap");
        private static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorID = Shader.PropertyToID("_Color");
        private static readonly int InvisibleID = Shader.PropertyToID("_Invisible");
        private static readonly int FakeShadowVectorID = Shader.PropertyToID("_FakeShadowVector");
        private static readonly int BaseID = Shader.PropertyToID("_Base");
        private static readonly int LilDissolveParamsID = Shader.PropertyToID("_DissolveParams");
        private static readonly int LilDissolvePosID = Shader.PropertyToID("_DissolvePos");
        private static readonly int LilDissolveColorID = Shader.PropertyToID("_DissolveColor");
        private static readonly int LilDissolveNoiseMaskID = Shader.PropertyToID("_DissolveNoiseMask");
        private static readonly int LilDissolveNoiseMaskScrollRotateID = Shader.PropertyToID("_DissolveNoiseMask_ScrollRotate");
        private static readonly int LilDissolveNoiseStrengthID = Shader.PropertyToID("_DissolveNoiseStrength");
        private static readonly int TransparentModeID = Shader.PropertyToID("_TransparentMode");
        private static readonly int CutoffID = Shader.PropertyToID("_Cutoff");
        private static readonly int SrcBlendID = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendID = Shader.PropertyToID("_DstBlend");
        private static readonly int AlphaToMaskID = Shader.PropertyToID("_AlphaToMask");
        private static readonly int ZWriteID = Shader.PropertyToID("_ZWrite");
        private static readonly PropertyInfo MaterialParentProperty = typeof(Material).GetProperty("parent", BindingFlags.Instance | BindingFlags.Public);

        // 셰이더만 공유, 머티리얼 인스턴스는 액터마다 생성
        private static Material _dissolveSourceMaterial;
        private static bool _isDissolveMaterialLoading;
        private static Shader _lilToonCutoutShader;
        private static Shader _litSurfaceShader;
        private static Shader _stoneSurfaceShader;
        private static Shader _propSurfaceShader;
        private static bool _reportedMissingLilToonCutoutShader;

        [Header("lilToon Dissolve")]
        [SerializeField] private bool _useLilToonDissolve = true;
        [SerializeField] private bool _forceLilToonCutout = true;
        [SerializeField] private LilToonDissolveShaderConversionProfile _lilToonShaderConversionProfile;
        [SerializeField] private float _lilToonDissolveMode = 3f;
        [SerializeField] private float _lilToonDissolveShape = 1f;
        [SerializeField] private Vector4 _lilToonDissolvePosition = new Vector4(0f, 1f, 0f, 0f);
        [SerializeField] private bool _useRendererBoundsRange = true;
        [SerializeField] private float _lilToonStartRange = -1f;
        [SerializeField] private float _lilToonEndRange = 1f;
        [SerializeField] private float _lilToonRangePadding = 0.05f;
        [SerializeField] private float _lilToonBlur = 0.1f;
        [SerializeField] private Color _lilToonDissolveColor = Color.white;
        [SerializeField] private Texture _lilToonDissolveNoiseMask;
        [SerializeField] private float _lilToonDissolveNoiseStrength = 0.1f;
        [SerializeField] private Vector4 _lilToonDissolveNoiseScrollRotate = Vector4.zero;
        [SerializeField] private float _fallbackTransparentMode = 1f;
        [SerializeField] private float _fallbackCutoff = 0.5f;
        [SerializeField] private UnityEngine.Rendering.RenderQueue _cutoutRenderQueue = UnityEngine.Rendering.RenderQueue.AlphaTest;

        private readonly List<RendererInfo> _rendererInfos = new List<RendererInfo>();
        private readonly List<Material> _instancedMaterials = new List<Material>(); // 해제용
        private readonly List<RuntimeMaterialInfo> _runtimeMaterialInfos = new List<RuntimeMaterialInfo>();
        private readonly Dictionary<Renderer, Material[]> _preparedMaterialSets = new Dictionary<Renderer, Material[]>();
        private readonly List<Material> _surfaceMaterials = new List<Material>();
        private MaterialPropertyBlock _surfaceProperties;
        private Vector4 _surfaceDissolve;
        private bool _surfaceDissolveActive;
        private static readonly HashSet<int> _reportedMissingLilToonDissolveProperty = new HashSet<int>();
        
        private float _dissolveDuration = 2f;
        internal float DissolveAmount { get; private set; }
        private bool _overrideLilToonDissolveNoise;
        private bool _isDissolvePrepared;
        
        private void Awake()
        {
            // 씬 배치 액터는 서비스 등록보다 먼저 깨어난다. 재질은 워밍업·모델 갱신·재생 요청에서 로드한다.
            InitializeRendererData();
        }

        private void OnDestroy()
        {
            RestoreOriginalSharedMaterials();
            ReleaseInstancedMaterials();
        }

        private void OnDisable()
        {
            StopSurfaceDeathDissolve();
        }
        
        private void EnsureDissolveMaterialLoading()
        {
            if (!HasFallbackDissolveSlots() ||
                _dissolveSourceMaterial != null ||
                _isDissolveMaterialLoading)
                return;

            LoadDissolveMaterialAsync().Forget();
        }

        private static async UniTaskVoid LoadDissolveMaterialAsync()
        {
            _isDissolveMaterialLoading = true;
            try
            {
                _dissolveSourceMaterial =
                    await Svc.Asset.LoadGlobalAsync<Material>(
                        DissolveMaterialAddress,
                        nameof(DissolveController));
            }
            catch (System.Exception e)
            {
                Debug.LogError(
                    $"[DissolveController] DissolveMaterial 로드 실패: " +
                    $"{DissolveMaterialAddress}, {e.Message}");
            }
            finally
            {
                _isDissolveMaterialLoading = false;
            }
        }
        
        public void InitializeRendererData()
        {
            _rendererInfos.Clear();
            bool hasSurfaceVariant = false;
            bool hasLilToon = false;

            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                // VFXRenderer는 sharedMaterials 할당이 금지되어(경고 로그) 디졸브 대상에서 제외한다.
                if (r is UnityEngine.VFX.VFXRenderer) continue;

                var sharedMaterials = r.sharedMaterials;
                if (sharedMaterials == null || sharedMaterials.Length == 0) continue;

                bool hasRenderableSlot = false;
                var slots = new MaterialSlotInfo[sharedMaterials.Length];
                for (int i = 0; i < sharedMaterials.Length; i++)
                {
                    var material = sharedMaterials[i];
                    bool supportsLilToonDissolve = IsLilToonDissolveMaterial(material);

                    slots[i] = new MaterialSlotInfo
                    {
                        originalMaterial = material,
                        supportsSurfaceDissolve = SupportsSurfaceDissolve(material),
                        isProjectedShadow = material != null && material.HasProperty(FakeShadowVectorID)
                            && material.HasProperty(InvisibleID) && !supportsLilToonDissolve,
                        surfaceVariant = ResolveSurfaceVariant(material),
                        supportsLilToonDissolve = supportsLilToonDissolve
                    };

                    hasSurfaceVariant |= slots[i].surfaceVariant != null;
                    hasLilToon |= supportsLilToonDissolve;
                    if (material != null)
                        hasRenderableSlot = true;
                }

                if (!hasRenderableSlot) continue;

                _rendererInfos.Add(new RendererInfo
                {
                    renderer = r,
                    originalSharedMaterials = sharedMaterials,
                    slots = slots
                });
            }

            // 장비가 섞인 모델도 교대·등장 순간에 본체의 배칭 경로가 달라지지 않게 한다.
            if (hasSurfaceVariant && hasLilToon)
            {
                _surfaceProperties ??= new MaterialPropertyBlock();
                SetSurfaceDissolveProgress(0f);
            }
        }
        
        /// <summary>
        /// 내장 무기 복원 시 호출. 디졸브 머티리얼을 제거하고 원본 머티리얼과 렌더러 상태를 복원한다.
        /// </summary>
        public void ResetDissolve()
        {
            StopAllCoroutines();
            StopSurfaceDeathDissolve();
            DissolveAmount = 0f;

            RestoreOriginalSharedMaterials(enableRenderers: true);

            ReleaseInstancedMaterials();
            _preparedMaterialSets.Clear();
            _isDissolvePrepared = false;
        }

        /// <summary>
        /// 모델 교체 시 호출. 기존 인스턴스 머티리얼을 해제하고 새 Model의 렌더러로 재초기화한다.
        /// </summary>
        public void RefreshRenderers()
        {
            StopAllCoroutines();
            StopSurfaceDeathDissolve();

            RestoreOriginalSharedMaterials();

            ReleaseInstancedMaterials();
            _preparedMaterialSets.Clear();
            _isDissolvePrepared = false;

            InitializeRendererData();
            EnsureDissolveMaterialLoading();
        }

        public void WarmupDissolveMaterials()
        {
            if (_rendererInfos.Count == 0)
                return;

            EnsureDissolveMaterialLoading();
            PrepareDissolveMaterials(assignToRenderers: false);
            SetDissolveAmount(0f);
        }
        
        public void StartDissolve(float duration, bool destroyOnComplete = true, System.Action onComplete = null)
        {
            if (_rendererInfos.Count == 0)
            {
                onComplete?.Invoke();
                if (destroyOnComplete) Destroy(gameObject);
                return;
            }

            _dissolveDuration = duration;

            StopAllCoroutines();
            StopSurfaceDeathDissolve();
            StartCoroutine(DissolveRoutine(destroyOnComplete, onComplete));
        }

        public void PrepareSurfaceDeathDissolve()
        {
            if (_rendererInfos.Count == 0)
                InitializeRendererData();

            if (!TryGetSurfaceDeathBounds(out _, requireAll: false))
                return;

            // 사망 순간에 SRP Batcher 경로가 바뀌면 진행도 0에서도 명암이 달라질 수 있다.
            _surfaceProperties ??= new MaterialPropertyBlock();
            SetSurfaceDissolveProgress(0f);
        }

        public bool TryStartSurfaceDeathDissolve(float duration)
        {
            if (_surfaceDissolveActive)
                return true;

            if (!TryGetSurfaceDeathBounds(out var bounds))
                return false;

            StopAllCoroutines();
            _surfaceProperties ??= new MaterialPropertyBlock();
            _surfaceDissolve = new Vector4(0f, bounds.min.y, 1f / Mathf.Max(bounds.size.y, 0.01f), 0f);
            _surfaceDissolveActive = true;
            StartCoroutine(SurfaceDeathDissolveRoutine(duration));
            return true;
        }

        // 원본의 조명·텍스처·발광 계산을 유지하는 변형만 연결한다.
        private static Shader ResolveSurfaceVariant(Material material)
        {
            if (material == null || material.shader == null)
                return null;

            switch (material.shader.name)
            {
                case "Universal Render Pipeline/Lit":
                    return _litSurfaceShader ??= Resources.Load<Shader>("Rendering/ActorLitDissolve");
                case "Shader Graphs/Stone_Golem_ShaderGraph":
                    return _stoneSurfaceShader ??= Resources.Load<Shader>("Rendering/ActorStoneDissolve");
                case "Polyart/Dreamscape/Props":
                    return _propSurfaceShader ??= Resources.Load<Shader>("Rendering/ActorPropDissolve");
                default:
                    return null;
            }
        }

        private static bool SupportsSurfaceDissolve(Material material)
        {
            return material != null && material.HasProperty(ActorDissolveID) &&
                   (material.shader == _litSurfaceShader || material.shader == _stoneSurfaceShader || material.shader == _propSurfaceShader ||
                    (material.HasProperty(UseActorDissolveID) && material.GetFloat(UseActorDissolveID) >= 0.5f));
        }

        private bool TryGetSurfaceDeathBounds(out Bounds bounds, bool requireAll = true)
        {
            bounds = default;
            bool hasBounds = false;
            bool hasSurface = false;
            foreach (var info in _rendererInfos)
            {
                var renderer = info.renderer;
                if (renderer == null)
                    continue;

                renderer.GetSharedMaterials(_surfaceMaterials);
                foreach (var material in _surfaceMaterials)
                {
                    if (SupportsSurfaceDissolve(material))
                        hasSurface = true;
                    else if (requireAll && material != null)
                        return false;
                }

                if (hasBounds)
                    bounds.Encapsulate(renderer.bounds);
                else
                    bounds = renderer.bounds;
                hasBounds = true;
            }

            return hasBounds && hasSurface;
        }

        private IEnumerator SurfaceDeathDissolveRoutine(float duration)
        {
            SetSurfaceDissolveProgress(0f);
            yield return null;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetSurfaceDissolveProgress(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            Destroy(gameObject);
        }

        private void StopSurfaceDeathDissolve()
        {
            if (!_surfaceDissolveActive)
                return;

            StopAllCoroutines();
            SetSurfaceDissolveProgress(0f);
            _surfaceDissolveActive = false;
        }

        private void SetSurfaceDissolveProgress(float progress)
        {
            _surfaceDissolve.x = progress;
            foreach (var info in _rendererInfos)
            {
                var renderer = info.renderer;
                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_surfaceProperties);
                _surfaceProperties.SetVector(ActorDissolveID, _surfaceDissolve);
                renderer.SetPropertyBlock(_surfaceProperties);

                // 슬롯 블록은 렌더러 블록보다 우선하므로 이미 있는 슬롯 값에도 진행도를 합친다.
                for (int slot = 0; slot < info.slots.Length; slot++)
                {
                    renderer.GetPropertyBlock(_surfaceProperties, slot);
                    if (_surfaceProperties.isEmpty)
                        continue;

                    _surfaceProperties.SetVector(ActorDissolveID, _surfaceDissolve);
                    renderer.SetPropertyBlock(_surfaceProperties, slot);
                }
            }
        }

        public void StartReveal(float duration, System.Action onComplete = null)
        {
            if (_rendererInfos.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            _dissolveDuration = duration;

            StopAllCoroutines();
            StopSurfaceDeathDissolve();
            StartCoroutine(RevealRoutine(onComplete));
        }

        public void SetDissolveColor(Color color)
        {
            _lilToonDissolveColor = color;

            foreach (var info in _runtimeMaterialInfos)
            {
                if (info.material == null || !info.material.HasProperty(LilDissolveColorID))
                    continue;

                info.material.SetColor(LilDissolveColorID, _lilToonDissolveColor);
            }
        }

        public void SetDissolveNoise(Texture noiseMask, float strength, Vector4 scrollRotate)
        {
            _lilToonDissolveNoiseMask = noiseMask;
            _lilToonDissolveNoiseStrength = Mathf.Max(0f, strength);
            _lilToonDissolveNoiseScrollRotate = scrollRotate;
            _overrideLilToonDissolveNoise = noiseMask != null;

            foreach (var info in _runtimeMaterialInfos)
            {
                if (info.material == null || !info.supportsLilToonDissolve)
                    continue;

                ApplyLilToonDissolveNoise(info.material);
            }
        }

        public void CompleteDissolve(bool destroyOnComplete = true, System.Action onComplete = null)
        {
            StopAllCoroutines();
            StopSurfaceDeathDissolve();

            if (_rendererInfos.Count > 0)
            {
                PrepareDissolveMaterials(assignToRenderers: true);
                SetDissolveAmount(1f);
            }

            if (!destroyOnComplete)
                RestoreOriginalMaterialsAndReleaseInstances();

            onComplete?.Invoke();
            if (destroyOnComplete) Destroy(gameObject);
        }

        private IEnumerator DissolveRoutine(bool destroyOnComplete, System.Action onComplete)
        {
            EnsureDissolveMaterialLoading();

            float waitTime = 0f;
            while (HasFallbackDissolveSlots() && _dissolveSourceMaterial == null)
            {
                waitTime += Time.unscaledDeltaTime;
                if (waitTime > 1.5f)
                {
                    if (!HasNativeDissolveSlots())
                    {
                        Debug.LogWarning("[DissolveController] DissolveMaterial 로드 지연/실패 — 즉시 파괴 처리.");
                        onComplete?.Invoke();
                        if (destroyOnComplete) Destroy(gameObject);
                        yield break;
                    }

                    Debug.LogWarning("[DissolveController] DissolveMaterial 로드 지연/실패 — 자체 지원 슬롯만 디졸브 처리.");
                    break;
                }
                yield return null;
            }

            if (!_isDissolvePrepared)
                PrepareDissolveMaterials(assignToRenderers: true);
            else
                ApplyPreparedMaterials();

            SetDissolveAmount(0f);

            float elapsed = 0f;
            while (elapsed < _dissolveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetDissolveAmount(Mathf.Clamp01(elapsed / _dissolveDuration));
                yield return null;
            }

            SetDissolveAmount(1f);

            if (!destroyOnComplete)
                RestoreOriginalMaterialsAndReleaseInstances();

            onComplete?.Invoke();
            if (destroyOnComplete) Destroy(gameObject);
        }

        private IEnumerator RevealRoutine(System.Action onComplete)
        {
            EnsureDissolveMaterialLoading();

            float waitTime = 0f;
            while (HasFallbackDissolveSlots() && _dissolveSourceMaterial == null)
            {
                waitTime += Time.unscaledDeltaTime;
                if (waitTime > 1.5f)
                {
                    if (!HasNativeDissolveSlots())
                    {
                        Debug.LogWarning("[DissolveController] DissolveMaterial 로드 지연/실패 — 즉시 노출 처리.");
                        ResetDissolve();
                        onComplete?.Invoke();
                        yield break;
                    }

                    Debug.LogWarning("[DissolveController] DissolveMaterial 로드 지연/실패 — 자체 지원 슬롯만 리빌 처리.");
                    break;
                }
                yield return null;
            }

            if (!_isDissolvePrepared)
                PrepareDissolveMaterials(assignToRenderers: false);
            RestoreOriginalSharedMaterials(enableRenderers: true);
            ApplyPreparedMaterials();
            SetDissolveAmount(1f);

            float elapsed = 0f;
            while (elapsed < _dissolveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetDissolveAmount(1f - Mathf.Clamp01(elapsed / _dissolveDuration));
                yield return null;
            }

            SetDissolveAmount(0f);
            RestoreOriginalMaterialsAndReleaseInstances();
            onComplete?.Invoke();
        }

        private void PrepareDissolveMaterials(bool assignToRenderers)
        { 
            RestoreOriginalSharedMaterials();

            ReleaseInstancedMaterials();
            _preparedMaterialSets.Clear();
            _isDissolvePrepared = false;
            GetGlobalLilToonRange(out float globalStartRange, out float globalEndRange);
            
            foreach (var info in _rendererInfos)
            {
                if (info.renderer == null) continue;

                var mats = new Material[info.slots.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    var slot = info.slots[i];
                    if (slot.originalMaterial == null)
                    {
                        mats[i] = null;
                        continue;
                    }

                    if (slot.supportsSurfaceDissolve)
                    {
                        mats[i] = slot.originalMaterial;
                        continue;
                    }

                    if (slot.surfaceVariant != null)
                    {
                        var surface = new Material(slot.originalMaterial);
                        DetachMaterialVariant(surface);
                        surface.shader = slot.surfaceVariant;
                        if (slot.surfaceVariant == _propSurfaceShader)
                        {
                            surface.SetFloat("_AlphaClip", 1f);
                            surface.EnableKeyword("_ALPHATEST_ON");
                        }
                        mats[i] = surface;
                        _instancedMaterials.Add(surface);
                        continue;
                    }

                    // 얼굴 스텐실에 곱하는 그림자를 불투명 메시로 바꾸면 앞머리가 한 겹 더 생긴다.
                    if (slot.isProjectedShadow)
                    {
                        var shadow = new Material(slot.originalMaterial);
                        DetachMaterialVariant(shadow);
                        mats[i] = shadow;
                        _instancedMaterials.Add(shadow);
                        _runtimeMaterialInfos.Add(new RuntimeMaterialInfo { material = shadow, isProjectedShadow = true });
                        continue;
                    }

                    Material instance = slot.supportsLilToonDissolve
                        ? CreateLilToonDissolveInstance(slot)
                        : CreateFallbackDissolveInstance(slot);

                    if (instance == null)
                    {
                        mats[i] = slot.originalMaterial;
                        continue;
                    }

                    mats[i] = instance;
                    _instancedMaterials.Add(instance);
                    GetLilToonRange(info.renderer, globalStartRange, globalEndRange, out float startRange, out float endRange, out Vector4 dissolvePosition, out float blur);
                    if (slot.supportsLilToonDissolve)
                        SetLilToonDissolve(instance, startRange, dissolvePosition, blur);

                    _runtimeMaterialInfos.Add(new RuntimeMaterialInfo
                    {
                        material = instance,
                        supportsLilToonDissolve = slot.supportsLilToonDissolve,
                        lilToonDissolvePosition = dissolvePosition,
                        lilToonStartRange = startRange,
                        lilToonEndRange = endRange,
                        lilToonBlur = blur
                    });
                }

                _preparedMaterialSets[info.renderer] = mats;
            }

            if (assignToRenderers)
                ApplyPreparedMaterials();

            _isDissolvePrepared = !HasFallbackDissolveSlots() || _dissolveSourceMaterial != null;
        }

        private void ApplyPreparedMaterials()
        {
            foreach (var pair in _preparedMaterialSets)
            {
                if (pair.Key != null && pair.Value != null)
                    pair.Key.sharedMaterials = pair.Value;
            }

            // 혼합 재질은 지원 슬롯의 표면을 유지하고 나머지 슬롯만 교체한다.
            if (TryGetSurfaceDeathBounds(out var bounds, requireAll: false))
            {
                _surfaceProperties ??= new MaterialPropertyBlock();
                _surfaceDissolve = new Vector4(0f, bounds.min.y, 1f / Mathf.Max(bounds.size.y, 0.01f), 0f);
                _surfaceDissolveActive = true;
            }
        }

        private void RestoreOriginalSharedMaterials(bool enableRenderers = false)
        {
            foreach (var info in _rendererInfos)
            {
                if (info.renderer == null) continue;

                if (enableRenderers)
                    info.renderer.enabled = true;

                if (info.originalSharedMaterials != null)
                    info.renderer.sharedMaterials = info.originalSharedMaterials;
            }
        }

        private void RestoreOriginalMaterialsAndReleaseInstances()
        {
            if (_surfaceDissolveActive)
            {
                SetSurfaceDissolveProgress(0f);
                _surfaceDissolveActive = false;
            }
            RestoreOriginalSharedMaterials();
            ReleaseInstancedMaterials();
            _preparedMaterialSets.Clear();
            _isDissolvePrepared = false;
        }

        private void ReleaseInstancedMaterials()
        {
            foreach (var mat in _instancedMaterials)
                if (mat != null) Destroy(mat);

            _instancedMaterials.Clear();
            _runtimeMaterialInfos.Clear();
        }

        private void SetDissolveAmount(float amount)
        {
            DissolveAmount = amount;
            if (_surfaceDissolveActive)
                SetSurfaceDissolveProgress(amount);

            foreach (var info in _runtimeMaterialInfos)
            {
                if (info.material == null) continue;

                if (info.isProjectedShadow)
                {
                    info.material.SetFloat(InvisibleID, amount >= 1f ? 1f : 0f);
                }
                else if (info.supportsLilToonDissolve)
                {
                    float lilToonRange = Mathf.Lerp(info.lilToonStartRange, info.lilToonEndRange, amount);
                    SetLilToonDissolve(info.material, lilToonRange, info.lilToonDissolvePosition, info.lilToonBlur);
                }
                else if (info.material.HasProperty(DissolveAmountID))
                {
                    info.material.SetFloat(DissolveAmountID, amount);
                }
            }
        }

        private Material CreateLilToonDissolveInstance(MaterialSlotInfo slot)
        {
            if (!_useLilToonDissolve || slot.originalMaterial == null)
                return null;

            var instance = new Material(slot.originalMaterial);
            DetachMaterialVariant(instance);
            if (_forceLilToonCutout)
                ConvertLilToonInstanceToCutout(instance, slot.originalMaterial);

            // 디졸브 키워드는 인스턴스 수명 동안 불변이므로 생성 시 1회만 활성화한다.
            EnableLilToonDissolveKeyword(instance);

            if (instance.HasProperty(LilDissolveColorID))
                instance.SetColor(LilDissolveColorID, _lilToonDissolveColor);
            ApplyLilToonDissolveNoise(instance);

            return instance;
        }

        private void GetGlobalLilToonRange(out float startRange, out float endRange)
        {
            startRange = _lilToonStartRange;
            endRange = _lilToonEndRange;
            if (!_useRendererBoundsRange)
                return;

            Vector3 axis = GetDissolveAxis();
            Vector3 extentAxis = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            float min = float.PositiveInfinity;
            float max = float.NegativeInfinity;
            foreach (var info in _rendererInfos)
            {
                if (info.renderer == null)
                    continue;

                Bounds bounds = info.renderer.bounds;
                float center = Vector3.Dot(bounds.center, axis);
                float extent = Vector3.Dot(bounds.extents, extentAxis);
                min = Mathf.Min(min, center - extent);
                max = Mathf.Max(max, center + extent);
            }

            if (min >= max)
                return;

            float padding = Mathf.Max(0f, _lilToonRangePadding + _lilToonBlur);
            startRange = min - padding;
            endRange = max + padding;
        }

        private Vector3 GetDissolveAxis()
        {
            Vector3 direction = _lilToonDissolvePosition;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up;
        }

        private void GetLilToonRange(Renderer renderer, float globalStartRange, float globalEndRange,
            out float startRange, out float endRange, out Vector4 dissolvePosition, out float blur)
        {
            startRange = _lilToonStartRange;
            endRange = _lilToonEndRange;
            dissolvePosition = _lilToonDissolvePosition;
            blur = _lilToonBlur;
            if (!_useRendererBoundsRange || renderer == null)
                return;

            // 스키닝 후 정점은 루트 본 기준이다. 장비와 몸체에 같은 월드 절단면을 투영한다.
            Matrix4x4 matrix = renderer is SkinnedMeshRenderer skin && skin.rootBone != null
                ? skin.rootBone.localToWorldMatrix
                : renderer.localToWorldMatrix;
            Vector3 axis = GetDissolveAxis();
            Vector3 normal = matrix.transpose.MultiplyVector(axis);
            float scale = normal.magnitude;
            if (scale <= 0.000001f)
                return;

            float offset = Vector3.Dot(matrix.GetColumn(3), axis);
            dissolvePosition = normal / scale;
            dissolvePosition.w = _lilToonDissolvePosition.w;
            startRange = (globalStartRange - offset) / scale;
            endRange = (globalEndRange - offset) / scale;
            blur = Mathf.Max(0.000001f, _lilToonBlur / scale);
        }

        private void SetLilToonDissolve(Material material, float range, Vector4 dissolvePosition, float blur)
        {
            // 키워드 활성화는 머티리얼 인스턴스 생성 시 1회만 수행한다(CreateLilToonDissolveInstance).
            // 이 메서드는 디졸브 진행 중 매 프레임 호출되므로 여기서 키워드를 만지면 헛수고가 반복된다.
            if (!material.HasProperty(LilDissolveParamsID))
            {
                int materialId = material.GetInstanceID();
                if (_reportedMissingLilToonDissolveProperty.Add(materialId))
                    Debug.LogWarning($"[DissolveController] lilToon 디졸브 프로퍼티가 없습니다. material={material.name}, shader={material.shader?.name}");
                return;
            }

            material.SetVector(LilDissolveParamsID, new Vector4(
                _lilToonDissolveMode,
                _lilToonDissolveShape,
                range,
                blur));

            if (material.HasProperty(LilDissolvePosID))
                material.SetVector(LilDissolvePosID, dissolvePosition);
        }

        private static void EnableLilToonDissolveKeyword(Material material)
        {
            if (material == null)
                return;

#if UNITY_2021_2_OR_NEWER
            // lilToon 디졸브는 _DissolveParams 벡터만으로 동작하며 별도 로컬 키워드를 쓰지 않는다.
            // 셰이더 키워드 공간에 실제로 존재하는 키워드만 켠다. 존재하지 않는 키워드로
            // LocalKeyword를 생성하면 Unity 6에서 "doesn't exist in the shader" 에러가 매 프레임 발생한다.
            var shader = material.shader;
            if (shader == null)
                return;

            foreach (var keyword in shader.keywordSpace.keywords)
            {
                if (keyword.name != LilDissolveKeyword)
                    continue;

                material.SetKeyword(keyword, true);
                break;
            }
#else
            material.EnableKeyword(LilDissolveKeyword);
#endif
        }

        private void ApplyLilToonDissolveNoise(Material material)
        {
            if (material == null)
                return;

            // 마스크가 없으면 Multi의 기본 샘플이 작은 장비 전체의 절단면을 밀어낸다.
            if (!_overrideLilToonDissolveNoise)
            {
                if (material.HasProperty(LilDissolveNoiseStrengthID) &&
                    (!material.HasTexture(LilDissolveNoiseMaskID) || material.GetTexture(LilDissolveNoiseMaskID) == null))
                    material.SetFloat(LilDissolveNoiseStrengthID, 0f);
                return;
            }

            if (material.HasProperty(LilDissolveNoiseMaskID))
                material.SetTexture(LilDissolveNoiseMaskID, _lilToonDissolveNoiseMask);

            if (material.HasProperty(LilDissolveNoiseStrengthID))
                material.SetFloat(LilDissolveNoiseStrengthID, _lilToonDissolveNoiseStrength);

            if (material.HasProperty(LilDissolveNoiseMaskScrollRotateID))
                material.SetVector(LilDissolveNoiseMaskScrollRotateID, _lilToonDissolveNoiseScrollRotate);
        }

        private Material CreateFallbackDissolveInstance(MaterialSlotInfo slot)
        {
            if (_dissolveSourceMaterial == null)
                return null;

            var instance = new Material(_dissolveSourceMaterial);
            var source = slot.originalMaterial;
            int map = source.HasTexture(BaseMapID) && source.GetTexture(BaseMapID) != null ? BaseMapID
                : source.HasTexture(ColorMapID) ? ColorMapID : MainTexID;
            if (source.HasTexture(map) && instance.HasTexture(BaseMapID))
            {
                instance.SetTexture(BaseMapID, source.GetTexture(map));
                instance.SetTextureScale(BaseMapID, source.GetTextureScale(map));
                instance.SetTextureOffset(BaseMapID, source.GetTextureOffset(map));
            }

            int tint = source.HasColor(BaseColorID) ? BaseColorID : source.HasColor(ColorID) ? ColorID : BaseID;
            if (source.HasColor(tint) && instance.HasColor(BaseColorID))
                instance.SetColor(BaseColorID, source.GetColor(tint));

            if (instance.HasProperty(LilDissolveColorID))
                instance.SetColor(LilDissolveColorID, _lilToonDissolveColor);

            return instance;
        }

        private void ConvertLilToonInstanceToCutout(Material material, Material sourceMaterial)
        {
            if (material == null)
                return;

            if (TryGetProfileRule(sourceMaterial, out var rule))
            {
                if (!rule.keepSourceShader && rule.cutoutShader != null)
                    material.shader = rule.cutoutShader;

                ApplyCutoutRenderState(material, rule.transparentMode);
                return;
            }

            // 이미 알파 처리가 있는 변형은 원래의 블렌딩과 외곽선을 유지한다.
            string shaderName = sourceMaterial.shader.name;
            if (shaderName.Contains("Cutout") || shaderName.Contains("Transparent"))
                return;

            // Multi는 원래 셰이더의 키워드로 전환한다. 불투명 재질의 텍스처 알파는
            // 별도 마스크 데이터일 수 있어 디졸브 전의 불투명도를 먼저 복원한다.
            if (shaderName == "_lil/lilToonMulti" || shaderName == "Hidden/lilToonMultiOutline")
            {
                if (material.GetFloat(TransparentModeID) == 0f)
                {
                    ApplyCutoutRenderState(material, _fallbackTransparentMode);
                    material.DisableKeyword("UNITY_UI_CLIP_RECT");
                    material.EnableKeyword("UNITY_UI_ALPHACLIP");
                    material.EnableKeyword("_COLOROVERLAY_ON");
                    KeepOpaqueAlpha(material);
                }
                return;
            }

            Shader cutoutShader = ResolveLilToonCutoutShader(sourceMaterial);
            if (cutoutShader != null)
                material.shader = cutoutShader;

            ApplyCutoutRenderState(material, _fallbackTransparentMode);
            if (shaderName == "lilToon")
                KeepOpaqueAlpha(material);
        }

        private static void KeepOpaqueAlpha(Material material)
        {
            material.SetFloat("_AlphaMaskMode", 1f);
            material.SetFloat("_AlphaMaskScale", 0f);
            material.SetFloat("_AlphaMaskValue", 1f);
        }

        private bool TryGetProfileRule(Material material, out LilToonDissolveShaderConversionProfile.ShaderConversionRule rule)
        {
            rule = null;
            if (_lilToonShaderConversionProfile == null || material == null)
                return false;

            foreach (var current in EnumerateMaterialAndParents(material))
            {
                if (current == null || current.shader == null)
                    continue;

                if (_lilToonShaderConversionProfile.TryGetRule(current.shader, out rule))
                    return true;
            }

            return false;
        }

        private Shader ResolveLilToonCutoutShader(Material material)
        {
            foreach (var current in EnumerateMaterialAndParents(material))
            {
                Shader shader = ResolveLilToonCutoutShaderFromSource(current.shader);
                if (shader != null)
                    return shader;
            }

            return null;
        }

        private Shader ResolveLilToonCutoutShaderFromSource(Shader sourceShader)
        {
            if (sourceShader == null)
                return null;

            string sourceName = sourceShader.name;
            if (string.IsNullOrEmpty(sourceName))
                return null;

            if (sourceName == "lilToon")
                return ResolveRuntimeLilToonCutoutShader();

            if (!sourceName.Contains("lilToon"))
                return ResolveRuntimeLilToonCutoutShader();

            if (sourceName.Contains("Cutout"))
                return sourceShader;

            string cutoutName = sourceName;
            cutoutName = cutoutName.Replace("TwoPassTransparent", "Cutout");
            cutoutName = cutoutName.Replace("OnePassTransparent", "Cutout");
            cutoutName = cutoutName.Replace("Transparent", "Cutout");

            if (cutoutName != sourceName)
            {
                Shader convertedCutoutShader = Shader.Find(cutoutName);
                if (convertedCutoutShader != null)
                    return convertedCutoutShader;
            }

            if (sourceName.EndsWith("Outline"))
            {
                Shader outlineCutoutShader = Shader.Find(sourceName.Replace("Outline", "CutoutOutline"));
                if (outlineCutoutShader != null)
                    return outlineCutoutShader;

                outlineCutoutShader = Shader.Find(LilToonCutoutOutlineShaderName);
                if (outlineCutoutShader != null)
                    return outlineCutoutShader;
            }

            Shader namedCutoutShader = Shader.Find($"{sourceName}Cutout");
            if (namedCutoutShader != null)
                return namedCutoutShader;

            return ResolveRuntimeLilToonCutoutShader();
        }

        private static Shader ResolveRuntimeLilToonCutoutShader()
        {
            if (_lilToonCutoutShader != null)
                return _lilToonCutoutShader;

            _lilToonCutoutShader = Shader.Find(LilToonCutoutShaderName);
            if (_lilToonCutoutShader != null)
                return _lilToonCutoutShader;

            var keepAliveMaterial = Resources.Load<Material>(LilToonDissolveKeepAliveResourcePath);
            if (keepAliveMaterial != null)
                _lilToonCutoutShader = keepAliveMaterial.shader;

            if (_lilToonCutoutShader == null && !_reportedMissingLilToonCutoutShader)
            {
                _reportedMissingLilToonCutoutShader = true;
                Debug.LogWarning($"[DissolveController] lilToon Cutout 셰이더를 찾을 수 없습니다. shader={LilToonCutoutShaderName}, resource={LilToonDissolveKeepAliveResourcePath}");
            }

            return _lilToonCutoutShader;
        }

        private void ApplyCutoutRenderState(Material material, float transparentMode)
        {
            if (material.HasProperty(TransparentModeID))
                material.SetFloat(TransparentModeID, transparentMode);

            if (material.HasProperty(CutoffID) && material.GetFloat(CutoffID) <= 0f)
                material.SetFloat(CutoffID, _fallbackCutoff);

            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)_cutoutRenderQueue;

            if (material.HasProperty(SrcBlendID))
                material.SetInt(SrcBlendID, (int)UnityEngine.Rendering.BlendMode.One);
            if (material.HasProperty(DstBlendID))
                material.SetInt(DstBlendID, (int)UnityEngine.Rendering.BlendMode.Zero);
            if (material.HasProperty(AlphaToMaskID))
                material.SetInt(AlphaToMaskID, 1);
            if (material.HasProperty(ZWriteID))
                material.SetInt(ZWriteID, 1);
        }

        private bool HasFallbackDissolveSlots()
        {
            foreach (var info in _rendererInfos)
            {
                if (info.slots == null) continue;
                foreach (var slot in info.slots)
                {
                    if (slot.originalMaterial != null && !slot.isProjectedShadow && slot.surfaceVariant == null &&
                        !slot.supportsSurfaceDissolve && !slot.supportsLilToonDissolve)
                        return true;
                }
            }

            return false;
        }

        private bool HasNativeDissolveSlots()
        {
            foreach (var info in _rendererInfos)
            {
                if (info.slots == null) continue;
                foreach (var slot in info.slots)
                {
                    if (slot.originalMaterial != null && (slot.surfaceVariant != null ||
                        slot.supportsSurfaceDissolve || slot.supportsLilToonDissolve))
                        return true;
                }
            }

            return false;
        }

        private bool IsLilToonDissolveMaterial(Material material)
        {
            if (!_useLilToonDissolve || material == null)
                return false;

            foreach (var current in EnumerateMaterialAndParents(material))
            {
                if (current != null && current.HasProperty(LilDissolveParamsID))
                    return true;
            }

            return false;
        }

        private static IEnumerable<Material> EnumerateMaterialAndParents(Material material)
        {
            var visited = new HashSet<Material>();
            var current = material;
            while (current != null && visited.Add(current))
            {
                yield return current;
                current = GetMaterialParent(current);
            }
        }

        private static Material GetMaterialParent(Material material)
        {
            if (material == null || MaterialParentProperty == null || !MaterialParentProperty.CanRead)
                return null;

            return MaterialParentProperty.GetValue(material) as Material;
        }

        private static void DetachMaterialVariant(Material material)
        {
            if (material == null || MaterialParentProperty == null || !MaterialParentProperty.CanWrite)
                return;

            if (GetMaterialParent(material) != null)
                MaterialParentProperty.SetValue(material, null);
        }
        
    }
}
