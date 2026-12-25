var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var file=dir+"Granary.fbx";AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var path=dir+"CitadelGranary.prefab";
var go=PrefabUtility.LoadPrefabContents(path);
try{
var group=go.GetComponent<LODGroup>();var levels=group.GetLODs();
var counts=new List<int>();
for(int i=0;i<3;i++){
string key="VIS_Granary_LOD"+i;var body=go.transform.Find(key);
var limeKey="Lime_Granary_LOD"+i;var wall=go.transform.Find(limeKey);
if(!wall){wall=new GameObject(limeKey).transform;wall.SetParent(go.transform,false);wall.gameObject.AddComponent<MeshFilter>();wall.gameObject.AddComponent<MeshRenderer>();}
int total=0;
foreach(var t in new[]{body,wall}){
var source=model.transform.Find(t.name);
var mesh=source.GetComponent<MeshFilter>().sharedMesh;if(mesh.subMeshCount!=1)throw new Exception("단일 재질 확인");
t.localPosition=source.localPosition;t.localRotation=source.localRotation;t.localScale=source.localScale;
t.GetComponent<MeshFilter>().sharedMesh=mesh;
var mat=AssetDatabase.LoadAssetAtPath<Material>(t==body?dir+"Supply.mat":"Assets/08.Models/Environment/CitadelGuildHall/Materials/Guild_Plaster.mat");
t.GetComponent<MeshRenderer>().sharedMaterials=new[]{mat};total+=(int)mesh.GetIndexCount(0)/3;}
levels[i]=new LOD(levels[i].screenRelativeTransitionHeight,new Renderer[]{body.GetComponent<Renderer>(),wall.GetComponent<Renderer>()});counts.Add(total);}
group.SetLODs(levels);group.RecalculateBounds();
go.transform.Find("COL_Granary").GetComponent<MeshCollider>().sharedMesh=model.transform.Find("COL_Granary").GetComponent<MeshFilter>().sharedMesh;
if(!PrefabUtility.SaveAsPrefabAsset(go,path))throw new Exception("저장 실패");return counts.ToArray();
}finally{PrefabUtility.UnloadPrefabContents(go);}
