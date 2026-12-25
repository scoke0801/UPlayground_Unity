if(!Application.isPlaying||s.name!="RiverBasin4km")throw new Exception("플레이 확인");var player=UPlayGround.Manager.PartyManager.Instance.ActiveCharacter;var motor=player.ActorController.Motor;var cam=Camera.main;
var yard=GameObject.Find("성채 생활 시설 일과");
var routines=yard.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcRoutine>();
var path="docs/work-status/evidence/citadel/";
var file=path+"district-cycle.tsv";
var names=new[]{"MarketArcade","WorkShed","WashCourt","Bakehouse","Stable","CourtHomes","Jail","Barracks","TeaGarden","WatchGarden"};
var entries=new[]{0f,-.26f,2.15f,1.63f,-5.74f,3.53f,0f,0f,0f,0f};
var front=new[]{2.25f,2.13f,2.63f,2.56f,1.89f,2.36f,1.08f,1.02f,2.6f,2.6f};
System.IO.File.WriteAllText(file,"프레임\t초\t주민\t목표\t작업\t좌표\t거리\t모션\t예약\t실행\t반경\t높이\n");
int index=-1;float start=Time.time;float next=0;var shots=new HashSet<string>();var origins=new Dictionary<string,Vector3>();var first=new Dictionary<string,string>();if(routines.Length!=10)throw new Exception("주민 수 확인");
EditorApplication.CallbackFunction sample=null;
sample=()=>{
try{
if(!Application.isPlaying||!yard||!motor||!cam){EditorApplication.update-=sample;return;}
float now=Time.time;if(now<next)return;next=now+.42f;
if(index<0||now-start>46f||index>=0&&shots.Contains(names[index]+"-second")&&shots.Contains(names[index]+"-walk")){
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
if(r.name!=names[index]||!r.CanRun||!r.HasReservation||!dest)continue;
if(!origins.ContainsKey(r.name))origins[r.name]=pos;
if(r.IsWorking&&!first.ContainsKey(r.name))first[r.name]=dest.name;
bool moved=Vector3.Distance(origins[r.name],pos)>.36f;
if(!r.IsWorking&&(!moved||!first.ContainsKey(r.name)))continue;
var tag=r.name+(r.IsWorking?(moved&&dest.name!=first[r.name]?"-second":"-first"):"-walk");
if(!shots.Add(tag))continue;
var pivot=GameObject.Find("Citadel"+r.name).transform;
var hub=r.transform.Find("마루 경유점");
var eye=Vector3.Lerp(hub.position,pivot.TransformPoint(entries[index],.1f,front[index]),.54f)+Vector3.up*1.73f;
if(Vector3.Distance(eye,pos)<2.17f)eye+=pivot.right*1.26f;
var aux=new GameObject("작업 기록용 카메라"){hideFlags=HideFlags.HideAndDontSave};
var view=aux.AddComponent<Camera>();view.enabled=false;view.nearClipPlane=.07f;view.fieldOfView=60;
aux.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(pos+Vector3.up*.91f-eye));
var rt=RenderTexture.GetTemporary(1280,800,24);var prev=RenderTexture.active;var pic=new Texture2D(1280,800,TextureFormat.RGB24,false);
try{view.targetTexture=rt;view.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,1280,800),0,0);pic.Apply();System.IO.File.WriteAllBytes(path+"cycle-"+tag+".jpg",pic.EncodeToJPG(89));}
finally{view.targetTexture=null;UnityEngine.Object.DestroyImmediate(aux);RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);}}
System.IO.File.AppendAllLines(file,lines.ToArray());
}catch(Exception ex){EditorApplication.update-=sample;Debug.LogException(ex);}};
EditorApplication.update+=sample;return routines.Length;
