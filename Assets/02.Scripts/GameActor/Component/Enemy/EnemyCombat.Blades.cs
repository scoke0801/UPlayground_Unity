using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.Combat;
using UPlayGround.Manager;
using UPlayGround.State;
using UPlayGround.Data.Actor;
using System;

namespace UPlayGround.Components
{
    public partial class EnemyCombat
    {
        // 검진의 마지막 한 자루만 시전 종료 뒤에도 남으며, 소환자의 수명을 따른다.
        private BossFieldView _returnBlade;
        private BossPatternSO _blade;
        private PlayerActor _carrier;
        private Vector3 _landing;
        private float _bladeReady, _bladeUntil, _interceptionReady;
        private int _swordCount, _pickupFrame;
        private bool _outside;
        private int _missed, _heat;
        private Transform _bladeBase, _bladeTip, _freeHand;
        internal UPlayGround.Particle.BladeWake ActiveWake { get; set; }

        internal void DuelSockets(out Transform guard,out Transform tip,out Transform hand)
        {
            if(!_bladeBase || !_bladeTip || !_freeHand)
            {
                foreach(var bone in _ownerActor.Animator.GetComponentsInChildren<Transform>(true))
                {
                    switch(bone.name)
                    {
                        case "Blade_Base": _bladeBase=bone; break;
                        case "Blade_Tip": _bladeTip=bone; break;
                        case "hand_l": _freeHand=bone; break;
                    }
                }
            }
            guard=_bladeBase;
            tip=_bladeTip;
            hand=_freeHand;
        }

        private int _frontHits, _pressureFrame = -1;
        private float _lastPressure;

        // 동일 시전의 다단 피해는 한 번만 센다. 파훼 보상 시간에는 압박을 쌓지 않는다.
        internal void RecordPressure(in HitRequest hit,bool stunned)
        {
            if (!_previousTrial || !_previousTrial.IsDuel || !hit.Attacker || hit.Attacker != ActorSvc.Objects.Player) return;
            var actor = _ownerActor;
            if (!actor || actor.BreakGauge && actor.BreakGauge.IsExposed ||
                stunned ||
                ActivePattern?.IsOpening == true || hit.AttackKind != Data.EnumType.AttackKind.NormalAttack ||
                hit.IsCounterAttack || Vector3.Dot(transform.forward,hit.Attacker.transform.position-transform.position)<=0)
            {
                _frontHits=0;
                return;
            }
            if (_pressureFrame == hit.CastFrame) return;
            _pressureFrame=hit.CastFrame;
            if(actor.ActorTime-_lastPressure>_previousTrial.counterWindow) _frontHits=0;
            _lastPressure=actor.ActorTime;
            _frontHits++;
        }
        private BossPatternSO _previousTrial;
        internal bool _charged;
        internal int Swords => _swordCount;
        private readonly MonsterActor[] _brood=new MonsterActor[2];
        private Func<ActorDefinitionSO,Vector3,MonsterActor> _spawnHelper;
        private ActorDefinitionSO _helper;
        private float _spread;
        bool BroodAlive(int i) => _brood[i] && _brood[i].isActiveAndEnabled && _brood[i].IsAlive();

        public void ConfigureBrood(ActorDefinitionSO helper,float spread,Func<ActorDefinitionSO,Vector3,MonsterActor> spawn)
        {
            _helper=helper;
            _spread=spread;
            _spawnHelper=spawn;
            Hatch(_brood.Length);
        }

        internal void Hatch(int count)
        {
            if(!_helper || _spawnHelper==null || !_ownerActor.IsAlive()) return;
            for(int i=0;i<_brood.Length && count>0;i++)
            {
                if(BroodAlive(i)) continue;
                var p=transform.position+transform.right*((i==0?1:-1)*_spread)+transform.forward*2;
                _brood[i]=_spawnHelper(_helper,p);
                count--;
            }
        }

        void ClearBrood()
        {
            for(int i=0;i<_brood.Length;i++)
            {
                if(BroodAlive(i)) _brood[i].gameObject.SetActive(false);
                _brood[i]=null;
            }
            _spawnHelper=null;
            _helper=null;
        }

        bool CanCastTrial(BossPatternSO p,float hp,float gap)
        {
            if (p.pressureHits>0 && (_frontHits<p.pressureHits || !ActorSvc.Objects.Player ||
                _ownerActor.ActorTime-_lastPressure>p.counterWindow ||
                Vector3.Dot(transform.forward,ActorSvc.Objects.Player.transform.position-transform.position)<=0)) return false;
            var center=TrialCenter??transform.position;
            float rear=p.arenaRadius-Vector3.Distance(center,transform.position-transform.forward*p.rearSpace)-1;
            if(p.rearSpace>0 && rear<=0) return false; 
            if(!p.Available(hp,gap,_swordCount,_missed,_heat,BroodAlive(0)||BroodAlive(1),p.rearSpace>0?rear+p.rearSpace:0)) return false;
            if(p.rule==CounterRule.Recall && _blade) return false;
            if(p.rule==CounterRule.Muster && _swordCount>=p.capacity) return false;
            if(p.duel is DuelMove.Landing or DuelMove.Chase) return true; // 앞서 돌진 전 거리로 검사했다.
            if(p.rule==CounterRule.Breath) return gap<=p.fields[0].length+2;
            if(p.rule is CounterRule.Lure or CounterRule.Trap) return gap<=p.reach;
            if(p.priority>0 || p.rule==CounterRule.Weight || p.rule==CounterRule.Pillar) return true;
            // 1타가 현재 위치를 도저히 덮지 못하는 근접기만 제외한다.
            var f=p.fields[0];
            if(f.anchor!=FieldAnchor.Caster) return true;
            if(f.shape==FieldShape.Fan || p.fields.Length==1 && f.shape!=FieldShape.Line)
                return gap<f.radius && gap>=f.inner;
            return f.shape!=FieldShape.Line || gap<f.length+Mathf.Abs(f.forward);
        }

        int RankTrial(BossPatternSO p,float distance)
        {
            if(!_previousTrial && p.first) return 50;
            if(_previousTrial==p) return 0;
            if(p.priority>0) return p.priority;
            if(p.duel is DuelMove.Chase or DuelMove.Landing) return 14;
            if(p.IsDuel && p.UsesBlade && distance < p.fields[0].radius)
                return p.after==_previousTrial?.code ? 40 : 12;
            if(p.rule==CounterRule.Volley && _swordCount>=3) return 45;
            if(_previousTrial && p.after==_previousTrial.code) return 30;
            if(_previousTrial && _previousTrial.fields[0].shape==p.fields[0].shape) return 1;
            return 2;
        }

        internal void ResolveTrial(BossPatternSO p,bool hurt,bool success)
        {
            if(p.rule==CounterRule.FlankStrike && p.count>1) _heat=success?0:_heat+1;
            if(p.heatRequired>0) _heat=0;
            if(p.hatch>0) Hatch(p.hatch);
            if(p.capacity<=0 || p.rule is CounterRule.Volley or CounterRule.Intercept or CounterRule.Recall) return;
            if(p.rule==CounterRule.Muster || hurt) _missed=0;
            else _missed++;
        }

        internal void ChargeSwords(int count,int capacity) => _swordCount=Mathf.Clamp(_swordCount+count,0,capacity);

        internal void LeaveBlade(BossPatternMotion motion,BossPatternSO pattern,Vector3 point,bool outside)
        {
            if(_blade || !_ownerActor.IsAlive()) return;
            _blade=pattern;
            _landing=point;
            _outside=outside;
            _bladeReady=_ownerActor.ActorTime+pattern.flinch;
            _bladeUntil=_bladeReady+pattern.required;
            _returnBlade??=new BossFieldView(transform);
            _returnBlade.Begin(motion,false);
        }

        private void ClearBlade()
        {
            _blade=null;
            _carrier=null;
            _returnBlade?.Clear();
        }

        private void UpdateBlade()
        {
            if(!_blade) return;
            var player=ActorSvc.Objects.Player;
            float t=_ownerActor.ActorTime;
            if(!player || !player.IsAlive() || !_ownerActor.IsAlive() || t>=_bladeUntil ||
                (_carrier && player!=_carrier) || _ownerActor.BreakGauge.IsExposed)
            { ClearBlade(); return; }
            _returnBlade.Frame(t);
            if(_carrier)
            {
                _returnBlade.Focus(transform.position+Vector3.up*1.25f,1-(_bladeUntil-t)/_blade.returnTime);
                var pos=player.transform.position+Vector3.up*1.15f+player.transform.right*.65f;
                _returnBlade.Blade(pos,pos+Vector3.up*1.8f,1);
            }
            else
            {
                Vector3 delta=player.transform.position-_landing;
                float dy=Mathf.Abs(delta.y);
                delta.y=0;
                bool within=delta.sqrMagnitude<_blade.radius*_blade.radius;
                if(!within) _outside=true;
                if(t>=_bladeReady)
                {
                    _returnBlade.Guide(player.transform.position,_landing,_blade.radius);
                    _returnBlade.Beacon(_landing,_blade.radius,(_bladeUntil-t)/_blade.required);
                    _returnBlade.Blade(_landing+Vector3.up*1.85f,_landing,1);
                    if(within && _outside && dy<1.1f)
                    {
                        _carrier=player;
                        _pickupFrame=Time.frameCount;
                        _bladeUntil=t+_blade.returnTime;
                    }
                }
            }
            _returnBlade.Finish();
        }

        internal void TryReturnBlade(GameActor attacker,int castFrame)
        {
            if(!_blade || !_carrier || attacker!=_carrier || castFrame<=_pickupFrame ||
                _ownerActor.ActorTime>=_bladeUntil || !_ownerActor.IsAlive()) return;
            float fraction=_blade.exposure;
            ClearBlade();
            _ownerActor.BreakGauge?.ApplyParryFraction(fraction,attacker);
        }
    }
}
