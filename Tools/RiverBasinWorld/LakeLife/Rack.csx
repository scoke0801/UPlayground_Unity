var dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/";
foreach(var file in new[]{"CatchAtlas.png","CatchRack.fbx"}){
if(!System.IO.File.Exists(dir+file))System.IO.File.Copy("Tools/RiverBasinWorld/LakeLifeArt/"+file,dir+file);
UnityEditor.AssetDatabase.ImportAsset(dir+file,UnityEditor.ImportAssetOptions.ForceSynchronousImport);}
var ti=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(dir+"CatchAtlas.png");
if(ti.maxTextureSize!=1024){ti.maxTextureSize=1024;ti.SaveAndReimport();}
var mat=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(dir+"CatchRack.mat");
if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
mat.SetTexture("_BaseMap",UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"CatchAtlas.png"));mat.SetFloat("_Smoothness",.19f);mat.enableInstancing=true;
UnityEditor.AssetDatabase.CreateAsset(mat,dir+"CatchRack.mat");}
var f=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir+"CatchRack.fbx");
var obj=new GameObject("CatchRack");
try{
var lv=new List<LOD>();var notes=new List<string>();
foreach(var m in f.GetComponentsInChildren<MeshFilter>().Where(a=>a.name.StartsWith("CatchRack_LOD")).OrderBy(a=>a.name)){
var child=new GameObject(m.name);child.transform.SetParent(obj.transform,false);child.transform.localScale=m.transform.lossyScale;child.transform.rotation=m.transform.rotation;child.transform.position=m.transform.position;
child.AddComponent<MeshFilter>().sharedMesh=m.sharedMesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
notes.Add(child.name+r.bounds);lv.Add(new LOD(new[]{.085f,.039f,.014f}[lv.Count],new Renderer[]{r}));}
if(lv.Count!=3)return string.Join(",",f.GetComponentsInChildren<MeshFilter>().Select(a=>a.name));
var lod=obj.AddComponent<LODGroup>();lod.SetLODs(lv.ToArray());lod.RecalculateBounds();
var box=obj.AddComponent<BoxCollider>();box.center=new Vector3(0,.76f,0);box.size=new Vector3(2.065f,1.52f,.791f);
if(!System.IO.File.Exists(dir+"CatchRack.prefab"))UnityEditor.PrefabUtility.SaveAsPrefabAsset(obj,dir+"CatchRack.prefab");
return string.Join(" ",notes);
}finally{UnityEngine.Object.DestroyImmediate(obj);}
