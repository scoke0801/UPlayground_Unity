if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

string folder=dir+"Trades/";
var palette=new[]{"Bark","Endgrain","Canvas","Stave","Iron","Berry","Sage","Honey","Oak","Ink","Wine","Soot","Ochre","Pine","Vellum","Brass","Awning","Crust","Crumb","KnitRed","KnitBlue","KnitCream"};
var colors=new[]{"D4C8C2","DFD2C6","FBF6F0","DAE0EA","475569","A5273D","326B53","DA843B","858499","4068B9","BC3F58","635069","C47E41","318E79","FFF7DE","D29648","985E46","FFFAF5","FFCB83","CD3042","3678AA","FFF9F4"};
for(int i=0;i<palette.Length;i++){
    var key=palette[i];
    var file=folder+key+".mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
    bool create=!mat;
    if(create)mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    mat.name=key;
    Color color;
    if(!ColorUtility.TryParseHtmlString("#"+colors[i],out color))return key;
    mat.SetColor("_BaseColor",color);
    mat.SetFloat("_Metallic",i==4||i==15?.68f:0);
    mat.SetFloat("_Smoothness",i==4||i==15?.56f:i>=9&&i<=13?.38f:.24f);
    if(i<4||i==8||i==16){
        string tex=i<4?key:"Stave";
        var image=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+tex+".png");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+tex+"Normal.png");
        if(!normal||!image)return "원본 확인 "+key;
        mat.SetTexture("_BaseMap",image);
        mat.SetTexture("_BumpMap",normal);
        mat.SetFloat("_BumpScale",i==0?.85f:i==2?.42f:.55f);
        mat.EnableKeyword("_NORMALMAP");
        if(i==8||i==16)mat.SetTextureScale("_BaseMap",new Vector2(.75f,.61f));
    }else if((i>=9&&i<=14)||i>=17){
        string tex=i==14?"Pages":i<14?"Leather":key.StartsWith("Knit")?"Wool":"Crust";
        var image=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+tex+".png");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+tex+"Normal.png");
        if(!image||!normal)return "표면 누락 "+key;
        if(key!="Crumb")mat.SetTexture("_BaseMap",image);
        mat.SetTexture("_BumpMap",normal);
        mat.SetFloat("_BumpScale",tex=="Wool"?1.05f:tex=="Leather"?.72f:.60f);
        mat.EnableKeyword("_NORMALMAP");
        if(tex=="Wool")mat.SetTextureScale("_BaseMap",Vector2.one*1.8f);
        if(i<15)mat.SetTexture("_EmissionMap",image);
    }else{
        string tex=i==15?"Gold":i==4?"Stone":"Velvet";
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Relief/"+tex+"Normal.png"));
        mat.SetFloat("_BumpScale",i==4?.65f:.38f);
        mat.EnableKeyword("_NORMALMAP");
    }
    if(i>=8&&i<=15){
        mat.SetColor("_EmissionColor",color.linear*(i==15?.23f:.15f));
        mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
        mat.EnableKeyword("_EMISSION");
    }
    if(create)AssetDatabase.CreateAsset(mat,file);
    else {EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);}
}
return palette.Length;
