var title="RiverBasin · 호수 마을 상차림";
if(GameObject.Find(title))return "이미 배치";
var extra=new GameObject(title);var glow=GameObject.Find("RiverBasin · 호수 마을 처마등");
var so=new SerializedObject(glow.GetComponent<UPlayGround.Gameplay.World.WorldTimeFixtureGroup>());
try{
var source=root.Find("LakeHouse_08_01/Interior");
foreach(string key in new[]{"08_01","08_02"}){
var table=GameObject.Find("LakeLife_"+key).transform.GetChild(0);
var b=table.GetComponentInChildren<MeshRenderer>().bounds;
var center=new Vector3(b.center.x,b.max.y+.001f,b.center.z);
var group=new GameObject("상차림 "+key);group.transform.SetParent(extra.transform);group.transform.position=center;
Action<string,float,float> set=(id,x,z)=>{
var child=UnityEngine.Object.Instantiate(source.Find("Local_"+id),group.transform,true);
var r=child.GetComponent<MeshRenderer>();var box=r.bounds;
child.position+=center+table.rotation*new Vector3(x,0,z)-new Vector3(box.center.x,box.min.y,box.center.z);
r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;};
set("Rice_2",-.41f,.23f);set("Flask_4",.38f,-.21f);
if(key=="08_01"){set("Blue_3",-.21f,-.25f);set("Honey_5",.21f,.12f);}
else set("Dish_12",.19f,.15f);
var lod=group.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.036f,group.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();}
var postFile=AssetDatabase.FindAssets("TGV_Wood_Pillar_01A t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First(p=>p.EndsWith("/TGV_Wood_Pillar_01A.prefab"));
var post=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(postFile),extra.transform);
var pos=new Vector3(2477.6f,24.46f,1066.68f);
var timber=post.GetComponentInChildren<MeshRenderer>();var size=timber.bounds.size;
post.transform.localScale=Vector3.Scale(post.transform.localScale,new Vector3(.19f/size.x,2.62f/size.y,.19f/size.z));
var pb=timber.bounds;post.transform.position+=pos-new Vector3(pb.center.x,pb.min.y,pb.center.z);
var lamp=UnityEngine.Object.Instantiate(glow.transform.Find("LakeLight_08_01"),extra.transform,true);
lamp.name="하역 등불";lamp.rotation=Quaternion.LookRotation(Vector3.back);
var bracket=lamp.Find("벽 철물 받침");
lamp.position+=pos+new Vector3(0,2.26f,-.08f)-bracket.TransformPoint(Vector3.back*.5f);
var point=lamp.GetComponentInChildren<Light>(true);point.range=3.15f;point.intensity=.92f;
Action<string,UnityEngine.Object> add=(field,obj)=>{var a=so.FindProperty(field);int i=a.arraySize;a.arraySize++;a.GetArrayElementAtIndex(i).objectReferenceValue=obj;};
add("_lights",point);add("_emitters",lamp.Find("따뜻한 유리").GetComponent<Renderer>());
foreach(var l in glow.GetComponentsInChildren<Light>(true)){
Undo.RecordObject(l,"시설별 조도");var key=l.transform.parent.name;
l.intensity=key.Contains("08_")?1.65f:key.Contains("12_")?.68f:key.Contains("04_")?1.2f:1.08f;}
foreach(var t in GameObject.Find("LakeLife_06_01").transform.GetChild(0).GetComponentsInChildren<MeshRenderer>()){
var mats=t.sharedMaterials;if(mats.Length!=3)continue;Undo.RecordObject(t,"어망 지주");mats[0]=AssetDatabase.LoadAssetAtPath<Material>("Assets/WorldBuilder/LakeIslandArt/LakeOak.mat");t.sharedMaterials=mats;PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
so.ApplyModifiedProperties();Undo.RegisterCreatedObjectUndo(extra,title);
return timber.bounds.ToString()+" "+point.transform.position;
}catch{UnityEngine.Object.DestroyImmediate(extra);throw;}
