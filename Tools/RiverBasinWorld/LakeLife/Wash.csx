if(Application.isPlaying||scene.name!="RiverBasin4km"||GameObject.Find("호수 마을 빨랫줄"))return "편집 프리뷰와 기존 배치 확인";
var dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/";
var file=dir+"WashLine.fbx";
if(!System.IO.File.Exists(file))System.IO.File.Copy("Tools/RiverBasinWorld/LakeLifeArt/Wash/WashLine.fbx",file);
AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
var source=AssetDatabase.LoadAssetAtPath<GameObject>(file);
var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/WorldBuilder/LakeIslandArt/LakeOak.mat");
var flax=AssetDatabase.LoadAssetAtPath<Material>("Assets/WorldBuilder/LakeIslandArt/LakeFlax.mat");
if(!wood||!flax||!flax.mainTexture)throw new Exception("목재와 삼베 재질 확인");
var blue=AssetDatabase.LoadAssetAtPath<Material>(dir+"WashIndigo.mat");
if(!blue){blue=new Material(flax);blue.SetColor("_BaseColor",new Color(.34f,.48f,.63f));AssetDatabase.CreateAsset(blue,dir+"WashIndigo.mat");}
var garden=GameObject.Find("RiverBasin · 호수 마을 샛길과 조경");
var path=garden.GetComponentsInChildren<MeshFilter>().First(m=>m.sharedMesh&&m.sharedMesh.name=="VillageTrails");
var trail=path.sharedMesh.vertices.Select(v=>path.transform.TransformPoint(v)).ToArray();
var blocked=scene.GetRootGameObjects().Where(o=>o.name.StartsWith("RiverBasin · 호수 마을")).SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).Select(r=>r.bounds).Where(b=>b.size.magnitude<13&&b.size.y>.28f).ToArray();
var points=GameObject.Find("RiverBasin · 호수 마을 생활 일과").GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true).Select(m=>m.transform.position).ToArray();
var ground=Terrain.activeTerrains;
Func<Vector3,float> height=p=>{var t=ground.First(a=>{var v=p-a.transform.position;return v.x>=0&&v.z>=0&&v.x<a.terrainData.size.x&&v.z<a.terrainData.size.z;});return t.SampleHeight(p)+t.transform.position.y;};
var work=new GameObject("호수 마을 빨랫줄");
try{
foreach(var id in new[]{"03_02","03_05","03_04"}){
var house=root.Find("LakeHouse_"+id);
float score=999;Vector3 spot=house.position;Quaternion rotation=house.rotation;
foreach(float z in new[]{6.6f,7.6f,-8.1f,-9.6f})foreach(float x in new[]{-4.6f,4.6f,6.3f,-6.3f,2.6f,-2.6f}){
var p=house.TransformPoint(x,0,z);p.y=height(p);
if(Mathf.Abs(p.y-house.position.y)>.9f||trail.Any(v=>(v-p).sqrMagnitude<5.8f)||points.Any(v=>(v-p).sqrMagnitude<6.25f)||blocked.Any(b=>b.SqrDistance(p)<3.1f))continue;
var q=house.rotation*Quaternion.Euler(0,x>0?13:-9,0);
var d=q*Vector3.right*1.23f;
float left=height(p-d),right=height(p+d);
float err=Mathf.Abs(left-right)+Mathf.Abs((left+right)*.5f-p.y);
if(err>.045f||err>=score||Physics.OverlapBox(p+Vector3.up*.94f,new Vector3(1.68f,.88f,.9f),q).Any(a=>!(a is TerrainCollider)&&!a.isTrigger))continue;
score=err;spot=p;spot.y=(left+right)*.5f-.014f;rotation=q;}
if(score>1)continue;
var g=new GameObject("Wash_"+id);g.transform.SetParent(work.transform);g.transform.SetPositionAndRotation(spot,rotation);
var levels=new List<LOD>();
foreach(var mf in source.GetComponentsInChildren<MeshFilter>().Where(a=>a.name.StartsWith("WashLine_LOD")).OrderBy(a=>a.name)){
var meshPath=dir+mf.name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
if(!mesh){mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name=mf.name;AssetDatabase.CreateAsset(mesh,meshPath);}
if(mesh.subMeshCount!=3)throw new Exception("천 재질 슬롯 확인");
var child=new GameObject(mf.name);child.transform.SetParent(g.transform,false);child.transform.localScale=mf.transform.lossyScale;child.transform.localRotation=mf.transform.rotation;child.transform.localPosition=mf.transform.position;
child.AddComponent<MeshFilter>().sharedMesh=mesh;var r=child.AddComponent<MeshRenderer>();r.sharedMaterials=new[]{wood,flax,blue};
if(Mathf.Abs(r.bounds.min.y-spot.y)>.04f||Mathf.Abs(r.bounds.size.y-1.72f)>.12f)throw new Exception("기둥 접지와 축 확인");
levels.Add(new LOD(levels.Count==0?.11f:.028f,new Renderer[]{r}));}
if(levels.Count!=2)throw new Exception("빨랫줄 단계 수");
foreach(int s in new[]{-1,1}){var post=g.AddComponent<CapsuleCollider>();post.radius=.065f;post.height=1.72f;post.center=new Vector3(s*1.23f,.86f,0);}
var lod=g.AddComponent<LODGroup>();lod.SetLODs(levels.ToArray());lod.RecalculateBounds();
if(work.transform.childCount>=2)break;
}
if(work.transform.childCount==0)throw new Exception("안전 후보 없음");
Undo.RegisterCreatedObjectUndo(work,work.name);
return string.Join("|",work.transform.Cast<Transform>().Select(t=>t.name+t.position));
}catch{UnityEngine.Object.DestroyImmediate(work);throw;}
