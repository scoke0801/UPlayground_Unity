using System.Collections.Generic;
using KinematicCharacterController;
using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.State;

namespace UPlayGround.MovementController
{
    /// <summary>일과 보행 중 앞사람과 통행 공간을 확인한다. 실제 이동은 KCC가 처리한다.</summary>
    public class NpcMovementController : ActorMovementController
    {
        private static readonly Dictionary<Transform, NpcMovementController> Walkers = new();
        private readonly RaycastHit[] _trafficHits = new RaycastHit[8];
        private static int _pedestrians;

        public UPlayGround.Components.LivingWorld.NpcRoutine Routine { get; internal set; }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_pedestrians == 0) _pedestrians = LayerMask.GetMask("Npc", "Player");
            Walkers[transform] = this;
        }

        protected override void OnDisable()
        {
            Walkers.Remove(transform);
            Routine?.CancelRoutine();
            base.OnDisable();
        }

        protected override void Start()
        {
            base.Start();
            TransitionToState(new NpcIdleState(this));
        }

        internal static bool IsPedestrian(Collider body) =>
            body && (_pedestrians & (1 << body.gameObject.layer)) != 0;

        private bool Carrying => Actor && Actor.Animator && Actor.Animator.PlayingSlot == MotionTags.Walk_Carry;

        // 회전과 보폭이 같은 우회 방향을 사용하도록 한 물리 스텝에 한 번만 검사한다.
        internal Vector3 ChoosePassage(Vector3 forward, float remaining, float dt, ref float speed)
        {
            float radius = Motor.Capsule.radius;
            float step = speed * dt;
            float lookAhead = Mathf.Min(remaining, radius * 2f + step);
            if (lookAhead <= 0f || Motor.CharacterSweep(Motor.TransientPosition, Motor.TransientRotation,
                    forward, lookAhead, out var hit, _trafficHits, _pedestrians, QueryTriggerInteraction.Ignore) == 0)
                return forward;

            var up = Motor.CharacterUp;
            Vector3 right = Vector3.Cross(up, forward);
            float free = Mathf.Max(0f, hit.distance - KinematicCharacterMotor.CollisionOffset);
            float queueSpeed = speed * Mathf.Clamp01(free / lookAhead);
            if (Walkers.TryGetValue(hit.collider.transform, out var other) && other.Motor && other.Motor.enabled)
            {
                Vector3 motion = other.Motor.BaseVelocity;
                float along = Vector3.Dot(motion, forward);
                float across = Vector3.Dot(motion, right);
                if (along > Mathf.Abs(across))
                {
                    // 같은 방향으로 가는 짐꾼을 추월하지 않고 간격에 따라 보폭을 맞춘다.
                    queueSpeed = Mathf.Min(speed, along + queueSpeed);
                    if (along >= speed || other.Carrying)
                    {
                        speed = queueSpeed;
                        return forward;
                    }
                }
                else if (Mathf.Abs(across) > Mathf.Abs(along) &&
                         NpcFootTraffic.YieldsAtCrossing(Carrying, other.Carrying, across))
                {
                    speed = queueSpeed;
                    return forward;
                }
            }

            var body = hit.collider as CapsuleCollider;
            float separation = radius + (body ? body.radius : radius);
            var offset = Vector3.ProjectOnPlane(hit.collider.bounds.center - Motor.TransientPosition, up);
            float probe = Mathf.Max(radius, step);
            var bypass = NpcFootTraffic.PassDirection(forward, right, offset, separation);
            if (HasFootingAndClearance(bypass, probe)) return bypass;
            var opposite = NpcFootTraffic.PassDirection(forward, right, offset, separation, true);
            if (HasFootingAndClearance(opposite, probe)) return opposite;
            // 좁은 통로에서는 밀지 않는다. 장기 정체 해제와 재시도는 일과의 기존 타이머가 맡는다.
            speed = queueSpeed;
            return forward;
        }

        private bool HasFootingAndClearance(Vector3 direction, float distance)
        {
            if (direction == Vector3.zero) return false;
            Vector3 origin = Motor.TransientPosition;
            var up = Motor.CharacterUp;
            float stable = Mathf.Cos(Motor.MaxStableSlopeAngle * Mathf.Deg2Rad);
            int count = Motor.CharacterSweep(origin, Motor.TransientRotation, direction, distance,
                out _, _trafficHits, Motor.CollidableLayers | _pedestrians, QueryTriggerInteraction.Ignore);
            if (count == _trafficHits.Length) return false;
            for (int i = 0; i < count; i++)
                if (Vector3.Dot(_trafficHits[i].normal, up) < stable) return false;

            float rise = Motor.MaxStepHeight + KinematicCharacterMotor.CollisionOffset;
            var foot = origin + Motor.TransientRotation * Motor.CharacterTransformToCapsuleBottom;
            return Physics.Raycast(foot + direction * distance + up * rise, -up, out var ground,
                       rise * 2f, Motor.CollidableLayers & Motor.StableGroundLayers & ~_pedestrians,
                       QueryTriggerInteraction.Ignore) && Vector3.Dot(ground.normal, up) >= stable;
        }
    }

    /// <summary>운반자와 오른쪽에서 오는 주민에게 먼저 길을 내준다.</summary>
    internal static class NpcFootTraffic
    {
        internal static bool YieldsAtCrossing(bool carrying, bool otherCarrying, float across) =>
            carrying != otherCarrying ? otherCarrying : across < 0f;

        // 두 캡슐의 합산 반경에 접하는 방향을 구한다. 정면에서 만나면 서로의 오른쪽을 쓴다.
        internal static Vector3 PassDirection(Vector3 forward, Vector3 right, Vector3 offset,
            float separation, bool alternate = false)
        {
            float ahead = Vector3.Dot(offset, forward);
            float lateral = Vector3.Dot(offset, right);
            if (ahead <= 0f) return Vector3.zero;
            float side = lateral > 0f ? -1f : 1f;
            if (alternate) side = -side;
            float clearance = separation + KinematicCharacterMotor.CollisionOffset;
            float tangent = Mathf.Sqrt(Mathf.Max(0f, offset.sqrMagnitude - clearance * clearance));
            float longitudinal = ahead * tangent - side * lateral * clearance;
            if (longitudinal < 0f) return Vector3.zero;
            return (forward * longitudinal + right * (lateral * tangent + side * ahead * clearance)).normalized;
        }
    }
}
