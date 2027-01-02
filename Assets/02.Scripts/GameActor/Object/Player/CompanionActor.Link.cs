using UnityEngine;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Manager;

namespace UPlayGround
{
    /// <summary>방어 성공 직후의 협공과 무기마다 다른 협공 효과를 맡는다.</summary>
    public sealed partial class CompanionActor
    {
        private bool _linkReply;
        private CompanionLinkEffect _linkEffect;

        /// <summary>부르면 일어날 효과의 그림. 연결된 효과가 없으면 비어 있다.</summary>
        public Sprite LinkIcon => ResolveLink() ? _linkEffect.icon : null;

        /// <summary>방금 공격을 막아 낸 상대에게 정해진 짧은 시간 안에만 부를 수 있다.</summary>
        public bool CanCallReply(MonsterActor enemy) =>
            enemy && _field != null && _field.TryGetReply(Time.time, out var open, out _) && open == enemy
            && !(enemy.BreakGauge && enemy.BreakGauge.IsExposed) && CanReachLink(enemy);

        private void ApplyLinkEffect(MonsterActor enemy, Vector3 point)
        {
            bool alive = enemy && enemy.IsAlive();
            switch (_linkEffect.kind)
            {
                case CompanionLinkKind.Crush:
                    if (!alive || !enemy.BreakGauge) return;
                    if (!enemy.BreakGauge.ExtendExposure(_linkEffect.seconds) &&
                        enemy.BreakGauge.ApplyParryFraction(_linkEffect.amount, this) <= 0f) return;
                    break;
                case CompanionLinkKind.Gather:
                    if (!GatherAround(enemy, point)) return;
                    break;
                case CompanionLinkKind.Heal:
                    _leader.ApplyPercentHealingEffect(_linkEffect.amount);
                    foreach (var ally in _party.Values)
                        if (ally && ally.CharacterType != _leader.CharacterType)
                            ally.ApplyHealingEffect(ally._maximum * _linkEffect.amount);
                    break;
                case CompanionLinkKind.Weaken:
                    // 기술로 건 더 큰 약점은 덮어쓰지 않는다.
                    if (!alive || enemy.RendMultiplier > 1f + _linkEffect.amount) return;
                    enemy.Rend(_linkEffect.seconds, _linkEffect.amount);
                    break;
                case CompanionLinkKind.Ward:
                    if (!_leader.GrantLinkWard(_leader.MaxHealth * _linkEffect.amount, _linkEffect.seconds)) return;
                    break;
                case CompanionLinkKind.Surge:
                    var type = _leader.CharacterType;
                    _leader.AddSkillGaugeForCharacter(type,
                        _leader.GetMaxSkillGaugeForCharacter(type) * _linkEffect.amount);
                    break;
                default:
                    return;
            }
            if (!string.IsNullOrEmpty(_linkEffect.label))
                ActorSvc.UI?.ShowDamageFloaterLabel(point + Vector3.up * .6f, _linkEffect.label);
        }

        // 정예와 보스, 조작 인물이 때리는 적은 제자리에 둔다.
        private bool GatherAround(MonsterActor center, Vector3 point)
        {
            bool pulled = false;
            _field.Observe(this, _leader, _settings);
            foreach (var enemy in _candidates)
            {
                if (!enemy || enemy == center || enemy.Grade is MonsterActorGrade.Elite or MonsterActorGrade.Boss
                    || !enemy.CanTakeDamage() || enemy.ActorController == null || HoldsLeaderTarget(enemy)) continue;
                float distance = Vector3.ProjectOnPlane(point - enemy.transform.position, Vector3.up).magnitude;
                if (distance > _linkEffect.radius || distance <= _linkEffect.amount) continue;
                enemy.ActorController.GatherTo(point, _linkEffect.amount, _linkEffect.seconds);
                pulled = true;
            }
            return pulled;
        }
    }
}
