if(Application.isPlaying||scene.name!="RiverBasin4km")throw new Exception("편집 씬 확인");
var baseDir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/";
var dir=baseDir+"Workshop/";
if(!AssetDatabase.IsValidFolder(dir.TrimEnd('/')))AssetDatabase.CreateFolder(baseDir.TrimEnd('/'),"Workshop");
var artist="Tools/RiverBasinWorld/LakeLifeArt/";
var atlas=stone?"Wharf":"Workshop";
var src=artist+(stone?"Wharf":"Workshop/Workshop")+".png";
Func<string,string,string> bring=(original,file)=>{
var dst=dir+file;
if(!System.IO.File.Exists(dst))System.IO.File.Copy(original,dst);
AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceSynchronousImport);
return dst;};
var tex=bring(src,atlas+".png");
var bump=bring(src,atlas+"Relief.png");
foreach(var file in new[]{tex,bump}){
var imp=(TextureImporter)AssetImporter.GetAtPath(file);
imp.maxTextureSize=file==tex?2048:1024;imp.mipmapEnabled=true;imp.anisoLevel=4;
imp.textureCompression=TextureImporterCompression.CompressedHQ;
if(file==bump){imp.textureType=TextureImporterType.NormalMap;imp.convertToNormalmap=true;imp.heightmapScale=.065f;imp.sRGBTexture=false;}
imp.SaveAndReimport();}
var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+atlas+".mat");
if(!mat){
mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.name=atlas;
mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(bump));mat.EnableKeyword("_NORMALMAP");
mat.SetFloat("_BumpScale",.55f);mat.SetFloat("_Smoothness",stone?.14f:.23f);mat.enableInstancing=true;
AssetDatabase.CreateAsset(mat,dir+atlas+".mat");}
var fbx=stone?"Stone.fbx":"Workshop.fbx";
var filePath=bring(artist+"Workshop/"+fbx,fbx);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(filePath);
var notes=new List<string>();
foreach(string id in (stone?new[]{"MooringStone","DeckStone"}:new[]{"Barrel","Bucket","Jar","SmallJar","Crate","Box","Stool"})){
var go=new GameObject("LakeCraft_"+id);
try{
var levels=new List<LOD>();
foreach(var mf in model.GetComponentsInChildren<MeshFilter>(true).Where(m=>m.name.StartsWith(id+"_LOD")).OrderBy(m=>m.name)){
var key=mf.name;var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(dir+key+".asset");
if(!mesh){
mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name=key;
var verts=mesh.vertices;var normals=mesh.normals;
var matrix=mf.transform.localToWorldMatrix;
var nmat=matrix.inverse.transpose;
for(int i=0;i<verts.Length;i++){verts[i]=matrix.MultiplyPoint3x4(verts[i]);normals[i]=nmat.MultiplyVector(normals[i]).normalized;}
mesh.vertices=verts;mesh.normals=normals;mesh.RecalculateBounds();mesh.RecalculateTangents();
if(mesh.subMeshCount!=1||mesh.uv.Length!=verts.Length||Mathf.Abs(mesh.bounds.min.y)>.04f||mesh.bounds.size.magnitude>2)throw new Exception(key+mesh.bounds);
AssetDatabase.CreateAsset(mesh,dir+key+".asset");}
var child=new GameObject(key);child.transform.SetParent(go.transform,false);
child.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=child.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
if(levels.Count==0)notes.Add(id+" "+mesh.bounds.size);
if(levels.Count==(stone?1:2))mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
levels.Add(new LOD((stone?new[]{.045f,.006f}:new[]{.095f,.038f,.011f})[levels.Count],new Renderer[]{mr}));}
if(levels.Count!=(stone?2:3))throw new Exception(id+" LOD 이름 "+string.Join(",",model.GetComponentsInChildren<MeshFilter>().Select(m=>m.name)));
var lod=go.AddComponent<LODGroup>();lod.SetLODs(levels.ToArray());lod.RecalculateBounds();
var bounds=levels[0].renderers[0].bounds;
if(id=="Crate"||id=="Box"||id=="Stool"){
var box=go.AddComponent<BoxCollider>();box.center=bounds.center;box.size=Vector3.Scale(bounds.size,new Vector3(.98f,1,.98f));}
else if(id!="Bucket"&&id!="SmallJar"){
var col=go.AddComponent<CapsuleCollider>();col.center=bounds.center;col.height=bounds.size.y;col.radius=Mathf.Min(bounds.size.x,bounds.size.z)*.47f;}
if(!System.IO.File.Exists(dir+go.name+".prefab"))PrefabUtility.SaveAsPrefabAsset(go,dir+go.name+".prefab");
}finally{UnityEngine.Object.DestroyImmediate(go);}}
return string.Join("|",notes);
