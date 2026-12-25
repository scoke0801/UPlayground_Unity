if(!Application.isPlaying||s.name!="RiverBasin4km") throw new Exception("격리 플레이 필요");
var r=GameObject.Find("성채 생활 시설 일과").transform.Find("WorkShed").GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var pt=r.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>().Single(p=>p.PointId=="rb_district_WorkShed_0");
var tr=pt.transform;
var eye=tr.TransformPoint(1.55f,1.52f,-.66f);var aim=tr.TransformPoint(.14f,1.14f,.22f);
var folder="output/CitadelProgress/"+DateTime.Now.ToString("yyyyMMddHHmmss")+"/";
System.IO.Directory.CreateDirectory(folder);
float next=0,stop=Time.time+104;int count=0;
EditorApplication.CallbackFunction step=null;
step=()=>{
if(!Application.isPlaying||!r||Time.time>stop||count>=40){EditorApplication.update-=step;return;}
if(Time.time<next||r.CurrentPointId!=pt.PointId)return;
next=Time.time+(r.IsWorking&&r.HasTool ? .86f:.26f);count++;
var aux=new GameObject("작업 근접 검사"){hideFlags=HideFlags.HideAndDontSave};
var view=aux.AddComponent<Camera>();view.enabled=false;view.nearClipPlane=.05f;view.fieldOfView=50;
aux.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
var rt=RenderTexture.GetTemporary(960,640,24);var prev=RenderTexture.active;var pic=new Texture2D(960,640,TextureFormat.RGB24,false);
try{view.targetTexture=rt;view.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,960,640),0,0);pic.Apply();System.IO.File.WriteAllBytes(folder+"aux-"+Time.frameCount+".jpg",pic.EncodeToJPG(89));}
catch(Exception ex){EditorApplication.update-=step;Debug.LogException(ex);}
finally{view.targetTexture=null;UnityEngine.Object.DestroyImmediate(aux);RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);}
};EditorApplication.update+=step;return new object[]{Time.time,r.DecisionReason,r.BlockedTrips,r.ReservationMisses};
