string key="WorkShed";int slot=0;var localEye=new Vector3(1.55f,1.52f,-.66f);var localTarget=new Vector3(.14f,1.14f,.22f);if(!Application.isPlaying||s.name!="RiverBasin4km")throw new Exception("격리 플레이 필요");
var root=GameObject.Find("성채 생활 시설 일과").transform;
var r=root.Find(key).GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var a=r.GetComponentInChildren<UPlayGround.NpcActor>();
var p=r.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>().Single(x=>x.PointId.EndsWith("_"+slot));
var t=p.transform;
var eye=t.TransformPoint(localEye);var aim=t.TransformPoint(localTarget);
var folder="output/CitadelPose/corrected-"+key+slot+"-"+DateTime.Now.ToString("yyyyMMddHHmmss")+"/";System.IO.Directory.CreateDirectory(folder);
var anim=a.GetComponentInChildren<Animator>();
var hand=anim.GetBoneTransform(HumanBodyBones.RightHand);
var left=anim.GetBoneTransform(HumanBodyBones.LeftMiddleDistal);
var tool=(Transform)new SerializedObject(p).FindProperty("_sceneProp").objectReferenceValue;
var hammer=tool.GetComponentInChildren<MeshFilter>();
var vertices=hammer.sharedMesh.vertices;
var arm=anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
var mid=anim.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
var head=anim.GetBoneTransform(HumanBodyBones.Head);
var joints=new[]{hand,mid,anim.GetBoneTransform(HumanBodyBones.RightIndexDistal),anim.GetBoneTransform(HumanBodyBones.RightLittleDistal)};
var file=folder+"stage.tsv";
float start=Time.time,next=start;int count=0;
EditorApplication.CallbackFunction step=null;
step=()=>{
if(!Application.isPlaying||!r||Time.time-start>125||count>=42){EditorApplication.update-=step;return;}
if(r.CurrentPointId==p.PointId&&r.IsWorking){
var low=vertices.Select(v=>t.InverseTransformPoint(hammer.transform.TransformPoint(v))).OrderBy(v=>v.y).First();
var grip=hammer.transform.TransformPoint(new Vector3(0,-.085f,0));
var middle=(anim.GetBoneTransform(HumanBodyBones.RightIndexDistal).position+anim.GetBoneTransform(HumanBodyBones.RightLittleDistal).position)*.5f;
System.IO.File.AppendAllText(folder+"contact.tsv",Time.frameCount+"\t"+r.HasTool+"\t"+Vector3.Distance(middle,grip)+"\t"+low.y+"\t"+low.ToString("F4")+"\t"+t.InverseTransformPoint(hand.position).ToString("F4")+"\t"+t.InverseTransformPoint(left.position).ToString("F4")+"\t"+Vector3.Angle(hand.position-arm.position,mid.position-hand.position)+"\t"+joints.Min(j=>Vector3.Distance(head.position,j.position))+"\n");
}
if(Time.time<next)return;
next=Time.time+.45f;
string name=a.Animator.CurrentMotionAsset?a.Animator.CurrentMotionAsset.name:"없음";
System.IO.File.AppendAllText(file,Time.frameCount+"\t"+r.CurrentPointId+"\t"+r.DecisionReason+"\t"+name+"\t"+r.BlockReason+"\t"+a.transform.position.ToString("F3")+"\n");
if(!r.IsWorking||r.CurrentPointId!=p.PointId)return;
if(count>28&&!name.Contains("End"))return;next=Time.time+.135f;count++;
var aux=new GameObject("생활 자세 검사"){hideFlags=HideFlags.HideAndDontSave};
var view=aux.AddComponent<Camera>();view.enabled=false;view.nearClipPlane=.035f;view.fieldOfView=50;
aux.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
var rt=RenderTexture.GetTemporary(960,640,24);var prev=RenderTexture.active;var pic=new Texture2D(960,640,TextureFormat.RGB24,false);
try{view.targetTexture=rt;view.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,960,640),0,0);pic.Apply();System.IO.File.WriteAllBytes(folder+Time.frameCount+".jpg",pic.EncodeToJPG(92));}
catch(Exception ex){EditorApplication.update-=step;Debug.LogException(ex);}
finally{view.targetTexture=null;UnityEngine.Object.DestroyImmediate(aux);RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);}
};EditorApplication.update+=step;return new object[]{p.PointId,p.Motion.name,r.CurrentPointId,r.DecisionReason,folder};
