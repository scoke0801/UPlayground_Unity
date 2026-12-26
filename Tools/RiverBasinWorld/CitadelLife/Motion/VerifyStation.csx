// 작업점 주민 복제본에서 자세 경계 및 식탁의 낮은 시선과 발 위치를 비교한다.
if(EditorApplication.isPlayingOrWillChangePlaymode||s.isDirty)throw new Exception("깨끗한 편집 씬 확인");
var root=GameObject.Find("성채 생활 시설 일과").transform;
var output=new List<string>();
var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
try{
foreach(var key in new[]{"CourtHomes","TeaGarden","WashCourt","WatchGarden","MarketArcade","WorkShed"}){
var r=root.Find(key);
var src=r.GetComponentInChildren<Animator>();
var obj=(GameObject)UnityEngine.Object.Instantiate(src.gameObject,preview);
var a=obj.GetComponent<Animator>();
obj.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
a.Rebind();
var bones=a.GetComponentsInChildren<Transform>();
foreach(var p in r.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>()){
if(p.HasSceneProp)continue;
var set=p.Motion.motionSet;
var first=set.motions.First().motionClip;var last=set.motions.Last().motionClip;
first.SampleAnimation(obj,0);
var positions=bones.Select(t=>t.position).ToArray();
last.SampleAnimation(obj,last.length);
float gap=bones.Select((t,i)=>Vector3.Distance(t.position,positions[i])).Max();
if(gap>.005f)throw new Exception(p.PointId+" 반복 경계 "+gap);
output.Add(p.PointId+" "+p.Motion.name+" "+gap.ToString("F5"));
if(!first.name.StartsWith("LW_CheckLow")&&!first.name.StartsWith("LW_ReadSurface"))continue;
var original=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("2df17a3981d2b4b4eb9c47d7568e8f28")).OfType<AnimationClip>().Single(c=>c.name=="Dialogue_10");
var l=a.GetBoneTransform(HumanBodyBones.LeftFoot);var right=a.GetBoneTransform(HumanBodyBones.RightFoot);
float drift=0;
for(int k=0;k<=150;k++){
original.SampleAnimation(obj,k/30f);var leftPos=l.position;var rightPos=right.position;
first.SampleAnimation(obj,k/30f);drift=Mathf.Max(drift,Mathf.Max(Vector3.Distance(leftPos,l.position),Vector3.Distance(rightPos,right.position)));
}
output.Add(key+" 원본과 발 위치 최대 차이 "+drift.ToString("F4")+"m");
}
}
}finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);}
return output;
