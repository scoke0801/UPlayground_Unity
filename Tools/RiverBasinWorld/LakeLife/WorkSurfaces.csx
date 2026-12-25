var title="RiverBasin · 호수 마을 작업 도구";
if(GameObject.Find(title))return "이미 설치";
var extra=new GameObject(title);
try{
var catalog=root.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Local_")).GroupBy(r=>r.name.Split('_')[1]).ToDictionary(g=>g.Key,g=>g.First());
catalog["Pail"]=root.GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("LakeCraft_Bucket_"));
var rows=new[]{"07_03 1 Catch","07_04 0 Fish Fish Fish","07_05 2 Blue","05_02 2 Pail","09_01 2 Book Ink","13_01 0 Jade Honey","10_01 0 Book","06_04 0 Creel"};
foreach(var row in rows){
var data=row.Split(' ');var key=data[0];
var baseProp=GameObject.Find("LakeLife_"+key).transform.GetChild(int.Parse(data[1]));
var support=baseProp.GetComponentsInChildren<MeshRenderer>().First();
var top=support.bounds;
var pivot=new Vector3(top.center.x,top.max.y+.002f,top.center.z);
bool bench=support.name.Contains("Bench");
var g=new GameObject("손질과 준비 "+key);g.transform.SetParent(extra.transform);g.transform.position=pivot;
for(int i=2;i<data.Length;i++){
var src=catalog[data[i]];
var go=new GameObject(data[i]=="Pail"?"LakeCraft_WorkPail":data[i]);go.transform.SetParent(g.transform,false);
var r=go.AddComponent<MeshRenderer>();go.AddComponent<MeshFilter>().sharedMesh=src.GetComponent<MeshFilter>().sharedMesh;
r.sharedMaterials=src.sharedMaterials;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
var t=go.transform;
t.localScale=src.transform.lossyScale;
t.rotation=baseProp.rotation*Quaternion.Euler(0,(i-2)*9,0)*Quaternion.Inverse(src.transform.parent.rotation)*src.transform.rotation;
float scale=(data[i]=="Fish"?.42f:data[i]=="Catch"?.48f:data[i]=="Creel"?.46f:data[i]=="Pail"?.41f:data[i]=="Book"?.24f:.14f);
var box=r.bounds;t.localScale*=scale/Mathf.Max(box.size.x,box.size.y,box.size.z);
box=r.bounds;
var offset=baseProp.right*((bench?-.58f:0)+(data[i]=="Fish"?0:(i-2-(data.Length-3)*.5f)*.26f));
if(data[i]=="Fish")offset+=baseProp.forward*(i-3)*.17f;
t.position+=pivot+offset-new Vector3(box.center.x,box.min.y,box.center.z);
}
var lod=g.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.018f,g.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();
}
Undo.RegisterCreatedObjectUndo(extra,title);
return extra.GetComponentsInChildren<MeshRenderer>().Length;
}catch{UnityEngine.Object.DestroyImmediate(extra);throw;}
