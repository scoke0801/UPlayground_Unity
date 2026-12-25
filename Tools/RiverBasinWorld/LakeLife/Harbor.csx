var title="RiverBasin · 호수 마을 공동 부두";
var north=root.Find("LakeHouse_04_02");var old=north.position;
if(GameObject.Find(title)||Mathf.Abs(old.y-23.45f)>.05f)return "기준 위치 확인";
var harbor=new GameObject(title);
try{
Undo.RecordObject(north,"북쪽 수리소 바닥 침수 해소");
north.position=old+north.forward*5f+Vector3.up*.925f;
PrefabUtility.RecordPrefabInstancePropertyModifications(north);
Func<string,Vector3,float,Vector3,Transform> place=(key,p,yaw,size)=>{
var path="Assets/03.Prefabs/Environment/HarborRevision/Harbor_"+key+".prefab";
var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),harbor.transform);
go.transform.position=p;go.transform.rotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=size;
return go.transform;
};
// 수면 24.04m. 두 선대 사이의 하역로는 육지 끝에서 동쪽으로 뻗는다.
foreach(float x in new[]{2469.5f,2477.5f})place("TimberDeck",new Vector3(x,24.46f,1065.35f),90,new Vector3(.59f,1,1));
var boat=place("FishingSkiff",new Vector3(2483.47f,23.82f,1065.35f),0,Vector3.one*.62f);
place("Mooring",new Vector3(2480.89f,24.46f,1064.29f),90,Vector3.one*.69f);
var source=GameObject.Find("LakeLife_06_04").transform;
var basket=GameObject.Find("LakeLife_03_01").transform.GetChild(3);
Action<Transform,Transform,Vector3,float> load=(src,par,pos,ang)=>{
var item=UnityEngine.Object.Instantiate(src,par);item.name=src.name;
item.rotation=par.rotation*Quaternion.Euler(0,ang,0);
var b=item.GetComponentsInChildren<MeshRenderer>().Select(x=>x.bounds).Aggregate((a,d)=>{a.Encapsulate(d);return a;});
item.position+=par.TransformPoint(pos)-new Vector3(b.center.x,b.min.y,b.center.z);
};
foreach(var id in new[]{"04_01","04_02"}){
var h=root.Find("LakeHouse_"+id);
var g=new GameObject("LakeLife_"+id).transform;g.SetParent(harbor.transform);g.position=h.position;g.rotation=h.rotation;
float side=id=="04_01"?1:-1;
load(source.GetChild(0),g,new Vector3(3.18f*side,.24f,-5.35f),14);
load(source.GetChild(1),g,new Vector3(2.25f*side,.24f,-5.3f),-8);
if(side<0)load(basket,g,new Vector3(-3.2f,.24f,-4.42f),17);
}
load(source.GetChild(0),harbor.transform,new Vector3(2478.6f,24.46f,1066.38f),7);
load(basket,harbor.transform,new Vector3(2479.57f,24.46f,1066.41f),-15);
Undo.RegisterCreatedObjectUndo(harbor,title);
return north.position+" "+string.Join("|",boat.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds.ToString()));
}catch{north.position=old;PrefabUtility.RecordPrefabInstancePropertyModifications(north);UnityEngine.Object.DestroyImmediate(harbor);throw;}
