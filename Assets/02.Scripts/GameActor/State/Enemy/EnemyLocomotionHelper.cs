using UnityEngine;
using UPlayGround.Animation;
using UPlayGround.Data.EnumType;

namespace UPlayGround.State
{
    /// <summary>
    /// 월드 속도를 액터 로컬 기준 각도로 변환해 적절한 방향성 UPlayGround.Gameplay.Tag.GameplayTag를 반환한다.
    /// 몸이 항상 타겟을 향하는 적 몬스터의 8방향 로코모션에 사용.
    /// </summary>
    public static class EnemyLocomotionHelper
    {
        public enum LocoStyle { WalkSlow, Walk, Run }

        // 속도가 이 이하면 방향 갱신 생략 (감속 중 애니메이션 전환 방지)
        public const float MIN_SPEED_SQ = 0.25f; // 0.5 m/s

        /// <summary>
        /// 로컬 각도(deg, −180~180, 오른쪽 양수)를 UPlayGround.Gameplay.Tag.GameplayTag로 변환한다.
        /// </summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag GetKey(float localAngleDeg, LocoStyle style)
        {
            float abs   = Mathf.Abs(localAngleDeg);
            bool  right = localAngleDeg >= 0f;

            return style switch
            {
                LocoStyle.Run =>
                    abs <= 22.5f  ? UPlayGround.Data.Actor.Animation.MotionTags.Run :
                    abs <= 67.5f  ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Run_F_R45  : UPlayGround.Data.Actor.Animation.MotionTags.Run_F_L45) :
                    abs <= 112.5f ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Run_F_R90  : UPlayGround.Data.Actor.Animation.MotionTags.Run_F_L90) :
                    abs <= 157.5f ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Run_B_R45  : UPlayGround.Data.Actor.Animation.MotionTags.Run_B_L45) :
                                    UPlayGround.Data.Actor.Animation.MotionTags.Run_B,

                LocoStyle.WalkSlow =>
                    abs <= 22.5f  ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow :
                    abs <= 67.5f  ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_F_R45  : UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_F_L45) :
                    abs <= 112.5f ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_F_R90  : UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_F_L90) :
                    abs <= 157.5f ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_B_R45  : UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_B_L45) :
                                    UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow_B,

                _ =>  // Walk
                    abs <= 22.5f  ? UPlayGround.Data.Actor.Animation.MotionTags.Walk :
                    abs <= 67.5f  ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_F_R45  : UPlayGround.Data.Actor.Animation.MotionTags.Walk_F_L45) :
                    abs <= 112.5f ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_F_R90  : UPlayGround.Data.Actor.Animation.MotionTags.Walk_F_L90) :
                    abs <= 157.5f ? (right ? UPlayGround.Data.Actor.Animation.MotionTags.Walk_B_R45  : UPlayGround.Data.Actor.Animation.MotionTags.Walk_B_L45) :
                                    UPlayGround.Data.Actor.Animation.MotionTags.Walk_B,
            };
        }

        /// <summary>
        /// 월드 속도 벡터와 액터 Transform을 받아 방향성 UPlayGround.Gameplay.Tag.GameplayTag를 반환한다.
        /// </summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag GetDirectionalKey(Vector3 worldVelocity, Transform actorTransform, LocoStyle style)
        {
            if (worldVelocity.sqrMagnitude < MIN_SPEED_SQ)
                return ForwardKey(style);

            Vector3 local = actorTransform.InverseTransformDirection(worldVelocity);
            local.y = 0f;
            if (local.sqrMagnitude < 0.001f) return ForwardKey(style);

            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            return GetKey(angle, style);
        }

        /// <summary>
        /// 각 스타일의 정방향(기본) 키를 반환한다.
        /// </summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag ForwardKey(LocoStyle style) => style switch
        {
            LocoStyle.Run      => UPlayGround.Data.Actor.Animation.MotionTags.Run,
            LocoStyle.WalkSlow => UPlayGround.Data.Actor.Animation.MotionTags.Walk_Slow,
            _                  => UPlayGround.Data.Actor.Animation.MotionTags.Walk,
        };

        /// <summary>
        /// 방향성 애니메이션 없는 액터용 — WalkSlow 포함 전부 Walk/Run으로 수렴.
        /// </summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag BasicKey(LocoStyle style) => style switch
        {
            LocoStyle.Run => UPlayGround.Data.Actor.Animation.MotionTags.Run,
            _             => UPlayGround.Data.Actor.Animation.MotionTags.Walk,
        };

        /// <summary>
        /// 월드 방향 벡터를 액터 로컬 기준 4사분면으로 변환해 F/B/L/R UPlayGround.Gameplay.Tag.GameplayTag를 반환한다.
        /// Dodge/Step 같은 일회성 방향 모션 선택에 사용.
        /// </summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag ResolveDirectionalKey(
            Vector3 worldDirection,
            Transform actorTransform,
            UPlayGround.Gameplay.Tag.GameplayTag forward,
            UPlayGround.Gameplay.Tag.GameplayTag back,
            UPlayGround.Gameplay.Tag.GameplayTag left,
            UPlayGround.Gameplay.Tag.GameplayTag right)
        {
            Vector3 local = actorTransform.InverseTransformDirection(worldDirection);
            local.y = 0f;
            if (local.sqrMagnitude < 0.001f) return forward;

            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float abs   = Mathf.Abs(angle);

            if (abs <= 45f)  return forward;
            if (abs >= 135f) return back;
            return angle > 0f ? right : left;
        }

        /// <summary>
        /// 우선순위 리스트에서 액터가 보유한 첫 UPlayGround.Gameplay.Tag.GameplayTag를 반환한다.
        /// 부분 방향성 모션 보유 시 무모션 폴백을 막기 위해 Dodge/Step의 모션 선택에 사용.
        /// 보유 키가 하나도 없으면 default — 호출 측은 CanExecute로 사전 차단했다고 가정한다.
        /// </summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag PickFirstAvailable(ActorAnimator animator, params UPlayGround.Gameplay.Tag.GameplayTag[] candidates)
        {
            if (animator == null || candidates == null) return default;
            for (int i = 0; i < candidates.Length; i++)
            {
                var key = candidates[i];
                if (key != default && animator.HasMotion(key))
                    return key;
            }
            return default;
        }

        /// <summary>전진 보행만 있는 리그는 이동 중 발이 미는 방향과 몸의 정면을 맞춘다.</summary>
        public static Vector3 Facing(ActorAnimator animator, Vector3 velocity, Vector3 target)
        {
            velocity.y = 0f;
            return animator.MotionSet != null && animator.MotionSet.faceTravel && velocity.sqrMagnitude >= MIN_SPEED_SQ
                ? velocity.normalized : target;
        }

        /// <summary>방향 모션이 일부만 있는 액터도 보유한 방향을 우선 사용한다.</summary>
        public static UPlayGround.Gameplay.Tag.GameplayTag ResolveDirection(
            ActorAnimator animator, Vector3 velocity, Transform facing, LocoStyle style,
            UPlayGround.Gameplay.Tag.GameplayTag current)
        {
            if (animator.MotionSet != null && animator.MotionSet.faceTravel)
                return BasicKey(style);
            var key = GetDirectionalKey(velocity, facing, style);
            if (key == current || animator.HasMotion(key, true)) return key;
            if (style == LocoStyle.WalkSlow)
                return ResolveDirection(animator, velocity, facing, LocoStyle.Walk, current);
            return BasicKey(style);
        }

        /// <summary>이동 방향이 바뀔 때만 재생하고 같은 모션 안에서도 걸음 주기를 맞춘다.</summary>
        public static void UpdateAnim(
            GameActor actor,
            KinematicCharacterController.KinematicCharacterMotor motor,
            ref UPlayGround.Gameplay.Tag.GameplayTag lastKey,
            LocoStyle style,
            float referenceSpeed,
            float crossfade = 0.15f)
        {
            Vector3 vel = motor.Velocity;
            vel.y = 0f;

            if (vel.sqrMagnitude < MIN_SPEED_SQ) return; // 감속 중 유지

            var key = ResolveDirection(actor.Animator, vel, actor.transform, style, lastKey);
            if (key != lastKey)
            {
                actor.Animator.PlayMotion(key, crossfade);
                lastKey = key;
            }
            actor.Animator.MatchStride(key, vel.magnitude, referenceSpeed);
        }
    }
}
