var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var yard=root.Find(title);var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Supply.mat");
var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Fittings.fbx");
var cubes=root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&f.sharedMesh.name=="Cube").ToArray();
if(cubes.Length!=5||!model)throw new Exception("교체 수 확인 "+cubes.Length);
Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
try{
var log=new List<string>();
foreach(var f in cubes){
var mesh=model.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name==(f.name.Contains("발판")?"PlankDeck":"WeaponPeg")).sharedMesh;
var mr=f.GetComponent<MeshRenderer>();var b=mr.bounds;
Undo.RecordObject(f,"판재와 걸이 교체");Undo.RecordObject(mr,"목재와 철물");
f.sharedMesh=mesh;mr.sharedMaterials=new[]{mat};
PrefabUtility.RecordPrefabInstancePropertyModifications(f);PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
log.Add(f.name+" "+f.transform.lossyScale+" "+f.transform.position+" "+mr.bounds);
if((mr.bounds.size-b.size).magnitude>.03f)throw new Exception(f.name+" "+mr.bounds+" "+b);}
Undo.CollapseUndoOperations(undo);return log.ToArray();
}catch{Undo.RevertAllDownToGroup(undo);throw;}
