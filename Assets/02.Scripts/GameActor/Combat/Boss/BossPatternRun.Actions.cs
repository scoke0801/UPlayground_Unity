using UnityEngine;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.EnumType;
using UPlayGround.State;
using UPlayGround.Manager;

namespace UPlayGround.Combat
{
    internal sealed partial class BossPatternRun
    {
        void Inhale(PlayerActor player,float dt)
        {
            var jet=_p.jet;
            float windup=_motion.cues[0].warn;
            float age=_age-windup;
            Vector3 root=_actor.transform.position;
            if(_age<windup*.72f)
            {
                var desired=Quaternion.AngleAxis(jet.bias*Mathf.Rad2Deg,Vector3.up)*Aim(_target-root,_heading);
                _heading=Vector3.RotateTowards(_heading,desired,dt*2,0);
            }
            else if(age>0 && jet.track>0)
                _heading=Vector3.RotateTowards(_heading,Aim(_target-root,_heading),dt*jet.track,0);
            _drive=Vector3.zero;
            if(_hop && _age>=jet.hopStart && _age<jet.hopStart+jet.hopTime)
            {
                _drive=Vector3.ProjectOnPlane(_landing-root,Vector3.up)/Mathf.Max(dt,jet.hopStart+jet.hopTime-_age);
                _drive=Vector3.ClampMagnitude(_drive,jet.retreatTo/jet.hopTime);
            }
            if(_castPose!=null)
            {
                var window=_motion.jetWindow;
                _castPose.Speed=0;
                _castPose.NormalizedTime=age<0?Mathf.Lerp(0,window.x,_age/windup):
                    Mathf.Lerp(window.x,window.y,age/(_p.limit-windup));
            }
            Vector3 mouth=_upper && _jaw ? (_upper.position+_jaw.position)*.5f :
                _jaw?_jaw.position+Vector3.up*_motion.jetMuzzle.y:root+Vector3.up*2;
            var axis=_head?Aim(mouth-_head.position,_heading):_heading;
            // 공통 피벗을 쓰는 리그에서 입이 수직으로 열려도 역방향으로 발사하지 않는다.
            if(Vector3.Dot(axis,_heading)<.65f) axis=_heading;
            // 클립의 옆 고갯짓으로 예고했던 갈래가 뒤집히지 않도록 턱에서 조준선까지 수렴시킨다.
            float range=_p.fields[0].length;
            var center=Aim(root+_heading*range-mouth,_heading);
            axis=Vector3.RotateTowards(center,axis,Mathf.Atan2(jet.start,range),0);
            _forward=axis;
            Vector3 ground=Ground(mouth);
            var field=_p.fields[0];
            float travel=BreathSettings.Travel(age,_p.limit-windup);
            float sweep=jet.sweep*(1-2*Mathf.Clamp01(age/(_p.limit-windup)));
            int slot=0;
            while(slot<_victims.Length-1 && _victims[slot] && _victims[slot]!=player) slot++;
            if(_victims[slot]!=player){_victims[slot]=player;_nextHit[slot]=0;}
            var body=player.ActorController.Motor.Capsule;
            bool contact=false;
            for(int i=0;i<jet.angles.Length;i++)
            {
                var aim=Quaternion.AngleAxis((jet.angles[i]+sweep)*Mathf.Rad2Deg,Vector3.up)*axis;
                if(i==0 || age>=0)
                    _view.Breathe(mouth,ground,aim,field,_age,windup,_p.limit,travel,jet.start,
                        ActorSvc.Objects.Player?ActorSvc.Objects.Player.transform.position:_target);
                if(age<0) _view.WarnJet(ground,aim,field,jet.start,_age/windup);
                else if(_age>=_nextHit[slot])
                    contact|=jet.Touches(field,_target-mouth,aim,travel,body.radius,body.height,mouth.y-ground.y-.2f);
            }
            if(contact)
            {
                _nextHit[slot]=_age+jet.cooldown;
                Damage(player,0,ground);
            }
            if(!_stopped && _age>=_p.limit) Open(_p.recovery);
        }

        void Pursue(PlayerActor player,float dt)
        {
            var cue=_motion.cues[0];
            var p=_actor.transform.position;
            var rule=_p.rule;
            var f=_p.fields[0];
            _drive=Vector3.zero;
            if(rule==CounterRule.Lure && _castPose!=null && _stage!=Stage.Aftershock)
            {
                _castPose.Speed=0;
                _castPose.NormalizedTime=_stage==Stage.Cast?.68f*Mathf.Clamp01(_age/cue.Impact):
                    Mathf.Lerp(.68f,.99f,Distance(p,_origin)/_p.reach);
            }
            if(_stage==Stage.Cast)
            {
                if(rule==CounterRule.Trap && _p.fields.Length>2 && _actor.GetHealthPercent()<=_p.late)
                {
                    var venom=_motion.cues[2];
                    ref var patch=ref _areas[2];
                    if(_age>=venom.start && !patch.hit)
                    {
                        if(!patch.locked) { patch.at=Ground(_target); patch.locked=true; }
                        var area=_p.fields[2];
                        if(_age<venom.Impact) _view.Field(area,patch.at,_forward,(_age-venom.start)/venom.warn);
                        else
                        {
                            patch.hit=true;
                            Strike(player,area,patch.at,_forward);
                            if(_stopped) return;
                            _view.Flash(patch.at);
                        }
                    }
                }
                if(rule==CounterRule.Trap && BossPatternSO.Swept(_previous,_target,_mark,_p.radius)) _departed=true;
                if(!_departed) _view.Bait(_mark,_p.radius,rule==CounterRule.Trap);
                if(_age<cue.start)
                {
                    _forward=Vector3.RotateTowards(_forward,Aim(_target-p,_forward),dt*3,0);
                    return;
                }
                f.length=_p.reach;
                _view.Field(f,Ground(p),_forward,(_age-cue.start)/cue.warn,true);
                if(_age<cue.Impact) return;
                _lastPosition=p;
                Enter(Stage.Charge);
            }
            if(_stage==Stage.Charge)
            {
                if(!_departed)
                {
                    _view.Bait(_mark,_p.radius,rule==CounterRule.Trap);
                    if(_p.CrossedBait(_origin,_forward,_lastPosition,p,_mark)) _crossed=true;
                    if(rule==CounterRule.Trap && BossPatternSO.Swept(_previous,_target,_mark,_p.radius)) _departed=true;
                }
                if(!_chargeHit && BossPatternSO.Swept(_lastPosition-_previous,p-_target,Vector3.zero,f.radius) &&
                    _target.y-p.y<f.height)
                {
                    _chargeHit=true;
                    Damage(player,0,p);
                    if(_stopped) return;
                }
                _lastPosition=p;
                float remaining=_p.reach-Distance(p,_origin);
                if(remaining>.1f && Distance(p,_arena)<_p.arenaRadius && _age<_p.returnTime)
                {
                    _drive=_forward*Mathf.Min(_p.speed,remaining/Mathf.Max(.001f,dt));
                    return;
                }
                if(rule==CounterRule.Lure)_actor.Animator.PlayMotion(MotionTags.Idle,.18f);
                if(_crossed && !_hurt && !_departed)
                {
                    _view.Flash(p,true);
                    _success=true;
                    StunTime=_p.opening;
                    Enter(Stage.Finished);
                    return;
                }
                _view.Flash(p);
                if(rule==CounterRule.Trap) _forward=Aim(_target-p,-_forward);
                Enter(Stage.Aftershock);
            }
            var follow=_p.fields[1];
            var facing=_forward;
            float delay=_motion.cues[1].warn;
            if(_age<delay) _view.Field(follow,p,facing,_age/delay);
            else
            {
                Strike(player,follow,p,facing);
                if(!_stopped){ _view.Flash(p); Open(_p.recovery); }
            }
        }

        void Land(float dt)
        {
            var diff=Vector3.ProjectOnPlane(_landing-_actor.transform.position,Vector3.up);
            if(diff.magnitude<.35f || _age>_p.returnTime)
            {
                _view.Flash(_actor.transform.position,true);
                Open(_landTime);
                return;
            }
            _drive=Vector3.ClampMagnitude(diff/Mathf.Max(dt,.001f),_p.speed);
        }

        void ArrangeSwords()
        {
            var toCenter=Aim(_arena-_start,-_forward);
            bool wall=Distance(_start,_arena)>_p.arenaRadius-4.28f;
            var axis=wall?toCenter:Aim(_start-_origin,_forward);
            for(int i=0;i<_areas.Length-1;i++)
            {
                ref var slot=ref _areas[i];
                var f=_p.fields[i];
                float r=Mathf.Sqrt(f.side*f.side+f.forward*f.forward);
                float a=wall?-76+32*i+(i>=3?24:0):Mathf.Atan2(f.side,f.forward)*Mathf.Rad2Deg;
                Vector3 point=_start+Quaternion.AngleAxis(a,Vector3.up)*axis*(r+(wall?1.68f:0));
                slot.at=Ground(_arena+Vector3.ClampMagnitude(point-_arena,_p.arenaRadius-.2f));
                slot.locked=true;
                slot.shape=f;
                slot.direction=axis;
            }
        }

        void ChargeRack(float dt)
        {
            if(!_p.IsDuel)_drive=Vector3.zero;
            var root=_actor.transform.position;
            if(_step==0 && Distance(root,_target)<_p.reach)
            {
                var desired=Clamp(_target-_forward*_p.offset);
                if(Distance(desired,_target)>Distance(root,_target))
                    _drive=Vector3.ClampMagnitude((desired-root)/Mathf.Max(.001f,dt),_p.speed);
            }
            _view.Focus(root+Vector3.up*2,_age/_p.limit);
            if(_age>=_motion.cues[_step].Impact)
            {
                _actor.Combat.ChargeSwords(_p.count,_p.capacity);
                _view.Flash(root+Vector3.up*2,true);
                if(++_step>=_areas.Length || _actor.Combat.Swords>=_p.capacity) Open(_p.recovery);
            }
        }

        void TrackFuse()
        {
            while(_step<_areas.Length && _age>=_p.required*_step)
            {
                ref var spot=ref _areas[_areas.Length-1-_step++];
                spot.at=Ground(_target);
                spot.shape=_p.fields[_areas.Length-_step];
                spot.direction=_forward;
                spot.locked=true;
            }
            for(int i=_areas.Length-_step;i<_areas.Length;i++)
            {
                if(_areas[i].hit) continue;
                var point=_areas[i].at+Vector3.up*.14f;
                _view.Focus(point,.66f);
                if(i>0 && _areas[i-1].locked)
                    _view.Beam(point,_areas[i-1].at+Vector3.up*.14f,_age<_motion.cues[i].start?.034f:_p.radius,
                        _motion.accent*.56f);
            }
        }

        void TransformArea(int i,ref Area a)
        {
            switch(_p.rule)
            {
                case CounterRule.Bounce:
                    if(i==0)
                    {
                        Vector3 offset=Vector3.ProjectOnPlane(_origin-_arena,Vector3.up);
                        float dot=Vector3.Dot(offset,a.direction);
                        a.shape.length=Mathf.Max(.01f,-dot+Mathf.Sqrt(Mathf.Max(0,dot*dot+_p.arenaRadius*_p.arenaRadius-offset.sqrMagnitude)));
                    }
                    else
                    {
                        a.at=Ground(_origin+_areas[0].direction*_areas[0].shape.length);
                        a.direction=Vector3.Reflect(_areas[0].direction,Aim(a.at-_arena,_forward));
                    }
                    break;
                case CounterRule.Relay:
                    a.at=Ground(Clamp(a.at));
                    break;
                case CounterRule.Mirror:
                    if(i==2) a.at=_mark;
                    break;
                case CounterRule.Shift:
                    if(Vector3.Dot(_arena-_start,_side)<0) a.at-=_side*(2*a.shape.side);
                    break;
            }
        }

        void Thunder(PlayerActor player)
        {
            var last=_motion.cues[2];
            if(!_areas[2].hit)
            {
                if(player.ActorController.CurrentState?.StateId!=ActorStateId.Dodge)
                {
                    _beforeDodge=Distance(_target,_origin);
                    _holder=player;
                }
                else if(_age>=last.Impact && player==_holder && !player.CanTakeDamage())
                {
                    float d=Distance(_target,_origin);
                    _inward=d<_p.fields[2].radius && d<_beforeDodge-.14f;
                }
            }
            else if(_age<_motion.cues[3].start)
            {
                if(_inward) _view.Focus(_origin+Vector3.up*2,_actor.Combat._charged?1:0);
            }
            else _view.Focus(_origin+Vector3.up*2,_damage/_p.required);
        }

        void Absorb(PlayerActor player)
        {
            float f=Mathf.Clamp01(_age/_p.returnTime);
            _mark=Ground(Vector3.Lerp(Clamp(_start+_side*_p.offset),_origin,f));
            if(!_hasToken && f<1 && Distance(_target,_mark)<_p.radius) _hasToken=true;
            if(!_hasToken && f<1)
            {
                _view.Beacon(_mark,_p.radius,f);
                _view.Focus(_mark+Vector3.up,1-f);
            }
            else _view.Focus(_origin+Vector3.up*2,_damage/_p.required);
            if(_actor.GetHealthPercent()>_p.late && f>=1)
            {
                if(!_hasToken) _actor.ApplyHealingEffect(_actor.MaxHealth*_p.heal);
                Open(_hasToken?_p.opening*.4f:_p.recovery);
            }
        }

    }
}
