// 기존 남문 일과와 독립적이다. 시설·소품·보행 데이터가 모두 반영된 편집 씬에서 한 번 실행한다.
if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var root=GameObject.Find("성채 삼중 성곽").transform;
var sites=root.Find("성채 생활 시설 · 감옥과 외성 마당");
var court=root.Find("내성 누각 앞마당");
const string groupName="성채 생활 시설 일과";
var previous=root.Find(groupName);
if(previous)throw new Exception("이미 배치된 일과 보존 "+previous.childCount);
Physics.SyncTransforms();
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
var existing=s.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true)).ToArray();
var nearby=existing.Select(p=>p.transform.position).ToList();
var labels=new HashSet<string>(existing.Select(p=>p.PointId));
var report=new List<string>{"시설,주민,일과 시작분,휴식분,작업점,동작,X,Y,Z,방향,경유거리,경로,체류초"};
var parent=new GameObject(groupName);
parent.transform.SetParent(root,false);
parent.SetActive(false);
Undo.IncrementCurrentGroup();
var undo=Undo.GetCurrentGroup();
try{
    // 마루·작업대·실내 벽의 실제 충돌을 확인하고, 필요한 경우 작업대 가장자리를 따라 소폭만 옮긴다.
    Func<Vector3,Vector3,bool> clear=(a,b)=>{
        var path=new UnityEngine.AI.NavMeshPath();
        if(Math.Abs(a.y-b.y)>.38f||!UnityEngine.AI.NavMesh.CalculatePath(a,b,-1,path)||path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)return false;
        var d=b-a;
        return !Physics.CapsuleCast(a+Vector3.up*.52f,a+Vector3.up*1.5f,.5f,d.normalized,d.magnitude,-1,QueryTriggerInteraction.Ignore);
    };
    Action<string,string,int,int,float,Vector3[],string[]> add=(key,role,begin,end,delay,points,motions)=>{
        var site=key.EndsWith("Garden")?court.Find("Citadel"+key):sites.Find(key+" 부지");
        if(!site)throw new Exception(key+" 부지 확인");
        var candidates=new List<Vector3>[4];
        for(int j=0;j<4;j++){
            var t=points[j];
            var yaw=Quaternion.Euler(0,t.y,0);
            var list=candidates[j]=new List<Vector3>();
            foreach(float offset in new[]{0f,.18f,-.18f,.36f,-.36f,.54f,-.54f,.72f,-.72f,.91f,-.91f})
            foreach(float setback in new[]{0f,.14f,.28f,-.12f,.48f,-.35f,-.57f,.68f,-.75f}){
                var pos=site.TransformPoint(new Vector3(t.x,0,t.z)+yaw*new Vector3(offset,0,-setback));
                RaycastHit floor;
                if(!Physics.Raycast(pos+Vector3.up*.44f,Vector3.down,out floor,.84f,-1,QueryTriggerInteraction.Ignore)||floor.normal.y<.96f)continue;
                pos.y=floor.point.y+.02f;
                UnityEngine.AI.NavMeshHit nav;
                if(!UnityEngine.AI.NavMesh.SamplePosition(pos,out nav,.33f,-1)||Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(nav.position.x,nav.position.z))>.12f)continue;
                if(Physics.CheckCapsule(pos+Vector3.up*.52f,pos+Vector3.up*1.5f,.5f,-1,QueryTriggerInteraction.Ignore))continue;
                if(nearby.Any(p=>(p-pos).sqrMagnitude<1.1f))continue;
                list.Add(pos);
            }
            if(list.Count==0)throw new Exception(key+" 작업점 후보 없음 "+j+" "+t);
        }
        // NpcRoutine은 시작·휴식·중단 복귀마다 직선 합류를 시도하므로 모든 작업점에서 공용 경유점으로 왕복 가능해야 한다.
        var target=new Vector3[3];
        Vector3 hub=Vector3.zero;
        bool found=false;
        foreach(var center in candidates[3]){
            int j=0;
            for(;j<3;j++){
                var pos=candidates[j].FirstOrDefault(p=>Vector3.Distance(p,center)>.45f&&!target.Take(j).Any(a=>Vector3.Distance(a,p)<.91f)&&clear(center,p)&&clear(p,center));
                if(pos==Vector3.zero)break;
                target[j]=pos;
            }
            if(j==3){found=true;hub=center;break;}
        }
        if(!found)throw new Exception(key+" 공용 경유점에서 세 지점 왕복 불가");
        var branch=new GameObject(key);
        branch.transform.SetParent(parent.transform,false);
        var via=new GameObject("마루 경유점").transform;
        via.SetParent(branch.transform,false);
        via.position=hub;
        var prefab=choose(role);
        var body=(GameObject)PrefabUtility.InstantiatePrefab(prefab,branch.transform);
        var lod=body.AddComponent<LODGroup>();
        lod.SetLODs(new[]{new LOD(.031f,body.GetComponentsInChildren<Renderer>(true).Where(m=>m is MeshRenderer||m is SkinnedMeshRenderer).ToArray())});
        lod.localReferencePoint=Vector3.up*.94f;lod.size=1.98f;lod.fadeMode=LODFadeMode.CrossFade;lod.animateCrossFading=true;
        var routine=branch.AddComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
        var data=new SerializedObject(routine);
        data.FindProperty("_mapId").stringValue=s.name;
        data.FindProperty("_prepareMinute").intValue=begin-35;
        data.FindProperty("_workMinute").intValue=begin;
        data.FindProperty("_restMinute").intValue=end;
        data.FindProperty("_nightMinute").intValue=Math.Min(1435,end+155);
        data.FindProperty("_startDelaySeconds").floatValue=delay;
        data.FindProperty("_joinFromCurrentPosition").boolValue=true;
        data.FindProperty("_arrivalDistance").floatValue=.17f;
        data.FindProperty("_actor").objectReferenceValue=body.GetComponent<UPlayGround.NpcActor>();
        data.FindProperty("_isPlacementReady").boolValue=true;
        var steps=data.FindProperty("_steps");steps.arraySize=2;
        for(int j=0;j<3;j++){
            var pos=target[j];
            var label="rb_district_"+key+"_"+j;
            if(!labels.Add(label))throw new Exception(label+" 중복");
            nearby.Add(pos);
            var marker=new GameObject(label);
            marker.transform.SetParent(branch.transform,false);
            marker.transform.SetPositionAndRotation(pos,site.rotation*Quaternion.Euler(0,points[j].y,0));
            var wp=marker.AddComponent<UPlayGround.Components.LivingWorld.NpcWorkPoint>();
            var meta=new SerializedObject(wp);
            var motion=AssetDatabase.LoadMainAssetAtPath((motions[j]=="RestStand"?"Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/LW_":"Assets/10.Datas/NpcLife/ResidentMotions/LW_")+motions[j]+".asset");
            if(!motion)throw new Exception(motions[j]);
            meta.FindProperty("_motion").objectReferenceValue=motion;
            meta.FindProperty("_mapId").stringValue=s.name;
            meta.FindProperty("_pointId").stringValue=label;
            meta.FindProperty("_isSheltered").boolValue=Physics.Raycast(pos+Vector3.up*1.89f,Vector3.up,5,-1,QueryTriggerInteraction.Ignore);
            meta.ApplyModifiedPropertiesWithoutUndo();
            var step=j==2?data.FindProperty("_rest"):steps.GetArrayElementAtIndex(j);
            step.FindPropertyRelative("point").objectReferenceValue=wp;
            string finish=motions[j]=="MealPrep"?"CookEnd":motions[j]=="Repair"?"RepairEnd":null;
            if(finish!=null){
                var ending=AssetDatabase.LoadMainAssetAtPath("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/LW_"+finish+".asset");
                if(!ending)throw new Exception(finish);
                step.FindPropertyRelative("endMotion").objectReferenceValue=ending;
            }
            float seconds=(j==0?13:j==1?18:46)+delay;
            step.FindPropertyRelative("seconds").floatValue=seconds;
            var waypoints=step.FindPropertyRelative("waypoints");waypoints.arraySize=1;
            waypoints.GetArrayElementAtIndex(0).objectReferenceValue=via;
            if(j==0)body.transform.SetPositionAndRotation(pos,marker.transform.rotation);
            report.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6:F3},{7:F3},{8:F3},{9:F1},{10:F2},PathComplete,{11:F2}",key,prefab.name,begin,end,label,motions[j],pos.x,pos.y,pos.z,marker.transform.eulerAngles.y,Vector3.Distance(hub,pos),seconds));
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(body.transform);
    };
    // 로컬 X, 바라볼 각도, 로컬 Z 순으로 지정한다. 마지막은 중앙 통로 경유점이다.
    Func<float,float,float,Vector3> pnt=(x,yaw,z)=>new Vector3(x,yaw,z);
    add("Jail","경비",310,1280,.7f,new[]{pnt(-4.3f,180,-1.42f),pnt(4.2f,180,-1.42f),pnt(-1.87f,15,-1.21f),pnt(0,0,-1.38f)},new[]{"Sentry","Survey","RestStand"});
    add("Barracks","경비",385,1165,1.6f,new[]{pnt(-5.31f,180,.61f),pnt(4.64f,90,-.32f),pnt(-3.88f,180,-2.03f),pnt(-.51f,0,-.92f)},new[]{"Survey","CheckStock","RestStand"});
    add("Bakehouse","주민",285,970,2.1f,new[]{pnt(4.41f,0,-.47f),pnt(1.31f,180,-2.03f),pnt(.02f,15,-.28f),pnt(2.46f,0,-1.14f)},new[]{"CoolOff","InspectRow","RestStand"});
    add("Stable","주민",358,1055,2.6f,new[]{pnt(-5.73f,90,-1.42f),pnt(-5.86f,180,-2.91f),pnt(-5.74f,20,.42f),pnt(-5.74f,0,-.56f)},new[]{"CheckStock","Survey","RestStand"});
    add("CourtHomes","주민",425,1130,3.15f,new[]{pnt(2.24f,180,-2.57f),pnt(2.96f,270,-.16f),pnt(4.16f,10,.51f),pnt(3.39f,0,-1.41f)},new[]{"Reflect","CheckSetting","RestStand"});
    add("WashCourt","주민",445,1005,3.8f,new[]{pnt(2.64f,180,-2.25f),pnt(1.91f,270,-.49f),pnt(4.08f,320,-.55f),pnt(2.96f,0,-1.22f)},new[]{"CoolOff","CheckStock","RestStand"});
    add("MarketArcade","주민",476,1155,4.3f,new[]{pnt(1.95f,0,-.63f),pnt(-1.91f,0,-.62f),pnt(.04f,0,-1.44f),pnt(0,0,-.58f)},new[]{"CompareGoods","InspectRow","RestStand"});
    add("WorkShed","주민",407,1065,4.85f,new[]{pnt(1.64f,180,-.25f),pnt(-1.81f,180,-.65f),pnt(-.29f,8,-1.47f),pnt(0,0,-.25f)},new[]{"Reflect","CheckStock","RestStand"});
    add("TeaGarden","주민",517,1100,5.35f,new[]{pnt(-.08f,270,-.13f),pnt(.54f,0,-1.25f),pnt(-1.32f,30,1.39f),pnt(0,0,.67f)},new[]{"ReadLedger","Reflect","RestStand"});
    add("WatchGarden","경비",338,1245,6.15f,new[]{pnt(.11f,90,.27f),pnt(-1.48f,0,1.66f),pnt(.28f,0,-1.35f),pnt(.05f,0,.96f)},new[]{"ReadMap","Sentry","RestStand"});
    parent.SetActive(true);
    System.IO.File.WriteAllLines("docs/work-status/evidence/citadel/district-residents.csv",report.ToArray());
    Undo.RegisterCreatedObjectUndo(parent,"성채 생활 시설 일과");
    Undo.CollapseUndoOperations(undo);
    return report.ToArray();
}catch{
    Undo.RevertAllDownToGroup(undo);
    if(parent)UnityEngine.Object.DestroyImmediate(parent);
    throw;
}
