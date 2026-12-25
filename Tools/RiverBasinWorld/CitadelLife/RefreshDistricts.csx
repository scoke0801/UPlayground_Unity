var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
var parent=root.Find("생활권 보행");
if(!parent){parent=new GameObject("생활권 보행").transform;parent.SetParent(root);Undo.RegisterCreatedObjectUndo(parent.gameObject,"생활권 보행");}
var temp=new List<GameObject>();var report=new List<string>();
try{
foreach(var key in keys.Concat(gardenKeys)){
var t=gardenKeys.Contains(key)?court.Find("Citadel"+key):sites.Find(key+" 부지");
var roof=new GameObject("지붕 보행 제외");temp.Add(roof);
var bounds=t.Find("Citadel"+key+"/COL_"+key)??t.Find("COL_"+key);
var b=bounds.GetComponent<Collider>().bounds;
roof.transform.position=new Vector3(b.center.x,t.position.y+5,b.center.z);
var vol=roof.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();vol.area=1;vol.center=Vector3.zero;vol.size=new Vector3(b.size.x+1,5.8f,b.size.z+1);}
// 외성 농가의 지붕과 망루 상부를 보행 후보에서 제외한다.
foreach(var block in root.GetComponentsInChildren<Transform>().Where(o=>o.name=="CitadelOuterHome"||o.name=="CitadelCornerTower")){
var volGO=new GameObject("상부 보행 제외");temp.Add(volGO);
var home=block.name=="CitadelOuterHome";
volGO.transform.SetPositionAndRotation(block.position+Vector3.up*(home?4.7f:7),block.rotation);
var volume=volGO.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();volume.area=1;
volume.center=home?new Vector3(1.2f,0,0):Vector3.zero;
volume.size=home?new Vector3(9,4.5f,5.4f):new Vector3(4.65f,7.6f,5.24f);}
foreach(var name in new[]{"NorthWard","Arcade","Laundry","Wheels","B3"}){
var surf=name=="B3"?UnityEngine.Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None).First(x=>x.name.StartsWith("B3 보행")):parent.Find(name).GetComponent<Unity.AI.Navigation.NavMeshSurface>();
Undo.RecordObject(surf,"문턱 보행 정밀화");
if(name=="NorthWard"){
surf.center=new Vector3(2390.5f-surf.transform.position.x,0,0);
surf.size=new Vector3(57,26,68);}
if(name=="B3"){
if(AssetDatabase.GetAssetPath(surf.navMeshData)!=dir+"WestApproach.asset")throw new Exception("권역 복제본 확인");
surf.voxelSize=.18f;}
var data=surf.navMeshData;
surf.RemoveData();
try{surf.BuildNavMesh();var update=surf.navMeshData;if(update==data||!update)throw new Exception("재계산 확인");surf.RemoveData();
EditorUtility.CopySerialized(update,data);EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);UnityEngine.Object.DestroyImmediate(update);}
finally{surf.navMeshData=data;surf.AddData();}}
return true;}finally{foreach(var item in temp)UnityEngine.Object.DestroyImmediate(item);}
