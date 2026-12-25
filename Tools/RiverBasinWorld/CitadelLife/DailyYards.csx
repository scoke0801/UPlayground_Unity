var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
if(sites.Find("공용 마당 살림"))return "적용됨";
var parent=new GameObject("공용 마당 살림").transform;parent.SetParent(sites);
Undo.RegisterCreatedObjectUndo(parent.gameObject,"직업별 마당");
var log=new List<string>();
try{
Action<string,string,float,float,float> add=(key,prop,x,z,yaw)=>{
var t=sites.Find(key+" 부지");var p=t.TransformPoint(x,-.045f,z);var rot=t.rotation*Quaternion.Euler(0,yaw,0);
var path=craft+"LakeCraft_"+prop+".prefab";
UPlayGround.Tool.Editor.Map.CitadelAssetAudit.CheckSource(path);
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
var b=prefab.GetComponentInChildren<MeshRenderer>().bounds;
var at=p+Vector3.up*b.extents.y;
if(Physics.OverlapBox(at,b.extents*.955f,rot,-1,QueryTriggerInteraction.Ignore).Any(c=>c.name!="석축과 진입 경사로")){log.Add(key+prop+" 간격 부족");return;}
var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
obj.transform.SetPositionAndRotation(p,rot);
if(!obj.GetComponentInChildren<Collider>()){var c=obj.AddComponent<BoxCollider>();c.center=b.center;c.size=b.size*.9f;}
PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);Physics.SyncTransforms();};
add("Jail","Bucket",-5.46f,4.6f,12);add("Jail","Barrel",-5.96f,3.78f,-6);
add("Barracks","Crate",-5.8f,2.2f,4);add("Barracks","Box",-4.86f,2.31f,9);add("Barracks","Barrel",-6.24f,3.15f,32);
add("Bakehouse","Bucket",-2.1f,.16f,18);add("Bakehouse","Jar",5.97f,2.65f,-11);add("Bakehouse","SmallJar",5.92f,3.33f,27);
add("CourtHomes","Stool",-.91f,2.83f,34);add("CourtHomes","Bucket",-1.14f,1.97f,-6);add("CourtHomes","SmallJar",-6.42f,2.31f,9);
add("Stable","Barrel",6.4f,2.02f,-22);add("Stable","Bucket",5.59f,1.74f,13);add("Stable","Box",-7.21f,3.68f,18);
add("MarketArcade","Crate",3.45f,1.91f,5);add("MarketArcade","SmallJar",-2.23f,1.83f,15);
add("WashCourt","Bucket",-1.71f,.02f,32);add("WashCourt","Barrel",-5.64f,1.7f,-15);add("WashCourt","Stool",.65f,1.87f,-17);
add("WorkShed","Box",2.94f,1.95f,36);add("WorkShed","Crate",-2.4f,1.94f,7);
log.Add("배치 "+parent.childCount);return log.ToArray();}catch{Undo.DestroyObjectImmediate(parent.gameObject);throw;}
