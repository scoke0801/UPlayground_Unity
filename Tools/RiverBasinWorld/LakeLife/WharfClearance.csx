var hull=GameObject.Find("어부집 목선 · 서안 수선 자리").transform;
var next=new Vector3(2471f,hull.position.y,1068.9f);
if((hull.position-next).magnitude>.01f){
if(Vector3.Distance(hull.position,new Vector3(2468.2f,23.992546f,1064.35f))>.01f||Physics.CheckBox(next+Vector3.up*.28f,new Vector3(1.4f,.41f,1.23f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))throw new Exception("수리선 위치 확인");
Undo.RecordObject(hull,"부두 아래 수리선 이설");hull.position=next;
if(PrefabUtility.IsPartOfPrefabInstance(hull))PrefabUtility.RecordPrefabInstancePropertyModifications(hull);
Physics.SyncTransforms();}
int samples=0;
for(float x=2465.9f;x<2481.3f;x+=.15f){
var foot=new Vector3(x,24.92f,1065.35f);
if(Physics.CheckCapsule(foot,foot+Vector3.up*1.02f,.39f,~0,QueryTriggerInteraction.Ignore))throw new Exception("하역로 간섭 "+x);
samples++;}
return samples;
