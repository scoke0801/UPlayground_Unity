// Unity MCP execute_code 본문. 프리팹 원본의 정적 비용이며 실제 프레임이나 씬 오버라이드는 포함하지 않는다.
if (EditorApplication.isPlayingOrWillChangePlaymode)
    throw new InvalidOperationException("편집 모드에서 실행하세요.");

const string source = "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/";
const string output = "output/LakeLife/";
var paths = System.IO.Directory.GetFiles(source, "*.prefab")
    .Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToArray();
var houses = paths.Where(p => System.Text.RegularExpressions.Regex.IsMatch(p, @"/LakeHouse_(0[3-9]|1[0-3])_\d{2}\.prefab$")).ToArray();
if (houses.Length != 30)
    throw new InvalidOperationException("03~13번 주택 프리팹 수 확인 필요 " + houses.Length);

Func<object[], string> csv = fields => string.Join(",", fields.Select(v =>
    "\"" + Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture).Replace("\"", "\"\"") + "\""));
Func<Transform, string> pathOf = t =>
{
    var parts = new List<string>();
    for (; t.parent != null; t = t.parent)
        parts.Add(t.name + "[" + t.GetSiblingIndex() + "]");
    parts.Reverse();
    return parts.Count == 0 ? "." : string.Join("/", parts);
};
Func<Mesh, long> triangles = mesh =>
{
    long count = 0;
    for (int i = 0; i < mesh.subMeshCount; ++i)
        if (mesh.GetTopology(i) == MeshTopology.Triangles)
            count += mesh.GetIndexCount(i) / 3;
    return count;
};
var summary = new List<string> { "Prefab,LOD,Renderers,Triangles,UnknownMeshes,MaterialSlots,Materials,Textures,CastRenderers,CastTriangles,ReceiveRenderers" };
var details = new List<string> { "Prefab,LOD,Group,ScreenHeight,Prop,Renderer,Enabled,Mesh,Triangles,MaterialSlots,Materials,Textures,Cast,Receive" };
var physics = new List<string> { "Prefab,InteriorProps,Colliders,Triggers,MeshColliders,ColliderTriangles,Lights,RealtimeLights,ShadowLights" };
var lights = new List<string> { "Prefab,Path,Enabled,Type,BakeType,Range,Intensity,Shadows,Resolution" };
var resources = new List<string> { "ID,Type,Name,Path,ShaderOrFormat,Width,Height,EditorBytes,Prefabs,Renderers" };
var ids = new Dictionary<UnityEngine.Object, int>();
var owners = new Dictionary<UnityEngine.Object, HashSet<string>>();
var users = new Dictionary<UnityEngine.Object, HashSet<Renderer>>();
int props = 0;
foreach (var file in houses.Concat(new[] { source + "LakeHouse_14_01.prefab", source + "VillageGarden.prefab" }))
{
    var root = AssetDatabase.LoadAssetAtPath<GameObject>(file);
    if (!root) throw new InvalidOperationException(file);
    var name = root.name;
    var interior = root.transform.Find("Interior");
    int propCount = interior ? interior.childCount : 0;
    props += propCount;
    var colliders = root.GetComponentsInChildren<Collider>(true);
    var meshes = colliders.OfType<MeshCollider>().ToArray();
    var lamps = root.GetComponentsInChildren<Light>(true);
    physics.Add(csv(new object[] { name, propCount, colliders.Length, colliders.Count(c => c.isTrigger),
        meshes.Length, meshes.Where(c => c.sharedMesh != null).Sum(c => triangles(c.sharedMesh)),
        lamps.Length, lamps.Count(l => l.lightmapBakeType == LightmapBakeType.Realtime),
        lamps.Count(l => l.shadows != LightShadows.None) }));
    foreach (var lamp in lamps)
        lights.Add(csv(new object[] { name, pathOf(lamp.transform), lamp.enabled, lamp.type, lamp.lightmapBakeType,
            lamp.range, lamp.intensity, lamp.shadows, lamp.shadowResolution }));

    // 같은 렌더러가 여러 단계에 있어도 공유 횟수에는 한 번만 포함한다.
    Func<UnityEngine.Object, Renderer, int> register = (asset, renderer) =>
    {
        if (!asset) return 0;
        if (!ids.ContainsKey(asset))
        {
            ids.Add(asset, ids.Count + 1);
            owners.Add(asset, new HashSet<string>());
            users.Add(asset, new HashSet<Renderer>());
        }
        owners[asset].Add(name);
        users[asset].Add(renderer);
        return ids[asset];
    };
    var remaining = new HashSet<Renderer>(root.GetComponentsInChildren<Renderer>(true));
    var levels = new Dictionary<int, Dictionary<Renderer, string>>();
    var heights = new Dictionary<string, float>();
    foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
    {
        var lods = group.GetLODs();
        var groupPath = pathOf(group.transform);
        for (int i = 0; i < lods.Length; ++i)
        {
            if (!levels.ContainsKey(i)) levels.Add(i, new Dictionary<Renderer, string>());
            heights[groupPath + ":" + i] = lods[i].screenRelativeTransitionHeight;
            foreach (var r in lods[i].renderers)
            {
                if (!r) throw new InvalidOperationException(name + " LOD" + i + " 렌더러 누락");
                levels[i][r] = groupPath;
                remaining.Remove(r);
            }
        }
    }
    // 독립 LODGroup은 동일 단계끼리 합산한다. 상시 렌더러는 별도 행이다.
    if (remaining.Count > 0) levels.Add(-1, remaining.ToDictionary(r => r, r => ""));
    foreach (var level in levels)
    {
        var lod = level.Key < 0 ? "Always" : "LOD" + level.Key;
        var materials = new HashSet<int>();
        var textures = new HashSet<int>();
        long total = 0, shadow = 0;
        int unknown = 0, slots = 0, cast = 0, receive = 0;
        foreach (var pair in level.Value)
        {
            var r = pair.Key;
            var filter = r.GetComponent<MeshFilter>();
            var skin = r as SkinnedMeshRenderer;
            var mesh = skin ? skin.sharedMesh : filter ? filter.sharedMesh : null;
            long count = mesh ? triangles(mesh) : 0;
            if (!mesh) ++unknown;
            total += count;
            if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
            {
                ++cast;
                shadow += count;
            }
            if (r.receiveShadows) ++receive;
            var mats = r.sharedMaterials;
            slots += mats.Length;
            var matIds = mats.Select(m => register(m, r)).ToArray();
            var texIds = mats.Where(m => m && m.shader).SelectMany(m =>
                m.GetTexturePropertyNames().Select(key => m.GetTexture(key)))
                .Where(t => t != null).Select(t => register(t, r)).Distinct().ToArray();
            materials.UnionWith(matIds.Where(id => id != 0));
            textures.UnionWith(texIds);
            var prop = "";
            if (interior && r.transform != interior && r.transform.IsChildOf(interior))
            {
                var child = r.transform;
                while (child.parent != interior) child = child.parent;
                prop = pathOf(child);
            }
            details.Add(csv(new object[] { name, lod, pair.Value,
                level.Key < 0 ? null : (object)heights[pair.Value + ":" + level.Key],
                prop, pathOf(r.transform), r.enabled, register(mesh, r), mesh ? (object)count : null,
                mats.Length, string.Join("|", matIds), string.Join("|", texIds), r.shadowCastingMode, r.receiveShadows }));
        }
        summary.Add(csv(new object[] { name, lod, level.Value.Count, total, unknown, slots,
            materials.Count, textures.Count, cast, shadow, receive }));
    }
}
foreach (var pair in ids.OrderBy(kv => kv.Value))
{
    var asset = pair.Key;
    var tex = asset as Texture;
    var mat = asset as Material;
    resources.Add(csv(new object[] { pair.Value, asset.GetType().Name, asset.name, AssetDatabase.GetAssetPath(asset),
        tex ? tex.graphicsFormat.ToString() : mat && mat.shader ? mat.shader.name : "",
        tex ? (object)tex.width : null, tex ? (object)tex.height : null,
        UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(asset), owners[asset].Count, users[asset].Count }));
}
System.IO.Directory.CreateDirectory(output);
Action<string, List<string>> save = (key, lines) =>
    System.IO.File.WriteAllLines(output + key + ".csv", lines, System.Text.Encoding.UTF8);
save("lod", summary);
save("renderers", details);
save("resources", resources);
save("components", physics);
save("lights", lights);
return new { output, buildings = houses.Length, props, resources = ids.Count, lights = lights.Count - 1 };
