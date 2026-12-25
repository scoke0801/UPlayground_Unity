var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
var routes=new List<string>{"시설,현관X,시작Z,목적Z,진입오차,도착오차,경로,캡슐접촉,최대단차,구간수"};
Action<string,float,float,float> test=(key,x,z0,z1)=>{
var garden=gardenKeys.Contains(key);
var t=garden?court.Find("Citadel"+key):sites.Find(key+" 부지");
var p=t.TransformPoint(x,0,z0);var q=t.TransformPoint(x,.08f,z1);var from=p;var to=q;
var count=Mathf.CeilToInt((z0-z1)/.1f);var hits=new HashSet<string>();var prev=p;float step=0;
for(int i=0;i<=count;i++){
var pos=Vector3.Lerp(p,q,(float)i/count);var ray=Physics.RaycastAll(pos+Vector3.up*.55f,Vector3.down,1.4f,-1,QueryTriggerInteraction.Ignore).OrderByDescending(h=>h.point.y).ToArray();
if(ray.Length==0){hits.Add("바닥 없음");continue;}
pos.y=ray[0].point.y;
if(i==0)from=pos;
if(i==count)to=pos;
foreach(var c in Physics.OverlapCapsule(pos+Vector3.up*.49f,pos+Vector3.up*1.45f,.35f,-1,QueryTriggerInteraction.Ignore))hits.Add(c.name);
if(i>0){step=Mathf.Max(step,Mathf.Abs(pos.y-prev.y));
foreach(var h in Physics.CapsuleCastAll(prev+Vector3.up*.49f,prev+Vector3.up*1.17f,.35f,(pos-prev).normalized,(pos-prev).magnitude,-1,QueryTriggerInteraction.Ignore))hits.Add(h.collider.name);}
prev=pos;}
UnityEngine.AI.NavMeshHit a,b;var path=new UnityEngine.AI.NavMeshPath();
bool one=UnityEngine.AI.NavMesh.SamplePosition(from,out a,.5f,-1),two=UnityEngine.AI.NavMesh.SamplePosition(to,out b,.5f,-1);
bool ok=one&&two&&UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,-1,path);
routes.Add(key+","+x+","+z0+","+z1+","+(one?a.distance:-1)+","+(two?b.distance:-1)+","+(ok?path.status.ToString():"없음")+","+string.Join("/",hits.ToArray())+","+step+","+count);};
Physics.SyncTransforms();
test("Jail",0,7,-1.1f);test("Barracks",0,5,-2.1f);test("Bakehouse",1.63f,4.9f,-1.8f);
test("Stable",.95f,5,-3);test("Stable",-5.74f,4,-2);
test("CourtHomes",3.53f,5.9f,-2.2f);test("CourtHomes",-3.75f,4,-2.2f);
test("MarketArcade",0,2.5f,-1.36f);test("WorkShed",-.26f,2.6f,-1.6f);test("WashCourt",2.15f,4.9f,-2.3f);
foreach(var k in gardenKeys)test(k,0,3.45f,-1.8f);
System.IO.File.WriteAllLines(proof+"district-paths.csv",routes.ToArray());return routes.ToArray();
