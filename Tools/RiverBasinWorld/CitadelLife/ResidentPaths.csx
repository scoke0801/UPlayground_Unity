if(!Application.isPlaying||s.name!="RiverBasin4km")throw new Exception("플레이 확인");var player=UPlayGround.Manager.PartyManager.Instance.ActiveCharacter;var motor=player.ActorController.Motor;var cam=Camera.main;
var group=GameObject.Find("성채 생활 시설 일과").transform;
var log=new List<string>{"시설,지점,바닥오차,왕복경로,점유위치,경유충돌"};
foreach(Transform site in group){
var hub=site.Find("마루 경유점").position;
foreach(Transform point in site.Cast<Transform>().Where(c=>c.name.StartsWith("rb_district_"))){
var p=point.position;UnityEngine.AI.NavMeshHit a,b;var path=new UnityEngine.AI.NavMeshPath();
bool found=UnityEngine.AI.NavMesh.SamplePosition(p,out a,.33f,-1);
bool ok=found&&UnityEngine.AI.NavMesh.SamplePosition(hub,out b,.33f,-1)&&UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,-1,path)&&path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete&&UnityEngine.AI.NavMesh.CalculatePath(b.position,a.position,-1,path)&&path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
var blockers=Physics.OverlapCapsule(p+Vector3.up*.52f,p+Vector3.up*1.5f,.5f,-1,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(site)).Select(c=>c.name).Distinct();
var line=Physics.CapsuleCastAll(hub+Vector3.up*.52f,hub+Vector3.up*1.5f,.5f,(p-hub).normalized,(p-hub).magnitude,-1,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(site)).Select(c=>c.collider.name).Distinct();
log.Add(site.name+","+point.name+","+(found?a.distance:-1)+","+ok+","+string.Join("/",blockers.ToArray())+","+string.Join("/",line.ToArray()));}}
System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/points-live.csv",log.ToArray());return log.Count+" "+string.Join("\n",log.Skip(1).Where(l=>!l.EndsWith("True,,")).Take(6).ToArray());
