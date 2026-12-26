// 구매한 작업 준비·두 번 두드리기·정리 모션을 같은 작업 자세로 이어 붙인다.
if(EditorApplication.isPlayingOrWillChangePlaymode||s.isDirty)throw new Exception("편집 씬 확인");
Func<string,AnimationClip> clipFor=id=>AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(id)).OfType<AnimationClip>().Single(x=>!x.name.StartsWith("__"));
var enter=clipFor("a57af6a1ba1052744a29a4b9682c9d85");
var work=clipFor("b2fd50e3e311cb04e8dd45ef69c1eac9");
var leave=clipFor("4c06cf8599e51ae46b082ea51acf0c77");
var output=new List<string>();
var clips=new List<AnimationClip>();
foreach(var src in new[]{enter,work,leave}){
var clip=UnityEngine.Object.Instantiate(src);clip.hideFlags=HideFlags.None;
clip.name="LW_Timber"+(src==work?"DoubleTap":src==enter?"Reach":"Release");
var bindings=AnimationUtility.GetCurveBindings(work);
var curves=new List<AnimationCurve>();
foreach(var b in bindings){
var source=AnimationUtility.GetEditorCurve(src,b);
var hit=AnimationUtility.GetEditorCurve(work,b);
var prop=b.propertyName;
var curve=new AnimationCurve();
for(int f=0;f<=60;f++){
float t=f/30f;
float phase=src==leave?60-f:f;
float frame=t*28;
float strike=hit.Evaluate(.5f);
float v;
if(src==work){
v=hit.Evaluate(frame/30f);
// 두 번째 타격도 같은 면에 닿게 오른손과 팔뚝의 각도를 맞춘다.
if(prop.StartsWith("Right Hand ")||prop.StartsWith("Right Forearm "))
v=Mathf.Lerp(v,strike,Mathf.SmoothStep(0,1,1-Mathf.Abs(frame-33)/5));
}else{
var u=Mathf.Clamp01(phase/22f);
float reach=source.Evaluate(src==enter?u:1-u);
float close=Mathf.SmoothStep(0,1,(phase-6)/15f);
v=Mathf.Lerp(reach,strike,close);
if(prop.StartsWith("RightHand.")&&prop.EndsWith("Stretched"))
v=Mathf.Lerp(v,.12f,Mathf.SmoothStep(0,1,phase/14f)*Mathf.SmoothStep(0,1,(26-phase)/6f));
v=Mathf.Lerp(v,hit.Evaluate(0),Mathf.SmoothStep(0,1,(phase-29)/29f));
}
if(prop=="Left Forearm Stretch")v-=.083f;
// 타격 직후 손목이 바깥쪽 끝 범위를 넘지 않도록 큰 편위만 부드럽게 줄인다.
if(prop=="Right Hand In-Out"){
float ratio=Mathf.Clamp01((v-.20f)/.91f);
v-=.49f*ratio*ratio*(3-2*ratio);
}
curve.AddKey(t,v);
}
for(int i=1;i<60;i++)curve.SmoothTangents(i,0);
curves.Add(curve);
}
clip.ClearCurves();
AnimationUtility.SetEditorCurves(clip,bindings,curves.ToArray());
var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=src==work;settings.startTime=0;settings.stopTime=2;
// 물리 이동은 KCC가 담당한다. 손을 뻗을 때 몸통이 앞으로 따라가는 변위는 자세에 남긴다.
settings.keepOriginalPositionXZ=true;settings.loopBlendPositionXZ=true;
AnimationUtility.SetAnimationClipSettings(clip,settings);
if(!clip.humanMotion||Math.Abs(clip.length-2)>.001f)throw new Exception(clip.name+" "+clip.length);
clips.Add(clip);
}
var dir="Assets/07.Animations/LivingWorld/NPC/";
var folder="Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/";
foreach(var clip in clips){
var path=dir+clip.name+".anim";
if(System.IO.File.Exists(path))throw new Exception(path);
AssetDatabase.CreateAsset(clip,path);
output.Add(path+" "+AssetDatabase.AssetPathToGUID(path));
}
foreach(bool end in new[]{false,true}){
var template=AssetDatabase.LoadAssetAtPath<UPlayGround.Animation.MotionSetAsset>(folder+(end?"LW_RepairEnd_P09R3":"LW_Repair_P09R3")+".asset");
var so=UnityEngine.Object.Instantiate(template);
so.name=end?"LW_TimberEnd":"LW_TimberRepair";
so.motionSet.motionSetName=so.name;
int i=end?2:0;
foreach(var m in so.motionSet.motions)m.motionClip=clips[i++];
var path=folder+so.name+".asset";
if(System.IO.File.Exists(path))throw new Exception(path);
AssetDatabase.CreateAsset(so,path);
output.Add(path+" "+AssetDatabase.AssetPathToGUID(path));
}
return output;
