var folder="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/";
var file=folder+"CatchRack.prefab";
var go=PrefabUtility.LoadPrefabContents(file);
try{
foreach(var m in go.GetComponentsInChildren<MeshFilter>()){
var path=folder+m.name+".asset";
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
if(!mesh){
mesh=UnityEngine.Object.Instantiate(m.sharedMesh);mesh.name=m.name;
AssetDatabase.CreateAsset(mesh,path);}
m.sharedMesh=mesh;}
PrefabUtility.SaveAsPrefabAsset(go,file);
}finally{PrefabUtility.UnloadPrefabContents(go);}
return AssetDatabase.GetDependencies(file).Where(s=>s.Contains("Catch")).ToArray();
