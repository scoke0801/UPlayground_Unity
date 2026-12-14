if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

var city=GameObject.Find("설산 성채 도시");
if(!city)return "도시 없음";
var models=new System.Collections.Generic.HashSet<string>();
var markets=new System.Collections.Generic.HashSet<string>();
var mats=new System.Collections.Generic.HashSet<Material>();
int errors=0,trees=0,affected=0,hit=0,visible=0;
long tris=0;
var notes=new System.Text.StringBuilder();
foreach(var t in city.GetComponentsInChildren<Transform>(true)){
    if(t.name=="Fir_03"&&t.parent.name=="생활 소품과 사면"&&t.position.z>3170&&t.position.z<3392){
        if(t.gameObject.activeInHierarchy)errors++;else trees++;
    }
    if(!t.gameObject.activeInHierarchy)continue;
    var f=t.GetComponent<MeshFilter>();var r=t.GetComponent<MeshRenderer>();
    if(!f||!r||!r.enabled)continue;
    var mesh=f.sharedMesh;
    if(!mesh){errors++;notes.AppendLine(t.name);continue;}
    string src=AssetDatabase.GetAssetPath(mesh);
    if(!src.StartsWith(dir))continue;
    visible++;
    for(int i=0;i<mesh.subMeshCount;i++)tris+=mesh.GetIndexCount(i)/3;
    string key=System.IO.Path.GetFileNameWithoutExtension(src);
    if(!System.Text.RegularExpressions.Regex.IsMatch(key,"^(Market[A-H]|House[FG]|Fence|Rack|YardCart|YardTimber|YardWash|CourtGatehouse|LibraryBooks|LibraryCasework|PalaceHall)$"))continue;
    affected++;
    var mc=f.GetComponent<MeshCollider>();
    if(key=="CourtGatehouse"){
        // 문루는 아치 통행을 위해 양쪽과 상단의 상자 충돌 세 개를 사용한다.
        var boxes=t.GetComponents<BoxCollider>();
        if(!mc||mc.enabled||mc.sharedMesh!=mesh||boxes.Length!=3)errors++;
        foreach(var b in boxes)if(!b.enabled||b.isTrigger)errors++;
    }else if(mc&&(!mc.enabled||mc.sharedMesh!=mesh)){errors++;notes.AppendLine("충돌 "+key);}
    if(t.name=="MarketStall"){
        markets.Add(key);RaycastHit ray;
        if(mc&&mc.Raycast(new Ray(t.position+Vector3.up*12,Vector3.down),out ray,12))hit++;else errors++;
    }
    var slots=r.sharedMaterials;
    if(mesh.subMeshCount!=slots.Length)errors++;
    if(key=="MarketD"||key=="MarketB"||key=="MarketG"){
        var original=AssetDatabase.LoadAssetAtPath<GameObject>(src).GetComponentInChildren<MeshRenderer>().sharedMaterials;
        if(original.Length!=slots.Length)errors++;
        for(int j=0;j<Mathf.Min(original.Length,slots.Length);j++){
            string expected=original[j].name.Split('.')[0].Replace("Village_","");
            if(expected=="Wood")expected="Awning";
            if(expected=="Light")expected="Wick";
            if(expected=="Gold"&&key!="MarketB")expected="Leaf";
            if(!slots[j]||slots[j].name!=expected){errors++;notes.AppendLine(key+" 슬롯 "+j+" "+expected);}
        }
    }
    foreach(var m in slots){
        if(!m||ShaderUtil.ShaderHasError(m.shader)){errors++;continue;}
        if(!mats.Add(m))continue;
        if(m.name=="Bark"||m.name=="Stave"||m.name=="Canvas"||m.name=="Endgrain"){
            if(!m.GetTexture("_BaseMap")||!m.GetTexture("_BumpMap")||!m.IsKeywordEnabled("_NORMALMAP"))errors++;
            notes.AppendLine(m.name+" "+m.GetTexture("_BaseMap").width);
        }
        if((m.name=="Glow"||m.name=="Wick")&&!m.IsKeywordEnabled("_EMISSION"))errors++;
    }
    if(!models.Add(key))continue;
    if(mesh.uv.Length!=mesh.vertexCount||mesh.normals.Length!=mesh.vertexCount||mesh.tangents.Length!=mesh.vertexCount){notes.AppendLine("채널 "+key);errors++;}
    foreach(var tangent in mesh.tangents)if(!(tangent.sqrMagnitude>1.8f&&tangent.sqrMagnitude<2.2f)){notes.AppendLine("탄젠트 "+key);errors++;break;}
}
foreach(string key in new[]{"Crust","Crumb","KnitRed","KnitBlue","KnitCream","Vellum","Ink","Wine","Soot","Pine","Ochre"}){
    var material=AssetDatabase.LoadAssetAtPath<Material>(dir+"Trades/"+key+".mat");
    string tex=key.StartsWith("Knit")?"Wool":key=="Vellum"?"Pages":key=="Crust"||key=="Crumb"?"Crust":"Leather";
    if(!material||!mats.Contains(material)||!material.IsKeywordEnabled("_NORMALMAP")||
        material.GetTexture("_BumpMap")!=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Trades/"+tex+"Normal.png")||
        (key!="Crumb"&&material.GetTexture("_BaseMap")!=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Trades/"+tex+".png"))){
        errors++;notes.AppendLine("표면 확인 "+key);
    }
}
foreach(var key in new[]{"Trout","Fin","BoltBlue","BoltRed","BoltGreen","BoltGold","ElixirBlue","ElixirRed","ElixirGreen","Label","Cork","Seal","Leaf"}){
    var material=AssetDatabase.LoadAssetAtPath<Material>(dir+"Trades/"+key+".mat");
    string tex=key.StartsWith("Bolt")?"Brocade":key.StartsWith("Elixir")?"Glass":key;
    if(!material||!mats.Contains(material)||!material.IsKeywordEnabled("_NORMALMAP")||
        !material.IsKeywordEnabled("_EMISSION")||!material.GetTexture("_BumpMap")||!material.GetTexture("_BaseMap")||
        material.GetTexture("_BaseMap").name!=tex||material.GetTexture("_BumpMap").name!=tex+"Normal"){
        errors++;notes.AppendLine("상품 재질 "+key);
    }
}
if(affected!=35||models.Count!=19||markets.Count!=8||trees!=30)errors++;
return notes.ToString()+"교체 "+affected+" 모델 "+models.Count+" 시장 "+markets.Count+" 지붕 "+hit+" 비활성 "+trees+" 전체 "+visible+" 삼각형 "+tris+" 오류 "+errors+" dirty "+city.scene.isDirty;
