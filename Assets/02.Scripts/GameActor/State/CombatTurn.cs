using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround.State
{
    /// <summary>발을 딛고 돌 때만 정지 중 몸 방향을 바꾼다. 이동·공격으로 넘어가면 즉시 양보한다.</summary>
    public struct CombatTurn
    {
        // 8방향 이동의 전방 구역 안에서는 작은 표적 흔들림을 따라 발을 바꾸지 않는다.
        public const float ForwardCone = ActorAnimationMotionSet.ForwardCone;
        private GameplayTag _motion;
        public float DegreesPerSecond { get; private set; }
        public bool Active => _motion != default;

        public static GameplayTag Select(float yaw)
        {
            float angle = Mathf.Abs(yaw);
            if (angle <= ForwardCone) return default;
            if (angle >= 135f) return MotionTags.Stand_Idle_Turn_180;
            if (angle >= 67.5f) return yaw > 0f ? MotionTags.Stand_Idle_Turn_R90 : MotionTags.Stand_Idle_Turn_L90;
            return yaw > 0f ? MotionTags.Stand_Idle_Turn_R45 : MotionTags.Stand_Idle_Turn_L45;
        }

        public bool Update(ActorAnimator animator, Transform body, Vector3 toward, float blend)
        {
            toward.y = 0f;
            float yaw = Vector3.SignedAngle(body.forward, toward, Vector3.up);
            if (Active && Mathf.Abs(yaw) > 1f && animator.PlayingSlot == _motion) return true;
            _motion = Select(yaw);
            if (!Active) return false;
            // 짧은 회전도 발을 딛는 자세가 섞이기 전에 끝나지 않게 한다.
            DegreesPerSecond = blend > 0f ? Mathf.Abs(yaw) / (blend * 2f) : float.PositiveInfinity;
            if (!animator.HasMoveClip(_motion))
            {
                var side = yaw > 0f ? MotionTags.Walk_F_R90 : MotionTags.Walk_F_L90;
                _motion = animator.HasMoveClip(side) ? side : MotionTags.Walk;
                if (_motion == MotionTags.Walk && !animator.HasMoveClip(_motion))
                    _motion = animator.HasMoveClip(MotionTags.Run) ? MotionTags.Run : default;
            }
            if (Active && animator.PlayMotion(_motion, blend) == null) _motion = default;
            // 걷기를 재사용하는 턴은 직전 감속의 낮은 배율로 얼어붙지 않게 한다.
            if (Active && animator.TryGetStridePace(_motion, out float pace, out _))
                animator.MatchStride(_motion, pace, pace);
            return Active;
        }
    }
}
