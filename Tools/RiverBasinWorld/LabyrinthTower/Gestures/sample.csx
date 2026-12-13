var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Raon.prefab");
var model=UnityEngine.Object.Instantiate(prefab);model.hideFlags=HideFlags.HideAndDontSave;
try{
var a=model.GetComponent<Animator>();model.SetActive(true);a.enabled=true;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
var ac=model.GetComponent<Animancer.AnimancerComponent>();
var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/ExternalAssets/AnimationOnly/Platform_Animation/Animation/00_Base/Stander@Idle.FBX").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
var state=ac.Play(idle);state.Time=0;ac.Evaluate(0);
var res=new System.Collections.Generic.List<string>();
int idx=0;
foreach(string name in new[]{"Wheel","Lift","Seal","Sight","Chest","WheelLow","WheelHigh"}){
var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/07.Animations/Player/Cloudspire/Cloudspire_"+name+".anim");
var motion=ac.Play(clip);
int frame=new int[]{10,10,11,13,15,10,10}[idx];
var hand=a.GetBoneTransform(HumanBodyBones.RightHand);
var middle=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
var foot=a.GetBoneTransform(HumanBodyBones.LeftFoot);
Vector3 origin=Vector3.zero;float slip=0,max=0;Vector3 last=Vector3.zero;
for(int f=0;f<=Mathf.RoundToInt(clip.length*30);f++){
clip.SampleAnimation(model,f/30f);
var palm=Vector3.Lerp(hand.position,middle.position,.55f);
if(f==0)origin=foot.position;
else max=Mathf.Max(max,(palm-last).magnitude);
last=palm;slip=Mathf.Max(slip,(foot.position-origin).magnitude);
if(f==frame||f==frame+6)res.Add(name+" "+palm.ToString("F3")+" foot "+foot.position.ToString("F3"));
}
res.Add("slip "+slip+" step "+max);idx++;}
return res;}finally{UnityEngine.Object.DestroyImmediate(model);}
