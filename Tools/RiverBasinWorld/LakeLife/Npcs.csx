// 편집 프리뷰만 생성한다. 루트 하나를 되돌리면 원래 주민과 퀘스트가 그대로 남는다.
const string title = "RiverBasin · 호수 마을 생활 일과";
if (EditorApplication.isPlayingOrWillChangePlaymode || scene != root.gameObject.scene ||
    scene.name != "RiverBasin4km" || scene.GetRootGameObjects().Any(g => g.name == title))
    throw new InvalidOperationException("프리뷰 씬과 기존 일과 루트를 확인하세요.");
// Unity와 플러그인이 서로 다른 Newtonsoft 버전을 로드하므로 설치된 런타임을 명시한다.
var json=Type.GetType("Newtonsoft.Json.Linq.JObject, Newtonsoft.Json",true);
var data=json.GetMethod("Parse",new[]{typeof(string)}).Invoke(null,new object[]{System.IO.File.ReadAllText("Tools/RiverBasinWorld/LakeLifeSchedules/routines.json")});
Func<object,string,object> fieldOf=(o,k)=>json.GetProperty("Item",new[]{typeof(string)}).GetValue(o,new object[]{k});
Func<object,string,string> value=(o,k)=>Convert.ToString(fieldOf(o,k),System.Globalization.CultureInfo.InvariantCulture);
Func<object,string,object[]> rows=(o,k)=>((System.Collections.IEnumerable)fieldOf(o,k)).Cast<object>().ToArray();
var residents = rows(data,"residents");
var points = rows(data,"points").ToDictionary(p=>value(p,"id"));
if (value(data,"_mapId") != scene.name || residents.Length != 27 || points.Count != 81)
    throw new Exception("일정표와 씬 불일치");
var actors = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UPlayGround.NpcActor>(true)).ToArray();
Func<UPlayGround.NpcActor,string> actorId = a => new SerializedObject(a).FindProperty("_actorId").stringValue;
var occupied = new HashSet<string>(actors.Select(actorId));
var existing = scene.GetRootGameObjects().SelectMany(g =>
    g.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true));
if (existing.Any(p => p.MapId == scene.name && points.ContainsKey(p.PointId)))
    throw new Exception("기존 작업점 ID 중복");

// 경비의 금속 갑옷과 일반 주민 외형을 분리한다. 이미 배치된 인물과 서사 데이터는 건너뛴다.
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
Physics.SyncTransforms();
var terrains = Terrain.activeTerrains.Where(t => t.gameObject.scene == scene).ToArray();
var yards = GameObject.Find("RiverBasin · 호수 마을 생활 마당").transform;
var garden = GameObject.Find("RiverBasin · 호수 마을 샛길과 조경").transform;
var obstacles = yards.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds)
    .Concat(garden.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds)
        .Where(b => b.size.magnitude < 8 && b.size.y > .4f)).ToArray();
var used = new List<Vector3>();
Func<Vector3,Vector3> ground = p =>
{
    foreach (var t in terrains)
    {
        var d = p - t.transform.position;
        var size = t.terrainData.size;
        if (d.x < 0 || d.z < 0 || d.x >= size.x || d.z >= size.z) continue;
        var td = t.terrainData;
        if (td.IsHole((int)(d.x / size.x * td.holesResolution), (int)(d.z / size.z * td.holesResolution)) ||
            td.GetSteepness(d.x / size.x, d.z / size.z) > 28) break;
        p.y = t.SampleHeight(p) + t.transform.position.y;
        if(p.x>2460){
var deck=Physics.RaycastAll(p+Vector3.up*10,Vector3.down,15).Where(hit=>hit.collider.name=="Floor0"||hit.collider.name=="Harbor_TimberDeck").OrderByDescending(hit=>hit.point.y).FirstOrDefault();
if(deck.collider!=null)p.y=Mathf.Max(p.y,deck.point.y+.015f);
if(p.y<24.1f)return Vector3.positiveInfinity;}
        return p;
    }
    return Vector3.positiveInfinity;
};
// 일반 주민의 KCC 캡슐은 반경 0.5m, 높이 2m다. 충돌체 없는 마당 장식도 피한다.
Func<Vector3,bool> clear = p => !float.IsInfinity(p.y)
    && !obstacles.Any(b => b.SqrDistance(p + Vector3.up * .3f) < .31f)
    && !Physics.OverlapCapsule(p + Vector3.up * .55f, p + Vector3.up * 1.5f, .54f, -1,
        QueryTriggerInteraction.Ignore).Any(c => !(c is TerrainCollider));
Func<Vector3,Vector3,bool> walk = (a,b) =>
{
    int n = Mathf.CeilToInt(Vector3.Distance(a,b) / .25f);
    if (n > 128) return false;
    var last = a;
    for (int j = 1; j < n; ++j)
    {
        var sample = ground(Vector3.Lerp(a,b,(float)j/n));
        if (Mathf.Abs(sample.y - last.y) > .16f || !clear(sample)) return false;
        last = sample;
    }
    return Mathf.Abs(last.y - b.y) <= .16f;
};
var pending = new List<string>();
var mapped = new List<string>();
var created = new GameObject(title);
created.SetActive(false);
try
{
    foreach (var r in residents)
    {
        string key = value(r,"id");
        var branch = new GameObject(key + " · " + value(r,"role"));
        branch.transform.SetParent(created.transform,false);
        var route = new List<Vector3>();
        var steps = rows(r,"_steps").Concat(new[] { fieldOf(r,"_rest") }).ToArray();
        var routine = branch.AddComponent<UPlayGround.Components.LivingWorld.NpcRoutine>();
        var schedule = new SerializedObject(routine);
        schedule.FindProperty("_mapId").stringValue = scene.name;
        foreach (string field in new[] { "_prepareMinute","_workMinute","_restMinute","_nightMinute" })
            schedule.FindProperty(field).intValue = int.Parse(value(r,field));
        schedule.FindProperty("_startDelaySeconds").floatValue = float.Parse(value(r,"_startDelaySeconds"),System.Globalization.CultureInfo.InvariantCulture);
        var work = schedule.FindProperty("_steps");
        work.arraySize = steps.Length - 1;
        bool pass = true;
        for (int i = 0; i < steps.Length; ++i)
        {
            string id = value(steps[i],"point");
            var point = points[id];
            string building = value(point,"building");
            var house = root.Find(building);
            var exterior=GameObject.Find(building.Replace("LakeHouse_", "LakeLife_"));var group=exterior?exterior.transform:null;
            var prop = group ? group.GetChild(0) : house;
            var bounds = prop.GetComponentsInChildren<MeshRenderer>().Select(m => m.bounds)
                .Aggregate((a,b) => { a.Encapsulate(b); return a; });
            var center = bounds.center;
            var outward = Vector3.ProjectOnPlane(center - house.position, Vector3.up).normalized;
            if (outward.sqrMagnitude < .1f) outward = house.forward;
            var best = Vector3.positiveInfinity;
            bool connected = false;
            for (float radius = Mathf.Max(bounds.extents.x,bounds.extents.z) + .7f;
                radius < 12 && !connected; radius += .55f)
            {
                for (int k = 0; k < 24; ++k)
                {
                    float angle = ((k+1)/2) * (k%2 == 0 ? -15 : 15);
                    var candidate = ground(center + Quaternion.AngleAxis(angle,Vector3.up) * outward * radius);
                    if (Mathf.Abs(candidate.y-house.position.y) > 1.5f ||
                        used.Any(v => (candidate-v).sqrMagnitude < 1.6f) || !clear(candidate)) continue;
                    if (float.IsInfinity(best.y)) best = candidate;
                    if (!route.All(v => walk(v,candidate))) continue;
                    best = candidate;
                    connected = true;
                    break;
                }
            }
            if (float.IsInfinity(best.y)) throw new Exception("지면 후보 없음 " + id);
            pass &= connected;
            used.Add(best);
            route.Add(best);
            var marker = new GameObject(id + " · " + value(point,"activity"));
            marker.transform.SetParent(branch.transform,false);
            marker.transform.SetPositionAndRotation(best,Quaternion.LookRotation(Vector3.ProjectOnPlane(center-best,Vector3.up)));
            var target = marker.AddComponent<UPlayGround.Components.LivingWorld.NpcWorkPoint>();
            var meta = new SerializedObject(target);
            meta.FindProperty("_mapId").stringValue = scene.name;
            meta.FindProperty("_pointId").stringValue = id;
            // 야외 후보에는 실제 지붕이 확인되기 전까지 대피 기능을 부여하지 않는다.
            meta.FindProperty("_isSheltered").boolValue = bool.Parse(value(point,"isSheltered")) &&
                Physics.Raycast(best + Vector3.up * 1.8f,Vector3.up,4f,-1,QueryTriggerInteraction.Ignore);
            var motion = AssetDatabase.LoadMainAssetAtPath(
                "Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/" + value(point,"motion") + ".asset");
            if (!motion) throw new Exception("모션 누락 " + id);
            meta.FindProperty("_motion").objectReferenceValue = motion;
            meta.ApplyModifiedPropertiesWithoutUndo();
            if (!target.Motion) throw new Exception("모션 연결 실패 " + id);
            var step = i == work.arraySize ? schedule.FindProperty("_rest") : work.GetArrayElementAtIndex(i);
            step.FindPropertyRelative("point").objectReferenceValue = target;
            step.FindPropertyRelative("seconds").floatValue = float.Parse(value(steps[i],"seconds"),System.Globalization.CultureInfo.InvariantCulture);
        }
        UPlayGround.NpcActor actor;
        bool preserve = fieldOf(r,"actorId") != null;
        if (preserve)
        {
            actor = actors.Single(a => actorId(a) == value(r,"actorId") &&
                GlobalObjectId.GetGlobalObjectIdSlow(a.gameObject).targetPrefabId == ulong.Parse(value(r,"sceneInstanceId")));
        }
        else
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(choose(value(r,"role")),branch.transform);
            body.transform.SetPositionAndRotation(route[0],branch.transform.GetChild(0).rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body.transform);
            actor = body.GetComponent<UPlayGround.NpcActor>();
            mapped.Add(key + "=" + actorId(actor));
        }
        schedule.FindProperty("_actor").objectReferenceValue = actor;
        schedule.FindProperty("_isPlacementReady").boolValue = pass && !preserve;
        schedule.ApplyModifiedPropertiesWithoutUndo();
        if (!pass) pending.Add(key);
        branch.SetActive(pass && !preserve);
    }
    created.SetActive(true);
    Undo.RegisterCreatedObjectUndo(created,title);
    return new { routines = created.transform.childCount, points = used.Count, active = created.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcRoutine>().Length,
        sheltered = created.GetComponentsInChildren<UPlayGround.Components.LivingWorld.NpcWorkPoint>(true).Count(p => p.IsSheltered),
        preserved = 2, blocked = pending.ToArray(), assignments = mapped.ToArray() };
}
catch
{
    UnityEngine.Object.DestroyImmediate(created);
    throw;
}
