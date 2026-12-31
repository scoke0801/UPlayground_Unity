using UnityEngine;
using UPlayGround.Data.Party;

namespace UPlayGround
{
    public sealed partial class CompanionActor
    {
        private Transform _rescueOrder;
        private Vector3 _rescuePoint;

        /// <summary>실제 구조 중인 대상은 새 배정이 끝날 때까지 유지한다.</summary>
        public void BeginRescuePlan() => _rescueOrder = null;

        /// <summary>구조 범위 안에서 발판과 시야가 확보된 가장 가까운 지점을 고른다.</summary>
        public bool TryRescueArrival(Transform victim, out float seconds, out Vector3 point)
        {
            point = default;
            seconds = float.PositiveInfinity;
            if (!CanAssist || _rescueOrder || !victim || victim == transform ||
                _blocked >= _settings.stuckSeconds) return false;
            _field.Observe(this, _leader, _settings);
            var origin = transform.position;
            var center = victim.position;
            var offset = origin - center;
            if (victim != _leader.transform && offset.sqrMagnitude > _settings.radius * _settings.radius)
                return false;

            float reach = _settings.rescueRange;
            if (offset.sqrMagnitude <= reach * reach && !_field.InArea(origin, _settings.bodyRadius)
                && CompanionTrail.ClearPath(origin, center, _settings))
            {
                seconds = 0f;
                point = origin;
                return true;
            }

            var radial = Vector3.ProjectOnPlane(offset, Vector3.up).normalized;
            if (radial == Vector3.zero) radial = transform.forward;
            float inset = Mathf.Max(0f, reach - _settings.stopDistance - _settings.restartMargin);
            for (int i = 0; i < 7; i++)
            {
                float turn = ((i + 1) / 2) * (i % 2 == 0 ? -1f : 1f) * _settings.approachAngle;
                Vector3 spot = center + Quaternion.AngleAxis(turn, Vector3.up) * radial * inset;
                if (!TryGround(spot, out var floor) || (floor - center).sqrMagnitude > reach * reach ||
                    !_field.SafePath(origin, floor, _settings.runSpeed, _settings.bodyRadius) ||
                    !CompanionTrail.ClearPath(floor, center, _settings) ||
                    !LinkPath(origin, floor)) continue;
                float arrival = Vector3.Distance(origin, floor) / Mathf.Max(_settings.runSpeed, .01f);
                if (arrival >= seconds) continue;
                point = floor;
                seconds = arrival;
                if (i == 0) break;
            }
            return seconds < float.PositiveInfinity;
        }

        /// <summary>첫 구조자가 도착할 때까지의 자가 회복도 포함해 두 번째 구조자의 시간 이득을 계산한다.</summary>
        public static float RescueTimeSaved(PartyConfigSO.CompanionSettings settings, float remaining,
            float first, float second, bool held)
        {
            float progress = remaining - first * settings.RecoveryRate(0, held)
                - Mathf.Max(0f, second - first) * settings.RecoveryRate(1, held);
            return Mathf.Max(0f, progress * (1f / settings.RecoveryRate(1, held) -
                1f / settings.RecoveryRate(2, held)));
        }

        /// <summary>한 번의 배정에서 한 사람에게만 이동한다.</summary>
        public void AssignRescue(Transform victim, Vector3 point)
        {
            _rescueOrder = victim;
            _rescuePoint = point;
        }

        /// <summary>교대·회피·구조 인원 변경으로 해제된 자리의 회복 가속과 이동을 함께 끝낸다.</summary>
        public void EndRescuePlan()
        {
            if (ReferenceEquals(RescueTarget, null) || (RescueTarget && RescueTarget == _rescueOrder)) return;
            RescueTarget = null;
            _hasOrder = false;
            _chaseOffset = null;
            _order = transform.position;
        }

        private bool CanAssist => _placed && !_down && isActiveAndEnabled && IsAlive() &&
            _leader.CharacterType != CharacterType && !IsHoldingForLeader && !_attacking &&
            !Linking && Time.time >= _riseUntil && Time.time >= _evadingUntil && _field != null;

        private bool Rescue()
        {
            if (!_rescueOrder || !CanAssist || _field.InArea(_rescuePoint, _settings.bodyRadius)) return false;
            if (RescueTarget != _rescueOrder) ResetAttackChain();
            RescueTarget = _rescueOrder;
            _target = _guardTarget = null;
            _returning = false;
            _hasOrder = true;
            _order = _rescuePoint;
            return true;
        }
    }
}
