var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var life=root.Find("남문 일과");
var lines=new List<string>{"경로,표본,연속검사접촉,최대단차m"};
Action<string,Vector3,Vector3> check=(key,start,end)=>{
int n=Mathf.CeilToInt(Vector3.Distance(start,end)/.12f);float step=0;var obstacles=new HashSet<string>();var prev=start;
for(int i=0;i<=n;i++){
var p=Vector3.Lerp(start,end,(float)i/n);
var hits=Physics.RaycastAll(p+Vector3.up*1.4f,Vector3.down,4,-1,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(life)&&h.point.y<prev.y+.44f).OrderByDescending(h=>h.point.y).ToArray();
if(hits.Length==0){obstacles.Add("바닥 없음");continue;}
p.y=hits[0].point.y;
step=Mathf.Max(step,Mathf.Abs(p.y-prev.y));
if(i>0){
foreach(var h in Physics.CapsuleCastAll(prev+Vector3.up*.49f,prev+Vector3.up*1.17f,.35f,(p-prev).normalized,(p-prev).magnitude,-1,QueryTriggerInteraction.Ignore))
if(!h.transform.IsChildOf(life))obstacles.Add(h.collider.name);}
prev=p;}
lines.Add(key+","+n+","+string.Join("/",obstacles.ToArray())+","+step.ToString("F3"));};
foreach(Transform b in life){
for(int i=0;i<3;i++){
var a=b.GetChild(i).position;var p=b.GetChild((i+1)%3).position;
if(b.name=="CargoWorker"&&(i==0||i==2)){if(i==2&&b.Find("창고 복귀")){var mid=b.Find("창고 복귀").position;check("복귀",a,mid);a=mid;}var via=b.Find("정면 진입 "+(i==0?1:0)).position;check(b.name+i+"a",a,via);check(b.name+i+"b",via,p);}
else check(b.name+i,a,p);}}
check("남문",new Vector3(2421,63,1686),new Vector3(2418.6f,64.32f,1695));
var terrain=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");
var startPad=new Vector3(2451,0,1721);
startPad.y=terrain.SampleHeight(startPad)+terrain.transform.position.y;
check("검량소",startPad,new Vector3(2454.9f,59.52f,1721));
var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");
check("창고",gran.TransformPoint(2.81f,0,4.4f),gran.TransformPoint(2.81f,.08f,-2.1f));
check("하역채",gran.TransformPoint(-3.65f,0,4.2f),gran.TransformPoint(-3.65f,.08f,-1.9f));
var post=gran.parent.Find("GuardPost 부지");
var depot=gran.parent.Find("Warehouse 부지");
check("초소",post.TransformPoint(.5f,0,3),post.TransformPoint(.5f,.08f,-.35f));
check("물류창고",depot.TransformPoint(2.45f,0,4),depot.TransformPoint(2.45f,.08f,-1.4f));
// 중심선은 인수대에서 끝난다. 옆 통로로 들어가 문서장 앞까지 확인한다.
check("등록소",depot.TransformPoint(-5.85f,0,3.8f),depot.TransformPoint(-5.85f,.08f,-1.4f));
System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/capsules.csv",lines);return lines.ToArray();
