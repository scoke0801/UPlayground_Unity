if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return "busy";
string path=AssetDatabase.GUIDToAssetPath("503eccf6ebaffaf44bb044bc97b7833d");
var type=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/02.Scripts/GameActor/Component/Player/PlayerGestureGrip.cs").GetClass();
var prefab=PrefabUtility.LoadPrefabContents(path);
try{
var model=prefab.GetComponentInChildren<Animator>(true);
var grip=model.GetComponent(type) as Behaviour;
if(!grip)grip=model.gameObject.AddComponent(type) as Behaviour;
var so=new SerializedObject(grip);
foreach(var side in new[]{"L","R"}){
var root=model.GetComponentsInChildren<Transform>(true).Single(x=>x.name=="Slleve00_"+side);
var edge=root.Find("Slleve01_"+side);
if(!edge)throw new System.Exception(side);
var field=side=="L"?"_left":"_right";
so.FindProperty(field+"Cuff").objectReferenceValue=root;
so.FindProperty(field+"Edge").objectReferenceValue=edge;
}
so.ApplyModifiedPropertiesWithoutUndo();
grip.enabled=false;
bool saved;PrefabUtility.SaveAsPrefabAsset(prefab,path,out saved);
return new{path,saved};}finally{PrefabUtility.UnloadPrefabContents(prefab);}
