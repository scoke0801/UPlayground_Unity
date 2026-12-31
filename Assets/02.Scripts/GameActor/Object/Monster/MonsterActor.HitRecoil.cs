using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.State;

namespace UPlayGround
{
    /// <summary>몬스터의 방향성 피격 휘청임 연동.</summary>
    public partial class MonsterActor
    {
        private HitRecoilPose _hitRecoil;
        private bool _hitRecoilResolved;

        /// <summary>맞은 방향으로 상체를 튕긴다. 상태를 바꾸지 않으므로 이동·공격 판단은 그대로 이어진다.</summary>
        private void ApplyHitRecoil(in HitContext hit, bool playingReaction)
        {
            CombatReactionPolicySO.HitRecoilRule rule = CombatPolicyResolver.GetHitRecoil(
                Definition != null ? Definition.EffectiveCombatReactionPolicy : null, Grade);
            float peak = rule?.peakDegrees.Get(hit.AttackKind) ?? 0f;
            var profile = hit.ContactFeedback;
            if (profile != null)
            {
                peak *= profile.recoilScale * CombatFeedbackDispatcher.ContactGain(hit);
                if (playingReaction) peak *= profile.reactionBlend;
            }
            if (peak <= 0f || !IsAlive() || _externalHitReactionSuppressionCount > 0)
                return;

            // 누웠거나 잡힌 몸은 상체를 따로 젖히면 자세가 어긋난다.
            if (MovementController?.CurrentState?.StateId is null or ActorStateId.Airborne or ActorStateId.Knockdown
                or ActorStateId.Grabbed or ActorStateId.SpecialBreakVictim or ActorStateId.Death)
                return;

            if (ResolveHitRecoil() is { IsBound: true } recoil)
                recoil.Play(rule, ResolveKnockbackDirection(hit), peak,
                    profile != null ? profile.tremorSeconds : 0f, profile != null ? profile.tremorRatio : 0f);
        }

        /// <summary>정면이 아닌 방향의 타격에 앞에서 맞은 플린치를 얹으면 휘청임과 반대로 움직인다.</summary>
        private bool AllowsFlinch(in HitContext hit)
        {
            CombatReactionPolicySO.HitRecoilRule rule = CombatPolicyResolver.GetHitRecoil(
                Definition != null ? Definition.EffectiveCombatReactionPolicy : null, Grade);
            return rule == null || !rule.flinchOnlyFromFront
                || Vector3.Dot(ResolveKnockbackDirection(hit), -transform.forward) >= 0.5f;
        }

        // 피격 규칙이 꺼진 몬스터에는 컴포넌트를 만들지 않는다. 본 탐색도 첫 피격에 한 번만 한다.
        private HitRecoilPose ResolveHitRecoil()
        {
            if (_hitRecoilResolved) return _hitRecoil;
            _hitRecoilResolved = true;
            Animator body = Animator != null ? Animator.GetAnimancerComponent()?.Animator : null;
            if (!TryGetComponent(out _hitRecoil) && body != null && body.isHuman)
                _hitRecoil = gameObject.AddComponent<HitRecoilPose>();
            _hitRecoil?.TryBind(this, body);
            return _hitRecoil;
        }
    }
}
