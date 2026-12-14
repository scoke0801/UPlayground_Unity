if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

var ice=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Ice.png");
var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Relief/IceNormal.png");
if(!ice||!normal)return "빙면 확인";
foreach(var name in new[]{"Glow","Wick"}){
    string file=dir+"Trades/"+name+".mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
    bool create=!mat;
    if(create)mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    mat.name=name;
    bool crystal=name=="Glow";
    mat.SetColor("_BaseColor",crystal?new Color(.55f,.94f,1f):new Color(1,.69f,.24f));
    mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
    mat.EnableKeyword("_EMISSION");
    mat.SetColor("_EmissionColor",crystal?new Color(.22f,1.85f,2.7f):new Color(1.05f,.45f,.069f));
    if(crystal){
        mat.SetTexture("_BaseMap",ice);
        mat.SetTexture("_EmissionMap",ice);
        mat.SetTexture("_BumpMap",normal);
        mat.SetFloat("_BumpScale",.38f);mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Smoothness",.86f);
    }
    if(create)AssetDatabase.CreateAsset(mat,file);
    else {EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);}
}
return "ok";
