// 직접 시작한 격리 플레이 전용. key와 slot, 작업점 기준 localEye와 localTarget을 지정한다.
if(!Application.isPlaying||s.name!="RiverBasin4km")throw new Exception("격리 플레이 필요");
var root=GameObject.Find("성채 생활 시설 일과").transform;
var r=root.Find(key).GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var a=r.GetComponentInChildren<UPlayGround.NpcActor>();
var p=r.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>().Single(x=>x.PointId.EndsWith("_"+slot));
var t=p.transform;
var eye=t.TransformPoint(localEye);var aim=t.TransformPoint(localTarget);
var folder="output/CitadelPose/"+key+slot+"/";System.IO.Directory.CreateDirectory(folder);
var file=folder+"stage.tsv";
float start=Time.time,next=start;int count=0;
EditorApplication.CallbackFunction step=null;
step=()=>{
if(!Application.isPlaying||!r||Time.time-start>125||count>=16){EditorApplication.update-=step;return;}
if(Time.time<next)return;
next=Time.time+.45f;
string name=a.Animator.CurrentMotionAsset?a.Animator.CurrentMotionAsset.name:"없음";
System.IO.File.AppendAllText(file,Time.frameCount+"\t"+r.CurrentPointId+"\t"+r.DecisionReason+"\t"+name+"\t"+r.BlockReason+"\t"+a.transform.position.ToString("F3")+"\n");
if(!r.IsWorking||r.CurrentPointId!=p.PointId)return;
next=Time.time+1.06f;count++;
var aux=new GameObject("생활 자세 검사"){hideFlags=HideFlags.HideAndDontSave};
var view=aux.AddComponent<Camera>();view.enabled=false;view.nearClipPlane=.035f;view.fieldOfView=50;
aux.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
var rt=RenderTexture.GetTemporary(960,640,24);var prev=RenderTexture.active;var pic=new Texture2D(960,640,TextureFormat.RGB24,false);
try{view.targetTexture=rt;view.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,960,640),0,0);pic.Apply();System.IO.File.WriteAllBytes(folder+Time.frameCount+".jpg",pic.EncodeToJPG(92));}
catch(Exception ex){EditorApplication.update-=step;Debug.LogException(ex);}
finally{view.targetTexture=null;UnityEngine.Object.DestroyImmediate(aux);RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);}
};EditorApplication.update+=step;return new object[]{p.PointId,p.Motion.name,r.CurrentPointId,r.DecisionReason,folder};
