if(EditorApplication.isPlayingOrWillChangePlaymode)return "busy";
var binding=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/02.Scripts/GameActor/Component/Player/PlayerGestureGrip.cs").GetClass();
var rows=new System.Collections.Generic.List<string>{"model,clip,samples,beforeMM,afterMM,maxMM,footMM,turns,plantedFeetMM,faceToHubMM,penetratingVertices,mesh,peakCount"};
var report=new System.Collections.Generic.List<string>();
foreach(var file in System.IO.Directory.GetFiles("Assets/03.Prefabs/Actor/Player/Models","PlayerModel_*.prefab")){
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var model=UnityEngine.Object.Instantiate(prefab);model.hideFlags=HideFlags.HideAndDontSave;
try{
var a=model.GetComponentInChildren<Animator>(true);
if(!a||!a.isHuman){report.Add(model.name+" no human");continue;}
model.SetActive(true);a.enabled=true;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
var hand=a.GetBoneTransform(HumanBodyBones.RightHand);var finger=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
var skin=new Mesh();var renderers=model.GetComponentsInChildren<SkinnedMeshRenderer>().Where(x=>x.enabled&&x.sharedMesh).ToArray();
var pivot=new GameObject("GripProbe"){hideFlags=HideFlags.HideAndDontSave};
try{
var ac=a.GetComponent<Animancer.AnimancerComponent>();
if(!ac)ac=a.gameObject.AddComponent<Animancer.AnimancerComponent>();
var component=a.GetComponent(binding)??a.gameObject.AddComponent(binding);
var step=binding.GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
var lh=a.GetBoneTransform(HumanBodyBones.LeftHand);var lf=a.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
var other=a.GetBoneTransform(HumanBodyBones.RightFoot);var head=a.GetBoneTransform(HumanBodyBones.Head);var foot=a.GetBoneTransform(HumanBodyBones.LeftFoot);
foreach(string key in new[]{"WheelLow","Wheel","WheelHigh","Lift","Seal","Chest","Sight"}){
var asset=AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/10.Datas/Environment/Cloudspire_"+key+".asset");
var so=new SerializedObject(asset);
var clip=(AnimationClip)so.FindProperty("clip").objectReferenceValue;
bool rotating=key.StartsWith("Wheel")||key=="Lift";
bool lift=key=="Lift";
int total=0,peak=0;string meshName="-";var motion=ac.Play(clip);
var drive=so.FindProperty("drive").animationCurveValue;
var rw=so.FindProperty("rightHold").animationCurveValue;
var lw=so.FindProperty("leftHold").animationCurveValue;
var right=so.FindProperty("rightGrip").vector3Value;var left=so.FindProperty("leftGrip").vector3Value;
int contact=so.FindProperty("contactFrame").intValue;
pivot.transform.position=new Vector3(0,lift?.91f:1.27f,so.FindProperty("standOff").floatValue);
binding.GetMethod("Bind").Invoke(component,new object[]{a,pivot.transform,asset,motion});
float error=0,prior=0,max=0,slip=0,prev=0;
int count=0,turns=0;bool moving=false;
Vector3 origin=Vector3.zero,pl=Vector3.zero,pr=Vector3.zero;float drift=0,clear=10000;
for(int f=0;f<=Mathf.RoundToInt(clip.length*30);f++){
float time=f/30f;motion.Time=time;clip.SampleAnimation(a.gameObject,time);
if(f==0)origin=foot.position;
slip=Mathf.Max(slip,Vector3.Distance(origin,foot.position));
float dr=0,dl=0;Vector3 r=Vector3.zero,l=Vector3.zero;if(rotating){
float progress=drive.Evaluate((f-contact)/30f);
if(progress<prev-.0001f)throw new System.Exception("reverse "+key);
if(progress>prev+.0001f&&!moving)turns++;
moving=progress>prev+.0001f;prev=progress;
float angle=lift?-65*progress:(key=="WheelLow"?0:key=="Wheel"?120:240)+120*progress;
pivot.transform.rotation=Quaternion.AngleAxis(angle,Vector3.forward)*Quaternion.LookRotation(Vector3.up,Vector3.forward);
r=pivot.transform.TransformPoint(right);l=pivot.transform.TransformPoint(left);
dr=Vector3.Distance(r,Vector3.Lerp(hand.position,finger.position,.55f));
dl=Vector3.Distance(l,Vector3.Lerp(lh.position,lf.position,.55f));
}step.Invoke(component,null);if(f==contact){pl=foot.position;pr=other.position;}if(f>=contact)drift=Mathf.Max(drift,Mathf.Max(Vector3.Distance(pl,foot.position),Vector3.Distance(pr,other.position)));if(!rotating)continue;clear=Mathf.Min(clear,Vector3.Distance(head.position,pivot.transform.position+Vector3.back*.12f));
if(f>=10&&f<=(lift?45:58)&&(f-10)%5==0){
Vector3 palmR=Vector3.Lerp(hand.position,finger.position,.55f),palmL=Vector3.Lerp(lh.position,lf.position,.55f);
var inv=pivot.transform.worldToLocalMatrix;
foreach(var sm in renderers){
sm.BakeMesh(skin);
var world=sm.localToWorldMatrix;
int hits=0;
foreach(var vertex in skin.vertices){
var pt=world.MultiplyPoint3x4(vertex);
var off=inv.MultiplyPoint3x4(pt);
if(off.y<-.27f||off.y>.10f)continue;
float radius=Mathf.Sqrt(off.x*off.x+off.z*off.z);
bool hub=radius<(lift?.12f:.15f)&&off.y>=-(lift?.10f:.12f);
bool rim=Mathf.Abs(radius-(lift?.38f:.48f))<(lift?.05f:.058f)&&Mathf.Abs(off.y)<.04f;
float radial=lift?.265f:.215f;
bool post=Mathf.Min(Mathf.Abs(off.x),Mathf.Abs(off.z))<.032f&&Mathf.Abs(radius-radial)<.032f&&off.y>-.227f;
bool spoke=radius<(lift?.36f:.48f)&&Mathf.Min(Mathf.Abs(off.x),Mathf.Abs(off.z))<.04f&&Mathf.Abs(off.y)<.04f;
if(!(hub||rim||post||spoke))continue;
if((pt-palmR).sqrMagnitude<.01f||(pt-palmL).sqrMagnitude<.01f)continue;
hits++;
}
total+=hits;if(hits>peak){peak=hits;meshName=sm.name;}
}
}
if(rw.Evaluate(time)>.999f){var e=Vector3.Distance(r,Vector3.Lerp(hand.position,finger.position,.55f));max=Mathf.Max(max,e);error+=e;prior+=dr;count++;}
if(lw.Evaluate(time)>.999f){var e=Vector3.Distance(l,Vector3.Lerp(lh.position,lf.position,.55f));max=Mathf.Max(max,e);error+=e;prior+=dl;count++;}
}
binding.GetMethod("Unbind").Invoke(component,null);
var line=string.Format("{0},{1},{2},{3:F1},{4:F1},{5:F1},{6:F3},{7}",prefab.name,key,count,1000*prior/Mathf.Max(1,count),1000*error/Mathf.Max(1,count),1000*max,1000*slip,turns);
line+=","+(1000*drift).ToString("F3")+","+(rotating?(1000*clear).ToString("F1"):"");rows.Add(line+","+total+","+meshName+","+peak);if(key=="Wheel"||key=="Lift")report.Add(line);
}
}finally{UnityEngine.Object.DestroyImmediate(pivot);UnityEngine.Object.DestroyImmediate(skin);}
}finally{UnityEngine.Object.DestroyImmediate(model);}}
System.IO.File.WriteAllLines("docs/work-status/river-basin-labyrinth-tower-evidence/grip-final.csv",rows);
return rows.Count;
