var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var log=new List<string>{"진입로,시작오차,종료오차,경로,키1.8m겹침"};
Physics.SyncTransforms();
Action<string,Transform,float,float,float> test=(key,site,x,a,b)=>{
var p=site.TransformPoint(x,.02f,a);var q=site.TransformPoint(x,.08f,b);
UnityEngine.AI.NavMeshHit from,to;
var route=new UnityEngine.AI.NavMeshPath();
bool ok1=UnityEngine.AI.NavMesh.SamplePosition(p,out from,.55f,-1);
bool ok2=UnityEngine.AI.NavMesh.SamplePosition(q,out to,.55f,-1);
var ok=ok1&&ok2&&UnityEngine.AI.NavMesh.CalculatePath(from.position,to.position,-1,route);
var hits=new HashSet<string>();
for(int i=0;i<=60;i++){
var r=Vector3.Lerp(p,q,i/60f);
foreach(var c in Physics.OverlapCapsule(r+Vector3.up*.49f,r+Vector3.up*1.45f,.35f,-1,QueryTriggerInteraction.Ignore))hits.Add(c.name);}
log.Add(key+","+(ok1?from.distance:-1)+","+(ok2?to.distance:-1)+","+(ok?route.status.ToString():"없음")+","+string.Join("/",hits.ToArray()));};
var post=gran.parent.Find("GuardPost 부지");var depot=gran.parent.Find("Warehouse 부지");
test("군량창고",gran,2.81f,4.4f,-2.1f);
test("하역채",gran,-3.65f,4.2f,-1.9f);
test("초소",post,.5f,3,-.35f);
test("물류창고",depot,2.45f,4,-1.4f);
test("등록소",depot,-5.85f,3.8f,-1.4f);
System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/entries.csv",log.ToArray());
return log.ToArray();
