using UnityEngine;
using UnityEngine.Rendering;
using UPlayGround.Data.Actor;
using UPlayGround.InputDefine;
using UPlayGround.Manager;

namespace UPlayGround
{
    public interface IMonsterIntroView
    {
        void Bind(Camera camera, MonsterIntro intro, Transform actor, string title);
        void Draw(float time, float remaining, Vector2 start, Vector2 end);
        void Release();
    }

    // 연출 중에만 존재한다. 전투 상태와 MotionSet 이벤트는 원래 그래프가 계속 소유한다.
    [DefaultExecutionOrder(10000)]
    public sealed class MonsterIntroPlayer : MonoBehaviour
    {
        private MonsterActor _actor;
        private MonsterIntro _intro;
        private Animator _animator;
        private Camera _camera;
        private IGameTimeService _clock;
        private IInputService _input;
        private int _request;
        private float _elapsed;
        public bool ReachedEnd => _intro != null && _elapsed >= _intro.EndTime + _intro.returnSeconds;
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
        public bool FilmFrontView { get; set; }
        public float FilmFrameSeconds { get; set; }
#endif
        private Quaternion _basis;
        private Pose _gamePose;
        private float _gameFov;
        private bool _overridden;
        private MonsterIntroPose _pose;
        private IMonsterIntroView _view;
        private GameObject _viewRoot;
        private MonsterIntroEffects _effects;
        private float _shakeScale;
        private readonly System.Collections.Generic.List<Cloth> _pausedCloths = new();

        internal static bool TryPlay(MonsterActor actor, MonsterIntro intro)
        {
            if (intro?.clip == null || intro.duration <= 0 || intro.frames == null || intro.frames.Length == 0
                || actor.Animator == null || actor.Animator.GetAnimancerComponent() == null)
                return false;

            var clock = Svc.GameTime;
            var input = Svc.Input;
            var camera = Svc.Camera?.GetMainCamera();
            var animator = actor.Animator.GetAnimator;
            if (clock == null || input == null || camera == null || animator == null
                || clock.IsPaused || input.IsPlayerActionInputSuppressed || input.CurrentLayer != InputLayer.Level_0)
                return false;

            var player = actor.gameObject.AddComponent<MonsterIntroPlayer>();
            player._actor = actor;
            player._intro = intro;
            player._animator = animator;
            player._basis = actor.transform.rotation;
            var path = MonsterIntroLeapPath.Resolve(actor.transform, intro);
            // 기준 자세를 표본 추출하면 클립의 루트 곡선이 배치 위치와 회전을 덮어쓴다.
            var model = animator.transform;
            var placed = new Pose(model.localPosition, model.localRotation);
            Vector3 scale = model.localScale;
            player._pose = new MonsterIntroPose(model, intro, path);
            model.SetLocalPositionAndRotation(placed.position, placed.rotation);
            model.localScale = scale;
            player._effects = new MonsterIntroEffects(actor.transform, intro.effects, path);
            player.PauseCloths();
            var settings = Svc.Settings?.Data;
            player._shakeScale = settings == null ? 1f : settings.screenShake ? settings.cameraShakeScale : 0f;
            if (intro.presentation != null)
            {
                player._viewRoot = Instantiate(intro.presentation);
                player._view = player._viewRoot.GetComponent<IMonsterIntroView>();
                player._view?.Bind(camera, intro, animator.transform, actor.Definition.displayName);
            }
            player._camera = camera;
            player._input = input;
            player._clock = clock;
            player._request = clock.Request(0f);
            input.SetPlayerActionInputSuppressed(true);
            RenderPipelineManager.beginCameraRendering += player.BeginCamera;
            RenderPipelineManager.endCameraRendering += player.EndCamera;
            return true;
        }

        // Cloth는 게임 시간으로만 움직여, 멈춘 동안에는 얼어붙은 천이 연출 자세의 얼굴과 몸을 덮는다.
        private void PauseCloths()
        {
            foreach (var cloth in _animator.GetComponentsInChildren<Cloth>())
            {
                if (!cloth.enabled) continue;
                cloth.enabled = false;
                _pausedCloths.Add(cloth);
            }
        }

        private void ResumeCloths()
        {
            foreach (var cloth in _pausedCloths)
                if (cloth != null) cloth.enabled = true;
            _pausedCloths.Clear();
        }

        private void LateUpdate()
        {
            if (_actor == null || !_actor.IsAlive() || _actor.IsCombatExcluded || _animator == null
                || _camera == null || !_camera.isActiveAndEnabled || _clock.IsPaused
                || _input.CurrentLayer != InputLayer.Level_0 || ReachedEnd)
            {
                enabled = false;
                return;
            }

            // 녹화 중에는 렌더링 부하나 히트스톱과 관계없이 출력 프레임에 맞춰 진행한다.
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
            _elapsed += FilmFrameSeconds > 0f ? FilmFrameSeconds : Time.unscaledDeltaTime;
#else
            _elapsed += Time.unscaledDeltaTime;
#endif
            if (_elapsed >= _intro.EndTime)
            {
                _view?.Draw(1, _intro.EndTime - _elapsed, default, default);
                return;
            }
            // 클립의 루트 곡선이 실제 이동과 배치 회전을 바꾸지 않게 한다.
            Transform root = _animator.transform;
            var pose = new Pose(root.localPosition, root.localRotation);
            Vector3 scale = root.localScale;
            try
            {
                float time = _intro.PlaybackTime(_elapsed);
                _pose.Sample(time, _elapsed);
                if (_viewRoot != null)
                {
                    var frame = _intro.EvaluateCamera(_elapsed, _pose.LeapOffset(_elapsed), _shakeScale);
                    _pose.ProjectCue(_camera, _basis, frame, time, out Vector2 start, out Vector2 end);
                    _view.Draw(time, _intro.EndTime - _elapsed, start, end);
                }
            }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
                enabled = false;
            }
            finally
            {
                root.SetLocalPositionAndRotation(pose.position, pose.rotation);
                root.localScale = scale;
            }
            // 표본 추출이 바꾼 루트를 되돌린 뒤라야 접점이 실제 월드 좌표가 된다.
            _effects.Advance(_elapsed, _pose.ContactPoint());
        }

        private void BeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _camera || _overridden || _elapsed >= _intro.EndTime) return;
            var frame = _intro.EvaluateCamera(_elapsed, _pose.LeapOffset(_elapsed), _shakeScale);
            Vector3 origin = transform.position;
            Vector3 point = origin + _basis * frame.position;
            Quaternion rotation = Quaternion.LookRotation(_basis * (frame.focus - frame.position));
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && UNITY_STANDALONE_WIN
            if (FilmFrontView)
            {
                // 원래의 줌과 높이를 유지하며 좌우 이동만 보스 정면으로 모은다.
                float distance = new Vector2(frame.position.x, frame.position.z).magnitude;
                point = origin + transform.forward * distance + Vector3.up * frame.position.y;
                rotation = Quaternion.LookRotation(origin + transform.rotation * frame.focus - point);
            }
#endif
            _gamePose = new Pose(camera.transform.position, camera.transform.rotation);
            _gameFov = camera.fieldOfView;
            _overridden = true;
            camera.transform.SetPositionAndRotation(point, rotation);
            camera.fieldOfView = frame.fov;
        }

        private void EndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _camera) RestoreCamera();
        }

        private void RestoreCamera()
        {
            if (!_overridden || _camera == null) return;
            _camera.transform.SetPositionAndRotation(_gamePose.position, _gamePose.rotation);
            _camera.fieldOfView = _gameFov;
            _overridden = false;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCamera;
            RenderPipelineManager.endCameraRendering -= EndCamera;
            RestoreCamera();
            _pose?.Restore();
            _effects?.Release();
            _clock?.Release(_request);
            _input?.SetPlayerActionInputSuppressed(false);
            if (_viewRoot != null)
            {
                _view?.Release();
                Destroy(_viewRoot);
            }
            if (_animator != null && _actor != null && _actor.Animator != null)
                _actor.Animator.GetAnimancerComponent()?.Evaluate(0f);
            // 전투 자세로 되돌린 뒤 켜야 천이 연출 자세에서 튀어 오르지 않는다.
            ResumeCloths();
            Destroy(this);
        }
    }

    // 실제 액터와 에디터 촬영이 동일한 포즈를 평가한다.
    internal sealed class MonsterIntroPose
    {
        private readonly Transform _model;
        private readonly MonsterIntro _intro;
        private readonly Transform _motionBone;
        private readonly Transform _prop;
        private readonly Transform _contact;
        private readonly Pose _stance;
        private readonly Transform[] _legs;
        private readonly Pose[] _legPoses;
        private readonly Transform[] _upper;
        private readonly Quaternion[] _reference;
        private readonly Transform[] _fingers;
        private readonly Quaternion[] _fingerRest;
        private readonly Vector3 _originalGrip;
        private readonly Transform _base;
        private readonly Transform _tip;
        private readonly Transform _cueBone;
        private readonly Transform[] _bones;
        private readonly Pose[] _outgoing;
        private readonly Vector3[] _scales;
        private readonly MonsterIntroLeapPath _leapPath;
        private readonly Transform[] _groundBones;
        private readonly float[] _groundClearance;
        private readonly Transform _neck;
        private readonly Transform _head;
        private readonly Vector3 _headForward;

        public MonsterIntroPose(Transform model, MonsterIntro intro, MonsterIntroLeapPath leapPath)
        {
            _model = model;
            _leapPath = leapPath;
            _intro = intro;
            if (intro.stance != null && intro.stance.length > 0 && intro.holdSeconds > 0)
            {
                _bones = model.GetComponentsInChildren<Transform>(true);
                _outgoing = new Pose[_bones.Length];
                _scales = new Vector3[_bones.Length];
            }
            if (!string.IsNullOrEmpty(intro.cueBone)) _cueBone = model.Find(intro.cueBone);
            if (!string.IsNullOrEmpty(intro.motionBone)) _motionBone = model.Find(intro.motionBone);
            if (!string.IsNullOrEmpty(intro.propPath)) _prop = model.Find(intro.propPath);
            if (!string.IsNullOrEmpty(intro.contactPath)) _contact = model.Find(intro.contactPath);
            if (_prop != null)
            {
                _originalGrip = _prop.localPosition;
                _base = _prop.Find("Blade_Base");
                _tip = _prop.Find("Blade_Tip");
                var digits = new System.Collections.Generic.List<Transform>();
                foreach (var bone in _prop.parent.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name.StartsWith("thumb") || bone.name.Contains("metacarpal")) continue;
                    if (bone.name.EndsWith("_01_r") || bone.name.EndsWith("_02_r") || bone.name.EndsWith("_03_r"))
                        digits.Add(bone);
                }
                _fingers = digits.ToArray();
                _fingerRest = new Quaternion[_fingers.Length];
                for (int i = 0; i < _fingers.Length; i++) _fingerRest[i] = _fingers[i].localRotation;
            }
            if (_motionBone == null || intro.stance == null) return;
            var legs = new System.Collections.Generic.List<Transform>();
            foreach (string chain in intro.plantedChains)
            {
                var thigh = _motionBone.Find(chain);
                if (thigh != null) legs.AddRange(thigh.GetComponentsInChildren<Transform>(true));
            }
            _legs = legs.ToArray();
            _legPoses = new Pose[_legs.Length];
            intro.stance.SampleAnimation(model.gameObject, 0);
            _stance = new Pose(_motionBone.localPosition, _motionBone.localRotation);
            for (int i = 0; i < _legs.Length; i++)
                _legPoses[i] = new Pose(_legs[i].localPosition, _legs[i].localRotation);
            if (intro.LeapSeconds > 0 || intro.finaleGrounded)
            {
                var animator = model.GetComponent<Animator>();
                FindGroundBones(animator, out _groundBones, out _groundClearance);
                _neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                _head = animator.GetBoneTransform(HumanBodyBones.Head);
                if (_head != null) _headForward = Quaternion.Inverse(_head.rotation) * model.forward;
            }
            if (intro.steadyWeight <= 0 || string.IsNullOrEmpty(intro.steadyChain)) return;
            var end = _motionBone.Find(intro.steadyChain);
            if (end == null) return;
            var chainBones = new System.Collections.Generic.List<Transform>();
            for (var bone = end; bone != _motionBone; bone = bone.parent) chainBones.Add(bone);
            _upper = chainBones.ToArray();
            _reference = new Quaternion[_upper.Length];
            intro.clip.SampleAnimation(model.gameObject, intro.clip.length * intro.steadyReference);
            for (int i = 0; i < _upper.Length; i++) _reference[i] = _upper[i].localRotation;
        }

        // 대기 자세에서 발이 바닥에 닿아 있을 때의 본 높이를 접지 기준으로 삼는다.
        private void FindGroundBones(Animator animator, out Transform[] bones, out float[] clearance)
        {
            var found = new System.Collections.Generic.List<Transform>();
            var heights = new System.Collections.Generic.List<float>();
            void Add(HumanBodyBones id, float? radius)
            {
                var bone = animator.GetBoneTransform(id);
                if (bone == null) return;
                found.Add(bone);
                heights.Add(radius ?? _model.InverseTransformPoint(bone.position).y);
            }
            Add(HumanBodyBones.LeftFoot, null);
            Add(HumanBodyBones.RightFoot, null);
            Add(HumanBodyBones.LeftToes, null);
            Add(HumanBodyBones.RightToes, null);
            Add(HumanBodyBones.LeftLowerLeg, _intro.leap.kneeRadius);
            Add(HumanBodyBones.RightLowerLeg, _intro.leap.kneeRadius);
            bones = found.ToArray();
            clearance = heights.ToArray();
        }

        public void Restore()
        {
            if (_prop != null) _prop.localPosition = _originalGrip;
            ResetFingers();
        }

        // 회전 키가 생략된 손가락에 이전 프레임의 굽힘이 누적되지 않도록 한다.
        private void ResetFingers()
        {
            if (_fingers == null) return;
            for (int i = 0; i < _fingers.Length; i++)
                if (_fingers[i] != null) _fingers[i].localRotation = _fingerRest[i];
        }

        private void ApplyGrip()
        {
            if (_prop == null) return;
            _prop.localPosition = _intro.gripPosition;
            for (int i = 0; i < _fingers.Length; i++)
            {
                var finger = _fingers[i];
                float bend = _intro.fingerCurl[i % 3];
                finger.rotation = Quaternion.AngleAxis(bend, _prop.parent.forward) * finger.rotation;
            }
        }

        /// <summary>왼손이 칼날에 닿은 지점을 월드 좌표로 구한다. 소품이 없으면 모델 원점이다.</summary>
        public Vector3 ContactPoint()
        {
            if (_base == null || _tip == null) return _model.position;
            Vector3 axis = _tip.position - _base.position;
            float along = 1f;
            if (_contact != null && axis.sqrMagnitude > Mathf.Epsilon)
            {
                Vector3 touch = _contact.position + _model.TransformVector(_intro.contactOffset);
                along = Mathf.Clamp01(Vector3.Dot(touch - _base.position, axis) / axis.sqrMagnitude);
            }
            return _base.position + axis * along;
        }

        public Vector3 LeapOffset(float elapsed)
        {
            if (elapsed >= _intro.LeapSeconds) return Vector3.zero;
            Vector2 air = _intro.leap.airWindow;
            return _leapPath.Evaluate(Mathf.InverseLerp(air.x, air.y, elapsed / _intro.leap.seconds), _intro.leap.heightCurve);
        }

        public void ProjectCue(Camera camera, Quaternion basis, MonsterIntro.Frame frame, float time,
            out Vector2 start, out Vector2 end)
        {
            Quaternion inverse = Quaternion.Inverse(Quaternion.LookRotation(frame.focus - frame.position));
            float focal = .5f / Mathf.Tan(frame.fov * Mathf.Deg2Rad * .5f);
            Vector2 Project(Vector3 point)
            {
                Vector3 v = inverse * (point - frame.position);
                return Vector2.one * .5f + new Vector2(v.x / camera.aspect, v.y) * (focal / Mathf.Max(.01f, v.z));
            }
            if (_base != null && _tip != null && !_intro.IsImpact(time))
            {
                var toLocal = Quaternion.Inverse(basis);
                start = Project(toLocal * (_base.position - _model.position));
                // 빛은 별도 시간 보간 없이 손목 보정이 끝난 검과 장갑의 접점을 따른다.
                end = Project(toLocal * (ContactPoint() - _model.position));
                return;
            }
            Vector3 origin = _cueBone == null ? _intro.cueOrigin :
                Quaternion.Inverse(basis) * (_cueBone.TransformPoint(_intro.cueOrigin) - _model.position);
            start = Project(origin);
            end = Project(origin + Vector3.right * _intro.cueSize);
        }

        public void Sample(float time, float elapsed)
        {
            if (elapsed < _intro.LeapSeconds)
            {
                SampleLeap(elapsed);
                return;
            }
            // 카메라의 정규화 시간은 1에서 끝나지만 대기는 비배율 초 단위로 계속 진행한다.
            float blend = Mathf.Min(_intro.idleBlendSeconds, _intro.duration);
            float idleTime = elapsed - _intro.LeapSeconds - (_intro.duration - blend);
            if (_bones == null || idleTime < 0)
            {
                SampleEntrance(time);
                return;
            }

            bool mixing = idleTime < blend;
            if (mixing)
            {
                SampleEntrance(time);
                for (int i = 0; i < _bones.Length; i++)
                {
                    var bone = _bones[i];
                    if (bone == null || bone == _model) continue;
                    _outgoing[i] = new Pose(bone.localPosition, bone.localRotation);
                    _scales[i] = bone.localScale;
                }
            }
            var idle = _intro.stance;
            ResetFingers();
            idle.SampleAnimation(_model.gameObject, Mathf.Repeat(idleTime, idle.length));
            ApplyGrip();
            if (!mixing) return;

            float weight = Mathf.SmoothStep(0f, 1f, idleTime / blend);
            for (int i = 0; i < _bones.Length; i++)
            {
                var bone = _bones[i];
                if (bone == null || bone == _model) continue;
                bone.SetLocalPositionAndRotation(
                    Vector3.Lerp(_outgoing[i].position, bone.localPosition, weight),
                    Quaternion.Slerp(_outgoing[i].rotation, bone.localRotation, weight));
                bone.localScale = Vector3.Lerp(_scales[i], bone.localScale, weight);
            }
        }

        // 전투용 도약 클립은 몸을 깊게 숙여 정면 카메라에서 투구가 어깨 뒤로 사라진다.
        private void RaiseHead(MonsterIntro.Leap leap)
        {
            if (_head == null || leap.headLiftLimit <= 0) return;
            Vector3 right = _model.right;
            Vector3 forward = Vector3.ProjectOnPlane(_head.rotation * _headForward, right);
            float pitch = Vector3.SignedAngle(_model.forward, forward, right);
            float lift = Mathf.Clamp(pitch - leap.headPitchLimit, 0, leap.headLiftLimit);
            if (_neck != null)
            {
                lift *= .5f;
                _neck.rotation = Quaternion.AngleAxis(-lift, right) * _neck.rotation;
            }
            _head.rotation = Quaternion.AngleAxis(-lift, right) * _head.rotation;
        }

        private void SampleLeap(float elapsed)
        {
            var leap = _intro.leap;
            ResetFingers();
            leap.clip.SampleAnimation(_model.gameObject, leap.clip.length * leap.clipCurve.Evaluate(elapsed / leap.seconds));
            ApplyGrip();
            RaiseHead(leap);
            PinToGround(LeapOffset(elapsed));
            Vector4 window = leap.propGroundWindow;
            float progress = elapsed / leap.seconds;
            if (window.w > 0)
                LowerPropToGround(leap.propGroundDepth, Mathf.InverseLerp(window.x, window.y, progress)
                    * (1 - Mathf.InverseLerp(window.z, window.w, progress)));
        }

        // 칼이 향한 방위는 그대로 두고 손목의 기울기만 바꿔 끝을 바닥에 댄다.
        private void LowerPropToGround(float depth, float weight)
        {
            if (_tip == null || weight <= 0) return;
            Transform wrist = _prop.parent;
            Vector3 up = _model.up;
            Vector3 arm = _tip.position - wrist.position;
            float drop = Vector3.Dot(wrist.position - _model.position, up) + depth;
            float reach = Mathf.Sqrt(Mathf.Max(0, arm.sqrMagnitude - drop * drop));
            Vector3 direction = Vector3.ProjectOnPlane(arm, up).normalized * reach - up * drop;
            var turn = Quaternion.FromToRotation(arm, direction);
            wrist.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.SmoothStep(0, 1, weight)) * wrist.rotation;
        }

        private void PinToGround(Vector3 offset)
        {
            if (_groundBones == null) return;
            // 클립의 골반 높이는 원본 체형 기준이라 그대로 쓰면 착지한 발이 뜬다.
            // 가장 낮은 발이나 무릎을 바닥에 붙인 뒤 이동만 더한다.
            float lowest = float.MaxValue;
            for (int i = 0; i < _groundBones.Length; i++)
                lowest = Mathf.Min(lowest, _model.InverseTransformPoint(_groundBones[i].position).y - _groundClearance[i]);
            _motionBone.position += _model.TransformVector(offset + Vector3.down * lowest);
        }

        private void SampleEntrance(float time)
        {
            ResetFingers();
            Vector2 range = _intro.clipRange;
            bool hasCurve = _intro.clipCurve != null && _intro.clipCurve.length > 0;
            float source = hasCurve ? _intro.clipCurve.Evaluate(time) : range.y > range.x ? Mathf.Lerp(range.x, range.y, time) : time;
            bool finale = _intro.finale != null && time >= _intro.finaleStart;
            if (finale)
            {
                source = _intro.FinaleSource(time);
                _intro.finale.SampleAnimation(_model.gameObject, _intro.finale.length * source);
            }
            else _intro.clip.SampleAnimation(_model.gameObject, _intro.clip.length * source);
            // 발 고정을 지정한 연출은 후반 클립의 이동과 골반 반동도 제거한다.
            // 손목과 검 끝을 맞추기 전에 다리의 위치 키와 회전 키를 함께 복원한다.
            if (finale && _intro.finaleGrounded) PinToGround(_intro.finaleOffset);
            else if (_legs is { Length: > 0 })
            {
                _motionBone.SetLocalPositionAndRotation(_stance.position, _stance.rotation);
                for (int i = 0; i < _legs.Length; i++)
                    _legs[i].SetLocalPositionAndRotation(_legPoses[i].position, _legPoses[i].rotation);
            }
            else if (finale && _motionBone != null)
                _motionBone.position += _model.TransformVector(_intro.finaleOffset);
            // 골반의 반대 방향으로 흔들리던 척추를 기준 자세에 가깝게 잡은 뒤 손목을 푼다.
            if (!finale && _upper != null)
            {
                for (int i = 0; i < _upper.Length; i++)
                    _upper[i].localRotation = Quaternion.Slerp(_upper[i].localRotation, _reference[i], _intro.steadyWeight);
            }
            if (_prop == null || _contact == null) return;
            ApplyGrip();

            if (finale)
            {
                AlignStrike(source);
                return;
            }
            Vector4 window = _intro.contactWindow;
            float weight = Mathf.InverseLerp(window.x, window.y, source)
                         * (1f - Mathf.InverseLerp(window.z, window.w, source));
            if (weight <= 0) return;

            // 손목을 중심으로 왼손 접촉점과 같은 반경에 놓인 소품 축 위의 점을 구한다.
            // 손목 회전만 풀어 그립과 손바닥 사이의 원래 오프셋을 유지한다.
            Transform wrist = _prop.parent;
            Vector3 target = _contact.position - wrist.position + _model.TransformVector(_intro.contactOffset);
            Vector3 lateral = Vector3.ProjectOnPlane(_prop.position - wrist.position, _prop.forward);
            float along = target.sqrMagnitude - lateral.sqrMagnitude;
            if (along <= 0) return;
            Vector3 from = lateral + _prop.forward * Mathf.Sqrt(along);
            Quaternion solve = Quaternion.FromToRotation(from, target);
            wrist.rotation = Quaternion.Slerp(Quaternion.identity, solve,
                Mathf.SmoothStep(0f, 1f, weight)) * wrist.rotation;
        }

        private void AlignStrike(float source)
        {
            Vector4 w = _intro.strikeWindow;
            if (_tip == null || source <= w.x || source >= w.w) return;
            Transform wrist = _prop.parent;
            Vector3 arm = _tip.position - wrist.position;
            Vector3 up = _model.up;
            float height = Vector3.Dot(wrist.position - _model.position, up) + _intro.strikeDepth;
            Vector3 forward = Vector3.ProjectOnPlane(_model.TransformPoint(_intro.cueOrigin) - wrist.position, up).normalized;
            // 손목에서 검 끝까지의 거리를 유지하며 바닥과 만나는 지점으로 내려찍는다.
            float swing = Mathf.InverseLerp(w.y, w.z, source);
            // 손이 높아 지면에 닿지 않는 동안에도 회전 평면을 고정해 반대 방향 보간을 피한다.
            float angle = Mathf.Acos(Mathf.Clamp(-height / Mathf.Max(arm.magnitude, .001f), -1, 1));
            float pitch = Mathf.SmoothStep(0, angle, swing);
            Vector3 direction = up * Mathf.Cos(pitch) + forward * Mathf.Sin(pitch);
            float release = _intro.FinaleSource(_intro.impactWindow.y);
            float blend = Mathf.InverseLerp(w.x, w.y, source) * Mathf.InverseLerp(w.w, release, source);
            var turn = Quaternion.FromToRotation(arm, direction);
            wrist.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.SmoothStep(0, 1, blend)) * wrist.rotation;
        }
    }
}
