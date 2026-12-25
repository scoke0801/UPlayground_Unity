if(!Application.isPlaying||s.name!="RiverBasin4km")throw new Exception("플레이 확인");var player=UPlayGround.Manager.PartyManager.Instance.ActiveCharacter;var motor=player.ActorController.Motor;var cam=Camera.main;
var yard=GameObject.Find("성채 생활 시설 일과");
var routines=yard.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcRoutine>();
var path="docs/work-status/evidence/citadel/";
var file=path+"district-routine.tsv";
var names=new[]{"MarketArcade","WorkShed","WashCourt","Bakehouse","Stable","CourtHomes","Jail","Barracks","TeaGarden","WatchGarden"};
var entries=new[]{0f,-.26f,2.15f,1.63f,-5.74f,3.53f,0f,0f,0f,0f};
var front=new[]{2.25f,2.13f,2.63f,2.56f,1.89f,2.36f,1.08f,1.02f,2.6f,2.6f};
System.IO.File.WriteAllText(file,"프레임\t초\t주민\t목표\t작업\t좌표\t거리\t모션\t예약\t실행\t반경\t높이\n");
int index=-1;float start=Time.time;float next=0;var shots=new HashSet<string>();if(routines.Length!=10)throw new Exception("주민 수 확인");
EditorApplication.CallbackFunction sample=null;
sample=()=>{
try{
if(!Application.isPlaying||!yard||!motor||!cam){EditorApplication.update-=sample;return;}
float now=Time.time;if(now<next)return;next=now+.42f;
if(index<0||now-start>32f||index>=0&&now-start>7f&&shots.Contains(names[index]+"-moving")&&shots.Contains(names[index]+"-working")){
if(++index==names.Length){EditorApplication.update-=sample;return;}
start=now;
var t=GameObject.Find("Citadel"+names[index]).transform;
var dest=t.TransformPoint(entries[index],.18f,front[index]);
motor.SetPosition(dest);
UPlayGround.Manager.CameraManager.Instance.SetRotation(t.eulerAngles.y+180,13);}
var lines=new List<string>();
foreach(var r in routines){
var a=r.GetComponentInChildren<UPlayGround.NpcActor>();if(!a)continue;
var dest=r.Target;var pos=a.transform.position;
var capsule=a.GetComponent<CapsuleCollider>();
lines.Add(Time.frameCount+"\t"+now.ToString("F2")+"\t"+r.name+"\t"+(dest?dest.name:"-")+"\t"+r.IsWorking+"\t"+pos.ToString("F3")+"\t"+(dest?Vector3.Distance(pos,dest.position).ToString("F2"):"-")+"\t"+(a.Animator?.CurrentMotionAsset?.name??"-")+"\t"+r.HasReservation+"\t"+r.CanRun+"\t"+(capsule?capsule.radius:0)+"\t"+(capsule?capsule.height:0));
if(r.name!=names[index]||now-start<2||!r.CanRun)continue;
var tag=r.name+(r.IsWorking?"-working":"-moving");
if(!shots.Add(tag))continue;
var rt=RenderTexture.GetTemporary(1280,800,24);var prev=RenderTexture.active;var target=cam.targetTexture;var pic=new Texture2D(1280,800,TextureFormat.RGB24,false);
try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,1280,800),0,0);pic.Apply();System.IO.File.WriteAllBytes(path+"route-"+tag+".jpg",pic.EncodeToJPG(89));}
finally{cam.targetTexture=target;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);}}
System.IO.File.AppendAllLines(file,lines.ToArray());
}catch(Exception ex){EditorApplication.update-=sample;Debug.LogException(ex);}};
EditorApplication.update+=sample;return routines.Length;
