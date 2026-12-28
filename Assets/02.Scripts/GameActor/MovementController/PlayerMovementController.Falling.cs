using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor;
using UPlayGround.State;

namespace UPlayGround.MovementController
{
    /// <summary>
    /// 낙하 감지와 맵 이탈 대비 안전 지점 기록. KCC 갱신 중에는 판정만 남기고,
    /// 피해·순간이동은 PlayerActor가 다음 Update에서 처리한다.
    /// </summary>
    public partial class PlayerMovementController
    {
        [Header("Falling")]
        [Tooltip("낙하 피해·맵 이탈 복귀 수치. 비우면 낙하 시스템이 동작하지 않는다.")]
        public PlayerFallSettingsSO FallSettings;

        private readonly RaycastHit[] _fallProbeHits = new RaycastHit[8];
        private PlayerFallTracker _fallTracker;
        private Vector3 _safePosition;
        private Quaternion _safeRotation;
        private bool _hasSafePosition;
        private float _nextSafeRecordTime;
        private FallSeverity _pendingFallSeverity;
        private float _pendingFallHeight;
        private bool _isVoidFallPending;

        /// <summary>마지막으로 기록한 복귀 지점.</summary>
        public bool TryGetSafePose(out Vector3 position, out Quaternion rotation)
        {
            position = _safePosition;
            rotation = _safeRotation;
            return _hasSafePosition;
        }

        /// <summary>대기 중인 낙하 결과를 한 번만 넘긴다.</summary>
        public bool TryConsumeFall(out FallSeverity severity, out float height, out bool isVoidFall)
        {
            severity = _pendingFallSeverity;
            height = _pendingFallHeight;
            isVoidFall = _isVoidFallPending;
            ClearPendingFall();
            return isVoidFall || severity != FallSeverity.None;
        }

        /// <summary>복귀·부활처럼 이전 낙하를 이어 계산하면 안 되는 시점에 호출한다.</summary>
        public void ResetFallTracking()
        {
            _fallTracker.Reset();
            ClearPendingFall();
        }

        /// <summary>활공 중 지금 놓치면 피해를 받는 높이인지. HUD 경고가 쓴다.</summary>
        public bool IsGlidingAtFallRisk()
        {
            if (FallSettings == null || CurrentState is not PlayerSuperJumpGlidingState { IsGliding: true }) return false;
            Vector3 feet = Motor.TransientPosition;
            if (FootstepWaterSurface.TryGetSurfaceHeight(feet, out float surfaceY) && surfaceY < feet.y) return false;
            return !HasGroundWithin(feet, FallSettings.safeHeight);
        }

        private void UpdateFalling()
        {
            if (FallSettings == null || Actor is not PlayerActor player) return;
            if (!player.IsAlive())
            {
                ResetFallTracking();
                return;
            }

            Vector3 feet = Motor.TransientPosition;
            bool isGrounded = Motor.GroundingStatus.IsStableOnGround;
            FallStep step = _fallTracker.Step(
                feet, isGrounded, ResolveFallTrackingMode(player), FallSettings.teleportStepDistance);

            // 씬 이동·부활 전의 좌표로 되돌리지 않는다.
            if (step.IsTeleported) _hasSafePosition = false;
            if (!_hasSafePosition) StoreSafePose(feet);

            if (IsFallingOutOfWorld(feet, step.AirborneDrop))
            {
                _isVoidFallPending = true;
                return;
            }

            if (step.LandedHeight > 0f && !IsDeepWater())
            {
                FallSeverity severity = PlayerFallRules.Classify(
                    step.LandedHeight, FallSettings.safeHeight, FallSettings.lethalHeight);
                if (severity != FallSeverity.None)
                {
                    _pendingFallSeverity = severity;
                    _pendingFallHeight = step.LandedHeight;
                }
                return;
            }

            if (isGrounded && !player.IsRecoveringFromFall && !player.IsInputSuppressed
                && Time.time >= _nextSafeRecordTime)
            {
                _nextSafeRecordTime = Time.time + FallSettings.safeRecordInterval;
                if (IsSafeToRecord(feet)) StoreSafePose(feet);
            }
        }

        private FallTrackingMode ResolveFallTrackingMode(PlayerActor player)
        {
            if (IsSwimming || IsInWaterfallDrop) return FallTrackingMode.Reset;
            if (CurrentState is PlayerSuperJumpGlidingState gliding)
                return gliding.IsGliding ? FallTrackingMode.Reset : FallTrackingMode.Hold;
            // 연출이 몸을 띄우는 상태에서 얻은 높이는 플레이어가 고른 낙하가 아니다.
            if (player.IsInputSuppressed || player.Techniques?.Leaping == true || CurrentState?.StateId is ActorStateId.Ultimate
                    or ActorStateId.FinishAttack or ActorStateId.SpecialBreakAttack
                    or ActorStateId.Grabbed or ActorStateId.Interaction)
                return FallTrackingMode.Hold;
            return FallTrackingMode.Track;
        }

        private bool IsDeepWater() => TryGetWaterDepth(out float depth, out _) && depth >= SwimEnterDepth;

        /// <summary>바닥도 수면도 없는 곳으로 빠졌는지. 착지할 곳이 있는 긴 낙하는 피해만 받는다.</summary>
        private bool IsFallingOutOfWorld(Vector3 feet, float airborneDrop) =>
            airborneDrop >= FallSettings.voidDropHeight
            && !FootstepWaterSurface.TryGetSurfaceHeight(feet, out _)
            && !HasGroundWithin(feet, FallSettings.voidProbeDepth);

        private bool IsSafeToRecord(Vector3 feet)
        {
            if (CurrentState?.StateId is not (ActorStateId.Idle or ActorStateId.GroundMove
                    or ActorStateId.Stop or ActorStateId.TurnInPlace))
                return false;

            // 움직이거나 무너지는 발판은 돌아왔을 때 그 자리에 없을 수 있다.
            Collider ground = Motor.GroundingStatus.GroundCollider;
            if (ground == null || ground.attachedRigidbody != null) return false;
            if (TryGetWaterDepth(out float depth, out _) && depth >= SwimExitDepth) return false;

            float margin = FallSettings.edgeMargin;
            float step = FallSettings.edgeMaxStep;
            return HasGroundWithin(feet + Vector3.forward * margin, step)
                && HasGroundWithin(feet + Vector3.back * margin, step)
                && HasGroundWithin(feet + Vector3.right * margin, step)
                && HasGroundWithin(feet + Vector3.left * margin, step);
        }

        private bool HasGroundWithin(Vector3 position, float depth)
        {
            const float ProbeLift = 0.5f;
            int count = Physics.RaycastNonAlloc(position + Vector3.up * ProbeLift, Vector3.down,
                _fallProbeHits, ProbeLift + depth, Motor.CollidableLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!_fallProbeHits[i].collider.transform.IsChildOf(transform)) return true;
            return false;
        }

        private void StoreSafePose(Vector3 position)
        {
            _safePosition = position;
            _safeRotation = Motor.TransientRotation;
            _hasSafePosition = true;
        }

        private void ClearPendingFall()
        {
            _pendingFallSeverity = FallSeverity.None;
            _pendingFallHeight = 0f;
            _isVoidFallPending = false;
        }
    }
}
