using UnityEngine;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;

namespace UPlayGround.Combat
{
    /// <summary>검날 궤적과 공중검 비행을 시전 시계에 맞춘다. 판정은 각 타당 한 번만 소비한다.</summary>
    internal sealed partial class BossPatternRun
    {
        Transform _bladeRoot, _bladeTip, _freeHand;
        Vector3 _lastRoot, _lastTip;
        bool _vulnerable;
        float _travel;

        internal bool UsesActionWalk => !_stopped && _stage==Stage.Cast &&
            _p.duel is (DuelMove.Intercept or DuelMove.Volley) && _p.reach>0;

        void PrepareDuel()
        {
            _actor.Combat.DuelSockets(out _bladeRoot,out _bladeTip,out _freeHand);
            if (_bladeRoot) _lastRoot=_bladeRoot.position;
            if (_bladeTip) _lastTip=_bladeTip.position;
        }

        void AdvanceCasting(float dt)
        {
            var root=_actor.transform.position;
            _forward=Vector3.RotateTowards(_forward,Aim(_target-root,_forward),_p.speed*dt,0);
            _side=Vector3.Cross(Vector3.up,_forward);
            // 검을 드는 동안 짧게 전진하고 유효 거리 안에 들어오면 양발을 세운다.
            float gap=Distance(root,_target)-Mathf.Max(_p.offset,_p.beyond);
            float speed=Mathf.Clamp(gap/dt,0,_p.reach);
            _drive=_forward*speed;
            if(Distance(root+_drive*dt,_arena)>_p.arenaRadius) _drive=Vector3.zero;
        }

        bool Duel(PlayerActor player,float dt,bool expired)
        {
            var kind=_p.duel;
            var cues=_motion.cues;
            if (kind==DuelMove.Palm && _success)
            {
                _view.Flash(_freeHand ? _freeHand.position : _origin+Vector3.up,true);
                _vulnerable=true;
                Open(_p.opening);
                return true;
            }
            if (UsesActionWalk) AdvanceCasting(dt);
            else if (_age<_p.commit && kind is (DuelMove.Volley or DuelMove.Thrust))
            {
                _forward=Aim(_target-_origin,_forward);
                _side=Vector3.Cross(Vector3.up,_forward);
            }
            if (_motion.forwardTravel is {length: > 0} travel)
            {
                // 원본의 전진 변위만 소비해 벽에 막혔을 때 밀린 거리를 뒤늦게 따라잡지 않는다.
                float distance=travel.Evaluate(_age);
                float delta=distance-_travel;
                _travel=distance;
                _drive=_forward*(delta/dt);
                if (Distance(_actor.transform.position+_drive*dt,_arena)>_p.arenaRadius)
                    _drive=Vector3.zero;
            }
            if (kind==DuelMove.Intercept)
            {
                if (_freeHand && _age<=_p.commit) _view.Focus(_freeHand.position,_age/_p.commit);
                Intercept(player);
                return true;
            }
            if(kind==DuelMove.Charge)
            {
                ChargeRack(dt);
                return true;
            }
            if(kind is DuelMove.Thrust or DuelMove.Volley)
            {
                Fly(player,kind==DuelMove.Volley,dt);
                return true;
            }
            if(kind==DuelMove.Palm && _freeHand && _age<cues[0].Impact)
                _view.Focus(_freeHand.position,_age/cues[0].Impact);
            if(kind==DuelMove.Landing)
            {
                var f=_p.fields[0];
                if(_age<cues[0].Impact)
                {
                    float remaining=Mathf.Max(0,_motion.forwardTravel.Evaluate(cues[0].Impact)-_travel);
                    Vector3 center=Ground(_actor.transform.position+_forward*(f.forward+remaining));
                    _view.Field(f,center,_forward,_age/cues[0].Impact);
                }
            }
            if(!_p.UsesBlade && kind is not (DuelMove.Palm or DuelMove.Landing)) return false;
            Vector3 root=_bladeRoot?_bladeRoot.position:_origin;
            Vector3 tip=_bladeTip?_bladeTip.position:root;
            for(int i=0;i<cues.Length && !_stopped;i++)
            {
                ref Area area=ref _areas[i];
                var f=_p.fields[i];
                float time=_age-cues[i].Impact;
                if (area.hit || time < -_p.contactWindow) continue;
                if(kind==DuelMove.Landing || kind==DuelMove.Palm || kind==DuelMove.Combo && i==0)
                {
                    if(time<0)continue;
                    area.hit=true;
                    var center=Ground(_actor.transform.position+_forward*f.forward);
                    _view.Flash(kind!=DuelMove.Landing && _freeHand ? _freeHand.position : center);
                    Strike(player,f,center,_forward);
                    continue;
                }
                if(time-dt>_p.contactWindow) continue;
                // 고정 프레임 사이에 지나간 검날의 안쪽과 끝을 함께 검사한다.
                if (!_actor.Combat.ActiveWake) _view.Edge(_lastTip,tip,root);
                if(_bladeTip && _bladeRoot && BladeContact(_lastRoot,root,_lastTip,tip,_target,_p.bladeRadius))
                {
                    area.hit=true;
                    _view.Flash(_target+Vector3.up);
                    Damage(player,f.phase,root);
                }
            }
            _lastRoot=root;
            _lastTip=tip;
            if (expired && !_stopped)
            {
                _vulnerable=_p.major && !_hurt;
                Open(_hurt || kind==DuelMove.Palm ? _p.recovery : _p.opening);
            }
            return true;
        }

        internal static bool BladeContact(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 foot,float radius)
        {
            int steps=Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(c,d)/radius),1,24);
            for(int j=0;j<=steps;j++)
            {
                float k=j/(float)steps;
                var root=Vector3.Lerp(a,b,k);
                var tip=Vector3.Lerp(c,d,k);
                if(Mathf.Min(root.y,tip.y)>foot.y+1.9f || Mathf.Max(root.y,tip.y)<foot.y)continue;
                if(BossPatternSO.Swept(root,tip,foot,radius))return true;
            }
            return false;
        }

        void PlaceSwordField(int i,ref Area a)
        {
            if(_p.duel==DuelMove.Crown)
                a.at=Ground(_start+a.direction*_p.offset);
            if(_p.duel==DuelMove.Judgment)
                a.at=Ground(_actor.transform.position+_forward*a.shape.forward);
        }

        void Fly(PlayerActor player,bool volley,float dt)
        {
            int count=volley?Mathf.Min(_ammo,_areas.Length):1;
            for(int i=0;i<count && !_stopped;i++)
            {
                ref Area a=ref _areas[i];
                if(a.hit)continue;
                var cue=_motion.cues[i];
                var f=_p.fields[i];
                float launch=cue.Impact-_motion.flight;
                float elapsed=_age-launch;
                float k=Mathf.Clamp01(elapsed/_motion.flight);
                float warning=Mathf.Clamp01((_age-cue.start)/(launch-cue.start));
                if(!a.locked)
                {
                    var origin=volley?_actor.transform.position:_origin;
                    a.at=origin+_side*f.side+_forward*f.forward;
                    a.direction=volley?Aim(_target-a.at,_forward):_forward;
                    a.shape=f;
                    a.start=a.at+Vector3.up*_p.launchHeight;
                    a.end=a.at+a.direction*f.length+Vector3.up;
                    a.locked=_age>=cue.start+_p.commit;
                }
                if(elapsed>=0 && !a.launched)
                {
                    a.launched=true;
                    if(volley)_actor.Combat.ChargeSwords(-1,_p.capacity);
                    _view.Flash(volley?a.start:_bladeTip?_bladeTip.position:a.start);
                }
                if(volley) _view.FlyingBlade(a.start,a.end,k);
                if(_age<cue.start)continue;
                float previous=f.length*Mathf.Clamp01((elapsed-dt)/_motion.flight);
                var to=a.at+a.direction*(k*f.length);
                if(k<1)
                {
                    var remaining=f;
                    remaining.length=f.length*(1-k);
                    _view.Field(remaining,to,a.direction,warning);
                }
                if(elapsed<0)continue;
                if(!volley)_view.Wave(to,a.direction,f.radius);
                if(!a.aligned && f.CrossesLane(_target-a.at,a.direction,previous,k*f.length))
                {
                    a.aligned=true;
                    Damage(player,f.phase,a.at+a.direction*previous);
                }
                if(k>=1)a.hit=true;
            }
            if(!_stopped && (count==0 || _areas[count-1].hit))Open(_hurt?_p.recovery:_p.opening);
        }
    }
}
