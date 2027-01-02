using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UPlayGround.Data.Combat;

namespace UPlayGround.Combat.Tests
{
    /// <summary>렌더 프레임이나 상태 갱신 횟수가 달라져도 마지막 유효 구간을 한 번만 판정한다.</summary>
    public class BossTrialTests
    {
        BossPatternSO _p;
        [SetUp] public void Load()
        {
            _p=AssetDatabase.LoadAssetAtPath<BossPatternSO>("Assets/10.Datas/Actor/Boss/Trial/Golem/Field_counterweight.asset");
            Assert.IsNotNull(_p);
        }

        [TestCase(30,1f)]
        [TestCase(60,1f)]
        [TestCase(120,1f)]
        [TestCase(60,.5f)]
        public void PlateUsesActionClock(int fps,float rate)
        {
            var plate=new PressurePlate();
            float step=rate/fps;
            int frames=Mathf.RoundToInt(.8f/step);
            for(int i=0;i<frames;i++) plate.Step(_p,step,true,true,Vector3.zero,i==frames-1);
            Assert.AreEqual(PressurePlate.Outcome.Returned,plate.Result);
            Assert.AreEqual(.8f,plate.Elapsed,.00001f);
            Assert.AreEqual(PressurePlate.Outcome.Returned,plate.Step(_p,5,false,false,Vector3.one));
            plate=default;
            for(int i=0;i<Mathf.RoundToInt(3.4f/step);i++)plate.Step(_p,step,false,true,Vector3.zero);
            Assert.AreEqual(PressurePlate.Outcome.Dropped,plate.Result);
            Assert.AreEqual(PressurePlate.Outcome.Dropped,plate.Step(_p,1,true,true,Vector3.zero));
        }

        [Test] public void StandingCannotReturnTheRock()
        {
            var plate=new PressurePlate();
            Assert.AreEqual(PressurePlate.Outcome.Waiting,plate.Step(_p,.15f,true,true,Vector3.zero,true));
            Assert.AreEqual(PressurePlate.Outcome.Waiting,plate.Step(_p,1,true,true,Vector3.zero));
            Assert.AreEqual(PressurePlate.Outcome.Waiting,plate.Step(_p,.1f,true,true,Vector3.right*3,true));
            Assert.AreEqual(PressurePlate.Outcome.Dropped,plate.Step(_p,3,true,true,Vector3.zero));
        }

        [Test] public void EdgesAndExit()
        {
            var p=new PressurePlate();
            p.Step(_p,.33f,true,true,Vector3.right*1.95f);
            p.Step(_p,.33f,true,true,Vector3.up*.12f);
            p.Step(_p,.33f,false,true,Vector3.zero);
            p.Step(_p,.33f,true,false,Vector3.zero);
            Assert.AreEqual(0,p.Held);
            p.Step(_p,.6f,true,true,new Vector3(1.949f,.119f,0));
            p.Step(_p,.1f,true,false,Vector3.zero);
            p.Step(_p,0,true,true,Vector3.zero);
            Assert.AreEqual(.4f,p.Held,.0001f);
            Assert.AreEqual(PressurePlate.Outcome.Returned,p.Step(_p,.4f,true,true,Vector3.zero,true));
        }

        [Test] public void DeadlineAndRetry()
        {
            var p=new PressurePlate();
            p.Step(_p,2.6f,false,false,Vector3.zero);
            Assert.AreEqual(PressurePlate.Outcome.Returned,p.Step(_p,.9f,true,true,Vector3.zero,true));
            p=default;
            p.Step(_p,2.61f,false,false,Vector3.zero);
            Assert.AreEqual(PressurePlate.Outcome.Dropped,p.Step(_p,.9f,true,true,Vector3.zero,true));
            var f=_p.fields[0];
            Assert.IsTrue(f.Contains(Vector3.forward*6.399f,Vector3.forward));
            Assert.IsFalse(f.Contains(Vector3.forward*6.4f,Vector3.forward));
        }

        [Test] public void SplitStreamLeavesMiddleOpen()
        {
            var data=AssetDatabase.LoadAssetAtPath<BossPatternSO>("Assets/10.Datas/Actor/Boss/Trial/TerrorBringer/Field_breath.asset");
            var jet=data.jet;
            var field=data.fields[0];
            Assert.AreEqual(2,jet.angles.Length);
            Assert.AreEqual(.25f,jet.element.slow);
            Assert.AreEqual(0,BreathSettings.Travel(3.2f,3.2f));
            foreach(float angle in jet.angles)
            {
                var d=Quaternion.AngleAxis(angle*Mathf.Rad2Deg,Vector3.up)*Vector3.forward;
                Assert.IsFalse(jet.Contains(field,Vector3.forward*6,d,1,.35f));
                Assert.IsTrue(jet.Contains(field,d*6,d,1,.35f));
                Assert.IsFalse(jet.Contains(field,d*6,d,.2f,.35f));
            }
        }

        [TestCase(2,.6f,.2f)]
        [TestCase(3,.25f,.4f)]
        public void OverlappingInterceptions(int count,float threshold,float overlap)
        {
            const string folder="Assets/10.Datas/Actor/Boss/Trial/DarkKnight/";
            var p=AssetDatabase.LoadAssetAtPath<BossPatternSO>(folder+"Field_intercept"+count+".asset");
            var m=AssetDatabase.LoadAssetAtPath<BossPatternMotion>(folder+"Motion_intercept"+count+".asset");
            Assert.AreEqual(count*2,p.fields.Length);
            Assert.AreEqual(threshold,p.maxHp);
            Assert.IsTrue(p.once);
            Assert.AreEqual(overlap,m.cues[0].Impact-(m.cues[1].start-p.required),.0001f);
            for(int i=0;i<count;i++)
            {
                Assert.AreEqual(FieldShape.Line,p.fields[i].shape);
                Assert.AreEqual(FieldShape.Circle,p.fields[i+count].shape);
                Assert.AreEqual(m.cues[i].Impact,m.cues[i+count].start,.0001f);
            }
        }

        static BossPatternSO Field(string key,string id) =>
            AssetDatabase.LoadAssetAtPath<BossPatternSO>($"Assets/10.Datas/Actor/Boss/Trial/{key}/Field_{id}.asset");

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CrossingRequiresTravel(int fps)
        {
            foreach(var p in new[]{Field("Griffin","dive"),Field("SpiderQueen","silkRush")})
            {
                var mark=new Vector3(p.offset,0,6);
                foreach(float x in new[]{0f,p.offset*2})
                {
                    var v=new Vector3(x,0,12).normalized*p.speed/fps;
                    bool contact=false;
                    for(int i=0;i<fps;i++)
                        contact|=p.CrossedBait(Vector3.zero,v.normalized,i*v,(i+1)*v,mark);
                    Assert.AreEqual(x>0,contact);
                }
            }
        }

        [Test] public void DeflectionAloneCannotTriggerTrap()
        {
            var trap=Field("SpiderQueen","silkRush");
            var mark=new Vector3(3.4f,0,2);
            var start=new Vector3(0,0,8);
            var from=new Vector3(1.89f,0,3.02f);
            var to=new Vector3(3.1f,0,1.73f);
            Assert.IsTrue(BossPatternSO.Swept(from,to,mark,trap.radius));
            Assert.IsFalse(trap.CrossedBait(start,Vector3.back,from,to,mark));
            Assert.IsTrue(trap.CrossedBait(start,(mark-start).normalized,from,to,mark));
            Assert.IsFalse(trap.CrossedBait(start,(mark-start).normalized,start,start+Vector3.back,mark));
        }

        [TestCase("Usurper")]
        [TestCase("SoulEater")]
        [TestCase("TerrorBringer")]
        public void SlopedJetFollowsJaw(string id)
        {
            var p=Field(id,"breath");
            var f=p.fields[0];
            var jet=p.jet;
            Assert.AreEqual(1.4f,p.required);
            Assert.AreEqual(4.6f,p.limit);
            Assert.IsNotEmpty(jet.upper);
            Assert.IsNotEmpty(jet.lower);
            var foot=Vector3.down*3.5f;
            Assert.IsFalse(jet.Touches(f,foot,Vector3.forward,1,.35f,1.8f,3.3f));
            Assert.IsTrue(jet.Touches(f,foot+Vector3.forward*(f.length-.5f),Vector3.forward,1,.35f,1.8f,3.3f));
            Assert.IsFalse(jet.Touches(f,foot+Vector3.forward*f.length,Vector3.forward,0,.35f,1.8f,3.3f));
        }

        [Test] public void NoEarlySpecialsOrEmptyVolley()
        {
            var volley=Field("DarkKnight","volley");
            Assert.IsFalse(volley.Available(1,6,1,0,0,false,0));
            Assert.IsFalse(volley.Available(1,4,2,0,0,false,0));
            Assert.IsTrue(volley.Available(1,4.1f,2,0,0,false,0));
            Assert.AreEqual(6,volley.capacity);
            Assert.AreEqual(.35f,Field("DarkKnight","swordField").exposure);
            var charge=Field("DarkKnight","muster");
            Assert.IsFalse(charge.Available(1,6,0,1,0,false,0));
            Assert.IsTrue(charge.Available(1,6,0,2,0,false,0));
            var rush=Field("SpiderQueen","silkRush");
            Assert.IsFalse(rush.Available(1,6,0,0,0,true,0));
            Assert.IsFalse(rush.Available(.7f,6,0,0,0,false,0));
            Assert.IsTrue(rush.Available(.7f,6,0,0,0,true,0));
            Assert.IsFalse(Field("Griffin","galeRush").Available(1,6,0,0,0,true,0));
        }

        [Test] public void StunDoesNotSpendBreak()
        {
            var go=new GameObject("Trial");
            try
            {
                var gauge=go.AddComponent<UPlayGround.Components.MonsterBreakGauge>();
                gauge.Init(AssetDatabase.LoadAssetAtPath<UPlayGround.Data.Enemy.MonsterBreakGaugeSO>(
                    "Assets/10.Datas/Actor/Boss/Trial/Golem/Break.asset"));
                gauge.ApplyParryFraction(.35f,null);
                gauge.ExposeForStun(3.4f,1.15f);
                Assert.AreEqual(.65f,gauge.GaugePercent,.0001f);
                Assert.AreEqual(0ul,gauge.ExposureSequence);
                Assert.AreEqual(1.15f,gauge.DamageTakenMultiplier);
                Assert.IsFalse(gauge.IsExposed);
                gauge.TickExposure(3.4f);
                Assert.AreEqual(1f,gauge.DamageTakenMultiplier);
                gauge.ForceExpose();
                gauge.ExposeForStun(4,1.3f);
                Assert.AreEqual(1.35f,gauge.DamageTakenMultiplier);
                Assert.AreEqual(1ul,gauge.ExposureSequence);
            }
            finally { Object.DestroyImmediate(go); }
        }

        const string DuelFolder="Assets/10.Datas/Actor/Boss/Trial/DarkKnight/";
        static BossPatternMotion Timeline(string id) =>
            AssetDatabase.LoadAssetAtPath<BossPatternMotion>(DuelFolder+"Motion_"+id+".asset");

        [TestCase("intercept2",2)]
        [TestCase("intercept3",3)]
        public void OneClenchReleasesBeforeFirstShot(string id,int count)
        {
            var p=Field("DarkKnight",id);
            var m=Timeline(id);
            var clip=m.motionSet.motions[0].motionClip;
            Assert.AreEqual(DuelMove.Intercept,p.duel);
            Assert.AreEqual(count,p.count);
            Assert.AreEqual(0,m.forwardTravel.length);
            Assert.AreEqual(p.commit,m.cues[0].start-p.required,.001f);
            Assert.Greater(p.commit,.4f);
            Assert.AreEqual(p.commit+p.recovery,clip.length,.02f);
            Assert.Less(clip.length,m.cues[0].start);
            foreach(string finger in new[]{"Thumb","Index","Middle","Ring","Little"})
            {
                var curve=AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),
                    "LeftHand."+finger+".2 Stretched"));
                Assert.NotNull(curve);
                Assert.Less(curve.Evaluate(p.commit),-.5f);
                Assert.Greater(curve.Evaluate(p.commit*.5f),.45f);
                Assert.AreEqual(curve.Evaluate(0),curve.Evaluate(clip.length),.01f);
            }
        }

        [TestCase("volley")]
        [TestCase("intercept2")]
        [TestCase("intercept3")]
        public void CastWalkOnlyMovesLegs(string id)
        {
            var p=Field("DarkKnight",id);
            var map=AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet>(DuelFolder+"Motions.asset");
            var walk=map.actionWalk;
            Assert.Greater(p.reach,walk.minSpeed);
            Assert.Greater(p.speed,0);
            Assert.AreEqual(8,walk.steps.Length);
            foreach(var step in walk.steps)
            {
                Assert.IsTrue(step.clip.isLooping && step.clip.isHumanMotion);
                Assert.Greater(step.Distance,0);
            }
            foreach(var part in new[]{AvatarMaskBodyPart.LeftLeg,AvatarMaskBodyPart.RightLeg})
                Assert.IsTrue(walk.mask.GetHumanoidBodyPartActive(part));
            foreach(var part in new[]{AvatarMaskBodyPart.Root,AvatarMaskBodyPart.Body,AvatarMaskBodyPart.Head,
                AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightFingers})
                Assert.IsFalse(walk.mask.GetHumanoidBodyPartActive(part));
        }

        [TestCase("intercept3")]
        [TestCase("volley")]
        public void ForwardStepKeepsCastPose(string id)
        {
            var motion=Timeline(id);
            var map=AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Actor.Animation.ActorAnimationMotionSet>(DuelFolder+"Motions.asset");
            var walk=map.actionWalk;
            var step=walk.steps[0];
            var actor=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/03.Prefabs/Actor/Monster/Trials/Trial_DarkKnight.prefab"));
            var graph=PlayableGraph.Create("시전과 옆걸음 분리 검사");
            try
            {
                var animator=actor.GetComponentInChildren<Animator>();
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var hand=animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var foot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var right=animator.GetBoneTransform(HumanBodyBones.RightFoot);
                var blade=System.Array.Find(animator.GetComponentsInChildren<Transform>(true),t=>t.name=="Blade_Tip");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var cast=AnimationClipPlayable.Create(graph,motion.motionSet.motions[0].motionClip);
                var legs=AnimationClipPlayable.Create(graph,step.clip);
                legs.SetApplyFootIK(true);
                var mixer=AnimationLayerMixerPlayable.Create(graph,2);
                mixer.ConnectInput(0,cast,0,1);
                mixer.ConnectInput(1,legs,0,0);
                mixer.SetLayerMaskFromAvatarMask(1,walk.mask);
                AnimationPlayableOutput.Create(graph,"시전",animator).SetSourcePlayable(mixer);
                graph.Play();
                graph.Evaluate(0);
                cast.SetTime(id=="volley"?motion.cues[0].Impact-motion.flight:Field("DarkKnight",id).commit);
                graph.Evaluate(0);
                var tip=blade.position;
                var fist=hand.position;
                mixer.SetInputWeight(1,1);
                float stride=0;
                var start=Vector3.zero;
                for(int i=0;i<12;i++)
                {
                    legs.SetTime(step.SampleTime(i/12f)*step.clip.length);
                    graph.Evaluate(0);
                    if(i==0) start=foot.position;
                    stride=Mathf.Max(stride,Vector3.Distance(start,foot.position));
                    Assert.Greater(Vector3.Dot(right.position-foot.position,actor.transform.right),0f);
                    Assert.Less(Vector3.Distance(tip,blade.position),.01f);
                    Assert.Less(Vector3.Distance(fist,hand.position),.01f);
                }
                Assert.Greater(stride,.1f);
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(actor);
            }
        }

        // SampleAnimation과 제자리 재생의 루트 회전 처리 차이까지 검사한다.
        [TestCase("volley")]
        [TestCase("skewer")]
        public void CommandBladeFacesTheLockedLane(string id)
        {
            var m=Timeline(id);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Monster/Trials/Trial_DarkKnight.prefab");
            var actor=Object.Instantiate(prefab);
            var graph=PlayableGraph.Create("검끝 방향 검사");
            try
            {
                var animator=actor.GetComponentInChildren<Animator>();
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var bones=animator.GetComponentsInChildren<Transform>(true);
                var tip=System.Array.Find(bones,t=>t.name=="Blade_Tip");
                var guard=System.Array.Find(bones,t=>t.name=="Blade_Base");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var clip=AnimationClipPlayable.Create(graph,m.motionSet.motions[0].motionClip);
                AnimationPlayableOutput.Create(graph,"지휘",animator).SetSourcePlayable(clip);
                graph.Play();
                graph.Evaluate(0);
                foreach(var cue in m.cues)
                {
                    clip.SetTime(cue.Impact-m.flight);
                    graph.Evaluate(0);
                    var axis=actor.transform.InverseTransformDirection(tip.position-guard.position).normalized;
                    Assert.Less(Vector3.Angle(axis,Vector3.forward),9f,axis.ToString("F3"));
                    if(id=="volley")
                    {
                        var shoulder=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                        var elbow=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                        var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
                        Assert.Less(Mathf.Abs(hand.position.y-shoulder.position.y),.08f);
                        Assert.Less(Mathf.Abs(elbow.position.y-shoulder.position.y),.09f);
                        Assert.Greater(Vector3.Dot(hand.position-shoulder.position,actor.transform.forward),.45f);
                    }
                }
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(actor);
            }
        }

        [TestCase("volley")]
        [TestCase("skewer")]
        public void FlightHasNoEarlyHitOrDamagePastTheMark(string id)
        {
            var f=Field("DarkKnight",id).fields[0];
            var axis=Vector3.forward;
            Assert.IsFalse(f.CrossesLane(axis*4.01f,axis,3,4));
            Assert.IsFalse(f.CrossesLane(axis*2.99f,axis,3,4));
            Assert.IsTrue(f.CrossesLane(axis*3.5f+Vector3.right*(f.radius-.01f),axis,3,4));
            Assert.IsFalse(f.CrossesLane(axis*3.5f+Vector3.right*f.radius,axis,3,4));
            Assert.IsFalse(f.CrossesLane(axis*f.length,axis,0,f.length+1));
        }

        [Test] public void VolleyLaunchMatchesPointAndEachSwordHasItsOwnFlight()
        {
            var p=Field("DarkKnight","volley");
            var m=Timeline("volley");
            Assert.AreEqual(DuelMove.Volley,p.duel);
            Assert.AreEqual(.24f,m.cues[0].Impact-m.flight-p.commit,.001f);
            Assert.AreEqual(0,m.forwardTravel.length);
            var clip=m.motionSet.motions[0].motionClip;
            Assert.AreNotSame(clip,Timeline("intercept2").motionSet.motions[0].motionClip);
            Assert.That(clip.length,Is.GreaterThanOrEqualTo(p.limit));
            Assert.IsTrue(clip.isHumanMotion);
            for(int i=0;i<m.cues.Length;i++)
            {
                Assert.Greater(m.cues[i].warn,m.flight);
                if(i>0) Assert.Greater(m.cues[i].Impact,m.cues[i-1].Impact);
                Assert.AreEqual(FieldShape.Line,p.fields[i].shape);
            }
        }

        [Test] public void ChargePlantsOneFootWhileTheOtherStepsBack()
        {
            var m=Timeline("muster");
            var clip=m.motionSet.motions[0].motionClip;
            float duration=m.cues[0].Impact;
            Assert.Less(m.forwardTravel.Evaluate(duration),-.5f);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Monster/Trials/Trial_DarkKnight.prefab");
            var actor=Object.Instantiate(prefab);
            var graph=PlayableGraph.Create("충전 발 접지 검사");
            try
            {
                var animator=actor.GetComponentInChildren<Animator>();
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var step=AnimationClipPlayable.Create(graph,clip);
                step.SetApplyFootIK(true);
                AnimationPlayableOutput.Create(graph,"후퇴",animator).SetSourcePlayable(step);
                graph.Play();
                graph.Evaluate(0);
                var left=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var right=animator.GetBoneTransform(HumanBodyBones.RightFoot);
                Vector3 Sample(Transform foot,float t)
                {
                    step.SetTime(t);
                    graph.Evaluate(0);
                    return actor.transform.InverseTransformPoint(foot.position)+Vector3.forward*m.forwardTravel.Evaluate(t);
                }
                Vector3 back=Sample(left,duration),front=Sample(right,0);
                for(int i=0;i<=30;i++)
                {
                    float t=i*duration/30;
                    float slip=i<15?Vector3.Distance(Sample(right,t),front):Vector3.Distance(Sample(left,t),back);
                    Assert.Less(slip,.018f,$"지지발 이동 {t:F3}초");
                }
                Assert.Greater(Sample(left,duration*.26f).y-back.y,.08f);
                Assert.Greater(Sample(right,duration*.74f).y-front.y,.08f);
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(actor);
            }
        }

        [Test] public void DuelCommitmentsHaveDistinctRecoveryAndReach()
        {
            var data=AssetDatabase.LoadAssetAtPath<global::UPlayGround.Data.Enemy.EnemyBehaviorSO>(DuelFolder+"Behavior.asset");
            var sweep=Field("DarkKnight","sweep");
            Assert.IsTrue(sweep.UsesBlade);
            Assert.LessOrEqual(sweep.opening+data.actionDelayMax+data.missActionDelayPenaltyMax,.8f);
            Assert.GreaterOrEqual(Field("DarkKnight","judge").opening,1.6f);
            Assert.AreEqual(3,Field("DarkKnight","palm").pressureHits);
            Assert.LessOrEqual(Field("DarkKnight","muster").recovery+data.actionDelayMax,.3f);
            foreach(string move in new[]{"dash","blast"})
            {
                var m=Timeline(move);
                var p=Field("DarkKnight",move);
                float travel=m.forwardTravel.Evaluate(m.cues[0].Impact);
                Assert.Greater(travel,3f);
                Assert.Less(p.beyond,p.within);
            }
            var field=Timeline("swordField");
            Assert.AreEqual(field.cues[0].Impact,field.cues[1].Impact);
            Assert.AreEqual(field.cues[2].Impact,field.cues[3].Impact);
            Assert.Less(field.cues[4].Impact,field.cues[5].start);
        }

        [Test] public void GroundFieldsHaveMatchingStrikeCues()
        {
            const string root="Assets/10.Datas/Actor/Boss/Trial";
            var guids=AssetDatabase.FindAssets("t:BossPatternMotion",new[]{root});
            Assert.That(guids.Length,Is.GreaterThanOrEqualTo(13));
            foreach(var guid in guids)
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                var motion=AssetDatabase.LoadAssetAtPath<BossPatternMotion>(path);
                var pattern=AssetDatabase.LoadAssetAtPath<BossPatternSO>(path.Replace("/Motion_","/Field_"));
                Assert.AreEqual(motion.cues.Length,pattern.fields.Length,path);
                Assert.That(motion.fatigue.motionSet.globalEvents,Is.Empty);
                Assert.That(motion.fatigue.motionSet.motions[0].motionClip.events,Is.Empty);
                for(int i=0;i<motion.cues.Length;i++)
                {
                    Assert.Greater(motion.cues[i].warn,0,path);
                    Assert.AreEqual(i,pattern.fields[i].phase,path);
                    Assert.Greater(pattern.fields[i].radius,pattern.fields[i].inner,path);
                }
            }
        }
    }
}
