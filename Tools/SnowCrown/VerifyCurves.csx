if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

var root=GameObject.Find("설산 성채 도시");
if(!root)return "도시 없음";
var seen=new System.Collections.Generic.HashSet<Mesh>();
long total=0,render=0;
int count=0,errors=0;
var log=new System.Text.StringBuilder();
foreach(var f in root.GetComponentsInChildren<MeshFilter>()){
    var m=f.sharedMesh;
    var r=f.GetComponent<MeshRenderer>();
    if(!m||!r||!r.enabled||!AssetDatabase.GetAssetPath(m).StartsWith(dir))continue;
    long tris=0;
    for(int i=0;i<m.subMeshCount;i++)tris+=m.GetIndexCount(i)/3;
    render+=tris;
    if(!f.name.StartsWith("Village_House_Snow")&&f.name!="MarketStall")continue;
    total+=tris;count++;
    var mc=f.GetComponent<MeshCollider>();
    var slots=r.sharedMaterials;
    if(!mc||!mc.enabled||mc.sharedMesh!=m||slots.Length!=m.subMeshCount)errors++;
    foreach(var mat in slots)if(!mat||ShaderUtil.ShaderHasError(mat.shader))errors++;
    if(!seen.Add(m))continue;
    var norms=m.normals;
    var tangents=m.tangents;
    if(norms.Length!=m.vertexCount||tangents.Length!=m.vertexCount)errors++;
    foreach(var v in norms)if(!(v.sqrMagnitude>.98f&&v.sqrMagnitude<1.02f))errors++;
    foreach(var v in tangents)if(!(v.sqrMagnitude>1.8f&&v.sqrMagnitude<2.2f))errors++;
    var importer=(ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m));
    if(importer.importNormals!=ModelImporterNormals.Import)errors++;
    // 한 삼각형 안에서 정점 노멀이 달라지는 면 수로 스무딩 정보가 남았는지 검사한다.
    var indices=m.triangles;
    int smooth=0;
    for(int i=0;i<indices.Length;i+=3){
        var normal=norms[indices[i]];
        if(Vector3.Dot(normal,norms[indices[i+1]])<.9999f||Vector3.Dot(normal,norms[indices[i+2]])<.9999f)smooth++;
    }
    if(m.name=="HouseD"){
        // 유리병 몸통에서 같은 위치의 UV 경계가 다른 노멀로 갈라지는지 확인한다.
        var ring=new System.Collections.Generic.Dictionary<Vector3,Vector3>();
        float y=1.195f+.42f*.485f;
        var center=new Vector3(.065f,y,-2.564f);
        var verts=m.vertices;
        float maxAngle=0;
        for(int k=0;k<verts.Length;k++){
            var p=verts[k];
            if(Mathf.Abs(p.y-y)>.0001f||Mathf.Abs((p-center).magnitude-.142f)>.0001f)continue;
            Vector3 other;
            if(ring.TryGetValue(p,out other))maxAngle=Mathf.Max(maxAngle,Vector3.Angle(other,norms[k]));
            else ring.Add(p,norms[k]);
        }
        if(ring.Count!=32||maxAngle>.2f)errors++;
        log.AppendLine("병 몸통 단면 "+ring.Count+" 노멀 편차 "+maxAngle);
    }
    log.AppendLine(m.name+" "+tris+" "+smooth);
}
return log.ToString()+"총 "+count+" 모델 "+seen.Count+" 건물 "+total+" 지역 "+render+" 오류 "+errors+" dirty "+root.scene.isDirty;
