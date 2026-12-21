using System.Collections.Generic;
using UnityEngine;

namespace UPlayGround.CameraSystem
{
    /// <summary>
    /// 카메라 모드 등록과 현재 모드 전환을 담당한다.
    /// Dialogue/Free/Cinematic은 후속 단계에서 모드 구현을 추가한다.
    /// </summary>
    public class CameraDirector
    {

        private readonly Dictionary<CameraModeType, ICameraBehavior> _modes = new Dictionary<CameraModeType, ICameraBehavior>();
        private readonly Stack<ICameraBehavior> _modeStack = new Stack<ICameraBehavior>();
        private readonly CameraContext _context;
        private Transform _returnTarget;
        private Vector3 _returnLocalOffset;
        private Quaternion _returnRotation;
        private float _returnFov;
        private float _returnElapsed;
        private float _returnDuration;
        private bool _returnUnscaled;

        public ICameraBehavior CurrentMode { get; private set; }
        public CameraModeType CurrentModeType => CurrentMode?.ModeType ?? CameraModeType.InGame;

        public CameraDirector(CameraContext context)
        {
            _context = context;
        }

        public void Register(ICameraBehavior mode)
        {
            if (mode == null) return;
            _modes[mode.ModeType] = mode;
        }

        public bool IsRegistered(CameraModeType modeType) => _modes.ContainsKey(modeType);

        public bool SetMode(CameraModeType modeType, CameraModeEnterParams enterParams = null)
        {
            if (!_modes.TryGetValue(modeType, out ICameraBehavior nextMode))
            {
                Debug.LogWarning($"[CameraDirector] 등록되지 않은 카메라 모드입니다: {modeType}");
                return false;
            }

            _returnTarget = null;
            if (CurrentMode == nextMode)
            {
                _context.ActiveEnterParams = enterParams ?? CameraModeEnterParams.Empty;
                CurrentMode.OnEnter(_context, _context.ActiveEnterParams);
                return true;
            }

            CurrentMode?.OnExit(_context);
            CurrentMode = nextMode;
            _context.ActiveEnterParams = enterParams ?? CameraModeEnterParams.Empty;
            CurrentMode.OnEnter(_context, _context.ActiveEnterParams);
            return true;
        }

        public bool PushMode(CameraModeType modeType, CameraModeEnterParams enterParams = null)
        {
            if (!_modes.TryGetValue(modeType, out ICameraBehavior nextMode))
            {
                Debug.LogWarning($"[CameraDirector] 등록되지 않은 카메라 모드입니다: {modeType}");
                return false;
            }

            if (CurrentMode == nextMode)
            {
                _context.ActiveEnterParams = enterParams ?? CameraModeEnterParams.Empty;
                CurrentMode.OnEnter(_context, _context.ActiveEnterParams);
                return true;
            }

            _returnTarget = null;
            if (CurrentMode != null)
                _modeStack.Push(CurrentMode);

            CurrentMode?.OnExit(_context);
            CurrentMode = nextMode;
            _context.ActiveEnterParams = enterParams ?? CameraModeEnterParams.Empty;
            CurrentMode.OnEnter(_context, _context.ActiveEnterParams);
            return true;
        }

        public bool PopMode(CameraModeEnterParams enterParams = null)
        {
            if (_modeStack.Count == 0)
                return SetMode(CameraModeType.InGame, enterParams);

            ICameraBehavior previousMode = _modeStack.Pop();
            _returnTarget = null;
            if (previousMode.ModeType == CameraModeType.InGame &&
                CurrentMode is CameraSnapshotSequenceBehavior snapshot &&
                snapshot.ActiveProfile != null &&
                _context.Target != null && _context.MainCamera != null)
            {
                var profile = snapshot.ActiveProfile;
                var camera = _context.MainCamera;
                // 중단(피격 등)은 연출 구도를 붙잡거나 시점을 바꾸지 않고 짧게만 되돌린다.
                bool finishing = snapshot.IsFinishing;
                if (finishing && profile.returnBehindTarget)
                {
                    _context.State.CurrentYaw = _context.Target.eulerAngles.y;
                }
                else if (finishing && profile.keepFinalViewDirection)
                {
                    // 연출 종료 후에도 마지막 카메라가 향한 방향에서 조작을 이어간다.
                    Vector3 angles = camera.transform.eulerAngles;
                    _context.State.CurrentYaw = angles.y;
                    _context.State.CurrentPitch = Mathf.DeltaAngle(0f, angles.x);
                }
                float duration = finishing
                    ? profile.returnBlendDuration
                    : Mathf.Min(profile.returnBlendDuration, profile.interruptedReturnDuration);
                CaptureReturnPose(duration, finishing ? profile.returnHoldDuration : 0f, profile.useUnscaledTime);
            }
            CurrentMode?.OnExit(_context);
            CurrentMode = previousMode;
            _context.ActiveEnterParams = enterParams ?? CameraModeEnterParams.Empty;
            CurrentMode.OnEnter(_context, _context.ActiveEnterParams);
            return true;
        }

        public bool ForceMode(CameraModeType modeType, CameraModeEnterParams enterParams = null)
        {
            _modeStack.Clear();
            return SetMode(modeType, enterParams);
        }

        // 같은 플레이어 루트에서 모델만 교체할 때도 마지막 렌더 구도에서 추적을 이어간다.
        public void BlendToGameplay(float duration)
        {
            if (CurrentModeType == CameraModeType.InGame && duration > 0f)
                CaptureReturnPose(duration, 0f, true);
        }

        private void CaptureReturnPose(float duration, float hold, bool unscaled)
        {
            var camera = _context.MainCamera;
            if (duration <= 0f || !camera || !_context.Target) return;
            _returnTarget = _context.Target;
            _returnRotation = camera.transform.rotation;
            _returnLocalOffset = Quaternion.Inverse(_returnRotation) * (camera.transform.position - _returnTarget.position);
            _returnFov = camera.fieldOfView;
            _returnElapsed = -hold;
            _returnDuration = duration;
            _returnUnscaled = unscaled;
        }

        public void HandleInput(float deltaTime)
        {
            CurrentMode?.HandleInput(_context, deltaTime);
        }

        /// <summary>현재 모드가 인게임 추적 대상 없이도 포즈를 평가할 수 있는지 판정한다.</summary>
        public bool CanEvaluatePose(Transform primaryTarget)
        {
            return CurrentMode != null
                   && (primaryTarget != null || !CurrentMode.RequiresPrimaryTarget);
        }

        public CameraPose EvaluatePose(float deltaTime, CameraEffectState effectState)
        {
            var mode = CurrentMode;
            CameraPose pose = mode != null
                ? mode.EvaluatePose(_context, deltaTime, effectState)
                : default;

            // 마지막 샷 평가 중 모드가 바뀌면 다음 프레임부터 실제 추적 포즈로 복귀한다.
            if (mode != CurrentMode || _returnTarget == null)
                return pose;

            float previous = Mathf.SmoothStep(0f, 1f, _returnElapsed / _returnDuration);
            _returnElapsed += _returnUnscaled ? Time.unscaledDeltaTime : deltaTime;
            if (_returnTarget != _context.Target || _returnElapsed >= _returnDuration)
            {
                _returnTarget = null;
                return pose;
            }

            // 카메라 공간에서 거리를 보간해 반대편 시점으로 돌아갈 때 인물을 관통하지 않는다.
            // 직전 회전에서 남은 각도를 줄여 도중에 입력 방향이 바뀌어도 공전 방향이 튀지 않게 한다.
            float t = Mathf.SmoothStep(0f, 1f, _returnElapsed / _returnDuration);
            float step = previous < 1f ? (t - previous) / (1f - previous) : 1f;
            Vector3 anchor = _returnTarget.position;
            Vector3 localOffset = Quaternion.Inverse(pose.CameraRotation) * (pose.CameraPosition - anchor);
            _returnRotation = Quaternion.Slerp(_returnRotation, pose.CameraRotation, step);
            pose.CameraRotation = _returnRotation;
            pose.CameraPosition = anchor + _returnRotation * Vector3.Lerp(_returnLocalOffset, localOffset, t);
            pose.FieldOfView = Mathf.Lerp(_returnFov, pose.FieldOfView, t);

            // 추적용 충돌 거리의 감쇠는 한 번만 진행하고 실제 공전 경로의 장애물만 추가 확인한다.
            Vector3 arm = pose.CameraPosition - pose.PivotPosition;
            float length = arm.magnitude;
            if (_context.Collision != null && length > 0.001f)
            {
                Vector3 direction = arm / length;
                float available = _context.Collision.GetAvailableDistance(pose.PivotPosition, direction, length);
                pose.CameraPosition = pose.PivotPosition + direction * Mathf.Min(length, available);
            }
            return pose;
        }
    }
}
