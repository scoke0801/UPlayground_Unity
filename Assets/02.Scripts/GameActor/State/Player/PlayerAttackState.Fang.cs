using UnityEngine;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.State;

namespace UPlayGround.Data.Event
{
    /// <summary>도약할 때의 이동과 큰 적을 박차고 나올 때의 궤적. 피해는 각 모션의 무기 충돌에서만 준다.</summary>
    [System.Serializable]
    public sealed class FangMotionEvent : MotionEventBase
    {
        public float range, freeTravel, nearSeconds, farSeconds, freeFraction, rise, hug;
        public float largeHeight, perchRatio, minHeight, maxHeight, safeAfter, followSpeed, loseDistance;
        public float inputThreshold, forwardAngle, jumpSeconds, back, past, jumpRise, jumpSafe;
        public float overMin, overMax, overRatio, perchAdjustment;
        public override string GetDisplayName() => "송곳니 도약";
        public override string GetShortLabel() => GetDisplayName();
        public override void Execute(GameObject target)
        {
            if (target.TryGetComponent<PlayerActor>(out var player) &&
                player.PlayerController?.CurrentState is PlayerAttackState state)
                state.BeginPounce(this);
        }
        public override void OnCompleteEvent(GameObject target) { }
    }
}

namespace UPlayGround.State
{
    public partial class PlayerAttackState
    {
        private enum FangStage { None, Leap, Latched, Jump }
        private FangStage _fangStage;
        private FangMotionEvent _fang;
        private MonsterActor _fangTarget;
        private bool _fangHit, _fangBig;
        private Vector3 _fangOrigin, _fangSide, _jumpInput, _jumpPath;
        private float _fangStart, _fangFlight, _fangSafe, _fangHigh, _jumpPeak;
        private static readonly int FangObstacles = LayerMask.GetMask("Default", "Ground", "Terrain");

        private bool FangSafe => _fang != null && gameActor.ActorTime < _fangSafe;
        private static CapsuleCollider Body(MonsterActor target) =>
            target != null && target.ActorController != null && target.ActorController.Motor != null
                ? target.ActorController.Motor.Capsule : null;

        private bool CanLatch(MonsterActor target) => target.Grade == MonsterActorGrade.Boss ||
            target.Grade == MonsterActorGrade.Elite || (Body(target)?.height ?? 0) > _fang.largeHeight;

        internal void BeginPounce(FangMotionEvent data)
        {
            EndPounce();
            _fang = data;
            _fangOrigin = motor.TransientPosition;
            _fangStage = FangStage.Leap;
            _fangStart = gameActor.ActorTime;
            var aim = _homingTarget != null ? _homingTarget : playerActor.AimLockTarget;
            _fangTarget = aim != null ? aim.GetComponentInParent<MonsterActor>() : null;
            var body = Body(_fangTarget);
            float fraction = data.freeFraction;
            _jumpPath = gameActor.transform.forward * data.freeTravel;
            if (body != null && _fangTarget.CanTakeDamage())
            {
                var to = _fangTarget.transform.position - _fangOrigin;
                float gap = Mathf.Max(0f, to.magnitude - body.radius);
                if (gap <= data.range && !FangBlocked(_fangTarget))
                {
                    fraction = gap / data.range;
                    _fangBig = CanLatch(_fangTarget);
                    var dir = Vector3.ProjectOnPlane(to, motor.CharacterUp).normalized;
                    _jumpPath = dir * Mathf.Max(0, gap - data.hug);
                    if (_fangBig)
                        _fangHigh = Mathf.Clamp(body.height * data.perchRatio, data.minHeight, data.maxHeight);
                }
                else _fangTarget = null;
            }
            else _fangTarget = null;
            _fangFlight = Mathf.Lerp(data.nearSeconds, data.farSeconds, fraction);
            _fangSafe = _fangStart + _fangFlight + data.safeAfter;
            motor.ForceUnground();
        }

        private bool FangBlocked(MonsterActor enemy)
        {
            var up = motor.CharacterUp;
            return Physics.Linecast(motor.TransientPosition + up, enemy.transform.position + up,
                FangObstacles, QueryTriggerInteraction.Ignore);
        }

        internal bool FangActive => _fang != null;
        internal bool PinToFloor(MonsterActor target) => _fangStage == FangStage.Leap && !CanLatch(target);

        internal bool AcceptFangContact(MonsterActor enemy)
        {
            if (_fang == null) return true;
            if (enemy == null || !enemy.CanTakeDamage() || FangBlocked(enemy)) return false;
            if (_fangStage == FangStage.Leap) return true;
            return _fangTarget == enemy && WithinReach();
        }

        internal void OnFangContact(MonsterActor enemy)
        {
            if (_fang == null || _fangStage != FangStage.Leap || _fangHit || enemy == null) return;
            _fangHit = true;
            _fangTarget = enemy;
            _fangBig = CanLatch(enemy);
        }

        private bool WithinReach()
        {
            if (_fangTarget == null || !_fangTarget.CanTakeDamage() || FangBlocked(_fangTarget)) return false;
            var offset = _fangTarget.transform.position - motor.TransientPosition;
            float r = (Body(_fangTarget)?.radius ?? 0) + _fang.loseDistance;
            return Vector3.ProjectOnPlane(offset, motor.CharacterUp).sqrMagnitude <= r * r &&
                Mathf.Abs(offset.y) <= _fang.maxHeight + _fang.loseDistance;
        }

        private void EndPounce()
        {
            if (_fang == null) return;
            SetEnemyBodyPassThrough(_fang, false);
            _fangStage = FangStage.None;
            _fang = null;
            _fangTarget = null;
            _fangBig = _fangHit = false;
            _fangSafe = _fangHigh = 0;
            _jumpInput = Vector3.zero;
        }

        private void PlayFangStep(int stage)
        {
            _combat.ResetCancelWindows();
            _hasActiveHitFired = _wasActiveHit = false;
            _lastActiveHitEndTime = -1;
            _attackTimer = 0;
            _currentAttack = _combat.ContinueFang(stage);
            var asset = _currentAttack?.motionAsset;
            if (!asset || PlayCurrentAttackMotion(asset, asset.motionSet.InternalBlendDuration) == null)
                controller.TransitionToState(ActorStateId.Idle);
        }

        private bool StepPounce()
        {
            if (_fang == null) return false;
            if (_fangStage == FangStage.Leap && _fangHit && _fangBig && WithinReach())
            {
                var target = _fangTarget.transform;
                Vector3 side = Vector3.ProjectOnPlane(motor.TransientPosition - target.position, motor.CharacterUp);
                var body = Body(_fangTarget);
                if (body == null) { EndPounce(); return false; }
                _fangSide = target.InverseTransformDirection(side.normalized * (body.radius + _fang.hug));
                _fangHigh = Mathf.Clamp(body.height * _fang.perchRatio, _fang.minHeight, _fang.maxHeight);
                _fangStage = FangStage.Latched;
                PlayFangStep(0);
                return true;
            }
            if (_fangStage == FangStage.Jump)
            {
                // 착지 전 방향 입력은 이탈 궤적에만 쓴다. 직전 찌르기의 후딜 캔슬로 지상 이동에 들어가지 않는다.
                if (gameActor.ActorTime - _fangStart < _fangFlight) return true;
                SetEnemyBodyPassThrough(_fang, false);
                return false;
            }
            if (_fangStage != FangStage.Latched) return false;
            var input = Vector3.ProjectOnPlane(playerController.MoveInputVector, motor.CharacterUp);
            if (input.magnitude > _fang.inputThreshold) _jumpInput = input.normalized;
            if (!WithinReach())
            {
                EndPounce();
                controller.TransitionToState(ActorStateId.Idle);
                return true;
            }
            if (playerController.HasDodgeInput() || playerController.HasDashInput())
                JumpOff();
            return true;
        }

        private void JumpOff()
        {
            if (!WithinReach())
            {
                EndPounce();
                controller.TransitionToState(ActorStateId.Idle);
                return;
            }
            _fangStage = FangStage.Jump;
            _fangOrigin = motor.TransientPosition;
            _fangStart = gameActor.ActorTime;
            _fangFlight = _fang.jumpSeconds;
            _fangSafe = _fangStart + _fangFlight + _fang.jumpSafe;
            Vector3 delta = _fangTarget.transform.position - _fangOrigin;
            _fangHigh = Mathf.Max(0, -Vector3.Dot(delta, motor.CharacterUp));
            Vector3 flat = Vector3.ProjectOnPlane(delta, motor.CharacterUp);
            var body = Body(_fangTarget);
            bool over = body != null && _jumpInput != Vector3.zero &&
                Vector3.Dot(flat.normalized, _jumpInput) > Mathf.Cos(_fang.forwardAngle);
            _jumpPath = over ? flat + flat.normalized * (body.radius + _fang.past)
                : (_jumpInput != Vector3.zero ? _jumpInput : -flat.normalized) * _fang.back;
            _jumpPeak = over ? Mathf.Max(_fang.overMin, Mathf.Min(_fang.overMax, body.height * _fang.overRatio)
                - _fangHigh * _fang.perchAdjustment) : _fang.jumpRise;
            if (over) SetEnemyBodyPassThrough(_fang, true);
            motor.ForceUnground();
            PlayFangStep(1);
        }

        private bool PounceVelocity(float dt, out Vector3 velocity)
        {
            velocity = default;
            if (_fang == null || dt <= 0f) return false;
            var up = motor.CharacterUp;
            Vector3 goal;
            if (_fangStage == FangStage.Latched)
            {
                if (!WithinReach()) return false;
                var target = _fangTarget.transform;
                goal = target.position + target.TransformDirection(_fangSide) + up * _fangHigh;
            }
            else
            {
                float t = (gameActor.ActorTime - _fangStart) / _fangFlight;
                if (t >= 1f)
                {
                    SetEnemyBodyPassThrough(_fang, false);
                    return false;
                }
                float u = Mathf.Clamp01(t + dt / _fangFlight);
                float y = _fangStage == FangStage.Jump
                    ? _jumpPeak * 4f * u * (1f - u) - _fangHigh * u * u
                    : _fangHigh * u + _fang.rise * 4f * u * (1f - u);
                goal = _fangOrigin + _jumpPath * u + up * y;
            }
            velocity = Vector3.ClampMagnitude((goal - motor.TransientPosition) / dt, _fang.followSpeed);
            return true;
        }
    }
}
