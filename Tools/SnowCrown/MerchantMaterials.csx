if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

string folder=dir+"Trades/";
// 재질 이름, 표면, 염색, 금속성, 매끄러움, 요철, 그늘의 보조색, 가로·세로 반복
var rows=new[]{
    "Trout Trout FFFFFF 17 66 38 8 1 1",
    "Fin Fin E7ECEA 4 43 35 7 1 1",
    "BoltRed Brocade E94E69 0 22 64 8 2 1",
    "BoltGreen Brocade 53C8A4 0 22 64 8 2 1",
    "BoltBlue Brocade 579EE3 0 22 64 8 2 1",
    "BoltGold Brocade FFC767 0 22 64 8 2 1",
    "ElixirRed Glass F13368 24 93 48 25 1 1",
    "ElixirGreen Glass 22DEAF 24 93 48 24 1 1",
    "ElixirBlue Glass 39B9FE 24 93 48 26 1 1",
    "Cork Cork EADDD4 0 22 52 8 2 1",
    "Label Label FFF6E9 0 26 15 15 6 1",
    "Seal Seal FFFFFF 4 54 49 12 1 1",
    "Leaf Leaf FFF5E9 62 67 42 26 1 1"
};
foreach(var row in rows){
    var a=row.Split(' ');
    string file=folder+a[0]+".mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
    var image=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+a[1]+".png");
    var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+a[1]+"Normal.png");
    Color color;
    if(!image||!normal||!ColorUtility.TryParseHtmlString("#"+a[2],out color))return row;
    bool create=!mat;
    if(create)mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    mat.name=a[0];
    mat.SetColor("_BaseColor",color);
    mat.SetTexture("_BaseMap",image);
    mat.SetTextureScale("_BaseMap",new Vector2(int.Parse(a[7]),int.Parse(a[8])));
    mat.SetFloat("_Metallic",int.Parse(a[3])*.01f);
    mat.SetFloat("_Smoothness",int.Parse(a[4])*.01f);
    mat.SetTexture("_BumpMap",normal);
    mat.SetFloat("_BumpScale",int.Parse(a[5])*.01f);
    mat.EnableKeyword("_NORMALMAP");
    mat.SetTexture("_EmissionMap",image);
    mat.SetColor("_EmissionColor",color.linear*(int.Parse(a[6])*.01f));
    mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
    mat.EnableKeyword("_EMISSION");
    if(create)AssetDatabase.CreateAsset(mat,file);
    else {EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);}
}
return rows.Length;
