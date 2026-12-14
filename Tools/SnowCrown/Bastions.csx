if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
string detail=dir+"Relief/";

var root=PrefabUtility.LoadPrefabContents(path);
try{
    var foot=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"BastionFoot.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
    var mat=AssetDatabase.LoadAssetAtPath<Material>(detail+"RoyalSlate.mat");
    if(!mat||foot.subMeshCount!=1)return "석재 재질 확인";
    int count=0;
    foreach(var t in root.GetComponentsInChildren<Transform>(true)){
        if(t.name!="Castle_Bastion_Tower"||t.position.y<240)continue;
        string name=t.name+" (Foundation)";
        if(t.Find(name))return "이미 적용";
        var go=new GameObject(name);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,root.scene);
        go.layer=t.gameObject.layer;
        go.transform.SetParent(t,false);
        go.AddComponent<MeshFilter>().sharedMesh=foot;
        go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        go.AddComponent<MeshCollider>().sharedMesh=foot;
        count++;
    }
    if(count!=3)return "대상 확인 "+count;
    bool saved;
    PrefabUtility.SaveAsPrefabAsset(root,path,out saved);
    return saved+" / "+count;
}finally{PrefabUtility.UnloadPrefabContents(root);}
