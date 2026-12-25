var root=GameObject.Find("성채 삼중 성곽").transform;var towers=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="CitadelCornerTower").ToArray();var terrain=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var lines=new List<string>{"X,Z,측정수,최소매입m,최대매입m,가까운성벽,LOD0,LOD1,LOD2"};
foreach(var a in towers){
var stone=a.Find("Stone_CornerTower_LOD0");var mesh=stone.GetComponent<MeshFilter>().sharedMesh;var vs=mesh.vertices.Select(v=>stone.TransformPoint(v)).ToArray();var ts=mesh.triangles;float low=vs.Min(p=>p.y),min=100,max=-100;int n=0;
for(int i=0;i<ts.Length;i+=3)for(int j=0;j<3;j++){
var p=vs[ts[i+j]];var q=vs[ts[i+(j+1)%3]];
if(Mathf.Abs(p.y-low)>.01f||Mathf.Abs(q.y-low)>.01f)continue;
int count=Mathf.CeilToInt(Vector3.Distance(p,q)*10);
for(int k=0;k<count;k++){var v=Vector3.Lerp(p,q,(float)k/count);float d=terrain.SampleHeight(v)+terrain.transform.position.y-low;min=Mathf.Min(min,d);max=Mathf.Max(max,d);n++;}}
var groups=a.GetComponent<LODGroup>().GetLODs();var cost=groups.Select(g=>g.renderers.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).ToArray();
var near=root.GetComponentsInChildren<MeshFilter>().Count(m=>m.name=="Castle_Wall_Straight"&&m.GetComponent<Renderer>().bounds.SqrDistance(a.position)<9);
if(n<100||min<0||near!=2||!a.Find("COL_CornerTower").GetComponent<MeshCollider>().sharedMesh||groups.Any(g=>g.renderers.Length!=3))throw new Exception(a.position+" "+min);
lines.Add(a.position.x+","+a.position.z+","+n+","+min+","+max+","+near+","+string.Join(",",cost.Select(c=>c.ToString()).ToArray()));}
System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/tower-joints.csv",lines.ToArray());return string.Join("\n",lines.ToArray());
