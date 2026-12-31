using Animancer;
using KinematicCharacterController;
using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>
    /// Foot IK — 각 발에서 레이를 쏴서 지면에 부착, 골반 하강 및 상체 기울기 보정.
    ///
    /// [동작 원리]
    /// 1. 각 발의 애니메이션 높이 vs 지면 높이로 per-foot IK weight 결정
    ///    - 발이 지면 근처 (stance): weight → 1  (IK가 발을 지형에 밀착)
    ///    - 발이 공중 (swing)      : weight → 0  (애니메이션이 자유롭게 제어)
    ///    → 이동/정지 전환과 무관하게 항상 부드럽게 동작
    /// 2. ForceDisabled = true 시 실제 IK weight는 0으로 두고, 내부 지면 목표는 계속 추적
    /// 3. 각 발 위치에서 아래로 Raycast → 지면 높이(groundY) + 법선 획득
    /// 4. 지면 Y - 루트 Y 기준 → 골반(hip) 보정 (평지에서 가라앉음 없음)
    /// 5. 두 발 법선 평균 → bodyRotation으로 상체 기울기 보정
    /// </summary>
    public class FootIKController : MonoBehaviour
    {
        [Header("Raycast")] [SerializeField] private LayerMask _groundLayers;
        [SerializeField] private float _rayOriginHeight = 0.5f;
        [SerializeField] private float _rayLength = 1.5f;

        [Header("IK")] [SerializeField] private float _footBottomHeight = 0.08f;
        [SerializeField] private float _smoothSpeed = 12f;
        [SerializeField] private float _maxHipDrop = 0.5f;

        [SerializeField, Tooltip("상체 기울기 최대 각도 (도)")]
        private float _maxBodyTiltAngle = 15f;

        [SerializeField, Tooltip("두 발 법선 차이가 이 각도 이하일 때만 상체 기울기 적용 (뾰족한 장애물/급경사 필터링)")]
        private float _maxNormalDiffAngle = 30f;

        [SerializeField, Tooltip("발 회전 보정 최소 법선 Y (미만이면 수직 사용)")]
        private float _minNormalY = 0.5f;

        [Header("Per-Foot Weight")]
        [SerializeField, Tooltip("발이 지면 목표보다 이 높이(m) 이상 들리면 IK weight=0.\n보행 중 swing phase를 자동으로 비활성화하는 임계값.")]
        private float _footLiftThreshold = 0.15f;

        [SerializeField, Tooltip("per-foot weight 변화 속도.")]
        private float _footWeightSpeed = 10f;

        [SerializeField, Tooltip("ForceDisabled 해제 후 전체 weight 페이드 인 속도.")]
        private float _globalFadeSpeed = 8f;

        [SerializeField, Tooltip("ForceDisabled 해제 직후 IK를 다시 켜기 전 대기 시간.\n0이면 weight는 즉시 페이드 인하고, 목표 발 위치만 별도 보간한다.")]
        private float _reenableDelay = 0f;

        [SerializeField, Tooltip("ForceDisabled 해제 직후 IK 목표 높이를 현재 애니메이션 발 높이에서 다시 추적하는 시간.")]
        private float _resumeTargetBlendTime = 0.12f;

        [SerializeField, Tooltip("ForceDisabled 해제 직후 골반/상체 보정 적용을 지연하는 시간.")]
        private float _bodyCorrectionDelay = 0.15f;

        private Animator _animator;
        private UPlayGround.Animation.ActorAnimator _strideSource;
        private KinematicCharacterMotor _motor;

        // 외부(상태머신 등)에서 IK를 강제 비활성화.
        // 비대칭 페이드: 끄는 건 즉시(도약 시 발 stretch 방지), 켜는 건 지연 후 부드럽게(공격 종료 스냅 방지).
        public bool ForceDisabled
        {
            get => _forceDisabled;
            set => SetForceDisabled(value, _reenableDelay, _globalFadeSpeed);
        }

        private bool _forceDisabled;

        private float _globalWeight = 1f; // ForceDisabled 페이드용
        private float _currentGlobalFadeSpeed = 15f;
        private float _reenableTimer;
        private float _resumeTargetBlendTimer;
        private float _bodyCorrectionDelayTimer;
        private bool _initialized;

        private float _leftFootWeight;
        private float _rightFootWeight;

        private float _hipOffset;
        private Quaternion _bodyRotOffset = Quaternion.identity;

        private float _leftFootY, _rightFootY;
        private float _leftToeReach, _rightToeReach;
        private Transform _leftSoleTip, _rightSoleTip;
        private SoleContactProfile _soleProfile;
        private bool _pendingFootBind;
        private Vector3 _leftNormal = Vector3.up;
        private Vector3 _rightNormal = Vector3.up;

        // 디버그
        private Vector3 _dbgLeftOrigin, _dbgRightOrigin;
        private Vector3 _dbgLeftHit, _dbgRightHit;
        private bool _dbgLeftDidHit, _dbgRightDidHit;

        private void Awake()
        {
            _motor = GetComponentInParent<KinematicCharacterMotor>();
            if (_motor == null)
                Debug.LogWarning("[FootIK] KinematicCharacterMotor를 찾을 수 없습니다.", this);

            // 스트리밍 셸에는 아직 Animator가 없으며 모델 연결 시 Refresh가 다시 활성화한다.
            Refresh(GetComponentInChildren<Animator>());
        }

        private void Start()
        {
            // Animancer 내장 Foot IK 비활성화 — 커스텀 IK와 충돌 방지
            // 외부에서 구성한 Animancer 레이어도 동일한 지형 보정 경로를 사용한다.
            var animancer = GetComponentInChildren<AnimancerComponent>();
            if (animancer != null && animancer.Layers.Count > 0)
                DisableAnimancerFootIK(animancer);
        }

        /// <summary>
        /// 모델 교체 시 호출. 이전 Relay를 정리하고 새 Animator에 Relay를 재등록한다.
        /// </summary>
        public void Refresh(Animator newAnimator)
        {
            if (_soleProfile) _soleProfile.Restore();
            _soleProfile = newAnimator ? newAnimator.GetComponent<SoleContactProfile>() : null;
            if (newAnimator == null)
            {
                enabled = false;
                return;
            }

            // 기존 Relay 소유권 해제
            if (_animator != null && _animator.gameObject != gameObject)
            {
                var oldRelay = _animator.gameObject.GetComponent<FootIKRelay>();
                if (oldRelay != null) oldRelay.Owner = null;
            }

            _animator = newAnimator;
            _leftSoleTip = _rightSoleTip = null;
            _leftToeReach = _rightToeReach = 0f;
            _pendingFootBind = true;
            BindFeetIfReady();
            _strideSource = newAnimator.GetComponentInParent<UPlayGround.Animation.ActorAnimator>(true);
            _initialized  = false;

            var animancer = _animator.GetComponent<AnimancerComponent>();
            if (animancer != null)
                DisableAnimancerFootIK(animancer);

            if (_animator.gameObject != gameObject)
            {
                var relay = _animator.gameObject.GetComponent<FootIKRelay>();
                if (relay == null) relay = _animator.gameObject.AddComponent<FootIKRelay>();
                relay.Owner = this;
            }

            enabled = true;
        }

        private void SetForceDisabled(bool value, float reenableDelay, float fadeSpeed)
        {
            if (_forceDisabled == value)
            {
                if (!value)
                {
                    _reenableTimer = Mathf.Max(_reenableTimer, reenableDelay);
                    _currentGlobalFadeSpeed = fadeSpeed;
                }
                return;
            }

            _forceDisabled = value;
            if (value)
            {
                // 즉시 비활성화. 내부 발 목표는 ProcessFootIK에서 계속 추적해 재활성 스냅을 줄인다.
                _globalWeight = 0f;
                _leftFootWeight = 0f;
                _rightFootWeight = 0f;
                _reenableTimer = 0f;
                _currentGlobalFadeSpeed = _globalFadeSpeed;
                _bodyCorrectionDelayTimer = 0f;
            }
            else
            {
                // false로 돌아갈 땐 현재 애니메이션 발 위치에서 지면 IK 목표로 다시 추적한다.
                _globalWeight = 0f;
                _reenableTimer = reenableDelay;
                _currentGlobalFadeSpeed = fadeSpeed;
                _resumeTargetBlendTimer = _resumeTargetBlendTime;
                _bodyCorrectionDelayTimer = _bodyCorrectionDelay;
                _initialized = false;
            }
        }

        private static void DisableAnimancerFootIK(AnimancerComponent animancer)
        {
            for (int i = 0; i < animancer.Layers.Count; i++)
                animancer.Layers[i].ApplyFootIK = false;
        }

        private void OnAnimatorIK(int layerIndex) => ProcessFootIK();

        internal void ProcessFootIK()
        {
            float dt = Time.deltaTime;
            if (dt < Mathf.Epsilon || _animator == null) return;

            if (_pendingFootBind) BindFeetIfReady();
            float smoothT = 1f - Mathf.Exp(-_smoothSpeed * dt);
            float footWeightDt = _footWeightSpeed * dt;

            // ─── 1) 발 애니메이션 위치 & 레이캐스트 ───
            bool grounded = !_forceDisabled && _reenableTimer <= 0f && _motor && _motor.isActiveAndEnabled &&
                _motor.GroundingStatus.IsStableOnGround;
            var space = new FootSpace(_motor, grounded);
            Vector3 leftAnimPos = space.DisplayPoint(_animator.GetIKPosition(AvatarIKGoal.LeftFoot));
            Vector3 rightAnimPos = space.DisplayPoint(_animator.GetIKPosition(AvatarIKGoal.RightFoot));
            if (_strideSource && _strideSource.HasTerrainStride)
                _strideSource.AlignTerrainFeet(_animator, ref leftAnimPos, ref rightAnimPos, grounded);
            float rootY = space.DisplayPoint(transform.position).y;

            bool leftHit = ProbeSole(AvatarIKGoal.LeftFoot, leftAnimPos, grounded ? _leftToeReach : 0f,
                space, rootY, out float leftGroundY, out Vector3 leftNorm, out float leftToeDrop);
            bool rightHit = ProbeSole(AvatarIKGoal.RightFoot, rightAnimPos, grounded ? _rightToeReach : 0f,
                space, rootY, out float rightGroundY, out Vector3 rightNorm, out float rightToeDrop);

#if UNITY_EDITOR
            _dbgLeftOrigin = new Vector3(leftAnimPos.x, rootY + _rayOriginHeight, leftAnimPos.z);
            _dbgRightOrigin = new Vector3(rightAnimPos.x, rootY + _rayOriginHeight, rightAnimPos.z);
            _dbgLeftDidHit = leftHit;
            _dbgRightDidHit = rightHit;
            if (leftHit) _dbgLeftHit = new Vector3(leftAnimPos.x, leftGroundY, leftAnimPos.z);
            if (rightHit) _dbgRightHit = new Vector3(rightAnimPos.x, rightGroundY, rightAnimPos.z);
#endif

            float leftTargetY = leftHit ? leftGroundY + _footBottomHeight : leftAnimPos.y;
            float rightTargetY = rightHit ? rightGroundY + _footBottomHeight : rightAnimPos.y;

            // ─── 2) 발 위치·법선 항상 추적 (IK 비활성 중에도) ───
            if (!_initialized)
            {
                bool resumeBlend = !_forceDisabled && _resumeTargetBlendTimer > 0f;
                _leftFootY = resumeBlend ? leftAnimPos.y : leftTargetY;
                _rightFootY = resumeBlend ? rightAnimPos.y : rightTargetY;
                _leftNormal = leftHit && leftNorm.y >= _minNormalY ? leftNorm : Vector3.up;
                _rightNormal = rightHit && rightNorm.y >= _minNormalY ? rightNorm : Vector3.up;
                _initialized = true;
            }
            else
            {
                float targetSmoothT = smoothT;
                if (!_forceDisabled && _resumeTargetBlendTimer > 0f)
                {
                    _resumeTargetBlendTimer = Mathf.Max(0f, _resumeTargetBlendTimer - dt);
                    float blendSpeed = 1f / Mathf.Max(_resumeTargetBlendTime, 0.001f);
                    targetSmoothT = 1f - Mathf.Exp(-blendSpeed * dt);
                }

                float highestSupport = rootY + _rayOriginHeight + _footBottomHeight;
                _leftFootY = TrackFootHeight(_leftFootY, leftTargetY, targetSmoothT, leftHit, highestSupport);
                _rightFootY = TrackFootHeight(_rightFootY, rightTargetY, targetSmoothT, rightHit, highestSupport);
                _leftNormal = Vector3.Slerp(_leftNormal,
                    leftHit && leftNorm.y >= _minNormalY ? leftNorm : Vector3.up, smoothT);
                _rightNormal = Vector3.Slerp(_rightNormal,
                    rightHit && rightNorm.y >= _minNormalY ? rightNorm : Vector3.up, smoothT);
            }

            // ─── 3) per-foot weight: 발이 지면 근처면 1, 공중이면 0 ───
            // swing 판정은 "루트 대비 들림량"으로 측정 — 지면 기준이 아님!
            // 지면이 발보다 낮은 경우(단차/경계면)에도 IK가 살아있어야 발이 늘어가 부착됨.
            // 오직 애니메이터가 발을 stance 위로 실제로 들어올렸을 때만 weight를 낮춘다.
            float leftLift = leftAnimPos.y - rootY - _footBottomHeight;
            float rightLift = rightAnimPos.y - rootY - _footBottomHeight;
            float targetLeftWeight = leftHit
                ? Mathf.Clamp01(1f - Mathf.Max(0f, leftLift) / _footLiftThreshold)
                : 0f;
            float targetRightWeight = rightHit
                ? Mathf.Clamp01(1f - Mathf.Max(0f, rightLift) / _footLiftThreshold)
                : 0f;

            if (_forceDisabled)
            {
                // 비활성 중에는 지면 목표만 추적하고 weight는 0에 고정한다.
                // 공격 중 weight가 미리 1까지 차올랐다가 해제 프레임에 튀는 것을 막는다.
                _leftFootWeight = 0f;
                _rightFootWeight = 0f;
            }
            else
            {
                _leftFootWeight = Mathf.MoveTowards(_leftFootWeight, targetLeftWeight, footWeightDt);
                _rightFootWeight = Mathf.MoveTowards(_rightFootWeight, targetRightWeight, footWeightDt);
            }

            // ─── 4) ForceDisabled 해제 시 글로벌 weight 페이드 인 ───
            // 비활성 중에도 발 목표는 추적하되, 실제 IK weight는 0으로 유지한다.
            if (_forceDisabled)
            {
                _globalWeight = 0f;
            }
            else if (_reenableTimer > 0f)
            {
                _reenableTimer = Mathf.Max(0f, _reenableTimer - dt);
                _globalWeight = 0f;
            }
            else
            {
                _globalWeight = Mathf.MoveTowards(_globalWeight, 1f, _currentGlobalFadeSpeed * dt);
            }

            if (grounded && _resumeTargetBlendTimer <= 0f)
            {
                if (leftHit && leftNorm.y >= _minNormalY)
                    ClearFloor(leftAnimPos.y, leftTargetY, ref _leftFootY, ref _leftFootWeight);
                if (rightHit && rightNorm.y >= _minNormalY)
                    ClearFloor(rightAnimPos.y, rightTargetY, ref _rightFootY, ref _rightFootWeight);
            }

            float appliedLeft = _leftFootWeight * _globalWeight;
            float appliedRight = _rightFootWeight * _globalWeight;

            // ─── 5) 골반 오프셋 추적 ───
            // 지면 자체가 루트보다 낮을 때만 내림 (평지에서 가라앉음 방지)
            float leftGroundDelta = leftHit ? Mathf.Min(leftGroundY + _footBottomHeight - rootY, 0f) : 0f;
            float rightGroundDelta = rightHit ? Mathf.Min(rightGroundY + _footBottomHeight - rootY, 0f) : 0f;
            float hipTarget = 0f;
            if (leftHit && rightHit) hipTarget = Mathf.Min(leftGroundDelta, rightGroundDelta);
            else if (leftHit) hipTarget = leftGroundDelta;
            else if (rightHit) hipTarget = rightGroundDelta;
            hipTarget = Mathf.Max(hipTarget, -_maxHipDrop);
            _hipOffset = Mathf.Lerp(_hipOffset, hipTarget, smoothT);

            // ─── 6) 상체 기울기 오프셋 추적 ───
            Quaternion targetBodyRot = Quaternion.identity;
            if (leftHit && rightHit &&
                Vector3.Angle(_leftNormal, _rightNormal) <= _maxNormalDiffAngle)
                targetBodyRot = CalculateBodyTilt((_leftNormal + _rightNormal).normalized);
            _bodyRotOffset = Quaternion.Slerp(_bodyRotOffset, targetBodyRot, smoothT);

            // ─── 7) IK 적용 ───
            float avgWeight = (appliedLeft + appliedRight) * 0.5f;

            float bodyWeight = avgWeight;
            if (_bodyCorrectionDelayTimer > 0f)
            {
                _bodyCorrectionDelayTimer = Mathf.Max(0f, _bodyCorrectionDelayTimer - dt);
                bodyWeight = 0f;
            }

            if (bodyWeight > 0.001f)
            {
                _animator.bodyPosition += Vector3.up * _hipOffset * bodyWeight;
                _animator.bodyRotation = Quaternion.Slerp(Quaternion.identity, _bodyRotOffset, bodyWeight)
                                         * _animator.bodyRotation;
            }

            // 아랫단으로 몸이 내려간 뒤에도 뒷발은 윗단에 남는다. 이때 발목을 끌어내리지 않고 발끝만 편다.
            float leftRotation = appliedLeft, rightRotation = appliedRight;
            if (grounded && _resumeTargetBlendTimer <= 0f)
            {
                leftRotation = Mathf.Max(leftRotation, _globalWeight * ToeWeight(leftAnimPos.y - leftTargetY, leftToeDrop));
                rightRotation = Mathf.Max(rightRotation, _globalWeight * ToeWeight(rightAnimPos.y - rightTargetY, rightToeDrop));
            }
            SetFootWeight(AvatarIKGoal.LeftFoot, appliedLeft, leftRotation);
            SetFootWeight(AvatarIKGoal.RightFoot, appliedRight, rightRotation);

            if (leftRotation > 0.001f)
                ApplyFootPosition(AvatarIKGoal.LeftFoot, leftAnimPos, _leftFootY, _leftNormal, space);
            if (rightRotation > 0.001f)
                ApplyFootPosition(AvatarIKGoal.RightFoot, rightAnimPos, _rightFootY, _rightNormal, space);
        }

        // 급강하 후 지면을 찾으면 탐색 범위 위에 남은 공중 높이를 버린다. 단차 안에서는 보간을 유지한다.
        private static float TrackFootHeight(float previous, float target, float blend, bool hit, float highestSupport)
            => hit && previous > highestSupport ? target : Mathf.Lerp(previous, target, blend);

        private bool FootRay(Vector3 footPos, float rootY, out float groundY, out Vector3 normal)
        {
            var origin = new Vector3(footPos.x, rootY + _rayOriginHeight, footPos.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, _rayLength,
                    _groundLayers, QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                normal = hit.normal;
                return true;
            }

            groundY = 0f;
            normal = Vector3.up;
            return false;
        }

        // 물리 갱신 뒤의 본은 아직 이전 위치에 있다. 접지와 높이 추적은 렌더 위치에서 하고
        // IK를 쓸 때만 애니메이터 좌표로 되돌려 단차에서 루트 상승량이 두 번 적용되지 않게 한다.
        private readonly struct FootSpace
        {
            private readonly Vector3 _root;
            private readonly Vector3 _display;
            private readonly Quaternion _rotation;
            private readonly Quaternion _inverse;

            public FootSpace(KinematicCharacterMotor motor, bool grounded)
            {
                _root = _display = Vector3.zero;
                _rotation = _inverse = Quaternion.identity;
                if (!grounded || !KinematicCharacterSystem.Settings || !KinematicCharacterSystem.Settings.Interpolate)
                    return;

                float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
                _root = motor.Transform.position;
                _display = Vector3.Lerp(motor.InitialTickPosition, motor.TransientPosition, t);
                _rotation = Quaternion.Slerp(motor.InitialTickRotation, motor.TransientRotation, t)
                            * Quaternion.Inverse(motor.Transform.rotation);
                _inverse = Quaternion.Inverse(_rotation);
            }

            public Vector3 DisplayPoint(Vector3 p) => _display + _rotation * (p - _root);
            public Vector3 DisplayAxis(Vector3 v) => _rotation * v;
            public Vector3 AnimatorPoint(Vector3 p) => _root + _inverse * (p - _display);
            public Vector3 AnimatorAxis(Vector3 v) => _inverse * v;
        }

        // 모델 교체 직후에는 Animator가 첫 평가를 마치지 않아 발끝 길이가 0으로 고정될 수 있다.
        private void BindFeetIfReady()
        {
            if (!_animator.isInitialized) return;
            _pendingFootBind = false;
            if (!_animator.isHuman) return;
            _leftToeReach = ToeReach(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, out _leftSoleTip);
            _rightToeReach = ToeReach(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, out _rightSoleTip);
        }

        private float ToeReach(HumanBodyBones foot, HumanBodyBones toes, out Transform tip)
        {
            tip = null;
            var ankle = _animator.GetBoneTransform(foot);
            var end = _animator.GetBoneTransform(toes);
            if (end && end.parent == ankle) tip = end.Find("SoleTip");
            // 발끝 본은 발가락의 뿌리에 있다. 발바닥 두께에 비례해 발가락 앞쪽까지 검사한다.
            return ankle && end ? Vector3.Distance(ankle.position, end.position) + _footBottomHeight * 0.5f : 0f;
        }

        // 경사는 이미 발 회전으로 맞춘다. 발끝 쪽에 별도의 디딤면이 있을 때 그 단차만 올린다.
        private static float SupportHeight(float ankle, float toe, Vector3 offset, Vector3 normal, float maxStep)
        {
            if (normal.y <= 0f || toe <= ankle || toe - ankle > maxStep) return ankle;
            float rise = -Vector3.Dot(offset, normal) / normal.y;
            return Mathf.Max(ankle, toe - rise);
        }

        private bool ProbeSole(AvatarIKGoal goal, Vector3 ankle, float reach, in FootSpace space, float rootY,
            out float groundY, out Vector3 normal, out float toeDrop)
        {
            toeDrop = 0f;
            if (!FootRay(ankle, rootY, out groundY, out normal)) return false;
            if (reach <= 0f || normal.y < _minNormalY) return true;

            var forward = space.DisplayAxis(_animator.GetIKRotation(goal) * Vector3.forward);
            var offset = Vector3.ProjectOnPlane(forward, Vector3.up).normalized * reach;
            if (FootRay(ankle + offset, rootY, out float toe, out var toeNormal) && toeNormal.y >= _minNormalY)
                groundY = SupportHeight(groundY, toe, offset, normal, _motor.MaxStepHeight);
            if (groundY > rootY && forward.y < 0f)
                toeDrop = -forward.y * reach;
            return true;
        }

        // 밑창 기준점이 있는 모델만 최종 혼합 자세에서 남은 발끝 관통을 보정한다.
        private void LateUpdate()
        {
            if (_soleProfile) _soleProfile.Restore();
            if ((!_leftSoleTip && !_rightSoleTip && !_soleProfile) || _forceDisabled || _reenableTimer > 0f ||
                !_animator || !_animator.isActiveAndEnabled || !_motor || !_motor.isActiveAndEnabled ||
                !_motor.GroundingStatus.IsStableOnGround) return;

            CorrectSoleTip(_leftSoleTip);
            CorrectSoleTip(_rightSoleTip);
            if (_soleProfile && _soleProfile.isActiveAndEnabled)
            {
                ClearSole(ref _soleProfile.left);
                ClearSole(ref _soleProfile.right);
            }
        }

        private void OnDisable()
        {
            if (_soleProfile) _soleProfile.Restore();
        }

        private void ClearSole(ref SoleContactProfile.Foot foot)
        {
            if (!foot.heel || !foot.toe) return;
            float lift = Mathf.Max(Penetration(foot.heel, foot.heelPoints),
                Penetration(foot.toe, foot.toePoints));
            if (lift > 0f) foot.Raise(lift * _globalWeight);
        }

        private float Penetration(Transform bone, Vector3[] points)
        {
            // 한 부위의 접점은 같은 지면 평면에 투영해 경사에서도 가장 낮은 모서리를 찾는다.
            float rootY = transform.position.y;
            var origin = bone.position;
            if (points == null || points.Length == 0 ||
                !FootRay(origin, rootY, out float floor, out var normal) ||
                normal.y < _minNormalY || floor - rootY > _motor.MaxStepHeight) return 0f;

            float depth = 0f;
            var matrix = bone.localToWorldMatrix;
            foreach (var point in points)
            {
                var offset = matrix.MultiplyVector(point);
                depth = Mathf.Max(depth, floor - origin.y - Vector3.Dot(offset, normal) / normal.y);
            }
            return Mathf.Min(depth, _footBottomHeight);
        }

        private void CorrectSoleTip(Transform tip)
        {
            if (!tip) return;
            var ankle = tip.parent.parent;
            var point = tip.position;
            float rootY = transform.position.y;
            if (point.y > rootY + _motor.MaxStepHeight ||
                !FootRay(point, rootY, out float floor, out var normal) || normal.y < _minNormalY ||
                floor <= point.y || floor - rootY > _motor.MaxStepHeight) return;

            var offset = point - ankle.position;
            var correction = SoleRotation(offset, floor - ankle.position.y);
            ankle.rotation = Quaternion.Slerp(Quaternion.identity, correction, _globalWeight) * ankle.rotation;
        }

        private static Quaternion SoleRotation(Vector3 offset, float targetY)
        {
            // 발목과 발끝 사이 길이를 유지하면서 지면에 닿는 최소 각도까지만 든다.
            var horizontal = Vector3.ProjectOnPlane(offset, Vector3.up);
            if (horizontal.sqrMagnitude < 1e-8f || targetY <= offset.y || targetY >= 0f)
                return Quaternion.identity;
            float reach = Mathf.Sqrt(offset.sqrMagnitude - targetY * targetY);
            return Quaternion.FromToRotation(offset, horizontal.normalized * reach + Vector3.up * targetY);
        }

        private static float ToeWeight(float clearance, float drop)
            => drop > 0f ? Mathf.Clamp01(1f - clearance / drop) : 0f;

        // 발이 디딤면 안으로 들어갈 때만 지연을 제거한다. 내리막과 공격 후 복귀는 원래 보간한다.
        private static void ClearFloor(float footY, float target, ref float filtered, ref float weight)
        {
            filtered = Mathf.Max(filtered, target);
            if (target > footY) weight = 1f;
        }

        private Quaternion CalculateBodyTilt(Vector3 avgNormal)
        {
            Vector3 axis = Vector3.Cross(Vector3.up, avgNormal);
            if (axis.sqrMagnitude < 1e-6f) return Quaternion.identity;
            float angle = Mathf.Min(Vector3.Angle(Vector3.up, avgNormal), _maxBodyTiltAngle);
            return Quaternion.AngleAxis(angle, axis.normalized);
        }

        private void ApplyFootPosition(AvatarIKGoal goal, Vector3 animPos, float targetY, Vector3 normal, in FootSpace space)
        {
            _animator.SetIKPosition(goal, space.AnimatorPoint(new Vector3(animPos.x, targetY, animPos.z)));
            normal = space.AnimatorAxis(normal);

            Quaternion rot = _animator.GetIKRotation(goal);
            Vector3 axis = Vector3.Cross(rot * Vector3.up, normal);
            if (axis.sqrMagnitude > 1e-6f)
                _animator.SetIKRotation(goal,
                    Quaternion.AngleAxis(Vector3.Angle(rot * Vector3.up, normal), axis) * rot);
        }

        private void SetFootWeight(AvatarIKGoal goal, float position, float rotation)
        {
            _animator.SetIKPositionWeight(goal, position);
            _animator.SetIKRotationWeight(goal, rotation);
        }
    }

    /// <summary>
    /// Animator가 FootIKController와 다른 GameObject에 있을 때
    /// OnAnimatorIK 콜백을 FootIKController로 전달하는 릴레이.
    /// </summary>
    internal class FootIKRelay : MonoBehaviour
    {
        internal FootIKController Owner;

        private void OnAnimatorIK(int layerIndex)
        {
            if (Owner != null && Owner.enabled)
                Owner.ProcessFootIK();
        }
    }
}
