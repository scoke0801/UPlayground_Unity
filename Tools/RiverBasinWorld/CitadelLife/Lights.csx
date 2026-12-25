var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var scene=s;var yard=root.Find(title);if(yard.Find("CitadelWeighHouse/검량소 야간 조명"))return false;
var old=yard.Find("검량소 야간 조명");if(old&&old.GetComponentsInChildren<LODGroup>().Length>0)return false;
var template = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
    .Single(t => t.name == "호수 어부집" && t.parent && t.parent.name == "시각 연동 등잔");
var clock = template.parent.GetComponents<MonoBehaviour>()
    .Single(c => c && c.GetType().FullName == "UPlayGround.Gameplay.World.WorldTimeFixtureGroup");
var farm = AssetDatabase.LoadAssetAtPath<GameObject>(
    "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/House_Tile_D_Explore.prefab");
var sourceLight = farm.GetComponentsInChildren<Light>(true).Single(l => l.name == "Paper Lantern Light 1");
var supply=AssetDatabase.LoadAssetAtPath<Material>(dir+"Supply.mat");
var paper=AssetDatabase.LoadAssetAtPath<Material>(dir+"Paper.mat");
if(!paper){paper=new Material(supply);paper.EnableKeyword("_EMISSION");paper.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;paper.SetColor("_EmissionColor",new Color(.015f,.007f,.002f));paper.SetColor("_BaseColor",new Color(1,.81f,.53f));AssetDatabase.CreateAsset(paper,dir+"Paper.mat");}
var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Lantern.fbx");
var work=new GameObject("검량소 야간 조명");work.transform.SetParent(yard,false);
var glass=new List<Renderer>();var lamps=new List<Light>();
try{
foreach(int side in new[]{-1,1}){
var f=new GameObject("검량소 처마등").transform;f.SetParent(work.transform,false);
f.localRotation=Quaternion.Euler(0,180,0);f.localPosition=new Vector3(side*1.8f,2.26f,-1.475f);
var group=f.gameObject.AddComponent<LODGroup>();var levels=new List<LOD>();
foreach(var source in model.GetComponentsInChildren<MeshFilter>(true).OrderBy(m=>m.name)){
var obj=new GameObject(source.name);obj.transform.SetParent(f,false);
var mesh=source.sharedMesh;
if(mesh.subMeshCount!=2||mesh.bounds.center.z<0)throw new Exception(mesh.name+mesh.bounds);
obj.AddComponent<MeshFilter>().sharedMesh=mesh;
var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterials=new[]{supply,paper};mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
glass.Add(mr);levels.Add(new LOD(new[]{.052f,.024f,.008f}[levels.Count],new Renderer[]{mr}));}
group.SetLODs(levels.ToArray());group.RecalculateBounds();
if(side==1)continue;
var bulb=new GameObject("등불");bulb.transform.SetParent(f,false);bulb.transform.localPosition=new Vector3(0,-.302f,.25f);
var point=bulb.AddComponent<Light>();EditorUtility.CopySerialized(sourceLight,point);point.enabled=false;point.shadows=LightShadows.None;point.range=3.5f;lamps.Add(point);}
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
    Undo.RegisterCreatedObjectUndo(work, title);if(old)Undo.DestroyObjectImmediate(old.gameObject);
    return new { emitters = glass.Count, points = lamps.Select(l => l.transform.parent.name).ToArray(), shadows = 0 };
}
catch
{
    UnityEngine.Object.DestroyImmediate(work);
    throw;
}


