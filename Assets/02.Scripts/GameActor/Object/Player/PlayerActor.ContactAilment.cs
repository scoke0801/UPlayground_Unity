using UnityEngine;
using UPlayGround.Data.Combat;
using UPlayGround.State;
using UPlayGround.Manager;
using UPlayGround.UI;

namespace UPlayGround
{
    public partial class PlayerActor
    {
        private ContactAilment _ailment;
        private MonsterActor _inflictor;
        private int _ticksLeft;
        private float _tickDelay;

        internal void InflictContactAilment(MonsterActor source,ContactAilment effect)
        {
            if (effect.ticks<=0 || effect.interval<=0 || !IsAlive()) return;
            // 같은 효과를 다시 받으면 다음 피해 시각을 유지한다.
            if (_ticksLeft==0 || _inflictor!=source || _ailment.rollOff!=effect.rollOff || _ailment.drain!=effect.drain)
                _tickDelay=effect.interval;
            _ailment=effect;
            _inflictor=source;
            _ticksLeft=effect.ticks;
        }

        private void ClearContactAilment()
        {
            _inflictor=null;
            _ticksLeft=0;
            _ailment=default;
        }

        private void TickContactAilment()
        {
            if (_ticksLeft<=0) return;
            if (!IsAlive() || !_inflictor || !_inflictor.isActiveAndEnabled || !_inflictor.IsAlive()
                || (_ailment.rollOff && MovementController?.CurrentState?.StateId==ActorStateId.Dodge))
            {
                if(_inflictor && _inflictor.IsAlive() && _ailment.rollOff && IsAlive())
                    _inflictor.Combat?.ShowTransfer(transform.position+Vector3.up,false);
                ClearContactAilment();
                return;
            }
            if (DeltaTime<=0 || UltimateWindowRemaining>0) return;
            _tickDelay-=DeltaTime;
            while (_ticksLeft>0 && _tickDelay<=.00001f)
            {
                _tickDelay+=_ailment.interval;
                _ticksLeft--;
                if (!IsTrainingInvincible && CanTakeDamage())
                {
                    float hp=_currentHealth;
                    AbilitySystem.ApplyResolvedDamage(_ailment.damage);
                    float lost=hp-_currentHealth;
                    if (lost>0)
                    {
                        if (_ailment.drain)
                        {
                            _inflictor.ApplyHealingEffect(lost);
                            _inflictor.Combat?.ShowTransfer(transform.position+Vector3.up,true);
                        }
                        OnHpChanged?.Invoke(_currentHealth,_maxHealth);
                        ActorSvc.UI?.ShowDamageFloater(transform.position,lost,FloatStyle.PlayerDamage);
                    }
                    if (!IsAlive()) { ClearContactAilment(); OnDeath(null); return; }
                }
                if (_ticksLeft==0) ClearContactAilment();
            }
        }
    }
}
