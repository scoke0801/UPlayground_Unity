if(Application.isPlaying||scene.name!="RiverBasin4km")throw new Exception("편집 모드 확인");
var pier=GameObject.Find("RiverBasin · 호수 마을 공동 부두").transform;
var dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Wharf.mat");
var cap=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"LakeCraft_DeckStone.prefab");
var bollard=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"LakeCraft_MooringStone.prefab");
if(!mat||!cap||!bollard)throw new Exception("석재와 목재를 먼저 이관하세요");
if(pier.Find("LakeCraft_MooringStone"))return "석재 교체됨";
var old=pier.Cast<Transform>().Single(t=>t.name=="Harbor_Mooring");
var decks=pier.Cast<Transform>().Where(t=>t.name=="Harbor_TimberDeck").ToArray();
if(decks.Length!=2)throw new Exception("데크 수 확인");
Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("나루 목재와 석재");
var results=new List<string>();
try{
foreach(Transform h in pier){
bool deck=h.name=="Harbor_TimberDeck";
if(!deck&&h.name!="Harbor_FishingSkiff")continue;
foreach(var f in h.GetComponentsInChildren<MeshFilter>()){
var r=f.GetComponent<MeshRenderer>();var src=f.sharedMesh;
var key=h.name+"_"+f.name;
var asset=dir+key+".asset";
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
if(!mesh){
var trim=f.name.Contains("Trim");
var tris=src.triangles;var xyz=src.vertices;
var positions=new List<Vector3>();var uv=new List<Vector2>();var normals=new List<Vector3>();
for(int i=0;i<tris.Length;i+=3){
var a=xyz[tris[i]];var b=xyz[tris[i+1]];var c=xyz[tris[i+2]];
// 갑판 위 목제 덮개를 없애고 수중 지지대는 상판 안쪽까지 남긴다.
if(deck&&trim){a.y=Mathf.Min(a.y,0);b.y=Mathf.Min(b.y,0);c.y=Mathf.Min(c.y,0);}
var n=Vector3.Cross(b-a,c-a);
if(n.sqrMagnitude<1e-12f)continue;
n.Normalize();
var mid=(a+b+c)/3f;
float nx=Mathf.Abs(n.x),ny=Mathf.Abs(n.y),nz=Mathf.Abs(n.z);
var face=ny>=nx&&ny>=nz?1:nx>=nz?0:2;
foreach(var p in new[]{a,b,c}){
float u,v;
if(deck&&!trim){
// 각 판재 양쪽 삼각형이 같은 띠를 쓰도록 판재 중심을 기준으로 잡는다.
var index=Mathf.Clamp(Mathf.FloorToInt((mid.z+4)*3f),0,23);
float shift=(index*37%23)/23f;
u=.49f+p.x*.141f+.07f*shift;
v=.61f+.275f*shift+(face==1?p.z-((index+.5f)/3f-4):p.y+.12f)*.36f;
if(face==0)u=.18f+(p.z-((index+.5f)/3f-4))*.59f;
}else if(deck){
u=.5f+(face==2?p.x*.144f:p.z*.115f);
v=.94f+p.y*.081f;
if(face==1)v=.73f+p.x*.065f;
}else if(!trim&&face==1){
u=.5f+p.x*.147f;v=.6f+(p.z-Mathf.Round(mid.z*.5f)*2f)*.105f+.13f;
}else{
u=.5f+p.z*.094f;
v=.55f+p.y*.209f;
if(face==1)v=.71f+p.x*.063f;
if(face==2&&Mathf.Abs(mid.z)<3.8f)u=.48f+p.x*.15f;
}
positions.Add(p);normals.Add(n);uv.Add(new Vector2(Mathf.Clamp(u,.012f,.988f),Mathf.Clamp(v,.522f,.98f)));
}}
mesh=new Mesh();mesh.name=key;mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
mesh.SetTriangles(Enumerable.Range(0,positions.Count).ToArray(),0);mesh.RecalculateTangents();mesh.RecalculateBounds();
AssetDatabase.CreateAsset(mesh,asset);}
Undo.RecordObject(f,"나뭇결 UV");Undo.RecordObject(r,"낡은 목재");
f.sharedMesh=mesh;r.sharedMaterials=new[]{mat};
PrefabUtility.RecordPrefabInstancePropertyModifications(f);PrefabUtility.RecordPrefabInstancePropertyModifications(r);
results.Add(key+" "+mesh.vertexCount/3);
}}
Action<GameObject,Vector3,float> put=(prefab,p,yaw)=>{
var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,pier);
Undo.RegisterCreatedObjectUndo(go,"석재");go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);};
foreach(var deck in decks)foreach(float x in new[]{-3.6f,0f,3.6f})foreach(int side in new[]{-1,1})
put(cap,deck.position+new Vector3(x,0,side*1.5635f),side*21+x*35);
put(bollard,old.position,0);Undo.DestroyObjectImmediate(old.gameObject);
var extra=GameObject.Find("RiverBasin · 호수 마을 상차림").transform;
foreach(Transform t in extra)if(t.name=="하역 등불"||t.name.StartsWith("TGV_Wood_Pillar")){
Undo.RecordObject(t,"등불 지지대 간섭 해소");t.position+=Vector3.left*.54f;
if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
Undo.CollapseUndoOperations(undo);
return string.Join("|",results);
}catch{Undo.RevertAllDownToGroup(undo);throw;}
