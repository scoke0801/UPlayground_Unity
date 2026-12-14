if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

var root=PrefabUtility.LoadPrefabContents(path);
try{
    System.Action<UnityEngine.Object> record=o=>{if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);};
    var keys=new System.Collections.Generic.HashSet<string>();
    int halls=0,trees=0,markets=0,yards=0,library=0,gate=0,homes=0;
    var positions=new System.Collections.Generic.HashSet<Vector3>();
    var all=root.GetComponentsInChildren<Transform>(true);
    foreach(var t in all){
        if(t.name=="Fir_03"&&t.position.z>3170&&t.position.z<3392&&t.parent.name=="생활 소품과 사면"){
            positions.Add(t.position);
            t.gameObject.SetActive(false);record(t.gameObject);trees++;continue;
        }
        string key="";
        string[] map=null;
        if(t.name=="MarketStall"){
            int level=Mathf.RoundToInt((t.position.z-3216)/5.55f);
            key="Market"+(char)('A'+level*2+(t.position.x>3247?1:0));
            if(!keys.Add(key))return "가판 중복 "+key;
            markets++;
        }else if(t.name.StartsWith("SnowYard")){key=t.name.Substring(4);yards++;}
        else if(t.name.Contains("_Quarter_Fence_")){key="Fence";yards++;}
        else if(t.name.Contains("_Quarter_Rack_")){key="Rack";yards++;}
        else if(t.name=="Village_House_SnowHouseG"||t.name=="Village_House_SnowHouseF"){key=t.name.Substring(t.name.Length-6);homes++;}
        else if(t.name=="SnowboundCrownKeep_Hall"){
            key="PalaceHall";halls++;
        }else if(t.name=="Dng_Gatehouse"){
            key="CourtGatehouse";map=new[]{"RoyalSlate","RoyalIce","RoyalSlate","Brass"};gate++;
        }else if(t.name=="SnowboundCrownKeep_Interior_LibraryBooks"){
            key="LibraryBooks";map=new[]{"Vellum","Ink","Brass","Wine","Soot","Ochre","Pine"};library++;
        }else if(t.name=="SnowboundCrownKeep_Interior_LibraryCasework"){
            key="LibraryCasework";map=new[]{"Oak","Brass"};library++;
        }else continue;
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(dir+key+".fbx");
        if(!asset)return "모델 없음 "+key;
        var src=asset.GetComponentInChildren<MeshFilter>();
        var f=t.GetComponent<MeshFilter>();var r=t.GetComponent<MeshRenderer>();
        var slots=src.GetComponent<MeshRenderer>().sharedMaterials;
        var old=r.sharedMaterials;
        if(map!=null&&map.Length!=slots.Length)return "슬롯 수 "+key;
        for(int j=0;j<slots.Length;j++){
            string k=map==null?slots[j].name.Split('.')[0].Replace("Village_",""):map[j];
            Material mat=null;
            if(k=="Light")k="Wick";
            if(key=="PalaceHall"&&k!="Glow"&&k!="Wick")k="Royal"+k;
            if(key.StartsWith("House")){
                foreach(var m in old)if(m&&(m.name==k||m.name=="Royal"+k||(k=="Wood"&&m.name.StartsWith("Timber"))||(k=="Roof"&&m.name.StartsWith("Roof"))))mat=m;
            }
            if(key.StartsWith("Market")){
                if((key=="MarketD"||key=="MarketG")&&k=="Gold")k="Leaf";
                if(k=="Roof")k=new[]{"RoofClay","Roof","RoofPine","Roof","RoofPine","RoofClay","Roof","RoofPine"}[key[6]-'A'];
                else if(k=="Wood")k="Awning";
            }else if(k=="Wood"&&map==null&&!key.StartsWith("House"))k="Oak";
            if(!mat)mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Trades/"+k+".mat");
            if(!mat)mat=AssetDatabase.LoadAssetAtPath<Material>(dir+"Relief/"+k+".mat");
            if(!mat)mat=AssetDatabase.LoadAssetAtPath<Material>(dir+k+".mat");
            if(!mat||ShaderUtil.ShaderHasError(mat.shader))return "재질 오류 "+key+" "+k;
            slots[j]=mat;
        }
        f.sharedMesh=src.sharedMesh;r.sharedMaterials=slots;record(f);record(r);
        var col=t.GetComponent<MeshCollider>();
        if(col){col.sharedMesh=f.sharedMesh;record(col);}
    }
    string report="나무 "+trees+" 위치 "+positions.Count+" 시장 "+markets+" 마당 "+yards+" 서재 "+library+" 문 "+gate+" 주택 "+homes;
    if(halls!=1||trees!=30||positions.Count!=10||markets!=8||yards!=18||library!=2||gate!=1||homes!=5)return "수량 확인 "+report;
    bool ok;PrefabUtility.SaveAsPrefabAsset(root,path,out ok);
    return ok+" "+report;
}finally{PrefabUtility.UnloadPrefabContents(root);}
