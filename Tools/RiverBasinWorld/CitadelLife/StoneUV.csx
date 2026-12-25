var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
// 기단의 폭이 다른 면마다 줄눈 비율을 유지한다. 아틀라스 경계를 넘을 때는 면을 분할한다.
var filters=root.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="하부 석축").ToArray();
var logs=new List<string>();
foreach(var batch in filters.GroupBy(f=>f.sharedMesh)){
var mesh=batch.Key;var t=batch.First().transform;var src=mesh.vertices;
var pts=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
for(int i=0;i<src.Length;i+=4){
var a=src[i];var b=src[i+1];var down=src[i+3]-a;
float ratio=t.TransformVector(b-a).magnitude/t.TransformVector(down).magnitude;
int count=Math.Max(1,Mathf.CeilToInt(ratio/1.55f));float span=.242f*Mathf.Min(1,ratio/count/1.4f);
for(int j=0;j<count;j++){
var p=Vector3.Lerp(a,b,(float)j/count);var q=Vector3.Lerp(a,b,(float)(j+1)/count);
int k=pts.Count;pts.AddRange(new[]{p,q,q+down,p+down});
uv.AddRange(new[]{new Vector2(.004f,.996f),new Vector2(.004f+span,.996f),new Vector2(.004f+span,.504f),new Vector2(.004f,.504f)});
triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
Undo.RegisterCompleteObjectUndo(mesh,"석축 줄눈 비례");
mesh.Clear();mesh.SetVertices(pts);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
foreach(var f in batch)f.GetComponent<MeshCollider>().sharedMesh=mesh;
EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);logs.Add(mesh.name+" "+triangles.Count/3);}
return logs.ToArray();
