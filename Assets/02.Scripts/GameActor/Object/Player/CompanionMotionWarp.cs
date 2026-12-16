using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.MovementController;

namespace UPlayGround
{
    // KCC 없이 이동하는 동료도 잔상과 같은 이벤트 경로로 워프 구간을 받는다.
    [RequireComponent(typeof(MotionWarpController))]
    public sealed class CompanionMotionWarp : MonoBehaviour, IResidualMotionWarpTarget
    {
        private MotionWarpController _warp;
        private Transform _enemy;

        public void Initialize() => _warp = GetComponent<MotionWarpController>();

        public void BeginAttack(Transform enemy, ActorAnimator animator)
        {
            _enemy = enemy;
            _warp.BindMotionSource(animator);
            _warp.BeginTargetLock(transform.forward);
        }

        public void EndAttack()
        {
            _enemy = null;
            _warp.EndMotionWarpForStateExit();
            _warp.EndTargetLock();
            _warp.ClearTarget();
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
            if (!_warp.IsMotionWarping || delta <= 0f) return false;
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
        public void CompleteStep() => _warp.CompleteDirectMotionStep(transform.position);
    }
}
