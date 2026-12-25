// 격리 플레이에서만 실행. 촬영 및 입력 자동화와 동시에 사용하지 않는다.
if(!Application.isPlaying||!Camera.main)throw new Exception("플레이 카메라 확인");
var camera=Camera.main;
var routines=UnityEngine.Object.FindObjectsByType<UPlayGround.Components.LivingWorld.NpcRoutine>(FindObjectsSortMode.None);
var actors=routines.Select(r=>(UPlayGround.NpcActor)new SerializedObject(r).FindProperty("_actor").objectReferenceValue).ToArray();
var participants=actors.Select(a=>a?a.GetComponent<UPlayGround.Simulation.ActorSimulationParticipant>():null).ToArray();
var meshes=actors.Select(a=>a?a.GetComponentsInChildren<SkinnedMeshRenderer>(true):new SkinnedMeshRenderer[0]).ToArray();
var names=new[]{"Main Thread","Render Thread","GPU Frame Time","Draw Calls Count","SetPass Calls Count","Batches Count","Triangles Count","Total Used Memory","GC Allocated In Frame","Physics.Simulate","Animator.Update","NavMeshManager.Update"};
var categories=new[]{Unity.Profiling.ProfilerCategory.Internal,Unity.Profiling.ProfilerCategory.Render,Unity.Profiling.ProfilerCategory.Memory,Unity.Profiling.ProfilerCategory.Scripts,Unity.Profiling.ProfilerCategory.Animation,Unity.Profiling.ProfilerCategory.Physics};
var counters=new Unity.Profiling.ProfilerRecorder[names.Length];
for(int j=0;j<names.Length;j++){
foreach(var cat in categories){
var rec=Unity.Profiling.ProfilerRecorder.StartNew(cat,names[j],1);
if(rec.Valid){counters[j]=rec;break;}
rec.Dispose();}}
int max=300;
var table=new long[max,9+names.Length];int frame=-1,row=0;var start=EditorApplication.timeSinceStartup;
string folder="output/CitadelProgress/";
System.IO.Directory.CreateDirectory(folder);
var path=folder+"profile-"+DateTime.Now.ToString("yyyyMMddHHmmss")+".tsv";
var origin=camera.transform.position;var view=camera.transform.eulerAngles;
EditorApplication.CallbackFunction refresh=null;
Action finish=()=>{
EditorApplication.update-=refresh;
for(int j=0;j<counters.Length;j++)counters[j].Dispose();
var log=new System.Text.StringBuilder();
log.AppendLine("Editor 카메라 "+origin+" "+view+" 품질 "+QualitySettings.GetQualityLevel()+" / -1 미수집");
log.AppendLine("프레임\t프레임시간us\t일과\t활성\t정지\t렌더러관측주민\t스킨활성\t예약실패누계\t이동실패누계\t"+string.Join("\t",names));
for(int i=0;i<row;i++){for(int j=0;j<table.GetLength(1);j++){if(j>0)log.Append('\t');log.Append(table[i,j]);}log.AppendLine();}
System.IO.File.WriteAllText(path,log.ToString());};
refresh=()=>{
if(!Application.isPlaying||!camera||EditorApplication.timeSinceStartup-start>120||row==max){finish();return;}
if(Time.frameCount==frame)return;frame=Time.frameCount;
try{
table[row,0]=frame;table[row,1]=(long)(Time.unscaledDeltaTime*1000000);table[row,2]=routines.Length;
for(int i=0;i<actors.Length;i++){
if(!actors[i]||!routines[i])continue;
if(participants[i]&&participants[i].IsSuspended)table[row,4]++;
else if(actors[i].isActiveAndEnabled)table[row,3]++;
bool visible=false;
foreach(var mesh in meshes[i])if(mesh&&mesh.enabled&&mesh.gameObject.activeInHierarchy){table[row,6]++;if(mesh.isVisible)visible=true;}
if(visible)table[row,5]++;
table[row,7]+=routines[i].ReservationMisses;table[row,8]+=routines[i].BlockedTrips;
}
for(int j=0;j<counters.Length;j++)table[row,9+j]=counters[j].Valid&&counters[j].Count>0?counters[j].LastValue:-1;
row++;
}catch(Exception ex){finish();Debug.LogException(ex);}};
EditorApplication.update+=refresh;
return path;
