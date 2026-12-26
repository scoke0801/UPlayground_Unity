if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("편집 씬 확인");
var r=GameObject.Find("성채 생활 시설 일과").transform.Find("WorkShed");
var p=r.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>().Single(x=>x.PointId=="rb_district_WorkShed_0");
var tool=(Transform)new SerializedObject(p).FindProperty("_sceneProp").objectReferenceValue;
var output=new List<string>();
var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try{
var obj=(GameObject)UnityEngine.Object.Instantiate(r.GetComponentInChildren<Animator>().gameObject,preview);
var a=obj.GetComponent<Animator>();obj.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);a.Rebind();
var hand=a.GetBoneTransform(HumanBodyBones.RightHand);var left=a.GetBoneTransform(HumanBodyBones.LeftHand);
var h=((GameObject)UnityEngine.Object.Instantiate(tool.gameObject,preview)).transform;
h.SetPositionAndRotation(tool.localPosition,tool.localRotation);
var mesh=h.GetComponentInChildren<MeshFilter>();
var start=p.Motion.motionSet.motions.First().motionClip;
var loop=p.Motion.motionSet.motions.Last().motionClip;
var end=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/07.Animations/LivingWorld/NPC/LW_TimberRelease.anim");
if(start.name!="LW_TimberReach"||loop.name!="LW_TimberDoubleTap")throw new Exception("목재 모션 확인");
var wood=p.GetComponentsInChildren<MeshFilter>().First(x=>x.name.Contains("Crafting")&&x.name.Contains("LOD0"));
var body=new GameObject("목재 실측");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(body,preview);
body.transform.SetPositionAndRotation(p.transform.InverseTransformPoint(wood.transform.position),Quaternion.Inverse(p.transform.rotation)*wood.transform.rotation);
body.transform.localScale=wood.transform.lossyScale;
var col=body.AddComponent<MeshCollider>();col.sharedMesh=wood.sharedMesh;Physics.SyncTransforms();
var verts=mesh.sharedMesh.vertices;
Func<Vector3> bottom=()=>verts.Select(v=>mesh.transform.TransformPoint(v)).OrderBy(v=>v.y).First();
Func<Vector3,float> gap=v=>{RaycastHit hit;if(!col.Raycast(new Ray(v+Vector3.up,Vector3.down),out hit,2))throw new Exception("목재 밖 "+v);return v.y-hit.point.y;};
var initial=h.position;var rot=h.rotation;
start.SampleAnimation(obj,.8f);h.SetParent(hand,true);

var arm=a.GetBoneTransform(HumanBodyBones.RightLowerArm);
var mid=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
var head=a.GetBoneTransform(HumanBodyBones.Head);
var knuckles=new[]{hand,mid,a.GetBoneTransform(HumanBodyBones.RightIndexDistal),a.GetBoneTransform(HumanBodyBones.RightLittleDistal)};
foreach(var clip in new[]{start,loop,end}){
float angle=0,dist=10;int worst=0;
for(int i=0;i<=240;i++){
clip.SampleAnimation(obj,i/120f);
var bend=Vector3.Angle(hand.position-arm.position,mid.position-hand.position);
if(bend>angle){angle=bend;worst=i;}
foreach(var joint in knuckles)dist=Mathf.Min(dist,Vector3.Distance(joint.position,head.position));
}
if(angle>20f||dist<.30f)throw new Exception(clip.name+" 손목 또는 머리 근접 검사 실패 "+angle+"도 "+dist+"m");
output.Add(clip.name+" "+angle+"도 "+worst+"/120초 머리 본 최소 거리 "+dist);
}
foreach(int f in new[]{16,36}){
var min=10f;float rise=0;
for(int j=f*4-20;j<=f*4+20;j++){loop.SampleAnimation(obj,j/120f);var v=bottom();if(v.y<.74f)min=Mathf.Min(min,gap(v));}
loop.SampleAnimation(obj,(f-8)/30f);rise=bottom().y;
var finger=a.GetBoneTransform(HumanBodyBones.LeftMiddleDistal).position;
output.Add(f+" 망치 최저 간격 "+min+" 들어올린 높이 "+rise+" 왼손 끝마디 간격 "+gap(finger));
if(Mathf.Abs(min)>.006f||rise<.93f||Mathf.Abs(gap(finger))>.02f)throw new Exception(output.Last());
}
end.SampleAnimation(obj,1.2f);
output.Add("반환 "+Vector3.Distance(h.position,initial)+" "+Quaternion.Angle(h.rotation,rot));
if(Vector3.Distance(h.position,initial)>.001f||Quaternion.Angle(h.rotation,rot)>.1f)throw new Exception(output.Last());
}finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);}
return output;
