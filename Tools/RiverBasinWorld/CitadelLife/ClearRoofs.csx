var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var yard=root.Find(title);var path=dir+"SouthNav.asset";
var previous=yard.Find("남문 보행").GetComponent<Unity.AI.Navigation.NavMeshSurface>();
var go=new GameObject("남문 보행");go.transform.SetParent(yard);go.transform.position=new Vector3(2435,63,1713);
var temp=new List<GameObject>();
var residents=root.Find("남문 일과");
bool restore=residents&&residents.gameObject.activeSelf;
try{
if(restore)residents.gameObject.SetActive(false);
var surf=go.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
surf.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;
surf.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
surf.size=new Vector3(76,35,70);surf.center=Vector3.zero;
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
foreach(var b in new[]{new Bounds(new Vector3(2418.6f,73,1695),new Vector3(14,9,12)),new Bounds(new Vector3(2422.4f,76,1738),new Vector3(16,10,12)),new Bounds(new Vector3(2425,70,1703),new Vector3(11,7,10))}){
var obj=new GameObject("문루 제외");temp.Add(obj);obj.transform.position=b.center;
var v=obj.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();v.area=1;v.center=Vector3.zero;v.size=b.size;}
// 본채와 하역채가 같은 충돌 메시를 쓰므로 낮은 지붕도 따로 제외한다.
var site=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");
var roof=new GameObject("창고 지붕 제외");temp.Add(roof);
roof.transform.SetPositionAndRotation(site.TransformPoint(.5f,5,0),site.rotation);
var volume=roof.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
volume.center=Vector3.zero;volume.area=1;volume.size=new Vector3(15,5.5f,11);
surf.BuildNavMesh();
if(!surf.navMeshData)throw new Exception("보행 데이터 없음");
var data=surf.navMeshData;surf.RemoveData();previous.RemoveData();try{EditorUtility.CopySerialized(data,previous.navMeshData);EditorUtility.SetDirty(previous.navMeshData);AssetDatabase.SaveAssetIfDirty(previous.navMeshData);}finally{previous.AddData();}UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(data);
var log=new List<string>();
foreach(var p in new[]{new Vector3(2454.85f,59.52f,1721),new Vector3(2452.5f,60,1723),new Vector3(2418.6f,64,1695),new Vector3(2438,62,1724)}){
UnityEngine.AI.NavMeshHit hit;var route=new UnityEngine.AI.NavMeshPath();
var ok=UnityEngine.AI.NavMesh.SamplePosition(p,out hit,2,-1)&&UnityEngine.AI.NavMesh.CalculatePath(new Vector3(2451,60,1721),hit.position,-1,route);
log.Add(p+" "+hit.position+" "+ok+" "+route.status);}
return string.Join(" / ",log.ToArray());
}catch{if(go)UnityEngine.Object.DestroyImmediate(go);throw;}finally{foreach(var t in temp)UnityEngine.Object.DestroyImmediate(t);if(restore)residents.gameObject.SetActive(true);}
