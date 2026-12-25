var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CitadelSupply/Supply.mat");
var file=dir+"Furnishings.fbx";
AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var parts=model.GetComponentsInChildren<MeshFilter>().ToDictionary(f=>f.name);
var old=root.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh&&AssetDatabase.GetAssetPath(f.sharedMesh).Contains("/StonegateTown/SpacePass/")&&parts.ContainsKey("VIS_"+f.sharedMesh.name.Split('.')[0]+"_LOD0")).ToArray();

if(old.Length==0)return "기존 교체 유지";
if(!mat||parts.Count!=45||old.Length!=81)throw new Exception("대상 확인 "+old.Length);
Undo.IncrementCurrentGroup();var g=Undo.GetCurrentGroup();
try{
foreach(var f in old){
var key=f.sharedMesh.name.Split('.')[0];var mr=f.GetComponent<MeshRenderer>();
if(!mr||mr.GetComponentInParent<LODGroup>()||mr.sharedMaterials.Length!=1)throw new Exception(key+" 구조 확인");
var group=Undo.AddComponent<LODGroup>(f.gameObject);
var levels=new List<LOD>();
for(int i=0;i<3;i++){
var source=parts["VIS_"+key+"_LOD"+i];var mesh=source.sharedMesh;
if(mesh.subMeshCount!=1||!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))throw new Exception(source.name);
MeshRenderer view;
if(i==0){
view=mr;Undo.RecordObjects(new UnityEngine.Object[]{f,mr},"직물과 그릇 교체");
f.sharedMesh=mesh;mr.sharedMaterial=mat;
PrefabUtility.RecordPrefabInstancePropertyModifications(f);PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
}else{
var child=new GameObject(source.name,typeof(MeshFilter),typeof(MeshRenderer));child.transform.SetParent(f.transform,false);
child.layer=f.gameObject.layer;child.GetComponent<MeshFilter>().sharedMesh=mesh;
view=child.GetComponent<MeshRenderer>();view.sharedMaterial=mat;view.shadowCastingMode=mr.shadowCastingMode;Undo.RegisterCreatedObjectUndo(child,"집기 원경");}
levels.Add(new LOD(new[]{.24f,.087f,.011f}[i],new Renderer[]{view}));}
group.SetLODs(levels.ToArray());group.RecalculateBounds();}
Undo.CollapseUndoOperations(g);return old.Length;
}catch{Undo.RevertAllDownToGroup(g);throw;}
