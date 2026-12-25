if(Application.isPlaying)return "편집 모드에서만 검사";
Physics.SyncTransforms();
var csv=new List<string>{"건물,문,각도또는거리,닫힘차단,열림통과,새소품간섭"};
var items=scene.GetRootGameObjects().Where(g=>g.name.Contains("생활 마당")||g.name.Contains("텃밭과 경계")||g.name.Contains("공동 부두")||g.name.Contains("호수 마을 빨랫줄")||g.name.Contains("호수 마을 상차림")||g.name.Contains("호수 마을 손질판")).SelectMany(g=>g.GetComponentsInChildren<Collider>()).Where(c=>!c.isTrigger).ToArray();
int failed=0;
foreach(var door in root.GetComponentsInChildren<MonoBehaviour>().Where(c=>c is UPlayGround.Gameplay.World.HingedDoorInteractable||c is UPlayGround.Gameplay.World.SlidingDoorInteractable)){
var so=new SerializedObject(door);
bool hinge=so.FindProperty("_leaf")!=null;
var parts=(hinge?new[]{"_leaf"}:new[]{"_left","_right"}).Select(k=>(BoxCollider)so.FindProperty(k).objectReferenceValue).ToArray();
var amount=so.FindProperty(hinge?"_openAngle":"_travel").floatValue;
var pivot=parts.Select(p=>p.bounds.center).Aggregate((a,b)=>a+b)/parts.Length;
pivot.y=parts[0].bounds.min.y+.99f;
bool blocked=false,clear=true;var overlap=new HashSet<string>();
for(int i=0;i<=12;i++){
float delta=i*amount/12;
foreach(var leaf in parts){
var t=leaf.transform;var rot=t.rotation*(hinge?Quaternion.Euler(0,delta,0):Quaternion.identity);
var pos=t.position+(hinge?Vector3.zero:t.parent.TransformVector(Vector3.right*delta*(leaf==parts[0]?-1:1)));
var half=Vector3.Scale(leaf.size,t.lossyScale)*.5f;
var local=Quaternion.Inverse(rot)*(pivot-pos)-Vector3.Scale(leaf.center,t.lossyScale);
var dx=Math.Max(0,Math.Abs(local.x)-half.x);var dz=Math.Max(0,Math.Abs(local.z)-half.z);
if(dx*dx+dz*dz<.39f*.39f){if(i==0)blocked=true;if(i==12)clear=false;}
foreach(var item in items){
if(item.bounds.SqrDistance(pos)>16)continue;
Vector3 dir;float depth;
if(Physics.ComputePenetration(leaf,pos,rot,item,item.transform.position,item.transform.rotation,out dir,out depth)&&depth>.005f)overlap.Add(item.name);}
}}
if(!blocked||!clear||overlap.Count>0)failed++;
csv.Add(door.transform.parent.name+","+door.name+","+amount+","+blocked+","+clear+","+string.Join("/",overlap));
}
System.IO.File.WriteAllLines("docs/work-status/evidence/river-basin-settlements/life/doors.csv",csv);
return new{doors=csv.Count-1,failed};
