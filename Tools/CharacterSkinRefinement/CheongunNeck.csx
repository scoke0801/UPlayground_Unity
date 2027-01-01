// Unity 편집 모드에서 execute_code로 실행한다. 원본을 보존하고 출전용 사본만 만든다.
// 세 메시를 모두 검증한 뒤 프리팹에서 해당 메시의 GUID만 바꾼다.
if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
    EditorApplication.isUpdating || UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
    return "편집 모드 확인 필요";

const string path = "Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Cheongun.prefab";
const string root = "Assets/08.Models/Characters/Runtime/Player/Cheongun/";
var keys = new[] { "face", "Body13_Neck", "01_Coat" };
var sources = new[] { "Refine/Portrait_InkFace.asset", "B05/Body13_Neck.asset", "Refine/Dress_CombatFit_01_Coat.asset" };
var counts = new[] { 24906, 792, 7002 };
var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
var before = System.IO.File.ReadAllBytes(path);
var utf = System.Text.Encoding.UTF8;
var edited = utf.GetString(before);
var originals = new Mesh[3];
var targets = keys.Select(k => root + "Refine/Cheongun_NeckFit_" + k + ".asset").ToArray();
for (int i = 0; i < keys.Length; i++)
{
    var part = skins.Single(s => s.name == keys[i]);
    var bones = part.bones;
    originals[i] = AssetDatabase.LoadAssetAtPath<Mesh>(root + sources[i]);
    if (!originals[i] || originals[i].vertexCount != counts[i] ||
        EditorUtility.IsDirty(prefab) || EditorUtility.IsDirty(part) ||
        bones[2].name != "Bind_Chest" || bones[3].name != "Bind_Neck" || bones[4].name != "Bind_Head")
        return "원본 또는 본 배열 확인 필요 " + keys[i];
    if (part.sharedMesh != originals[i] && AssetDatabase.GetAssetPath(part.sharedMesh) != targets[i])
        return "다른 수정본 유지 " + keys[i];
}

System.Func<float,float,float,float> smooth = (lo, hi, x) =>
    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lo, hi, x));
System.Func<float,float,float> ramp = (start, z) => {
    float t = Mathf.InverseLerp(start, .19f, z);
    return Mathf.Lerp(Mathf.SmoothStep(0, 1, t), t, .75f);
};
var weights = new float[4];
var indices = new int[4];
System.Func<BoneWeight> sorted = () => {
    System.Array.Sort(weights, indices);
    return new BoneWeight {
        boneIndex0 = indices[3], weight0 = weights[3],
        boneIndex1 = indices[2], weight1 = weights[2],
        boneIndex2 = indices[1], weight2 = weights[1],
        boneIndex3 = indices[0], weight3 = weights[0]
    };
};

var meshes = originals.Select(m => UnityEngine.Object.Instantiate(m)).ToArray();
var saved = new Mesh[3];
var mode = ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate;
byte[] applied = null;
try
{
    // 얼굴 메시의 로컬 Z가 세로축이다. 같은 높이의 턱끝과 입술은 X로 제외한다.
    var vertices = meshes[0].vertices;
    var skin = meshes[0].boneWeights;
    int count = 0;
    for (int i = 0; i < vertices.Length; i++)
    {
        var p = vertices[i];
        float z = p.z;
        if (z >= .19f || p.x < -.135f) continue;
        float throat = smooth(-.025f, .104f, z) * smooth(.19f, .104f, z);
        float lower = smooth(-.18f, -.03f, z) * smooth(.074f, -.03f, z);
        float front = smooth(.13f, -.074f, p.x);
        float baseWidth = smooth(-.02f, -.156f, z);
        vertices[i].x += front * (.018f * throat - .003f * lower - .064f * baseWidth);
        vertices[i].y *= 1 + .06f * baseWidth;

        // 가슴에서 머리까지 목 전체에 회전량을 분산한다.
        weights[0] = 1 - ramp(-.18f, z);
        weights[2] = ramp(-.09f, z);
        weights[1] = 1 - weights[0] - weights[2];
        weights[3] = 0;
        indices[0] = 2; indices[1] = 3; indices[2] = 4; indices[3] = 0;
        skin[i] = sorted();
        count++;
    }
    if (count != 3452) return "목 정점 범위 확인 필요";
    meshes[0].vertices = vertices;
    meshes[0].boneWeights = skin;

    // 안쪽 목 피부는 속옷과 공유하는 첫 고리를 그대로 두고 위쪽만 깃 안에 잡는다.
    skin = meshes[1].boneWeights;
    for (int i = 88; i < skin.Length; i++)
    {
        if (skin[i].boneIndex0 != 2 || skin[i].boneIndex1 != 3) return "안쪽 목 본 확인 필요";
        if (skin[i].weight1 <= .28f) continue;
        skin[i].weight1 = .28f + (skin[i].weight1 - .28f) / 16;
        skin[i].weight0 = 1 - skin[i].weight1;
    }
    meshes[1].boneWeights = skin;

    // 앞섶 중앙의 안감만 내리고 두 겹으로 접은 깃은 함께 움직인다.
    vertices = meshes[2].vertices;
    skin = meshes[2].boneWeights;
    for (int i = 0; i < vertices.Length; i++)
    {
        var p = vertices[i];
        float side = Mathf.Abs(p.x);
        if (i < 5483)
        {
            float fold = smooth(.028f, .012f, side) * smooth(.037f, .024f, p.z) *
                         smooth(-.015f, .008f, p.z) * smooth(1.23f, 1.27f, p.y);
            vertices[i].y -= .009f * fold;
        }
        else
        {
            float inner = smooth(1.211f, 1.248f, p.y) * smooth(1.292f, 1.25f, p.y) * smooth(.056f, .019f, side);
            vertices[i].y += .001f * inner;
            vertices[i].x *= 1 - .005f * inner;
        }
        float amount = smooth(1.255f, 1.303f, p.y) * smooth(.091f, .046f, side) * smooth(-.043f, .002f, p.z);
        var w = skin[i];
        if (amount <= 0 || w.boneIndex0 != 2) continue;
        vertices[i].x *= 1 - .075f * amount;
        vertices[i].y += .004f * amount;
        indices[0] = 2; indices[1] = w.boneIndex1; indices[2] = w.boneIndex2; indices[3] = w.boneIndex3;
        weights[0] = w.weight0; weights[1] = w.weight1; weights[2] = w.weight2; weights[3] = w.weight3;
        int neck = System.Array.IndexOf(indices, 3);
        if (neck < 0)
        {
            neck = 3;
            weights[0] += weights[neck];
            indices[neck] = 3;
            weights[neck] = 0;
        }
        float transfer = .32f * amount - weights[neck];
        if (transfer <= 0) continue;
        weights[0] -= transfer;
        weights[neck] += transfer;
        skin[i] = sorted();
    }
    for (int i = 0; i < 113; i++)
        if (vertices[2667+i] != vertices[4805+i] || !skin[2667+i].Equals(skin[4805+i]))
            return "옷깃 안팎 이음매 확인 필요 " + i;
    meshes[2].vertices = vertices;
    meshes[2].boneWeights = skin;

    for (int i = 0; i < keys.Length; i++)
    {
        var candidate = meshes[i];
        var target = targets[i];
        candidate.name = System.IO.Path.GetFileNameWithoutExtension(target);
        if (!System.IO.File.Exists(target) && !System.IO.File.Exists(target + ".meta"))
        {
            AssetDatabase.CreateAsset(candidate, target);
            AssetDatabase.SaveAssetIfDirty(candidate);
            AssetDatabase.ImportAsset(target, mode);
        }
        var loaded = saved[i] = AssetDatabase.LoadAssetAtPath<Mesh>(target);
        if (!loaded || EditorUtility.IsDirty(loaded) || !loaded.vertices.SequenceEqual(candidate.vertices) ||
            !loaded.boneWeights.SequenceEqual(candidate.boneWeights) || !loaded.bindposes.SequenceEqual(originals[i].bindposes) ||
            !loaded.triangles.SequenceEqual(originals[i].triangles) || loaded.blendShapeCount != originals[i].blendShapeCount)
            return "파생본 대조 필요 " + target;
        if (skins.Single(s => s.name == keys[i]).sharedMesh == loaded) continue;
        string sourceId = AssetDatabase.AssetPathToGUID(root + sources[i]);
        string targetId = AssetDatabase.AssetPathToGUID(target);
        if (sourceId.Length != 32 || targetId.Length != 32 || !edited.Contains(sourceId) ||
            edited.IndexOf(sourceId) != edited.LastIndexOf(sourceId)) return "메시 참조 확인 필요 " + keys[i];
        edited = edited.Replace(sourceId, targetId);
    }
    if (!before.SequenceEqual(System.IO.File.ReadAllBytes(path))) return "출전 프리팹 동시 수정 확인 필요";
    var next = utf.GetBytes(edited);
    if (!before.SequenceEqual(next))
    {
        applied = next;
        System.IO.File.WriteAllBytes(path, next);
        AssetDatabase.ImportAsset(path, mode);
    }
    var current = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<SkinnedMeshRenderer>(true);
    for (int i = 0; i < keys.Length; i++)
        if (current.Single(s => s.name == keys[i]).sharedMesh != saved[i])
            throw new System.Exception("출전 연결 불일치 " + keys[i]);
    return "청운 목과 깃 확인 완료 " + string.Join(", ", saved.Select(m => m.name));
}
catch
{
    if (applied != null && applied.SequenceEqual(System.IO.File.ReadAllBytes(path)))
    {
        System.IO.File.WriteAllBytes(path, before);
        AssetDatabase.ImportAsset(path, mode);
    }
    throw;
}
finally
{
    foreach (var mesh in meshes)
        if (mesh && !AssetDatabase.Contains(mesh)) UnityEngine.Object.DestroyImmediate(mesh);
}
