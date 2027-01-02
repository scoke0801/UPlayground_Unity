using UnityEngine;
using UPlayGround.Components;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Data.Combat;
using UPlayGround.Data.EnumType;
using UPlayGround.Manager;
using UPlayGround.State;

namespace UPlayGround.Combat
{
    /// <summary>사망이나 전이 시 상태와 함께 소유권을 잃는 반격 자세. 지연 콜백을 남기지 않는다.</summary>
    internal sealed class OpeningPose
    {
        readonly MonsterActor _actor;
        readonly Animancer.AnimancerState _state;
        readonly float _start, _end, _down, _rise, _duration;
        bool _rising;

        internal OpeningPose(MonsterActor actor, UPlayGround.Animation.MotionSetAsset pose, float duration)
        {
            _actor = actor;
            _duration = duration;
            _down = Mathf.Min(.62f, .42f*duration);
            _rise = Mathf.Min(.42f, .26f*duration);
            var part = pose.motionSet.motions[0];
            _start = part.ClipStartTime;
            _end = part.ClipEndTime;
            _state = actor.Animator.PlayMotionSetAsset(pose, Mathf.Min(.16f,.2f*duration));
            Tick(0);
        }

        internal void Tick(float t)
        {
            if (_rising || !_actor || !_actor.IsAlive()) return;
            if (t >= _duration - _rise)
            {
                _rising = true;
                _actor.Animator.PlayMotion(MotionTags.Idle, _rise);
                return;
            }
            if (_state == null) return;
            _state.Speed = 0;
            float sag=Mathf.SmoothStep(0,1,t/_down);
            float breath=t>_down ? .035f*(1-Mathf.Cos((t-_down)*4.7f)) : 0;
            _state.Time = Mathf.Lerp(_start, _end, sag-breath);
        }
    }

    /// <summary>한 번 시전한 전장 패턴의 판정, 예고, 반환 및 중단을 한 행동 시계로 묶는다.</summary>
    internal sealed partial class BossPatternRun
    {
        enum Stage { Cast, Return, Flinch, Drop, Aim, Charge, Aftershock, Land, Opening, Finished }
        struct Area
        {
            public bool locked, launched, hit, aligned;
            public Vector3 start, end, core;
            public Vector3 at, direction;
            public StrikeField shape;
        }

        readonly MonsterActor _actor;
        readonly BossPatternMotion _motion;
        readonly BossPatternSO _p;
        BossFieldView _view;
        readonly Data.AttackData[] _interceptHits;
        float _lastFieldTime;
        readonly Area[] _areas;
        readonly Vector3[] _refuges = new Vector3[3];
        readonly Vector3 _origin, _arena, _start;
        readonly int _ground = LayerMask.GetMask("Ground");
        readonly PlayerActor _initiator;
        readonly Transform _jaw, _upper, _head, _hand;
        int _armedFrame=-1;
        Vector3 CounterPoint=>_mark+Aim(_origin-_mark,-_forward)*_motion.effects.counterOffset;
        Vector3 Palm=>_hand?_hand.position+_actor.transform.rotation*_motion.effects.palm:
            _origin+Vector3.up*2.7f+_side*1.25f;
        readonly PlayerActor[] _victims=new PlayerActor[4];
        readonly float[] _nextHit=new float[4];
        Vector3 _drive,_lastPosition,_landing;
        bool _hop,_crossed,_hasToken,_split,_inward;
        int _lastCast=-1,_tokenFrame,_ammo;
        PlayerActor _holder;
        float _beforeDodge,_landTime;
        public bool DidHit => _hurt;
        internal bool IsPreparation => _p.rule==CounterRule.Muster;
        internal bool IsOpening => _stage==Stage.Opening && _vulnerable;
        public bool IsHop => _hop && _stage==Stage.Cast && _age>=_p.jet.hopStart && _age<_p.jet.hopStart+_p.jet.hopTime;
        public float Lift => 4*_p.jet.hopHeight*(1-2*(_age-_p.jet.hopStart)/_p.jet.hopTime)/_p.jet.hopTime;
        readonly ulong _exposure;
        Vector3 _mark, _anchor, _forward, _target, _previous, _side, _heading;
        float _elapsed, _age, _duration, _held, _damage, _distance, _speed;
        bool _departed, _success, _hurt, _chargeHit, _stopped;
        float _lastWave = -1;
        int _step;
        PressurePlate _plate;
        OpeningPose _pose;
        Animancer.AnimancerState _castPose;
        public void AttachPose(Animancer.AnimancerState state)
        {
            if (_p.rule==CounterRule.Lure || _p.rule==CounterRule.Breath && _motion.jetWindow.y>_motion.jetWindow.x)
                _castPose=state;
        }
        Stage _stage;

        public float StunTime { get; private set; }
        public Vector3 Velocity => _stage==Stage.Charge && _p.rule==CounterRule.Pillar ? _forward*_speed : _drive;
        public Quaternion Facing => _p.rule==CounterRule.Breath ? Quaternion.LookRotation(_heading) : Quaternion.LookRotation(_forward);
        public string Phase => _stage.ToString();
        public Vector3 Goal => _mark;
        public float Charge => _plate.Held;
        public int Hits { get; private set; }

        public BossPatternRun(MonsterActor actor, BossPatternMotion motion, BossPatternSO pattern, BossFieldView view)
        {
            _actor = actor;
            _motion = motion;
            _p = pattern;
            _view = view;
            _areas = new Area[pattern.fields.Length];
            // 다음 기술이 현재 공격 정보를 교체해도 각 핵은 원래 시전의 피해와 출처를 쓴다.
            if(pattern.duel==DuelMove.Intercept)
            {
                _interceptHits=new Data.AttackData[_areas.Length];
                foreach(var field in pattern.fields)
                    _interceptHits[field.phase]=actor.Combat.CreateProjectileAttackData(field.phase);
            }
            _initiator = ActorSvc.Objects.Player;
            _origin = actor.transform.position;
            _anchor = _target = _start = _previous = _initiator ? _initiator.transform.position : _origin + actor.transform.forward;
            _arena = actor.Combat.TrialCenter ?? (_start+_origin)*.5f;
            _forward = Aim(_target-_origin, actor.transform.forward);
            _heading = _forward;
            _side = Vector3.Cross(Vector3.up,_forward);
            _exposure = actor.BreakGauge ? actor.BreakGauge.ExposureSequence : 0;
            _mark = Ground(Clamp(_start+_side*pattern.offset));
            if (_p.rule == CounterRule.Pillar || _p.rule == CounterRule.Return) _mark = Ground(Clamp(_start));
            if (_p.rule==CounterRule.Shelter) _mark=Ground(Clamp(_start-_forward*_p.offset));
            if (_p.rule is CounterRule.Lure or CounterRule.Trap)
            {
                var right=_start+_side*_p.offset-_forward*(_p.radius*1.25f);
                var left=right-_side*(2*_p.offset);
                _mark=Ground(Clamp(Distance(right,_arena)<Distance(left,_arena)?right:left));
            }
            if (_p.rule==CounterRule.Breath)
            {
                var jet=_p.jet;
                foreach(var bone in actor.Animator.GetComponentsInChildren<Transform>(true))
                {
                    if(bone.name==jet.upper) _upper=bone;
                    if(bone.name==jet.lower) _jaw=bone;
                    if(bone.name==jet.skull) _head=bone;
                }
                if(Distance(_origin,_start)<jet.retreatAt)
                {
                    _landing=Ground(Clamp(_start-_forward*jet.retreatTo));
                    _hop=Vector3.Dot(_landing-_origin,-_forward)>.35f;
                }
            }
            if(!string.IsNullOrEmpty(motion.hand))
            {
                foreach(var bone in actor.Animator.GetComponentsInChildren<Transform>(true))
                    if(bone.name==motion.hand) { _hand=bone; break; }
            }
            _ammo=actor.Combat.Swords;
            if (_p.IsDuel) PrepareDuel();
            if(_p.rule==CounterRule.Recall) ArrangeSwords();
            _view.Begin(motion);
        }

        static Vector3 Aim(Vector3 v,Vector3 fallback)
        {
            v.y = 0;
            return v.sqrMagnitude>.0001f ? v.normalized : fallback;
        }

        Vector3 Clamp(Vector3 p) => _arena + Vector3.ClampMagnitude(p-_arena,_p.arenaRadius-2.25f);

        Vector3 Ground(Vector3 p)
        {
            return Physics.Raycast(p+Vector3.up*3f,Vector3.down,out var hit,12,_ground,
                QueryTriggerInteraction.Ignore) ? hit.point : p;
        }

        static float Distance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return (a-b).magnitude;
        }

        public void OnHit(in HitRequest hit,float dealt)
        {
            var player=ActorSvc.Objects.Player;
            if (_stage!=Stage.Cast || !player || hit.Attacker!=player || _success || dealt<=0) return;
            var rule=_p.rule;
            if (_p.duel==DuelMove.Palm && _age<_motion.cues[0].Impact &&
                (hit.IsCounterAttack || hit.AttackKind is AttackKind.HeavyAttack or AttackKind.ChargeAttack))
            {
                _success=true;
                return;
            }
            if(rule==CounterRule.Passage && OnPath(player.transform.position))
            {
                _damage+=Mathf.Max(0,hit.BreakDamage);
                _success=_damage>=_p.required;
                return;
            }
            if(rule==CounterRule.Absorb || rule==CounterRule.Thunder)
            {
                if(rule==CounterRule.Thunder && _age<_motion.cues[3].start) 
                {
                    if(_inward && _age>=_motion.cues[2].Impact && Distance(_target,_origin)<=_p.reach)
                        _actor.Combat._charged=true;
                    return;
                }
                if(_actor.GetHealthPercent()>_p.late) return;
                if(rule==CounterRule.Thunder && _actor.Combat._charged)
                {
                    _actor.Combat._charged=false;
                    _damage+=_p.required*_p.decay;
                }
                _damage+=dealt;
                _success=_damage>=_p.required;
                return;
            }
            if(rule==CounterRule.Pollen)
            {
                _success=_holder==player && hit.CastFrame>_tokenFrame;
                return;
            }
            if(hit.CastFrame<=_lastCast) return;
            if(rule==CounterRule.FlankStrike)
            {
                Vector3 delta=player.transform.position-_origin;
                if(_p.count==1 && Vector3.Dot(delta,_forward)>=0) return;
                if(_p.count>1)
                {
                    float impact=_motion.cues[_step].Impact;
                    if(_hurt || _age<impact || _age>impact+_p.required || Vector3.Dot(delta,_side)*(_step==0?1:-1)<.2f) return;
                }
            }
            if(rule==CounterRule.Interrupt && _p.required>1f && _age<_step*_p.required) return;
            if(rule is CounterRule.Interrupt or CounterRule.FlankStrike or CounterRule.Breath)
            {
                _lastCast=hit.CastFrame;
                _success=++_step>=_p.count;
            }
        }

        bool OnPath(Vector3 pos)
        {
            Vector3 d = pos - _origin;
            return Mathf.Abs(Vector3.Dot(d,_side))<_p.radius && Vector3.Dot(d,_forward)>0 && Vector3.Dot(d,_forward)<=Distance(_origin,_start);
        }

        public bool Tick(float delta)
        {
            if (_stopped || !_actor.IsAlive()) return true;
            if (delta<=0) return false;
            var player = ActorSvc.Objects.Player;
            if (!player || !player.IsAlive() || !player.ActorController || !player.ActorController.Motor) return true;
            if (_actor.BreakGauge && _actor.BreakGauge.IsExposed && _actor.BreakGauge.ExposureSequence != _exposure)
            {
                StunTime = _actor.BreakGauge.ExposureSeconds;
                return true;
            }
            _age += delta;
            _elapsed += delta;
            _target = player.transform.position;
            bool grounded = player.ActorController.Motor.GroundingStatus.IsStableOnGround;
            _view.Frame(_elapsed);
            if(_actor.Combat.Swords>0 && !(_stage==Stage.Cast && _p.duel==DuelMove.Volley)) _view.Rack(_actor.transform,_actor.Combat.Swords);
            if(_stage==Stage.Land) Land(delta);
            else if(_stage is Stage.Cast or Stage.Charge or Stage.Aftershock && _p.rule is CounterRule.Lure or CounterRule.Trap)
                Pursue(player,delta);
            else switch (_stage)
            {
                case Stage.Cast:
                    if (_p.rule == CounterRule.Weight) Weigh(player, grounded, delta);
                    else if (_p.rule == CounterRule.Pillar) CastStone(player);
                    else Cast(player, grounded, delta);
                    break;
                case Stage.Return:
                    float k = Mathf.Min(1,_age/_p.returnTime);
                    Vector3 point=Vector3.Lerp(CounterPoint,_origin,k)+Vector3.up*(_p.launchHeight+_p.arcRise*k-_p.arcFall*k*k);
                    ShowRock(point,Mathf.Lerp(_motion.effects.counterSize,_motion.effects.finalSize,k));
                    _view.Comet(point,_origin-_mark+Vector3.up*(_p.arcRise-2*_p.arcFall*k),Mathf.Min(1,k*6));
                    if (k+.00001f>=1)
                    {
                        _view.Flash(_origin+Vector3.up*1.6f,true);
                        _actor.Animator.PlayMotion(MotionTags.Hit_F,.06f);
                        Enter(Stage.Flinch);
                    }
                    break;
                case Stage.Flinch:
                    if (_age>=_p.flinch) Open(_p.opening);
                    break;
                case Stage.Drop:
                    var cue = _motion.cues[0];
                    var field = _p.fields[0];
                    float u = Mathf.Clamp01(_age/cue.warn);
                    var falling=Vector3.Lerp(CounterPoint,_mark,u*u)+Vector3.up*(_p.launchHeight*(1-u*u));
                    ShowRock(falling,Mathf.Lerp(_motion.effects.counterSize,_motion.effects.finalSize,u*u));
                    _view.Comet(falling,Vector3.down,u*u);
                    _view.Field(field,_mark,_forward,u);
                    if (u>=1)
                    {
                        Strike(player,field,_mark,_forward);
                        _view.Flash(_mark);
                        Open(_p.recovery);
                    }
                    break;
                case Stage.Aim: AimCharge(); break;
                case Stage.Charge: Rush(player,delta); break;
                case Stage.Opening:
                    _pose?.Tick(_age);
                    if (_age+.00001f>=_duration) Enter(Stage.Finished);
                    break;
            }
            if(!_stopped && _stage==Stage.Cast &&
                (_p.rule is CounterRule.Weight or CounterRule.Collect or CounterRule.Relay or CounterRule.Shift ||
                 _p.rule==CounterRule.Pollen && !_holder ||
                 _p.rule==CounterRule.Return && _age>=_p.limit-_p.required && _departed && player==_initiator ||
                 _p.rule==CounterRule.Absorb && !_hasToken && _age<_p.returnTime))
                _view.Guide(_target,_mark,_p.radius);
            _previous = _target;
            if (!_stopped)
            {
                if(_stage==Stage.Opening && _age==0) _view.Frame(_elapsed);
                _view.Finish();
            }
            return _stage==Stage.Finished || _interceptHits!=null && _age>=_p.commit+_p.recovery;
        }

        void Weigh(PlayerActor player, bool grounded, float dt)
        {
            float progress=Toss(CounterPoint+Vector3.up*_p.launchHeight);
            var combat=player.GetCombat();
            if(progress>=1 && _armedFrame<0)_armedFrame=Time.frameCount;
            // 도착 전에 시작한 공격이나 지나가던 동료의 공격으로는 되받지 못한다.
            bool struck=_armedFrame>=0 && combat && combat.CurrentAttackData!=null &&
                combat.CurrentAttackData.castFrame>=_armedFrame && combat.IsPossibleCollide &&
                player.ActorController.CurrentState?.StateId==ActorStateId.Attack;
            var outcome=_plate.Step(_p,dt,player==ActorSvc.Objects.Player,grounded,_target-_mark,struck);
            float charge=_plate.Held/_p.required;
            _view.Beacon(_mark,_p.radius,charge);
            if(progress>=1)
            {
                var point=CounterPoint+Vector3.up*_p.launchHeight;
                _view.Focus(point,charge);
                if(outcome==PressurePlate.Outcome.Returned)
                {
                    _view.Flash(point,true);
                    Enter(Stage.Return);
                }
            }
            if(outcome==PressurePlate.Outcome.Dropped) Enter(Stage.Drop);
        }

        void ShowRock(Vector3 p,float size) => _view.Stone(p,Vector3.one*size,
            Quaternion.Euler(19+_elapsed*74,16+_elapsed*128,12));

        float Toss(Vector3 end)
        {
            var fx=_motion.effects;
            if(_age<_motion.release)
            {
                _anchor=Palm;
                _view.Focus(_anchor,_age/_motion.release);
                ShowRock(_anchor,fx.launchSize*Mathf.SmoothStep(0,1,2*_age/_motion.release));
                return 0;
            }
            if(!_areas[0].locked)
            {
                _anchor=Palm;
                _areas[0].locked=true;
            }
            float u=Mathf.Clamp01((_age-_motion.release)/_motion.flight);
            float lift=(_p.rule==CounterRule.Weight?2:3)*fx.lift;
            var point=Vector3.Lerp(_anchor,end,u)+Vector3.up*(lift*u*(1-u));
            var size=_p.rule==CounterRule.Weight?fx.counterSize:fx.finalSize;
            ShowRock(point,Mathf.SmoothStep(fx.launchSize,size,u));
            if(u<1)_view.Comet(point,end-_anchor+Vector3.up*(lift-2*lift*u),Mathf.Min(1,6*u));
            return u;
        }

        void CastStone(PlayerActor player)
        {
            if(!_areas[0].locked)_mark=Ground(Clamp(_target));
            float u=Toss(_mark);
            if(_age<_motion.release)return;
            _view.Field(_p.fields[0],_mark,_forward,u);
            if (u<1) return;
            Strike(player,_p.fields[0],_mark,_forward);
            _view.Flash(_mark);
            Enter(Stage.Aim);
        }

        void Pillar()
        {
            for(int i=0;i<5;i++)
            {
                var q = Quaternion.Euler(3,i*137,i*2);
                float height = i==0 ? 1.65f : 1.05f+i*.09f;
                _view.Stone(_mark+Vector3.up*height+q*Vector3.forward*.42f,
                    new Vector3(.69f,height,.72f),q);
            }
        }

        void AimCharge()
        {
            _view.Perimeter(_arena,_p.arenaRadius,_forward);
            Pillar();
            var cue = _motion.cues[1];
            if (_age < cue.start)
            {
                _forward=Aim(_target-_actor.transform.position,_forward);
                _view.Beacon(_mark,_p.radius,_age/cue.start);
            }
            else
            {
                _view.Field(_p.fields[1],_actor.transform.position,_forward,Mathf.Clamp01((_age-cue.start)/cue.warn),true);
                if (_age >= cue.Impact)
                {
                    Enter(Stage.Charge);
                    _actor.Animator.PlayMotion(MotionTags.Run,.1f);
                }
            }
        }

        void Rush(PlayerActor player, float dt)
        {
            var p = _actor.transform.position;
            _speed = Mathf.Lerp(_speed,_p.speed,1-Mathf.Exp(-_p.acceleration*dt));
            // KCC가 실제로 이동한 거리만 소비한다. 다른 액터에게 막히면 제한 시간에 끝낸다.
            _distance = Distance(p,_origin);
            bool pillar=Distance(p,_mark)<_p.radius;
            bool wall=Distance(p,_arena)>=_p.arenaRadius && Vector3.Dot(p-_arena,_forward)>0;
            if (pillar || wall)
            {
                _view.Flash(pillar ? _mark : p+_forward);
                StunTime=pillar ? _p.opening : _p.wallStun;
                Enter(Stage.Finished);
                return;
            }
            _view.Perimeter(_arena,_p.arenaRadius,_forward);
            Pillar();
            if (!_chargeHit && Distance(p,_target)<_p.fields[1].radius && _target.y-p.y<_p.fields[1].height)
            {
                _chargeHit=true;
                Damage(player,1,p);
            }
            if (_distance>=_p.reach || _age>=2*_p.reach/_p.speed) Open(_p.recovery);
        }

        void Enter(Stage stage) { _stage=stage; _age=0; _drive=Vector3.zero; }

        void Open(float duration)
        {
            if (_stopped) return;
            _duration = duration;
            if (duration<=0) { Enter(Stage.Finished); return; }
            Enter(Stage.Opening);
            if (!_p.IsDuel || _vulnerable)
                _pose = new OpeningPose(_actor,_motion.fatigue,duration);
            else if (_p.duel is DuelMove.Volley or DuelMove.Charge or DuelMove.Intercept)
                _actor.Animator.PlayMotion(MotionTags.Idle,Mathf.Min(duration,.24f));
        }

        void Damage(PlayerActor player,int phase,Vector3 pos)
        {
            if (_stopped || !_actor.IsAlive() || !player.CanTakeDamage()) return;
            var data=_interceptHits!=null?_interceptHits[phase]:_actor.Combat.CreateProjectileAttackData(phase);
            if (data==null) return;
            data.isProjectile=false;
            data.hitPoint=_target+Vector3.up;
            data.attackDirection=Aim(_target-pos,_forward);
            float hp=player.CurrentHealth;
            player.ReceiveHit(HitRequest.FromAttackData(data));
            if(_stopped || player.CurrentHealth>=hp) return;
            if(_p.rule==CounterRule.Breath)
                player.InflictContactAilment(_actor,_p.jet.element);
            if(_p.capacity>0 && _p.rule is not (CounterRule.Volley or CounterRule.Recall or CounterRule.Intercept))
                _actor.Combat.ChargeSwords(1,_p.capacity);
            Hits++;
            _hurt=true;
        }

        void Strike(PlayerActor player, StrikeField f, Vector3 at, Vector3 direction)
        {
            if (f.Contains(_target-at,direction)) Damage(player,f.phase,at);
        }

        public void Stop()
        {
            if(!_stopped && _stage==Stage.Finished) _actor.Combat.ResolveTrial(_p,_hurt,_success);
            _stopped=true;
            _view.Clear();
        }


        internal bool CanContinueIntercept => !_stopped && _interceptHits!=null && _areas[0].locked &&
            _age<_p.limit && _actor.IsAlive();

        internal void DetachIntercept(BossFieldView field)
        {
            _view.Clear();
            _view=field;
            _view.Begin(_motion,false);
            _lastFieldTime=_actor.ActorTime;
            _drive=Vector3.zero;
        }

        internal bool TickIntercept()
        {
            var player=ActorSvc.Objects.Player;
            if(_stopped || !_actor.IsAlive() || !player || !player.IsAlive()) return false;
            float now=_actor.ActorTime;
            _age+=Mathf.Max(0,now-_lastFieldTime);
            _lastFieldTime=now;
            _target=player.transform.position;
            _view.Frame(_age);
            Intercept(player);
            if(!_stopped) _view.Finish();
            return !_stopped && _age<_p.limit+_p.recovery;
        }

        // 이동 중인 핵에 추적선을 걸고, 발사 시점에 고정한다. 이전 폭발과 다음 조준은 동시에 존재할 수 있다.
        void Intercept(PlayerActor player)
        {
            for(int i=0;i<_p.count && !_stopped;i++)
            {
                ref var ray=ref _areas[i];
                ref var blast=ref _areas[_p.count+i];
                var shot=_motion.cues[i];
                float begin=shot.start-_p.required;
                if(_age<begin || blast.hit) continue;
                if(!ray.locked)
                {
                    var origin=_interceptHits!=null?_actor.transform.position:_origin;
                    var facing=Aim(_target-origin,_forward);
                    var side=Vector3.Cross(Vector3.up,facing)*(i%2==0?1:-1);
                    ray.start=Clamp(_target-facing*_p.coreStart.y+side*_p.coreStart.x);
                    ray.end=Clamp(_target-facing*_p.coreEnd.y+side*_p.coreEnd.x);
                    ray.at=Ground(_target-facing*Mathf.Clamp(Distance(origin,_target),5.8f,13f));
                    ray.shape=_p.fields[i];
                    ray.shape.length=Distance(ray.at,_target)+_p.offset;
                    ray.locked=true;
                }
                float progress=Mathf.Clamp01((_age-begin)/_p.required);
                if(_age<shot.start || ray.direction.sqrMagnitude<.1f)
                {
                    ray.direction=Aim(_target-ray.at,_forward);
                    ray.core=Ground(Vector3.Lerp(ray.start,ray.end,progress));
                    var probe=ray.shape;
                    probe.radius+=_p.radius;
                    ray.aligned=probe.Contains(ray.core-ray.at,ray.direction);
                }
                if(!ray.hit)
                {
                    if(_age<shot.Impact)
                    {
                        bool tracking=_age<shot.start;
                        _view.InterceptSight(ray.at,ray.direction,ray.shape,ray.core,ray.aligned,
                            tracking,tracking?progress:Mathf.Clamp01((_age-shot.start)/shot.warn));
                        continue;
                    }
                    ray.hit=true;
                    _view.InterceptImpact(ray.core,ray.direction,ray.aligned);
                    if(ray.shape.Contains(_target-ray.at,ray.direction)) Damage(player,ray.shape.phase,ray.at);
                    if(_stopped) return;
                    if(ray.aligned) {blast.hit=true;continue;}
                }
                var bomb=_motion.cues[_p.count+i];
                var shape=_p.fields[_p.count+i];
                if(_age<bomb.Impact)
                    _view.InterceptCharge(ray.core,shape.radius,Mathf.Clamp01((_age-bomb.start)/bomb.warn));
                else
                {
                    blast.hit=true;
                    _view.InterceptImpact(ray.core,ray.direction,false,shape.radius);
                    if(shape.Contains(_target-ray.core,ray.direction)) Damage(player,shape.phase,ray.core);
                }
            }
        }

        void Cast(PlayerActor player, bool grounded, float dt)
        {
            var rule = _p.rule;
            bool expired = _age+.00001f >= _p.limit;
            if (_p.IsDuel && Duel(player,dt,expired)) return;
            int holes = 0;
            float progress = Mathf.Clamp01(_age/_p.limit);
            if (_p.pullSpeed!=0 && !expired)
                player.ActorController.AddVelocity(Aim(_origin-_target,_forward)*(_p.pullSpeed*dt));
            switch (rule)
            {
                case CounterRule.Muster:
                    ChargeRack(dt);
                    return;
                case CounterRule.Volley:
                    if(_ammo==0 || _age>=_motion.cues[Mathf.Min(_ammo,_areas.Length)-1].Impact+.06f)
                    { Open(_p.recovery); return; }
                    break;
                case CounterRule.Absorb:
                    Absorb(player);
                    if(_stage!=Stage.Cast) return;
                    break;
                case CounterRule.Thunder:
                    Thunder(player);
                    if(_age>=_motion.cues[3].start && _actor.GetHealthPercent()>_p.late)
                    { Open(_p.recovery);return; }
                    break;
                case CounterRule.Shift:
                    int wave=_age<_motion.cues[0].Impact?0:_age<_motion.cues[4].Impact?1:-1;
                    _mark=Ground(_start+_side*(wave*_p.offset*(Vector3.Dot(_arena-_start,_side)<0?-1:1)));
                    _view.Beacon(_mark,_p.offset*.38f,progress);
                    break;
                case CounterRule.Bounce:
                    _view.Perimeter(_arena,_p.arenaRadius,_forward);
                    break;
                case CounterRule.Relay:
                    if(_age<_motion.cues[0].start)
                    {
                        var pin=_p.fields[_step];
                        _mark=Ground(Clamp(_start+_side*pin.side+_forward*pin.forward));
                        _view.Beacon(_mark,_p.radius,progress);
                        _view.Beam(_mark,_mark+Vector3.up*2,.076f,_motion.accent);
                        if(grounded && Distance(_target,_mark)<_p.radius) _success=++_step==_p.count;
                    }
                    break;
                case CounterRule.Coal:
                    if(_areas[0].hit)
                    {
                        var lane=_p.fields[0];
                        _view.Beam(_origin+Vector3.up*.06f,_origin+_forward*lane.length+Vector3.up*.06f,
                            _p.radius,new Color(.15f,1,.65f,.26f));
                        _success=expired && !_hurt && grounded && lane.Contains(_target-_origin,_forward);
                    }
                    break;
                case CounterRule.Fuse:
                    TrackFuse();
                    break;
                case CounterRule.Mirror:
                    if(!_areas[0].locked && !_areas[1].locked)
                    {
                        _mark=Ground(_target-2*Vector3.Dot(_target-_start,_side)*_side);
                        _split=Distance(_target,_mark)>=_p.offset;
                        _view.Beam(_target+Vector3.up,_mark+Vector3.up,.04f,_motion.accent);
                        _view.Focus(_mark+Vector3.up,_split?1:0);
                    }
                    break;
                case CounterRule.Pollen:
                    if(!_holder)
                    {
                        _view.Beacon(_mark,_p.radius,progress);
                        if(grounded && Distance(_target,_mark)<_p.radius)
                        { _holder=player; _tokenFrame=Time.frameCount; }
                    }
                    else _view.Focus(_holder.transform.position+Vector3.up,progress);
                    break;
                case CounterRule.Snap:
                    _view.Beam(_origin+Vector3.up,_target+Vector3.up,.055f,_motion.accent);
                    _success = Distance(_target,_origin)>Mathf.Min(_p.reach,Distance(_start,_origin)+_p.offset);
                    break;
                case CounterRule.Still:
                    if (_age<_p.offset) { _anchor=_target; break; }
                    if (Distance(_anchor,_target)>_p.radius || !grounded || player.ActorController.CurrentState?.StateId==ActorStateId.Attack)
                    { _anchor=_target; _held=0; }
                    else _held+=dt;
                    _view.Beacon(_anchor,1.4f,_held/_p.required);
                    _success=_held>=_p.required;
                    break;
                case CounterRule.Passage:
                    _view.Beam(_origin+Vector3.up*.07f,_start+Vector3.up*.07f,_p.radius,new Color(.1f,1,.55f,.32f));
                    _view.Focus(_origin+Vector3.up*2, _damage/_p.required);
                    break;
                case CounterRule.FlankStrike:
                case CounterRule.Interrupt:
                    Vector3 weak = _origin + Vector3.up*1.6f;
                    if (rule==CounterRule.FlankStrike)
                        weak+=_p.count==1 ? -_forward : _forward+_side*(_step==0 ? 1.1f : -1.1f);
                    if(rule!=CounterRule.FlankStrike || _p.count==1 || _step<_motion.cues.Length &&
                        _age>=_motion.cues[_step].Impact && _age<_motion.cues[_step].Impact+_p.required)
                        _view.Focus(weak,progress);
                    break;
                case CounterRule.Shelter:
                    holes = _p.count;
                    for (int i=0;i<holes;i++)
                    {
                        _refuges[i]=Ground(Clamp(_mark+_side*(i*_p.offset)-_forward*(i%2)*_p.offset));
                        _view.Beacon(_refuges[i],_p.radius,progress,i);
                        if(holes>1 && i==holes-1) _view.Gold(_refuges[i],_p.radius);
                        if (expired && grounded && Distance(_target,_refuges[i])<_p.radius)
                        {
                            if(holes>1)
                            {
                                _landing=_refuges[i]-_forward*_p.radius;
                                _landTime=i==holes-1?_p.opening:_p.recovery;
                                Enter(Stage.Land);
                                return;
                            }
                            _success=true;
                        }
                    }
                    if (holes==1) _view.Stone(_mark-_forward*_p.radius+Vector3.up*1.1f,
                        new Vector3(1.2f,1.45f,.8f),Quaternion.LookRotation(_forward));
                    break;
                case CounterRule.Return:
                    if (player==_initiator && Distance(_target,_mark)>_p.radius) _departed=true;
                    if (_age>=_p.limit-_p.required)
                    {
                        _view.Beacon(_mark,_p.radius,1);
                        _success=_departed && player==_initiator && grounded && Distance(_target,_mark)<_p.radius;
                    }
                    break;
                case CounterRule.Collect:
                    if (_p.count==1)
                    {
                        _mark=Ground(Clamp(_start-_forward*(_p.reach*progress)+_side*(_p.offset*Mathf.Sin(progress*Mathf.PI))));
                        if (grounded && Distance(_target,_mark)<_p.radius) _held+=dt;
                        _success=_held>=_p.required;
                    }
                    else
                    {
                        _mark=Ground(Clamp(_start+_side*(_step==0 ? _p.offset : -_p.offset)));
                        if (grounded && Distance(_target,_mark)<_p.radius) _step++;
                        _success=_step>=_p.count;
                    }
                    _view.Beacon(_mark,_p.radius,progress);
                    break;
                case CounterRule.Cross:
                    float side=Vector3.Dot(_target-_start,_side);
                    if (!_departed && Mathf.Abs(side)>=_p.offset) { _departed=true; _anchor=_target; }
                    _success=_departed && side*Vector3.Dot(_anchor-_start,_side)<=0;
                    _view.Beam(_target+Vector3.up,_start*2-_target+Vector3.up,.04f,_motion.accent);
                    break;
                case CounterRule.Dodge:
                    if (!_departed)
                    {
                        _mark=Ground(_target);
                        _departed=_age<=_motion.cues[0].start && player==_initiator &&
                            player.ActorController.CurrentState?.StateId==ActorStateId.Dodge;
                    }
                    _view.Focus(_departed ? _mark : _target+Vector3.up,progress);
                    break;
                case CounterRule.Vacate:
                    _success=expired && Distance(_target,_start)>=_p.radius;
                    break;
                case CounterRule.Jump:
                    _success=expired && !grounded && _target.y-_start.y>_p.height;
                    break;
                case CounterRule.Breath:
                    if(_success) break;
                    Inhale(player,dt);
                    return;
                case CounterRule.Intercept:
                    _forward=Vector3.RotateTowards(_forward,Aim(_target-_actor.transform.position,_forward),dt*_p.speed,0);
                    _drive=Vector3.Cross(Vector3.up,_forward)*_p.reach;
                    if(Distance(_actor.transform.position+_drive,_arena)>_p.arenaRadius) _drive=-_drive;
                    Intercept(player);
                    if(expired && !_stopped) Open(_p.recovery);
                    return;
            }
            if (_success)
            {
                _view.Flash(_origin,true);
                if (_p.realStun) { StunTime=_p.opening; Enter(Stage.Finished); }
                else Open(_p.opening);
                return;
            }
            for (int i=0;i<_areas.Length && !_stopped;i++)
            {
                var cue = _motion.cues[i];
                ref Area area = ref _areas[i];
                if (_age<cue.start || area.hit) continue;
                if(rule==CounterRule.Dodge && (i==1)!=_departed ||
                   rule==CounterRule.Mirror && (i!=0)!=_split ||
                   rule==CounterRule.Relay && i<_step ||
                   rule==CounterRule.Volley && i>=_ammo) continue;
                var field=_p.fields[i];
                if (!area.locked)
                {
                    area.locked=true;
                    area.shape=field;
                    area.at = field.anchor switch
                    {
                        FieldAnchor.Target => Ground(_target),
                        FieldAnchor.Plate => _mark,
                        FieldAnchor.Trail => _start,
                        FieldAnchor.Mirror => _start*2-_target,
                        _ => _origin
                    };
                    area.direction=Quaternion.AngleAxis(field.yaw,Vector3.up)*_forward;
                    area.at+=_side*field.side+_forward*field.forward;
                    TransformArea(i,ref area);
                    if (_p.IsDuel) PlaceSwordField(i,ref area);
                    if (rule==CounterRule.Snap)
                        area.shape.radius=Mathf.Min(_p.reach,Distance(_start,_origin)+_p.offset);
                }
                if (rule==CounterRule.Volley || rule==CounterRule.Recall)
                {
                    float k=Mathf.Clamp01((_age-cue.start)/cue.warn);
                    if(rule==CounterRule.Volley && k<.65f) area.direction=Aim(_target-area.at,_forward);
                    if(!area.aligned && (rule==CounterRule.Recall || k>=.65f))
                    {
                        area.aligned=true;
                        _actor.Combat.ChargeSwords(-1,_p.capacity);
                    }
                    Vector3 tip=area.at+area.direction*field.length;
                    Vector3 above=area.at+Vector3.up*3.4f;
                    if(rule==CounterRule.Recall)
                    {
                        above=area.at+Vector3.up*4.7f;
                        tip=area.at;
                        if(i==_areas.Length-1) _mark=tip;
                    }
                    _view.Blade(above,tip,k);
                }
                if(rule==CounterRule.Fuse && i>0)
                {
                    Vector3 next=_areas[i-1].at;
                    _view.Beam(area.at+Vector3.up*.09f,next+Vector3.up*.09f,_p.radius,_motion.accent*.8f);
                }
                if (_age+.00001f<cue.Impact)
                {
                    if (_p.duel is DuelMove.Drop or DuelMove.Crown)
                        _view.Blade(area.at+Vector3.up*_p.launchHeight,area.at,(_age-cue.start)/cue.warn);
                    _view.Field(area.shape,area.at,area.direction,(_age-cue.start)/cue.warn);
                    continue;
                }
                area.hit=true;
                bool safe=false;
                for(int j=0;j<holes;j++) safe |= grounded && Distance(_target,_refuges[j])<_p.radius;
                bool contact=area.shape.Contains(_target-area.at,area.direction);
                if(rule==CounterRule.Fuse && i>0 && _target.y-area.at.y<field.height)
                    contact|=BossPatternSO.Swept(area.at,_areas[i-1].at,_target,_p.radius);
                if(rule==CounterRule.Recall && i==_areas.Length-1 && (!contact || !player.CanTakeDamage()))
                    _actor.Combat.LeaveBlade(_motion,_p,area.at,Distance(_target,area.at)>_p.radius);
                if(!safe && !Mathf.Approximately (_lastWave,cue.Impact) && contact)
                {
                    _lastWave=cue.Impact;
                    Damage(player,area.shape.phase,area.at);
                }
                if(!_stopped) _view.Flash(area.at+(field.shape==FieldShape.Line && !_p.IsDuel ? area.direction*area.shape.length*.48f : Vector3.zero));
            }
            if (!expired || _stopped) return;
            if (_p.heal>0) _actor.ApplyHealingEffect(_actor.MaxHealth*_p.heal*(_hasToken?.5f:1));
            if(rule==CounterRule.Dodge) {Open(!_departed?_p.recovery:Distance(_mark,_origin)<_p.radius?_p.opening:_p.returnTime);return;}
            if(rule==CounterRule.Mirror) {Open(_split?_p.opening:_p.recovery);return;}
            if(rule==CounterRule.Volley) { Open(_p.recovery); return; }
            _vulnerable=_p.IsDuel && _p.major && !_hurt && rule==CounterRule.Avoid;
            Open(!_hurt && rule is CounterRule.Avoid or CounterRule.Fuse or CounterRule.Shift or CounterRule.Bounce ? _p.opening : _p.recovery);
        }
    }
}
