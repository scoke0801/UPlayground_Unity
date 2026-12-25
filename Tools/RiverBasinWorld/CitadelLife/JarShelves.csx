var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
var market=root.Find("중성 장터와 공방");
var old=market.Cast<Transform>().Where(t=>t.name=="Deco_Jar_Terrace").ToArray();
if(old.Length==0)return "적용됨";
var supply=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/CitadelSupply/Supply.mat");
var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/08.Models/Environment/CitadelGuildHall/Materials/Guild_Stone.mat");
var styles=new[]{"LLsLs","sLLB","LsLs","LLLs","LsLBs","LLsL"};
var designs=new List<GameObject>();
foreach(var id in new[]{"JarShelfA","JarShelfB","JarShelfC"}){
var path=dir+id+".fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);var go=new GameObject(id);
try{var group=go.AddComponent<LODGroup>();var levels=new List<LOD>();
foreach(var f in source.GetComponentsInChildren<MeshFilter>()){
var t=new GameObject(f.name).transform;t.SetParent(go.transform,false);t.localPosition=f.transform.localPosition;t.localRotation=f.transform.localRotation;t.localScale=f.transform.localScale;
if(f.name.StartsWith("COL_")){t.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;continue;}
t.gameObject.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=f.name.StartsWith("Stone_")?stone:supply;}
for(int i=0;i<3;i++)levels.Add(new LOD(new[]{.17f,.052f,.012f}[i],go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.EndsWith("LOD"+i)).ToArray()));
group.SetLODs(levels.ToArray());group.RecalculateBounds();
designs.Add(PrefabUtility.SaveAsPrefabAsset(go,dir+id+".prefab"));
}finally{UnityEngine.Object.DestroyImmediate(go);}}
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
int n=0;var log=new List<string>();
foreach(var t in old){
if(!t.gameObject.activeSelf)continue;
if(t.childCount!=0||t.GetComponents<Component>().Length!=4)throw new Exception(t.name);
var parent=new GameObject("장독대 "+(n+1)).transform;Undo.RegisterCreatedObjectUndo(parent.gameObject,"장독대 교체");parent.SetParent(market);parent.SetPositionAndRotation(t.position,t.rotation);
float high=0,low=0,best=float.MaxValue;var at=t.position;var face=t.rotation;
// 가장 가까운 완만한 마당 안에서 건물과 골목 입구를 피한다.
for(int ring=0;ring<=7;ring++)for(int a=0;a<(ring==0?1:16);a++)for(int turn=0;turn<2;turn++){
var p=t.position+Quaternion.Euler(0,22.5f*a,0)*Vector3.forward*(ring*.55f);
var rot=t.rotation*Quaternion.Euler(0,turn*90,0);float hi=-500,lo=500;
for(int i=-4;i<=4;i++)for(int j=-3;j<=3;j++){float y=height(p+rot*new Vector3(i*.332f,0,j*.3f));hi=Mathf.Max(hi,y);lo=Mathf.Min(lo,y);}
if(hi-lo>.94f)continue;
float cost=ring*.24f+hi-lo+turn*.035f;if(cost>=best)continue;
p.y=hi-.065f;
if(Physics.OverlapBox(p+Vector3.up*.56f,new Vector3(1.38f,.485f,.96f),rot,-1,QueryTriggerInteraction.Ignore).Any(c=>!(c is TerrainCollider)&&c.transform!=t))continue;
at=p;face=rot;best=cost;high=hi;low=lo;}
if(best==float.MaxValue)throw new Exception("마당 여유 확인 "+t.position);
parent.SetPositionAndRotation(at,face);
PrefabUtility.InstantiatePrefab(designs[n%3],parent);
var points=new[]{new Vector2(-.83f,-.36f),new Vector2(.02f,-.37f),new Vector2(.82f,-.31f),new Vector2(-.5f,.42f),new Vector2(.44f,.41f)};
int k=0;foreach(char ch in styles[n]){
var file=craft+"LakeCraft_"+(ch=='L'?"Jar":ch=='s'?"SmallJar":"Bucket")+".prefab";
UPlayGround.Tool.Editor.Map.CitadelAssetAudit.CheckSource(file);
var p=points[k];var item=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(file),parent);
item.transform.localPosition=new Vector3(p.x,.179f,p.y);item.transform.localRotation=Quaternion.Euler(0,17*k+23*n,0);
if(!item.GetComponentInChildren<Collider>()){var c=item.AddComponent<BoxCollider>();c.size=new Vector3(.36f,.4f,.36f);c.center=Vector3.up*.21f;}
PrefabUtility.RecordPrefabInstancePropertyModifications(item.transform);k++;}
log.Add(n+" "+parent.position+" "+(high-low));n++;Undo.DestroyObjectImmediate(t.gameObject);}
Undo.CollapseUndoOperations(g);return log.ToArray();
}catch{Undo.RevertAllDownToGroup(g);throw;}
