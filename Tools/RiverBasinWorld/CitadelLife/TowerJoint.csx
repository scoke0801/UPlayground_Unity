if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelDistricts/";var file=dir+"CornerTower.fbx";var path=dir+"CitadelCornerTower.prefab";
AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/03.Prefabs/Environment/WorldCities/StonegateEast/StonegateEast.mat");
if(!stone||!stone.mainTexture||!model)throw new Exception("성벽 원본 확인");
var go=PrefabUtility.LoadPrefabContents(path);
try{
var group=go.GetComponent<LODGroup>();var levels=group.GetLODs();
foreach(Transform src in model.transform){
var child=go.transform.Find(src.name);
if(!child&&src.name.StartsWith("Stone_")){
child=new GameObject(src.name,typeof(MeshRenderer),typeof(MeshFilter)).transform;child.SetParent(go.transform,false);}
if(!child)throw new Exception(src.name);
child.localPosition=src.localPosition;child.localRotation=src.localRotation;child.localScale=src.localScale;
if(src.name=="Entry")continue;
var mesh=src.GetComponent<MeshFilter>().sharedMesh;
if(src.name=="COL_CornerTower"){child.GetComponent<MeshCollider>().sharedMesh=mesh;continue;}
child.GetComponent<MeshFilter>().sharedMesh=mesh;
if(src.name.StartsWith("Stone_"))child.GetComponent<MeshRenderer>().sharedMaterial=stone;}
for(int i=0;i<levels.Length;i++){var rs=go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.EndsWith("_LOD"+i)).ToArray();if(rs.Length!=3||rs.Any(r=>!r.sharedMaterial||!r.GetComponent<MeshFilter>().sharedMesh))throw new Exception("LOD"+i);levels[i].renderers=rs;}
group.SetLODs(levels);group.RecalculateBounds();
if(!PrefabUtility.SaveAsPrefabAsset(go,path))throw new Exception("프리팹 저장 오류");return group.size;
}finally{PrefabUtility.UnloadPrefabContents(go);}
