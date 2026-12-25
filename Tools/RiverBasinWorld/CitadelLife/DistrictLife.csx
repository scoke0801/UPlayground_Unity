var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
if(root.Find("마당과 처마"))return "적용됨";
var garden=AssetDatabase.LoadAssetAtPath<GameObject>(craft.Replace("Workshop/","VillageGarden.prefab"));
var samples=new[]{"Bush_03_Green_24","Bush_01_Copper_23","SmallGrass_01_Green_26","FlowerGroup_03","FlowerGroup_02","Iris_01","ForestSmallGrass_Green_27"}.Select(id=>garden.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith(id))).ToArray();
var parent=new GameObject("마당과 처마").transform;parent.SetParent(root);Undo.RegisterCreatedObjectUndo(parent.gameObject,"성채 마당");
var lamps=yard.Find("CitadelWeighHouse/검량소 야간 조명");
var created=new List<Transform>();
try{
Action<Transform,float,float,int,float,float> plant=(site,x,z,id,size,yaw)=>{
var sample=samples[id];var p=site.TransformPoint(x,0,z);p.y=height(p)-.042f;
if(Physics.OverlapSphere(p+Vector3.up*.26f,id<2?.45f:.22f).Any(c=>!(c is TerrainCollider)))return;
var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(sample);var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
if(!asset||asset.GetComponentInChildren<Collider>())return;
var t=((GameObject)PrefabUtility.InstantiatePrefab(asset,parent)).transform;
t.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));t.localScale=sample.localScale*size;
PrefabUtility.RecordPrefabInstancePropertyModifications(t);};
Action<string,float,float,float,float> light=(key,a,b,z,y)=>{
var t=sites.Find(key+" 부지/Citadel"+key);
var pair=UnityEngine.Object.Instantiate(lamps,t,false);created.Add(pair);pair.name="시각 연동 등잔";pair.localPosition=Vector3.zero;pair.localRotation=Quaternion.identity;
Undo.RegisterCreatedObjectUndo(pair.gameObject,"처마등");
int i=0;foreach(Transform fixture in pair){fixture.localPosition=new Vector3(i++==0?a:b,y,z);fixture.localRotation=Quaternion.identity;}};
light("Jail",-1.48f,1.48f,6.34f,2.42f);
light("Barracks",-3.338f,3.338f,1.515f,2.46f);
light("CourtHomes",6.93f,-6.675f,0,2.31f);
var homes=sites.Find("CourtHomes 부지/CitadelCourtHomes/시각 연동 등잔");
homes.GetChild(0).localPosition=new Vector3(6.93f,2.42f,2.06f);homes.GetChild(1).localPosition=new Vector3(-6.675f,2.26f,.65f);
light("MarketArcade",-3.36f,3.36f,1.28f,2.21f);
light("WorkShed",-2.98f,2.98f,1.225f,2.19f);
light("Stable",-3.89f,-7.59f,3.07f,2.33f);
light("Bakehouse",-2.37f,5.63f,1.86f,2.36f);
light("WashCourt",.05f,5.15f,.96f,2.32f);
// 빗물이 모이는 기단 끝과 길에서 먼 담장 귀퉁이 위주로 묶는다.
Action<string,float,float,int,float> patch=(key,x,z,id,yaw)=>{
var t=gardenKeys.Contains(key)?court.Find("Citadel"+key):sites.Find(key+" 부지");
plant(t,x,z,id,.68f,yaw);plant(t,x-.67f,z+.37f,2,.91f,yaw+57);plant(t,x+.57f,z+.28f,3,.77f,yaw-37);};
patch("CourtHomes",6.68f,7.02f,1,71);patch("CourtHomes",-6.46f,6.92f,0,21);
patch("Jail",6.27f,7.94f,6,64);patch("Barracks",-6.44f,6.03f,0,119);
patch("Bakehouse",-6.36f,6.03f,1,146);patch("Stable",7.31f,6.48f,6,168);
patch("WashCourt",-4.96f,5.93f,5,134);patch("WashCourt",-6.91f,3.42f,0,85);
patch("WorkShed",4.73f,1,6,32);patch("MarketArcade",-3.16f,3.4f,1,131);
patch("TeaGarden",-3.72f,2,1,81);patch("TeaGarden",3.48f,-2.4f,0,43);
patch("WatchGarden",-3.6f,-1.91f,0,16);patch("WatchGarden",3.52f,1.86f,6,53);
foreach(var f in root.Find("장터 광장과 과수원").Cast<Transform>().Where(a=>a.name=="PF_Farm_Fence_01"&&a.gameObject.activeInHierarchy)){
plant(f,.38f,.39f,2,.85f,13);plant(f,-.37f,.28f,4,.76f,45);}
var wash=sites.Find("WashCourt 부지");
var mat=AssetDatabase.LoadAssetAtPath<Material>(craft.Replace("Authoring/LakeNext/Workshop/","Production/Water/Surface.mat"));
if(!mat)throw new Exception("수면 확인");
var mesh=new Mesh();mesh.name="세탁장 얕은 물";var vs=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
for(int j=0;j<=24;j++)for(int i=0;i<=16;i++){
float u=i/16f,v=j/24f;vs.Add(new Vector3((u-.5f)*2.54f,.003f*Mathf.Sin(u*14+v*7),(v-.5f)*3.76f));uv.Add(new Vector2(u,v));
int k=vs.Count-1;if(i>0&&j>0)faces.AddRange(new[]{k-18,k-1,k,k-18,k,k-17});}
mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.colors=vs.Select(v=>Color.white).ToArray();
var file=dir+"Water.asset";if(!System.IO.File.Exists(file))AssetDatabase.CreateAsset(mesh,file);
var basin=new GameObject("세척조 수면",typeof(MeshFilter),typeof(MeshRenderer));basin.transform.SetParent(parent);basin.transform.SetPositionAndRotation(wash.TransformPoint(-3.75f,.664f,.34f),wash.rotation);
basin.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
var mr=basin.GetComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
return parent.childCount;
}catch{foreach(var t in created)if(t)Undo.DestroyObjectImmediate(t.gameObject);Undo.DestroyObjectImmediate(parent.gameObject);throw;}
