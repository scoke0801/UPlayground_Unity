using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UPlayGround.Combat;
using UPlayGround.Data.UI;
using UPlayGround.Manager;
using UPlayGround.Tool.Editor.AgentMcp;
using UPlayGround.Training;
using UPlayGround.UI;

namespace UPlayGround.Tool.Editor.Combat
{
    public static partial class BossTrialFilm
    {
        // 카메라 위치·회전·화각, 캐릭터 이동은 본편에 맡긴다. 대련 사이에만 시작 지점을 복구한다.
        public static string Tps(string shots, int fps=30, bool film=true)
        {
            Guard();
            var session=UnityEngine.Object.FindFirstObjectByType<TrainingGroundSession>();
            if(!session) return "대련장 진입 대기";
            var ui=UnityEngine.Object.FindFirstObjectByType<UI_Scene_TrainingGround>();
            if(ui) ui.Hide();
            session.Configure(Config);
            AgentLedger.Note(AgentFidelity.Injected,"보스 격리 대련 간 시작 위치와 체력 복원");
            session.StartCoroutine(Spar(session,shots.Split(','),fps,film));
            return "기본 카메라 대련 시작";
        }

        static IEnumerator Spar(TrainingGroundSession session,string[] shots,int fps,bool film)
        {
            _running=true;
            float prev=Time.captureDeltaTime;
            var inv=session.IsInvincible;
            var rt=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32);
            var tex=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            var pad=AgentVirtualPad.Acquire();
            var cfg=Config;
            var player=PartyManager.Instance.ActiveCharacter;
            var start=player.transform.position;
            const string folder="output/BossPolish/";
            Directory.CreateDirectory(folder);
            File.WriteAllText(folder+"done.txt","진행 중");
            try
            {
                Time.captureDeltaTime=1f/fps;
                session.SetInvincible(false);
                for(int j=0;j<12;j++) yield return null;
                foreach(var shot in shots)
                {
                    var a=shot.Split('.');
                    string boss=a[0], action=a[1], route=a[2];
                    bool free=action=="Free";
                    int index=Array.FindIndex(cfg.bosses,b=>b && b.actorId=="Trial_"+boss);
                    if(index<0) throw new ArgumentException(shot);
                    _path=folder+shot+fps+"/";
                    Directory.CreateDirectory(_path);
                    _frame=0;
                    File.WriteAllText(_path+"sound.tsv","");
                    File.WriteAllText(_path+"log.txt",shot+"\n");
                    player=PartyManager.Instance.ActiveCharacter;
                    if(!player.IsAlive())
                    {
                        File.WriteAllText(folder+"done.txt","전투 불능 "+shot);
                        yield break;
                    }
                    // 앞 대련의 공격 루트 모션이 정지 대조군의 위치를 밀지 않도록 종료를 기다린다.
                    for(int k=0;k<fps*3 && player.ActorController.CurrentState?.StateId.ToString()!="Idle";k++)
                        yield return null;
                    player.ApplyPercentHealingEffect(1);
                    var cam=Camera.main;
                    var heading=Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up));
                    player.ActorController.Motor.SetPositionAndRotation(start,heading);
                    for(int j=0;j<6;j++) yield return null;
                    float distance=route=="close"?3:route=="wall"?14:route=="spam"?3.5f:8;
                    if(!session.TryStart(TrainingEncounter.Boss,0,0,index,distance,cfg.formation,out string error))
                        throw new InvalidOperationException(error);
                    var monster=session.Opponents.Last();
                    var combat=monster.Combat;
                    if(!free) combat.FirstAttack=cfg.bosses[index].EffectiveAbilitySet.GetRuntimeAbilities()
                        .Single(b=>b.abilityId=="Boss.Trial."+boss+"."+action);
                    monster.Detection.AcquireEncounterTarget(player.transform);
                    BossPatternMotion.SoundPlayed+=Cue;
                    string last=null, chosen=null;
                    float t=0;
                    int pause=0;
                    float began=Time.realtimeSinceStartup;
                    bool started=false;
                    for(int i=0;i<fps*(a.Length>3 ? int.Parse(a[3]) : free?19:7);i++)
                    {
                        yield return null;
                        if(!monster || !player || !player.IsAlive()) break;
                        if(!started && Time.timeScale<.01f && ++pause<fps*60) {i--;continue;}
                        string phase=combat.PatternPhase;
                        string state=monster.ActorController.CurrentState?.StateId.ToString();
                        if(phase!=null && chosen!=combat.CurrentAbility?.abilityId)
                        {
                            started=true;
                            chosen=combat.CurrentAbility?.abilityId;
                            File.AppendAllText(_path+"log.txt",$"선택 {chosen} / {combat.CurrentSkill?.motionKey.value} 프레임 {_frame}\n");
                        }
                        if(phase==null) chosen=null;
                        string key=phase??state;
                        if(last!=key || i%Math.Max(1,fps/4)==0)
                        {
                            last=key;
                            File.AppendAllText(_path+"log.txt",$"{_frame} {t:F3} {state} {phase} 위치 {monster.transform.position:F2} 조작 {player.transform.position:F2} 목표 {combat.PatternGoal:F2} 타격 {combat.PatternHits} 체력 {player.CurrentHealth:F1} 배율 {monster.BreakGauge?.DamageTakenMultiplier:F2} 검 {combat.TrialSwordCount} 적 {monster.GetHealthPercent():F3} 카메라 {cam.transform.forward:F2} 동작 {player.ActorController.CurrentState?.StateId}\n");
                        }
                        if(!free && !started && i<fps*4) continue;
                        var move=Vector2.zero;
                        bool hit=false, dodge=false;
                        if(route=="evade" || route=="before" || route=="after") 
                            move=t>1.02f && t<1.86f?Vector2.right:Vector2.zero;
                        if(route=="guide")
                        {
                            var v=Quaternion.Inverse(heading)*(combat.PatternGoal-player.transform.position);
                            if(t<1.58f && Mathf.Abs(v.x)>.18f) move=new Vector2(Mathf.Sign(v.x),0);
                            if(t>2.02f && t<2.85f) move=new Vector2(-Mathf.Sign((Quaternion.Inverse(heading)*(combat.PatternGoal-start)).x),0);
                            if(t>3.25f && t<5.4f)
                            {
                                var toward=Quaternion.Inverse(heading)*(monster.transform.position-player.transform.position);
                                if(toward.magnitude>2) move=new Vector2(toward.x,toward.z).normalized;
                            }
                            hit=t>4.2f && i%13==0;
                        }
                        if((route=="pad" || route=="strike") && phase=="Cast")
                        {
                            var v=Quaternion.Inverse(heading)*(combat.PatternGoal-player.transform.position);
                            if(v.magnitude>.5f) move=new Vector2(v.x,v.z).normalized;
                            hit=route=="strike" && t>1.98f && t<3.2f && i%13==0;
                        }
                        if(free && route!="idle" && route!="still")
                        {
                            if(i==3) AgentVirtualPad.Set(pad.rightStickButton,Vector2.one);
                            if(i==6) AgentVirtualPad.Unset(pad.rightStickButton);
                            float gap=Vector3.Distance(monster.transform.position,player.transform.position);
                            float beat=t%5.8f;
                            move=route switch
                            {
                                "back" or "wall"=>Vector2.down,
                                "close" or "spam"=>gap>2?Vector2.up:Vector2.zero,
                                "circle"=>Vector2.right,
                                _=>beat<1.36f?Vector2.right:beat<3.23f && gap>2?Vector2.up:beat>4.7f?Vector2.left:Vector2.zero
                            };
                            hit=(route=="spam" || route=="fight" && gap<4.8f) && i%13==0;
                            dodge=route=="fight" && i%(fps*4)==fps;
                        }
                        AgentVirtualPad.Set(pad.leftStick,move);
                        if(hit) AgentVirtualPad.Set(pad.buttonWest,Vector2.one);
                        else AgentVirtualPad.Unset(pad.buttonWest);
                        if(dodge) AgentVirtualPad.Set(pad.buttonEast,Vector2.one);
                        else AgentVirtualPad.Unset(pad.buttonEast);
                        t+=Time.deltaTime;
                        if(film)
                        {
                            var old=cam.targetTexture;
                            var active=RenderTexture.active;
                            try
                            {
                                cam.targetTexture=rt;
                                UnityEngine.VFX.VFXManager.PrepareCamera(cam);
                                cam.Render();
                                RenderTexture.active=rt;
                                tex.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                                File.WriteAllBytes(_path+_frame.ToString("D5")+".jpg",tex.EncodeToJPG(92));
                            }
                            finally { cam.targetTexture=old; RenderTexture.active=active; }
                        }
                        _frame++;
                    }
                    AgentVirtualPad.ReleaseAllControls();
                    BossPatternMotion.SoundPlayed-=Cue;
                    File.AppendAllText(_path+"log.txt",$"종료 {_frame} 소요 {Time.realtimeSinceStartup-began:F3}\n");
                    if(monster) monster.gameObject.SetActive(false);
                    for(int j=0;j<10;j++) yield return null;
                }
                File.WriteAllText(folder+"done.txt",string.Join(",",shots));
            }
            finally
            {
                BossPatternMotion.SoundPlayed-=Cue;
                AgentVirtualPad.Release();
                Time.captureDeltaTime=prev;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(tex);
                if(session) session.SetInvincible(inv);
                _running=false;
            }
        }
    }
}
