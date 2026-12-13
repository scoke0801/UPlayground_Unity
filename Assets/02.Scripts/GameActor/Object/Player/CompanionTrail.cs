using UnityEngine;
using Settings = UPlayGround.Data.Party.PartyConfigSO.CompanionSettings;

namespace UPlayGround
{
    /// <summary>파티가 함께 읽는 실제 이동 기록. 회전 입력과 발밑의 미세 움직임은 길을 바꾸지 않는다.</summary>
    public sealed class CompanionTrail
    {
        private readonly Vector3[] _corners = new Vector3[16];
        private int _next, _count;
        private Vector3 _previous, _velocity;
        public Vector3 Forward { get; private set; }
        public float StillTime { get; private set; }
        public bool JustPaused { get; private set; }
        public float Speed { get; private set; }
        public int Revision { get; private set; }

        /// <summary>맵을 바꿀 때 이전 맵의 경유지를 버린다.</summary>
        public void Clear() => _count = _next = 0;

        /// <summary>한 프레임에 한 번만 속도와 방향을 측정한다.</summary>
        public void Sample(Vector3 position, Vector3 facing, float delta, Settings rules)
        {
            _velocity = Vector3.zero;
            JustPaused = false;
            if (delta <= 0) return;
            Vector3 step = Vector3.ProjectOnPlane(position - _previous, Vector3.up);
            if (_count == 0 || step.sqrMagnitude > rules.regroupDistance * rules.regroupDistance)
            {
                Clear();
                Forward = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
                if (Forward.sqrMagnitude == 0) Forward = Vector3.forward;
                Speed = StillTime = 0;
                _previous = position;
                Record(position);
                return;
            }
            float distance = step.magnitude;
            _previous = position;
            _velocity = Vector3.ClampMagnitude(step / delta, rules.runSpeed);
            float prior = StillTime;
            StillTime = distance > 0.001f ? 0 : StillTime + delta;
            JustPaused = prior < rules.pauseConfirmation && StillTime >= rules.pauseConfirmation;
            Speed = Mathf.MoveTowards(Speed, distance / delta, rules.acceleration * delta);
            Vector3 travel = Vector3.ProjectOnPlane(position - Recent(0), Vector3.up);
            if (travel.sqrMagnitude < rules.courseDistance * rules.courseDistance) return;
            Forward = travel.normalized;
            Record(position);
        }

        /// <summary>정지한 동료를 향해 달려올 때 몸을 옆으로 뺄 시간을 확보한다.</summary>
        public bool WillPassThrough(Vector3 toLeader, Settings rules, out Vector3 direction)
        {
            direction = Forward;
            if (Speed < rules.walkSpeed || _velocity.sqrMagnitude < rules.walkSpeed * rules.walkSpeed)
                return false;
            float speed = _velocity.magnitude;
            var axis = _velocity / speed;
            float ahead = -Vector3.Dot(toLeader, axis);
            float sidestepTime = rules.meleeSpacing / Mathf.Max(rules.walkSpeed, 0.01f)
                + rules.walkSpeed / (2 * Mathf.Max(rules.acceleration, 0.01f));
            float width = rules.bodyRadius * 2;
            if (ahead <= 0 || ahead > speed * sidestepTime ||
                (toLeader + axis * ahead).sqrMagnitude >= width * width) return false;
            direction = axis;
            return true;
        }

        private Vector3 Recent(int age) => _corners[(_next + _corners.Length - age - 1) % _corners.Length];

        private void Record(Vector3 point)
        {
            _corners[_next] = point;
            _next = (_next + 1) % _corners.Length;
            _count = Mathf.Min(_count + 1, _corners.Length);
            Revision++;
        }

        /// <summary>목적지까지 막힌 경우 플레이어가 이미 통과한 지점 중 가장 앞쪽으로 향한다.</summary>
        public Vector3 ReachableLeg(Vector3 origin, Vector3 goal, Settings rules)
        {
            if (ClearPath(origin, goal, rules)) return goal;
            for (int i = 0; i < _count; i++)
            {
                Vector3 candidate = Recent(i);
                if ((candidate - origin).sqrMagnitude <= rules.resumeDistance * rules.resumeDistance) continue;
                if (Vector3.Dot(candidate - origin, goal - origin) <= 0) continue;
                if (ClearPath(origin, candidate, rules)) return candidate;
            }
            return goal;
        }

        internal static bool ClearPath(Vector3 origin, Vector3 goal, Settings rules)
        {
            Vector3 path = goal - origin;
            return !Physics.SphereCast(origin + Vector3.up, rules.bodyRadius, path.normalized, out _,
                path.magnitude, rules.ground, QueryTriggerInteraction.Ignore);
        }
    }
}
