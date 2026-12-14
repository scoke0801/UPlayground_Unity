if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
string detail=dir+"Relief/";
// 성채 장식 전용 복제 재질을 만들어 마을 전체의 재질과 비용을 그대로 유지한다.
var keys=new[]{"Gold","Ivory","Ice","Slate","Tile","Velvet","Wood"};
var groups=new[]{"Gold","Stone","Ice","Stone","Stone","Velvet","Wood"};
var normals=new[]{1.38f,.96f,1.24f,1.18f,.71f,.72f,1.08f};
var heights=new[]{.004f,.006f,.005f,.008f,.004f,.002f,.004f};
var report=new System.Text.StringBuilder();
for(int i=0;i<keys.Length;i++){
    var key=keys[i];
    var src=AssetDatabase.LoadAssetAtPath<Material>(dir+(key=="Velvet"?"Slate":key)+".mat");
    var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(detail+groups[i]+"Normal.png");
    var height=AssetDatabase.LoadAssetAtPath<Texture2D>(detail+groups[i]+"Height.png");
    if(!normal||!height||!src||!src.HasProperty("_ParallaxMap")||ShaderUtil.ShaderHasError(src.shader))return "확인 "+key;
    var file=detail+"Royal"+key+".mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
    bool create=!mat;
    if(create)mat=new Material(src);
    mat.name="Royal"+key;
    mat.SetTexture("_BumpMap",normal);
    mat.SetTexture("_ParallaxMap",height);
    mat.SetFloat("_BumpScale",normals[i]);
    mat.SetFloat("_Parallax",heights[i]);
    if(key=="Ice"){
        mat.SetFloat("_IceRelief",1);
        mat.EnableKeyword("_ICE_RELIEF");
        mat.SetFloat("_CrystalClarity",.75f);
    }else{
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_PARALLAXMAP");
        mat.SetTexture("_OcclusionMap",height);
        mat.SetFloat("_OcclusionStrength",key=="Gold"?.38f:.22f);
        mat.EnableKeyword("_OCCLUSIONMAP");
        if(key=="Velvet"){
            mat.SetColor("_BaseColor",new Color(.59f,.045f,.143f));
            mat.SetFloat("_Smoothness",.34f);
        }
        if(key=="Gold"){
            mat.SetColor("_BaseColor",new Color(1,.764f,.39f));
            mat.SetFloat("_Smoothness",.67f);
            mat.SetFloat("_Metallic",.68f);
            mat.SetColor("_EmissionColor",new Color(.068f,.032f,.007f));
        }
    }
    if(create)AssetDatabase.CreateAsset(mat,file);
    else {EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);}
    report.AppendLine(key+" "+string.Join(",",mat.shaderKeywords));
}
return report.ToString();
