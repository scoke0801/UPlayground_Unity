var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var site=gran.parent.Find("Warehouse 부지");
var path=dir+"DepotNav.asset";
if(site.Find("물류창고 보행"))return "기존 보행 유지";
var go=new GameObject("물류창고 보행");go.transform.SetParent(site);go.transform.position=site.position;
var temp=new List<GameObject>();
try{
var surf=go.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
surf.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;
surf.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
surf.size=new Vector3(36,24,36);surf.center=Vector3.zero;
surf.overrideVoxelSize=true;surf.voxelSize=.105f;
Physics.SyncTransforms();
var area=new Bounds(go.transform.position,surf.size);
foreach(var c in root.GetComponentsInChildren<Collider>().Where(a=>a.enabled&&area.Intersects(a.bounds)&&a.bounds.size.y>1f)){
var b=c.bounds;if(c.name.Contains("석축")||b.size.x>38||b.size.z>38)continue;
var obj=new GameObject("상단 보행 제외");temp.Add(obj);obj.transform.position=b.center;
var v=obj.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();v.area=1;
float depth=c.name.Contains("Roof")?b.size.y+.1f:Mathf.Min(.8f,b.size.y*.4f);
v.center=Vector3.up*(b.extents.y-depth*.5f+.25f);
v.size=new Vector3(b.size.x+.4f,depth+.5f,b.size.z+.4f);}
surf.BuildNavMesh();
if(!surf.navMeshData||System.IO.File.Exists(path))throw new Exception("동쪽 보행 데이터 확인");
AssetDatabase.CreateAsset(surf.navMeshData,path);Undo.RegisterCreatedObjectUndo(go,"동쪽 보행");return path;
}catch{UnityEngine.Object.DestroyImmediate(go);throw;}finally{foreach(var obj in temp)UnityEngine.Object.DestroyImmediate(obj);}
