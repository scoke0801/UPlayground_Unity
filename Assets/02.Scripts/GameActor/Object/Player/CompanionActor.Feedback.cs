using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Gameplay.Tag;

namespace UPlayGround
{
    /// <summary>
    /// 동료의 타격과 피격이 보이고 들리는 정도를 정한다.
    /// 시간 정지, 카메라, 진동은 조작 인물만 쓰므로 여기서 다루지 않는다.
    /// </summary>
    public sealed partial class CompanionActor
    {
        private HitRecoilPose _hurtPose;
        private ActorColorChanger _hurtColor;
        private bool _hurtBound;
        private float _staggerReady;

        internal float ContactScale => _settings.contactScale;
        internal float HurtVolume => _settings.hurtVolume * WarningVolume;

        /// <summary>피해야 할 예고가 있으면 동료의 소리를 줄여 예고음이 묻히지 않게 한다.</summary>
        private float WarningVolume
        {
            get
            {
                if (_field == null) return 1f;
                var point = _leader.transform.position;
                if (_field.InArea(point, _settings.supportRadius)) return _settings.warningVolume;
                foreach (var enemy in _candidates)
                    if (enemy && enemy.Combat && enemy.Combat.TryGetSwapEvadeThreat(point, _settings.interventionWindow,
                            0f, _settings.bodyRadius, out _) &&
                        enemy.ResolveDefenseType(enemy.Combat.CurrentSkill) == AttackDefenseType.Unblockable)
                        return _settings.warningVolume;
                return 1f;
            }
        }

        /// <summary>이번 타격의 충돌음 크기. 동료 여럿이 동시에 맞혀 소리가 뭉치면 0을 돌려준다.</summary>
        internal float MixImpact(in HitContext hit, bool heavy)
        {
            // 플레이어가 직접 부른 협공은 자신의 타격처럼 들려야 한다.
            if (hit.RequestType == HitRequestType.CompanionLink) return 1f;
            if (_field == null || !_field.TryTakeImpact(Time.unscaledTime, heavy, _settings.impactInterval)) return 0f;
            return (heavy ? _settings.heavyImpactVolume : _settings.impactVolume) * WarningVolume;
        }

        /// <summary>조작 인물이 때리는 중인 적은 동료의 타격으로 밀지 않는다.</summary>
        internal bool HoldsLeaderTarget(MonsterActor enemy) =>
            _leader && (enemy.HitByPlayerWithin(_settings.holdTargetSeconds) || (LeaderAttacking && Focused(enemy)));

        private static bool IsHeavyHurt(AttackReactionType reaction) => reaction is AttackReactionType.Heavy
            or AttackReactionType.KnockBack or AttackReactionType.Airborne or AttackReactionType.Knockdown
            or AttackReactionType.Stun or AttackReactionType.Grab;

        private void ShowHurt(in CombatResult result)
        {
            var hit = result.Hit;
            CombatFeedbackDispatcher.PlayDamageImpact(result);
            if (!_hurtBound) BindHurt();
            CombatFeedbackDispatcher.ApplyColorHit(_hurtColor);

            Vector3 push = KnockbackDirectionResolver.ResolveHorizontal(hit.AttackDirection,
                hit.Attacker != null ? hit.Attacker.transform : null, transform, Vector3.up);
            if (!IsAlive()) return;
            bool heavy = IsHeavyHurt(hit.ReactionType);
            if (heavy && TryStagger(push)) return;
            var rule = _settings.hurtRecoil;
            if (_hurtPose == null || rule is not { IsEnabled: true }) return;
            _hurtPose.Play(rule, push, rule.peakDegrees.Get(heavy ? AttackKind.HeavyAttack : hit.AttackKind));
        }

        private void BindHurt()
        {
            _hurtBound = true;
            _hurtColor = gameObject.AddComponent<ActorColorChanger>();
            var body = Animator != null ? Animator.GetAnimancerComponent()?.Animator : null;
            if (body == null || !body.isHuman) return;
            _hurtPose = gameObject.AddComponent<HitRecoilPose>();
            if (!_hurtPose.TryBind(this, body)) _hurtPose = null;
        }

        // 구조와 협공은 플레이어가 기대하는 결과이므로 끊지 않는다. 연달아 맞아도 한동안은 다시 비틀거리지 않는다.
        private bool TryStagger(Vector3 push)
        {
            if (_settings.staggerSeconds <= 0f || Time.time < _staggerReady || Time.time < _riseUntil
                || Linking || RescueTarget
                || Techniques?.ReversalTarget != null) return false;
            GameplayTag key = StaggerMotion(transform, push);
            if (!Animator.HasMotion(key) && !Animator.HasMotion(key = MotionTags.Hit_F)) return false;
            StopAttack();
            ResetAttackChain();
            ResetFollow();
            _evadingUntil = 0f;
            _returning = _hasOrder = false;
            var state = Animator.PlayMotion(key, _settings.blend);
            if (state == null) return false;
            _running = true;
            _riseUntil = Time.time + Mathf.Min(_settings.staggerSeconds, state.Length);
            _staggerReady = _riseUntil + _settings.staggerImmunity;
            return true;
        }

        private static GameplayTag StaggerMotion(Transform body, Vector3 push)
        {
            float front = Vector3.Dot(push, body.forward);
            float side = Vector3.Dot(push, body.right);
            if (Mathf.Abs(front) >= Mathf.Abs(side)) return front <= 0f ? MotionTags.Hit_F : MotionTags.Hit_B;
            return side <= 0f ? MotionTags.Hit_R : MotionTags.Hit_L;
        }
    }
}
