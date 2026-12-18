using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;

namespace UPlayGround
{
    /// <summary>몬스터 렉돌 연동: 피격 부위 임팩트와 사망 시체.</summary>
    public partial class MonsterActor
    {
        private ActorRagdoll _ragdoll;
        private Vector3 _lastHitPoint;
        private Vector3 _lastHitDirection;
        private float _lastHitPower;
        private bool _hasLastHit;

        private void ApplyRagdollHit(in HitRequest request, in CombatResult result)
        {
            if (_ragdoll == null || result.FinalDamage <= 0f)
                return;

            var settings = _ragdoll.Settings;
            float power = settings == null ? 0f : settings.ResolvePower(request.MotionPower,
                request.ReactionType, request.KnockbackForce, request.AirborneForce,
                request.PullForce, result.Damage.IsCritical);
            Vector3 direction = request.AttackDirection;
            if (request.Attacker != null && (request.ReactionType == AttackReactionType.Pull
                || direction.sqrMagnitude < 1e-6f))
            {
                direction = transform.position - request.Attacker.transform.position;
                if (request.ReactionType == AttackReactionType.Pull)
                    direction = -direction;
            }
            if (direction.sqrMagnitude < 1e-6f)
                direction = -transform.forward;
            if (request.ReactionType == AttackReactionType.Airborne && request.AirborneForce > 0f)
                direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized
                    * Mathf.Max(0f, request.KnockbackForce) + Vector3.up * request.AirborneForce;

            // 비치명타의 흔적이 독·낙사·직접 체력 변경에 재사용되지 않게 한다.
            if (_currentHealth <= 0f)
            {
                _lastHitPoint = request.HitPoint;
                _lastHitDirection = direction;
                _lastHitPower = power;
                _hasLastHit = true;
                return;
            }

            if (!_ragdoll.UseHitImpact)
                return;

            float strength = settings == null ? 1f
                : Mathf.Lerp(settings.hitStrengthRange.x, settings.hitStrengthRange.y, power);
            _ragdoll.ApplyHitImpact(request.HitPoint, direction, strength);
        }

        private void RecordRagdollFinishHit(Vector3 attackDirection)
        {
            if (_ragdoll == null)
                return;

            _lastHitPoint = TryGetSocket(ActorSocketType.Center, out Transform center) ? center.position : transform.position;
            _lastHitDirection = attackDirection;
            _lastHitPower = 1f;
            _hasLastHit = true;
        }

        /// <summary>사망 시 호출. 타격 정보가 없으면(독·낙사 등) 몸 중심에서 뒤로 쓰러진다.</summary>
        private void BeginRagdollDeath()
        {
            ActorRagdoll ragdoll = _ragdoll;
            if (ragdoll == null || !ragdoll.UseDeathRagdoll)
                return;

            if (_burrowExposure != null && _burrowExposure.HiddenAtDeath)
            {
                ResetRagdollForRevive();
                return;
            }

            Vector3 point = _hasLastHit
                ? _lastHitPoint
                : (TryGetSocket(ActorSocketType.Center, out Transform center) ? center.position : transform.position);
            Vector3 direction = _hasLastHit ? _lastHitDirection : -transform.forward;
            ragdoll.BeginDeath(point, direction, _hasLastHit ? _lastHitPower : 0f);
            _hasLastHit = false;
        }

        private void ResetRagdollForRevive()
        {
            _ragdoll?.ResetToAnimated();
            _hasLastHit = false;
        }
    }
}
