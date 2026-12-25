var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
var targets=root.GetComponentsInChildren<Transform>().Where(a=>new[]{"Deco_Well","Castle_Tower_Corner","House_Tile_D_Explore"}.Contains(a.name)).ToArray();var supply=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CitadelSupply/Supply.mat");
var lime=AssetDatabase.LoadAssetAtPath<Material>("Assets/08.Models/Environment/CitadelGuildHall/Materials/Guild_Plaster.mat");
if(!supply||!lime)throw new Exception("재질 확인");
var log=new List<string>();
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{

var names=new[]{"CourtyardWell","OuterHome","CornerTower"};
var original=new[]{"Deco_Well","House_Tile_D_Explore","Castle_Tower_Corner"};
foreach(var key in names){
var matches=targets.Where(r=>r&&r.name==original[Array.IndexOf(names,key)]).ToArray();
if(matches.Length==0)continue;
if(matches.Length!=new[]{3,1,4}[Array.IndexOf(names,key)])throw new Exception(key+" 수량 확인");
var name="Citadel"+key;var path=dir+name+".prefab";
var file=dir+key+".fbx";AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var go=new GameObject(name);
try{
var group=go.AddComponent<LODGroup>();var levels=new List<LOD>();
var stats=new List<int>();
foreach(Transform source in model.transform){
var t=new GameObject(source.name).transform;t.SetParent(go.transform,false);
t.localPosition=source.localPosition;t.localRotation=source.localRotation;t.localScale=source.localScale;
var filter=source.GetComponent<MeshFilter>();if(!filter)continue;
var mesh=filter.sharedMesh;
if(t.name=="COL_"+key){t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;continue;}
if(mesh.subMeshCount!=1||!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))throw new Exception(t.name+" 재질 또는 UV");
t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=t.name.StartsWith("Lime_")?lime:t.name.StartsWith("Stone_")?AssetDatabase.LoadAssetAtPath<Material>("Assets/03.Prefabs/Environment/WorldCities/StonegateEast/StonegateEast.mat"):supply;}
for(int i=0;i<3;i++){
var rs=go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.EndsWith("_LOD"+i)).ToArray();
if(rs.Length==0)throw new Exception(key+" LOD 확인");
levels.Add(new LOD(new[]{.32f,.115f,.007f}[i],rs));
stats.Add(rs.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3));}
group.SetLODs(levels.ToArray());group.RecalculateBounds();
if(!go.GetComponentInChildren<MeshCollider>()||!go.transform.Find("Entry"))throw new Exception(key+" 진입 또는 충돌 확인");
var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);

foreach(var old in matches){
if(!PrefabUtility.IsOutermostPrefabInstanceRoot(old.gameObject)||old.GetComponentsInChildren<MonoBehaviour>(true).Any(m=>m.GetType().Name!="UniversalAdditionalLightData"))throw new Exception(key+" 참조 확인");
var item=(GameObject)PrefabUtility.InstantiatePrefab(prefab,old.parent);
Undo.RegisterCreatedObjectUndo(item,"생활 시설 교체");
var a=item.transform;a.SetPositionAndRotation(old.position,old.rotation);a.localScale=old.localScale;
PrefabUtility.RecordPrefabInstancePropertyModifications(a);
if(key=="OuterHome"){
var lamps=yard.Find("CitadelWeighHouse/검량소 야간 조명");
var pair=UnityEngine.Object.Instantiate(lamps,a,false);pair.name="농가 처마등";pair.localPosition=Vector3.zero;pair.localRotation=Quaternion.identity;pair.localScale=Vector3.one;
int i=0;foreach(Transform lamp in pair){lamp.localPosition=new Vector3(i++==0?-.52f:2.46f,4.25f,3.41f);lamp.localRotation=Quaternion.identity;}}
log.Add(key+" "+a.position);
Undo.DestroyObjectImmediate(old.gameObject);}
}finally{UnityEngine.Object.DestroyImmediate(go);}}
Physics.SyncTransforms();Undo.CollapseUndoOperations(g);return string.Join("/",log.ToArray());
}catch{Undo.RevertAllDownToGroup(g);throw;}
