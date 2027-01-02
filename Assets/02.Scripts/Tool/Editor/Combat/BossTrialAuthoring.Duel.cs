using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UPlayGround.Combat;
using UPlayGround.Data.Combat;
using UPlayGround.Data.Actor.Animation;
using UPlayGround.Animation;
using Motion = UPlayGround.Animation.Motion;

namespace UPlayGround.Tool.Editor.Combat
{
    /// <summary>검술 접촉 구간과 지휘 포즈를 실제 검 소켓에 맞춰 전용 모션으로 굽는다.</summary>
    public static partial class BossTrialAuthoring
    {
        static void AuthorDuel(BossPatternMotion m,BossPatternSO p,ActorAnimationMotionSet map,string folder,
            string key,string title,AnimationClip source,GameObject prefab)
        {
            m.swordSeals=true;
            if(p.duel is DuelMove.Intercept or DuelMove.Volley) ConfigureCastWalk(map);
            m.fieldMaterial=Load<Material>(Looks+"EclipseIntercept.mat");
            m.stoneImpact=p.duel is DuelMove.Judgment or DuelMove.Landing;
            m.forwardTravel=new AnimationCurve();
            m.flight=p.duel==DuelMove.Volley?.48f:p.duel==DuelMove.Thrust?.32f:0f;
            var part=new Motion{id="attack",motionName=title,motionClip=source,playbackSpeed=1};
            var cues=m.cues;
            float t=cues[0].Impact;
            // 전용 공격도 구매 원본의 프레임 번호를 유지한다. 재저작 시 발 디딤을 보존한다.
            void Cut(string id,int start,int hit,int end,float contact,string attack=null)
            {
                var path="Assets/ExternalAssets/AnimationOnly/BossyEnemy/InPlace/Attacks/Boss_Attack_"+id+"_InP.fbx";
                part.motionClip=attack!=null
                    ? Load<AnimationClip>("Assets/10.Datas/Actor/Boss/DarkKnight/DarkKnight_Attack_"+attack+".anim")
                    : AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                        .First(c=>c.isHumanMotion && !c.name.StartsWith("__preview__",StringComparison.Ordinal));
                part.clipStartTime=start/30f;
                part.clipEndTime=end/30f;
                part.playbackSpeed=(hit-start)/(30*contact);
            }
            void Travel(params float[] xs)
            {
                for(int i=0;i<xs.Length;i+=2)
                    m.forwardTravel.AddKey(xs[i],xs[i+1]);
                for(int i=0;i<m.forwardTravel.length;i++)m.forwardTravel.SmoothTangents(i,0);
            }
            switch(p.duel)
            {
                case DuelMove.Sweep:
                    Cut("Swing",28,68,107,t,"Advance");
                    Travel(0,0,t*.6f,.12f,t,.52f,t+.15f,.99f);
                    break;
                case DuelMove.Lift:
                    Cut("Uppercut",53,93,133,t,"Uppercut");
                    break;
                case DuelMove.Palm:
                    Cut("HandAndSwordSwing",43,75,81,t);
                    Travel(0,0,t*.67f,0,t,.27f);
                    break;
                case DuelMove.Combo:
                    Cut("HandAndSwordSwing",14,54,145,t);
                    Travel(0,0,t,.28f,cues[1].Impact,.6f,cues[2].Impact,1.45f,p.limit,1.57f);
                    break;
                case DuelMove.Chase:
                    Cut("Running_Simple",0,54,86,t,"Chase");
                    Travel(0,0,t*.46f,2.12f,t*.81f,3.36f,t,3.75f,t+.13f,4);
                    break;
                case DuelMove.Landing:
                    Cut("Running_WithAOEBlow",0,58,100,t);
                    Travel(0,0,t*.43f,2.07f,t*.75f,3.39f,t,3.9f,t+.16f,4.1f);
                    break;
                case DuelMove.Judgment:
                case DuelMove.Split:
                    Cut("SwingAndSlam",82,122,163,t,"Slam");
                    break;
                case DuelMove.Eclipse:
                    Cut("SwingAndSlam",77,122,176,cues[1].Impact,"Slam");
                    break;
                default:
                    var idle=map.GetMotionSetAsset(MotionTags.Idle).motionSet.motions[0].motionClip;
                    part.motionClip=Gesture(m,p,folder,idle,prefab);
                    if(p.duel==DuelMove.Charge)
                    {
                        var step=map.GetMotionSetAsset(MotionTags.Walk_B).motionSet.motions[0].motionClip;
                        Travel(0,0,.08f,0,t*.5f,-.35f,t-.08f,-.70f,t,-.70f);
                        BakeRetreat(part.motionClip,step,t,m.forwardTravel);
                    }
                    break;
            }
            m.motionSet=MotionSet.CreateAuthored(key);
            m.motionSet.motions=new List<Motion>{part};
            AddBladeWakes(m, p.duel);
        }

        // 원본의 검 궤적 구간을 잘라낸 클립의 실제 재생 시간으로 변환한다.
        static void AddBladeWakes(BossPatternMotion motion, DuelMove move)
        {
            var part = motion.motionSet.motions[0];
            void Swing(float first, float last)
            {
                motion.motionSet.globalEvents.Add(new UPlayGround.Data.Event.BladeWakeEvent
                {
                    profile = Load<UPlayGround.Particle.BladeWakeProfile>(
                        "Assets/10.Datas/Actor/Boss/DarkKnight/BladeWake.asset"),
                    startTime = (first / 30f - part.clipStartTime) / part.playbackSpeed,
                    endTime = (last / 30f - part.clipStartTime) / part.playbackSpeed
                });
            }
            switch (move)
            {
                case DuelMove.Sweep: Swing(62, 77); break;
                case DuelMove.Lift: Swing(87, 102); break;
                case DuelMove.Combo:
                    // 첫 타는 왼손 장타다.
                    Swing(73, 87);
                    Swing(111, 126);
                    break;
                case DuelMove.Chase: Swing(48, 63); break;
                case DuelMove.Landing: Swing(52, 67); break;
                case DuelMove.Judgment:
                case DuelMove.Split:
                case DuelMove.Eclipse: Swing(114, 129); break;
            }
        }

        static void BakeRetreat(AnimationClip clip,AnimationClip walk,float duration,AnimationCurve travel)
        {
            var paths=new List<EditorCurveBinding>();
            var curves=new List<AnimationCurve>();
            // 발 목표의 좌표계에 남아 있는 골반 기울기를 보상하고 지지발에서 이동량을 상쇄한다.
            // 왼발이 먼저 뒤로 가고, 왼발을 디딘 동안 오른발이 같은 거리만큼 따라온다.
            var heightKey=EditorCurveBinding.FloatCurve("",typeof(Animator),"RootT.y");
            var idleHeight=AnimationUtility.GetEditorCurve(clip,heightKey).Evaluate(0);
            float Sink(float k)=>.078f*Mathf.SmoothStep(0,1,Mathf.Min(k,1-k)*3.4f);
            float Root(string key)=>AnimationUtility.GetEditorCurve(clip,
                EditorCurveBinding.FloatCurve("",typeof(Animator),key)).Evaluate(0);
            var body=new Quaternion(Root("RootQ.x"),Root("RootQ.y"),Root("RootQ.z"),Root("RootQ.w"));
            float slope=-(body*Vector3.forward).y;
            foreach(var binding in AnimationUtility.GetCurveBindings(clip))
            {
                string key=binding.propertyName;
                bool foot=key.StartsWith("LeftFootT.",StringComparison.Ordinal) ||
                    key.StartsWith("RightFootT.",StringComparison.Ordinal);
                if(!foot && !key.Contains(" Leg ") && !key.Contains(" Foot ") && !key.Contains(" Toes ") && key!="RootT.y")continue;
                var original=AnimationUtility.GetEditorCurve(clip,binding);
                var stride=AnimationUtility.GetEditorCurve(walk,binding);
                if(!foot && key!="RootT.y" && stride==null)continue;
                var keys=new List<Keyframe>();
                for(int i=0;i<=30;i++)
                {
                    float k=i/30f,t=duration*k;
                    float amount=Mathf.SmoothStep(0,1,Mathf.Min(k,1-k)*6);
                    float value=original.Evaluate(t);
                    if(foot)
                    {
                        bool left=key[0]=='L';
                        float phase=Mathf.Clamp01((k-(left?.045f:.52f))/.435f);
                        float lift=Mathf.Sin(Mathf.PI*phase);
                        float shift=travel.Evaluate(duration)*Mathf.SmoothStep(0,1,phase)-travel.Evaluate(t);
                        if(key.EndsWith(".z",StringComparison.Ordinal)) value+=shift;
                        if(key.EndsWith(".y",StringComparison.Ordinal)) value+=slope*shift+.106f*lift*lift;
                    }
                    else if(key=="RootT.y") value=idleHeight-Sink(k);
                    else value=Mathf.Lerp(value,stride.Evaluate(k*walk.length),amount);
                    keys.Add(new Keyframe(t,value));
                }
                var curve=new AnimationCurve(keys.ToArray());
                for(int j=0;j<curve.length;j++)curve.SmoothTangents(j,0);
                paths.Add(binding);
                curves.Add(curve);
            }
            AnimationUtility.SetEditorCurves(clip,paths.ToArray(),curves.ToArray());
        }

        static void ConfigureCastWalk(ActorAnimationMotionSet map)
        {
            // 측정된 하체 클립과 마스크만 공유한다. 기본 추격 보폭은 그대로 둔다.
            var source=Load<ActorAnimationMotionSet>("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/Humanoid_Player_BowAnimationSet.asset");
            map.actionWalk=source.actionWalk;
            map.actionWalk.referenceLegLength=source.referenceLegLength;
        }

        // 휴머노이드 근육 한계 안에서 실제 소켓의 방향과 팔꿈치·손목 위치를 함께 맞춘다.
        static Dictionary<string,float> SolveArm(GameObject prefab,AnimationClip idle,bool sword,bool grip,bool command,
            out string weaponPath,out Quaternion rest,out Quaternion point)
        {
            weaponPath=null;
            rest=point=Quaternion.identity;
            // 계측용 복제에는 본과 소켓만 둔다. 런타임 컴포넌트와 렌더러는 생성하지 않는다.
            var model=prefab.GetComponentInChildren<Animator>(true);
            var rig=new GameObject(model.name){hideFlags=HideFlags.HideAndDontSave};
            void CopyBones(Transform src,Transform dst)
            {
                foreach(Transform child in src)
                {
                    var bone=new GameObject(child.name){hideFlags=HideFlags.HideAndDontSave}.transform;
                    bone.SetParent(dst,false);
                    bone.SetLocalPositionAndRotation(child.localPosition,child.localRotation);
                    bone.localScale=child.localScale;
                    CopyBones(child,bone);
                }
            }
            try
            {
                CopyBones(model.transform,rig.transform);
                var animator=rig.AddComponent<Animator>();
                animator.avatar=model.avatar;
                animator.Rebind();
                idle.SampleAnimation(rig,.22f);
                using var body=new HumanPoseHandler(animator.avatar,animator.transform);
                var pose=new HumanPose();
                body.GetHumanPose(ref pose);
                var wrist=animator.GetBoneTransform(sword?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
                var elbow=animator.GetBoneTransform(sword?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm);
                var shoulder=animator.GetBoneTransform(sword?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm);
                var bones=rig.GetComponentsInChildren<Transform>(true);
                var tip=bones.First(x=>x.name=="Blade_Tip");
                var guard=bones.First(x=>x.name=="Blade_Base");
                var root=rig.transform;
                var side=sword?"Right ":"Left ";
                var names=HumanTrait.MuscleName;
                int[] indices=new[]{"Arm Down-Up","Arm Front-Back","Arm Twist In-Out","Forearm Stretch",
                    "Forearm Twist In-Out","Hand Down-Up","Hand In-Out"}.Select(n=>Array.IndexOf(names,side+n)).ToArray();
                if(indices.Any(i=>i<0))throw new InvalidOperationException("팔 근육 이름을 확인하세요.");
                float span=(Vector3.Distance(shoulder.position,elbow.position)+Vector3.Distance(elbow.position,wrist.position));
                var origin=shoulder.position;
                // SampleAnimation에는 휴머노이드 루트의 수평 회전이 포함된다.
                // 제자리 재생 때 추출되는 회전을 되돌려 실제 전방에 검끝을 놓는다.
                float Root(string key)=>AnimationUtility.GetEditorCurve(idle,
                    EditorCurveBinding.FloatCurve("",typeof(Animator),key)).Evaluate(.22f);
                var facing=Quaternion.AngleAxis(2*Mathf.Rad2Deg*Mathf.Atan2(Root("RootQ.y"),Root("RootQ.w")),Vector3.up);
                var axisRotation=sword||grip?root.rotation*facing:root.rotation;
                var goal=origin+axisRotation*(sword?new Vector3(-.06f,-.09f,.96f):new Vector3(-.24f,.19f,.67f))*span;
                var bend=origin+axisRotation*(sword?new Vector3(.11f,-.2f,.45f):new Vector3(-.34f,-.24f,.29f))*span;
                var middle=animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                var index=animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
                if(grip)
                {
                    goal=origin+axisRotation*new Vector3(-.41f,.22f,.52f)*span;
                    bend=origin+axisRotation*new Vector3(-.42f,-.28f,.23f)*span;
                }
                float Error()
                {
                    body.SetHumanPose(ref pose);
                    float cost=4*(wrist.position-goal).sqrMagnitude+(elbow.position-bend).sqrMagnitude*.66f;
                    if(grip && middle && index)
                    {
                        var up=(middle.position-wrist.position).normalized;
                        var inward=Vector3.ProjectOnPlane(index.position-middle.position,up).normalized;
                        cost+=.24f*(up-axisRotation*Vector3.up).sqrMagnitude
                            +.16f*(inward-axisRotation*Vector3.right).sqrMagnitude;
                    }
                    if(sword)
                    {
                        var aim=axisRotation*new Vector3(-.045f,-.055f,1).normalized;
                        cost+=(command?.09f:1.75f)*((tip.position-guard.position).normalized-aim).sqrMagnitude;
                    }
                    return cost;
                }
                float best=float.PositiveInfinity;
                var chosen=new float[indices.Length];
                // 여러 팔꿈치 자세에서 시작해 손목이 뒤집히는 해를 피한다.
                for(int seed=0;seed<4;seed++)
                {
                    float[] start={sword?-.09f:-.19f,-.63f,seed%2==0?-.52f:.38f,sword?.7f:-.12f,seed<2?-.44f:.44f,.06f,0};
                    for(int j=0;j<indices.Length;j++)pose.muscles[indices[j]]=start[j];
                    float score=Error();
                    for(float step=.36f;step>.002f;step*=.58f)
                    for(int pass=0;pass<6;pass++)
                    foreach(int i in indices)
                    {
                        float initial=pose.muscles[i],opt=initial;
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            pose.muscles[i]=Mathf.Clamp(initial+sign*step,-.98f,.98f);
                            float trial=Error();
                            if(trial<score){score=trial;opt=pose.muscles[i];}
                        }
                        pose.muscles[i]=opt;
                    }
                    if(score>=best)continue;
                    best=score;
                    for(int j=0;j<indices.Length;j++)chosen[j]=pose.muscles[indices[j]];
                }
                // 리타게팅에서 보정되는 손목 축은 실제 클립 평가 결과로 한 번 더 맞춘다.
                if(sword)
                {
                    var probe=UnityEngine.Object.Instantiate(idle);
                    try
                    {
                        var bindings=indices.Select(i=>EditorCurveBinding.FloatCurve("",typeof(Animator),names[i])).ToArray();
                        AnimationUtility.SetEditorCurves(probe,bindings,chosen.Select(x=>AnimationCurve.Constant(0,1,x)).ToArray());
                        float precision=1.5f;
                        float AimError()
                        {
                            probe.SampleAnimation(rig,.22f);
                            var axis=root.InverseTransformDirection(tip.position-guard.position).normalized;
                            var target=facing*new Vector3(-.045f,-.07f,1).normalized;
                            var reach=root.InverseTransformPoint(wrist.position);
                            if(command)
                            {
                                // 검날만 수평이고 팔은 아래로 처지는 해를 피한다.
                                var line=axisRotation*new Vector3(.11f,.04f,1).normalized;
                                var arm=shoulder.position+line*span;
                                return (axis-facing*Vector3.forward).sqrMagnitude*.25f
                                    +38*(wrist.position-arm).sqrMagnitude
                                    +15*Vector3.ProjectOnPlane(elbow.position-shoulder.position,line).sqrMagnitude;
                            }
                            return (axis-target).sqrMagnitude*precision
                                +3*(reach-facing*new Vector3(.14f,1.33f,.56f)).sqrMagnitude
                                +.1f*Mathf.Max(0,elbow.position.y-wrist.position.y);
                        }
                        for(float amount=.32f;amount>.002f;amount*=.55f)
                        {
                            precision=amount>.09f?1.5f:amount>.022f?5:25;
                            float score=AimError();
                            for(int pass=0;pass<3;pass++)
                            for(int j=indices.Length-1;j>=0;j--)
                            {
                                float start=chosen[j];
                                for(int sign=-1;sign<=1;sign+=2)
                                {
                                    float value=Mathf.Clamp(start+sign*amount,-1,1);
                                    AnimationUtility.SetEditorCurve(probe,bindings[j],AnimationCurve.Constant(0,1,value));
                                    float cost=AimError();
                                    if(cost<score){score=cost;chosen[j]=value;}
                                }
                                AnimationUtility.SetEditorCurve(probe,bindings[j],AnimationCurve.Constant(0,1,chosen[j]));
                            }
                        }
                        if(command)
                        {
                            probe.SampleAnimation(rig,.22f);
                            var weapon=guard.parent;
                            weaponPath=AnimationUtility.CalculateTransformPath(weapon,root);
                            rest=weapon.localRotation;
                            // 손잡이 중심을 유지하며 손목 가동 한계로 남는 각도만 지휘 클립에서 교정한다.
                            var aim=axisRotation*new Vector3(-.055f,-.065f,1).normalized;
                            point=Quaternion.Inverse(weapon.parent.rotation)*
                                Quaternion.FromToRotation(tip.position-guard.position,aim)*weapon.rotation;
                        }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(probe); }
                }
                return indices.Select((idx,j)=>(name:names[idx],v:chosen[j])).ToDictionary(k=>k.name,k=>k.v);
            }
            finally { UnityEngine.Object.DestroyImmediate(rig); }
        }

        static AnimationClip Gesture(BossPatternMotion motion,BossPatternSO p,string folder,AnimationClip idle,GameObject prefab)
        {
            bool sword=p.duel is DuelMove.Volley or DuelMove.Thrust;
            bool grip=p.duel==DuelMove.Intercept;
            string name=grip?"Clench_"+p.count:sword?(p.duel==DuelMove.Volley?"Command":"Pierce"):p.duel.ToString();
            var path=folder+"Duel_"+name+".anim";
            var clip=Produce(path,()=>new AnimationClip{frameRate=60});
            bool command=p.duel==DuelMove.Volley;
            var arm=SolveArm(prefab,idle,sword,grip,command,out var weaponPath,out var rest,out var point);
            var tracks=Read<Channels>("Tools/BossPort/Duel.json").channels.ToDictionary(x=>x.key,x=>x.values);
            var original=AnimationUtility.GetCurveBindings(idle).Where(b=>b.type==typeof(Animator))
                .ToDictionary(b=>b.propertyName,b=>AnimationUtility.GetEditorCurve(idle,b).Evaluate(.22f));
            foreach(var key in arm.Keys)original.TryAdd(key,0);
            foreach(string finger in new[]{"Thumb","Index","Middle","Ring","Little"})
            for(int i=1;i<=3;i++)original.TryAdd("LeftHand."+finger+"."+i+" Stretched",0);
            float duration=(grip?p.commit:p.limit)+p.recovery;
            int frames=Mathf.CeilToInt(duration*60);
            var bindings=new List<EditorCurveBinding>();
            var curves=new List<AnimationCurve>();
            foreach(var pair in original)
            {
                string key=pair.Key;
                var keys=new List<Keyframe>();
                bool finger=key.StartsWith("LeftHand.",StringComparison.Ordinal) && key.EndsWith("Stretched",StringComparison.Ordinal);
                bool elbow=key.EndsWith("Forearm Stretch",StringComparison.Ordinal);
                bool spread=grip && key.StartsWith("LeftHand.",StringComparison.Ordinal) && key.EndsWith(".Spread",StringComparison.Ordinal);
                bool moving=arm.ContainsKey(key) || finger || spread || key=="Chest Front-Back" || key=="Head Nod Down-Up";
                int shift=key.Contains("Thumb")?3:key.Contains("Index")?1:key.Contains("Little")?-2:0;
                for(int j=0;j<=frames;j+=moving?2:frames)
                {
                    float time=j/60f;
                    float Sample(string id,int lag=0)=>tracks[id][Mathf.Clamp(j-lag,0,84)];
                    float reach=sword?Sample("Point",elbow?1:0):Sample("Lift");
                    float curl=Sample("Curl",shift);
                    float settle=1-Mathf.SmoothStep(0,1,(time-p.limit)/p.recovery);
                    if(grip)
                    {
                        // 첫 핵을 여는 순간만 주먹을 쥔다. 나머지 핵은 시전자와 독립적으로 움직인다.
                        float k=time/p.commit;
                        float open=Mathf.SmoothStep(0,1,k/.4f);
                        float close=Mathf.SmoothStep(0,1,(k-.6f-shift*.016f)/.32f);
                        curl=Mathf.Lerp(.36f,close,open);
                        settle=1-Mathf.SmoothStep(0,1,(time-p.commit)/p.recovery);
                        reach=Mathf.SmoothStep(0,1,time/(p.commit*.68f))*(1-.055f*curl);
                    }
                    else if(command)
                    {
                        // 어깨부터 들어 올린 뒤 첫 조준 고정까지 팔꿈치를 편다.
                        float k=time/p.commit;
                        reach=Mathf.SmoothStep(0,1,(k-(elbow?.32f:0))/(elbow?.64f:.85f));
                    }
                    else if(!sword)
                    {
                        curl=0;
                        foreach(var cue in motion.cues)
                        {
                            float d=time-cue.Impact;
                            curl=Mathf.Max(curl,Mathf.Exp(-35*d*d));
                        }
                        reach+=.075f*curl;
                    }
                    float value=pair.Value;
                    if(arm.TryGetValue(key,out float target))
                    {
                        value=Mathf.LerpUnclamped(value,target,reach);
                        float draw=command?Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/p.commit)):Mathf.Max(0,Sample("Draw"));
                        if(sword && elbow)value-=.42f*draw;
                        if(sword && key=="Right Arm Down-Up")value+=.13f*draw;
                        if(!sword && elbow)value-=(grip?.09f:.14f)*curl;
                    }
                    else if(spread)value=Mathf.Lerp(.32f,0,curl);
                    else if(finger && !sword)
                    {
                        float closed=key.Contains("Thumb")?-.44f:key.Contains(".1 ")?-.72f:-.92f;
                        if(grip)closed=key.Contains("Thumb")?-.62f:key.Contains(".1 ")?-.84f:-.96f;
                        value=Mathf.Lerp(value,Mathf.Lerp(.65f,closed,curl),Mathf.Min(1,j/12f));
                    }
                    else if(key=="Chest Front-Back" && !command)
                        value+=.04f*Sample("Press")+.012f*Mathf.Sin(time*4.1f);
                    else if(key=="Head Nod Down-Up")value-=.055f*Sample("Press");
                    float sample=Mathf.Lerp(pair.Value,value,settle);
                    if(keys.Count>=2 && Mathf.Abs(keys[^2].value-sample)<.0002f && Mathf.Abs(keys[^1].value-sample)<.0002f)
                        keys.RemoveAt(keys.Count-1);
                    keys.Add(new Keyframe(time,sample));
                }
                if(keys[^1].time<duration)keys.Add(new Keyframe(duration,pair.Value));
                var curve=new AnimationCurve(keys.ToArray());
                for(int i=0;i<curve.length;i++)
                    AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
                for(int i=0;i<curve.length;i++)
                    AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
                bindings.Add(EditorCurveBinding.FloatCurve("",typeof(Animator),key));
                curves.Add(curve);
            }
            if(command)
            {
                for(int c=0;c<4;c++)
                {
                    bindings.Add(EditorCurveBinding.FloatCurve(weaponPath,typeof(Transform),"m_LocalRotation."+"xyzw"[c]));
                    curves.Add(new AnimationCurve(new Keyframe(0,rest[c]),new Keyframe(p.commit,point[c]),
                        new Keyframe(p.limit,point[c]),new Keyframe(duration,rest[c])));
                }
            }
            clip.ClearCurves();
            AnimationUtility.SetEditorCurves(clip,bindings.ToArray(),curves.ToArray());
            // 지휘 검의 두 회전은 같은 반구에 있다. 자동 접선 재계산은 고정 구간에도 회전을 만든다.
            if(!command)clip.EnsureQuaternionContinuity();
            return clip;
        }
    }
}
