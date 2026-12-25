// 마당은 동별 작업 순서대로 둔다. 진행 방향 한쪽을 작업자 통로로 남긴다.
var recipes=new Dictionary<string,string>{
{"03_01","jar jug bucket basket"},{"03_02","log basket stool"},{"03_03","chest jar jug tub"},{"03_04","pail stool"},{"03_05","bench basket bucket"},{"03_06","log tub pail basket"},
{"04_01","bench rope box"},{"04_02","crate rope tub"},
{"05_01","dry sack bag"},{"05_02","tub sack crate"},{"05_03","dry bucket basket"},{"05_04","sack crate basket"},{"05_05","dry crate bag"},
{"06_01","net rope basket"},{"06_02","stool rope tub"},{"06_03","net box pail"},{"06_04","crate rope stool"},
{"07_01","tub pail basket"},{"07_02","box basket bucket"},{"07_03","cart crate pail"},{"07_04","crate tub basket stool"},{"07_05","bench bucket box"},
{"08_01","table chair stool"},{"08_02","table stool chair jar"},
{"09_01","board bench box"},{"10_01","bench chest basket"},{"11_01","log jar jug bucket"},{"11_02","tub log basket pail"},{"12_01","jar jug herb"},{"13_01","bench chest herb bucket"}};
var catalog=new Dictionary<string,string>{
{"dry","CatchRack"},{"jar","LakeCraft_Jar"},{"jug","LakeCraft_SmallJar"},{"pail","LakeCraft_Bucket"},{"bucket","LakeCraft_Bucket"},{"basket","PF_Farm_Basket_01"},{"stool","LakeCraft_Stool"},{"chair","Chair_01A"},{"chest","Wood_Chest_01A"},{"tub","LakeCraft_Barrel"},{"crate","LakeCraft_Crate"},{"box","LakeCraft_Box"},{"log","PF_Farm_GenTree_LogBundle_01"},{"bench","Bench_01A"},{"table","Table_01A"},{"rope","Rope_01A"},{"net","NetRack"},{"bag","Sack_02A"},{"sack","Sack_01A"},{"cart","WheelBarrow_01A"},{"board","Wood_Signpost_01A"},{"herb","PF_Farm_BasilPot_01"}};
var sizes=new Dictionary<string,float>{{"dry",2.3f},{"jar",.84f},{"jug",.56f},{"pail",.42f},{"bucket",.48f},{"basket",.57f},{"stool",.46f},{"chair",.94f},{"chest",1.04f},{"tub",.97f},{"crate",.85f},{"box",.63f},{"log",1.45f},{"bench",1.78f},{"table",1.67f},{"rope",.66f},{"net",2.45f},{"bag",.52f},{"sack",.76f},{"cart",1.86f},{"board",1.78f},{"herb",.49f}};
var title="RiverBasin · 호수 마을 생활 마당";
if(pass==2){
title+=" 보완";recipes=new Dictionary<string,string>{{"05_05","sack bag"},{"06_03","rope stool"},{"07_02","pail basket"}};
}
if(pass==3){
title="RiverBasin · 호수 마을 텃밭과 경계";
recipes=new Dictionary<string,string>{{"03_01","fence carrot radish"},{"03_02","pumpkin radish"},{"03_03","herb planter flower"},{"03_04","carrot beet"},{"03_05","flower herb"},{"03_06","fence pumpkin"},{"08_01","flower planter"},{"08_02","planter flower herb"},{"09_01","fence flower"},{"10_01","flower herb flower"},{"11_01","carrot carrot beet radish"},{"11_02","pumpkin beet radish"},{"12_01","flower flower"},{"13_01","herb herb flower"}};
foreach(var item in new[]{"carrot Carrot_Plant_04 0.6","beet Beetroot_Plant_04 0.55","radish Radish_Plant_04 0.51","pumpkin PumpkinGrown_02 0.84","flower FlowersPot_A_01 0.66","planter Planter_01 0.85","fence Fence_02 2.45"}){
var row=item.Split(' ');catalog[row[0]]="PF_Farm_"+row[1];sizes[row[0]]=float.Parse(row[2],System.Globalization.CultureInfo.InvariantCulture);}
}
var previous=GameObject.Find(title);if(previous!=null)return "이미 배치됨";
var paths=UnityEditor.AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/ExternalAssets/Environment/")&&p.EndsWith(".prefab")).ToLookup(p=>System.IO.Path.GetFileNameWithoutExtension(p));
var garden=GameObject.Find("RiverBasin · 호수 마을 샛길과 조경");
var path=garden.GetComponentsInChildren<MeshFilter>().First(m=>m.sharedMesh!=null&&m.sharedMesh.name=="VillageTrails");
var track=path.sharedMesh.vertices.Select(v=>path.transform.TransformPoint(v)).ToArray();
var shrubs=garden.GetComponentsInChildren<MeshRenderer>().Where(r=>r.bounds.size.magnitude<8&&r.bounds.size.y>.4f).Select(r=>r.bounds).ToArray();
var ground=Terrain.activeTerrains;
System.Func<Vector3,float> height=p=>{var tr=ground.First(t=>{var a=p-t.transform.position;return a.x>=0&&a.z>=0&&a.x<t.terrainData.size.x&&a.z<t.terrainData.size.z;});return tr.SampleHeight(p)+tr.transform.position.y;};
var used=new List<Bounds>();foreach(var g in scene.GetRootGameObjects().Where(a=>a.name.StartsWith("RiverBasin · 호수 마을 생활 마당")))used.AddRange(g.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds));
var work=new GameObject(title);
var notes=new List<string>();
try{
foreach(var pair in recipes){
if(pair.Key.StartsWith("04"))continue;
var h=root.Find("LakeHouse_"+pair.Key);
var bounds=h.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
var group=new GameObject((pass==3?"LakePlot_":"LakeLife_")+pair.Key).transform;group.SetParent(work.transform);group.position=h.position;group.rotation=h.rotation;
var parts=new List<Transform>();var spans=new List<Bounds>();float cursor=0;
foreach(var k in pair.Value.Split(' ')){
var key=catalog[k];var file=key.StartsWith("LakeCraft_")?"Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/"+key+".prefab":k=="dry"?"Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/CatchRack.prefab":k=="net"?"Assets/WorldBuilder/LakeIslandArt/NetRack.fbx":paths[key.StartsWith("PF_")?key:"TGV_"+key].First();
var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(file);
var obj=(GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab);
var x=obj.transform;x.SetParent(group,false);x.rotation=Quaternion.identity;x.position=Vector3.zero;
var rr=obj.GetComponentsInChildren<MeshRenderer>();var b=rr.Select(r=>r.bounds).Aggregate((a,d)=>{a.Encapsulate(d);return a;});
x.localScale*=sizes[k]/Mathf.Max(b.size.x,b.size.y,b.size.z);
x.rotation=Quaternion.Euler(0,(b.size.z>b.size.x&&k!="chair"?90:0)+(parts.Count%2==0?5:-9),0);
b=rr.Select(r=>r.bounds).Aggregate((a,d)=>{a.Encapsulate(d);return a;});
if(rr.Any(r=>r.sharedMaterials.Any(m=>m==null||!m.shader.isSupported)))throw new Exception(file);
if(k=="net")foreach(var r in rr){var materials=r.sharedMaterials;materials[0]=UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/WorldBuilder/LakeIslandArt/LakeOak.mat");r.sharedMaterials=materials;}
var offset=new Vector3(cursor+b.extents.x,0,parts.Count%2==0?0:.34f);
if(k=="chair"||k=="stool"&&pair.Value.StartsWith("table")){
if(pair.Value.StartsWith("table")){offset=new Vector3(spans[0].center.x,0,(parts.Count==1?1:-1)*(spans[0].extents.z+b.extents.z+.19f));}
}
cursor+=b.size.x+.17f;
x.position=offset-b.center+Vector3.up*b.extents.y;parts.Add(x);spans.Add(new Bounds(offset,b.size));
if(obj.GetComponentInChildren<LODGroup>()==null){
var lod=obj.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.016f,rr)});lod.RecalculateBounds();}
if(sizes[k]<.65f)foreach(var r in rr)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
if(sizes[k]>.75f&&obj.GetComponentInChildren<Collider>()==null&&k!="net"){
var box=obj.AddComponent<BoxCollider>();box.center=x.InverseTransformPoint(offset+Vector3.up*b.extents.y);
box.size=new Vector3(b.size.x*.78f,b.size.y*.92f,b.size.z*.78f)/x.lossyScale.x;}
}
var initial=parts.Select(x=>x.position).ToArray();var turns=parts.Select(x=>x.rotation).ToArray();
var best=999f;var result=new List<Vector3>();var rot=h.rotation;
var first=int.Parse(pair.Key.Replace("_",""))%2==0?1:-1;
foreach(var side in new[]{first,-first})foreach(float dz in new[]{-2.1f,0f,2.4f,4f,-3.7f,5.3f,-5.1f,1.1f,-1f})foreach(float gap in new[]{1.45f,2.25f,3.3f,4.4f}){
var q=h.rotation*Quaternion.Euler(0,-90*side,0);
var start=h.TransformPoint(side*(bounds.extents.x+gap),0,dz)-q*Vector3.right*(cursor*.5f);
var nearby=track.Where(v=>(v-h.position).sqrMagnitude<400).ToArray();var trial=new List<Vector3>();float score=gap*.009f+Mathf.Abs(dz+2)*.003f+(side==first?0:.015f);
for(int i=0;i<parts.Count;i++){
var b=spans[i];var p=start+q*b.center;p.y=height(p);
var radius=Mathf.Max(b.extents.x,b.extents.z);
if(Mathf.Abs(p.y-h.position.y)>1.35f||used.Any(a=>a.SqrDistance(p)<(radius+.45f)*(radius+.45f))||shrubs.Any(a=>a.SqrDistance(p)<(radius+.12f)*(radius+.12f))||nearby.Any(v=>(v-p).sqrMagnitude<(radius+.6f)*(radius+.6f)))break;
if(Physics.OverlapSphere(p+Vector3.up*.52f,radius+.28f).Any(c=>!(c is TerrainCollider)&&!c.isTrigger&&!c.transform.IsChildOf(work.transform)&&(previous==null||!c.transform.IsChildOf(previous.transform))))break;
var rises=new List<float>{p.y};foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})rises.Add(height(p+q*new Vector3(sx*b.extents.x*.82f,0,sz*b.extents.z*.82f)));
var slope=rises.Max()-rises.Min();if(slope>(pass==3?.17f:.12f))break;score+=slope;
p.y=rises.Average()-(pass==3?.025f:.008f);trial.Add(p);
}
if(trial.Count==parts.Count&&score<best){result=trial;rot=q;best=score;}
}
if(result.Count==0){notes.Add(pair.Key);UnityEngine.Object.DestroyImmediate(group.gameObject);continue;}
for(int i=0;i<parts.Count;i++){var x=parts[i];x.rotation=rot*turns[i];x.position=result[i]+rot*(initial[i]-spans[i].center);
used.Add(new Bounds(result[i],Vector3.one*spans[i].size.magnitude));}
}

UnityEditor.Undo.RegisterCreatedObjectUndo(work,title);
return work.transform.childCount+" "+used.Count+" 제외 "+string.Join(",",notes);
}catch{UnityEngine.Object.DestroyImmediate(work);throw;}
