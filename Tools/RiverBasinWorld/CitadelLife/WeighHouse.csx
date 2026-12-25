if(s.name!="RiverBasin4km"||Application.isPlaying)throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"WeighHouse.fbx");
var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Supply.mat");
if(!mat){
if(!System.IO.File.Exists(dir+"SupplyRelief.png"))System.IO.File.Copy(dir+"Supply.png",dir+"SupplyRelief.png");
foreach(var file in new[]{"Supply.png","SupplyRelief.png"}){
AssetDatabase.ImportAsset(dir+file,ImportAssetOptions.ForceSynchronousImport);
var imp=(TextureImporter)AssetImporter.GetAtPath(dir+file);
imp.mipmapEnabled=true;imp.anisoLevel=4;imp.textureCompression=TextureImporterCompression.CompressedHQ;
if(file.Contains("Relief")){imp.maxTextureSize=1024;imp.textureType=TextureImporterType.NormalMap;imp.convertToNormalmap=true;imp.heightmapScale=.055f;imp.sRGBTexture=false;}
imp.SaveAndReimport();}
mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Supply.png"));
mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"SupplyRelief.png"));
mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.48f);mat.SetFloat("_Smoothness",.2f);
mat.enableInstancing=true;AssetDatabase.CreateAsset(mat,dir+"Supply.mat");}
var go=new GameObject("CitadelWeighHouse");
try{
var group=go.AddComponent<LODGroup>();
var levels=new List<LOD>();
foreach(var m in model.GetComponentsInChildren<MeshFilter>(true).OrderBy(f=>f.name)){
var t=new GameObject(m.name);t.transform.SetParent(go.transform,false);
t.AddComponent<MeshFilter>().sharedMesh=m.sharedMesh;
var r=t.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
if(Mathf.Abs(r.bounds.size.x-5.4f)>.05f||Mathf.Abs(r.bounds.min.y+.95f)>.06f)throw new Exception(r.bounds.ToString());
levels.Add(new LOD(new[]{.22f,.065f,.009f}[levels.Count],new Renderer[]{r}));}
if(levels.Count!=3)throw new Exception("LOD 확인");
group.SetLODs(levels.ToArray());group.RecalculateBounds();
Action<float,float,float,float,float,float> box=(x,y,z,w,h,d)=>{var c=go.AddComponent<BoxCollider>();c.center=new Vector3(x,y,z);c.size=new Vector3(w,h,d);};
box(0,-.475f,0,4.58f,.95f,4.14f);
foreach(float x in new[]{-1.8f,1.8f})foreach(float z in new[]{-1.35f,1.35f})box(x,1.32f,z,.43f,2.64f,.43f);
box(0,.47f,0,2.6f,.94f,.86f);box(0,3.36f,0,5.36f,1.52f,4.32f);box(0,.5f,1.87f,4.34f,1,.12f);
return PrefabUtility.SaveAsPrefabAsset(go,dir+"CitadelWeighHouse.prefab")!=null;
}finally{UnityEngine.Object.DestroyImmediate(go);}
