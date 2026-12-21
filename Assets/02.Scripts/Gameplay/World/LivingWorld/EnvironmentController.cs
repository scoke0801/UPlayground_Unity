using System;
using UnityEngine;
using UPlayGround.Manager;
using UPlayGround.UI;
using UPlayGround.Gameplay.World.ReactiveEnvironment;

namespace UPlayGround.Gameplay.World.LivingWorld
{
    /// <summary>맵 시간표의 단일 생산자. 퀘스트·물길·저장 사실을 작성하지 않는다.</summary>
    public sealed class EnvironmentController : MonoBehaviour, IUIWeatherService
    {
        [SerializeField] private string _mapId;
        [SerializeField] private TextAsset _profile;
        [SerializeField] private UPlayGround.Data.ReactiveEnvironment.EnvironmentLightningProfileSO _lightningProfile;
        private EnvironmentSchedule _schedule;
        [SerializeField] private EnvironmentEffects _effects;
        [SerializeField] private Transform _observer;
        private Transform _regionObserver;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN)
        public Transform FilmObserver { get; set; }
        private Transform ViewObserver => FilmObserver ? FilmObserver : _observer;
        private Transform RegionObserver => FilmObserver ? FilmObserver : _regionObserver;
#else
        private Transform ViewObserver => _observer;
        private Transform RegionObserver => _regionObserver;
#endif
        private EnvironmentSchedule.PrecipitationRegion _region;
        private EnvironmentSchedule.Sample _scheduledWeather;
        [SerializeField] private Transform _rainAnchor;
        [SerializeField] private Vector3 _rainOffset = new(0, 6, 0);
        [SerializeField] private Texture _windNoise;
        [SerializeField] private Transform _vegetationRoot;
        [Tooltip("날씨 바람을 적용할 풀·초화 머티리얼만 지정합니다. 나무는 제외합니다.")]
        [SerializeField] private Material[] _windMaterials = Array.Empty<Material>();
        [SerializeField, Min(0)] private float _materialWindStrength = 2;
        private readonly EnvironmentVegetationWind _materialWind = new();
        [SerializeField, Min(0)] private float _vegetationStrength = 1;
        [SerializeField, Min(0)] private float _vegetationSpeed = 1;
        [SerializeField, Min(0.01f)] private float _vegetationScale = 1;
        [SerializeField, Min(0)] private float _vegetationJitter = 0.2f;
        [SerializeField, Range(0, 1)] private float _overcastLightMultiplier = 0.75f;
        [SerializeField, Range(-1, 0)] private float _overcastExposure = -0.1f;
        [SerializeField, Range(0, 1)] private float _rainCloudLightMultiplier = 0.55f;
        [SerializeField, Range(-1, 0)] private float _rainCloudExposure = -0.25f;
        private readonly EnvironmentShaderState _shaderState = new();
        private bool _hasOwnership, _hasFocus;
        private long _publishedMinute = -1;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN)
        private bool _hasWeatherPreview;
        private EnvironmentSchedule.Sample _weatherPreview;

        /// <summary>에셋을 바꾸지 않고 미리보기와 개발용 촬영에 사용할 날씨를 적용한다.</summary>
        public void SetWeatherPreview(EnvironmentSchedule.Sample sample)
        {
            if (_schedule == null) return;
            _weatherPreview = sample;
            _weatherPreview.Rain = Mathf.Clamp01(sample.Rain);
            _weatherPreview.Snow = Mathf.Clamp01(sample.Snow);
            _weatherPreview.Storm = Mathf.Clamp01(sample.Storm);
            _weatherPreview.Cloud = Mathf.Clamp01(sample.Cloud);
            _weatherPreview.Wetness = Mathf.Clamp01(sample.Wetness);
            _weatherPreview.SurfaceDeposit = Mathf.Max(_weatherPreview.Rain, _weatherPreview.Snow);
            _weatherPreview.Wind = Vector2.ClampMagnitude(sample.Wind, 1);
            _weatherPreview.RainCloud = Mathf.Max(Mathf.Clamp01(sample.RainCloud),
                Mathf.SmoothStep(0, 1, Mathf.Clamp01(
                    Mathf.Max(_weatherPreview.Rain, _weatherPreview.Storm) / _schedule.rainCloudFullIntensity)));
            _weatherPreview.Cloud = Mathf.Max(_weatherPreview.Cloud,
                _weatherPreview.RainCloud * _schedule.rainCloudCoverage);
            _hasWeatherPreview = true;
        }

        public bool FilmSkyLightning(Vector3 cameraPosition, Vector3 direction)
        {
            if (!_hasWeatherPreview || !IsReady || !_effects || Current.Storm <= 0) return false;
            _effects.FilmStrike(cameraPosition, direction, Current.Storm);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>명시적인 실제 낙뢰 시험은 정규 첫 표면·입력 경로를 사용한다.</summary>
        public bool TryRequestLightningAt(Vector3 worldPosition, out UPlayGround.Data.Save.EnvironmentLightningStrike strike)
        {
            strike = default;
            if (!Application.isPlaying || _lightningProfile == null
                || !Services.TryGet<IEnvironmentLightningService>(out var lightning)
                || !Services.TryGet<IGameTimeService>(out var time)) return false;
            Vector3 source = WorldCoordinates.ToSource(_mapId, worldPosition);
            if (HasRegionalPrecipitation && (Current.Rain <= 0
                || _schedule.ResolveRegion(source) != EnvironmentSchedule.PrecipitationRegion.Rain)) return false;
            for (int i = 0; i < _lightningProfile.areas.Length; i++)
            {
                var bounds = _lightningProfile.areas[i].sourceBounds;
                source.y = bounds.max.y;
                if (!bounds.Contains(source)) continue;
                if (!lightning.TryRequestLightning(_mapId, _lightningProfile, i, source,
                    (double)time.CurrentDay * 1440 + time.MinuteOfDay, out strike)) return false;
                if (_effects != null)
                {
                    _effects.SetWorldLightning(true);
                    _effects.PresentLightning(strike, _observer != null ? _observer.position : strike.Point, 1f);
                    _effects.PresentLightningContact(strike, _lightningProfile);
                }
                return true;
            }
            return false;
        }

        /// <summary>시간표를 다시 사용하고 남은 미리보기 섬광과 천둥을 정리한다.</summary>
#endif
        public void ClearWeatherPreview()
        {
            _hasWeatherPreview = false;
            if (_effects != null) _effects.StopEffects();
        }
#endif

        public UPlayGround.Data.ReactiveEnvironment.EnvironmentLightningProfileSO LightningProfile => _lightningProfile;
        public string MapId => _mapId;
        public int ProfileVersion => _schedule != null ? _schedule.version : 0;
        public bool IsReady { get; private set; }
        public uint Revision { get; private set; }
        public EnvironmentSchedule.Sample Current { get; private set; }
        [NonSerialized] private uint _rainBatchEpoch;
        [NonSerialized] private float _rainBatchValue;

        /// <summary>같은 강수 스텝의 날씨는 생산자에서 한 번만 읽는다.</summary>
        internal float ReadRainForBatch(uint epoch, Vector3 position)
            => ResolveRainAt(GetBatchRain(epoch), position);

        // 건조하거나 지역 구분이 없는 날에는 수신 지점마다 Transform을 읽지 않는다.
        internal float ReadRainForBatch(uint epoch, Transform receiver)
        {
            float rain = GetBatchRain(epoch);
            if (rain <= 0 || !HasRegionalPrecipitation) return rain;
            return ResolveRegionalRain(rain, receiver.position);
        }

        private float GetBatchRain(uint epoch)
        {
            if (_rainBatchEpoch != epoch)
            {
                _rainBatchValue = this != null && IsReady ? GetScheduledRain() : 0;
                _rainBatchEpoch = epoch;
            }
            return _rainBatchValue;
        }

        private bool HasRegionalPrecipitation => _schedule != null && _schedule.HasRegionalPrecipitation;
        private float GetScheduledRain() => HasRegionalPrecipitation ? _scheduledWeather.Rain : Current.Rain;

        /// <summary>나무와 지형은 관측자 대신 각 수신 위치의 비를 받는다.</summary>
        public float GetRainAt(Vector3 position) => IsReady ? ResolveRainAt(GetScheduledRain(), position) : 0;

        private float ResolveRainAt(float rain, Vector3 position)
        {
            if (rain <= 0 || !HasRegionalPrecipitation) return rain;
            return ResolveRegionalRain(rain, position);
        }

        private float ResolveRegionalRain(float rain, Vector3 position) =>
            ResolveRegionAt(position) == EnvironmentSchedule.PrecipitationRegion.Rain ? rain : 0;

        private EnvironmentSchedule.PrecipitationRegion ResolveRegionAt(Vector3 position) =>
            _schedule.ResolveRegion(WorldCoordinates.ToSource(_mapId, position));
        public float RainIntensity => Current.Rain;
        public float SnowIntensity => Current.Snow;
        public float LightningIntensity => _effects != null && IsReady ? _effects.LightningIntensity : 0;
        public Vector3 LightningDirection => _effects != null ? _effects.LightningDirection : Vector3.up;
        public float CloudCoverage => Current.Cloud;
        public float RainCloudIntensity => IsReady ? Current.RainCloud : 0;
        public float LightMultiplier => IsReady ? Mathf.Lerp(
            Mathf.Lerp(1, _overcastLightMultiplier, Current.Cloud), _rainCloudLightMultiplier, Current.RainCloud) : 1;
        public float ExposureOffset => IsReady ? Mathf.Lerp(
            Current.Cloud * _overcastExposure, _rainCloudExposure, Current.RainCloud) : 0;
        public event Action<EnvironmentController> OnStateChanged;

        /// <summary>날씨 시간표를 누적한 구름 이동을 공급하며 런타임 경과 시간을 저장하지 않는다.</summary>
        public bool TryGetCloudDisplacement(double totalMinutes, out Vector2 displacement)
        {
            displacement = default;
            return _schedule != null && _schedule.TryIntegrateWind(totalMinutes, out displacement);
        }

        private void OnEnable()
        {
            try { _schedule = _profile != null ? JsonUtility.FromJson<EnvironmentSchedule>(_profile.text) : null; }
            catch (ArgumentException) { _schedule = null; }
            if (string.IsNullOrWhiteSpace(_mapId) || _schedule == null || !_schedule.IsValid())
            {
                Debug.LogError("환경 mapId 또는 시간표 프로필이 유효하지 않습니다.", this);
                return;
            }
            // 외부 원본 코드를 고치지 않고, 씬에서 중복 작성자를 제거하도록 실패를 드러낸다.
            foreach (MonoBehaviour writer in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (writer != null && writer.isActiveAndEnabled && writer.GetType().FullName == "SICS.WindSettings")
                {
                    Debug.LogError("환경 바람을 켜기 전에 씬의 SICS.WindSettings를 비활성화해야 합니다.", this);
                    return;
                }
            }
            _hasOwnership = _shaderState.TryAcquire();
            if (!_hasOwnership) Debug.LogError("환경 전역값의 작성자가 중복되었습니다.", this);
            if (_hasOwnership)
            {
                _materialWind.Initialize(_vegetationRoot, _windMaterials);
                Services.Register(this);
            }
            if (_effects != null) _effects.Initialize();
        }

        private void Update()
        {
            if (!_hasOwnership) return;
            if (!Services.TryGet<IGameTimeService>(out var time))
            {
                ClearPresentation();
                return;
            }
            if (!EvaluateAt(time.CurrentDay, time.MinuteOfDay)) return;
            bool worldLightning = _lightningProfile != null;
            worldLightning &= !HasRegionalPrecipitation || Current.Rain > 0;
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN)
            worldLightning &= !_hasWeatherPreview;
#endif
            if (_effects != null) _effects.SetWorldLightning(worldLightning);
            if (worldLightning && Services.TryGet<IEnvironmentLightningService>(out var lightning)
                && lightning.TryAdvanceLightning(_mapId, _lightningProfile,
                    (double)time.CurrentDay * 1440 + time.MinuteOfDay, Current.Storm, out var strike)
                && _effects != null)
            {
                _effects.PresentLightning(strike, ViewObserver != null ? ViewObserver.position : strike.Point, Current.Storm);
                _effects.PresentLightningContact(strike, _lightningProfile);
            }
            bool hasDialogue = Services.TryGet<IDialogueService>(out var dialogue) && dialogue.IsDialogueActive;
            var view = ViewObserver;
            if (view != null && _rainAnchor != null) _rainAnchor.position = view.position + _rainOffset;
            if (_effects != null) _effects.Apply(Current, view != null ? view.position : default,
                view != null, _hasFocus || hasDialogue, HasRegionalPrecipitation);
        }

        private void LateUpdate()
        {
            if (_hasOwnership && IsReady && _effects != null) _effects.CullShelteredParticles();
        }

        /// <summary>카메라 또는 청취자의 실제 Transform을 I가 재바인딩한다.</summary>
        public void BindObserver(Transform observer) => _observer = observer;

        /// <summary>카메라가 지역 경계를 가로질러도 플레이어 위치를 날씨 기준으로 사용한다.</summary>
        public void BindRegionObserver(Transform observer) => _regionObserver = observer;

        /// <summary>조사·전투 시작과 종료 시 I가 호출한다. 대화는 기존 서비스로 자동 감쇠한다.</summary>
        public void SetFocus(bool hasFocus) => _hasFocus = hasFocus;

        /// <summary>NPC 작업점의 실내 여부를 I의 공용 어댑터가 조회한다.</summary>
        public bool IsSheltered(Vector3 position) => _effects != null && _effects.IsSheltered(position);

        /// <summary>비 표현과 환경 소화가 같은 차폐 원본을 조회하며 수신기 자체를 제외한다.</summary>
        public bool IsRainSheltered(Vector3 position, Transform receiverRoot = null) =>
            _effects != null && _effects.IsRainSheltered(position, receiverRoot);

        internal EnvironmentRainBatch.Sample CollectRainSample(EnvironmentRainBatch batch, Vector3 position, Transform receiver = null) =>
            batch.Collect(_effects, position, receiver);

        /// <summary>독립 검사에서도 실제 저장과 동일한 day/minute 입력을 사용한다.</summary>
        public bool EvaluateAt(int day, float minuteOfDay)
        {
            if (!_hasOwnership || !isActiveAndEnabled) return false;
            double minute = (double)day * 1440 + minuteOfDay;
            if (day < 0 || minuteOfDay < 0 || minuteOfDay >= 1440 || !_schedule.TryEvaluate(minute, out var sample))
            {
                ClearPresentation();
                return false;
            }
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN)
            if (_hasWeatherPreview) sample = _weatherPreview;
#endif
            _scheduledWeather = sample;
            var region = EnvironmentSchedule.PrecipitationRegion.Rain;
            if (HasRegionalPrecipitation)
            {
                _shaderState.ApplyBuildingWeather(sample);
                var observer = RegionObserver != null ? RegionObserver : ViewObserver;
                if (observer != null) region = ResolveRegionAt(observer.position);
                sample = EnvironmentSchedule.ApplyRegion(sample, region);
            }
            bool hasRegionChanged = _region != region;
            if (hasRegionChanged && _effects != null) _effects.ClearWeatherParticles();
            _region = region;
            Current = sample;
            _shaderState.Apply(sample, _vegetationStrength, _vegetationSpeed, _vegetationScale, _vegetationJitter, _windNoise);
            _materialWind.Apply(sample.Wind, _materialWindStrength);
            bool wasReady = IsReady;
            IsReady = true;
            long wholeMinute = (long)minute;
            if (!wasReady || _publishedMinute != wholeMinute || hasRegionChanged)
            {
                _publishedMinute = wholeMinute;
                Revision++;
                OnStateChanged?.Invoke(this);
            }
            return true;
        }

        private void ClearPresentation()
        {
            Current = default;
            if (HasRegionalPrecipitation) _shaderState.ApplyBuildingWeather(default);
            _shaderState.Apply(Current, _vegetationStrength, _vegetationSpeed, _vegetationScale, _vegetationJitter, _windNoise);
            _materialWind.Apply(Vector2.zero, _materialWindStrength);
            if (_effects != null) _effects.StopEffects();
            if (!IsReady) return;
            IsReady = false;
            Revision++;
            OnStateChanged?.Invoke(this);
        }

        private void OnDisable()
        {
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && UNITY_STANDALONE_WIN)
            _hasWeatherPreview = false;
#endif
            if (Services.TryGet<IEnvironmentLightningService>(out var lightning)) lightning.SuspendLightning(_mapId);
            Services.Unregister(this);
            if (!_hasOwnership) return;
            ClearPresentation();
            _shaderState.Release();
            _materialWind.Release();
            _hasOwnership = false;
            _publishedMinute = -1;
        }
    }
}
