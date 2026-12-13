var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Raon.prefab");
var model=UnityEngine.Object.Instantiate(prefab);model.hideFlags=HideFlags.HideAndDontSave;
try{
var a=model.GetComponent<Animator>();a.Rebind();
var ac=model.GetComponent<Animancer.AnimancerComponent>();
var idle=AssetDatabase.LoadAllAssetsAtPath("Assets/ExternalAssets/AnimationOnly/Platform_Animation/Animation/00_Base/Stander@Idle.FBX").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
var state=ac.Play(idle);state.Time=0;ac.Evaluate(0);
var lines=new System.Collections.Generic.List<string>();
for(int i=0;i<(int)HumanBodyBones.LastBone;i++){
var id=(HumanBodyBones)i;var b=a.GetBoneTransform(id);if(!b)continue;
var par=b.parent;while(par&&par!=a.transform&&!Enumerable.Range(0,(int)HumanBodyBones.LastBone).Any(j=>a.GetBoneTransform((HumanBodyBones)j)==par))par=par.parent;
var pos=b.position;var q=b.rotation;
lines.Add(string.Join(" ",id,par==a.transform?"Root":((HumanBodyBones)Enumerable.Range(0,(int)HumanBodyBones.LastBone).First(j=>a.GetBoneTransform((HumanBodyBones)j)==par)).ToString(),pos.x,pos.y,pos.z,q.x,q.y,q.z,q.w));}
System.IO.Directory.CreateDirectory("Tools/RiverBasinWorld/LabyrinthTower/Gestures");
System.IO.File.WriteAllLines("Tools/RiverBasinWorld/LabyrinthTower/Gestures/RaonIdle.txt",lines);
return lines.Take(20).ToArray();}finally{UnityEngine.Object.DestroyImmediate(model);}
