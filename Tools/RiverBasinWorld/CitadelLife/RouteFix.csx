var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var life=root.Find("남문 일과");
if(!life||!life.Find("CargoWorker"))throw new Exception("일과 확인");
var b=life.Find("CargoWorker");
var src=b.GetChild(2).position;var dst=b.GetChild(0).position;
var terrain=Terrain.activeTerrains.First(t=>t.name=="Terrain_4_3");
var mid=new Vector3(2451.14f,0,1722.2f);mid.y=terrain.SampleHeight(mid)+terrain.transform.position.y+.02f;
var via=b.Find("정면 진입 0");
var report=new List<string>();var chain=new[]{src,mid,via.position,dst};
for(int i=1;i<chain.Length;i++){
var from=chain[i-1];var to=chain[i];var diff=to-from;
var route=new UnityEngine.AI.NavMeshPath();
if(Math.Abs(diff.y)>.49f||!UnityEngine.AI.NavMesh.CalculatePath(from,to,-1,route)||route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new Exception("경유 높이와 경로 "+from+" "+to);
report.Add(from+" -> "+to+" "+route.status);}
var so=new SerializedObject(b.GetComponent<UPlayGround.Components.LivingWorld.NpcRoutine>());
var arr=so.FindProperty("_steps").GetArrayElementAtIndex(0).FindPropertyRelative("waypoints");
if(!b.Find("창고 복귀")){
var wp=new GameObject("창고 복귀").transform;wp.SetParent(b,false);wp.position=mid;
Undo.RegisterCreatedObjectUndo(wp.gameObject,"복귀점");arr.arraySize=2;arr.GetArrayElementAtIndex(0).objectReferenceValue=wp;arr.GetArrayElementAtIndex(1).objectReferenceValue=via;so.ApplyModifiedProperties();}
return report.ToArray();
