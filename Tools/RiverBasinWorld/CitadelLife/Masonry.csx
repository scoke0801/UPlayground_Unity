var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
var stone=gate.GetComponent<MeshRenderer>().sharedMaterials[0];
var logs=new List<string>();Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
foreach(var key in keys){
var site=sites.Find(key+" 부지");var f=site.Find("석축과 진입 경사로").GetComponent<MeshFilter>();var r=f.GetComponent<MeshRenderer>();
var path=dir+key+"Plinth.asset";
if(AssetDatabase.GetAssetPath(f.sharedMesh)==path)continue;
var m=f.sharedMesh;var v=m.vertices;if(v.Length!=32||m.subMeshCount!=1)throw new Exception(key);
var pts=new List<Vector3>();var uv=new List<Vector2>();var top=new List<int>();var side=new List<int>();
// 기존 통행면과 충돌체는 보존하고 옆면의 석재 줄눈을 실제 폭에 맞춘다.
for(int j=0;j<32;j+=4){
var a=v[j];var b=v[j+1];var c=v[j+2];var d=v[j+3];
var normal=m.normals[j];bool deck=j==0||j==20;
int nx=deck?1:Mathf.CeilToInt(Vector3.Distance(a,b)/2.65f);
int ny=deck?1:Math.Max(1,Mathf.CeilToInt(Mathf.Max(a.y-d.y,b.y-c.y)/1.85f));
for(int x=0;x<nx;x++)for(int y=0;y<ny;y++){
var start=pts.Count;
foreach(var corner in new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up}){
float u=(x+corner.x)/nx,w=(y+corner.y)/ny;
var p=Vector3.Lerp(Vector3.Lerp(a,b,u),Vector3.Lerp(d,c,u),w);
pts.Add(p);
if(deck)uv.Add(new Vector2(p.x,p.z)*.46f);
else{float span=Mathf.Min(.492f,Mathf.Max(.04f,(Vector3.Lerp(a,b,u).y-Vector3.Lerp(d,c,u).y)/ny*.295f));
uv.Add(new Vector2(.004f+.242f*corner.x,.996f-span*corner.y));}}
var target=deck?top:side;
bool front=Vector3.Dot(Vector3.Cross(pts[start+1]-pts[start],pts[start+2]-pts[start]),normal)>0;
foreach(int idx in front?new[]{0,1,2,0,2,3}:new[]{0,2,1,0,3,2})target.Add(start+idx);}}
var mesh=new Mesh();mesh.name=key+"Plinth";mesh.SetVertices(pts);mesh.SetUVs(0,uv);mesh.subMeshCount=2;mesh.SetTriangles(top,0);mesh.SetTriangles(side,1);mesh.RecalculateNormals();mesh.RecalculateTangents();
AssetDatabase.CreateAsset(mesh,path);Undo.RecordObjects(new UnityEngine.Object[]{f,r},"석축 줄눈");f.sharedMesh=mesh;r.sharedMaterials=new[]{r.sharedMaterial,stone};logs.Add(key+" "+side.Count/3);}
Undo.CollapseUndoOperations(g);return logs.ToArray();
}catch{Undo.RevertAllDownToGroup(g);throw;}
