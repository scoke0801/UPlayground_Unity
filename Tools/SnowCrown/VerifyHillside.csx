if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

System.Func<string, System.Type, object> read = (name,type) => {
    var json = System.IO.File.ReadAllText("Tools/SnowCrown/Layout/"+name+".json");
    var convert=System.Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json",true);
    return convert.GetMethod("DeserializeObject",new[]{typeof(string),typeof(System.Type)}).Invoke(null,new object[]{json,type});
};
var spec=new{id="",kind="",x=0f,z=0f,yaw=0f,scale=0f,width=0f,depth=0f,px=0f,pz=0f,angle=0f};
var input=read("hillside",new{buildings=new[]{spec}}.GetType());
System.Func<object,string,object> field=(o,k)=>o.GetType().GetProperty(k).GetValue(o,null);
System.Func<object,string,float> n=(o,k)=>(float)field(o,k);
var plots=(System.Array)field(input,"buildings");
var data=AssetDatabase.LoadAssetAtPath<TerrainData>(dir.Replace("SnowCrown/","SnowFortressCitadelTerrain_SnowApproach_Rockfall.asset"));
if(data.heightmapResolution!=513||data.size!=new Vector3(512,800,512))return "지형 크기 확인";

var root=GameObject.Find("설산 성채 도시");
var all=root.GetComponentsInChildren<Transform>(true);
Terrain terrain=null;
foreach(var t in Terrain.activeTerrains)if(t.terrainData==data)terrain=t;
if(!terrain)return "지형 연결 확인";
System.Func<Vector3,float> ground=p=>terrain.SampleHeight(p)+terrain.GetPosition().y;
var sb=new System.Text.StringBuilder();
var types=new System.Collections.Generic.HashSet<string>();
int err=0,hit=0;
float low=999,high=-999,worst=0,corner=0;
var doors=new[]{-.79f,.74f,0,-1.63f,1.22f,-.95f,0,.6f,-1.22f,0,0,0,0,0,0};
    foreach(var row in plots){
        string key=(string)field(row,"kind");
        float scale=n(row,"scale"),width=n(row,"width"),depth=n(row,"depth");
        bool yard=key.StartsWith("Yard");
        float door=key.StartsWith("House")?doors[key[5]-65]:key=="Workshop"?2.2f:key=="Bath"?-1.18f:0;
        float front=key=="Workshop"?3.602f:key=="Inn"?3.41f:key=="Bath"?3.98f:key=="Belfry"?2.73f:3.63f;
        var rot=Quaternion.Euler(0,n(row,"yaw"),0);
        var inv=Quaternion.Euler(0,-n(row,"angle"),0);
        var pos=new Vector3(n(row,"x"),0,n(row,"z"));
        var center=new Vector3(n(row,"px"),0,n(row,"pz"));
        var entry=pos+rot*new Vector3(door*scale,0,-front*scale);
        var house=System.Array.Find(all,t=>(t.name.StartsWith("Village_House_Snow")||t.name.StartsWith("SnowYard"))&&Vector3.ProjectOnPlane(t.position-pos,Vector3.up).sqrMagnitude<.0004f);
        if(!house)return "건물 확인 "+pos;
        float level=house.position.y;

        var mesh=house.GetComponent<MeshFilter>().sharedMesh;
        var col=house.GetComponent<MeshCollider>();
        var mats=house.GetComponent<MeshRenderer>().sharedMaterials;
        if(!mesh||!col||!col.enabled||col.sharedMesh!=mesh||!AssetDatabase.GetAssetPath(mesh).EndsWith("/"+key+".fbx")||mesh.subMeshCount!=mats.Length)err++;
        foreach(var mat in mats)if(!mat||ShaderUtil.ShaderHasError(mat.shader))err++;
        if(key.StartsWith("House"))types.Add(key);
        if(!yard){
            RaycastHit ray;
            if(col.Raycast(new Ray(house.position+Vector3.up*25,Vector3.down),out ray,25))hit++;else sb.AppendLine("지붕 "+key+" "+pos);
            float diff=level-ground(entry);
            low=Mathf.Min(low,diff);high=Mathf.Max(high,diff);
            float outer=0;
            for(int i=-1;i<=1;i++)outer=Mathf.Max(outer,level-ground(entry+rot*Vector3.right*i*scale));
            if(outer>.4f||diff<0)sb.AppendLine("현관 "+key+" "+pos+" "+diff+" "+outer);
            worst=Mathf.Max(worst,outer);
        }
        float gap=0;
        for(int i=-3;i<=3;i++)for(int j=-3;j<=3;j++)gap=Mathf.Max(gap,level-ground(center+Quaternion.Inverse(inv)*new Vector3(width*i/6,0,depth*j/6)));
        if(gap>.6f)sb.AppendLine("모서리 "+key+" "+pos+" "+gap);
        corner=Mathf.Max(corner,gap);
    }
    return sb.ToString()+" 종류 "+types.Count+" 지붕 "+hit+" 입구 "+low+" ~ "+high+" 외곽 "+worst+" 석축 "+corner+" 오류 "+err+" dirty "+root.scene.isDirty;
