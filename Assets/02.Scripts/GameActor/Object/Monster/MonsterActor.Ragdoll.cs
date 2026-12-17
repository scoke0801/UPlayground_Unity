using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.EnumType;

namespace UPlayGround
{
    /// <summary>몬스터 렉돌 연동: 피격 부위 임팩트와 사망 시체.</summary>
    public partial class MonsterActor
    {
        private const float RagdollBaseImpactStrength = 0.55f;
        private const float RagdollKnockbackStrengthPerForce = 0.04f;
        private const float RagdollMaxImpactStrength = 1.4f;

        private ActorRagdoll _ragdoll;
        private bool _ragdollResolved;
        private Vector3 _lastHitPoint;
        private Vector3 _lastHitDirection;
        private bool _hasLastHit;

        private ActorRagdoll Ragdoll
        {
            get
            {
                if (!_ragdollResolved)
                {
                    _ragdoll = GetComponent<ActorRagdoll>();
                    _ragdollResolved = true;
                }
                return _ragdoll;
            }
        }

        /// <summary>마지막 타격 위치·방향을 기억해 사망 시 시체가 그 방향으로 쓰러지게 한다.</summary>
        private void RecordRagdollHit(in HitRequest request)
        {
            if (Ragdoll == null)
                return;

            _lastHitPoint = request.HitPoint;
            _lastHitDirection = request.AttackDirection;
            _hasLastHit = true;
        }

        private void RecordRagdollFinishHit(Vector3 attackDirection)
        {
            if (Ragdoll == null)
                return;

            _lastHitPoint = TryGetSocket(ActorSocketType.Center, out Transform center) ? center.position : transform.position;
            _lastHitDirection = attackDirection;
            _hasLastHit = true;
        }

        private void PlayRagdollHitImpact(in HitRequest request)
        {
            ActorRagdoll ragdoll = Ragdoll;
            if (ragdoll == null || !ragdoll.UseHitImpact || request.Damage <= 0f)
                return;

            float strength = Mathf.Min(
                RagdollMaxImpactStrength,
                RagdollBaseImpactStrength + request.KnockbackForce * RagdollKnockbackStrengthPerForce);
            ragdoll.ApplyHitImpact(request.HitPoint, request.AttackDirection, strength);
        }

        /// <summary>사망 시 호출. 타격 정보가 없으면(독·낙사 등) 몸 중심에서 뒤로 쓰러진다.</summary>
        private void BeginRagdollDeath()
        {
            ActorRagdoll ragdoll = Ragdoll;
            if (ragdoll == null || !ragdoll.UseDeathRagdoll)
                return;

            Vector3 point = _hasLastHit
                ? _lastHitPoint
                : (TryGetSocket(ActorSocketType.Center, out Transform center) ? center.position : transform.position);
            Vector3 direction = _hasLastHit ? _lastHitDirection : -transform.forward;
            direction.y = Mathf.Max(direction.y, 0.15f);
            ragdoll.BeginDeath(point, direction);
            _hasLastHit = false;
        }

        private void ResetRagdollForRevive()
        {
            Ragdoll?.ResetToAnimated();
            _hasLastHit = false;
        }
    }
}
