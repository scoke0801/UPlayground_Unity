using System;
using System.Collections.Generic;
using KinematicCharacterController;
using UPlayGround.Data.Combat;
using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>렉돌 본이 속한 신체 부위. 빌더의 기본 제한각·질량 비율과 피격 가중치 기본값을 정한다.</summary>
    public enum RagdollRegion
    {
        Root,
        Spine,
        Head,
        Arm,
        Leg,
        Other,
    }

    /// <summary>렉돌 구동 단계.</summary>
    public enum RagdollMode
    {
        /// <summary>프록시 비활성. 비용 0.</summary>
        Off,
        /// <summary>피격 부위만 물리로 흔들리고 나머지는 애니메이션을 따른다.</summary>
        Impact,
        /// <summary>사망 지연 대기. 애니메이션이 계속 재생된다.</summary>
        DeathPending,
        /// <summary>전신 물리 시체.</summary>
        Dead,
        /// <summary>시체 정지. 포즈만 유지한다.</summary>
        Frozen,
    }

    /// <summary>렉돌 프록시 본 한 개. 애니메이션 본(source)과 같은 자세로 놓이는 물리 본이다.</summary>
    [Serializable]
    public sealed class RagdollBone
    {
        public string id;
        public RagdollRegion region;
        /// <summary>애니메이션이 구동하는 실제 스켈레톤 본.</summary>
        public Transform source;
        /// <summary>프록시 계층의 물리 본(Rigidbody 보유).</summary>
        public Rigidbody body;
        /// <summary>부모 본과 잇는 조인트. 루트는 null.</summary>
        public ConfigurableJoint joint;
        /// <summary>부모 본의 인덱스. 루트는 -1. 목록에서 부모가 항상 앞선다.</summary>
        public int parentIndex = -1;
        /// <summary>바인드 포즈에서 부모 본 기준의 회전. 조인트 목표 회전 계산에 쓴다.</summary>
        public Quaternion bindRelativeRotation = Quaternion.identity;
        /// <summary>source 로컬 공간의 충돌체 중심(피격 지점의 최근접 본 판정용).</summary>
        public Vector3 localCenter;
        public float hitRadius = 0.1f;
        [Range(0f, 2f)] public float impactScale = 1f;
        [Tooltip("이 본이 애니메이션 대신 물리 자세를 받아들이는 최대 비율.")]
        [Range(0f, 1f)] public float maxBlend = 1f;
    }

    /// <summary>
    /// 몬스터 시체 처리와 피격 부위 임팩트를 위한 액터 렉돌(PuppetMaster 방식의 경량 구현).
    /// 애니메이션 스켈레톤과 분리된 프록시 물리 본을 두고, 프록시가 애니메이션 포즈를 조인트 구동으로 추종한다.
    /// 최종 본 회전은 본마다 애니메이션과 물리를 가중치로 섞어 쓴다.
    /// 사망: 구동력을 서서히 빼며 전신을 물리에 넘긴다. 피격: 맞은 부위 주변만 잠시 물리에 넘겼다가 되돌린다.
    /// 프록시 데이터는 렉돌 빌더가 프리팹에 배치한다.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    public sealed class ActorRagdoll : MonoBehaviour
    {
        private const string RagdollLayerName = "Ragdoll";
        private const string FallbackLayerName = "Ignore Raycast";
        private const float ActiveBlendEpsilon = 0.002f;
        private const float DynamicWeightCutoff = 0.12f;

        [Header("프록시 (렉돌 빌더가 배치)")]
        [SerializeField] private Transform _proxyRoot;
        [SerializeField] private List<RagdollBone> _bones = new List<RagdollBone>();

        [Header("공통 물리")]
        [Tooltip("프록시 충돌체가 부딪히는 레이어. 비어 있으면 Default·Ground.")]
        [SerializeField] private LayerMask _collidesWith;
        [Tooltip("애니메이션 포즈 추종 주파수(Hz). 높을수록 포즈를 단단히 유지한다.")]
        [Min(0.1f)] [SerializeField] private float _driveFrequency = 5f;
        [Range(0.1f, 2f)] [SerializeField] private float _driveDamping = 0.9f;
        [Min(0f)] [SerializeField] private float _bodyDrag = 0.15f;
        [Min(0f)] [SerializeField] private float _bodyAngularDrag = 2.5f;
        [Min(1f)] [SerializeField] private float _maxAngularVelocity = 30f;
        [Range(4, 30)] [SerializeField] private int _solverIterations = 12;

        [Header("피격 임팩트")]
        [SerializeField] private bool _useHitImpact = true;
        [Tooltip("임팩트가 사라지기까지의 총 시간(초).")]
        [Min(0.1f)] [SerializeField] private float _impactDuration = 0.55f;
        [Tooltip("피격 직후 물리 자세가 올라오는 시간(초).")]
        [Min(0.005f)] [SerializeField] private float _impactBlendInSeconds = 0.05f;
        [Tooltip("피격 본에 주는 속도 변화량(m/s, 강도 1 기준).")]
        [Min(0f)] [SerializeField] private float _impactVelocity = 7f;
        [Tooltip("피격 본에서 인접 본으로 한 칸 멀어질 때마다 곱해지는 영향 비율.")]
        [Range(0.1f, 0.95f)] [SerializeField] private float _impactFalloff = 0.72f;
        [Tooltip("임팩트 중 포즈 추종 강도의 최저값. 낮을수록 출렁임이 크다.")]
        [Range(0f, 1f)] [SerializeField] private float _impactMinDrive = 0.05f;
        [Tooltip("연타 시 회복 중이던 추종 강도를 이어받는 비율. 높을수록 덜 밀리지만 후반 타격의 반응이 약해진다.")]
        [Range(0f, 1f)] [SerializeField] private float _impactDriveCarry = 0.5f;
        [Tooltip("같은 액터에 임팩트를 연속 적용하는 최소 간격(초).")]
        [Min(0f)] [SerializeField] private float _minImpactInterval = 0.06f;

        [Header("사망 시체")]
        [SerializeField] private bool _useDeathRagdoll = true;
        [Tooltip("잠복형처럼 일부만 노출되는 리그는 지하에 연결된 첫 본을 사망 위치에 고정한다.")]
        [SerializeField] private bool _anchorRootOnDeath;
        [Tooltip("사망 후 전신 물리 전환까지 기다리는 시간(초). 0이면 즉시.")]
        [Min(0f)] [SerializeField] private float _deathDelaySeconds = 0f;
        [Tooltip("물리 자세로 완전히 넘어가는 데 걸리는 시간(초).")]
        [Min(0.01f)] [SerializeField] private float _deathBlendSeconds = 0.1f;
        [Tooltip("사망 시 포즈 추종력이 잔여 강도까지 줄어드는 시간(초).")]
        [Min(0.01f)] [SerializeField] private float _deathDriveFadeSeconds = 0.3f;
        [Tooltip("사망 타격 본에 주는 속도 변화량(m/s).")]
        [Min(0f)] [SerializeField] private float _deathImpulse = 3.6f;
        [Tooltip("사망 타격 방향을 전신에 나눠 주는 비율.")]
        [Range(0f, 1f)] [SerializeField] private float _deathBodyShare = 0.35f;
        [Tooltip("시체를 이 시간 뒤 정지시켜 물리 비용을 없앤다(초).")]
        [Min(0.5f)] [SerializeField] private float _freezeAfterSeconds = 6f;

        private static int s_ragdollLayer = -2;
        private static bool s_layerMatrixConfigured;
        private static PlayerActorMotorCache s_playerMotor;
        private static RagdollDeathSettingsSO s_deathSettings;

        private int _count;
        private Vector3[] _animPos;
        private Quaternion[] _animRot;
        private Vector3[] _resumePos;
        private Quaternion[] _resumeRot;
        private float[] _impactWeight;
        private float[] _impactAge;
        private float[] _impactDriveStart;
        private float[] _blend;
        private float[] _inertia;
        private float[] _chainInertia;
        private bool[] _dynamic;
        private int[] _graphDistance;
        private Queue<int> _bfsQueue;
        private RagdollMode _mode;
        private float _deadAge;
        private float _settleWeight;
        private float _restAge;
        private float _pendingDelay;
        private float _lastImpactTime = -10f;
        private Vector3 _pendingPoint;
        private Vector3 _pendingDirection;
        private float _pendingPower;
        private SkinnedMeshRenderer[] _skins;
        private bool[] _originalOffscreenUpdates;
        private Bounds[] _originalBounds;
        internal RagdollDeathSettingsSO Settings => s_deathSettings;
        private bool _initialized;
        private bool _proxyDetached;
        private KinematicCharacterMotor _ownMotor;
        private List<(ConfigurableJoint joint, SoftJointLimit low, SoftJointLimit high,
            SoftJointLimit y, SoftJointLimit z)> _spineLimits;

        public RagdollMode Mode => _mode;
        public bool HasBones => _bones != null && _bones.Count > 1 && _proxyRoot != null;
        public bool UseHitImpact => _useHitImpact;
        public bool UseDeathRagdoll => _useDeathRagdoll;
        public bool AnchorRootOnDeath => _anchorRootOnDeath;
        public Transform ProxyRoot => _proxyRoot;
        public IReadOnlyList<RagdollBone> Bones => _bones;

        private void Awake()
        {
            enabled = false;
            Initialize();
        }

        private void OnDestroy()
        {
            if (_proxyDetached && _proxyRoot != null)
                Destroy(_proxyRoot.gameObject);
        }

        private void AllocateBoneState()
        {
            _count = _bones.Count;
            _animPos = new Vector3[_count];
            _animRot = new Quaternion[_count];
            _resumePos = new Vector3[_count];
            _resumeRot = new Quaternion[_count];
            _impactWeight = new float[_count];
            _impactAge = new float[_count];
            _impactDriveStart = new float[_count];
            _blend = new float[_count];
            _inertia = new float[_count];
            _chainInertia = new float[_count];
            _dynamic = new bool[_count];
            _graphDistance = new int[_count];
            _bfsQueue = new Queue<int>(_count);
        }

        private void Initialize()
        {
            if (_initialized || !HasBones)
                return;

            if (s_deathSettings == null)
                s_deathSettings = Resources.Load<RagdollDeathSettingsSO>("RagdollDeathSettings");

            _skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            _originalOffscreenUpdates = new bool[_skins.Length];
            _originalBounds = new Bounds[_skins.Length];
            AllocateBoneState();
            Animator animator = _bones[0].source != null ? _bones[0].source.GetComponentInParent<Animator>() : null;
            if (animator != null && animator.isHuman)
                CacheSpineLimits();
            ConfigureLayerMatrix();
            int layer = ResolveRagdollLayer();
            LayerMask mask = _collidesWith.value != 0 ? _collidesWith : LayerMask.GetMask("Default", "Ground");
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.body == null || bone.source == null)
                    continue;

                bone.body.gameObject.layer = layer;
                bone.body.linearDamping = _bodyDrag;
                bone.body.angularDamping = _bodyAngularDrag;
                bone.body.maxAngularVelocity = _maxAngularVelocity;
                bone.body.solverIterations = _solverIterations;
                bone.body.interpolation = RigidbodyInterpolation.Interpolate;
                bone.body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                bone.body.isKinematic = true;
                ApplyColliderMask(bone.body, mask);
            }

            // 프록시는 월드 공간에서 시뮬레이션하므로 액터 이동을 따라가지 않게 분리한다.
            _proxyRoot.SetParent(null, true);
            _proxyDetached = true;
            _proxyRoot.gameObject.SetActive(false);

            _ownMotor = GetComponent<KinematicCharacterMotor>();
            if (_ownMotor == null)
                _ownMotor = GetComponentInParent<KinematicCharacterMotor>();
            ExcludeLayerFromMotor(_ownMotor, layer);
            _initialized = true;
        }

        // ── 공개 API ────────────────────────────────────────────────

        /// <summary>피격 부위 임팩트를 건다. <paramref name="strength"/>는 1이 표준 타격이다.</summary>
        public bool ApplyHitImpact(Vector3 worldPoint, Vector3 direction, float strength)
        {
            if (!_useHitImpact || !HasBones || strength <= 0f)
                return false;
            if (_mode == RagdollMode.Dead || _mode == RagdollMode.Frozen || _mode == RagdollMode.DeathPending)
                return false;
            if (Time.time - _lastImpactTime < _minImpactInterval)
                return false;

            Initialize();
            if (!_initialized)
                return false;

            _lastImpactTime = Time.time;
            if (_mode == RagdollMode.Off)
                ActivateProxy(RagdollMode.Impact);

            // 선 자세에서 다리까지 물리에 넘기면 체중을 받치던 발이 들려 몸 전체가 떠 보인다. 큰 몬스터는 타격이 대부분 다리에 닿는다.
            bool plantLegs = _ownMotor != null && _ownMotor.GroundingStatus.IsStableOnGround;
            int hitIndex = FindNearestBone(worldPoint, plantLegs);
            if (hitIndex < 0 && plantLegs)
            {
                plantLegs = false;
                hitIndex = FindNearestBone(worldPoint);
            }
            if (hitIndex < 0)
                return false;

            ComputeGraphDistance(hitIndex);
            Vector3 dir = direction.sqrMagnitude > 1e-6f ? direction.normalized : transform.forward;
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                float weight = _graphDistance[i] < 0 || (plantLegs && bone.region == RagdollRegion.Leg) ? 0f
                    : Mathf.Pow(_impactFalloff, _graphDistance[i]) * bone.impactScale * Mathf.Clamp(strength, 0f, 1.5f);
                float visibleRatio = 1f;
                if (weight >= DynamicWeightCutoff)
                {
                    // 매번 최저값으로 되돌리면 밀린 자세가 누적되고, 전부 이어받으면 긴 연타의 후반 반응이 사라진다.
                    _impactDriveStart[i] = _impactWeight[i] > 0f
                        ? Mathf.Lerp(_impactMinDrive, ComputeDriveStrength(i), _impactDriveCarry)
                        : _impactMinDrive;
                    _impactWeight[i] = Mathf.Max(_impactWeight[i], Mathf.Min(weight, 1f));
                    _impactAge[i] = _dynamic[i] ? _impactBlendInSeconds : 0f;
                    float ceiling = Mathf.Min(_impactWeight[i], bone.maxBlend);
                    visibleRatio = ceiling > 0f ? Mathf.Clamp01(_blend[i] / ceiling) : 0f;
                }
                ResumeFromVisiblePose(i, visibleRatio);
            }

            RefreshBodyModes();
            RagdollBone hit = _bones[hitIndex];
            if (hit.body != null && !hit.body.isKinematic)
            {
                float speed = _impactVelocity * Mathf.Clamp(strength, 0f, 1.5f) * hit.impactScale;
                // 연타마다 속도를 더하면 자세가 계속 밀려난다. 이미 같은 방향으로 움직이면 부족분만 채운다.
                float current = Mathf.Max(0f, Vector3.Dot(hit.body.linearVelocity, dir));
                // 다리에 맞은 충격을 상체가 대신 받을 때 먼 타격점을 쓰면 회전력이 과해지므로 본의 크기 안으로 제한한다.
                Vector3 center = hit.source.TransformPoint(hit.localCenter);
                Vector3 point = center + Vector3.ClampMagnitude(worldPoint - center, hit.hitRadius);
                hit.body.AddForceAtPosition(dir * Mathf.Max(0f, speed - current), point, ForceMode.VelocityChange);
            }
            enabled = true;
            return true;
        }

        /// <summary>
        /// 재피격한 본의 물리 자세를 지금 화면에 보이는 자세로 당긴다. 혼합으로 가려진 물리 자세를 그대로 두면
        /// 혼합 비율이 다시 오를 때 몸이 튄다. 부모가 앞선 순서로 호출해야 관절 위치가 이어진다.
        /// </summary>
        private void ResumeFromVisiblePose(int index, float visibleRatio)
        {
            RagdollBone bone = _bones[index];
            _resumePos[index] = _animPos[index];
            _resumeRot[index] = _animRot[index];
            if (!_dynamic[index] || bone.body == null)
                return;

            int parent = bone.parentIndex;
            _resumeRot[index] = Quaternion.Slerp(_animRot[index], bone.body.rotation, visibleRatio);
            if (parent >= 0)
            {
                Vector3 offset = Quaternion.Inverse(_animRot[parent]) * (_animPos[index] - _animPos[parent]);
                _resumePos[index] = _resumePos[parent] + _resumeRot[parent] * offset;
            }
            bone.body.position = _resumePos[index];
            bone.body.rotation = _resumeRot[index];
            bone.body.linearVelocity *= visibleRatio;
            bone.body.angularVelocity *= visibleRatio;
        }

        /// <summary>사망 시체 렉돌을 시작한다. 지연 시간 동안은 사망 애니메이션이 계속 재생된다.</summary>
        public bool BeginDeath(Vector3 worldPoint, Vector3 direction, float power = 0f)
        {
            if (!_useDeathRagdoll || !HasBones)
                return false;
            if (_mode == RagdollMode.Dead || _mode == RagdollMode.Frozen || _mode == RagdollMode.DeathPending)
                return false;

            Initialize();
            if (!_initialized)
                return false;

            _pendingPoint = worldPoint;
            _pendingDirection = direction;
            _pendingPower = Mathf.Clamp01(power);
            if (_deathDelaySeconds > 0f)
            {
                _pendingDelay = _deathDelaySeconds;
                _mode = RagdollMode.DeathPending;
                enabled = true;
                return true;
            }

            StartDeathNow();
            return true;
        }

        /// <summary>렉돌을 끄고 애니메이션 상태로 되돌린다(부활·재배치용).</summary>
        public void ResetToAnimated()
        {
            if (!_initialized)
                return;

            DeactivateProxy();
            // 부활 직후의 첫 공격은 이전 생명의 연타 제한과 무관하다.
            _lastImpactTime = float.NegativeInfinity;
            _pendingDelay = 0f;
            _pendingPower = 0f;
        }

        // ── 단계 전환 ───────────────────────────────────────────────

        private void ActivateProxy(RagdollMode mode)
        {
            PatchPlayerMotor();
            _proxyRoot.gameObject.SetActive(true);
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.body == null || bone.source == null)
                    continue;

                bone.body.isKinematic = true;
                bone.body.transform.SetPositionAndRotation(bone.source.position, bone.source.rotation);
                _animPos[i] = bone.source.position;
                _animRot[i] = bone.source.rotation;
                _impactWeight[i] = 0f;
                _impactAge[i] = 0f;
                _blend[i] = 0f;
                _dynamic[i] = false;
                if (_inertia[i] <= 0f)
                    _inertia[i] = Mathf.Max(0.0005f, MaxComponent(bone.body.inertiaTensor));
            }

            Physics.SyncTransforms();
            CacheChainInertia();
            // 모션 자세에는 이미 중력을 버티는 힘이 들어 있다. 피격 중에 또 적용하면 수평으로 뻗은 목과 몸통이 처진다.
            SetGravity(false);
            _mode = mode;
            enabled = true;
        }

        /// <summary>
        /// 관절이 실제로 끌고 가는 하위 본 전체의 관성을 구한다. 키네마틱 강체의 inertiaTensor는 크기와 무관하게 1이라
        /// 그 값만 쓰면 큰 리그의 몸통이 모션으로 돌아오지 못한다. 1은 작은 본의 기존 추종 강도를 지키는 하한으로 남긴다.
        /// </summary>
        private void CacheChainInertia()
        {
            Array.Clear(_chainInertia, 0, _count);
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body == null)
                    continue;

                Vector3 center = body.worldCenterOfMass;
                for (int joint = i; joint >= 0; joint = _bones[joint].parentIndex)
                    _chainInertia[joint] += _inertia[i] + body.mass * (center - _animPos[joint]).sqrMagnitude;
            }
        }

        private void CacheSpineLimits()
        {
            _spineLimits = new List<(ConfigurableJoint, SoftJointLimit, SoftJointLimit, SoftJointLimit, SoftJointLimit)>(3);
            foreach (RagdollBone bone in _bones)
            {
                ConfigurableJoint joint = bone.joint;
                if (bone.region != RagdollRegion.Spine || joint == null)
                    continue;

                _spineLimits.Add((joint, joint.lowAngularXLimit, joint.highAngularXLimit,
                    joint.angularYLimit, joint.angularZLimit));
            }
        }

        private void SetSpineLimits(float degrees)
        {
            if (_spineLimits == null)
                return;

            // 척추 각도가 누적되는 것을 막되 기존의 더 좁은 제한과 반발 계수는 유지한다.
            foreach (var entry in _spineLimits)
            {
                ConfigurableJoint joint = entry.joint;
                if (joint == null)
                    continue;

                if (entry.low.limit <= 0f && entry.high.limit >= 0f)
                {
                    joint.lowAngularXLimit = Cap(entry.low);
                    joint.highAngularXLimit = Cap(entry.high);
                }
                joint.angularYLimit = Cap(entry.y);
                joint.angularZLimit = Cap(entry.z);
            }

            SoftJointLimit Cap(SoftJointLimit original)
            {
                if (degrees > 0f)
                    original.limit = Mathf.Clamp(original.limit, -degrees, degrees);
                return original;
            }
        }

        private void StartDeathNow()
        {
            bool interruptsImpact = _mode == RagdollMode.Impact;
            if (_mode == RagdollMode.Off || _mode == RagdollMode.DeathPending)
                ActivateProxy(RagdollMode.Dead);

            _mode = RagdollMode.Dead;
            _deadAge = 0f;
            _restAge = 0f;
            SetGravity(true);
            // 골반이 액터 루트에서 멀어져도 움직이는 스킨의 범위를 다시 계산한다.
            for (int i = 0; _skins != null && i < _skins.Length; i++)
            {
                var skin = _skins[i];
                if (skin == null) continue;
                _originalOffscreenUpdates[i] = skin.updateWhenOffscreen;
                _originalBounds[i] = skin.localBounds;
                skin.updateWhenOffscreen = true;
            }
            if (s_deathSettings != null)
                SetSpineLimits(s_deathSettings.spineLimitDegrees);
            // 첫 물리 스텝 전에 목표를 확정한다. 이후 Die 모션과 직전에 쓴 물리 자세를 다시 추종하지 않는다.
            CaptureAnimatedPose();
            // 피격 도중 죽으면 혼합으로 가려진 물리 자세가 짧은 사망 혼합 동안 한꺼번에 드러난다. 보이던 자세에서 쓰러지게 한다.
            if (interruptsImpact)
                MoveBodiesToCapturedPose();
            WriteJointTargets();
            for (int i = 0; i < _count; i++)
            {
                _impactWeight[i] = 1f;
                _impactAge[i] = 0f;
            }

            RefreshBodyModes();
            Vector3 dir = _pendingDirection.sqrMagnitude > 1e-6f ? _pendingDirection.normalized : -transform.forward;
            // 추가 속도를 전신에 동일하게 적용해 강타에도 피격 관절만 과도하게 꺾이지 않게 한다.
            float launch = s_deathSettings == null ? 0f : s_deathSettings.maxLaunchSpeed * _pendingPower * _pendingPower;
            int hitIndex = FindNearestBone(_pendingPoint);
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body == null || body.isKinematic)
                    continue;

                body.linearVelocity = dir * (_deathImpulse * _deathBodyShare + launch);
                body.angularVelocity = Vector3.zero;
            }

            if (hitIndex >= 0 && _bones[hitIndex].body != null && !_bones[hitIndex].body.isKinematic)
            {
                _bones[hitIndex].body.AddForceAtPosition(
                    dir * (_deathImpulse * (1f - _deathBodyShare)), _pendingPoint, ForceMode.VelocityChange);
            }
            enabled = true;
        }

        private void MoveBodiesToCapturedPose()
        {
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body == null)
                    continue;

                body.position = _animPos[i];
                body.rotation = _animRot[i];
            }
        }

        private void DeactivateProxy()
        {
            if (_mode == RagdollMode.Dead || _mode == RagdollMode.Frozen)
            {
                for (int i = 0; _skins != null && i < _skins.Length; i++)
                {
                    var skin = _skins[i];
                    if (skin == null) continue;
                    skin.updateWhenOffscreen = _originalOffscreenUpdates[i];
                    if (!_originalOffscreenUpdates[i])
                        skin.localBounds = _originalBounds[i];
                }
                SetSpineLimits(0f);
                if (_settleWeight > 0f)
                {
                    SetAngularDamping(_bodyAngularDrag);
                    _settleWeight = 0f;
                }
            }
            _mode = RagdollMode.Off;
            enabled = false;
            if (_proxyRoot != null)
                _proxyRoot.gameObject.SetActive(false);
        }

        private void FreezeCorpse()
        {
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body == null)
                    continue;

                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                }
                _dynamic[i] = false;
            }
            // 정착한 시체는 마지막 물리 자세의 표시 범위만 유지한다.
            for (int i = 0; _skins != null && i < _skins.Length; i++)
            {
                var skin = _skins[i];
                if (skin == null || _originalOffscreenUpdates[i]) continue;
                Bounds settled = skin.localBounds;
                skin.updateWhenOffscreen = false;
                skin.localBounds = settled;
            }
            _mode = RagdollMode.Frozen;
        }

        // ── 매 프레임 ───────────────────────────────────────────────

        private void LateUpdate()
        {
            if (_mode == RagdollMode.Off)
            {
                enabled = false;
                return;
            }

            float dt = Time.deltaTime;
            if (_mode == RagdollMode.DeathPending)
            {
                _pendingDelay -= dt;
                if (_pendingDelay <= 0f)
                    StartDeathNow();
                else
                    return;
            }

            if (_mode == RagdollMode.Impact)
            {
                CaptureAnimatedPose();
                WriteJointTargets();
            }
            UpdateBlendWeights(dt);
            if (_mode == RagdollMode.Impact && !HasAnyImpactLeft())
            {
                DeactivateProxy();
                return;
            }

            ApplyBlendedPose();
        }

        private void FixedUpdate()
        {
            if (_mode != RagdollMode.Impact && _mode != RagdollMode.Dead)
                return;

            if (_mode == RagdollMode.Dead && _settleWeight < 1f)
                UpdateSettling(s_deathSettings, Time.fixedDeltaTime);
            if (_mode == RagdollMode.Dead && HasComeToRest(s_deathSettings, Time.fixedDeltaTime))
            {
                FreezeCorpse();
                return;
            }

            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.body == null)
                    continue;

                if (!_dynamic[i])
                {
                    bone.body.MovePosition(_animPos[i]);
                    bone.body.MoveRotation(_animRot[i]);
                    continue;
                }

                if (bone.joint != null)
                    bone.joint.slerpDrive = BuildDrive(i);
            }
        }

        private void UpdateSettling(RagdollDeathSettingsSO settings, float dt)
        {
            if (_spineLimits == null || _spineLimits.Count == 0 || settings == null
                || settings.settledAngularDamping <= _bodyAngularDrag || _deadAge < settings.settleDelaySeconds)
                return;

            // 구르거나 경사를 따라 움직이는 동안은 감쇠 증가를 보류한다. 손발의 반동은 허용한다.
            float speedSquared = settings.settleSpeed * settings.settleSpeed;
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.parentIndex >= 0 && bone.region != RagdollRegion.Spine)
                    continue;
                if (bone.body != null && bone.body.linearVelocity.sqrMagnitude >= speedSquared)
                    return;
            }

            _settleWeight = Mathf.Clamp01(_settleWeight + dt / Mathf.Max(0.01f, settings.settleRampSeconds));
            SetAngularDamping(Mathf.Lerp(_bodyAngularDrag, settings.settledAngularDamping, _settleWeight));
        }

        /// <summary>모든 본이 느려진 상태가 이어졌는지 판정한다. 큰 리그는 멈춘 뒤에도 접촉과 관절 제한이 다퉈 떨리므로 일찍 정지시킨다.</summary>
        private bool HasComeToRest(RagdollDeathSettingsSO settings, float dt)
        {
            if (settings == null || settings.restSpeed <= 0f
                || _deadAge < Mathf.Max(settings.settleDelaySeconds, _deathBlendSeconds))
                return false;

            float speedSquared = settings.restSpeed * settings.restSpeed;
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body != null && body.linearVelocity.sqrMagnitude >= speedSquared)
                {
                    _restAge = 0f;
                    return false;
                }
            }

            _restAge += dt;
            return _restAge >= settings.restHoldSeconds;
        }

        private void SetGravity(bool enabled)
        {
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body != null)
                    body.useGravity = enabled;
            }
        }

        private void SetAngularDamping(float damping)
        {
            for (int i = 0; i < _count; i++)
            {
                Rigidbody body = _bones[i].body;
                if (body != null)
                    body.angularDamping = damping;
            }
        }

        private void CaptureAnimatedPose()
        {
            for (int i = 0; i < _count; i++)
            {
                Transform source = _bones[i].source;
                if (source == null)
                    continue;

                _animPos[i] = source.position;
                _animRot[i] = source.rotation;
            }
        }

        private void UpdateBlendWeights(float dt)
        {
            if (_mode == RagdollMode.Dead)
            {
                _deadAge += dt;
                float ramp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_deadAge / _deathBlendSeconds));
                for (int i = 0; i < _count; i++)
                    _blend[i] = ramp;

                if (_deadAge >= _freezeAfterSeconds)
                    FreezeCorpse();
                return;
            }

            if (_mode == RagdollMode.Frozen)
                return;

            for (int i = 0; i < _count; i++)
            {
                if (_impactWeight[i] <= 0f)
                {
                    _blend[i] = 0f;
                    continue;
                }

                _impactAge[i] += dt;
                float age = _impactAge[i];
                if (age >= _impactDuration)
                {
                    _impactWeight[i] = 0f;
                    _blend[i] = 0f;
                    continue;
                }

                float attack = Mathf.Clamp01(age / _impactBlendInSeconds);
                float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_impactBlendInSeconds, _impactDuration, age));
                _blend[i] = Mathf.Min(_impactWeight[i], _bones[i].maxBlend) * attack * release;
            }

            RefreshBodyModes();
        }

        private void WriteJointTargets()
        {
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.joint == null || bone.parentIndex < 0)
                    continue;

                Quaternion relative = Quaternion.Inverse(_animRot[bone.parentIndex]) * _animRot[i];
                bone.joint.targetRotation = Quaternion.Inverse(relative) * bone.bindRelativeRotation;
            }
        }

        private void ApplyBlendedPose()
        {
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                float weight = _blend[i];
                if (weight <= ActiveBlendEpsilon || bone.body == null || bone.source == null)
                    continue;

                if (bone.parentIndex < 0)
                    bone.source.position = Vector3.Lerp(_animPos[i], bone.body.position, weight);
                bone.source.rotation = Quaternion.Slerp(_animRot[i], bone.body.rotation, weight);
            }
        }

        private bool HasAnyImpactLeft()
        {
            for (int i = 0; i < _count; i++)
            {
                if (_impactWeight[i] > 0f)
                    return true;
            }
            return false;
        }

        // ── 구동·모드 ───────────────────────────────────────────────

        private JointDrive BuildDrive(int index)
        {
            float strength = ComputeDriveStrength(index);
            float omega = 2f * Mathf.PI * _driveFrequency;
            // 사망 자세의 늘어짐은 기존 조정값을 유지하고, 모션으로 돌아와야 하는 피격에만 하위 본 관성을 반영한다.
            float inertia = _mode == RagdollMode.Dead ? _inertia[index] : _chainInertia[index];
            return new JointDrive
            {
                positionSpring = inertia * omega * omega * strength,
                positionDamper = 2f * _driveDamping * inertia * omega * Mathf.Max(strength, 0.25f),
                maximumForce = float.MaxValue,
            };
        }

        private float ComputeDriveStrength(int index)
        {
            if (_mode == RagdollMode.Dead)
            {
                float residual = s_deathSettings != null ? s_deathSettings.deadMuscleWeight : 0f;
                return Mathf.Lerp(1f, residual, _deadAge / _deathDriveFadeSeconds);
            }

            float t = Mathf.Clamp01(_impactAge[index] / _impactDuration);
            return Mathf.Lerp(_impactDriveStart[index], 1f, t * t);
        }

        private void RefreshBodyModes()
        {
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.body == null)
                    continue;

                bool wantDynamic = _mode == RagdollMode.Dead
                    ? !_anchorRootOnDeath || bone.parentIndex >= 0
                    : bone.parentIndex >= 0 && _impactWeight[i] >= DynamicWeightCutoff;
                if (wantDynamic == _dynamic[i])
                    continue;

                _dynamic[i] = wantDynamic;
                if (wantDynamic)
                {
                    bone.body.position = _animPos[i];
                    bone.body.rotation = _animRot[i];
                    bone.body.isKinematic = false;
                    bone.body.linearVelocity = Vector3.zero;
                    bone.body.angularVelocity = Vector3.zero;
                }
                else
                {
                    bone.body.isKinematic = true;
                }
            }
        }

        private int FindNearestBone(Vector3 worldPoint, bool skipLegs = false)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone.source == null || bone.body == null
                    || (bone.parentIndex < 0 && (_mode == RagdollMode.Impact || _anchorRootOnDeath))
                    || (skipLegs && bone.region == RagdollRegion.Leg)
                    || (_mode == RagdollMode.Impact && bone.impactScale <= 0f))
                    continue;

                Vector3 center = bone.source.TransformPoint(bone.localCenter);
                float distance = (center - worldPoint).magnitude - bone.hitRadius;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }

        private void ComputeGraphDistance(int origin)
        {
            for (int i = 0; i < _count; i++)
                _graphDistance[i] = -1;

            _graphDistance[origin] = 0;
            _bfsQueue.Clear();
            _bfsQueue.Enqueue(origin);
            while (_bfsQueue.Count > 0)
            {
                int current = _bfsQueue.Dequeue();
                int next = _graphDistance[current] + 1;
                int parent = _bones[current].parentIndex;
                if (parent >= 0 && _graphDistance[parent] < 0)
                {
                    _graphDistance[parent] = next;
                    _bfsQueue.Enqueue(parent);
                }

                for (int i = 0; i < _count; i++)
                {
                    if (_bones[i].parentIndex == current && _graphDistance[i] < 0)
                    {
                        _graphDistance[i] = next;
                        _bfsQueue.Enqueue(i);
                    }
                }
            }
        }

        private static float MaxComponent(Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

        // ── 레이어·모터 ─────────────────────────────────────────────

        private static int ResolveRagdollLayer()
        {
            if (s_ragdollLayer != -2)
                return s_ragdollLayer;

            int layer = LayerMask.NameToLayer(RagdollLayerName);
            if (layer < 0)
            {
                Debug.LogWarning($"[ActorRagdoll] '{RagdollLayerName}' 레이어가 없어 '{FallbackLayerName}'를 대신 씁니다. " +
                                 "프로젝트 설정에 Ragdoll 레이어를 추가하세요.");
                layer = LayerMask.NameToLayer(FallbackLayerName);
            }

            s_ragdollLayer = layer;
            return layer;
        }

        /// <summary>렉돌 레이어끼리·액터 레이어와의 충돌을 끈다. 환경과의 충돌은 콜라이더 마스크가 정한다.</summary>
        private static void ConfigureLayerMatrix()
        {
            if (s_layerMatrixConfigured)
                return;

            s_layerMatrixConfigured = true;
            int layer = ResolveRagdollLayer();
            if (layer < 0)
                return;

            for (int other = 0; other < 32; other++)
                Physics.IgnoreLayerCollision(layer, other, true);
        }

        private static void ApplyColliderMask(Rigidbody body, LayerMask mask)
        {
            Collider[] colliders = body.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                // 레이어 매트릭스는 전부 꺼 두었으므로 환경 레이어만 다시 포함시킨다.
                colliders[i].includeLayers = mask;
                colliders[i].excludeLayers = ~mask.value;
            }
        }

        private static void ExcludeLayerFromMotor(KinematicCharacterMotor motor, int layer)
        {
            if (motor == null || layer < 0)
                return;

            motor.CollidableLayers &= ~(1 << layer);
        }

        private sealed class PlayerActorMotorCache
        {
            public KinematicCharacterMotor motor;
        }

        /// <summary>플레이어 KCC가 시체·임팩트 프록시에 걸리지 않게 렉돌 레이어를 충돌 대상에서 뺀다.</summary>
        private static void PatchPlayerMotor()
        {
            if (s_playerMotor != null && s_playerMotor.motor != null)
                return;

            PlayerActor player = UnityEngine.Object.FindFirstObjectByType<PlayerActor>();
            if (player == null)
                return;

            KinematicCharacterMotor motor = player.GetComponentInChildren<KinematicCharacterMotor>(true);
            ExcludeLayerFromMotor(motor, ResolveRagdollLayer());
            s_playerMotor = new PlayerActorMotorCache { motor = motor };
        }

#if UNITY_EDITOR
        /// <summary>렉돌 빌더가 프록시 계층과 본 목록을 프리팹에 기록할 때 쓴다.</summary>
        public void EditorAssignProxy(Transform proxyRoot, List<RagdollBone> bones, bool anchorRoot = false)
        {
            _anchorRootOnDeath = anchorRoot;
            _proxyRoot = proxyRoot;
            _bones = bones;
        }

        private void OnDrawGizmosSelected()
        {
            if (_bones == null)
                return;

            Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.9f);
            for (int i = 0; i < _bones.Count; i++)
            {
                RagdollBone bone = _bones[i];
                if (bone?.source == null)
                    continue;

                Vector3 center = bone.source.TransformPoint(bone.localCenter);
                Gizmos.DrawWireSphere(center, Mathf.Max(0.02f, bone.hitRadius));
                if (bone.parentIndex >= 0 && _bones[bone.parentIndex].source != null)
                    Gizmos.DrawLine(bone.source.position, _bones[bone.parentIndex].source.position);
            }
        }
#endif
    }
}
