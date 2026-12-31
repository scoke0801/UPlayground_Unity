using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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
