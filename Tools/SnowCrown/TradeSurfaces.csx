if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

string folder=dir+"Trades/";
if(!AssetDatabase.IsValidFolder(dir+"Trades"))AssetDatabase.CreateFolder(dir.TrimEnd('/'),"Trades");
foreach(string sheet in new[]{"Trades","Winter","Merchants","Apothecary"}){
    var atlas=new Texture2D(2,2,TextureFormat.RGB24,false,true);
    try{
        if(!atlas.LoadImage(System.IO.File.ReadAllBytes("Tools/SnowCrown/Textures/"+sheet+".png")))return "원본 읽기 오류";
        var names=sheet=="Merchants"?new[]{"Trout","Fin","Brocade","Glass"}:
            sheet=="Apothecary"?new[]{"Label","Cork","Seal","Leaf"}:
            sheet=="Winter"?new[]{"Crust","Wool","Leather","Pages"}:new[]{"Bark","Endgrain","Canvas","Stave"};
        int half=atlas.width/2,size=half-12;
        if(atlas.width!=atlas.height||size<480)return "크기 확인";
        for(int k=0;k<4;k++){
            var pixels=atlas.GetPixels((k%2)*half+6,(k<2?half:0)+6,size,size);
            var outTex=new Texture2D(size,size,TextureFormat.RGB24,false,true);
            try{
                string target=folder+names[k];
                // 표지 염색과 속지 색을 재질에서 조절하도록 가죽 바탕의 갈색을 중화한다.
                if(names[k]=="Leather")for(int j=0;j<pixels.Length;j++){
                    float shade=Mathf.Clamp01(.80f+(pixels[j].grayscale-.61f)*1.48f);
                    pixels[j]=new Color(shade,shade,shade);
                }
                outTex.SetPixels(pixels);outTex.Apply();
                System.IO.File.WriteAllBytes(target+".png",outTex.EncodeToPNG());
                // 옹이, 수피와 직조 무늬의 명도 변화에서 탄젠트 공간 요철을 추출한다.
                var normal=new Color[pixels.Length];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    int i=y*size+x;
                    float u=pixels[y*size+Mathf.Max(x-1,0)].grayscale-pixels[y*size+Mathf.Min(x+1,size-1)].grayscale;
                    float v=pixels[Mathf.Max(y-1,0)*size+x].grayscale-pixels[Mathf.Min(y+1,size-1)*size+x].grayscale;
                    var n=new Vector3(u,v,.67f).normalized;
                    normal[i]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z);
                }
                outTex.SetPixels(normal);outTex.Apply();
                System.IO.File.WriteAllBytes(target+"Normal.png",outTex.EncodeToPNG());
                foreach(string suffix in new[]{"","Normal"}){
                    string file=target+suffix+".png";
                    AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
                    var imp=(TextureImporter)AssetImporter.GetAtPath(file);
                    imp.npotScale=TextureImporterNPOTScale.None;
                    imp.mipmapEnabled=true;
                    imp.wrapMode=names[k]=="Trout"?TextureWrapMode.Clamp:sheet=="Trades"?TextureWrapMode.Mirror:TextureWrapMode.Repeat;
                    if(sheet!="Trades"){
                        imp.anisoLevel=4;
                        imp.mipMapBias=-.45f;
                        imp.textureCompression=TextureImporterCompression.CompressedHQ;
                    }
                    if(suffix!=""){imp.textureType=TextureImporterType.NormalMap;imp.sRGBTexture=false;}
                    imp.SaveAndReimport();
                }
            }finally{UnityEngine.Object.DestroyImmediate(outTex);}
        }
    }finally{UnityEngine.Object.DestroyImmediate(atlas);}
}
return "표면 16종";

