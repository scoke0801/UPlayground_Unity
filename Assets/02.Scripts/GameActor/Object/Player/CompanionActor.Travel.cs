using UnityEngine;

namespace UPlayGround
{
    public sealed partial class CompanionActor
    {
        private enum Travel { Waiting, Joining, Settling, Visiting, Yielding }

        private Travel _travel;
        private CompanionGaze _gaze;
        private readonly Collider[] _sights = new Collider[16];
        private Vector3 _restAnchor, _legAnchor;
        private float _threshold, _stride, _pace, _coast, _entrySpeed, _nextLook, _yieldUntil;
        private int _noticedRevision = -1, _visitRevision = -1;
        private uint _choice;
        private bool _hasRestAnchor;

        // 캐릭터별 보폭과 휴식 리듬이 전투 확률이나 월드 난수열에 영향을 주지 않도록 분리한다.
        private float Choose(float min, float max)
        {
            _choice ^= _choice << 13;
            _choice ^= _choice >> 17;
            _choice ^= _choice << 5;
            return Mathf.Lerp(min, max, (_choice & 0xffff) / 65535f);
        }

        private float Choose(Vector2 range) => Choose(range.x, range.y);

        private void PrepareTravel()
        {
            _choice = unchecked(((uint)CharacterType + 1u) * 2654435761u);
            var animator = Animator.GetAnimator;
            if (animator == null || !animator.isHuman) return;
            _gaze = animator.gameObject.AddComponent<CompanionGaze>();
            _gaze.Bind(animator, _settings);
        }

        private void PauseHere(Vector3 leader)
        {
            _hasRestAnchor = true;
            _travel = Travel.Waiting;
            _restAnchor = leader;
            _threshold = Choose(_settings.departureRange);
            _nextLook = Time.time + Choose(_settings.pauseRange);
            _speed = _outsideTime = 0;
            _steering = default;
        }

        private void PlanTravel(CompanionTrail trail, float delta)
        {
            var leader = _leader.transform.position;
            var origin = transform.position;
            var toLeader = Vector3.ProjectOnPlane(leader - origin, Vector3.up);
            float gap = toLeader.magnitude;
            if (!_hasRestAnchor) PauseHere(leader);
            var heading = trail.Forward;
            if (_travel != Travel.Yielding && Time.time >= _yieldUntil &&
                Mathf.Abs(leader.y - origin.y) < _settings.meleeSpacing &&
                (gap < _settings.meleeSpacing || (_travel == Travel.Waiting &&
                    trail.WillPassThrough(toLeader, _settings, out heading))))
            {
                _yieldUntil = Time.time + _settings.pauseRange.x;
                Vector3 away = Vector3.Cross(Vector3.up, heading);
                if (Vector3.Dot(toLeader, away) > 0) away = -away;
                if (TryYield(origin, away)) return;
            }
            if (_travel == Travel.Yielding) return;

            if (_travel == Travel.Visiting)
            {
                if (trail.Revision == _noticedRevision && gap < _settings.exchangeRange) return;
                _gaze?.Release();
                PauseHere(leader);
                if (gap > _threshold) BeginLeg(trail, leader);
                return;
            }
            if (_travel == Travel.Settling)
            {
                if (gap < _settings.exchangeRange && (leader - _legAnchor).sqrMagnitude <
                    _settings.resumeDistance * _settings.resumeDistance) return;
                BeginLeg(trail, leader);
                return;
            }
            if (_travel == Travel.Joining)
            {
                if (trail.StillTime >= _settings.pauseConfirmation && gap < _settings.departureRange.y)
                {
                    Settle(leader, gap);
                    return;
                }
                if ((leader - _legAnchor).sqrMagnitude >= _stride * _stride ||
                    ((_destination - origin).sqrMagnitude <= _settings.brakeDistance * _settings.brakeDistance
                        && (leader - _legAnchor).sqrMagnitude >= _settings.courseDistance * _settings.courseDistance))
                    BeginLeg(trail, leader);
                return;
            }

            float displacement = Vector3.ProjectOnPlane(leader - _restAnchor, Vector3.up).magnitude;
            _outsideTime = gap > _threshold ? _outsideTime + delta : 0;
            if (_settings.ShouldDepart(gap, displacement, _threshold, _outsideTime))
            {
                BeginLeg(trail, leader);
                return;
            }
            if (!_leader.IsInCombat && trail.StillTime >= _settings.pauseConfirmation && Time.time >= _nextLook)
                LookAround(trail);
        }

        private void BeginLeg(CompanionTrail trail, Vector3 leader)
        {
            var origin = transform.position;
            Vector3 right = Vector3.Cross(Vector3.up, trail.Forward);
            float lateral = Vector3.Dot(origin - leader, right);
            float side = Mathf.Abs(lateral) < _settings.bodyRadius ? Mathf.Sign(Choose(-1, 1)) : Mathf.Sign(lateral);
            _legAnchor = leader;
            if (_travel != Travel.Joining)
            {
                _coast = Choose(0, 1);
                _stride = Choose(_settings.strideRange);
                _pace = Choose(_settings.walkSpeed, _settings.runSpeed);
            }
            _travel = Travel.Joining;
            _gaze?.Release();
            // 각자 걷던 쪽을 유지하고, 갈림길에서는 앞사람이 지나간 길을 우선한다.
            Vector3 goal = leader + right * side * Choose(_settings.meleeSpacing, _settings.spacing)
                + trail.Forward * Choose(-_settings.resumeDistance, _settings.courseDistance);
            if (Vector3.Dot(goal - origin, leader - origin) <= 0) goal = leader;
            _destination = trail.ReachableLeg(origin, goal, _settings);
        }

        private bool IsJoining => _hasRestAnchor && _travel == Travel.Joining && !_hasOrder &&
            isActiveAndEnabled && _speed > 0;

        private float RemainingJourney()
        {
            float gap = Vector3.Distance(transform.position, _leader.transform.position);
            return gap + _settings.CoastDistance(_speed, 0);
        }

        /// <summary>리더가 실제로 멈춘 순간에만, 더 뒤처진 동료가 여유 있게 걸어올 공간을 남긴다.</summary>
        public void PlanArrival()
        {
            if (!IsJoining) return;
            float distance = RemainingJourney();
            int ahead = 0, others = 0;
            foreach (var ally in _party.Values)
            {
                if (ally == this || !ally.IsJoining) continue;
                others++;
                float other = ally.RemainingJourney();
                if (other < distance || (other == distance && (int)ally.CharacterType < (int)CharacterType))
                    ahead++;
            }
            if (others > 0) _coast = (float)ahead / others;
        }

        private void Settle(Vector3 leader, float gap)
        {
            var origin = transform.position;
            var direction = Vector3.ProjectOnPlane(_destination - origin, Vector3.up).normalized;
            float length = Mathf.Max(_settings.CoastDistance(_speed, _coast), gap - _threshold);
            if (length <= 0 || direction.sqrMagnitude == 0 || _speed <= 0)
            {
                PauseHere(leader);
                return;
            }

            // 남은 진행 방향이 막혔을 때만 빈 쪽을 찾아 한 번 결정한다. 도착 중에는 다시 고르지 않는다.
            var step = direction * length;
            if (!CanCoast(origin, step))
            {
                float turn = _settings.coastAngle;
                if (Vector3.Dot(Vector3.Cross(Vector3.up, direction), leader - origin) > 0) turn = -turn;
                Vector3 first = Quaternion.AngleAxis(turn, Vector3.up) * step;
                Vector3 second = Quaternion.AngleAxis(-turn, Vector3.up) * step;
                if (CanCoast(origin, first)) step = first;
                else if (CanCoast(origin, second)) step = second;
                else step = Vector3.ClampMagnitude(step, _settings.CoastDistance(_speed, 0));
            }
            _travel = Travel.Settling;
            _entrySpeed = _speed;
            _legAnchor = leader;
            _destination = origin + step + step.normalized * _settings.stopDistance;
        }

        private bool CanCoast(Vector3 origin, Vector3 step)
        {
            var goal = origin + step;
            if (!TryGround(goal, out var landing) || !CompanionTrail.ClearPath(origin, landing, _settings))
                return false;
            if (CompanionSteering.InApproach(origin, goal, _leader.transform.position, _settings.meleeSpacing))
                return false;
            foreach (var ally in _party.Values)
            {
                if (ally == this || !ally.isActiveAndEnabled) continue;
                var other = ally.transform.position;
                if (!CompanionSteering.CanSharePath(origin, step, other, ally.ArrivalStep(other),
                        _settings.meleeSpacing)) return false;
            }
            return true;
        }

        private Vector3 ArrivalStep(Vector3 origin)
        {
            if (!_hasRestAnchor || _hasOrder || _speed <= 0 ||
                (_travel != Travel.Settling && _travel != Travel.Joining)) return Vector3.zero;
            var toward = Vector3.ProjectOnPlane(_destination - origin, Vector3.up);
            // 먼저 도착점을 정한 동료는 실제 남은 거리만, 아직 합류 중이면 제동 거리까지만 예상한다.
            float left = Mathf.Max(0, toward.magnitude - _settings.stopDistance);
            if (_travel == Travel.Joining) left = Mathf.Min(left, _settings.CoastDistance(_speed, 0));
            return toward.normalized * left;
        }

        private float TravelSpeed(float distance, CompanionTrail trail)
        {
            if (_travel == Travel.Visiting || _travel == Travel.Yielding) return _settings.walkSpeed;
            if (_travel == Travel.Settling)
                return _settings.CoastSpeed(distance - _settings.stopDistance, _entrySpeed);
            float speed = _settings.ApproachSpeed(distance);
            if (_travel != Travel.Joining) return speed;
            float gap = Vector3.Distance(_leader.transform.position, transform.position);
            float urgency = Mathf.InverseLerp(_settings.departureRange.x, _settings.exchangeRange, gap);
            return Mathf.Min(speed, Mathf.Lerp(Mathf.Max(trail.Speed, _pace), _settings.runSpeed, urgency));
        }

        private void LookAround(CompanionTrail trail)
        {
            float duration = Choose(_settings.gazeSeconds);
            _nextLook = Time.time + duration + Choose(_settings.pauseRange);
            Transform subject = FindInterest(out var offset);
            bool landmark = subject != null;
            if (!landmark)
            {
                subject = _leader.transform;
                offset = Vector3.up * _settings.courseDistance;
                foreach (var ally in _party.Values)
                {
                    if (ally == this || !ally.isActiveAndEnabled || !ally.IsAlive()) continue;
                    if (Vector3.Dot(transform.forward, ally.transform.position - transform.position) <= 0) continue;
                    if (Choose(0, 1) > 0.5f) subject = ally.transform;
                }
            }
            _gaze?.Notice(subject, offset, duration);
            if (!landmark && trail.StillTime < _settings.pauseRange.y) return;
            if (_noticedRevision == trail.Revision) return;
            _noticedRevision = trail.Revision;
            foreach (var ally in _party.Values)
                if (ally != this && (ally._travel == Travel.Visiting || ally._visitRevision == trail.Revision)) return;

            var toward = Vector3.ProjectOnPlane(subject.position - transform.position, Vector3.up);
            // 주변에 볼거리가 없다면 뒤에 떨어진 동료 한 명만 일행 가까이 와서 기다린다.
            if (toward.magnitude <= _settings.spacing || Vector3.Dot(transform.forward, toward) <= 0) return;
            float approach = Mathf.Min(_settings.curiosityDistance, toward.magnitude - _settings.resumeDistance);
            if (approach <= _settings.resumeDistance) return;
            Vector3 goal = transform.position + toward.normalized * approach;
            if (Vector3.Distance(goal, _leader.transform.position) > _settings.departureRange.y) return;
            if (TryVisit(goal, Travel.Visiting)) _visitRevision = trail.Revision;
        }

        private Transform FindInterest(out Vector3 offset)
        {
            offset = default;
            Vector3 eye = transform.position + Vector3.up * _settings.courseDistance;
            int count = Physics.OverlapSphereNonAlloc(eye, _settings.interestRadius, _sights,
                _settings.interests, QueryTriggerInteraction.Collide);
            Transform best = null;
            float bestScore = 0;
            for (int i = 0; i < count; i++)
            {
                var item = _sights[i];
                _sights[i] = null;
                Vector3 point = item.bounds.center;
                Vector3 toward = point - eye;
                float score = Vector3.Dot(toward.normalized, transform.forward) /
                    Mathf.Max(_settings.meleeSpacing, toward.magnitude);
                if (score <= bestScore || Physics.Linecast(eye, point, _settings.ground,
                        QueryTriggerInteraction.Ignore)) continue;
                best = item.transform;
                offset = point - best.position;
                bestScore = score;
            }
            return best;
        }

        private bool TryYield(Vector3 origin, Vector3 away)
        {
            // 실제로 한 사람 간격만 비키고, 먼저 고른 쪽이 막혔으면 반대편을 확인한다.
            var step = away * (_settings.meleeSpacing + _settings.stopDistance);
            return TryVisit(origin + step, Travel.Yielding) || TryVisit(origin - step, Travel.Yielding);
        }

        private bool TryVisit(Vector3 goal, Travel intent)
        {
            float clearance = intent == Travel.Yielding ? _settings.meleeSpacing : _settings.resumeDistance;
            if (!TryGround(goal, out var ground) || !CompanionTrail.ClearPath(transform.position, ground, _settings))
                return false;
            foreach (var ally in _party.Values)
                if (ally != this && ally.isActiveAndEnabled &&
                    Vector3.Distance(ally.transform.position, ground) < clearance) return false;
            _destination = ground;
            _travel = intent;
            return true;
        }
    }
}
