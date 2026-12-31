using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;

namespace UPlayGround
{
    public sealed partial class CompanionActor
    {
        private bool _escapingArea;
        private EnemyCombat _areaSource;
        private float _areaStarted;

        // 이미 관찰한 가드 불가 공격이나 빈사 상태에서는 피할 수 있는 동작만 새로 시작한다.
        private float IncomingDeadline()
        {
            float deadline = float.PositiveInfinity;
            foreach (var enemy in _candidates)
            {
                if (!enemy || !enemy.Combat || enemy.Combat.UsesCircularWarning ||
                    !enemy.Combat.TryGetSwapEvadeThreat(transform.position, _settings.interventionWindow, 0f,
                        _settings.bodyRadius, out var hit)) continue;
                if (GetHealthPercent() <= _settings.healBelow ||
                    enemy.ResolveDefenseType(enemy.Combat.CurrentSkill) == AttackDefenseType.Unblockable)
                    deadline = Mathf.Min(deadline, hit.TimeToHit);
            }
            return deadline;
        }

        private bool CanCommitAttack(MotionSetAsset motion, PlayerInterruptAction mask)
        {
            if (_field.InArea(transform.position, _settings.bodyRadius)) return false;
            float deadline = IncomingDeadline() - _settings.warning;
            if (motion.motionSet.TotalDuration <= deadline) return true;
            if (deadline <= 0f || (mask & PlayerInterruptAction.Dodge) == 0) return false;
            foreach (var part in motion.motionSet.motions)
            {
                if (part?.events == null) continue;
                foreach (var evt in part.events)
                    if (evt is CancelWindowEvent window && AllowsDodge(window) &&
                        motion.motionSet.TryGetEventGlobalStart(window, out float start) &&
                        start <= deadline && start + window.endTime - window.startTime > deadline) return true;
            }
            return false;
        }

        private static bool AllowsDodge(CancelWindowEvent window) =>
            window.maskOverride == PlayerInterruptAction.None ||
            (window.maskOverride & PlayerInterruptAction.Dodge) != 0;

        private bool CanLeaveAttack()
        {
            if (!_attacking) return true;
            var mask = _releaseIndex >= 0 ? _view.chargeInterruptActions :
                _combat.CurrentAttackData?.interruptActions ?? PlayerInterruptAction.None;
            if ((mask & PlayerInterruptAction.Dodge) == 0 || Techniques?.ReversalTarget != null) return false;
            var motion = Animator.CurrentMotionSet;
            bool authored = false;
            if (motion?.motions != null)
            {
                float time = Animator.CurrentMotionEventTime;
                foreach (var part in motion.motions)
                {
                    if (part?.events == null) continue;
                    foreach (var evt in part.events)
                    {
                        if (evt is not CancelWindowEvent window) continue;
                        authored = true;
                        if (AllowsDodge(window) &&
                            motion.TryGetEventGlobalStart(window, out float start) &&
                            time >= start && time < start + window.endTime - window.startTime) return true;
                    }
                }
            }
            return !authored && !_combat.CompanionCollisionOpen;
        }

        private bool TryEvadeArea()
        {
            if (Time.time >= _evadingUntil) _escapingArea = false;
            var origin = transform.position;
            EnemyAttackThreat first = default;
            float started = 0f;
            foreach (var area in _field.Areas)
            {
                var hit = area.hit;
                if (!CompanionBattlefield.Contains(hit, origin, _settings.bodyRadius) ||
                    !CompanionSteering.CanReactToArea(Time.time - area.start, hit.TimeToHit, _settings) ||
                    (first.Source && first.TimeToHit <= hit.TimeToHit)) continue;
                first = hit;
                started = area.start;
            }
            if (!first.Source || !CanLeaveAttack()) return false;
            if (Time.time < _evadingUntil && _areaSource == first.Combat && _areaStarted == started &&
                _blocked < _settings.blend && _field.SafePath(origin, _order, _settings.runSpeed, _settings.bodyRadius))
                return true;

            // 가능한 탈출은 확정한다. 거리가 모자랄 때도 다음 판정에서 멀어지는 쪽을 찾는다.
            if (!FindEscape(first, true, out var point)) return false;
            if (_field.InArea(point, _settings.bodyRadius))
            {
                if (_areaSource == first.Combat && _areaStarted == started) return false;
                _areaSource = first.Combat;
                _areaStarted = started;
                if (Random.value >= _settings.areaEvadeChance) return false;
            }
            _areaSource = first.Combat;
            _areaStarted = started;
            StartEvade(point, first.TimeToHit, true);
            return true;
        }

        private bool FindEscape(in EnemyAttackThreat hit, bool area, out Vector3 landing)
        {
            var origin = transform.position;
            Vector3 radial = Vector3.ProjectOnPlane(origin - hit.Position, Vector3.up);
            Vector3 outward = radial.sqrMagnitude > 0f ? radial.normalized : -transform.forward;
            landing = default;
            float budget = _settings.runSpeed * hit.TimeToHit;
            float radius = hit.Radius + _settings.bodyRadius + _settings.restartMargin;
            float best = float.PositiveInfinity;
            bool found = false;
            // 먼저 검사한 직선이 막혔을 때 양쪽 측면, 마지막으로 반대편 출구를 비교한다.
            for (int i = 0; i < 7; i++)
            {
                float turn = ((i + 1) / 2) * (i % 2 == 0 ? -1f : 1f) * _settings.approachAngle;
                Vector3 direction = Quaternion.AngleAxis(turn, Vector3.up) * outward;
                float projected = Vector3.Dot(radial, direction);
                float edge = Mathf.Sqrt(Mathf.Max(0f, radius * radius - radial.sqrMagnitude +
                    projected * projected)) - projected;
                float distance = area ? edge + _settings.stopDistance : _settings.dodgeDistance;
                if (distance >= best || distance <= _settings.stopDistance) continue;
                Vector3 goal = origin + direction * distance;
                if (!TryGround(goal, out var floor) ||
                    !_field.SafePath(origin, floor, _settings.runSpeed, _settings.bodyRadius) ||
                    !HasRoom(origin, floor - origin, _settings.shoulderRoom) || !LinkPath(origin, floor)) continue;
                best = distance;
                found = true;
                landing = floor;
                if (i == 0) break;
            }
            if (found || !area || budget <= _settings.stopDistance) return found;
            // 이미 비켜날 시간이 없는 경우는 한 번만 판단해 회피 방향이 뒤집히지 않게 한다.
            Vector3 partial = origin + outward * Mathf.Min(budget, _settings.dodgeDistance);
            if (!TryGround(partial, out landing) || !HasRoom(origin, landing - origin, _settings.shoulderRoom)
                || !LinkPath(origin, landing)) return false;
            foreach (var other in _field.Areas)
                if (other.hit.Combat != hit.Combat && CompanionBattlefield.Contains(other.hit, landing,
                        _settings.bodyRadius)) return false;
            return true;
        }

        private void StartEvade(Vector3 point, float duration, bool area)
        {
            if (_attacking) StopAttack();
            ResetAttackChain();
            RescueTarget = null;
            _returning = false;
            _hasOrder = true;
            _order = point;
            _escapingArea = area;
            _evadingUntil = Time.time + duration;
        }

        private bool TryDefend()
        {
            if (Time.time < _nextDodge) return false;
            EnemyAttackThreat first = default;
            foreach (var enemy in _candidates)
            {
                if (!enemy || !enemy.Combat || enemy.Combat.UsesCircularWarning ||
                    !enemy.Combat.TryGetSwapEvadeThreat(transform.position, _settings.warning, 0f,
                        _settings.stopDistance, out var hit) || (first.Source && hit.TimeToHit >= first.TimeToHit))
                    continue;
                first = hit;
            }
            if (!first.Source) return false;
            _nextDodge = Time.time + _settings.rest;
            bool unblockable = first.Source.ResolveDefenseType(first.Combat.CurrentSkill) == AttackDefenseType.Unblockable;
            if (!_attacking && !unblockable && TryReadyReversal(first.Source)) return true;
            if (!unblockable && GetHealthPercent() > _settings.healBelow && Random.value >= _settings.dodgeChance)
                return false;
            if (!FindEscape(first, false, out var point)) return false;
            StartEvade(point, _settings.dodgeDistance / Mathf.Max(.01f, _settings.runSpeed), false);
            return true;
        }
    }
}
