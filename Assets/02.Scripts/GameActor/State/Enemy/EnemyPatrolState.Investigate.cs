using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;

namespace UPlayGround.State
{
    /// <summary>낌새를 챈 쪽을 돌아보고 살피러 가는 부분. 낌새가 없으면 순찰은 그대로다.</summary>
    public partial class EnemyPatrolState
    {
        // 멈춘 자리에서 작은 움직임에 한 걸음씩 따라붙지 않게 한다.
        private const float RestartDistance = 1f;

        private bool _investigating;
        private bool _investigationBlocked;
        private float _investigationTime;
        private float _investigationMoveCheck;
        private Vector3 _investigationCheckPosition;
        private Vector3 _lookDirection;
        private CombatTurn _lookTurn;

        /// <summary>살피는 동안 순찰 갱신을 대신하고 true를 반환한다.</summary>
        private bool UpdateInvestigation(float deltaTime)
        {
            if (!_context.IsInvestigating)
            {
                if (!_investigating) return false;
                _investigating = false;
                _lookTurn = default;
                _lastLocoKey = gameActor.Animator.PlayingSlot;
                StartWaiting();
                return false;
            }

            if (!_investigating)
            {
                _investigating = true;
                _investigationBlocked = false;
                _investigationTime = 0f;
                _lookTurn = default;
                _isWaiting = true;
            }
            _investigationTime += deltaTime;

            var profile = EnemyDetection.NoticeProfile;
            var notice = _detection.Notice;
            _lookDirection = notice.Focus - motor.TransientPosition;
            _lookDirection.y = 0f;
            float distance = _lookDirection.magnitude;

            float stop = profile.approachStop + (_isWaiting ? RestartDistance : 0f);
            bool walk = notice.WantsApproach && !_investigationBlocked && _investigationTime >= profile.approachDelay
                && distance > stop && !_lookTurn.Active
                && (notice.Focus - _detection.AggroAnchorPosition).sqrMagnitude <= profile.approachLeash * profile.approachLeash;
            if (walk)
            {
                if (_isWaiting)
                {
                    _isWaiting = false;
                    _lastLocoKey = default;
                    _investigationMoveCheck = 0f;
                    _investigationCheckPosition = motor.TransientPosition;
                }
                // 도착 판정이 멈춤 거리에서 끝나도록 순찰의 도착 여유만큼 더 간 지점을 목표로 둔다.
                _targetPosition = motor.TransientPosition
                    + _lookDirection / distance * (distance - profile.approachStop + ARRIVAL_THRESHOLD);
                CheckInvestigationBlocked(deltaTime);
                if (!TryTurnToTravel())
                    EnemyLocomotionHelper.UpdateAnim(gameActor, motor, ref _lastLocoKey,
                        EnemyLocomotionHelper.LocoStyle.WalkSlow, _patrolSpeed, stopping: IsBrakingToStop);
                return true;
            }

            _isWaiting = true;
            Look(distance);
            return true;
        }

        private void Look(float distance)
        {
            var travel = motor.BaseVelocity;
            travel.y = 0f;
            if (distance > 0.1f && travel.sqrMagnitude < EnemyLocomotionHelper.MIN_SPEED_SQ)
            {
                bool turning = _lookTurn.Active;
                if (_lookTurn.Update(gameActor.Animator, gameActor.transform, _lookDirection, 0.2f))
                {
                    _lastLocoKey = default;
                    return;
                }
                if (turning) _lastLocoKey = default;
            }
            FinishPatrolStep();
        }

        private void CheckInvestigationBlocked(float deltaTime)
        {
            _investigationMoveCheck += deltaTime;
            if (_investigationMoveCheck < STUCK_CHECK_INTERVAL * 2f) return;
            if ((motor.TransientPosition - _investigationCheckPosition).sqrMagnitude
                < STUCK_DISTANCE_THRESHOLD * STUCK_DISTANCE_THRESHOLD && !IsTurningToTravel)
                _investigationBlocked = true;
            _investigationMoveCheck = 0f;
            _investigationCheckPosition = motor.TransientPosition;
        }

        private bool TryLookAtNotice(ref Quaternion rotation, float deltaTime)
        {
            if (!_investigating || !_isWaiting) return false;
            if (_lookTurn.Active && _lookDirection.sqrMagnitude > 0.01f)
                rotation = Quaternion.RotateTowards(rotation, Quaternion.LookRotation(_lookDirection),
                    _lookTurn.DegreesPerSecond * deltaTime).normalized;
            return true;
        }
    }
}
