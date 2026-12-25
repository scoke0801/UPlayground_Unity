if(!Application.isPlaying||s.name!="RiverBasin4km") throw new Exception("격리 플레이 필요");
var player=UPlayGround.Manager.PartyManager.Instance.ActiveCharacter;
var motor=player.ActorController.Motor;
var cam=Camera.main;
var yard=GameObject.Find("성채 생활 시설 일과");
var r=yard.transform.Find("WorkShed").GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var a=r.GetComponentInChildren<UPlayGround.NpcActor>();
var point=r.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>().Single(p=>p.PointId=="rb_district_WorkShed_0");
var prop=(Transform)new SerializedObject(point).FindProperty("_sceneProp").objectReferenceValue;
var hand=a.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
var t=GameObject.Find("CitadelWorkShed").transform;
var dest=t.TransformPoint(-.26f,.18f,2.13f);
var folder="output/CitadelProgress/"+DateTime.Now.ToString("yyyyMMddHHmmss")+"/";
System.IO.Directory.CreateDirectory(folder);
var file=folder+"cycle.tsv";
System.IO.File.WriteAllText(file,"프레임\t초\t게임분\t주민\t위치\t목표\t오차\t거리누계\t예약\t작업\t모션\t도구\t손거리\t선택\t실패\t정체\n");
motor.SetPosition(dest);
UPlayGround.Manager.CameraManager.Instance.SetRotation(t.eulerAngles.y+180,13);
float start=Time.time,next=0,shot=start+2f,travel=0;
var previous=a.transform.position;int count=0;
EditorApplication.CallbackFunction sample=null;
sample=()=>{
try{
if(!Application.isPlaying||!r||!a||!cam||!motor||Time.time-start>120f){EditorApplication.update-=sample;return;}
if(Time.time<next)return;next=Time.time+.2f;
var pos=a.transform.position;travel+=Vector3.Distance(previous,pos);previous=pos;
var motion=a.Animator?.CurrentMotionAsset?.name;
var err=r.Target?Vector3.Distance(pos,r.Target.position):-1f;
System.IO.File.AppendAllText(file,string.Join("\t",new object[]{Time.frameCount,Time.time,UPlayGround.Manager.GameTimeManager.Instance.MinuteOfDay,a.ActorId,pos.ToString("F3"),r.CurrentPointId,err,travel,r.HasReservation,r.IsWorking,motion,r.HasTool,prop?Vector3.Distance(prop.position,hand.position):-1f,r.DecisionReason,r.BlockReason,r.StalledSeconds})+"\n");
if(Time.time<shot||count>=60)return;
shot=Time.time+(r.IsWorking&&r.CurrentPointId==point.PointId ? .5f:2f);count++;
var rt=RenderTexture.GetTemporary(1280,720,24);var prev=RenderTexture.active;var target=cam.targetTexture;
var pic=new Texture2D(1280,720,TextureFormat.RGB24,false);
try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,1280,720),0,0);pic.Apply();System.IO.File.WriteAllBytes(folder+"tps-"+Time.frameCount+".jpg",pic.EncodeToJPG(90));}
finally{cam.targetTexture=target;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);}
}catch(Exception ex){EditorApplication.update-=sample;Debug.LogException(ex);}};
EditorApplication.update+=sample;return folder;
