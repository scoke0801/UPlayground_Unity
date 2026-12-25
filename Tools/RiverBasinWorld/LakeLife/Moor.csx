var dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/";
var path=dir+"MooringLine.fbx";
if(!System.IO.File.Exists(path))System.IO.File.Copy("Tools/RiverBasinWorld/LakeLifeArt/MooringLine.fbx",path);
AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
var f=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>();
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(dir+"MooringLine.asset");
if(!mesh){
mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name="MooringLine";AssetDatabase.CreateAsset(mesh,dir+"MooringLine.asset");}
var parent=GameObject.Find("RiverBasin · 호수 마을 공동 부두").transform;
if(parent.Find("계류 밧줄"))return "이미 설치";
var obj=new GameObject("계류 밧줄");var t=obj.transform;t.SetParent(parent);var anchor=new Vector3(2480.89f,24.46f,1064.29f);
t.position=anchor+f.transform.position;t.rotation=f.transform.rotation;t.localScale=f.transform.lossyScale;
obj.AddComponent<MeshFilter>().sharedMesh=mesh;var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/WorldBuilder/LakeIslandArt/LakeFlax.mat");
var expected=new Vector3(.74536f,.1918f,.17734f);
var delta=r.bounds.center-anchor;
if(delta.x<0){var scale=t.localScale;scale.x*=-1;t.localScale=scale;}
if(delta.z<0){var scale=t.localScale;scale.z*=-1;t.localScale=scale;}
delta=r.bounds.center-anchor;
if((delta-expected).magnitude>.012f){UnityEngine.Object.DestroyImmediate(obj);return delta.ToString();}
var lod=obj.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.039f,new Renderer[]{r})});lod.RecalculateBounds();
Undo.RegisterCreatedObjectUndo(obj,obj.name);return delta.ToString();
