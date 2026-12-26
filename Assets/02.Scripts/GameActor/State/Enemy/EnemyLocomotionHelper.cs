using UnityEngine;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Gameplay.Tag;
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
        public enum LocoStyle { WalkSlow, Walk, Run, Guard }

        // 속도가 이 이하면 방향 갱신 생략 (감속 중 애니메이션 전환 방지)
        public const float MIN_SPEED_SQ = 0.25f; // 0.5 m/s

        // NPC 보행과 같이 이동 중에는 출발보다 낮은 속도에서 멈춘다.
        private const float SlideStopSq = MIN_SPEED_SQ * 0.5f;

        public static bool ContinuesSlide(float speedSq, GameplayTag slot) =>
            speedSq >= MIN_SPEED_SQ || (speedSq >= SlideStopSq &&
                (slot == MotionTags.Run || slot == MotionTags.Walk || slot == MotionTags.Sprint));

        // 정지 경계에서 목표와 벽 접선이 번갈아 선택되지 않게 수평각만 부드럽게 돌린다.
        public static Vector3 SlideFacing(Vector3 target, Vector3 velocity)
        {
            target.y = velocity.y = 0f;
            if (velocity.sqrMagnitude >= SlideStopSq) return velocity.normalized;
            if (velocity.sqrMagnitude <= 0.0001f) return target.normalized;
            float weight = Mathf.SmoothStep(0f, 1f, velocity.magnitude / Mathf.Sqrt(SlideStopSq));
            float angle = Vector3.SignedAngle(target, velocity, Vector3.up);
            return Quaternion.AngleAxis(angle * weight, Vector3.up) * target.normalized;
        }

        internal static bool Sliding(ActorAnimator animator, float speedSq)
        {
            var set = animator.MotionSet;
            return animator.GroundMotionBlocked && set && set.faceTravel && !set.UsesStrideLimits &&
                   ContinuesSlide(speedSq, animator.PlayingSlot);
        }

        // 충돌 플래그가 한 프레임 풀리더라도 실제로 걷기 속도를 넘기 전에는 달리기를 다시 시작하지 않는다.
        public static bool PreferWalk(bool sliding, GameplayTag slot, float speedSq, float walk) =>
            (sliding || slot == MotionTags.Walk) && walk > 0f && speedSq <= walk * walk;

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

                LocoStyle.Guard =>
                    abs <= 22.5f  ? MotionTags.Guard_Walk :
                    abs <= 67.5f  ? (right ? MotionTags.Guard_Walk_F_R45 : MotionTags.Guard_Walk_F_L45) :
                    abs <= 112.5f ? (right ? MotionTags.Guard_Walk_F_R90 : MotionTags.Guard_Walk_F_L90) :
                    abs <= 157.5f ? (right ? MotionTags.Guard_Walk_B_R45 : MotionTags.Guard_Walk_B_L45) :
                                    MotionTags.Guard_Walk_B,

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
            LocoStyle.Guard    => MotionTags.Guard_Walk,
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

        /// <summary>보폭 제한이 설정된 액터만 지상 가속과 제동을 적용한다.</summary>
        public static Vector3 Move(ActorAnimator animator, Vector3 current, Vector3 target,
            float sharpness, float deltaTime)
        {
            var set = animator.MotionSet;
            return set != null && set.UsesStrideLimits
                ? set.AdvanceStride(current, target, deltaTime, animator.StrideScale(set))
                : Vector3.Lerp(current, target, 1f - Mathf.Exp(-sharpness * deltaTime));
        }

        /// <summary>상태가 바뀌어도 현재 수평 속도에 맞는 걸음과 재생 배율을 유지한다.</summary>
        public static bool TryUpdateStride(ActorAnimator animator, Vector3 velocity,
            ref GameplayTag lastKey, float fade, bool stopping = false)
        {
            var set = animator.MotionSet;
            if (set == null || !set.UsesStrideLimits) return false;
            velocity.y = 0f;
            float speed = velocity.magnitude;
            var current = animator.PlayingSlot;
            float scaled = speed / animator.StrideScale(set);
            bool wasRunning = IsRunning(current);
            bool wasWalking = !wasRunning && IsGait(current, LocoStyle.Walk);
            bool running = set.ShouldRun(scaled, wasRunning);
            bool blocked = animator.GroundMotionBlocked;
            if (blocked && speed * speed < MIN_SPEED_SQ && animator.HasMoveClip(MotionTags.Idle))
            {
                if (current != MotionTags.Idle) animator.PlayMotion(MotionTags.Idle, fade);
                lastKey = MotionTags.Idle;
                return true;
            }

            // 밀림·급반전으로 한두 프레임만 임계치를 넘을 때는 기존 걸음을 이어 간다.
            // 새로 출발할 때, 벽을 타고 이동할 때, 빠른 추격에서는 현재 의도를 바로 따른다.
            if (!blocked && (wasWalking || wasRunning))
            {
                if (stopping) running = wasRunning;
                float delay = 0f;
                if (running != wasRunning)
                {
                    var motion = set.GetMotionSet(MotionTags.Run)?.motions;
                    if (motion?.Count == 1 && motion[0] != null)
                        delay = Mathf.Min(fade, motion[0].Duration / (4f * set.runStride.Cycles * set.maxStrideRate));
                    if (running && scaled >= set.runStride.speed)
                        delay = Mathf.Min(delay, Time.deltaTime);
                }
                if (!animator.ConfirmGaitChange(running != wasRunning, delay, Time.time)) running = wasRunning;
            }
            var style = running ? LocoStyle.Run : LocoStyle.Walk;
            var key = ResolveDirection(animator, velocity, animator.transform, style,
                current == MotionTags.Sprint ? MotionTags.Run : current);
            bool sprint = key == MotionTags.Run && set.ShouldSprint(scaled, current == MotionTags.Sprint);
            if (sprint) key = MotionTags.Sprint;
            if (key == default) return false;
            if (current != key || !animator.IsPlayingMotionSet)
            {
                animator.PlayMotion(key, fade);
            }
            lastKey = key;
            // 지지 중 짧은 감속이 오더라도 다리만 멈추지 않게 복귀 경계까지만 늦춘다.
            if (!blocked && running && wasRunning && scaled < set.gaitThresholds.x)
                speed = set.gaitThresholds.x * animator.StrideScale(set);
            animator.MatchTravelStride(key, speed, sprint ? set.sprintSpeed : running ? set.runStride.speed : set.walkStride.speed);
            return true;
        }

        private const float Sector = 360f / 8f;

        internal static bool IsRunning(GameplayTag key) => key == MotionTags.Sprint || IsGait(key, LocoStyle.Run);

        private static bool IsGait(GameplayTag key, LocoStyle style)
        {
            for (int i = 0; i < 8; i++)
                if (key == GetKey((i <= 4 ? i : i - 8) * Sector, style)) return true;
            return false;
        }

        /// <summary>몸의 정면을 유지한 채 direction으로 걷는 방향 클립을 고른다. 해당 걸음이 없으면 default.</summary>
        public static GameplayTag ResolveStrafe(ActorAnimator animator, Vector3 direction, Transform facing, LocoStyle style)
            => animator.HasMoveClip(ForwardKey(style)) && direction.sqrMagnitude > 0.0001f
                ? NearestStride(animator, direction.normalized, facing, style, animator.PlayingSlot) : default;

        // 8방향 중 실제 보유한 가장 가까운 방향을 고른다. 경계에서는 이전 방향에 한 구역의 1/8만큼 여유를 준다.
        private static GameplayTag NearestStride(ActorAnimator animator, Vector3 velocity, Transform facing,
            LocoStyle style, GameplayTag current)
        {
            velocity.y = 0f;
            if (velocity.sqrMagnitude < MIN_SPEED_SQ)
                return IsGait(current, style) ? current : ForwardKey(style);

            var local = facing.InverseTransformDirection(velocity);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            var preferred = GetKey(angle, style);
            if (preferred == current && animator.HasMoveClip(current)) return current;

            float best = float.PositiveInfinity;
            var result = ForwardKey(style);
            for (int i = -3; i <= 4; i++)
            {
                float direction = i * Sector;
                float error = Mathf.Abs(Mathf.DeltaAngle(angle, direction));
                var candidate = GetKey(direction, style);
                if (candidate == current) error -= Sector / 8f;
                if (error > best || (error == best && candidate != preferred)) continue;
                if (!animator.HasMoveClip(candidate)) continue;
                result = candidate;
                best = error;
            }
            return result;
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
            if (animator.MotionSet != null && animator.MotionSet.faceTravel && animator.HasMoveClip(BasicKey(style)))
                return BasicKey(style);
            if (style != LocoStyle.WalkSlow && animator.HasMoveClip(ForwardKey(style)))
                return NearestStride(animator, velocity, facing, style, current);
            var key = GetDirectionalKey(velocity, facing, style);
            if (animator.HasMoveClip(key)) return key;
            if (style == LocoStyle.WalkSlow)
                return ResolveDirection(animator, velocity, facing, LocoStyle.Walk, current);
            if (animator.HasMoveClip(BasicKey(style))) return BasicKey(style);
            var other = style == LocoStyle.Run ? LocoStyle.Walk : LocoStyle.Run;
            if (animator.HasMoveClip(ForwardKey(other)))
                return NearestStride(animator, velocity, facing, other, current);
            return default;
        }

        /// <summary>이동 방향이 바뀔 때만 재생하고 같은 모션 안에서도 걸음 주기를 맞춘다.</summary>
        public static void UpdateAnim(
            GameActor actor,
            KinematicCharacterController.KinematicCharacterMotor motor,
            ref UPlayGround.Gameplay.Tag.GameplayTag lastKey,
            LocoStyle style,
            float referenceSpeed,
            float crossfade = 0.15f,
            bool stopping = false)
        {
            Vector3 vel = motor.BaseVelocity;
            vel.y = 0f;
            bool sliding = Sliding(actor.Animator, vel.sqrMagnitude);
            if (!sliding && actor.Animator.GroundMotionBlocked && vel.sqrMagnitude < MIN_SPEED_SQ &&
                actor.Animator.HasMoveClip(MotionTags.Idle))
            {
                if (actor.Animator.PlayingSlot != MotionTags.Idle)
                    actor.Animator.PlayMotion(MotionTags.Idle, crossfade);
                lastKey = MotionTags.Idle;
                return;
            }
            if (TryUpdateStride(actor.Animator, vel, ref lastKey, crossfade, stopping)) return;

            if (!sliding && vel.sqrMagnitude < MIN_SPEED_SQ) return; // 감속 중 유지

            var set = actor.Animator.MotionSet;
            bool measured = set && set.maxStrideRate > 0f && style != LocoStyle.WalkSlow;
            if (measured && actor.Animator.TryMeasuredGait(vel.magnitude, IsRunning(actor.Animator.PlayingSlot), out bool run))
            {
                style = run ? LocoStyle.Run : LocoStyle.Walk;
                referenceSpeed = run ? actor.ActorController.MaxRunMoveSpeed : actor.ActorController.MaxWalkMoveSpeed;
            }
            else if (style == LocoStyle.Run && set && set.faceTravel)
            {
                float walk = actor.ActorController.MaxWalkMoveSpeed;
                if (PreferWalk(sliding, actor.Animator.PlayingSlot, vel.sqrMagnitude, walk) &&
                    actor.Animator.HasMoveClip(MotionTags.Walk))
                {
                    style = LocoStyle.Walk;
                    referenceSpeed = walk;
                }
            }

            var key = measured && style == LocoStyle.Run && actor.Animator.UseLongerStride(vel.magnitude, vel)
                ? MotionTags.Sprint : ResolveDirection(actor.Animator, vel, actor.transform, style, lastKey);
            if (key == default) return;
            // 제자리 선회나 다른 상태가 끼어들면 마지막 이동 키와 실제 재생 슬롯이 다를 수 있다.
            if (key != actor.Animator.PlayingSlot)
                actor.Animator.PlayMotion(key, crossfade);
            lastKey = key;
            actor.Animator.MatchTravelStride(key, vel.magnitude, referenceSpeed);
        }
    }
}
