var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var granarySite=gran;
Func<string,Vector3,object> renew=(key,anchor)=>{
var site=granarySite.parent.Find(key+" 부지");
var file=dir+key+".fbx";
AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var path=dir+"Citadel"+key+".prefab";
var old=site.Find("RB_CitadelFacility_"+key);
if(!old&&site.Find("Citadel"+key))return key+" 적용됨";
if(!old||site.Find("Citadel"+key))throw new Exception("교체 상태 확인");
var mats=new[]{AssetDatabase.LoadAssetAtPath<Material>(dir+"Supply.mat"),AssetDatabase.LoadAssetAtPath<Material>("Assets/08.Models/Environment/CitadelGuildHall/Materials/Guild_Plaster.mat")};
if(mats.Any(x=>!x))throw new Exception("재질 확인");
var go=new GameObject("Citadel"+key);
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
var group=go.AddComponent<LODGroup>();var levels=new List<LOD>();
foreach(Transform t in model.transform.Cast<Transform>().OrderBy(x=>x.name)){
var child=new GameObject(t.name);var a=child.transform;a.SetParent(go.transform,false);a.localPosition=t.localPosition;a.localRotation=t.localRotation;a.localScale=t.localScale;
if(t.name=="Entry")continue;
var mesh=t.GetComponent<MeshFilter>().sharedMesh;
if(t.name=="COL_"+key){child.AddComponent<MeshCollider>().sharedMesh=mesh;continue;}
if(mesh.subMeshCount!=2||!t.name.StartsWith("VIS_"+key+"_LOD"))throw new Exception(t.name+" "+mesh.subMeshCount);
child.AddComponent<MeshFilter>().sharedMesh=mesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=mats;
levels.Add(new LOD(new[]{.35f,.13f,.008f}[levels.Count],new Renderer[]{r}));}
if(levels.Count!=3||!go.GetComponentInChildren<MeshCollider>())throw new Exception("구성 확인");
group.SetLODs(levels.ToArray());group.RecalculateBounds();
var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);
var placed=(GameObject)PrefabUtility.InstantiatePrefab(prefab,site);Undo.RegisterCreatedObjectUndo(placed,"생활 시설 교체");
var b=placed.transform;
if(b.Find("Entry").localPosition.z<0)b.localRotation=Quaternion.Euler(0,180,0);
var entry=site.InverseTransformPoint(b.Find("Entry").position);
if(Vector3.Distance(entry,anchor)>.1f)throw new Exception("입구 "+entry);
PrefabUtility.RecordPrefabInstancePropertyModifications(b);
Undo.DestroyObjectImmediate(old.gameObject);
Physics.SyncTransforms();Undo.CollapseUndoOperations(g);return new{entry,b.eulerAngles,placed.GetComponentInChildren<MeshCollider>().bounds};
}catch{Undo.RevertAllDownToGroup(g);throw;}finally{UnityEngine.Object.DestroyImmediate(go);}};
return new[]{renew("GuardPost",new Vector3(.50f,.02f,1.82f)),renew("Warehouse",new Vector3(2.45f,.02f,1.90f))};
