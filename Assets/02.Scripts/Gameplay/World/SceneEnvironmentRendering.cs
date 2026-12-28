using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using MagicaCloth2;
using UnityEngine.Rendering.Universal;
#endif

namespace UPlayGround.Gameplay.World
{
    /// <summary>활성 월드 씬의 렌더 파이프라인과 하늘을 적용하고 소유권 해제 시 복원한다.</summary>
    [DisallowMultipleComponent]
    public sealed partial class SceneEnvironmentRendering : MonoBehaviour
    {
        [SerializeField] private RenderPipelineAsset _renderPipeline;
        [SerializeField] private Material _skySource;
        [SerializeField, Range(0f, 5f)] private float _atmosphereThickness = 1f;
        [Tooltip("하늘의 태양 방향. 비우면 씬의 RenderSettings.sun을 사용한다.")]
        [SerializeField] private Light _sunLight;

#if UNITY_EDITOR
        [SerializeField, Min(0), Tooltip("에디터 Play의 내부 3D 렌더 높이 상한. 0이면 렌더 프로필을 따른다.")]
        private int _editorMaxRenderHeight;
        [SerializeField, Range(0f, 20f), Tooltip("에디터 렌더 높이 제한이 적용될 때 GPU Resident Drawer가 생략할 작은 메시의 화면 비율(%). 0은 원본 유지.")]
        private float _editorSmallMeshScreenPercentage;
        [SerializeField, Range(0, 5), Tooltip("에디터 렌더 높이 제한이 적용될 때 프레임당 옷감 계산 횟수 상한. 0은 원본 유지.")]
        private int _editorMaxClothSteps;
        [SerializeField, Min(0), Tooltip("에디터 렌더 높이 제한이 적용될 때 배경 묶음을 표시할 거리(m). 0이면 제한하지 않는다.")]
        private float _editorSceneryDistance;
        [SerializeField, Min(0), Tooltip("에디터 배경 최적화 중 씬에 배치된 옷감의 최대 계산 거리(m). 0이면 원본 유지.")]
        private float _editorSceneryClothDistance;
        [NonSerialized] private int _previousClothSteps;
        [NonSerialized] private int _appliedClothSteps;
        [NonSerialized] private UniversalRenderPipelineAsset _editorPipeline;
        [NonSerialized] private float _previousRenderScale;
        [NonSerialized] private float _previousSmallMesh;
        [NonSerialized] private int _previousMsaa;
        [NonSerialized] private float _profileScale;
        [NonSerialized] private float _profileSmallMesh;
#endif

        private static SceneEnvironmentRendering _owner;
        private static readonly int AtmosphereThicknessId = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int SunDirectionId = Shader.PropertyToID("_SunDirection");
        private static readonly int SunVisibilityId = Shader.PropertyToID("_SunVisibility");
        [NonSerialized] private RenderPipelineAsset _previousPipeline;
        [NonSerialized] private RenderPipelineAsset _appliedPipeline;
        [NonSerialized] private Material _previousSky;
        [NonSerialized] private Material _runtimeSky;
        [NonSerialized] private bool _hasOwnership;
        [NonSerialized] private Light _boundSun;
        [NonSerialized] private bool _hasSunParameters;

        /// <summary>이 씬이 명시한 렌더 설정을 현재 소유하는지 반환한다.</summary>
        public bool HasRenderingOwnership => _hasOwnership;

        /// <summary>낮밤 조명이 선택한 태양과 하늘 원반의 방향을 일치시킨다.</summary>
        public void BindSunLight(Light sun)
        {
            if (_boundSun != sun)
            {
                ReleaseCloudShadowLight();
                _boundSun = sun;
                CacheCloudShadowLightData();
            }
            _sunLight = sun;
            ApplySunDirection();
        }

        private void OnEnable()
        {
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            RefreshRendering();
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            RestoreRendering();
        }

        private void OnActiveSceneChanged(Scene previous, Scene current) => RefreshRendering();

        /// <summary>활성 씬에서만 직렬화된 환경 설정을 런타임에 적용한다.</summary>
        public void RefreshRendering()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || gameObject.scene != SceneManager.GetActiveScene())
            {
                RestoreRendering();
                return;
            }

            if (_hasOwnership || (_renderPipeline == null && _skySource == null))
                return;

            if (_owner != null)
                _owner.RestoreRendering();

            _previousPipeline = QualitySettings.renderPipeline;
            _previousSky = RenderSettings.skybox;
            _owner = this;
            _hasOwnership = true;
            try
            {
                ApplyRenderPipeline();
                if (_skySource == null)
                    return;

                // 공유 재질과 씬 직렬화를 바꾸지 않고 이 월드의 하늘에만 적용한다.
                _runtimeSky = new Material(_skySource) { name = _skySource.name + " (Scene Runtime)", hideFlags = HideFlags.HideAndDontSave };
                if (_runtimeSky.HasProperty(AtmosphereThicknessId))
                    _runtimeSky.SetFloat(AtmosphereThicknessId, _atmosphereThickness);
                _boundSun = _sunLight != null ? _sunLight : RenderSettings.sun;
                CacheCloudShadowLightData();
                _hasSunParameters = _runtimeSky.HasProperty(SunDirectionId) && _runtimeSky.HasProperty(SunVisibilityId);
                RenderSettings.skybox = _runtimeSky;
                ApplySunDirection();
                InitializeRegionalSky();
                ApplyCelestialState();
                RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            }
            catch
            {
                RestoreRendering();
                throw;
            }
        }

        private void ApplyRenderPipeline()
        {
            if (_renderPipeline == null)
                return;

#if UNITY_EDITOR
            // URP 에셋을 교체하면 VFX Graph가 프로젝트 전체 효과를 다시 임포트한다.
            // 같은 렌더러를 쓰는 월드는 활성 에셋의 품질 값만 빌려 쓰고 해제 시 복원한다.
            if (_renderPipeline is UniversalRenderPipelineAsset source &&
                GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset active &&
                UsesSameRenderers(active, source))
            {
                _previousRenderScale = active.renderScale;
                _previousSmallMesh = active.smallMeshScreenPercentage;
                _previousMsaa = active.msaaSampleCount;
                _profileScale = source.renderScale;
                _profileSmallMesh = source.smallMeshScreenPercentage;
                _editorPipeline = active;
                active.msaaSampleCount = source.msaaSampleCount;
                UpdateEditorRenderScale();
                return;
            }
#endif
            _appliedPipeline = _renderPipeline;
#if UNITY_EDITOR
            if (_editorMaxRenderHeight > 0 && _renderPipeline is UniversalRenderPipelineAsset other)
            {
                _editorPipeline = Instantiate(other);
                _editorPipeline.hideFlags = HideFlags.HideAndDontSave;
                _appliedPipeline = _editorPipeline;
                _profileScale = other.renderScale;
                _profileSmallMesh = other.smallMeshScreenPercentage;
                UpdateEditorRenderScale();
            }
#endif
            QualitySettings.renderPipeline = _appliedPipeline;
        }

#if UNITY_EDITOR
        private static bool UsesSameRenderers(UniversalRenderPipelineAsset active, UniversalRenderPipelineAsset source)
        {
            var a = active.rendererDataList;
            var b = source.rendererDataList;
            if (a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }

        private void LateUpdate() => UpdateEditorRenderScale();

        private void UpdateEditorRenderScale()
        {
            if (_editorPipeline == null)
                return;

            float scale = _editorMaxRenderHeight > 0 && Screen.height > 0
                ? Mathf.Clamp((float)_editorMaxRenderHeight / Screen.height,
                    UniversalRenderPipeline.minRenderScale, _profileScale)
                : _profileScale;
            if (!Mathf.Approximately(_editorPipeline.renderScale, scale))
                _editorPipeline.renderScale = scale;
            float threshold = scale < _profileScale
                ? Mathf.Max(_profileSmallMesh, _editorSmallMeshScreenPercentage)
                : _profileSmallMesh;
            if (!Mathf.Approximately(_editorPipeline.smallMeshScreenPercentage, threshold))
                _editorPipeline.smallMeshScreenPercentage = threshold;
            UpdateEditorClothLimit(scale < _profileScale ? _editorMaxClothSteps : 0);
            UpdateEditorScenery(scale < _profileScale ? _editorSceneryDistance : 0f);
        }

        // 시뮬레이션 간격은 유지하고 느린 프레임에 누적된 계산만 제한한다.
        private void UpdateEditorClothLimit(int limit)
        {
            if (limit == _appliedClothSteps) return;
            if (MagicaManager.IsPlaying())
            {
                int current = MagicaManager.GetMaxSimulationCountPerFrame();
                if (_appliedClothSteps > 0 && current == _appliedClothSteps)
                {
                    MagicaManager.SetMaxSimulationCountPerFrame(_previousClothSteps);
                    current = _previousClothSteps;
                }
                if (limit > 0 && limit < current)
                {
                    _previousClothSteps = current;
                    MagicaManager.SetMaxSimulationCountPerFrame(limit);
                    _appliedClothSteps = limit;
                    return;
                }
            }
            _appliedClothSteps = 0;
        }
#endif

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (_owner == this && RenderSettings.skybox == _runtimeSky)
            {
                ApplySunDirection();
                ApplyRegionalSky();
                ApplyCelestialState();
                ApplyGroundCloudShadow();
            }
            else
                ReleaseCloudShadowLight();
        }

        private void ApplySunDirection()
        {
            if (!_hasSunParameters || _runtimeSky == null)
                return;

            if (_boundSun == null)
            {
                _runtimeSky.SetVector(SunDirectionId, new Vector4(0f, 1f, 0f, 0f));
                _runtimeSky.SetFloat(SunVisibilityId, 0f);
                return;
            }

            Vector3 direction = -_boundSun.transform.forward;
            _runtimeSky.SetVector(SunDirectionId, new Vector4(direction.x, direction.y, direction.z, 1f));
            // 조명 비활성화 임계값에 닿기 전에 원반과 광륜을 먼저 감쇠한다.
            float visibility = Mathf.InverseLerp(WorldLightingController.MinLightIntensity, 0.08f, _boundSun.intensity);
            _runtimeSky.SetFloat(SunVisibilityId, _boundSun.isActiveAndEnabled ? Mathf.SmoothStep(0, 1, visibility) : 0);
        }

        /// <summary>이 컴포넌트가 소유한 전역 설정만 복원하고 런타임 하늘을 해제한다.</summary>
        public void RestoreRendering()
        {
            if (!_hasOwnership)
                return;

            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RestoreGroundCloudShadow();
            if (_owner == this)
            {
                RestoreRegionalSky();
                if (_appliedPipeline != null && QualitySettings.renderPipeline == _appliedPipeline)
                    QualitySettings.renderPipeline = _previousPipeline;
                // 씬 전환으로 이미 새 RenderSettings가 설치됐으면 이전 하늘을 덮지 않는다.
                if (_runtimeSky != null && RenderSettings.skybox == _runtimeSky)
                    RenderSettings.skybox = _previousSky;
                _owner = null;
            }

            if (_runtimeSky != null)
            {
                if (Application.isPlaying)
                    Destroy(_runtimeSky);
                else
                    DestroyImmediate(_runtimeSky);
            }
            _runtimeSky = null;
            _previousSky = null;
#if UNITY_EDITOR
            UpdateEditorClothLimit(0);
            RestoreEditorScenery();
            if (_editorPipeline != null)
            {
                if (_appliedPipeline == _editorPipeline)
                {
                    if (Application.isPlaying)
                        Destroy(_editorPipeline);
                    else
                        DestroyImmediate(_editorPipeline);
                }
                else
                {
                    _editorPipeline.renderScale = _previousRenderScale;
                    _editorPipeline.msaaSampleCount = _previousMsaa;
                    _editorPipeline.smallMeshScreenPercentage = _previousSmallMesh;
                }
                _editorPipeline = null;
            }
#endif
            _previousPipeline = null;
            _appliedPipeline = null;
            _boundSun = null;
            _hasSunParameters = false;
            _hasOwnership = false;
        }
    }
}
