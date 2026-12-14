if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
string detail=dir+"Relief/";
int changed=0;
foreach(var file in System.IO.Directory.GetFiles(detail,"*.png")){
    string asset=file.Replace('\\','/');
    bool normal=asset.EndsWith("Normal.png");
    var importer=AssetImporter.GetAtPath(asset) as TextureImporter;
    var kind=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
    if(importer.textureType==kind&&!importer.sRGBTexture&&importer.anisoLevel==4&&importer.filterMode==FilterMode.Trilinear)continue;
    importer.textureType=kind;
    importer.convertToNormalmap=false;
    importer.sRGBTexture=false;
    importer.wrapMode=TextureWrapMode.Repeat;
    importer.mipmapEnabled=true;
    importer.filterMode=FilterMode.Trilinear;
    importer.anisoLevel=4;
    importer.textureCompression=TextureImporterCompression.CompressedHQ;
    importer.maxTextureSize=1024;
    importer.SaveAndReimport();
    changed++;
}
return changed;
