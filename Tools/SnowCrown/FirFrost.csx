if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
var city=PrefabUtility.LoadPrefabContents(path);
try{
    var trees=city.transform.Find("설산 전나무");
    var file=dir+"FirFrost.mat";
    var frost=AssetDatabase.LoadAssetAtPath<Material>(file);
    int n=0;
    foreach(var r in trees.GetComponentsInChildren<MeshRenderer>(true)){
        var list=r.sharedMaterials;
        bool changes=false;
        for(int i=0;i<list.Length;i++){
            if(!list[i]||list[i].name!="Fir_Branch")continue;
            if(!frost){
                frost=new Material(list[i]);
                frost.name="FirFrost";
                frost.SetColor("_Top_Color",new Color(.72f,.89f,.99f,0));
                frost.SetColor("_Bottom_Color",new Color(.105f,.263f,.315f,0));
                AssetDatabase.CreateAsset(frost,file);
            }
            list[i]=frost;
            changes=true;n++;
        }
        if(changes){r.sharedMaterials=list;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
    }
    if(n<63)return "가지 확인 "+n;
    bool ok;
    PrefabUtility.SaveAsPrefabAsset(city,path,out ok);
    return "저장 "+ok+" 가지 "+n;
}finally{PrefabUtility.UnloadPrefabContents(city);}
