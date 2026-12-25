var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var boxes=root.Find("중성 장터와 공방").Cast<Transform>().Where(t=>t.name=="LakeCraft_Crate").ToArray();
var tr=Terrain.activeTerrains.First(t=>t.name=="Terrain_4_3");
Func<Vector3,float> y=p=>tr.SampleHeight(p)+tr.transform.position.y;
var log=new List<string>();
foreach(var t in boxes){
var start=t.position;var rot=t.rotation;var box=t.GetComponent<BoxCollider>();
float best=100;var dest=start;var turn=rot;
for(int j=0;j<=10;j++)for(int k=0;k<(j==0?1:24);k++){
var p=start+Quaternion.Euler(0,k*15,0)*Vector3.forward*(j*.31f);p.y=y(p);
Vector3 dx=Vector3.right*.45f,dz=Vector3.forward*.45f;
dx.y=(y(p+dx)-y(p-dx))*.5f;dz.y=(y(p+dz)-y(p-dz))*.5f;
var n=Vector3.Cross(dz,dx).normalized;float angle=Vector3.Angle(n,Vector3.up);
if(angle>12)continue;
var r=Quaternion.FromToRotation(Vector3.up,n)*rot;
var e=Vector3.Scale(box.size,t.lossyScale)*.5f;
float low=100,high=-100;
foreach(float x in new[]{-e.x,0,e.x})foreach(float z in new[]{-e.z,0,e.z}){
var a=p+r*new Vector3(x,0,z);var diff=a.y-y(a);low=Mathf.Min(low,diff);high=Mathf.Max(high,diff);}
if(high-low>.085f)continue;
p.y-=high-.009f;
if(Physics.OverlapBox(p+n*(e.y+.06f),e+Vector3.one*.045f,r,-1,QueryTriggerInteraction.Ignore).Any(c=>c!=box&&!(c is TerrainCollider)))continue;
var score=j*.1f+angle*.046f+(high-low)*4;
if(score<best){best=score;dest=p;turn=r;}}
if(best<100){Undo.RecordObject(t,"화물 하단 접지");t.SetPositionAndRotation(dest,turn);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
log.Add(start+" -> "+dest+" "+best);}
return log.ToArray();
