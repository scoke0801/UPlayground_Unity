if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
System.Func<string, System.Type, object> read = (name,type) => {
    var json = System.IO.File.ReadAllText("Tools/SnowCrown/Layout/"+name+".json");
    var convert=System.Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json",true);
    return convert.GetMethod("DeserializeObject",new[]{typeof(string),typeof(System.Type)}).Invoke(null,new object[]{json,type});
};
var oldSchema = new {x=0f,y=0f,z=0f};
var entrySchema = new {id="",name="",guid="",kind="",x=0f,y=0f,z=0f,yaw=0f,scale=0f,old=oldSchema};
var tableSchema = new {buildings=new[]{entrySchema}};
var table=read("layout",tableSchema.GetType());
System.Func<object,string,object> field=(o,key)=>o.GetType().GetProperty(key).GetValue(o,null);
System.Func<object,string,float> num=(o,key)=>(float)field(o,key);
System.Func<object,Vector3> point=o=>new Vector3(num(o,"x"),num(o,"y"),num(o,"z"));
var rows=(System.Array)field(table,"buildings");
var mats=new System.Collections.Generic.Dictionary<string,Material>();
foreach(var key in new[]{"Ice","Ivory","Slate","Light","Gold","Wood","Roof","Tile","Paving"}){
    var mat=AssetDatabase.LoadAssetAtPath<Material>(dir+key+".mat");
    if(!mat||!mat.shader||ShaderUtil.ShaderHasError(mat.shader))return "재질 확인 "+key;
    mats.Add(key,mat);
}
var models=new System.Collections.Generic.Dictionary<string,Mesh>();
var slots=new System.Collections.Generic.Dictionary<string,Material[]>();
foreach(var f in System.IO.Directory.GetFiles(dir,"*.fbx")){
    var asset=AssetDatabase.LoadAssetAtPath<GameObject>(f);
    if(!asset)return "가져오기 확인 "+f;
    if(!System.Text.RegularExpressions.Regex.IsMatch(asset.name,"^(House[ABC]|Inn|Bath|Belfry|Workshop|Market|Footing|PalaceCrown|PalaceHall|CourtCrest|GateCrest|WallTrim|WatchCap|BastionCap)$"))continue;
    var source=asset.GetComponentInChildren<MeshFilter>();
    if(source.transform.localScale!=Vector3.one||source.transform.localRotation!=Quaternion.identity) return "축 확인 "+f;
    var list=source.GetComponent<Renderer>().sharedMaterials;
    for(int i=0;i<list.Length;i++)list[i]=mats[list[i].name.Replace("Village_","")];
    models.Add(asset.name,source.sharedMesh);
    slots.Add(asset.name,list);
}
models.Add("StarPavement",AssetDatabase.LoadAssetAtPath<Mesh>(dir+"StarPavement.asset"));
slots.Add("StarPavement",new[]{mats["Ivory"],mats["Gold"],mats["Ice"],mats["Slate"]});
if(!models["StarPavement"]||models.Count!=17)return "모델 누락";
// 기존 씬과 별도인 프리팹 편집 장면에서 검증이 끝난 경우에만 원본을 한 번 저장한다.
var root=PrefabUtility.LoadPrefabContents(path);
try{
    var all=root.GetComponentsInChildren<Transform>(true);
    System.Action<UnityEngine.Object> record=o=>{
        if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    };
    System.Action<GameObject,string> assign=(go,key)=>{
        var filter=go.GetComponent<MeshFilter>();if(!filter)filter=go.AddComponent<MeshFilter>();
        var renderer=go.GetComponent<MeshRenderer>();if(!renderer)renderer=go.AddComponent<MeshRenderer>();
        filter.sharedMesh=models[key]; renderer.sharedMaterials=slots[key];
        record(filter); record(renderer);
    };
    int added=0;
    System.Func<Transform,string,GameObject> add=(parent,key)=>{
        var go=new GameObject(key);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,root.scene);
        go.transform.SetParent(parent,false);
        go.layer=parent.gameObject.layer;
        assign(go,key);
        added++;
        return go;
    };
    if(root.transform.Find("거리와 광장/StarPavement"))return "이미 적용됨";
    int houses=0;
    var used=new System.Collections.Generic.HashSet<Transform>();
    foreach(var row in rows){
        var pos=point(field(row,"old"));
        string key=(string)field(row,"kind");
        Transform target=null;
        foreach(var t in all){
            if(t.name!=(string)field(row,"name")||(t.position-pos).sqrMagnitude>.0025f)continue;
            if(target)return "배치 중복 "+t.name;
            target=t;
        }
        if(!target||!used.Add(target))return "기존 배치 확인 "+field(row,"name")+" "+pos;
        var original=PrefabUtility.GetCorrespondingObjectFromSource(target.gameObject);
        if(!original||AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(original))!=(string)field(row,"guid"))return "원본 확인 "+target.name;
        target.gameObject.name=(key=="Market"?"MarketStall":"Village_House_Snow"+key);
        target.position=point(row);
        target.rotation=Quaternion.Euler(0,num(row,"yaw"),0);
        target.localScale=Vector3.one*num(row,"scale");
        record(target.gameObject); record(target);
        assign(target.gameObject,key);
        var collider=target.GetComponent<MeshCollider>();if(!collider)collider=target.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh=models[key];
        record(collider);
        houses++;
    }
    var plaza=add(root.transform.Find("거리와 광장"),"StarPavement");
    plaza.transform.position=new Vector3(3247,181,3225);
    plaza.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var spec=new{id="",kind="",x=0f,y=0f,z=0f,yaw=0f,width=0f,height=0f,depth=0f};
    var inputs=new{supports=new[]{spec},links=new[]{spec}};
    var data=read("step",inputs.GetType());
    System.Func<object,string,object> get=(o,k)=>o.GetType().GetProperty(k).GetValue(o,null);
    System.Func<object,string,float> number=(o,k)=>(float)get(o,k);
    Terrain terrain=null;
    foreach(var tile in Terrain.activeTerrains)if(tile.name=="Terrain_6_6")terrain=tile;
    if(!terrain)return "지형 없음";
    int ledges=0;
    foreach(var group in new[]{"supports","links"}){
        foreach(var step in (System.Array)get(data,group)){
            var center=new Vector3(number(step,"x"),number(step,"y"),number(step,"z"));
            float width=number(step,"width"),depth=number(step,"depth"),top=center.y+number(step,"height")*.5f;
            var rot=Quaternion.Euler(0,number(step,"yaw"),0);
            float low=999;
            foreach(float x in new[]{-.5f,0f,.5f})
            foreach(float z in new[]{-.5f,.5f}){
                var pos=center+rot*new Vector3(x*width,0,z*depth);
                float h=terrain.SampleHeight(pos)+terrain.GetPosition().y;
                low=Mathf.Min(h,low);
            }
            if(top-low<.01f)continue;
            var block=add(root.transform.Find("거리와 광장"),"Footing");
            block.name="WB_P04_Road_Footing_"+group+"_"+ledges++;
            float drop=top-low+.18f;
            block.transform.position=new Vector3(center.x,top-drop*.5f,center.z);
            block.transform.rotation=rot;
            block.transform.localScale=new Vector3(width,drop,depth);
            block.AddComponent<BoxCollider>().size=Vector3.one;
        }
    }
    int walls=0,towers=0,gates=0,keeps=0;
    var braziers=new System.Collections.Generic.HashSet<Vector3>();
    foreach(var t in all){
        var r=t.GetComponent<MeshRenderer>();
        var key=t.name;
        if(key=="Dng_Brazier"&&t.gameObject.activeSelf&&!braziers.Add(t.position)
            ||key=="Prop_StoneLantern"&&Vector3.Distance(t.position,new Vector3(3259.3f,188.63f,3248.5f))<.1f){
            t.gameObject.SetActive(false);
            record(t.gameObject);
        }
        if(key=="SnowboundCrownKeep"){
            keeps++;
            var crown=add(t,"PalaceCrown");
            var hall=add(t,"PalaceHall");
            crown.name="SnowboundCrownKeep_Crown"; hall.name="SnowboundCrownKeep_Hall";
            crown.AddComponent<MeshCollider>().sharedMesh=models["PalaceCrown"];
            foreach(var side in new[]{-1,1}){
                foreach(var z in new[]{3.6f,-5.55f}){
                    var box=hall.AddComponent<BoxCollider>();
                    box.center=new Vector3(side*4.53f,.51f,z);
                    box.size=new Vector3(.78f,1.02f,3.1f);
                }
                foreach(var z in new[]{-11.6f,-6f,0f,6f,11.6f}){
                    var col=hall.AddComponent<BoxCollider>();
                    col.center=new Vector3(side*9.27f,5.5f,z);
                    col.size=new Vector3(.72f,11,.72f);
                }
            }
        }
        if(!r||!r.enabled||used.Contains(t))continue;
        if(key=="Glacier_SevenLanternCrowns"||key=="Glacier_FracturedWingAndCascade"||
            key=="Keep_Bastions"||key.EndsWith("_Interior_IronLanterns")){
            r.enabled=false; record(r); continue;
        }
        string trim=null;
        switch(key){
            case "Castle_Wall_Straight":
            case "Castle_Wall_Buttress": trim="WallTrim"; walls++; break;
            case "Castle_Bastion_Tower": trim="BastionCap"; towers++; break;
            case "Dng_Watchtower": trim="WatchCap"; towers++; break;
            case "Castle_Gatehouse": trim="GateCrest"; gates++; break;
            case "Dng_Gatehouse": trim="CourtCrest"; gates++; break;
        }
        var list=r.sharedMaterials;
        if(trim!=null){
            var part=add(t,trim);
            part.name=key+" ("+trim+")";
            if(trim!="WallTrim")part.AddComponent<MeshCollider>().sharedMesh=models[trim];
            if(trim=="GateCrest"||trim=="BastionCap"){
                // 지역 복제본에서만 기와 지붕을 빼고 새 빙하 지붕으로 덮는다.
                var mf=t.GetComponent<MeshFilter>();
                var file=dir+trim+"Base.asset";
                var shell=AssetDatabase.LoadAssetAtPath<Mesh>(file);
                if(!shell){
                    shell=UnityEngine.Object.Instantiate(mf.sharedMesh);
                    shell.name=trim+"Base";
                    for(int j=0;j<list.Length;j++)if(list[j].name.StartsWith("M_Shade_Roof"))shell.SetTriangles(new int[0],j);
                    AssetDatabase.CreateAsset(shell,file);
                }
                var collision=t.GetComponent<MeshCollider>();
                if(collision&&collision.sharedMesh==mf.sharedMesh){
                    collision.sharedMesh=shell;
                    record(collision);
                }
                mf.sharedMesh=shell; record(mf);
            }
            for(int i=0;i<list.Length;i++){
                string n=list[i].name;
                list[i]=mats[n.Contains("Stone")||n.Contains("Ground")?"Slate":n.Contains("Iron")||n.Contains("Wood")?"Gold":n.Contains("Glacier")?"Ice":"Ivory"];
            }
        }else if(key.StartsWith("WB_P04_Road_")){
            if(list[0].name=="Dng_Stone_Floor")list[0]=mats["Paving"];
            else continue;
        }else if(key.StartsWith("Keep_")||key.StartsWith("Glacier_")&&!key.StartsWith("Glacier_Quarry")||key.Contains("_Interior_")){
            for(int i=0;i<list.Length;i++){
                string n=list[i].name;
                if(n.Contains("DeepIce")||n.Contains("LuminousGlass")||n.Contains("FrostCrystal"))list[i]=mats["Ice"];
                else if(n.Contains("SilverLimestone")||n.Contains("SnowLip"))list[i]=mats["Ivory"];
                else if(n.Contains("Brass")||n.Contains("Bronze")||n.Contains("Silver"))list[i]=mats["Gold"];
                else if(n.Contains("Oak"))list[i]=mats["Slate"];
                else if(n.Contains("Ashlar"))list[i]=mats["Tile"];
            }
        }else continue;
        r.sharedMaterials=list;record(r);
    }
    if(ledges!=70||keeps!=1||houses!=64||walls!=110||gates!=2||towers!=15)return "배치 수량 오류 "+houses+" "+walls+" "+gates+" "+towers;
    bool ok;
    PrefabUtility.SaveAsPrefabAsset(root,path,out ok);
    return "저장 "+ok+" 건물 "+houses+" 성벽 "+walls+" 문루 "+gates+" 탑 "+towers+" 추가 "+added;
}finally{ PrefabUtility.UnloadPrefabContents(root); }
