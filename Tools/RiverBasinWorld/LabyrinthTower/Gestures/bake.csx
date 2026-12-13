if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return "busy";
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Raon.prefab");
var model=UnityEngine.Object.Instantiate(prefab);model.hideFlags=HideFlags.HideAndDontSave;
try{
var a=model.GetComponent<Animator>();a.Rebind();
var ac=model.GetComponent<Animancer.AnimancerComponent>();
var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/ExternalAssets/AnimationOnly/Platform_Animation/Animation/00_Base/Stander@Idle.FBX").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
var state=ac.Play(idle);state.Time=0;ac.Evaluate(0);

string folder="Assets/07.Animations/Player/Cloudspire";
if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/07.Animations/Player","Cloudspire");
var bones=Enumerable.Range(0,(int)HumanBodyBones.LastBone).Select(i=>a.GetBoneTransform((HumanBodyBones)i)).ToArray();
var initial=bones.Select(b=>b?b.rotation:Quaternion.identity).ToArray();
var names=HumanTrait.MuscleName.Concat(new[]{"RootT.x","RootT.y","RootT.z","RootQ.x","RootQ.y","RootQ.z","RootQ.w"}).ToArray();
var rows=System.IO.File.ReadAllLines("Tools/RiverBasinWorld/LabyrinthTower/Gestures/poses.txt").Select(line=>line.Split(' '));
var report=new System.Collections.Generic.List<string>();
using(var h=new HumanPoseHandler(a.avatar,a.transform)){
foreach(var group in rows.GroupBy(row=>row[0])){
bool wheel=group.Key.StartsWith("Wheel"), lift=group.Key=="Lift";
var values=new System.Collections.Generic.List<float[]>();
foreach(var frame in group.GroupBy(row=>row[1])){
foreach(var row in frame){
int id=(int)(HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones),row[2]);
bones[id].rotation=new Quaternion(float.Parse(row[3]),float.Parse(row[4]),float.Parse(row[5]),float.Parse(row[6]))*initial[id];
}
var pose=new HumanPose();h.GetHumanPose(ref pose);
var v=pose.bodyPosition;var q=pose.bodyRotation;
var rowData=frame.First();
float weight=float.Parse(rowData[7]);
for(int i=0;i<pose.muscles.Length;i++){
if(!names[i].Contains("Stretched"))continue;
bool right=names[i].StartsWith("Right");
float hold=wheel||lift&&right?float.Parse(rowData[right?9:10]):weight;
pose.muscles[i]=.25f-hold*(wheel||lift&&right?.72f:.24f);
}
values.Add(pose.muscles.Concat(new[]{v.x,v.y,v.z,q.x,q.y,q.z,q.w}).ToArray());
}
string path=folder+"/Cloudspire_"+group.Key+".anim";
var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
bool fresh=!clip;
if(fresh)clip=new AnimationClip();
clip.name="Cloudspire_"+group.Key;clip.frameRate=30;
var bindings=new EditorCurveBinding[names.Length];var curves=new AnimationCurve[names.Length];
for(int i=0;i<names.Length;i++){
string property=names[i];
if(property.Contains("Stretched")||property.Contains("Spread")){
var parts=property.Split(' ');
property=parts[0]+"Hand."+parts[1]+"."+string.Join(" ",parts.Skip(2).ToArray());}
bindings[i]=EditorCurveBinding.FloatCurve("",typeof(Animator),property);
var curve=new AnimationCurve(values.Select((v,f)=>new Keyframe(f/30f,v[i])).ToArray());
for(int j=0;j<curve.length;j++)curve.SmoothTangents(j,0);
curves[i]=curve;}
AnimationUtility.SetEditorCurves(clip,bindings,curves);
var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,settings);clip.EnsureQuaternionContinuity();
if(fresh)AssetDatabase.CreateAsset(clip,path);
EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
if(wheel||lift){
var asset=AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/10.Datas/Environment/Cloudspire_"+group.Key+".asset");
if(asset){
var so=new SerializedObject(asset);
int contact=so.FindProperty("contactFrame").intValue;
var frames=group.GroupBy(row=>row[1]).Select(g=>g.First()).ToArray();
int finish=System.Array.FindIndex(frames,row=>float.Parse(row[8])>=1f);
if(finish<=contact)throw new System.Exception(group.Key);
foreach(string key in new[]{"drive","rightHold","leftHold"}){
int col=key=="drive"?8:key=="rightHold"?9:10;
int first=col==8?contact:0,last=col==8?finish:frames.Length-1;
var curve=new AnimationCurve();
for(int j=first;j<=last;j++){
float value=lift&&col==10?0:float.Parse(frames[j][col]);
curve.AddKey(new Keyframe((j-first)/clip.frameRate,value));
}
for(int j=0;j<curve.length;j++)AnimationUtility.SetKeyLeftTangentMode(curve,j,AnimationUtility.TangentMode.ClampedAuto);
for(int j=0;j<curve.length;j++)AnimationUtility.SetKeyRightTangentMode(curve,j,AnimationUtility.TangentMode.ClampedAuto);
so.FindProperty(key).animationCurveValue=curve;}
Vector3 grip=lift?new Vector3(0,-.19f,.265f):group.Key=="Wheel"?new Vector3(.215f,-.18f,0):new Vector3(0,-.18f,group.Key=="WheelLow"?-.215f:.215f);
so.FindProperty("rightGrip").vector3Value=grip;
so.FindProperty("leftGrip").vector3Value=lift?Vector3.zero:new Vector3(-grip.x,grip.y,-grip.z);
so.ApplyModifiedProperties();AssetDatabase.SaveAssetIfDirty(asset);
}}
report.Add(group.Key+" "+clip.humanMotion+" "+clip.length+" max "+values.Max(v=>v.Max(x=>Mathf.Abs(x))));
}}
return report;
}finally{UnityEngine.Object.DestroyImmediate(model);}
