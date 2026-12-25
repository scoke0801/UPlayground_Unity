// 프리뷰의 각등과 시각 곡선을 재사용한다. 새 루트 안에서만 참조를 연결한다.
const string title = "RiverBasin · 호수 마을 처마등";
if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.path.EndsWith("/Preview/RiverBasin4km.unity")
    || root.gameObject.scene != scene || scene.GetRootGameObjects().Any(g => g.name == title))
    throw new InvalidOperationException("프리뷰 편집 모드와 기존 처마등 루트를 확인하세요.");

var template = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
    .Single(t => t.name == "호수 어부집" && t.parent && t.parent.name == "시각 연동 등잔");
var clock = template.parent.GetComponents<MonoBehaviour>()
    .Single(c => c && c.GetType().FullName == "UPlayGround.Gameplay.World.WorldTimeFixtureGroup");
var farm = AssetDatabase.LoadAssetAtPath<GameObject>(
    "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/House_Tile_D_Explore.prefab");
var sourceLight = farm.GetComponentsInChildren<Light>(true).Single(l => l.name == "Paper Lantern Light 1");
if (sourceLight.type != LightType.Point || sourceLight.intensity <= 0 || !template.Find("따뜻한 유리")
    || !template.Find("벽 철물 받침") || template.GetComponentsInChildren<Light>(true).Length != 1)
    throw new InvalidOperationException("등잔 원본 구성이 달라졌습니다.");

// 나루와 공공건물은 점광을 쓰고 나머지는 한지만 밝힌다. 기존 점광과 범위가 겹치면 발광만 남긴다.
var lit = new HashSet<string> { "04_01", "08_01", "09_01", "10_01", "12_01", "13_01" };
var anchors = lit.Concat(new[] { "03_02", "03_05", "05_03", "06_02", "07_04", "11_01" }).OrderBy(id => id);
var nearby = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(false))
    .Where(l => l.type == LightType.Point && l.intensity > 0).ToList();
var lamps = new List<Light>();
var glass = new List<Renderer>();
var work = new GameObject(title);
try
{
    foreach (var id in anchors)
    {
        var house = root.Find("LakeHouse_" + id);
        if (!house || !house.gameObject.activeInHierarchy)
            throw new InvalidOperationException("건물 확인 필요 " + id);
        // 출입 방향은 집마다 다르고 주막은 뒤쪽 미닫이문이어서 실제 인방 위치로 바깥쪽을 판정한다.
        var lintel = house.GetComponentsInChildren<BoxCollider>(true)
            .Where(c => c.name.StartsWith("Lintel"))
            .OrderBy(c => Mathf.Abs(house.InverseTransformPoint(c.transform.TransformPoint(c.center)).x)).First();
        var center = lintel.transform.TransformPoint(lintel.center);
        var outward = house.forward * Mathf.Sign(house.InverseTransformPoint(center).z);
        var fixture = UnityEngine.Object.Instantiate(template, work.transform, false);
        fixture.name = "LakeLight_" + id;
        fixture.gameObject.SetActive(true);
        fixture.rotation = Quaternion.LookRotation(outward, house.up);
        var bracket = fixture.Find("벽 철물 받침");
        var back = bracket.TransformPoint(Vector3.back * .5f);
        var depth = lintel.transform.TransformVector(Vector3.forward * lintel.size.z * .5f).magnitude;
        fixture.position += center + outward * (depth - .025f) - back;
        var emitter = fixture.Find("따뜻한 유리").GetComponent<Renderer>();
        if (!emitter || !emitter.sharedMaterial || !emitter.gameObject.activeInHierarchy)
            throw new InvalidOperationException("한지 발광부 확인 필요 " + id);
        glass.Add(emitter);
        var renderers = fixture.GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var group = fixture.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.008f, renderers) });
        group.RecalculateBounds();

        var point = fixture.GetComponentInChildren<Light>(true);
        float range = Mathf.Min(3.5f, sourceLight.range);
        if (!lit.Contains(id) || nearby.Any(l => Vector3.Distance(l.transform.position, point.transform.position) < range + l.range))
        {
            UnityEngine.Object.DestroyImmediate(point.gameObject);
            continue;
        }
        EditorUtility.CopySerialized(sourceLight, point);
        point.enabled = false;
        point.shadows = LightShadows.None;
        point.lightmapBakeType = LightmapBakeType.Realtime;
        point.range = range;
        lamps.Add(point);
        nearby.Add(point);
    }
    if (lamps.Count == 0) throw new InvalidOperationException("점광 배치 가능 지점이 없습니다.");
    var controller = work.AddComponent(clock.GetType());
    EditorUtility.CopySerialized(clock, controller);
    var so = new SerializedObject(controller);
    Action<string, UnityEngine.Object[]> bind = (field, values) =>
    {
        var array = so.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; ++i)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    };
    bind("_lights", lamps.ToArray());
    bind("_emitters", glass.ToArray());
    so.ApplyModifiedPropertiesWithoutUndo();
    Undo.RegisterCreatedObjectUndo(work, title);
    return new { emitters = glass.Count, points = lamps.Select(l => l.transform.parent.name).ToArray(), shadows = 0 };
}
catch
{
    UnityEngine.Object.DestroyImmediate(work);
    throw;
}
