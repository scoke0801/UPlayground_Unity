var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var yard=root.Find(title);
var previous=root.Find("남문 일과");if(previous&&previous.GetComponentsInChildren<LODGroup>().Length>0)return "이미 반영";
Undo.IncrementCurrentGroup();var undo=Undo.GetCurrentGroup();var group=new GameObject("남문 일과");group.transform.SetParent(root,false);group.SetActive(false);
try{
var actors=s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<UPlayGround.NpcActor>(true)).Select(a=>new SerializedObject(a).FindProperty("_actorId").stringValue).ToArray();
var occupied=new HashSet<string>(actors);
Func<UPlayGround.NpcActor,string> actorId=a=>new SerializedObject(a).FindProperty("_actorId").stringValue;
var civilians = new Queue<string>();
var guards = new Queue<string>();
for (int i = 1; i <= 12; ++i)
{
    guards.Enqueue("NPC_Gen_S05_M_" + i.ToString("00"));
    foreach (var outfit in new[] { "01_F", "02_M", "02_F", "01_M" })
        civilians.Enqueue("NPC_Gen_S" + outfit + "_" + i.ToString("00"));
}
Func<string,GameObject> choose = role =>
{
    var pool = role == "경비" ? guards : civilians;
    while (pool.Count > 0)
    {
        string id = pool.Dequeue();
        if (occupied.Contains(id)) continue;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/03.Prefabs/Characters/GeneratedNpcAppearances/Npc/" + id + "/" + id + ".prefab");
        if (!prefab || !prefab.GetComponent<UPlayGround.Components.NpcBrain>()) continue;
        var npc = prefab.GetComponent<UPlayGround.NpcActor>();
        if (!npc || actorId(npc) != id) continue;
        var source = new SerializedObject(npc).FindProperty("_data").objectReferenceValue;
        if (!source || source.name != id + "_NpcData") continue;
        var so = new SerializedObject(source);
        if (so.FindProperty("storyEntries").arraySize != 0 || so.FindProperty("dialogueGraph").objectReferenceValue ||
            so.FindProperty("merchantCatalog").objectReferenceValue ||
            !string.IsNullOrEmpty(so.FindProperty("questMarkerLocationId").stringValue)) continue;
        occupied.Add(id);
        return prefab;
    }
    throw new Exception("중복 없는 일반 주민 외형 부족 " + role);
};

var logs=new List<string>();
var terrain=Terrain.activeTerrains.First(t=>t.name=="Terrain_4_3");
var files=AssetDatabase.GetAllAssetPaths().Where(f=>f.StartsWith("Assets/03.Prefabs/")&&f.Contains("/NPC_Citadel_")&&f.EndsWith(".prefab")).ToArray();
Action<string,int,int,float,Vector3[],string[]> add=(key,start,end,delay,targets,motions)=>{
var id="NPC_Citadel_"+key;
if(!previous&&actors.Contains(id))throw new Exception("중복 "+id);
var branch=new GameObject(key);branch.transform.SetParent(group.transform,false);
var routine=branch.AddComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
var so=new SerializedObject(routine);
so.FindProperty("_mapId").stringValue=s.name;so.FindProperty("_prepareMinute").intValue=start-45;so.FindProperty("_workMinute").intValue=start;
so.FindProperty("_restMinute").intValue=end;so.FindProperty("_nightMinute").intValue=Math.Min(1430,end+180);
so.FindProperty("_startDelaySeconds").floatValue=delay;so.FindProperty("_joinFromCurrentPosition").boolValue=true;
var steps=so.FindProperty("_steps");steps.arraySize=2;
var positions=new List<Vector3>();
for(int i=0;i<3;i++){
var p=targets[i];p.y=terrain.SampleHeight(p)+terrain.transform.position.y;
UnityEngine.AI.NavMeshHit hit;if(!UnityEngine.AI.NavMesh.SamplePosition(p,out hit,1.3f,-1))throw new Exception(key+" "+p);
var pos=hit.position;
var floor=Physics.RaycastAll(pos+Vector3.up*.38f,Vector3.down,1,-1,QueryTriggerInteraction.Ignore).Where(h=>!previous||!h.collider.transform.IsChildOf(previous)).OrderByDescending(h=>h.point.y).First();
pos.y=floor.point.y+.02f;
var bad=Physics.OverlapCapsule(pos+Vector3.up*.65f,pos+Vector3.up*1.52f,.5f,-1,QueryTriggerInteraction.Ignore).Where(c=>!(c is TerrainCollider)&&(!previous||!c.transform.IsChildOf(previous))).ToArray();
if(bad.Any())throw new Exception(key+" "+pos+" "+bad.First().name);
positions.Add(pos);
var label="rb_supply_"+key+"_"+i;
var marker=new GameObject(label);marker.transform.SetParent(branch.transform,false);marker.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,targets[i].y,0));
var wp=marker.AddComponent<UPlayGround.Components.LivingWorld.NpcWorkPoint>();
var meta=new SerializedObject(wp);meta.FindProperty("_mapId").stringValue=s.name;meta.FindProperty("_pointId").stringValue=label;
meta.FindProperty("_isSheltered").boolValue=Physics.Raycast(pos+Vector3.up*1.9f,Vector3.up,4,-1,QueryTriggerInteraction.Ignore);
var motion=AssetDatabase.LoadMainAssetAtPath((motions[i]=="RestStand"?"Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/LW_":"Assets/10.Datas/NpcLife/ResidentMotions/LW_")+motions[i]+".asset");
if(!motion)throw new Exception(motions[i]);meta.FindProperty("_motion").objectReferenceValue=motion;meta.ApplyModifiedPropertiesWithoutUndo();
var step=i==2?so.FindProperty("_rest"):steps.GetArrayElementAtIndex(i);
step.FindPropertyRelative("point").objectReferenceValue=wp;step.FindPropertyRelative("seconds").floatValue=i==0?14+delay:22+delay;
}
for(int i=0;i<3;i++){
var route=new UnityEngine.AI.NavMeshPath();
if(!UnityEngine.AI.NavMesh.CalculatePath(positions[i],positions[(i+1)%3],-1,route)||route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new Exception(key+" 경로 "+i);
logs.Add(key+","+i+","+positions[i].ToString("F3").Replace(",","/")+","+motions[i]+","+route.status+","+route.corners.Length);}
if(key=="CargoWorker"){
for(int i=0;i<2;i++){
var wp=new GameObject("정면 진입 "+i).transform;wp.SetParent(branch.transform,false);wp.position=new Vector3(2453.2f,59.63f,1721);
var via=steps.GetArrayElementAtIndex(i).FindPropertyRelative("waypoints");via.arraySize=1;via.GetArrayElementAtIndex(0).objectReferenceValue=wp;}}
var body=(GameObject)PrefabUtility.InstantiatePrefab(key=="CargoWorker"?AssetDatabase.LoadAssetAtPath<GameObject>(files.Single(f=>f.EndsWith("/"+id+".prefab"))):choose(key.StartsWith("Gate")?"경비":"손님"),branch.transform);
var lod=body.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.031f,body.GetComponentsInChildren<Renderer>(true).Where(m=>m is MeshRenderer||m is SkinnedMeshRenderer).ToArray())});lod.localReferencePoint=Vector3.up*.94f;lod.size=1.98f;lod.fadeMode=LODFadeMode.CrossFade;lod.animateCrossFading=true;
body.transform.SetPositionAndRotation(positions[0],branch.transform.GetChild(0).rotation);PrefabUtility.RecordPrefabInstancePropertyModifications(body.transform);
var actor=body.GetComponent<UPlayGround.NpcActor>();if(!actor||!body.GetComponent<UPlayGround.Components.NpcBrain>())throw new Exception("주민 두뇌 "+key);
so.FindProperty("_actor").objectReferenceValue=actor;so.FindProperty("_isPlacementReady").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();};
add("CargoWorker",360,1020,0,new[]{new Vector3(2454.65f,90,1721),new Vector3(2452,85,1723.55f),new Vector3(2449,240,1723)},new[]{"CheckStock","CoolOff","RestStand"});
add("Buyer",520,1110,3,new[]{new Vector3(2451,100,1720),new Vector3(2452.5f,108,1718.3f),new Vector3(2449,300,1719)},new[]{"Reflect","CompareGoods","RestStand"});
add("GateEast",320,1140,1.7f,new[]{new Vector3(2420,160,1699),new Vector3(2420.8f,210,1695.5f),new Vector3(2419.45f,265,1697.2f)},new[]{"Survey","Sentry","RestStand"});
add("GateWest",590,1260,4.6f,new[]{new Vector3(2416,170,1698),new Vector3(2416.9f,145,1694),new Vector3(2417.4f,95,1699.5f)},new[]{"Sentry","Survey","RestStand"});
if(previous)Undo.DestroyObjectImmediate(previous.gameObject);group.SetActive(true);Undo.RegisterCreatedObjectUndo(group,group.name);System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/routes.csv",new[]{"주민,순번,위치,동작,다음점경로,꼭짓점"}.Concat(logs).ToArray());return logs.ToArray();
}catch{Undo.RevertAllDownToGroup(undo);if(group)UnityEngine.Object.DestroyImmediate(group);throw;}
