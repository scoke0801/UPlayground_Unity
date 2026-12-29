using UPlayGround.Combat;
using UPlayGround.Data;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Path;
using UPlayGround.UI;
using UnityEngine;

namespace UPlayGround.Components
{
    /// <summary>플레이어 공격의 숫자, 히트 FX, 카메라와 히트스톱 표현 책임.</summary>
    public sealed class PlayerCombatPresenter
    {
        private readonly PlayerAttackHitFeedbackProfile _profile;

        public PlayerCombatPresenter(PlayerAttackHitFeedbackProfile profile) => _profile = profile;

        public void ShowHit(in CombatResult result)
        {
            if (!CombatFeedbackDispatcher.IsDamageContact(result)) return;
            var context = new CombatFeedbackContext(
                result.Hit,
                result.Hit.HitPoint == Vector3.zero && result.Victim != null
                    ? result.Victim.transform.position : result.Hit.HitPoint,
                result.Hit.AttackDirection,
                result.Hit.HitTarget,
                result.FinalDamage,
                result.FloaterStyle,
                ResolveHitFxKey(result.Hit));
            CombatFeedbackDispatcher.ShowDamageFloater(context);
            CombatFeedbackDispatcher.ShowHitFx(context);
            // 충돌음은 피격자(MonsterActor/PlayerActor)가 소유한다. 여기서 부르면 이중 재생이 된다.
        }

        /// <summary>대표에서 빠진 적은 자신의 로컬 정지만 적용한다.</summary>
        public void ApplyVictimImpact(AttackData data, GameActor victim, bool exposed)
            => CombatFeedbackDispatcher.ApplyPlayerAttackHitFeedback(data, _profile, victim,
                false, exposed, external: false, victimOnly: true);

        public void ApplyImpact(AttackData attackData, bool protectParryWindow, GameActor victim,
            bool killed, bool exposed, bool external, Data.Combat.PlayerImpactRole? role = null)
        {
            if (attackData == null) return;
            if (protectParryWindow && !attackData.isCounterAttack && !attackData.useCounterHitFeedback)
                return;
            CombatFeedbackDispatcher.ApplyPlayerAttackHitFeedback(attackData, _profile, victim, killed, exposed, external,
                contactRole: role);
        }

        private static string ResolveHitFxKey(in HitContext hit)
            => !string.IsNullOrWhiteSpace(hit.HitParticleName)
                ? hit.HitParticleName
                : FXKeyType.DefaultCombatHit.ToKey();
    }
}
