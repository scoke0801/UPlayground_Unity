using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.UI;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Tool.Editor.AgentMcp;
using UPlayGround.Training;
using UPlayGround.UI;

namespace UPlayGround.Tool.Editor.Combat
{
    /// <summary>격리 Play 전용. 실스폰 후 첫 수를 지정하고 파훼 동선을 보조하는 영상 회귀 검사.</summary>
    public static partial class BossTrialFilm
    {
        const string Root="output/BossPort/";
        const int Width=1280,Height=720;
        static bool _running;
        static string _path;
        static int _frame;
        static TrainingGroundConfigSO Config => AssetDatabase.LoadAssetAtPath<TrainingGroundConfigSO>("Assets/10.Datas/UI/TrainingGroundConfig.asset");
        static void Guard()
        {
            if(!Application.isPlaying || UplaySession.Current?.phase!=UplaySession.Phase.Ready || _running)
                throw new InvalidOperationException("격리 세션이 촬영 가능한 상태가 아닙니다.");
        }

        /// <summary>기존 메뉴와 같은 경로로 대련장에 입장한다.</summary>
        public static void Travel()
        {
            Guard();
            TrainingGroundTravel.TravelTo(Config.sceneName,false);
        }

        /// <summary>개별 대련을 지정한 순서로 재현한다. 첫 수와 캐릭터 위치는 자동 제어한다.</summary>
        public static string Start(string scenes,int fps=30,bool film=true)
        {
            Guard();
            var session=UnityEngine.Object.FindFirstObjectByType<TrainingGroundSession>();
            if(!session) return "대련장 진입 대기";
            var ui=UnityEngine.Object.FindFirstObjectByType<UI_Scene_TrainingGround>();
            if(ui) ui.Hide();
            session.Configure(Config);
            session.StartCoroutine(Record(session,scenes.Split(','),fps,film));
            return "촬영 시작";
        }

        static void Cue(AudioClip clip,float volume)
        {
            File.AppendAllText(_path+"sound.tsv",$"{_frame}\t{AssetDatabase.GetAssetPath(clip)}\t{volume}\n");
        }

        static IEnumerator Record(TrainingGroundSession session,string[] scenes,int fps,bool film)
        {
            _running=true;
            float prev=Time.captureDeltaTime;
            var rt=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32);
            var texture=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            var player=PartyManager.Instance.ActiveCharacter;
            var start=player.transform.position;
            var heading=Quaternion.LookRotation(Vector3.ProjectOnPlane(player.transform.forward,Vector3.up));
            var cfg=Config;
            Directory.CreateDirectory(Root);
            var invincible=session.IsInvincible;
            try
            {
                Time.captureDeltaTime=1f/fps;
                for(int i=0;i<14;i++) yield return null;
                var panel=UnityEngine.Object.FindFirstObjectByType<UI_Scene_TrainingGround>();
                if(panel) panel.Hide();
                foreach (var scene in scenes)
                {
                    var args=scene.Split('.');
                    int index=Array.FindIndex(cfg.bosses,a=>a && a.actorId=="Trial_"+args[0]);
                    if(index<0) throw new ArgumentException(scene);
                    _path=Root+scene+fps+"/";
                    Directory.CreateDirectory(_path);
                    _frame=0;
                    File.WriteAllText(_path+"sound.tsv","");
                    File.WriteAllText(_path+"log.txt",scene+"\n");
                    player.ActorController.Motor.SetPositionAndRotation(start,heading);
                    session.SetInvincible(args[1]!="Counterweight" || args.Length>2);
                    yield return null;
                    var ability=cfg.bosses[index].EffectiveAbilitySet.GetRuntimeAbilities().Single(a=>a.abilityId=="Boss.Trial."+args[0]+"."+args[1]);
                    float distance=Mathf.Clamp(8f,ability.activation.minDistance+.25f,ability.activation.maxDistance-.2f);
                    if(!session.TryStart(TrainingEncounter.Boss,0,0,index,distance,cfg.formation,out string message))
                        throw new InvalidOperationException(message);
                    var monster=session.Opponents.Last();
                    var combat=monster.Combat;
                    var focusOffset=Vector3.zero;
                    float close=0;
                    combat.FirstAttack=ability;
                    monster.Detection.AcquireEncounterTarget(player.transform);
                    BossPatternMotion.SoundPlayed+=Cue;
                    string last=null;
                    bool started=false,finish=false;
                    var bossPos=monster.transform.position;
                    var target=start;
                    float t=0,phaseStart=0;
                    int post=0;
                    // 입장 연출의 정지 프레임과 실제 공격을 재생한 프레임을 따로 센다.
                    int pausedFrames=0;
                    for(int i=0;i<fps*26;i++)
                    {
                        yield return null;
                        if(!monster || !player) break;
                        if(Time.timeScale<.01f && !started)
                        {
                            if(++pausedFrames>fps*90) throw new TimeoutException(scene);
                            i--;
                            continue;
                        }
                        string phase=combat.PatternPhase;
                        string state=monster.ActorController.CurrentState?.StateId.ToString();
                        if(phase!=null && !started)
                        {
                            started=true;
                            File.AppendAllText(_path+"log.txt",$"선택 {combat.CurrentAbility?.abilityId} / {combat.CurrentSkill?.motionKey.value}\n");
                        }
                        if(!started && i>fps*5)
                        {
                            File.AppendAllText(_path+"log.txt","선택 실패 "+combat.BuildAbilitySelectionDiagnosticSummary()+"\n");
                            break;
                        }
                        if(started && state!="Stun" && phase==null) finish=true;
                        string key=phase??state;
                        if(last!=key || i%fps==0)
                        {
                            if(last!=key) phaseStart=t;
                            last=key;
                            File.AppendAllText(_path+"log.txt",$"{_frame} {t:F3} {state} {phase} 위치 {monster.transform.position:F2} 조작 {player.transform.position:F2} 목표 {combat.PatternGoal:F2} 누적 {combat.PatternCharge:F3} 타격 {combat.PatternHits} 체력 {player.CurrentHealth:F1} 배율 {monster.BreakGauge?.DamageTakenMultiplier:F2}\n");
                        }
                        if(!started) continue;
                        t+=Time.deltaTime;
                        if(args.Length>2 && !finish && phase!=null)
                        {
                            if(args[2]=="pad" && phase=="Cast") target=combat.PatternGoal;
                            if(args[2]=="pad" && (phase=="Flinch" || phase=="Opening")) target=bossPos-heading*Vector3.forward*2.8f;
                            if(args[2]=="pillar")
                            {
                                if (phase=="Cast" && t>1.43f) target=start+heading*Vector3.right*3.25f;
                                if (phase=="Aim") target=t-phaseStart<1.29f?start+heading*Vector3.forward*3.45f:start+heading*new Vector3(3.6f,0,3.45f);
                            }
                            if(args[2]=="goal") target=combat.PatternGoal;
                            if(args[2]=="pick" && t>1.16f)
                                target=t<3.04f ? start+heading*Vector3.right*3.25f : start;
                            if(args[2]=="align")
                                target=start+heading*Vector3.right*(t<2.33f?-1.82f:t<3.15f?0f:t<5.1f?1.82f:-1.85f);
                            if(args[2]=="escape") target=start-heading*Vector3.forward*6.25f;
                            if (args[2]=="wall" && t>1.42f)
                                target=start+heading*Vector3.right*(t<4.05f?5.1f:9.4f);
                            var diff=Vector3.ProjectOnPlane(target-player.transform.position,Vector3.up);
                            if(diff.magnitude>.13f)
                            {
                                var v=Quaternion.Inverse(heading)*diff.normalized;
                                player.PlayerController.SetInputs(new PlayerCharacterInputs{MoveInput=new Vector2(v.x,v.z),CameraRotation=heading});
                                player.ActorController.Motor.SetPosition(Vector3.MoveTowards(player.transform.position,target,Time.deltaTime*6f));
                            }
                        }
                        if(film)
                        {
                            bool near=phase=="Flinch" || phase=="Opening" || state=="Stun";
                            close=Mathf.MoveTowards(close,near||finish?1:0,Time.deltaTime*1.05f);
                            Vector3 drift=monster.transform.position-bossPos;
                            focusOffset=Vector3.Lerp(focusOffset,drift,1-Mathf.Exp(-Time.deltaTime*9));
                            Shoot(Camera.main,rt,texture,start,bossPos,heading,t,focusOffset,close,
                                args[1]=="Counterweight" || args[1]=="CastStone",args[1]=="Breath",args[0]=="TerrorBringer");
                        }
                        _frame++;
                        if(finish && ++post>fps*.4f)break;
                    }
                    BossPatternMotion.SoundPlayed-=Cue;
                    File.AppendAllText(_path+"log.txt",$"종료 {_frame}\n");
                    if(monster) monster.gameObject.SetActive(false);
                    yield return null;
                }
            }
            finally
            {
                BossPatternMotion.SoundPlayed-=Cue;
                Time.captureDeltaTime=prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(texture);
                if(session) session.SetInvincible(invincible);
                _running=false;
                File.WriteAllText(Root+"ended.txt",string.Join(",",scenes));
            }
        }

        static void Shoot(Camera cam,RenderTexture rt,Texture2D tex,Vector3 from,Vector3 to,Quaternion heading,float t,Vector3 offset,float close,bool wide,bool jet,bool fork)
        {
            var old=cam.targetTexture;
            var active=RenderTexture.active;
            var pos=cam.transform.position;
            var rotation=cam.transform.rotation;
            float fov=cam.fieldOfView;
            try
            {
                float blend=Mathf.SmoothStep(0,1,close);
                float jolt=Mathf.Exp(-12*close)*Mathf.Sin(62*close)*.185f;
                var focus=Vector3.Lerp(Vector3.Lerp(from,to,.46f)+Vector3.up*(wide?1.82f:1.35f),to+Vector3.up*1.4f,blend);
                var eye=from+heading*new Vector3(4.05f+Mathf.Sin(t*.63f)*.9f,wide?5.65f:4.25f,wide?-8.45f:-6.1f);
                if(jet)
                {
                    float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.85f,2.1f,t));
                    float recoil=t>1.34f?Mathf.Sin((t-1.34f)*61)*Mathf.Exp(-(t-1.34f)*7)*.245f:0;
                    eye=from+heading*Vector3.Lerp(new Vector3(5.85f,2.45f,-2.5f),fork?new Vector3(7.7f,8.7f,-5.6f+t*.87f):new Vector3(10.2f,3.8f,-.35f+t*.85f),push);
                    focus=Vector3.Lerp(from,to,.56f-push*.37f)+Vector3.up*(2.28f-.94f*push+recoil);
                }
                var hero=to+heading*new Vector3(4.95f*Mathf.Sin(t*.38f),2.2f,jet?-10.15f:-6.5f);
                eye=Vector3.Lerp(eye,hero,blend)+offset+Vector3.up*jolt;
                focus+=offset*(.72f+.28f*blend);
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                cam.fieldOfView=Mathf.Lerp(wide?47:51,42,blend);
                cam.targetTexture=rt;
                UnityEngine.VFX.VFXManager.PrepareCamera(cam);
                cam.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                tex.Apply(false);
                File.WriteAllBytes(_path+_frame.ToString("D5")+".jpg",tex.EncodeToJPG(92));
            }
            finally
            {
                cam.targetTexture=old;
                RenderTexture.active=active;
                cam.transform.SetPositionAndRotation(pos,rotation);
                cam.fieldOfView=fov;
            }
        }
    }
}
