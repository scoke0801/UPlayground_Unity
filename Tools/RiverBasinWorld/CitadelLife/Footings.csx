var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
// 각 하단 모서리를 20cm마다 검사하고 기존 석재 아틀라스의 한 단을 연장한다.
var log=new List<string>{"물체,X,Z,최대틈,보강후최대틈"};
var cache=new Dictionary<Mesh,Mesh>();
Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
try{
foreach(var f in root.GetComponentsInChildren<MeshFilter>().Where(x=>x.name=="Castle_Gate"||x.name=="Castle_Wall_Straight")){
var t=f.transform;var m=f.sharedMesh;var v=m.vertices;var uv=m.uv;
var vs=new List<Vector3>();var us=new List<Vector2>();var ts=new List<int>();
float gap=-100,depth=t.name=="Castle_Gate"?2.63f:2.17f;
var a=m.GetTriangles(0);
for(int i=0;i<a.Length;i+=3)for(int j=0;j<3;j++){
int k=a[i+j],l=a[i+(j+1)%3],h=a[i+(j+2)%3];
if(Mathf.Abs(v[k].y)>.015f||Mathf.Abs(v[l].y)>.015f||v[h].y<.05f)continue;
var p=t.TransformPoint(v[k]);var q=t.TransformPoint(v[l]);int count=Mathf.CeilToInt(Vector3.Distance(p,q)*5);
for(int u=0;u<=count&&count>0;u++){var r=Vector3.Lerp(p,q,(float)u/count);gap=Mathf.Max(gap,r.y-height(r));}
int n=vs.Count;var d=Vector3.down*depth;
vs.AddRange(new[]{v[l],v[k],v[k]+d,v[l]+d});
us.AddRange(new[]{new Vector2(uv[l].x,.996f),new Vector2(uv[k].x,.996f),new Vector2(uv[k].x,.504f),new Vector2(uv[l].x,.504f)});
ts.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
if(gap== -100)throw new Exception(m.name+" 기단 확인");
if(gap<-.055f)continue;
float end=gap-depth*t.up.y*t.lossyScale.y;
if(end>0)throw new Exception(t.position+" "+end);
log.Add(t.name+","+t.position.x+","+t.position.z+","+gap+","+end);
if(t.Find("하부 석축"))continue;
Mesh mesh;if(!cache.TryGetValue(m,out mesh)){
string path=dir+"Footing_"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m))+".asset";
mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
if(!mesh){mesh=new Mesh();mesh.name=t.name+"_Footing";mesh.SetVertices(vs);mesh.SetUVs(0,us);mesh.SetTriangles(ts,0);mesh.RecalculateNormals();mesh.RecalculateTangents();AssetDatabase.CreateAsset(mesh,path);}
cache[m]=mesh;}
var obj=new GameObject("하부 석축");Undo.RegisterCreatedObjectUndo(obj,"석축 보강");obj.transform.SetParent(t,false);
obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=f.GetComponent<MeshRenderer>().sharedMaterials[0];obj.AddComponent<MeshCollider>().sharedMesh=mesh;}
System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/footings.csv",log.ToArray());
Undo.CollapseUndoOperations(group);return log.Count-1;
}catch{Undo.RevertAllDownToGroup(group);throw;}
