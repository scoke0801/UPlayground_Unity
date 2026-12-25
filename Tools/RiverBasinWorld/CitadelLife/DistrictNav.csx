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
Action<string,float,float,float,float> bake=(name,x,z,w,d)=>{
var path=dir+name+"Nav.asset";var prev=parent.Find(name);if(prev)return;
var go=new GameObject(name);go.transform.SetParent(parent);go.transform.position=new Vector3(x,height(new Vector3(x,0,z)),z);
try{var surf=go.AddComponent<Unity.AI.Navigation.NavMeshSurface>();surf.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;
surf.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;surf.size=new Vector3(w,26,d);surf.center=Vector3.zero;
surf.overrideVoxelSize=true;surf.voxelSize=.095f;
Physics.SyncTransforms();surf.BuildNavMesh();
if(!surf.navMeshData||System.IO.File.Exists(path))throw new Exception(name+" 보행 확인");
AssetDatabase.CreateAsset(surf.navMeshData,path);Undo.RegisterCreatedObjectUndo(go,"생활권 보행");report.Add(name);}
catch{UnityEngine.Object.DestroyImmediate(go);throw;}};
bake("NorthWard",2390.5f,1880,57,68);
bake("Laundry",2496,1785,32,30);bake("Wheels",2460,1805,25,26);
bake("Arcade",2388,1761,23,21);
return report.ToArray();}finally{foreach(var item in temp)UnityEngine.Object.DestroyImmediate(item);}
