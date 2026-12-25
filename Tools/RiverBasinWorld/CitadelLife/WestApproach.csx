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
var b3=UnityEngine.Object.FindObjectsByType<Unity.AI.Navigation.NavMeshSurface>(FindObjectsSortMode.None).First(x=>x.name.StartsWith("B3 보행"));
var old=b3.navMeshData;
var file=dir+"WestApproach.asset";
if(AssetDatabase.GetAssetPath(old)==file)return "재계산됨";
if(!AssetDatabase.GetAssetPath(old).EndsWith("RiverBasinStarterLakesideRidgeNav.asset"))throw new Exception("기존 권역 확인");
var log=new List<string>();
// 기존 보행 원본은 유지하고 새 건물 충돌체를 반영한 별도 데이터에 연결한다.
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
Undo.RegisterCompleteObjectUndo(b3,"성채 서쪽 필지 보행 갱신");
b3.BuildNavMesh();var data=b3.navMeshData;
if(!data||data==old)throw new Exception("B3 생성 확인");
AssetDatabase.CreateAsset(data,file);EditorUtility.SetDirty(b3);
foreach(var name in new[]{"Oven","Court","Horses"}){
var sf=parent.Find(name);if(sf)Undo.DestroyObjectImmediate(sf.gameObject);}
Undo.CollapseUndoOperations(g);return UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(data);}
catch{b3.RemoveData();b3.navMeshData=old;b3.AddData();Undo.RevertAllDownToGroup(g);throw;}
}finally{foreach(var item in temp)UnityEngine.Object.DestroyImmediate(item);}
