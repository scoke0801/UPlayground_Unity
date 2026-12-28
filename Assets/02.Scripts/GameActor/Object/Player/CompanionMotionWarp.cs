using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Event;
using UPlayGround.MovementController;

namespace UPlayGround
{
    // KCC 없이 이동하는 동료도 잔상과 같은 이벤트 경로로 워프 구간을 받는다.
    [RequireComponent(typeof(MotionWarpController))]
    public sealed class CompanionMotionWarp : MonoBehaviour, IResidualMotionWarpTarget
    {
        private MotionWarpController _warp;
        private Transform _enemy;
        private bool _useApproach;
        private AttackExcursionEvent _approach;
        private Vector3 _start, _axis;
        private float _distance, _progress;


        public void Initialize() => _warp = GetComponent<MotionWarpController>();

        public void BeginAttack(Transform enemy, ActorAnimator animator, bool useApproach = false)
        {
            _approach = null;
            _useApproach = useApproach;
            _enemy = enemy;
            _warp.BindMotionSource(animator);
            _warp.BeginTargetLock(transform.forward);
        }

        public void EndAttack()
        {
            _enemy = null;
            _approach = null;
            _useApproach = false;
            _warp.EndMotionWarpForStateExit();
            _warp.EndTargetLock();
            _warp.ClearTarget();
        }

        // 공격 시작점과 방향을 고정한다. 끝에서 적이 달아나도 이동 거리가 늘어나지 않는다.
        internal void BeginApproach(AttackExcursionEvent source)
        {
            if (!_useApproach || !_enemy || !_enemy.gameObject.activeInHierarchy) return;
            _start = transform.position;
            var offset = Vector3.ProjectOnPlane(_enemy.position - _start, Vector3.up);
            if (Vector3.Dot(offset, transform.forward) <= 0f) return;
            _axis = offset.normalized;
            _distance = source.ApproachTravel(offset.magnitude);
            _progress = 0f;
            _approach = source;
        }

        internal void UpdateApproach(AttackExcursionEvent source, float progress)
        {
            if (_approach == source) _progress = progress;
        }

        internal void EndApproach(AttackExcursionEvent source)
        {
            if (_approach == source) _approach = null;
        }

        // BT가 선택한 적만 사용한다. 다른 적을 검색하거나 타임라인에서 교체하지 않는다.
        WarpResolverContext IResidualMotionWarpTarget.BuildWarpResolverContext() => default;
        void IResidualMotionWarpTarget.SetResidualMotionWarpTarget(string key, Transform target, bool useSnapshot)
        {
            if (_enemy != null && target == _enemy) _warp.SetTarget(key, target, useSnapshot);
        }

        MotionWarpHandle IResidualMotionWarpTarget.BeginResidualMotionWarp(MotionWarpWindowSettings settings, string key)
        {
            if (_enemy == null || !_enemy.gameObject.activeInHierarchy) return default;
            _warp.SetTarget(key, _enemy);
            return _warp.BeginWarpWindow(settings, key);
        }

        void IResidualMotionWarpTarget.EndResidualMotionWarp(MotionWarpHandle handle)
            => _warp.RequestEndWarpWindow(handle);

        public bool TryStep(Vector3 root, float delta, out Vector3 step)
        {
            step = Vector3.zero;
            if (delta <= 0f) return false;
            if (_approach != null)
            {
                // 전용 이동이 있는 동안은 클립의 루트와 일반 접근 보정을 합산하지 않는다.
                if (!_enemy || !_enemy.gameObject.activeInHierarchy) return true;
                float moved = Vector3.Dot(transform.position - _start, _axis);
                float gap = Vector3.Dot(_enemy.position - transform.position, _axis) - _approach.stopDistance;
                float remaining = Mathf.Min(_distance * _progress - moved, gap);
                step = _axis * Mathf.Clamp(remaining, 0f, _approach.maxSpeed * delta);
                return true;
            }
            if (!_warp.IsMotionWarping) return false;
            var settings = _warp.ActiveWindowSettings;
            var origin = transform.position;
            root.y = 0f;
            var velocity = _warp.EvaluateVelocity(root / delta, origin, true,
                _warp.WarpRemainingTime, _warp.WarpDuration, settings.minDistance, settings.maxDistance,
                settings.maxSpeed, delta);
            step = _warp.ClampApproachVelocity(velocity, origin, delta) * delta;
            step.y = 0f;
            if (_warp.TryEvaluateRotation(transform.rotation, origin, true, _warp.WarpRemainingTime,
                    _warp.WarpDuration, settings.minDistance, settings.maxDistance, settings.maxSpeed, out var facing))
                transform.rotation = facing;
            return true;
        }

        // 지형·아군 검사 뒤 실제로 도착한 위치에서 마지막 구간을 닫는다.
        public void CompleteStep()
        {
            if (_approach == null) _warp.CompleteDirectMotionStep(transform.position);
        }
    }
}
