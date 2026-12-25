var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var life=root.Find("남문 일과");var logs=new List<string>();
foreach(Transform b in life){if(b.name!="Buyer"&&b.name!="CargoWorker")continue;
foreach(Transform t in b){var p=t.position;if(p.x<2448||p.x>2454)continue;
p.y=height(p);UnityEngine.AI.NavMeshHit hit;
if(!UnityEngine.AI.NavMesh.SamplePosition(p,out hit,.3f,-1))throw new Exception(t.name+" "+p);
Undo.RecordObject(t,"검량소 일과 높이 맞춤");t.position=hit.position;PrefabUtility.RecordPrefabInstancePropertyModifications(t);logs.Add(t.name+" "+t.position);}}
float max=-100;
foreach(var f in root.GetComponentsInChildren<MeshFilter>().Where(x=>x.name=="하부 석축")){
var vs=f.sharedMesh.vertices;for(int i=0;i<vs.Length;i+=4)for(int j=0;j<=32;j++){
var p=f.transform.TransformPoint(Vector3.Lerp(vs[i+2],vs[i+3],j/32f));max=Mathf.Max(max,p.y-height(p));}}
logs.Add("기단 아래 최대 편차 "+max);
return logs.ToArray();
