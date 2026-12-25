var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";

const string label="생활 골목과 길섶";
if(root.Find(label))return "적용됨";
var garden=AssetDatabase.LoadAssetAtPath<GameObject>(craft.Replace("Workshop/","VillageGarden.prefab"));
var samples=new[]{"Bush_03_Green_24","Bush_01_Copper_23","SmallGrass_01_Green_26","FlowerGroup_03","FlowerGroup_02","Iris_01","ForestSmallGrass_Green_27"}.Select(id=>garden.GetComponentsInChildren<Transform>(true).First(t=>t.name.EndsWith(id))).ToArray();
var mat=garden.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh&&AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sharedMesh))=="cb2f40d6a3be2e044a807fdd74d601af").GetComponent<MeshRenderer>().sharedMaterial;
if(!mat||!mat.GetTexture("_Surface")||!mat.GetTexture("_Gravel"))throw new Exception("호수 마을 흙 재질 확인");

var grounds=Terrain.activeTerrains.Select(a=>a.GetComponent<TerrainCollider>()).Where(a=>a&&a.bounds.Intersects(new Bounds(root.Find("성채 생활 시설 · 감옥과 외성 마당/Barracks 부지").position,new Vector3(410,230,450)))).ToArray();
var parent=new GameObject(label).transform;parent.SetParent(root);Undo.RegisterCreatedObjectUndo(parent.gameObject,label);
var report=new List<string>();
try{
// 필지별로 현관, 수레 대기 위치, 뒷마당까지의 사용 흔적을 연결한다. 노견에는 관목과 낮은 풀을 묶는다.
Action<string,float,float,float,float,int> lane=(key,side,front,back,width,id)=>{
var t=root.GetComponentsInChildren<Transform>().Single(item=>item.name=="Citadel"+key);
var rp=t.parent.Find("RoadPoint");
var end=rp?t.InverseTransformPoint(rp.position):new Vector3(0,0,5);
var a=new Vector2(end.x,end.z);var b=new Vector2(side*.68f,front);
var c=new Vector2(side,front-1.32f);var d=new Vector2(side,back);
Func<Vector2,Vector2,Vector2,float> dist=(p,q,r)=>Vector2.Distance(p,q+(r-q)*Mathf.Clamp01(Vector2.Dot(p-q,r-q)/(r-q).sqrMagnitude));
Func<Vector3,Vector3> ground=p=>{RaycastHit h;foreach(var g in grounds)if(g.Raycast(new Ray(p+Vector3.up*30,Vector3.down),out h,65))return h.point;throw new Exception(key+" 지형 "+p);};
var vs=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color32>();var faces=new List<int>();
const int n=99;
for(int j=0;j<89;j++)for(int i=0;i<n;i++){
var p=new Vector2((i-49)*.25f,j*.25f-4.5f);
float noise=(Mathf.PerlinNoise(20+p.x*.83f,20+p.y*.83f)-.5f)*.61f;
float w=Mathf.Min(dist(p,a,b)/width,Mathf.Min(dist(p,b,c)/1.25f,dist(p,c,d)/.79f));
float wear=Mathf.Max((1.26f-w+noise)*.69f, (1.31f-Vector2.Distance(p,b)/2+noise)*.49f);
wear=Mathf.Max(wear,(1.1f-Mathf.Abs(p.x-end.x)/2.6f+noise)*Mathf.Clamp01((end.z-p.y+1)*.62f)*Mathf.Clamp01((p.y-front+2)*.48f));
float alpha=Mathf.SmoothStep(0,.81f,Mathf.Clamp01(wear))*Mathf.Clamp01(Mathf.Min(Mathf.Min(i,98-i),Mathf.Min(j,88-j))*.5f);
var pos=ground(t.TransformPoint(p.x,0,p.y));
vs.Add(pos-t.position+Vector3.up*.016f);uv.Add(new Vector2(pos.x,pos.z)/2.6f);colors.Add(new Color(1,1,1,alpha));
int k=vs.Count-1;if(i==0||j==0||colors[k].a+colors[k-1].a+colors[k-n].a+colors[k-n-1].a==0)continue;
faces.AddRange(new[]{k-n-1,k-1,k,k-n-1,k,k-n});}
var mesh=new Mesh();mesh.name=key+"Lane";
// 투명한 외곽과 사용하지 않는 정점을 제거한다.
var used=faces.Distinct().ToArray();var map=new int[vs.Count];for(int k=0;k<used.Length;k++)map[used[k]]=k;
mesh.vertices=used.Select(k=>vs[k]).ToArray();mesh.uv=used.Select(k=>uv[k]).ToArray();mesh.colors32=used.Select(k=>colors[k]).ToArray();mesh.SetTriangles(faces.Select(k=>map[k]).ToArray(),0);
mesh.RecalculateNormals();mesh.RecalculateBounds();
var path=dir+mesh.name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
if(saved){if(saved.name!=mesh.name)throw new Exception(path);Undo.RegisterCompleteObjectUndo(saved,label);EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;AssetDatabase.SaveAssetIfDirty(mesh);}else AssetDatabase.CreateAsset(mesh,path);
var obj=new GameObject(key+" 마당",typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(parent);obj.transform.position=t.position;
obj.GetComponent<MeshFilter>().sharedMesh=mesh;var mr=obj.GetComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
int count=0;
Action<float,float,int,float,float> grow=(x,z,m,size,yaw)=>{
var pos=ground(t.TransformPoint(x,0,z));var sample=samples[m];
if(Physics.OverlapSphere(pos+Vector3.up*.25f,m<2?.62f:.23f).Any(h=>!(h is TerrainCollider)))return;
var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(sample));
if(!asset||asset.GetComponentInChildren<Collider>())return;
var sprig=((GameObject)PrefabUtility.InstantiatePrefab(asset,obj.transform)).transform;
sprig.SetPositionAndRotation(pos-Vector3.up*.038f,Quaternion.Euler(0,yaw,0));sprig.localScale=sample.localScale*size;PrefabUtility.RecordPrefabInstancePropertyModifications(sprig);count++;};
float sign=Mathf.Sign(side);
Action<float,float,int,float> tuft=(x,z,m,yaw)=>{grow(x,z,m,.78f,yaw);grow(x+.46f,z-.38f,2,.87f,yaw+67);grow(x-.52f,z+.24f,6,.94f,yaw-21);};
tuft(side+sign*1.44f,back+.3f,id,side*33);
tuft(side+sign*1.56f,front-1.6f,2,back*43);
tuft(-side*.73f,front+1.16f,id==5?5:0,front*27);
grow(-side*.73f+.6f,front+1.51f,id==5?5:4,.78f,29);
report.Add(key+" "+faces.Count/3+" "+count);};
lane("Jail",-9.1f,8,3,1,6);lane("Barracks",8.5f,6,-1.6f,1.12f,0);
lane("Bakehouse",-8.9f,6.6f,.56f,1.21f,1);lane("Stable",-9.97f,6.2f,-1.3f,1.53f,6);
lane("MarketArcade",5.47f,4.4f,.4f,1.72f,1);lane("WorkShed",-5.75f,3.81f,-2.7f,1.36f,2);
lane("CourtHomes",-9.68f,6.3f,-1.9f,.96f,3);lane("WashCourt",-8.15f,6.29f,.38f,1.05f,5);
lane("Warehouse",9.3f,7.41f,1.8f,1.52f,0);lane("Granary",9.3f,7.51f,-1.4f,1.73f,6);
lane("GuardPost",-4.78f,3.6f,.4f,.87f,2);
lane("TeaGarden",3.97f,3.61f,-1.7f,.78f,3);lane("WatchGarden",4.21f,3.71f,-.74f,.88f,1);
return string.Join(" / ",report.ToArray());
}catch{Undo.DestroyObjectImmediate(parent.gameObject);throw;}
