if(Application.isPlaying||scene.name!="RiverBasin4km")throw new Exception("편집 모드 확인");
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var keys=new Dictionary<string,string>{
{"TGV_Jar_01A","Jar"},{"TGV_Jar_01B","SmallJar"},
{"TGV_Wood_Barrel_01A","Barrel"},{"TGV_Bucket_01A","Bucket"},{"TGV_Bucket_02A","Bucket"},
{"TGV_Wood_Crate_01A","Crate"},{"TGV_Wood_Crate_02A","Box"},{"TGV_Stool_01A","Stool"},
{"Local_Cask_","Barrel"},{"Local_Pail_","Bucket"}};
Func<string,string> kind=name=>keys.Where(x=>name.StartsWith(x.Key)).Select(x=>x.Value).FirstOrDefault();
var sources=keys.Values.Distinct().ToDictionary(k=>k,k=>AssetDatabase.LoadAssetAtPath<GameObject>(dir+"LakeCraft_"+k+".prefab"));
if(sources.Values.Any(v=>!v))throw new Exception("신규 모델을 먼저 연결하세요");
var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Workshop.mat");
var roots=scene.GetRootGameObjects().Where(g=>g.name.StartsWith("RiverBasin · 호수 마을 생활 마당")||g.name.EndsWith("호수 마을 공동 부두")).ToArray();
var old=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>kind(t.name)!=null&&kind(t.parent.name)==null).ToArray();
var houses=root.Cast<Transform>().Where(h=>h.Find("Interior")).ToArray();
var inside=houses.SelectMany(h=>h.Find("Interior").Cast<Transform>()).Count(t=>kind(t.name)!=null);
if(old.Length!=0&&old.Length!=46)throw new Exception("외부 대상 수 "+old.Length+" "+string.Join(",",old.GroupBy(t=>t.name).Select(g=>g.Key+g.Count())));
if(inside>58)throw new Exception("실내 대상 수 확인");
var notes=new List<string>();
var backup="output/LakeLife/CraftBackup/";
System.IO.Directory.CreateDirectory(backup);
foreach(var house in houses){
if(!house.Find("Interior").Cast<Transform>().Any(x=>kind(x.name)!=null))continue;
var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(house);
if(!path.StartsWith("Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/LakeHouse_"))throw new Exception(path);
if(!System.IO.File.Exists(backup+house.name+".prefab"))System.IO.File.Copy(path,backup+house.name+".prefab");
var prefab=PrefabUtility.LoadPrefabContents(path);
try{
foreach(Transform t in prefab.transform.Find("Interior")){
string id=kind(t.name);if(id==null)continue;
var filter=t.GetComponentInChildren<MeshFilter>();
var prev=filter.sharedMesh.bounds;
var dst=dir+"Interior_"+id+".asset";
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(dst);
if(!mesh){
mesh=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<Mesh>(dir+id+"_LOD1.asset"));mesh.name="Interior_"+id;
var b=mesh.bounds;var p=mesh.vertices;var normals=mesh.normals;
var scale=new Vector3(prev.size.x/b.size.x,prev.size.y/b.size.y,prev.size.z/b.size.z);
for(int j=0;j<p.Length;j++){p[j]=prev.center+Vector3.Scale(p[j]-b.center,scale);var n=normals[j];normals[j]=new Vector3(n.x/scale.x,n.y/scale.y,n.z/scale.z).normalized;}
mesh.vertices=p;mesh.normals=normals;mesh.RecalculateBounds();mesh.RecalculateTangents();
AssetDatabase.CreateAsset(mesh,dst);}
if((mesh.bounds.size-prev.size).magnitude>.01f)throw new Exception(t.name+" 치수 확인");
filter.sharedMesh=mesh;filter.GetComponent<MeshRenderer>().sharedMaterials=new[]{mat};
t.name="LakeCraft_"+id+t.name.Substring(t.name.LastIndexOf('_'));
}
if(!PrefabUtility.SaveAsPrefabAsset(prefab,path))throw new Exception(path);
}finally{PrefabUtility.UnloadPrefabContents(prefab);}
}
int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("마당 생활 용기 교체");
try{
foreach(var t in old){
string id=kind(t.name);
var origin=t.parent;var index=t.GetSiblingIndex();
var localBounds=new Bounds();bool init=false;
foreach(var filter in t.GetComponentsInChildren<MeshFilter>()){
var bounds=filter.sharedMesh.bounds;
for(int i=0;i<8;i++){
var corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
var v=Quaternion.Inverse(t.rotation)*(filter.transform.TransformPoint(corner)-t.position);
if(!init){localBounds=new Bounds(v,Vector3.zero);init=true;}else localBounds.Encapsulate(v);}}
var ob=localBounds;
if(!init||ob.size.magnitude>2)throw new Exception(t.name+" 범위 확인");
var obj=(GameObject)PrefabUtility.InstantiatePrefab(sources[id],origin);Undo.RegisterCreatedObjectUndo(obj,"새 생활 용기");
var x=obj.transform;var b=x.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
var basePoint=t.position+t.rotation*new Vector3(ob.center.x,ob.min.y,ob.center.z);
bool turn=(id=="Box"||id=="Crate")&&ob.size.x<ob.size.z;
var dim=turn?new Vector3(ob.size.z,ob.size.y,ob.size.x):ob.size;
if(id=="Jar"||id=="SmallJar"||id=="Barrel"||id=="Stool"||id=="Bucket"){
float fit=Mathf.Min(dim.x/b.size.x,dim.z/b.size.z);
if(id=="Bucket")fit=Mathf.Min(fit,dim.y/b.size.y*1.15f);
x.localScale=Vector3.one*fit;
}else x.localScale=new Vector3(dim.x/b.size.x,dim.y/b.size.y,dim.z/b.size.z);
x.rotation=t.rotation*Quaternion.Euler(0,turn?90:0,0);
x.position=basePoint-x.TransformVector(new Vector3(b.center.x,b.min.y,b.center.z));
x.SetSiblingIndex(index);PrefabUtility.RecordPrefabInstancePropertyModifications(x);
notes.Add(origin.name+","+t.name+","+id+","+x.GetComponentInChildren<MeshRenderer>().bounds.size.ToString("F3").Replace(",","/"));
Undo.DestroyObjectImmediate(t.gameObject);
}
Undo.CollapseUndoOperations(undo);
}catch{Undo.RevertAllDownToGroup(undo);throw;}
if(notes.Count>0)System.IO.File.WriteAllLines("docs/work-status/evidence/river-basin-settlements/life/craft.csv",new[]{"위치,교체전,교체후,외곽치수"}.Concat(notes));
return new{inside,outside=old.Length,remaining=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>()).Count(t=>kind(t.name)!=null)};
