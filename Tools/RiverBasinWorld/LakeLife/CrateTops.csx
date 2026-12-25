if(Application.isPlaying||scene.name!="RiverBasin4km")return "편집 전용";
var plank=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ExternalAssets/Environment/Toon Golden Valley/Prefabs/Props/Exterior Props/TGV_Wood_Plank_01A.prefab");
var title="RiverBasin · 호수 마을 손질판";
if(GameObject.Find(title))return "이미 설치";
var group=new GameObject(title);var report=new List<string>();
var old=new Dictionary<Transform,Vector3>();
try{
foreach(var key in new[]{"07_03","07_04","05_02","06_04"}){
var tray=GameObject.Find("손질과 준비 "+key).transform;
var crate=GameObject.Find("LakeLife_"+key).GetComponentsInChildren<MeshFilter>().First(m=>m.name=="Crate_LOD0");
var prop=GameObject.Find("LakeLife_"+key).transform.Cast<Transform>().First(t=>t.name=="LakeCraft_Crate");
var yaw=Quaternion.Euler(0,prop.eulerAngles.y,0);
var local=crate.sharedMesh.bounds;
var boxBounds=new Bounds(Vector3.zero,Vector3.zero);
for(int k=0;k<8;k++){
var corner=Vector3.Scale(local.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1));
boxBounds.Encapsulate(Quaternion.Inverse(yaw)*crate.transform.TransformVector(corner));}
var size=boxBounds.size;
var anchor=crate.GetComponent<MeshRenderer>().bounds;
var parent=new GameObject("손질판 "+key).transform;parent.SetParent(group.transform,false);
parent.position=new Vector3(anchor.center.x,anchor.max.y-.003f,anchor.center.z);
float width=Mathf.Abs(size.x);
float depth=size.z;
if(width<.4f||width>1.4f||depth<.4f||depth>1.4f)throw new Exception(size.ToString());
var boards=new List<Renderer>();
for(int i=0;i<3;i++){
var board=(GameObject)PrefabUtility.InstantiatePrefab(plank,parent);
var t=board.transform;t.rotation=Quaternion.identity;
var r=board.GetComponentInChildren<MeshRenderer>();
var b=r.bounds.size;
if(b.y>Mathf.Min(b.x,b.z)*1.2f)throw new Exception("널판 축 "+b);
var zLong=b.z>b.x;
var target=new Vector3(zLong?depth*.334f:width+.045f,.043f,zLong?width+.045f:depth*.334f);
t.localScale=Vector3.Scale(t.localScale,new Vector3(target.x/b.x,target.y/b.y,target.z/b.z));
var off=t.position-r.bounds.center;t.rotation=yaw*Quaternion.Euler(0,zLong?90:0,0);
t.position=parent.position+yaw*new Vector3(0,.0215f,(i-1)*depth*.338f)+t.rotation*off;
foreach(var c in t.GetComponentsInChildren<Collider>()){c.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
PrefabUtility.RecordPrefabInstancePropertyModifications(t);
if(!board.GetComponentInChildren<LODGroup>()){var lod=board.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.016f,new Renderer[]{r})});lod.RecalculateBounds();}
boards.Add(r);}
var limit=boards.Max(r=>r.bounds.max.y);
old.Add(tray,tray.position);Undo.RecordObject(tray,"손질판 접지");
tray.position+=Vector3.up*(limit+.001f-tray.GetComponentsInChildren<MeshRenderer>().Min(r=>r.bounds.min.y));
var box=new GameObject("상판 충돌").transform;box.SetParent(parent,false);box.rotation=yaw;
var col=box.gameObject.AddComponent<BoxCollider>();
col.center=new Vector3(0,.0215f,0);col.size=new Vector3(width,.043f,depth);
report.Add(key+" "+size+" "+(limit-anchor.max.y));}
Undo.RegisterCreatedObjectUndo(group,title);
return string.Join("|",report);
}catch{foreach(var pair in old)pair.Key.position=pair.Value;UnityEngine.Object.DestroyImmediate(group);throw;}
