var life=GameObject.Find("RiverBasin · 호수 마을 생활 일과").transform;
var terrain=Terrain.activeTerrains;
var obs=scene.GetRootGameObjects().Where(g=>g.name.StartsWith("RiverBasin · 호수 마을 생활 마당")||g.name.Contains("텃밭과 경계")).SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).Select(m=>m.bounds).ToArray();
Func<Vector3,Vector3> floor=p=>{
var t=terrain.First(a=>{var d=p-a.transform.position;return d.x>=0&&d.z>=0&&d.x<a.terrainData.size.x&&d.z<a.terrainData.size.z;});
p.y=t.SampleHeight(p)+t.transform.position.y;return p;};
Func<Vector3,Vector3,bool> link=(a,b)=>{
if(Mathf.Abs(a.y-b.y)>.41f)return false;
var n=Mathf.CeilToInt(Vector3.Distance(a,b)/.34f);
for(int j=1;j<=n;j++){
var p=Vector3.Lerp(a,b,(float)j/n);
if(Math.Abs(p.y-floor(p).y)>.15f||obs.Any(v=>v.SqrDistance(p+Vector3.up*.32f)<.29f))return false;
if(Physics.OverlapCapsule(p+Vector3.up*.56f,p+Vector3.up*1.5f,.53f,-1,QueryTriggerInteraction.Ignore).Any(c=>!(c is TerrainCollider)&&!c.transform.IsChildOf(life)))return false;}
return true;};
// 1m 격자 탐색 후 직선으로 캡슐이 통과하는 연속 구간만 합친다.
Func<Vector3,Vector3,List<Vector3>> path=(a,b)=>{
var open=new SortedSet<Tuple<float,int,Vector3>>();int seq=0;
open.Add(Tuple.Create(0f,seq,a));
var cost=new Dictionary<Vector3,float>{{a,0}};
var from=new Dictionary<Vector3,Vector3>();
var visited=new HashSet<Vector3>();
while(open.Count>0&&visited.Count<1250){
var item=open.Min;open.Remove(item);var p=item.Item3;
if(!visited.Add(p))continue;
if((p-b).sqrMagnitude<5&&link(p,b)){
var line=new List<Vector3>{b,p};while(p!=a){p=from[p];line.Add(p);}line.Reverse();
var outp=new List<Vector3>();int i=0;
while(i<line.Count-1){int k=line.Count-1;while(k>i+1&&!link(line[i],line[k]))k--;if(k<line.Count-1)outp.Add(line[k]);i=k;}
return outp;
}
for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
if(x==0&&z==0)continue;
var v=floor(p+new Vector3(x*.8f,0,z*.8f));float c=cost[p]+Vector3.Distance(p,v);
if(visited.Contains(v)||cost.ContainsKey(v)&&cost[v]<=c||!link(p,v))continue;
cost[v]=c;from[v]=p;open.Add(Tuple.Create(c+1.17f*Vector3.Distance(v,b),++seq,v));
}}
return null;};
var result=new List<string>();
foreach(Transform branch in life){
if(branch.gameObject.activeSelf||branch.childCount!=4)continue;
var pts=branch.Cast<Transform>().Take(3).Select(t=>t.position).ToArray();
for(int n=0;n<3;n++){
if(link(pts[n]+Vector3.right*.01f,pts[n]))continue;
var origin=pts[n];bool ok=false;
for(float r=.32f;r<=3f&&!ok;r+=.32f)for(int k=0;k<20;k++){
var v=floor(origin+Quaternion.Euler(0,k*18,0)*Vector3.forward*r);
if(!link(v+Vector3.right*.01f,v)||life.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true).Any(mark=>mark.transform!=branch.GetChild(n)&&(mark.transform.position-v).sqrMagnitude<1.6f))continue;
pts[n]=v;ok=true;break;}}
var paths=Enumerable.Range(0,3).Select(i=>path(pts[(i+2)%3],pts[i])).ToArray();
if(paths.Any(v=>v==null)){result.Add(branch.name+" 대기");continue;}
for(int i=0;i<3;i++){
var mark=branch.GetChild(i);Undo.RecordObject(mark,"동선 조정");mark.position=pts[i];}
var actor=branch.GetChild(3);Undo.RecordObject(actor,"첫 작업점");actor.position=pts[0];PrefabUtility.RecordPrefabInstancePropertyModifications(actor);
var so=new SerializedObject(branch.GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>());
for(int i=0;i<3;i++){
var step=i==2?so.FindProperty("_rest"):so.FindProperty("_steps").GetArrayElementAtIndex(i);
var via=step.FindPropertyRelative("waypoints");via.arraySize=paths[i].Count;
for(int j=0;j<via.arraySize;j++){
var t=new GameObject("경유 "+i+"-"+j).transform;t.SetParent(branch,false);t.position=paths[i][j];
Undo.RegisterCreatedObjectUndo(t.gameObject,"생활 경유점");via.GetArrayElementAtIndex(j).objectReferenceValue=t;
}}
so.FindProperty("_joinFromCurrentPosition").boolValue=true;
so.FindProperty("_travelTimeout").floatValue=55;
so.FindProperty("_isPlacementReady").boolValue=true;so.ApplyModifiedProperties();
Undo.RecordObject(branch.gameObject,"동선 확인");branch.gameObject.SetActive(true);
result.Add(branch.name+" "+paths.Sum(p=>p.Count));
}
return string.Join("|",result);
