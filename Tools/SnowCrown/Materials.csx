if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
// 새 지역 재질만 갱신한다. 기존 적설 마스크와 빙하 광학은 프로젝트 셰이더를 공유한다.
var city = AssetDatabase.LoadAssetAtPath<GameObject>(path);
Material roof = null;
foreach(var r in city.GetComponentsInChildren<Renderer>(true))
    foreach(var m in r.sharedMaterials)
        if(m && m.name=="M_Shade_Roof_Snow_Weather") roof=m;
if(!roof) return "적설 원본 없음";
var ice = AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Ice.png");
var ivory = AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Ivory.png");
if(!ice||!ivory) return "텍스처 누락";
var paving=AssetDatabase.LoadAssetAtPath<Material>("Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/Materials/Crown_Ashlar_Masonry.mat");
if(!paving)return "포석 원본 누락";
var lit=Shader.Find("Universal Render Pipeline/Lit");
var glacier=Shader.Find("UPlayGround/Environment/Glacier Ice");
if(!lit||!glacier) return "셰이더 누락";
var keys=new[]{"Ice","Ivory","Gold","Slate","Light","Wood","Roof","Tile","Paving"};
var colors=new[]{"FFFFFF","EDF4FF","E9AE59","405878","FFCC74","70443B","36516D","5781A3","C7CED6"};
for(int i=0;i<keys.Length;i++){
    string key=keys[i], asset=dir+key+".mat";
    var m=AssetDatabase.LoadAssetAtPath<Material>(asset);
    bool create=!m;
    if(create)m=new Material(lit);
    m.name=key;
    Color col;
    if(!ColorUtility.TryParseHtmlString("#"+colors[i],out col))throw new System.Exception(key);
    if(key=="Ice"){
        m.shader=glacier;
        m.SetTexture("_Inclusions",ice);
        m.SetTexture("_BaseMap",ice);
        m.SetFloat("_Stone",.30f);
        m.SetFloat("_Grain",10f);
        m.SetFloat("_CrystalClarity",.94f);
        m.SetFloat("_Depth",.86f);
        m.SetFloat("_IceBase",178f);
        m.SetFloat("_IceRise",125f);
        m.SetFloat("_Frost",.19f);
        m.SetFloat("_Roughness",.105f);
        m.SetColor("_Core",new Color(.042f,.26f,.51f));
        m.SetColor("_Edge",new Color(.68f,.98f,1f));
    }else{
        if(key=="Roof"){
            m.shader=roof.shader;
            m.CopyPropertiesFromMaterial(roof);
            m.DisableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap",null);
        }
        m.SetColor("_BaseColor",col);
        m.SetTexture("_BaseMap",ivory);
        if(key=="Paving"){
            m.SetTexture("_BaseMap",paving.GetTexture("_BaseMap"));
            m.SetColor("_BaseColor",new Color(1.24f,1.33f,1.48f));
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_BumpMap",paving.GetTexture("_BumpMap"));
            m.SetFloat("_BumpScale",.55f);
        }
        m.SetFloat("_Metallic",key=="Gold"?.48f:.035f);
        m.SetFloat("_Smoothness",key=="Gold"?.71f:key=="Tile"?.68f:.29f);
        if(key=="Light"||key=="Gold"){
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",col.linear*(key=="Light"?2.1f:.14f));
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
        }
    }
    m.enableInstancing=true;
    if(create)AssetDatabase.CreateAsset(m,asset);
    else {EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m);}
}
return keys.Length;
