var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
if(root.Find(title)||s.isDirty)throw new Exception("중복·미저장 확인");
Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
try{
var work=new GameObject(title);Undo.RegisterCreatedObjectUndo(work,title);work.transform.SetParent(root);
var yard=work.transform;yard.position=new Vector3(2456,59.52f,1721);yard.rotation=Quaternion.Euler(0,90,0);
Func<string,Transform,GameObject> place=(file,parent)=>{
var asset=AssetDatabase.LoadAssetAtPath<GameObject>(file);
if(!asset)throw new Exception(file);
UPlayGround.Tool.Editor.Map.CitadelAssetAudit.CheckSource(file);
var o=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);Undo.RegisterCreatedObjectUndo(o,title);return o;};
var house=place(dir+"CitadelWeighHouse.prefab",yard);
var old=root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="CargoCrate").ToArray();
if(old.Length!=7)throw new Exception("기존 상자 재확인");
foreach(var t in old){
if(t.childCount!=0||t.GetComponents<Component>().Length!=4||AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(t.GetComponent<MeshFilter>().sharedMesh))!="5009e73677d8d3f429ad7a071dff832e")throw new Exception(t.name);
if(t.gameObject.activeSelf){
var x=place(craft+"LakeCraft_Crate.prefab",t.parent).transform;
var b=t.GetComponent<MeshRenderer>().bounds;
var m=x.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
x.rotation=t.rotation;x.localScale=Vector3.one*Mathf.Min(1.22f,b.size.y/m.size.y);
x.position=new Vector3(b.center.x,b.min.y,b.center.z)-x.TransformVector(new Vector3(m.center.x,m.min.y,m.center.z));
PrefabUtility.RecordPrefabInstancePropertyModifications(x);}
Undo.DestroyObjectImmediate(t.gameObject);}
Action<string,float,float,float,float> prop=(key,x,z,yaw,width)=>{
var path=key.StartsWith("Lake")?craft+key+".prefab":AssetDatabase.GetAllAssetPaths().First(a=>a.StartsWith("Assets/ExternalAssets/Environment/")&&a.EndsWith("/"+key+".prefab"));
var item=place(path,yard);var t=item.transform;
var rs=item.GetComponentsInChildren<MeshRenderer>();
Func<Bounds> bounds=()=>rs.Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
var size=bounds().size;t.localScale*=width/Mathf.Max(size.x,size.y,size.z);t.localRotation=Quaternion.Euler(0,yaw,0);
var b0=bounds();var p=yard.TransformPoint(x,0,z);
var hit=Physics.RaycastAll(p+Vector3.up*5,Vector3.down,10).First(h=>h.collider is TerrainCollider);
t.position+=hit.point-new Vector3(b0.center.x,b0.min.y+.025f,b0.center.z);
if(!item.GetComponentInChildren<Collider>()){var box=Undo.AddComponent<BoxCollider>(item);var mf=rs[0].GetComponent<MeshFilter>();box.center=t.InverseTransformPoint(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));box.size=mf.sharedMesh.bounds.size;}
PrefabUtility.RecordPrefabInstancePropertyModifications(t);};
prop("LakeCraft_Crate",-3.32f,-1.14f,8,.98f);
prop("LakeCraft_Box",-3.45f,-2.14f,-6,.72f);
prop("TGV_Sack_01A",-3.16f,-3,22,.75f);
prop("TGV_Sack_02A",-3.84f,-3.1f,73,.57f);
prop("LakeCraft_Barrel",3.05f,-1.42f,15,.88f);
prop("LakeCraft_Bucket",3.1f,-2.38f,-25,.48f);
prop("PF_Farm_Basket_01",3.76f,-1.94f,26,.58f);
Physics.SyncTransforms();Undo.CollapseUndoOperations(undo);return new{house.transform.position,house.transform.eulerAngles,yard.childCount};
}catch{Undo.RevertAllDownToGroup(undo);throw;}
