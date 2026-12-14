if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
string detail=dir+"Relief/";
// 지역 프리팹에만 새 메시와 재질을 연결한다. 기존 상호작용과 충돌 기준은 유지한다.
var models=new System.Collections.Generic.Dictionary<string,Mesh>();
var slots=new System.Collections.Generic.Dictionary<string,Material[]>();
foreach(var key in new[]{"PalaceHall","PalaceCrown","GateCrest","CourtCrest","BastionCap","WatchCap","WallTrim","Throne"}){
    var model=AssetDatabase.LoadAssetAtPath<GameObject>(dir+key+".fbx");
    if(!model)return key+" 모델 없음";
    var f=model.GetComponentInChildren<MeshFilter>();
    var mesh=f.sharedMesh;
    if(!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent))return key+" 탄젠트 누락";
    var list=f.GetComponent<Renderer>().sharedMaterials;
    for(int i=0;i<list.Length;i++){
        string name=list[i].name.Replace("Throne_","");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(name=="Light"?dir+"Light.mat":detail+"Royal"+name+".mat");
        if(!mat||ShaderUtil.ShaderHasError(mat.shader))return key+" 재질 확인 "+name;
        list[i]=mat;
    }
    models.Add(key,mesh);
    slots.Add(key,list);
}
var root=PrefabUtility.LoadPrefabContents(path);
try{
    int count=0,legacy=0;
    foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)){
        var r=f.GetComponent<MeshRenderer>();
        if(!r)continue;
        if(f.name=="Dng_Watchtower"){
            // 새 장식이 탑 몸통까지 덮는다. 옛 원뿔 지붕과 중복 충돌을 제거한다.
            var child=f.transform.Find("Dng_Watchtower (WatchCap)");
            if(!child||child.GetComponent<MeshCollider>().sharedMesh!=models["WatchCap"])return "망루 충돌 확인";
            r.enabled=false;
            var c=f.GetComponent<MeshCollider>();
            c.enabled=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            legacy++;
            continue;
        }
        string key=System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(f.sharedMesh));
        if(f.name=="SnowboundCrownKeep_Interior_CrownThrone"){
            key="Throne";
            if(f.GetComponents<BoxCollider>().Length!=2)return "왕좌 충돌 확인";
            f.sharedMesh=models[key];
            PrefabUtility.RecordPrefabInstancePropertyModifications(f);
        }
        if(!models.ContainsKey(key))continue;
        if(models[key]!=f.sharedMesh)return "메시 연결 확인 "+key;
        r.sharedMaterials=slots[key];
        if(PrefabUtility.IsPartOfPrefabInstance(r))PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        count++;
    }
    if(count!=130||legacy!=2)return "수량 확인 "+count+" / "+legacy;
    bool saved;
    PrefabUtility.SaveAsPrefabAsset(root,path,out saved);
    return saved+" / "+count;
}finally{PrefabUtility.UnloadPrefabContents(root);}
