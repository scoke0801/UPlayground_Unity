using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UPlayGround.CameraSystem;
using UPlayGround.Data;
using UPlayGround.Data.Config;
using UPlayGround.Data.Path;

namespace UPlayGround.Manager
{
    /// <summary>
    /// TPS 카메라 오케스트레이터.
    /// 실제 로직은 서브시스템(CameraLockOn, CameraCollision 등)에 위임한다.
    /// </summary>
    public partial class CameraManager : BaseManager<CameraManager>, IManager, ICameraStateAccessor, ICameraViewService,
        IAsyncInitializableManager, IUpdatableManager, ILateUpdatableManager, ILockOnTargetService
    {
        [SerializeField] private CameraSettings settings;

        // 등록할 카메라 모드는 CameraSettings SO(settings.enabledModes)에서 읽는다.
        // CameraManager는 런타임 생성될 수 있어 자체 SerializeField로는 설정할 수 없으므로,
        // Addressable로 로드되는 SO를 단일 설정 소스로 사용한다. 비어 있으면 아래 기본값을 쓴다.
        private static readonly CameraModeType[] DefaultEnabledModes =
        {
            CameraModeType.InGame,
            CameraModeType.Free,
            CameraModeType.Dialogue,
            CameraModeType.CameraSnapshotSequence,
            CameraModeType.DialogueCameraReplay,
        };

        private const string SETTINGS_ADDRESSABLE_KEY = "CameraSettings";
        private const string CAMERA_SHAKE_DB_KEY      = "CameraShakeDatabase";
        private const string KILL_CAM_DATA_KEY         = "KillCamData";
        private const string COMBAT_CAMERA_PROFILE_DB_KEY = "CombatCameraProfileDatabase";
        private const string PERFECT_GUARD_FOV_KEY     = "PerfectGuardFOV";
        private const string DIALOGUE_CAMERA_SETTINGS_KEY = "DialogueCameraSettings";

        private CameraLockOn             _lockOn;
        private CameraCollision          _collision;
        private CameraOcclusionFader     _occlusionFader;
        private CameraDistanceController _distanceCtrl;
        private CameraRotationTransition _rotTransition;
        private CameraEffectManager      _effectManager;
        private CameraShaker             _shaker;
        private KillCamController        _killCamController;
        private CombatCameraEventRouter     _combatCameraEventRouter;
        private readonly CameraResolver  _cameraResolver = new CameraResolver();
        private CameraState           _rigState = new CameraState();
        private CameraContext     _cameraContext;
        private CameraDirector     _modeController;

        private Camera    _mainCamera;
        private Transform _target;
        private Transform _cameraPivot;
        private ICameraMotionProvider _targetMotion;
        private bool _movementProvidersCached;

        private float _currentYaw;
        private float _currentPitch;
        private float _currentDistance;
        private float _targetDistance;

        private Vector2 _pendingExternalViewLook;
        private float _pendingExternalViewZoom;

        private Vector3 _cameraOffset;
        private Vector3 _smoothPosition;
        private Vector3 _positionVelocity;
        private Vector3 _offsetVelocity;

        private bool  _isAligning;
        private float _alignTimer;

        private Transform _lookAtOverride;
        private Vector3   _lookAtOverrideOffset;

        private bool _isInputLocked;
        private readonly HashSet<InputLockLease> _inputLocks = new HashSet<InputLockLease>();

        private sealed class InputLockLease : System.IDisposable
        {
            private CameraManager _owner;

            public InputLockLease(CameraManager owner) => _owner = owner;

            public void Dispose()
            {
                if (_owner == null) return;
                _owner._inputLocks.Remove(this);
                _owner.SyncInputLock();
                _owner = null;
            }
        }
        private float _lastManualCameraInputTime = -999f;
        private bool _isCameraInputRegistered;
        private int _lastLockOnToggleFrame = -1;
        private float _lastLockOnToggleTime = -999f;
        private bool _heldCombatStateForSwap;
        private float _holdCombatStateUntilTime = -999f;
        private bool _isSceneCameraInitialized;
        private bool _isSceneCameraReady;
        private bool _isScenePoseApplyPending;
        private Transform _sceneCameraExpectedTarget;
        private int _sceneAlignedRenderFrames;
        private int _sceneCameraInitializationVersion;
        private const int REQUIRED_SCENE_ALIGNED_RENDER_FRAMES = 3;
        private const float SCENE_INIT_DIAGNOSTIC_LOG_INTERVAL = 5f;
        private const float SCENE_PIVOT_ALIGNMENT_TOLERANCE = 0.01f;
        private const float LOCK_ON_TOGGLE_DEBOUNCE_TIME = 0.08f;

        private System.Func<bool> _combatStateProvider;
        private CameraShakeDatabase _cameraShakeDatabase;
        private DialogueCameraSettingsSO _dialogueCameraSettings;

        // 진행 중인 대화 세션의 연출 상태. 대화 계층 모드 전환(Dialogue↔Replay)에 영향받지 않도록
        // 모드가 아니라 매니저가 소유한다.
        private DialogueShotSession _dialogueShotSession;
        private CancellationToken _lifetimeCancellationToken;
        private bool _optionalAssetLoadStarted;
        private LayerMask           _lockOnLayerMask;
        private LayerMask           _collisionLayers;

        #region IManager

        public void Init()
        {
            Debug.Log("[CameraManager] 초기화 시작");
        }

        public async UniTask InitializeAsync(CancellationToken cancellationToken)
        {
            _lifetimeCancellationToken = cancellationToken;
            if (settings == null)
            {
                settings = await CameraRuntimeServices.Adapter.LoadAssetAsync<CameraSettings>(
                    SETTINGS_ADDRESSABLE_KEY,
                    nameof(CameraManager),
                    cancellationToken);
            }

            _lockOnLayerMask = CameraConfig.GetLockOnLayerMask();
            _collisionLayers = CameraConfig.GetCollisionLayerMask();

            RebuildTargetSubsystems(preserveLockOnTarget: false);

            _rotTransition = new CameraRotationTransition();
            _effectManager = new CameraEffectManager(this);
            _combatCameraEventRouter = new CombatCameraEventRouter(this);
            InitializeCameraModes();

            Debug.Log("[CameraManager] 핵심 초기화 완료");
        }

        private async UniTask LoadOptionalCameraAssetsAsync(CancellationToken cancellationToken)
        {
            try
            {
                UniTask cameraShakeTask = LoadCameraShakeDatabase(cancellationToken);
                UniTask dialogueTask = LoadDialogueCameraSettings(cancellationToken);
                UniTask killCamTask = LoadKillCamData(cancellationToken);
                UniTask profileTask = LoadCombatCameraProfileDatabase(cancellationToken);
                UniTask guardFovTask = LoadPerfectGuardFOVData(cancellationToken);
                await UniTask.WhenAll(
                    cameraShakeTask,
                    dialogueTask,
                    killCamTask,
                    profileTask,
                    guardFovTask);

                Debug.Log("[CameraManager] 선택 연출 데이터 로드 완료");
            }
            catch (System.OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // GameManager 종료와 함께 취소된 정상 경로다.
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void AfterInit()
        {
            RegisterCameraInputEvents();

            // UI를 포함한 핵심 런타임 로드가 끝난 뒤 선택 연출 데이터를 요청한다.
            // Addressables I/O 경합이 플레이 가능 시점을 늦추지 않게 한다.
            if (!_optionalAssetLoadStarted)
            {
                _optionalAssetLoadStarted = true;
                LoadOptionalCameraAssetsAsync(_lifetimeCancellationToken).Forget();
            }
        }

        private void RegisterCameraInputEvents()
        {
            if (_isCameraInputRegistered)
                return;

            ICameraRuntimeAdapter runtime = CameraRuntimeServices.Adapter;
            if (runtime == null)
                return;

            runtime.RegisterPlayerAction(
                CameraRuntimeServices.LockOnAction,
                OnLockOnPerformed);
            runtime.RegisterPlayerAction(
                CameraRuntimeServices.LockOnSwitchLeftAction,
                OnLockOnSwitchLeft);
            runtime.RegisterPlayerAction(
                CameraRuntimeServices.LockOnSwitchRightAction,
                OnLockOnSwitchRight);
            _isCameraInputRegistered = true;
        }

        private void UnregisterCameraInputEvents()
        {
            ICameraRuntimeAdapter runtime = CameraRuntimeServices.Adapter;
            if (!_isCameraInputRegistered || runtime == null)
                return;

            runtime.UnregisterPlayerAction(
                CameraRuntimeServices.LockOnAction,
                OnLockOnPerformed);
            runtime.UnregisterPlayerAction(
                CameraRuntimeServices.LockOnSwitchLeftAction,
                OnLockOnSwitchLeft);
            runtime.UnregisterPlayerAction(
                CameraRuntimeServices.LockOnSwitchRightAction,
                OnLockOnSwitchRight);
            _isCameraInputRegistered = false;
        }

        public void Dispose()
        {
            Debug.Log("[CameraManager] 정리 시작");

            _sceneCameraInitializationVersion++;
            _cameraContext?.HitAssist.Reset();
            _effectManager?.DisposeAll();
            _killCamController?.ForceStop();
            _rotTransition?.Cancel();
            _inputLocks.Clear();
            SetInputLock(false);
            _collision?.Dispose();
            _collision = null;
            DisposeGlidingFeedback();
            _occlusionFader?.Dispose();
            _occlusionFader = null;
            settings = null;
            _cameraShakeDatabase = null;
            _dialogueCameraSettings = null;
            _dialogueShotSession = null;
            _killCamController = null;
            _optionalAssetLoadStarted = false;

            if (_cameraPivot != null) Destroy(_cameraPivot.gameObject);

            UnregisterCameraInputEvents();

            Debug.Log("[CameraManager] 정리 완료");
        }

        public void OnSceneChanged(string sceneType)
        {
            DisposeGlidingFeedback();
            int initializationVersion = ++_sceneCameraInitializationVersion;
            _isSceneCameraInitialized = false;
            _isSceneCameraReady = false;
            _isScenePoseApplyPending = false;
            _sceneCameraExpectedTarget = null;
            _sceneAlignedRenderFrames = 0;
            _lockOn?.Release();
            _effectManager?.StopAll(immediate: true);
            _killCamController?.ForceStop();
            _rotTransition?.Cancel();
            _inputLocks.Clear();
            SetInputLock(false);
            _dialogueShotSession = null;
            _modeController?.ForceMode(CameraModeType.InGame);

            // 씬 준비 통보 전에는 카메라를 요구하지 않는다. 타이틀의 별도 연출 카메라도 건드리지 않는다.
            _mainCamera = null;
            _target = null;
            _targetMotion = null;
            SyncCameraContext();
            if (!CameraRuntimeServices.Adapter.RequiresPlayerCamera(sceneType))
                return;

            StartCoroutine(CoInitializeCameraOnSceneChanged(initializationVersion));
        }

        private System.Collections.IEnumerator CoInitializeCameraOnSceneChanged(
            int initializationVersion)
        {
            // 씬 오브젝트의 Start/Awake 순서에 따라 Player와 Camera.main 등록이 늦을 수 있다.
            // 둘 다 준비될 때까지 재수집해 로딩 완료 조건이 영구히 누락되지 않도록 한다.
            // 비정상적으로 준비가 끝나지 않는 경우를 진단할 수 있도록 일정 간격마다 상태를 로그로 남긴다.
            float waitStartedAt = Time.realtimeSinceStartup;
            float lastDiagnosticLogAt = waitStartedAt;
            while (initializationVersion == _sceneCameraInitializationVersion)
            {
                yield return null;

                if (initializationVersion != _sceneCameraInitializationVersion)
                    yield break;

                InitializeCamera();
                if (_target == null || _mainCamera == null || _cameraPivot == null)
                {
                    float now = Time.realtimeSinceStartup;
                    if (now - lastDiagnosticLogAt >= SCENE_INIT_DIAGNOSTIC_LOG_INTERVAL)
                    {
                        lastDiagnosticLogAt = now;
                        Debug.LogWarning(
                            $"[CameraManager] 씬 카메라 초기화가 {now - waitStartedAt:F1}초째 완료되지 않았습니다. " +
                            $"플레이어={_target != null}, 메인카메라={_mainCamera != null}, 피벗={_cameraPivot != null}");
                    }
                    continue;
                }

                RebuildTargetSubsystems(preserveLockOnTarget: false);
                SyncCameraContext();
                SyncRigStateFromFields();
                _isSceneCameraInitialized = true;
                yield break;
            }
        }

        public void OnUpdate()
        {
            // 외부 시점 입력은 받은 다음 프레임에만 유효하다. 포즈를 평가하지 못하는 프레임에도
            // 비워 두어야 카메라가 준비된 순간 밀린 입력이 한꺼번에 튀지 않는다.
            Vector2 externalViewLook = _pendingExternalViewLook;
            float externalViewZoom = _pendingExternalViewZoom;
            _pendingExternalViewLook = Vector2.zero;
            _pendingExternalViewZoom = 0f;

            if (_mainCamera == null
                || _cameraPivot == null
                || _modeController == null
                || !_modeController.CanEvaluatePose(_target))
            {
                return;
            }

            // HideAndDontSave 오브젝트는 Unity 업데이트 루프에서 제외되므로
            // CameraManager가 직접 매 프레임 호출해 Shake/Punch 타이머를 진행한다.
            _shaker?.ManualUpdate(Time.deltaTime);
            SyncCameraContext();
            SyncRigStateFromFields();
            _cameraContext.ExternalViewLook = externalViewLook;
            _cameraContext.ExternalViewZoom = externalViewZoom;
            _modeController?.HandleInput(Time.deltaTime);
            _cameraContext.ExternalViewLook = Vector2.zero;
            _cameraContext.ExternalViewZoom = 0f;
            SyncFieldsFromRigState();
        }

        /// <summary>
        /// 입력 장치를 거치지 않는 외부 시점 조작(에디터 도구의 Game 뷰 조작 등)을 다음 입력 처리에 더한다.
        /// </summary>
        /// <param name="lookDelta">마우스 델타와 같은 픽셀 단위 회전량(+x 오른쪽, +y 위쪽).</param>
        /// <param name="zoomDelta">마우스 휠 노치 단위 줌량(+가 줌인).</param>
        /// <remarks>
        /// 입력을 넣는 쪽이 시점 조작 권한을 가진 것으로 보고 커서 표시·플레이어 조작 차단과 무관하게 반영한다.
        /// 연출 입력 잠금과 락온 규칙은 장치 입력과 똑같이 적용된다.
        /// </remarks>
        public void AddExternalViewInput(Vector2 lookDelta, float zoomDelta)
        {
            _pendingExternalViewLook += lookDelta;
            _pendingExternalViewZoom += zoomDelta;
        }

        public void OnFixedUpdate() { }

        public void OnLateUpdate()
        {
            // 연출 모드에서도 사망·거리 이탈을 정리한다. 구도와 가림은 인게임 파이프라인이 담당한다.
            bool suspendTracking = _modeController?.CurrentModeType != CameraModeType.InGame
                || IsInputLocked() || _lookAtOverride != null || (_rotTransition?.IsActive ?? false);
            _lockOn?.UpdateLifetime(Time.deltaTime, suspendTracking);
            if (_mainCamera == null
                || _cameraPivot == null
                || _modeController == null
                || !_modeController.CanEvaluatePose(_target))
            {
                // 포즈를 평가하지 못하는 프레임에는 시야선 조사가 없으므로 가려진 오브젝트가 복귀한다.
                UpdateGlidingFeedback(false);
                _occlusionFader?.Advance(Time.unscaledDeltaTime);
                return;
            }

            if (_isScenePoseApplyPending
                && _target != null
                && _target == _sceneCameraExpectedTarget)
            {
                Vector3 pivotBase = _target.position + _cameraOffset;
                _cameraPivot.position = pivotBase;
                _smoothPosition = pivotBase;
                _positionVelocity = Vector3.zero;
                _offsetVelocity = Vector3.zero;
            }

            SyncCameraContext();
            SyncRigStateFromFields();
            CameraEffectState fx = _effectManager.UpdateAndComputeState(Time.deltaTime);
            if (_approachDelay.HasValue)
            {
                fx.positionSmoothTimeOverride = _approachDelay;
                fx.fovDelta += _approachFov;
            }
            CameraPose pose = _modeController != null
                ? _modeController.EvaluatePose(Time.deltaTime, fx)
                : CameraPose.FromCamera(_mainCamera, _cameraPivot, _currentYaw, _currentPitch, _targetDistance);

            SyncFieldsFromRigState();
            SyncFieldsFromCameraContext();
            _cameraResolver.Apply(pose, _mainCamera, _cameraPivot);
            _lastPoseFrame = Time.frameCount;
            UpdateGlidingFeedback(!suspendTracking && _target != null);
            SyncRigStateFromFields();

            // 포즈 평가 중 CollisionCameraModifier가 조사한 시야선으로 이번 프레임의 페이드를 진행한다.
            _occlusionFader?.Advance(Time.unscaledDeltaTime);

            if (_isScenePoseApplyPending
                && _target != null
                && _target == _sceneCameraExpectedTarget
                && _mainCamera != null
                && _cameraPivot != null)
            {
                Vector3 expectedPivot = _sceneCameraExpectedTarget.position + _cameraOffset;
                // 최종 피벗은 벽·지형 충돌로 밀려날 수 있으므로 추적 원점의 복원을 판정한다.
                // 실제 포즈 적용은 위 Resolver를 통과한 LateUpdate에서만 집계한다.
                bool aligned = (_smoothPosition - expectedPivot).sqrMagnitude
                               <= SCENE_PIVOT_ALIGNMENT_TOLERANCE
                               * SCENE_PIVOT_ALIGNMENT_TOLERANCE;

                _sceneAlignedRenderFrames = aligned
                    ? _sceneAlignedRenderFrames + 1
                    : 0;

                if (_sceneAlignedRenderFrames >= REQUIRED_SCENE_ALIGNED_RENDER_FRAMES)
                {
                    _isScenePoseApplyPending = false;
                    _isSceneCameraReady = true;
                }
            }
        }

        #endregion

        #region 입력

        private void OnLockOnPerformed(InputAction.CallbackContext ctx)
        {
            if (!CanAcceptLockOnInput()) return;
            if (Time.frameCount == _lastLockOnToggleFrame)
                return;
            if (Time.unscaledTime - _lastLockOnToggleTime < LOCK_ON_TOGGLE_DEBOUNCE_TIME)
                return;

            _lastLockOnToggleFrame = Time.frameCount;
            _lastLockOnToggleTime = Time.unscaledTime;

            if (_lockOn.IsActive)
            {
                _lockOn.Release();
            }
            else
            {
                if (_lockOn.TryActivate())
                    _isAligning = false;
                else
                    StartCameraAlign();
            }
        }

        private void OnLockOnSwitchRight(InputAction.CallbackContext ctx)
        {
            if (!CanAcceptLockOnInput()) return;
            if (ctx.control?.device is Gamepad) return;
            if (_lockOn == null || !_lockOn.IsActive) return;
            _lockOn.SwitchTarget(1);
        }

        private void OnLockOnSwitchLeft(InputAction.CallbackContext ctx)
        {
            if (!CanAcceptLockOnInput()) return;
            if (ctx.control?.device is Gamepad) return;
            if (_lockOn == null || !_lockOn.IsActive) return;
            _lockOn.SwitchTarget(-1);
        }

        private bool CanAcceptLockOnInput()
        {
            ICameraRuntimeAdapter input = CameraRuntimeServices.Adapter;
            return _target != null && _lockOn != null
                && (_modeController?.CurrentMode?.AllowsLockOnInput ?? false)
                && input.IsGameplayInputActive && !input.IsPlayerActionInputSuppressed
                && !Cursor.visible && !IsInputLocked() && _lookAtOverride == null
                && !(_rotTransition?.IsActive ?? false);
        }

        #endregion

        private void CacheMovementController()
        {
            _movementProvidersCached = true;
            _targetMotion = _target != null
                ? _target.GetComponent<ICameraMotionProvider>()
                  ?? _target.GetComponentInParent<ICameraMotionProvider>()
                  ?? _target.GetComponentInChildren<ICameraMotionProvider>()
                : null;
        }

        #region 카메라 정렬

        private void StartCameraAlign()
        {
            _isAligning = true;
            _alignTimer = settings.alignDuration;
        }

        #endregion

        #region 초기화 / 리소스 로드

        private void InitializeCamera()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _target = player.transform;
                CacheMovementController();
            }

            _mainCamera = UnityEngine.Camera.main;
            if (_mainCamera == null)
            {
                // 준비 실패 진단은 호출측에서 경과 시간과 함께 보고한다.
                return;
            }

            if (_cameraPivot == null)
            {
                _cameraPivot = new GameObject("CameraPivot").transform;
                _cameraPivot.SetParent(transform);
            }

            _currentDistance = settings.defaultDistance;
            _targetDistance  = settings.defaultDistance;
            _currentYaw      = 0f;
            _currentPitch    = settings.explorePitch;
            _cameraOffset    = settings.defaultOffset;

            if (_target != null)
            {
                _cameraPivot.position = _target.position + _cameraOffset;
                _smoothPosition       = _cameraPivot.position;
            }
            else
            {
                _cameraPivot.position = _cameraOffset;
                _smoothPosition       = _cameraPivot.position;
            }

            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            _mainCamera.transform.position = _cameraPivot.position + rot * new Vector3(0f, 0f, -_currentDistance);
            _mainCamera.transform.rotation = rot;

            // CameraShaker를 CameraManager 자식으로 붙인다.
            // HideAndDontSave 오브젝트는 Unity 업데이트 루프가 돌지 않으므로
            // Update()를 비활성화하고 CameraManager.OnUpdate()에서 ManualUpdate()를 직접 호출한다.
            if (_shaker == null)
            {
                var shakerGO = new GameObject("CameraShaker");
                shakerGO.transform.SetParent(transform);
                shakerGO.hideFlags = HideFlags.HideInHierarchy; // 하이어라키 노출만 숨김, 업데이트는 정상 동작
                _shaker = shakerGO.AddComponent<CameraShaker>();
                _shaker.SetAutoUpdate(false); // CameraManager가 수동으로 틱을 준다
            }

            _mainCamera.fieldOfView = settings.fovExplore;

            SyncCameraContext();
            SyncRigStateFromFields();
        }

        private void InitializeCameraModes()
        {
            if (_cameraContext == null)
                _cameraContext = new CameraContext(_rigState);

            SyncCameraContext();

            _modeController = new CameraDirector(_cameraContext);

            CameraModeType[] modes = settings != null && settings.enabledModes != null && settings.enabledModes.Length > 0
                ? settings.enabledModes
                : DefaultEnabledModes;

            for (int i = 0; i < modes.Length; i++)
            {
                ICameraBehavior behavior = CreateBehavior(modes[i]);
                if (behavior != null)
                    _modeController.Register(behavior);
            }

            // InGame은 기본 진입 모드이자 다른 모드 종료 시 복귀 대상이므로 누락되지 않도록 보강한다.
            if (!_modeController.IsRegistered(CameraModeType.InGame))
            {
                Debug.LogWarning("[CameraManager] CameraSettings.enabledModes에 InGame이 없어 강제로 등록합니다. SO 설정을 확인하세요.");
                _modeController.Register(new InGameCameraBehavior());
            }

            _modeController.SetMode(CameraModeType.InGame);
        }

        // 인스펙터에서 선택한 모드 타입을 실제 Behavior 인스턴스로 생성한다(타입 안전 팩토리).
        private static ICameraBehavior CreateBehavior(CameraModeType modeType)
        {
            switch (modeType)
            {
                case CameraModeType.InGame:                return new InGameCameraBehavior();
                case CameraModeType.Free:                 return new FreeCameraBehavior();
                case CameraModeType.Dialogue:             return new DialogueCameraBehavior();
                case CameraModeType.CameraSnapshotSequence: return new CameraSnapshotSequenceBehavior();
                case CameraModeType.DialogueCameraReplay: return new DialogueCameraReplayBehavior();
                default:
                    Debug.LogWarning($"[CameraManager] 팩토리에 등록되지 않은 카메라 모드입니다: {modeType}");
                    return null;
            }
        }

        private void RebuildTargetSubsystems(bool preserveLockOnTarget)
        {
            CameraLockOn previousLockOn = _lockOn;
            CameraDistanceController previousDistanceCtrl = _distanceCtrl;
            Transform previousLockOnTarget = preserveLockOnTarget && previousLockOn?.IsActive == true
                ? previousLockOn.CurrentTarget
                : null;

            if (!preserveLockOnTarget)
                previousLockOn?.Release();

            _lockOn = null;
            _collision?.Dispose();
            _collision = null;
            _occlusionFader?.Dispose();
            _occlusionFader = null;
            _distanceCtrl = null;

            if (settings == null || _target == null || _mainCamera == null)
            {
                if (preserveLockOnTarget)
                    previousLockOn?.Release();
                return;
            }

            float initialDistance = Mathf.Clamp(
                _targetDistance > 0f ? _targetDistance : settings.defaultDistance,
                settings.minDistance,
                settings.maxDistance);
            float initialFOV = previousDistanceCtrl?.BaseFOV ?? settings.fovExplore;

            _lockOn = new CameraLockOn(settings, _target, _mainCamera, _lockOnLayerMask, _collisionLayers);
            _lockOn.SetPlayerVelocityProvider(GetPlayerVelocity);
            _occlusionFader = new CameraOcclusionFader(
                settings, _target, _collisionLayers, CameraConfig.GetSolidObstacleLayerMask(),
                CameraConfig.GetFadeProxyLayer());
            // 프록시는 전용 레이어에 있으므로 메인 카메라가 그 레이어를 컬링하지 않아야 그려진다.
            _mainCamera.cullingMask |= _occlusionFader.ProxyLayerMask;
            _collision = new CameraCollision(settings, _target, _collisionLayers, initialDistance, _occlusionFader);
            _distanceCtrl = new CameraDistanceController(settings, _target, _lockOnLayerMask, initialFOV);
            _distanceCtrl.SetPlayerVelocityProvider(GetPlayerVelocity);

            if (preserveLockOnTarget && previousLockOnTarget != null && !_lockOn.TryRestoreTarget(previousLockOnTarget))
                previousLockOn?.Release();
        }

        private void SyncCameraContext()
        {
            if (_cameraContext == null) return;

            _shaker?.SetCollisionContext(_mainCamera, _collision);
            _cameraContext.MainCamera = _mainCamera;
            _cameraContext.Target = _target;
            _cameraContext.CameraPivot = _cameraPivot;
            _cameraContext.Settings = settings;
            _cameraContext.DialogueSettings = _dialogueCameraSettings;
            _cameraContext.DialogueSession = _dialogueShotSession;
            _cameraContext.LockOn = _lockOn;
            _cameraContext.Collision = _collision;
            _cameraContext.OcclusionFader = _occlusionFader;
            _cameraContext.DistanceController = _distanceCtrl;
            _cameraContext.RotationTransition = _rotTransition;
            _cameraContext.CombatStateProvider ??= ResolveCombatState;
            _cameraContext.Motion = GetCameraMotionContext();
            _cameraContext.LastManualInputTime = _lastManualCameraInputTime;
            _cameraContext.StartCameraAlign ??= StartCameraAlign;
            _cameraContext.NotifyManualCameraInput ??= NotifyManualCameraInput;
            _cameraContext.PopCameraMode ??= PopCameraMode;
            _cameraContext.LookAtOverride = _lookAtOverride;
            _cameraContext.LookAtOverrideOffset = _lookAtOverrideOffset;
            _cameraContext.CollisionLayers = _collisionLayers;
            SyncInputLock();
            _cameraContext.ReleaseLegacyInputLock ??= ReleaseLegacyInputLock;
            _cameraContext.IsAligning = _isAligning;
            _cameraContext.AlignTimer = _alignTimer;
            _cameraContext.HasActiveEffects = _effectManager?.HasActiveEffects ?? false;
        }

        private void SyncRigStateFromFields()
        {
            _rigState.CurrentYaw = _currentYaw;
            _rigState.CurrentPitch = _currentPitch;
            _rigState.CurrentDistance = _currentDistance;
            _rigState.TargetDistance = _targetDistance;
            _rigState.CameraOffset = _cameraOffset;
            _rigState.SmoothPosition = _smoothPosition;
            _rigState.PositionVelocity = _positionVelocity;
            _rigState.OffsetVelocity = _offsetVelocity;
        }

        private void SyncFieldsFromCameraContext()
        {
            if (_cameraContext == null) return;

            _isAligning = _cameraContext.IsAligning;
            _alignTimer = _cameraContext.AlignTimer;
        }

        private void SyncFieldsFromRigState()
        {
            _currentYaw = _rigState.CurrentYaw;
            _currentPitch = _rigState.CurrentPitch;
            _currentDistance = _rigState.CurrentDistance;
            _targetDistance = _rigState.TargetDistance;
            _cameraOffset = _rigState.CameraOffset;
            _smoothPosition = _rigState.SmoothPosition;
            _positionVelocity = _rigState.PositionVelocity;
            _offsetVelocity = _rigState.OffsetVelocity;
        }

        private Vector3 GetPlayerVelocity()
        {
            CameraMotionContext motion = GetCameraMotionContext();
            return motion.IsAvailable ? motion.Velocity : Vector3.zero;
        }

        private CameraMotionContext GetCameraMotionContext()
        {
            if (!_movementProvidersCached)
                CacheMovementController();

            return _targetMotion != null &&
                   _targetMotion.TryGetCameraMotionContext(out CameraMotionContext motion)
                ? motion
                : CameraMotionContext.Unavailable;
        }

        private bool ResolveCombatState()
        {
            if (Time.unscaledTime <= _holdCombatStateUntilTime)
                return _heldCombatStateForSwap;

            return _combatStateProvider?.Invoke() ?? false;
        }

        private async UniTask LoadCameraShakeDatabase(CancellationToken cancellationToken)
        {
            try
            {
                _cameraShakeDatabase =
                    await CameraRuntimeServices.Adapter.LoadAssetAsync<CameraShakeDatabase>(
                        CAMERA_SHAKE_DB_KEY,
                        nameof(CameraManager),
                        cancellationToken);
                _cameraShakeDatabase?.Initialize();
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[CameraManager] CameraShakeDatabase 로드 실패: {e.Message}");
            }
        }

        private async UniTask LoadDialogueCameraSettings(CancellationToken cancellationToken)
        {
            try
            {
                _dialogueCameraSettings =
                    await CameraRuntimeServices.Adapter.LoadAssetAsync<DialogueCameraSettingsSO>(
                        DIALOGUE_CAMERA_SETTINGS_KEY,
                        nameof(CameraManager),
                        cancellationToken);
                SyncCameraContext();
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CameraManager] DialogueCameraSettings 로드 실패 또는 미등록: {e.Message}");
            }
        }

        private async UniTask LoadKillCamData(CancellationToken cancellationToken)
        {
            try
            {
                var data = await CameraRuntimeServices.Adapter.LoadAssetAsync<KillCamData>(
                    KILL_CAM_DATA_KEY,
                    nameof(CameraManager),
                    cancellationToken);
                if (data != null) _killCamController = new KillCamController(this, data);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CameraManager] KillCamData 로드 실패: {e.Message}");
            }
        }

        private async UniTask LoadCombatCameraProfileDatabase(CancellationToken cancellationToken)
        {
            try
            {
                var data =
                    await CameraRuntimeServices.Adapter.LoadAssetAsync<CombatCameraProfileDatabaseSO>(
                        COMBAT_CAMERA_PROFILE_DB_KEY,
                        nameof(CameraManager),
                        cancellationToken);
                _combatCameraEventRouter?.SetProfileDatabase(data);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CameraManager] CombatCameraProfileDatabase 로드 실패 또는 미등록: {e.Message}");
            }
        }

        private async UniTask LoadPerfectGuardFOVData(CancellationToken cancellationToken)
        {
            try
            {
                var data = await CameraRuntimeServices.Adapter.LoadAssetAsync<FOVCameraEffectData>(
                    PERFECT_GUARD_FOV_KEY,
                    nameof(CameraManager),
                    cancellationToken);
                _combatCameraEventRouter?.SetPerfectGuardFovData(data);
            }
            catch (System.OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CameraManager] PerfectGuardFOV 로드 실패: {e.Message}");
            }
        }

        #endregion

        #region Public API

        public void SetTarget(Transform newTarget)
        {
            if (_target == newTarget && newTarget != null)
            {
                RefreshTargetReferences();
                return;
            }

            _target = newTarget;
            _cameraContext?.HitAssist.Reset();
            CacheMovementController();
            RebuildTargetSubsystems(preserveLockOnTarget: true);
            SyncCameraContext();
            if (_target == null || _cameraPivot == null) return;

            _cameraPivot.position = _target.position + _cameraOffset;
            _smoothPosition       = _cameraPivot.position;

            if (_mainCamera != null)
            {
                Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
                _mainCamera.transform.position = _cameraPivot.position + rot * new Vector3(0f, 0f, -_currentDistance);
                _mainCamera.transform.rotation = rot;
            }

            SyncRigStateFromFields();
        }

        /// <summary>
        /// 플레이어 루트는 유지한 채 활성 모델이 바뀐 경우 이동 정보 제공자를 다시 찾는다.
        /// </summary>
        public void RefreshTargetReferences()
        {
            CacheMovementController();
            SyncCameraContext();
        }

        public void BlendToGameplay(float duration) => _modeController?.BlendToGameplay(duration);

        /// <summary>
        /// 캐릭터 스왑 중 컴포넌트 참조 갱신으로 전투 상태 판정이 잠깐 흔들려도
        /// 카메라가 일반/전투 오프셋 사이를 왕복하지 않도록 현재 전투 상태를 짧게 고정한다.
        /// </summary>
        public void PreserveCombatStateForCharacterSwap(bool isInCombat, float duration = 0.35f)
        {
            if (!isInCombat)
                return;

            _heldCombatStateForSwap = true;
            _holdCombatStateUntilTime = Mathf.Max(
                _holdCombatStateUntilTime,
                Time.unscaledTime + Mathf.Max(0f, duration));
            SyncCameraContext();
        }

        /// <summary>
        /// 순간이동 시 카메라를 지정 위치로 즉시 스냅한다. SmoothDamp 속도를 초기화해 튐 현상을 방지.
        /// </summary>
        public void SnapToTarget(Vector3 snappedPosition)
        {
            if (_cameraPivot == null) return;
            Vector3 pivotBase     = snappedPosition + _cameraOffset;
            _cameraPivot.position = pivotBase;
            _smoothPosition       = pivotBase;
            _positionVelocity     = Vector3.zero;
            _offsetVelocity       = Vector3.zero;
            if (_mainCamera != null)
            {
                Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
                _mainCamera.transform.position = _cameraPivot.position + rot * new Vector3(0f, 0f, -_currentDistance);
                _mainCamera.transform.rotation = rot;
            }

            SyncRigStateFromFields();
        }

        /// <summary>
        /// 씬 전환 해제 전에 플레이어 기준 카메라 포즈를 강제로 준비한다.
        /// 이 요청 이후 LateUpdate 카메라 파이프라인이 실제 적용돼야 준비 완료로 판정한다.
        /// </summary>
        public bool PrepareSceneCamera(Transform expectedTarget)
        {
            if (!_isSceneCameraInitialized || expectedTarget == null)
                return false;

            _isSceneCameraReady = false;
            _isScenePoseApplyPending = true;
            _sceneCameraExpectedTarget = expectedTarget;
            _sceneAlignedRenderFrames = 0;

            SetTarget(expectedTarget);
            _modeController?.ForceMode(CameraModeType.InGame);
            SnapToTarget(expectedTarget.position);
            SyncCameraContext();
            SyncRigStateFromFields();
            return true;
        }

        public bool IsSceneCameraReadyFor(Transform expectedTarget)
        {
            return _isSceneCameraReady
                   && expectedTarget != null
                   && _target == expectedTarget
                   && _sceneCameraExpectedTarget == expectedTarget;
        }

        public CameraModeType CurrentCameraMode => _modeController?.CurrentModeType ?? CameraModeType.InGame;
        public float PlayerFadeStartDistance => settings != null ? settings.playerFadeStartDistance : 0f;

        public bool SetCameraMode(CameraModeType modeType, CameraModeEnterParams enterParams = null)
        {
            if (modeType == CameraModeType.Dialogue)
            {
                Debug.LogError("[CameraManager] Dialogue 모드는 BeginDialogueSession/PushDialogueCamera 경로로만 진입할 수 있습니다.");
                return false;
            }

            SyncCameraContext();
            return _modeController != null && _modeController.SetMode(modeType, enterParams);
        }

        public bool PushCameraMode(CameraModeType modeType, CameraModeEnterParams enterParams = null)
        {
            if (modeType == CameraModeType.Dialogue)
            {
                Debug.LogError("[CameraManager] Dialogue 모드는 BeginDialogueSession/PushDialogueCamera 경로로만 진입할 수 있습니다.");
                return false;
            }

            SyncCameraContext();
            return _modeController != null && _modeController.PushMode(modeType, enterParams);
        }

        public bool PopCameraMode(CameraModeEnterParams enterParams = null)
        {
            SyncCameraContext();
            return _modeController != null && _modeController.PopMode(enterParams);
        }

        public bool ForceCameraMode(CameraModeType modeType, CameraModeEnterParams enterParams = null)
        {
            if (modeType == CameraModeType.Dialogue)
            {
                Debug.LogError("[CameraManager] Dialogue 모드는 BeginDialogueSession/PushDialogueCamera 경로로만 진입할 수 있습니다.");
                return false;
            }

            SyncCameraContext();
            return _modeController != null && _modeController.ForceMode(modeType, enterParams);
        }

        /// <summary>
        /// 대화 세션을 연다. 가상선(180° 룰)과 인트로 소진 여부를 이 세션이 소유하므로,
        /// 대화 시작 시 반드시 호출하고 종료 시 EndDialogueSession으로 닫아야 한다.
        /// participants의 앞 두 명이 초기 가상선이 되므로 대화의 기본 축이 될 두 인물을 앞에 둔다.
        /// </summary>
        public void BeginDialogueSession(IReadOnlyList<Transform> participants)
        {
            _dialogueShotSession ??= new DialogueShotSession();
            _dialogueShotSession.Begin(
                participants,
                _mainCamera != null ? _mainCamera.transform.position : Vector3.zero);

            SyncCameraContext();
        }

        /// <summary>
        /// 이번 라인의 가상선을 정의하는 두 인물을 갱신한다(3인 이상 대화에서 화자 조합이 바뀌는 경우).
        /// 축은 새 pair에서 다시 잡히지만 카메라가 머무는 쪽은 세션이 고정하므로 시선 매칭은 깨지지 않는다.
        /// </summary>
        public void UpdateDialogueActivePair(Transform subject, Transform partner)
        {
            _dialogueShotSession?.SetActivePair(subject, partner);
        }

        /// <summary>대화 도중 새 인물이 등장했을 때 참여자로 등록한다(그룹 중심 계산에 반영).</summary>
        public void RegisterDialogueParticipant(Transform participant)
        {
            _dialogueShotSession?.RegisterParticipant(participant);
        }

        public void EndDialogueSession()
        {
            _dialogueShotSession = null;
            SyncCameraContext();
        }

        public bool PushDialogueCamera(DialogueShotRequest request)
        {
            if (_dialogueShotSession == null)
            {
                Debug.LogError("[CameraManager] 대화 세션이 없습니다. BeginDialogueSession을 먼저 호출해야 합니다.");
                return false;
            }

            if (request.Speaker == null || request.SequenceId <= 0)
            {
                Debug.LogError("[CameraManager] DialogueShotRequest에는 화자와 1 이상의 SequenceId가 필요합니다.");
                return false;
            }

            // 동일 요청 재진입은 OnEnter 재호출로 보간 상태가 끊기지 않도록 no-op 처리
            if (_modeController != null
                && _modeController.CurrentMode is DialogueCameraBehavior currentDialogue
                && currentDialogue.IsSameShot(request))
            {
                return true;
            }

            return EnterDialogueLayerMode(CameraModeType.Dialogue, new CameraModeEnterParams
            {
                PrimaryTarget = request.Speaker,
                SecondaryTarget = request.Listener,
                Offset = request.ShoulderOffsetOverride,
                DialogueShot = request,
                HasDialogueShot = true
            });
        }

        /// <summary>
        /// 대화 계층(Dialogue/DialogueCameraReplay) 내부 전환은 스택을 쌓지 않고 교체(SetMode)한다.
        /// 그렇지 않으면 노드마다 Dialogue↔Replay push가 누적돼 대화 종료 시 1회 Pop으로 InGame까지 못 돌아온다.
        /// 대화 계층 밖(InGame 등)에서 진입할 때만 PushMode로 계층을 올린다.
        /// </summary>
        private bool EnterDialogueLayerMode(CameraModeType modeType, CameraModeEnterParams enterParams)
        {
            if (_modeController == null)
                return false;

            bool inDialogueLayer = _modeController.CurrentMode is DialogueCameraBehavior
                                   || _modeController.CurrentMode is DialogueCameraReplayBehavior;

            return inDialogueLayer
                ? _modeController.SetMode(modeType, enterParams)
                : _modeController.PushMode(modeType, enterParams);
        }

        public bool PushFreeCamera(float moveSpeed = 6f, float lookSensitivity = 0.12f)
        {
            return PushCameraMode(CameraModeType.Free, new CameraModeEnterParams
            {
                FreeCameraMoveSpeed = moveSpeed,
                FreeCameraLookSensitivity = lookSensitivity
            });
        }

        public bool IsFreeCameraActive => CurrentCameraMode == CameraModeType.Free;
        public bool IsSceneCameraInitialized => _isSceneCameraInitialized;
        public bool IsSceneCameraReady => _isSceneCameraReady;
        public CombatCameraEventRouter CombatCamera => _combatCameraEventRouter;
        public float TimeSinceLastManualCameraInput => Time.unscaledTime - _lastManualCameraInputTime;
        public float SettingsCombatCameraShakeScale => settings != null ? settings.combatCameraShakeScale : 1f;
        public float SettingsCombatCameraAutoCorrectionScale => settings != null ? settings.combatCameraAutoCorrectionScale : 1f;
        public float SettingsCombatCameraSequenceIntensity => settings != null ? settings.combatCameraSequenceIntensity : 1f;

        public void NotifyManualCameraInput()
        {
            _lastManualCameraInputTime = Time.unscaledTime;
            _cameraContext?.HitAssist.Reset();
        }

        /// <summary>일반 플레이 중의 타격 보정을 프레임 단위로 모아 연출 회전과 분리한다.</summary>
        public void RequestHitCameraAssist(in CameraHitAssist.Request request)
        {
            if (_modeController?.CurrentModeType != CameraModeType.InGame)
                return;
            _cameraContext?.HitAssist.Submit(request);
        }

        public bool PushCameraSnapshotSequence(CameraSnapshotProfile profile, System.Action onComplete = null)
        {
            return PushCameraSnapshotSequence(profile, null, null, onComplete);
        }

        public bool PushCameraSnapshotSequence(
            CameraSnapshotProfile profile,
            CameraSnapshotActorReference? actorAnchor,
            CameraSnapshotActorReference? lookAtTarget,
            System.Action onComplete = null,
            ICameraSnapshotClock clock = null,
            float timeOffset = 0f)
        {
            if (profile == null)
            {
                Debug.LogWarning("[CameraManager] CameraSnapshotProfile이 null입니다.");
                return false;
            }

            if (!CanPushCameraSnapshotSequence(profile))
                return false;

            return PushCameraMode(CameraModeType.CameraSnapshotSequence, new CameraModeEnterParams
            {
                SnapshotProfile = profile,
                SnapshotClock = clock,
                SnapshotTimeOffset = timeOffset,
                HasSnapshotActorAnchorOverride = actorAnchor.HasValue,
                SnapshotActorAnchor = actorAnchor.GetValueOrDefault(),
                HasSnapshotLookAtTargetOverride = lookAtTarget.HasValue,
                SnapshotLookAtTarget = lookAtTarget.GetValueOrDefault(),
                RestorePreviousOnExit = profile.restorePreviousModeOnFinish,
                OnComplete = onComplete
            });
        }

        public bool IsCameraSnapshotSequenceActive(CameraSnapshotProfile profile = null)
        {
            if (_modeController?.CurrentMode is not CameraSnapshotSequenceBehavior snapshotMode)
                return false;

            return profile == null || snapshotMode.ActiveProfile == profile;
        }

        public bool StopCameraSnapshotSequence(CameraSnapshotProfile profile = null)
        {
            if (!IsCameraSnapshotSequenceActive(profile))
                return false;

            return PopCameraMode();
        }

        /// <param name="restorePreviousOnFinish">완료 시 이전 모드 복귀 여부. null이면 녹화 에셋 설정을 따른다.
        /// 대화 중 재생은 false로 호출해 마지막 프레임을 유지(다음 노드가 카메라를 교체)한다.</param>
        public bool PushDialogueCameraRecording(
            DialogueCameraRecordingSO recording,
            CameraSnapshotActorReference? anchorOverride = null,
            System.Action onComplete = null,
            bool? restorePreviousOnFinish = null)
        {
            if (recording == null)
            {
                Debug.LogWarning("[CameraManager] DialogueCameraRecordingSO이 null입니다.");
                return false;
            }

            if (recording.SampleCount == 0)
            {
                Debug.LogWarning($"[CameraManager] 빈 녹화입니다: {recording.name}");
                return false;
            }

            // 같은 녹화를 재생 중이고 아직 완료 전이면 재진입을 no-op 처리한다.
            // → 대화 "장면"의 여러 노드가 같은 녹화를 가리키면 처음부터 재시작하지 않고 한 번에 연속 재생.
            //   (완료 후엔 가드가 풀려 재진입 시 다시 처음부터 재생)
            if (_modeController != null
                && _modeController.CurrentMode is DialogueCameraReplayBehavior currentReplay
                && currentReplay.ActiveRecording == recording
                && !currentReplay.IsCompleted)
            {
                return true;
            }

            // 대화 계층 내부에서는 스택 누적을 막기 위해 교체 진입한다.
            return EnterDialogueLayerMode(CameraModeType.DialogueCameraReplay, new CameraModeEnterParams
            {
                DialogueRecording = recording,
                HasSnapshotActorAnchorOverride = anchorOverride.HasValue,
                SnapshotActorAnchor = anchorOverride.GetValueOrDefault(),
                RestorePreviousOnExit = restorePreviousOnFinish ?? recording.restorePreviousModeOnFinish,
                OnComplete = onComplete
            });
        }

        public bool IsDialogueCameraRecordingActive(DialogueCameraRecordingSO recording = null)
        {
            if (_modeController?.CurrentMode is not DialogueCameraReplayBehavior replayMode)
                return false;

            return recording == null || replayMode.ActiveRecording == recording;
        }

        public bool StopDialogueCameraRecording(DialogueCameraRecordingSO recording = null)
        {
            if (!IsDialogueCameraRecordingActive(recording))
                return false;

            return PopCameraMode();
        }

        private bool CanPushCameraSnapshotSequence(CameraSnapshotProfile profile)
        {
            if (_modeController?.CurrentMode is not CameraSnapshotSequenceBehavior currentSnapshot)
                return true;

            switch (profile.interruptPolicy)
            {
                case CameraSnapshotInterruptPolicy.Ignore:
                    return false;
                case CameraSnapshotInterruptPolicy.OverrideIfHigherPriority:
                    return profile.priority > currentSnapshot.ActivePriority;
                case CameraSnapshotInterruptPolicy.Restart:
                default:
                    return true;
            }
        }

        public Transform           GetTarget()         => _target;
        public float               GetCurrentYaw()     => _currentYaw;
        public float               GetCurrentPitch()   => _currentPitch;
        public float               GetCurrentDistance() => _targetDistance;
        public Vector3             GetCurrentOffset()  => _cameraOffset;
        public UnityEngine.Camera  GetMainCamera()     => _mainCamera;
        public float               GetCurrentFOV()     => _mainCamera != null ? _mainCamera.fieldOfView : settings.fovExplore;
        public float               GetBaseFOV()        => _distanceCtrl?.BaseFOV ?? settings.fovExplore;
        public float               GetTargetFOV()      => settings.fovExplore;
        public float               GetLockOnRange()    => settings != null ? settings.lockOnRange : 13f;

        public void SetDistance(float distance) =>
            _targetDistance = Mathf.Clamp(distance, settings.minDistance, settings.maxDistance);

        public void SetRotation(float yaw, float pitch)
        {
            _rotTransition.Cancel();
            _currentYaw   = yaw;
            _currentPitch = pitch;
        }

        public void SetRotationSmooth(float yaw, float pitch, float duration, bool unlockOnComplete = false) =>
            SetRotationSmooth(yaw, pitch, duration, null, unlockOnComplete);

        public void SetRotationSmooth(float yaw, float pitch, float duration, AnimationCurve curve, bool unlockOnComplete = false)
        {
            if (duration <= 0f)
            {
                SetRotation(yaw, pitch);
                if (unlockOnComplete) SetInputLock(false);
                return;
            }
            _rotTransition.Start(_currentYaw, _currentPitch, yaw, pitch, duration,
                curve, unlockOnComplete);
        }

        private float? _approachDelay;
        private float _approachFov, _approachLines;

        /// <summary>접근 연출 동안만 추적 지연과 추가 화각을 적용한다.</summary>
        public void SetApproachFeedback(float? delay, float fov, float lines = 0)
        {
            _approachDelay = delay;
            _approachFov = fov;
            _approachLines = lines;
        }

        public void SetCameraOffset(Vector3 offset)            => _cameraOffset  = offset;
        /// <summary>호환용 수동 잠금만 설정한다. 연출별 잠금은 AcquireInputLock으로 소유한다.</summary>
        public void SetInputLock(bool locked)
        {
            _isInputLocked = locked;
            SyncInputLock();
        }

        /// <summary>다른 연출과 독립적으로 해제할 수 있는 입력 잠금을 획득한다.</summary>
        public System.IDisposable AcquireInputLock()
        {
            var lease = new InputLockLease(this);
            _inputLocks.Add(lease);
            SyncInputLock();
            return lease;
        }

        /// <summary>복귀 회전이 끝나거나 대체·취소될 때 소유한 잠금만 해제한다.</summary>
        public void RestoreRotationAndReleaseInputLock(float yaw, float pitch, float duration, System.IDisposable inputLock)
        {
            SetRotationSmooth(yaw, pitch, duration);
            _rotTransition.ReleaseOnCompletion(inputLock);
        }

        private void ReleaseLegacyInputLock() => SetInputLock(false);

        private void SyncInputLock()
        {
            if (_cameraContext != null)
                _cameraContext.IsInputLocked = _isInputLocked || _inputLocks.Count > 0;
        }

        public bool IsInputLocked() => _isInputLocked || _inputLocks.Count > 0
            || (_cameraContext?.IsModeInputLocked ?? false);
        public void ReleaseLockOn()                            => _lockOn?.Release();
        public void SetCombatStateProvider(System.Func<bool> p)
        {
            _combatStateProvider = p;
            SyncCameraContext();
        }

        // ── Shake / Punch ──────────────────────────────────────────────
        // 쉐이크는 가산형 보이스 — 호출마다 보이스가 추가되어 합산된다.
        // strength: 설정 슬라이더 × 카덴스 등 외부 강도 배율. hitWorldPos: 거리 감쇠용(없으면 null).
        public void StartShake(CameraShakeData data) => StartShake(data, Vector3.zero, 1f, null);

        /// <summary>hitDirection을 주면 Rotation 모드에서 Pitch/Yaw 방향 매칭을 적용한다.</summary>
        public void StartShake(CameraShakeData data, Vector3 hitDirection) => StartShake(data, hitDirection, 1f, null);

        public void StartShake(CameraShakeData data, Vector3 hitDirection, float strength, Vector3? hitWorldPos)
        {
            if (data == null || _shaker == null) return;
            float scaled = strength * ComputeDistanceAttenuation(data, hitWorldPos);
            if (scaled <= 0f) return;
            _shaker.PlayShake(data, hitDirection, scaled);
        }

        public void StartShake(string key) => StartShake(key, Vector3.zero, 1f, null);

        public void StartShake(string key, Vector3 hitDirection) => StartShake(key, hitDirection, 1f, null);

        public void StartShake(string key, Vector3 hitDirection, float strength, Vector3? hitWorldPos)
        {
            if (_cameraShakeDatabase != null)
                StartShake(_cameraShakeDatabase.GetShakeData(key), hitDirection, strength, hitWorldPos);
        }

        public void StartShake(CameraShakeIdType key) => StartShake(key.ToKey(), Vector3.zero, 1f, null);

        public void StartShake(CameraShakeIdType key, Vector3 hitDirection) => StartShake(key.ToKey(), hitDirection, 1f, null);

        public void StartShake(CameraShakeIdType key, Vector3 hitDirection, float strength, Vector3? hitWorldPos) =>
            StartShake(key.ToKey(), hitDirection, strength, hitWorldPos);

        /// <summary>거리 감쇠(Tier 3-H): 발생원이 멀수록 강도 감소. 옵트인 SO + 유효 위치에서만.</summary>
        private float ComputeDistanceAttenuation(CameraShakeData data, Vector3? hitWorldPos)
        {
            if (data == null || !data.AttenuateByDistance) return 1f;
            if (data.AttenuationRange <= 0f) return 1f;
            if (!hitWorldPos.HasValue || _mainCamera == null) return 1f; // 위치 불명이면 감쇠 생략

            float dist = Vector3.Distance(_mainCamera.transform.position, hitWorldPos.Value);
            return Mathf.Clamp01(1f - dist / data.AttenuationRange);
        }

        public void StopShake() => _shaker?.StopShake();

        /// <summary>
        /// 시네마틱 등 별도 렌더 카메라가 현재 쉐이크 보이스를 함께 출력하도록 등록한다.
        /// </summary>
        public void RegisterShakeCamera(Camera camera) => _shaker?.RegisterRuntimeCamera(camera);

        public void UnregisterShakeCamera(Camera camera) => _shaker?.UnregisterRuntimeCamera(camera);

        public void Punch(Vector3 direction, float strength, float duration = 0.15f) =>
            _shaker?.Punch(direction, strength, duration);

        // ── KillCam ────────────────────────────────────────────────────
        public bool TryKillCam(Transform victim) =>
            _killCamController != null && _killCamController.TryExecute(victim);

        public bool CanStartKillCamWithoutChance(Transform victim) =>
            _killCamController != null && _killCamController.CanExecuteWithoutChance(victim);

        public bool TryKillCamWithoutChance(Transform victim) =>
            _killCamController != null && _killCamController.TryExecuteWithoutChance(victim);

        public bool IsKillCamPlaying => _killCamController?.IsPlaying ?? false;

        // ── LockOn ─────────────────────────────────────────────────────
        public bool      IsLockOnActive()  => _lockOn?.IsActive ?? false;
        public Transform GetLockOnTarget() => _lockOn?.LiveTarget;

        // ── LookAt Override ────────────────────────────────────────────
        public void SetLookAtOverride(Transform lookAt, Vector3 offset = default)
        {
            _lookAtOverride       = lookAt;
            _lookAtOverrideOffset = offset;
        }

        public void ClearLookAtOverride()
        {
            _lookAtOverride       = null;
            _lookAtOverrideOffset = Vector3.zero;
        }

        // ── Effect ─────────────────────────────────────────────────────
        private int _lastPoseFrame = -1;

        internal void PlayHitFocus(float degrees, float duration)
        {
            if (_effectManager == null || _mainCamera == null || CurrentCameraMode != CameraModeType.InGame) return;
            float change = _effectManager.PlayHitFocus(degrees, duration);
            // 본 평가 후의 무기 충돌은 카메라 포즈보다 늦게 올 수 있다. 이미 그린 배율과의 차이만 보정한다.
            if (_lastPoseFrame == Time.frameCount && change > 0f)
                _mainCamera.fieldOfView = Mathf.Max(1f, _mainCamera.fieldOfView - change);
        }
        public ICameraEffect PlayEffect(CameraEffectData data)                    => _effectManager.PlayEffect(data);
        public void StopEffect(ICameraEffect effect, bool immediate = false)      => _effectManager?.StopEffect(effect, immediate);
        public void StopEffect(string effectId, bool immediate = false)           => _effectManager?.StopEffectById(effectId, immediate);
        public void StopAllEffects(bool immediate = false)                        => _effectManager?.StopAll(immediate);
        public bool HasActiveEffects                                               => _effectManager?.HasActiveEffects ?? false;

        // ── 런타임 튜닝 ────────────────────────────────────────────────
        public void SetDefaultOffset(Vector3 offset)  => settings.defaultOffset = offset;
        public void SetCombatOffset(Vector3 offset)   => settings.combatOffset  = offset;
        public void SetFOVSettings(float explore, float combat, float lockOn)
        {
            settings.fovExplore = explore;
            settings.fovCombat  = combat;
            settings.fovLockOn  = lockOn;
        }
        public void SetLockOnDistance(float distance) => settings.lockOnDistance = distance;
        public void SetCrowdZoomSettings(float zoomOutDist, float detectRadius, int threshold)
        {
            settings.sweep.distanceRange = new Vector2(settings.sweep.distanceRange.x, Mathf.Max(settings.sweep.distanceRange.x, zoomOutDist));
            settings.crowdDetectRadius    = detectRadius;
            settings.crowdCountForMaxDistance = Mathf.Max(1, threshold);
        }

        #endregion

        #region ICameraStateAccessor

        float              ICameraStateAccessor.CurrentYaw      => _currentYaw;
        float              ICameraStateAccessor.CurrentPitch     => _currentPitch;
        float              ICameraStateAccessor.CurrentDistance  => _currentDistance;
        float              ICameraStateAccessor.TargetDistance   => _targetDistance;
        Vector3            ICameraStateAccessor.CurrentOffset    => _cameraOffset;
        float              ICameraStateAccessor.CurrentFOV       => _mainCamera != null ? _mainCamera.fieldOfView : 60f;
        UnityEngine.Camera ICameraStateAccessor.MainCamera       => _mainCamera;
        Transform          ICameraStateAccessor.Target           => _target;

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            if (_target == null || !Application.isPlaying) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_target.position + _cameraOffset, 0.3f);

            if (_mainCamera != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(_target.position + _cameraOffset, _mainCamera.transform.position);
            }

            bool isLockOn = _lockOn?.IsActive ?? false;
            Gizmos.color = isLockOn ? Color.red : Color.green;
            Gizmos.DrawWireSphere(_target.position, settings.lockOnRange);

            if (isLockOn && _lockOn.CurrentTarget != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(_target.position, _lockOn.CurrentTarget.position);
                Gizmos.DrawWireSphere(_lockOn.CurrentTarget.position, 0.5f);
            }
        }

        #endregion
    }
}
