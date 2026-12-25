var folder="docs/work-status/evidence/river-basin-settlements/life/";
var life=GameObject.Find("RiverBasin · 호수 마을 생활 일과").transform;
var report=new List<string>{"일과,활성,대피점,경유점,작업점간최대높이차,액터"};
foreach(Transform b in life){
var so=new SerializedObject(b.GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>());
var points=b.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true);
var via=b.Cast<Transform>().Count(x=>x.name.StartsWith("경유"));
if(via>0){
if(!so.FindProperty("_joinFromCurrentPosition").boolValue)throw new Exception("경유점 합류 설정 확인 "+b.name);}
var diff=points.Max(a=>a.transform.position.y)-points.Min(a=>a.transform.position.y);
report.Add(b.name+","+b.gameObject.activeSelf+","+points.Count(x=>x.IsSheltered)+","+via+","+diff.ToString("F2")+","+so.FindProperty("_actor").objectReferenceValue.name);
}
System.IO.File.WriteAllLines(folder+"residents.csv",report);
var costs=new List<string>{"구역,항목,원본,삼각형,재질슬롯,그림자,충돌체,LOD그룹,좌표X,좌표Y,좌표Z"};
var groups=scene.GetRootGameObjects().Where(g=>g.name.StartsWith("RiverBasin · 호수 마을 생활 마당")||g.name.Contains("공동 부두")||g.name.Contains("텃밭과 경계")||g.name.Contains("호수 마을 처마등")||g.name.Contains("호수 마을 상차림")||g.name.Contains("호수 마을 빨랫줄")||g.name.Contains("호수 마을 작업 도구")||g.name.Contains("호수 마을 손질판")).ToArray();
int missing=0;
foreach(var g in groups)foreach(Transform part in g.transform){
foreach(var item in part.GetComponentsInChildren<MeshFilter>()){
var r=item.GetComponent<MeshRenderer>();if(!r||!item.sharedMesh||r.sharedMaterials.Any(m=>!m||!m.shader.isSupported)){missing++;continue;}
var mesh=item.sharedMesh;long tri=0;for(int j=0;j<mesh.subMeshCount;j++)tri+=mesh.GetIndexCount(j)/3;
var pos=item.transform.position;
costs.Add(g.name+","+part.name+","+item.name+","+tri+","+r.sharedMaterials.Length+","+r.shadowCastingMode+","+part.GetComponentsInChildren<Collider>().Length+","+part.GetComponentsInChildren<LODGroup>().Length+","+pos.x+","+pos.y+","+pos.z);
}}
System.IO.File.WriteAllLines(folder+"outside.csv",costs);
var routes=new List<string>{"출발,도착,완료,경로점"};
foreach(var key in new[]{"03_01","07_01","08_01","11_01","04_01","04_02","14_01"}){
var h=root.Find("LakeHouse_"+key);
var dest=h.TransformPoint(0,0,key.StartsWith("04")?7.5f:-6);
UnityEngine.AI.NavMeshHit a,b;var nav=new UnityEngine.AI.NavMeshPath();
var ok=UnityEngine.AI.NavMesh.SamplePosition(new Vector3(2317.4f,36.1f,958.8f),out a,2,-1)&&UnityEngine.AI.NavMesh.SamplePosition(dest,out b,3,-1)&&Mathf.Abs(dest.y-b.position.y)<1.5f&&UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,-1,nav)&&nav.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
routes.Add("시작점,"+key+","+ok+","+nav.corners.Length);}
System.IO.File.WriteAllLines(folder+"nav.csv",routes);
return new{missing,meshes=costs.Count-1,routes,shelter=life.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>().Count(x=>x.IsSheltered),lots=groups.Select(g=>g.name+" "+g.transform.childCount+"/"+g.transform.Cast<Transform>().Sum(x=>x.childCount)).ToArray()};
