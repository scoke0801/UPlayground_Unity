if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
string detail=dir+"Relief/";
var city=GameObject.Find("설산 성채 도시");
if(!city)return "도시 없음";
var sb=new System.Text.StringBuilder();
var seen=new System.Collections.Generic.HashSet<Mesh>();
var mats=new System.Collections.Generic.HashSet<Material>();
int count=0,err=0;
long tri=0;
foreach(var f in city.GetComponentsInChildren<MeshFilter>(true)){
    if(f.name.StartsWith("Village_House_"))continue;var r=f.GetComponent<MeshRenderer>();if(!r)continue;
    bool used=false;
    foreach(var m in r.sharedMaterials){
        if(!m||!m.name.StartsWith("Royal"))continue;
        used=true;
        if(!mats.Add(m))continue;
        var h=m.GetTexture("_ParallaxMap");
        var n=m.GetTexture("_BumpMap");
        if(!n||!h||ShaderUtil.ShaderHasError(m.shader)||!m.IsKeywordEnabled(m.name=="RoyalIce"?"_ICE_RELIEF":"_NORMALMAP")||(m.name!="RoyalIce"&&!m.IsKeywordEnabled("_PARALLAXMAP")))err++;
        sb.AppendLine(m.name+" "+n.name+" "+h.name);
    }
    if(!used)continue;
    count++;
    var mesh=f.sharedMesh;
    if(!mesh||mesh.subMeshCount!=r.sharedMaterials.Length){err++;continue;}
    var c=f.GetComponent<MeshCollider>();
    if(c&&c.enabled&&c.sharedMesh!=mesh)err++;
    long tris=0;
    for(int i=0;i<mesh.subMeshCount;i++)tris+=mesh.GetIndexCount(i)/3;
    if(f.gameObject.activeInHierarchy)tri+=tris;
    if(!seen.Add(mesh))continue;
    var ta=mesh.tangents;
    int bad=0;
    foreach(var t in ta)if(!(t.sqrMagnitude>1.8f&&t.sqrMagnitude<2.2f))bad++;
    if(ta.Length!=mesh.vertexCount||bad>0)err++;
    sb.AppendLine(mesh.name+" "+tris+" bad tangent="+bad+" "+mesh.bounds);
}
return sb.ToString()+"총 "+count+" / "+tri+" / 오류 "+err+" / dirty "+city.scene.isDirty;
