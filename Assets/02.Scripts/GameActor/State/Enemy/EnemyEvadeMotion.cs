using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.State
{
    /// <summary>구르기 시작 때 확정한 이동축과 클립의 로컬 진행축을 끝까지 짝지어 둔다.</summary>
    internal struct EnemyEvadeMotion
    {
        internal const float Fade = 0.05f;

        private Vector3 _direction;
        private Vector3 _localAxis;
        private Quaternion _facing;
        private float _clipDistance;
        private float _distance;
        private MotionCurveTrack _travel;
        private RootMotionStepDistributor _fallback;
        private float _duration;
        private float _elapsed;
        private float _progress;
        private float _traveled;

        public static bool TryChoose(GameActor actor, Vector3 direction, out GameplayTag key)
        {
            key = default;
            if (actor == null || actor.Animator == null || direction.sqrMagnitude < 0.0001f) return false;
            var slot = EnemyLocomotionHelper.ResolveDirectionalKey(direction, actor.transform,
                MotionTags.Dodge_F, MotionTags.Dodge_B, MotionTags.Dodge_L, MotionTags.Dodge_R);
            if (Matches(actor.Animator, slot, slot)) key = slot;
            else if (Matches(actor.Animator, MotionTags.Dodge, slot)) key = MotionTags.Dodge;
            return key != default;
        }

        public static bool TryChooseStep(GameActor actor, Vector3 direction, out GameplayTag key)
        {
            key = default;
            if (actor == null || actor.Animator == null || direction.sqrMagnitude < 0.0001f) return false;
            var slot = EnemyLocomotionHelper.ResolveDirectionalKey(direction, actor.transform,
                MotionTags.Dash_F, MotionTags.Dash_B, MotionTags.Dash_L, MotionTags.Dash_R);
            if (!Matches(actor.Animator, slot, slot)) return false;
            key = slot;
            return true;
        }

        // 기본 회피가 앞구르기인 세트에서 후퇴·횡이동에 그 클립을 사용하지 않는다.
        private static bool Matches(ActorAnimator animator, GameplayTag key, GameplayTag slot)
        {
            if (!animator.HasMotion(key)) return false;
            var axis = LocalAxis(animator, key, out _);
            return Vector3.Dot(axis, AxisForSlot(slot)) >= Mathf.Sqrt(0.5f);
        }

        private static Vector3 AxisForSlot(GameplayTag slot)
            => slot == MotionTags.Dodge_B || slot == MotionTags.Dash_B ? Vector3.back :
               slot == MotionTags.Dodge_L || slot == MotionTags.Dash_L ? Vector3.left :
               slot == MotionTags.Dodge_R || slot == MotionTags.Dash_R ? Vector3.right : Vector3.forward;

        private static Vector3 LocalAxis(ActorAnimator animator, GameplayTag key, out float distance)
        {
            distance = 0f;
            var motions = animator.MotionSet?.GetMotionSet(key)?.motions;
            if (motions == null || motions.Count != 1) return AxisForSlot(key);
            var motion = motions[0];
            var clip = motion?.motionClip;
            if (!clip) return AxisForSlot(key);
            var velocity = clip.averageSpeed;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            if (speed < 0.001f) return AxisForSlot(key);
            var rig = animator.GetAnimator;
            float scale = rig && rig.isHuman ? rig.humanScale : 1f;
            distance = speed * (motion.ClipEndTime - motion.ClipStartTime) * scale;
            return velocity / speed;
        }

        internal static float TravelDistance(float available, float clip, bool requireFullTravel)
        {
            if (available <= 0f) return 0f;
            if (clip <= 0.001f) return requireFullTravel ? 0f : available;
            if (requireFullTravel && available + 0.001f < clip) return 0f;
            return Mathf.Min(available, clip);
        }

        public float Begin(ActorAnimator animator, GameplayTag key, Vector3 direction, float maxDistance,
            bool limitToClip = false, bool requireFullTravel = false)
        {
            _direction = direction.normalized;
            _localAxis = LocalAxis(animator, key, out _clipDistance);
            _facing = Facing(_direction, _localAxis);
            _distance = limitToClip ? TravelDistance(maxDistance, _clipDistance, requireFullTravel)
                : Mathf.Max(0f, maxDistance);
            _duration = animator.GetMotionSetDuration(key);
            _travel = null;
            _fallback = default;
            var tracks = animator.MotionSet?.GetMotionSet(key)?.curves;
            if (tracks != null && _duration > 0f)
            {
                foreach (var track in tracks)
                {
                    if (track == null || !track.enabled || track.channel != MotionCurveChannel.TravelProgress
                        || track.curve == null || !string.IsNullOrEmpty(track.targetId)) continue;
                    _travel = track;
                    break;
                }
            }
            _progress = _traveled = _elapsed = 0f;
            return _distance;
        }

        internal static Quaternion Facing(Vector3 direction, Vector3 axis) =>
            Quaternion.LookRotation(direction) * Quaternion.Inverse(Quaternion.LookRotation(axis));

        public Quaternion Turn(Quaternion current, float deltaTime)
        {
            // 전환이 끝나면 목표가 지나가더라도 이미 구르는 몸을 추적 회전시키지 않는다.
            return deltaTime > 0f
                ? Quaternion.Slerp(current, _facing, deltaTime / Mathf.Max(deltaTime, Fade - _elapsed))
                : current;
        }

        public void Stop() => _direction = Vector3.zero;

        public Vector3 Velocity(ActorAnimator animator, Quaternion rotation, Vector3 normal, float deltaTime)
        {
            if (deltaTime <= 0f || _direction == Vector3.zero) return Vector3.zero;
            // 렌더가 한 번 갱신되는 동안 물리 스텝이 여러 번 돌 수 있어 시간은 모터에서 누적한다.
            _elapsed += deltaTime * animator.EffectiveMotionTimelineRate;
            float phase = _duration > 0f ? Mathf.Clamp01(_elapsed / _duration) : 0f;
            if (_travel != null)
                _progress = _travel.Evaluate(phase);
            else if (_clipDistance > 0.001f)
            {
                var step = _fallback.Consume(animator.RootMotionStepDeltaPosition, animator.RootMotionStepDuration, deltaTime);
                _progress += Vector3.Dot(step, rotation * _localAxis) / _clipDistance;
            }
            else
                _progress = Mathf.SmoothStep(0f, 1f, phase);
            float distance = Consume(_progress, _distance, ref _traveled);
            var tangent = Vector3.ProjectOnPlane(_direction, normal).normalized;
            return tangent * (distance / deltaTime);
        }

        // 준비·착지 구간의 흔들림과 벽에 막힌 분량은 다음 스텝에서 다시 지불하지 않는다.
        internal static float Consume(float progress, float distance, ref float traveled)
        {
            float step = Mathf.Max(0f, Mathf.Clamp01(progress) * distance - traveled);
            traveled += step;
            return step;
        }
    }
}
