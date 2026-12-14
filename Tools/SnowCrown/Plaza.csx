if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
// 경사면에 맞춘 광장 상감. 포석과 대로의 높은 쪽을 따라가며 충돌은 기존 지면을 쓴다.
System.Func<string, System.Type, object> read = (name,type) => {
    var json = System.IO.File.ReadAllText("Tools/SnowCrown/Layout/"+name+".json");
    var convert=System.Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json",true);
    return convert.GetMethod("DeserializeObject",new[]{typeof(string),typeof(System.Type)}).Invoke(null,new object[]{json,type});
};
var schema=new {vertices=new Vector3[0],triangles=new int[0],materials=new int[0]};
var data=read("plaza",schema.GetType());
var fields=schema.GetType();
var vertices=(Vector3[])fields.GetProperty("vertices").GetValue(data,null);
var indices=(int[])fields.GetProperty("triangles").GetValue(data,null);
var materials=(int[])fields.GetProperty("materials").GetValue(data,null);
var points=new System.Collections.Generic.List<Vector3>();
var uv=new System.Collections.Generic.List<Vector2>();
var pivot=new Vector3(3247,181,3225);
foreach(var p in vertices){
    var v=p-pivot;
    points.Add(v);
    uv.Add(new Vector2(v.x,v.z)*.25f);
}
var slots=new System.Collections.Generic.List<int>[4];
for(int i=0;i<4;i++)slots[i]=new System.Collections.Generic.List<int>();

int cursor=0;
foreach(var entry in materials){
    var list=slots[(int)entry];
    for(int i=0;i<3;i++)list.Add((int)indices[cursor++]);
}
if(cursor!=indices.Length)return "인덱스 불일치";
var asset=dir+"StarPavement.asset";
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
bool create=!mesh;
if(create)mesh=new Mesh();
mesh.Clear();
mesh.name="StarPavement";
mesh.SetVertices(points);
mesh.SetUVs(0,uv);
mesh.subMeshCount=4;
for(int i=0;i<4;i++)mesh.SetTriangles(slots[i],i);
mesh.RecalculateNormals();
mesh.RecalculateTangents();
mesh.RecalculateBounds();
if(create)AssetDatabase.CreateAsset(mesh,asset);
else{EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh);}
return points.Count+" / "+cursor/3;
