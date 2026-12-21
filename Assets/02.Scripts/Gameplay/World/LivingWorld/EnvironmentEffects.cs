using System;
using UnityEngine;
using UPlayGround.CameraSystem;
using UPlayGround.Components;
using UPlayGround.Manager;
using UPlayGround.Gameplay.World.ReactiveEnvironment;

namespace UPlayGround.Gameplay.World.LivingWorld
{
    /// <summary>전용 FX 자식만 제어하며 실내 입자 제거와 환경음 감쇠를 적용한다.</summary>
    public sealed partial class EnvironmentEffects : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _rain;
        [SerializeField] private ParticleSystem _dust;
        [SerializeField] private ParticleSystem _snow;
        [SerializeField] private AudioSource _rainAudio;
        [SerializeField] private AudioSource _windAudio;
        [SerializeField] private BoxCollider[] _shelters = Array.Empty<BoxCollider>();
        [SerializeField] private LayerMask _roofLayers;
        [SerializeField, Min(0)] private float _roofProbeDistance = 30;
        [SerializeField, Min(0)] private float _rainRate = 120;
        [SerializeField, Min(0)] private float _dustRate = 8;
        [SerializeField] private Vector3 _sandstormOffset = new(0, -0.75f, 0);
        [SerializeField, Min(0)] private float _sandstormWindSpeed = 10;
        [SerializeField] private bool _followRegionalView;
        [SerializeField, Min(0)] private float _sandstormViewDistance;
        [SerializeField, Min(0)] private float _sandstormGroundClearance;
        [SerializeField, Min(0)] private float _sandHazeDistance;
        [SerializeField, Min(0)] private int _sandHazeCapacity;
        [SerializeField] private Vector3 _sandHazeVolume;
        [SerializeField] private Vector2 _sandHazeSize;
        [SerializeField] private Color _sandHazeColor;
        [SerializeField, Range(0, 1)] private float _sandHazeScreenLimit;
        private ParticleSystem _sandHaze;
        private ParticleSystem.Particle[] _sandHazeParticles;
        [SerializeField, Range(0, 1)] private float _blizzardThreshold;
        [SerializeField, Min(0)] private float _blizzardRate;
        [SerializeField, Min(0)] private float _blizzardWindSpeed;
        [SerializeField, Min(0)] private float _snowRate = 80;
        [SerializeField] private Vector3 _snowOffset = new(0, 8, 0);
        [SerializeField, Min(0)] private float _particleWindSpeed = 2;
        [SerializeField, Range(0, 1)] private float _audioVolume = 0.15f;
        [SerializeField, Range(0, 1)] private float _indoorAudio = 0.15f;
        [SerializeField, Range(0, 1)] private float _focusAudio = 0.25f;
        [SerializeField, Range(0, 1)] private float _focusParticles = 0.25f;
        [SerializeField, Min(0.01f)] private float _audioFadeSeconds = 0.4f;
        private ParticleSystem.Particle[] _rainParticles, _dustParticles, _snowParticles;
        private bool _initialized;
        private readonly RaycastHit[] _roofHits = new RaycastHit[32];
        internal struct ShelterVolume
        {
            public Matrix4x4 worldToLocal;
            public Vector3 center, half;
            public Vector3 minimum, maximum;
        }
        private ShelterVolume[] _shelterVolumes = Array.Empty<ShelterVolume>();
        private int _shelterVolumeCount;
        [NonSerialized] private uint _shelterEpoch;
        [NonSerialized] private uint _batchShelterEpoch;
        [NonSerialized] private Vector2Int _batchShelterRange;

        /// <summary>I가 실제 지붕 레이어와 보호 볼륨을 연결한다. 물리 Trigger 진입은 요구하지 않는다.</summary>
        public void BindShelters(BoxCollider[] shelters, LayerMask roofLayers)
        {
            _shelters = shelters ?? Array.Empty<BoxCollider>();
            _roofLayers = roofLayers;
            ReserveShelterVolumes();
            if (_initialized) ConfigureRoofCollision();
        }

        /// <summary>회전·크기가 있는 처마 보호 볼륨을 월드 좌표로 조회한다.</summary>
        public bool IsSheltered(Vector3 position)
        {
            var batch = EnvironmentRainBatch.Current;
            if (batch != null)
            {
                if (_shelterEpoch != batch.Epoch) CaptureShelterVolumes(batch.Epoch);
                for (int i = 0; i < _shelterVolumeCount; i++)
                {
                    ref readonly var volume = ref _shelterVolumes[i];
                    if (position.x < volume.minimum.x || position.x > volume.maximum.x
                        || position.y < volume.minimum.y || position.y > volume.maximum.y
                        || position.z < volume.minimum.z || position.z > volume.maximum.z) continue;
                    Vector3 local = volume.worldToLocal.MultiplyPoint3x4(position) - volume.center;
                    if (Mathf.Abs(local.x) <= volume.half.x && Mathf.Abs(local.y) <= volume.half.y && Mathf.Abs(local.z) <= volume.half.z) return true;
                }
                return false;
            }
            foreach (BoxCollider shelter in _shelters)
            {
                if (shelter == null || !shelter.enabled || !shelter.gameObject.activeInHierarchy) continue;
                Vector3 local = shelter.transform.InverseTransformPoint(position) - shelter.center;
                Vector3 half = shelter.size * 0.5f;
                if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                    return true;
            }
            return false;
        }

        /// <summary>보호 볼륨과 실제 지붕을 함께 확인하고 자신의 Collider는 차폐에서 제외한다.</summary>
        public bool IsRainSheltered(Vector3 position, Transform receiverRoot = null)
        {
            if (IsSheltered(position)) return true;
            int count = Physics.RaycastNonAlloc(position, Vector3.up, _roofHits,
                _roofProbeDistance, _roofLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (receiverRoot == null || !_roofHits[i].transform.IsChildOf(receiverRoot)) return true;
            // 포화된 쿼리에서 보지 못한 지붕을 야외로 잘못 판정하지 않는다.
            return count == _roofHits.Length;
        }

        internal EnvironmentRainBatch.Sample CollectRainSample(EnvironmentRainBatch batch, Vector3 position, Transform receiver)
        {
            if (_batchShelterEpoch != batch.Epoch && this == null) return batch.ExposedSample;
            if (batch.TryEnqueue(this, position, receiver, _roofLayers, _roofProbeDistance, out var sample)) return sample;
            // 저작 중 용량이 달라지거나 Edit Mode여도 기존 동기 결과를 보존한다.
            return IsRainSheltered(position, receiver) ? batch.ShelteredSample : batch.ExposedSample;
        }

        /// <summary>같은 논리 tick의 현재 보호 볼륨을 배치 계산에 전달한다.</summary>
        internal ShelterVolume[] GetShelterSnapshot(uint epoch, out int count)
        {
            if (_shelterEpoch != epoch) CaptureShelterVolumes(epoch);
            count = _shelterVolumeCount;
            return _shelterVolumes;
        }

        internal Vector2Int GetBatchShelterRange(EnvironmentRainBatch batch)
        {
            if (_batchShelterEpoch != batch.Epoch)
            {
                var volumes = GetShelterSnapshot(batch.Epoch, out int count);
                _batchShelterRange = batch.RegisterShelterSnapshot(volumes, count);
                _batchShelterEpoch = batch.Epoch;
            }
            return _batchShelterRange;
        }

        /// <summary>씬 준비 후 전용 입자 버퍼와 지붕 충돌을 한 번 설정한다.</summary>
        public void Initialize()
        {
            if (_initialized) return;
            ReserveShelterVolumes();
            _initialized = true;
            _rain = KeepOwned(_rain);
            _dust = KeepOwned(_dust);
            _snow = KeepOwned(_snow);
            _rainAudio = KeepOwned(_rainAudio);
            _windAudio = KeepOwned(_windAudio);
            _rainParticles = PrepareParticles(_rain);
            _dustParticles = PrepareParticles(_dust, _followRegionalView);
            if (_followRegionalView && _dust != null && _sandHazeCapacity > 0) InitializeSandHaze();
            _snowParticles = PrepareParticles(_snow, _followRegionalView);
            InitializeStorm();
            ConfigureRoofCollision();
            StopEffects();
        }

        private void ReserveShelterVolumes()
        {
            if (_shelterVolumes.Length < _shelters.Length) _shelterVolumes = new ShelterVolume[_shelters.Length];
            _shelterEpoch = 0;
            _batchShelterEpoch = 0;
        }

        private void CaptureShelterVolumes(uint epoch)
        {
            ReserveShelterVolumes();
            _shelterVolumeCount = 0;
            foreach (var shelter in _shelters)
                if (shelter != null && shelter.enabled && shelter.gameObject.activeInHierarchy)
                {
                    var matrix = shelter.transform.localToWorldMatrix;
                    Vector3 half = shelter.size * 0.5f;
                    // Collider.bounds는 물리 동기화 전 이동에서 이전 위치일 수 있다.
                    Vector3 extents = new(
                        Mathf.Abs(matrix.m00) * half.x + Mathf.Abs(matrix.m01) * half.y + Mathf.Abs(matrix.m02) * half.z,
                        Mathf.Abs(matrix.m10) * half.x + Mathf.Abs(matrix.m11) * half.y + Mathf.Abs(matrix.m12) * half.z,
                        Mathf.Abs(matrix.m20) * half.x + Mathf.Abs(matrix.m21) * half.y + Mathf.Abs(matrix.m22) * half.z);
                    Vector3 center = matrix.MultiplyPoint3x4(shelter.center);
                    extents += Vector3.one * 0.0005f;
                    _shelterVolumes[_shelterVolumeCount++] = new ShelterVolume
                    { worldToLocal = shelter.transform.worldToLocalMatrix, center = shelter.center, half = half,
                        minimum = center - extents, maximum = center + extents };
                }
            _shelterEpoch = epoch;
        }

        private T KeepOwned<T>(T component) where T : Component
        {
            if (component == null || component.transform.IsChildOf(transform)) return component;
            Debug.LogError("환경 효과는 전용 프리팹 자식만 참조해야 합니다.", this);
            return null;
        }

        private static ParticleSystem.Particle[] PrepareParticles(ParticleSystem particles, bool followView = false)
        {
            if (particles == null) return Array.Empty<ParticleSystem.Particle>();
            var main = particles.main;
            main.simulationSpace = followView ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            // 화면 밖에서는 밀린 시뮬레이션을 재생하지 않고 멈춘다.
            main.cullingMode = ParticleSystemCullingMode.Pause;
            return new ParticleSystem.Particle[main.maxParticles];
        }

        // 원경은 지면 줄기와 같은 재질과 수명 곡선을 쓰되 별도 예산으로 한 번만 준비한다.
        private void InitializeSandHaze()
        {
            _sandHaze = Instantiate(_dust, _dust.transform.parent);
            _sandHaze.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sandHaze.main;
            main.maxParticles = _sandHazeCapacity;
            main.startSize3D = true;
            main.startSizeX = _sandHazeSize.x;
            main.startSizeY = _sandHazeSize.y;
            main.startColor = _sandHazeColor;
            var shape = _sandHaze.shape;
            shape.scale = _sandHazeVolume;
            _sandHaze.GetComponent<ParticleSystemRenderer>().maxParticleSize = _sandHazeScreenLimit;
            _sandHazeParticles = PrepareParticles(_sandHaze, true);
        }

        private void ConfigureRoofCollision()
        {
            ConfigurePrecipitationCollision(_rain);
            ConfigurePrecipitationCollision(_snow);
        }

        private void ConfigurePrecipitationCollision(ParticleSystem particles)
        {
            if (particles == null) return;
            var collision = particles.collision;
            collision.enabled = _roofLayers.value != 0;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.collidesWith = _roofLayers;
            collision.lifetimeLoss = 1;
            collision.quality = ParticleSystemCollisionQuality.High;
        }

        /// <summary>관측점의 실내 여부와 대화·전투·조사 집중도를 반영한다.</summary>
        public void Apply(EnvironmentSchedule.Sample sample, Vector3 observer, bool hasObserver, bool hasFocus,
            bool isRegionalWeather = false)
        {
            Initialize();
            bool submerged = hasObserver && FootstepWaterSurface.TryResolveSurface(observer, out _, out Vector3 water) && observer.y < water.y;
            bool inside = hasObserver && (submerged || IsRainSheltered(observer));
            float visibility = hasFocus ? _focusParticles : 1;
            // 지붕 충돌층을 연결하기 전에는 실내 관통 가능성이 있는 비를 방출하지 않는다.
            float rain = hasObserver && !inside && _roofLayers.value != 0 ? sample.Rain : 0;
            float snow = hasObserver && !inside && _roofLayers.value != 0 ? sample.Snow : 0;
            Vector3 wind = new(sample.Wind.x, 0, sample.Wind.y);
            float snowRate = snow * _snowRate;
            Vector2 snowVelocity = sample.Wind * _particleWindSpeed;
            if (hasObserver && _snow != null)
            {
                Vector3 center = observer + _snowOffset;
                if (_followRegionalView)
                {
                    // 시간표의 눈발을 넘는 강도에서만 눈보라의 방출량과 횡풍으로 보간한다.
                    float storm = Mathf.InverseLerp(_blizzardThreshold, 1, snow);
                    snowRate = Mathf.Lerp(snowRate, _blizzardRate, storm);
                    snowVelocity = Vector2.Lerp(snowVelocity, sample.Wind.normalized * _blizzardWindSpeed, storm);
                    center -= MidlifeDrift(_snow, new Vector3(snowVelocity.x, 0, snowVelocity.y));
                }
                _snow.transform.position = center;
            }
            float dust = 0;
            if (hasObserver && !inside)
            {
                dust = isRegionalWeather ? sample.Sandstorm
                    : sample.Wind.magnitude * (1 - sample.Rain) * (1 - sample.Snow) * (1 - sample.Wetness);
                if (isRegionalWeather && _dust != null && (dust > 0 || _dust.IsAlive(false)
                    || (_sandHaze != null && _sandHaze.IsAlive(false))))
                {
                    _dust.transform.position = SandstormCenter(observer, wind);
                }
            }
            SetParticles(_rain, rain * _rainRate * visibility, sample.Wind, _particleWindSpeed);
            SetParticles(_dust, dust * _dustRate * visibility, sample.Wind,
                isRegionalWeather ? _sandstormWindSpeed : _particleWindSpeed);
            if (_sandHaze != null)
            {
                float rate = isRegionalWeather ? dust * dust * _sandHazeCapacity / _sandHaze.main.startLifetime.constant : 0;
                SetParticles(_sandHaze, rate * visibility, sample.Wind, _sandstormWindSpeed);
                if (inside) _sandHaze.Clear(false);
            }
            SetParticles(_snow, snowRate * visibility, snowVelocity, 1);
            if (inside && _rain != null) _rain.Clear(withChildren: true);
            if (inside && _snow != null) _snow.Clear(withChildren: true);
            if ((submerged || inside && isRegionalWeather) && _dust != null) _dust.Clear(withChildren: true);
            float volume = _audioVolume * (inside ? _indoorAudio : 1) * (hasFocus ? _focusAudio : 1);
            SetAudio(_rainAudio, hasObserver ? sample.Rain * volume : 0);
            SetAudio(_windAudio, hasObserver ? sample.Wind.magnitude * volume : 0);
            bool canPresentStorm = hasObserver && (!isRegionalWeather || sample.Rain > 0);
            ApplyStorm(sample.Storm, observer, canPresentStorm, hasFocus, volume, inside ? 0 : 1);
        }

        private Vector3 SandstormCenter(Vector3 observer, Vector3 wind)
        {
            Vector3 center = observer + _sandstormOffset;
            if (!_followRegionalView || !Services.TryGet<ICameraViewService>(out var view)) return center;
            var camera = view.GetMainCamera();
            if (camera == null) return center;
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            Vector3 origin = observer - MidlifeDrift(_dust, wind * _sandstormWindSpeed);
            if (_sandHaze != null) _sandHaze.transform.position = origin + forward * _sandHazeDistance;
            return origin + forward * _sandstormViewDistance;
        }

        // 수명이 고정이거나 두 상수 사이일 때 평균 수명의 절반만큼 풍상 쪽에서 방출한다.
        private static Vector3 MidlifeDrift(ParticleSystem particles, Vector3 velocity)
        {
            var lifetime = particles.main.startLifetime;
            float seconds = lifetime.mode == ParticleSystemCurveMode.TwoConstants
                ? (lifetime.constantMin + lifetime.constantMax) * 0.5f : lifetime.constant;
            return velocity * (seconds * 0.5f);
        }

        /// <summary>지역을 벗어날 때 다른 기후의 입자가 시야에 남지 않게 한다.</summary>
        public void ClearWeatherParticles()
        {
            if (_rain != null) _rain.Clear(withChildren: true);
            if (_dust != null) _dust.Clear(withChildren: true);
            if (_sandHaze != null) _sandHaze.Clear(false);
            if (_snow != null) _snow.Clear(withChildren: true);
        }

        private static void SetParticles(ParticleSystem particles, float rate, Vector2 wind, float windSpeed)
        {
            if (particles == null || !particles.gameObject.activeInHierarchy) return;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = wind.x * windSpeed;
            velocity.z = wind.y * windSpeed;
            if (rate > 0 && !particles.isPlaying) particles.Play(withChildren: false);
            if (rate <= 0 && particles.isPlaying) particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        private void SetAudio(AudioSource source, float volume)
        {
            if (source == null || !source.isActiveAndEnabled) return;
            source.volume = Mathf.MoveTowards(source.volume, volume, Time.unscaledDeltaTime / _audioFadeSeconds);
            if (source.volume > 0 && source.clip != null && !source.isPlaying) source.Play();
            if (source.volume == 0 && source.isPlaying) source.Stop();
        }

        /// <summary>생성점이 처마 밖이어도 실내로 이동한 입자를 렌더 전에 제거한다.</summary>
        public void CullShelteredParticles()
        {
            if (!_initialized) return;
            Cull(_rain, _rainParticles);
            Cull(_dust, _dustParticles);
            if (_sandHaze != null) Cull(_sandHaze, _sandHazeParticles);
            Cull(_snow, _snowParticles);
        }

        private void Cull(ParticleSystem particles, ParticleSystem.Particle[] buffer)
        {
            bool groundDust = _followRegionalView && particles == _dust;
            if ((!groundDust && _shelters.Length == 0) || particles == null || !particles.IsAlive(false)) return;
            int count = particles.GetParticles(buffer);
            // 보호 볼륨 검사는 입자의 시뮬레이션 좌표계에서 수행한다.
            Matrix4x4 toWorld = particles.main.simulationSpace == ParticleSystemSimulationSpace.Local
                ? particles.transform.localToWorldMatrix : Matrix4x4.identity;
            bool hasRemovedParticles = false;
            if (groundDust)
            {
                // 방출 상자의 중심 높이로는 경사면을 따라갈 수 없다. 이동한 각 줄기의 발밑을 확인한다.
                Matrix4x4 toLocal = particles.transform.worldToLocalMatrix;
                for (int i = 0; i < count; i++)
                {
                    ref var particle = ref buffer[i];
                    Vector3 point = toWorld.MultiplyPoint3x4(particle.position);
                    point.y = toWorld.m13 + _roofProbeDistance * 0.5f;
                    if (!Physics.Raycast(point, Vector3.down, out var hit, _roofProbeDistance, _roofLayers,
                            QueryTriggerInteraction.Ignore))
                    {
                        particle.remainingLifetime = -1;
                        continue;
                    }
                    float height = _sandstormGroundClearance + particle.startSize3D.y * 0.5f;
                    particle.position = toLocal.MultiplyPoint3x4(hit.point + Vector3.up * height);
                }
            }
            // 보호 구역의 Transform/Collider 정보를 입자마다 네이티브에서 읽지 않는다.
            // 호출마다 한 번씩 읽으므로 이동·회전·크기 및 활성 상태 변경은 즉시 반영된다.
            foreach (BoxCollider shelter in _shelters)
            {
                if (shelter == null || !shelter.enabled || !shelter.gameObject.activeInHierarchy) continue;
                Matrix4x4 worldToLocal = shelter.transform.worldToLocalMatrix * toWorld;
                var localBounds = new Bounds(shelter.center, shelter.size);
                for (int i = 0; i < count; i++)
                {
                    if (buffer[i].remainingLifetime <= 0
                        || !localBounds.Contains(worldToLocal.MultiplyPoint3x4(buffer[i].position)))
                        continue;

                    buffer[i].remainingLifetime = -1;
                    hasRemovedParticles = true;
                }
            }
            if (groundDust || hasRemovedParticles) particles.SetParticles(buffer, count);
        }

        /// <summary>이 프리팹의 효과와 소리만 정리한다.</summary>
        public void StopEffects()
        {
            if (_rain != null) _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_dust != null) _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_sandHaze != null) _sandHaze.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_snow != null) _snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            StopStorm();
            if (_rainAudio != null) { _rainAudio.Stop(); _rainAudio.volume = 0; }
            if (_windAudio != null) { _windAudio.Stop(); _windAudio.volume = 0; }
        }

        private void OnDisable() { if (_initialized) StopEffects(); }
    }
}
