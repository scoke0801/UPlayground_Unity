var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
// 요청된 지역만 반입하고 원본 표식과 새 표식의 위치가 일치할 때 교체한다.
var supply=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CitadelSupply/Supply.mat");
var lime=AssetDatabase.LoadAssetAtPath<Material>("Assets/08.Models/Environment/CitadelGuildHall/Materials/Guild_Plaster.mat");
if(!supply||!lime)throw new Exception("재질 확인");
var log=new List<string>();
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
foreach(var key in selection){
bool garden=gardenKeys.Contains(key);
var site=garden?court:sites.Find(key+" 부지");
var old=garden?site.Cast<Transform>().FirstOrDefault(t=>t.name=="Prop_Pavilion"&&Mathf.Abs(t.position.x-(key=="TeaGarden"?2376:2400))<.2f):site.Find("RB_CitadelFacility_"+key);
var name="Citadel"+key;var path=dir+name+".prefab";
if(!old&&site.Find(name))continue;
if(!old||site.Find(name)||old.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)throw new Exception(key+" 원본 확인");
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
t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=t.name.StartsWith("Lime_")?lime:supply;}
for(int i=0;i<3;i++){
var rs=go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.EndsWith("_LOD"+i)).ToArray();
if(rs.Length==0)throw new Exception(key+" LOD 확인");
levels.Add(new LOD(new[]{.32f,.115f,.007f}[i],rs));
stats.Add(rs.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3));}
group.SetLODs(levels.ToArray());group.RecalculateBounds();
if(!go.GetComponentInChildren<MeshCollider>()||!go.transform.Find("Entry"))throw new Exception(key+" 진입 또는 충돌 확인");
var prefab=PrefabUtility.SaveAsPrefabAsset(go,path);
var item=(GameObject)PrefabUtility.InstantiatePrefab(prefab,site);
Undo.RegisterCreatedObjectUndo(item,"생활 시설 교체");
var a=item.transform;a.SetPositionAndRotation(old.position,old.rotation);
if(!garden)foreach(var marker in old.GetComponentsInChildren<Transform>().Where(x=>x.name=="Entry"||x.name.StartsWith("Prisoner_")||x.name=="YardPoint"||x.name=="GuardPoint")){
var dest=a.Find(marker.name);if(!dest||Vector3.Distance(marker.position,dest.position)>.05f)throw new Exception(key+" "+marker.name+" "+marker.position+" "+(dest?dest.position.ToString():"없음"));}
PrefabUtility.RecordPrefabInstancePropertyModifications(a);
log.Add(key+" "+string.Join("/",stats.Select(x=>x.ToString()).ToArray()));Undo.DestroyObjectImmediate(old.gameObject);
}finally{UnityEngine.Object.DestroyImmediate(go);}}
Physics.SyncTransforms();Undo.CollapseUndoOperations(g);return log.ToArray();
}catch{Undo.RevertAllDownToGroup(g);throw;}
