if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

System.Func<string, System.Type, object> read = (name,type) => {
    var json = System.IO.File.ReadAllText("Tools/SnowCrown/Layout/"+name+".json");
    var convert=System.Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json",true);
    return convert.GetMethod("DeserializeObject",new[]{typeof(string),typeof(System.Type)}).Invoke(null,new object[]{json,type});
};
var spec=new{id="",kind="",x=0f,z=0f,yaw=0f,scale=0f,width=0f,depth=0f};
var original=new{id="",kind="",x=0f,z=0f,old=new{x=0f,y=0f,z=0f},pad=new{width=0f,depth=0f,yaw=0f}};
var source=read("layout",new{buildings=new[]{original}}.GetType());
var plan=read("quarters",new{buildings=new[]{spec}}.GetType());
var steps=read("step",new{supports=new[]{spec},links=new[]{spec}}.GetType());
System.Func<object,string,object> field=(o,k)=>o.GetType().GetProperty(k).GetValue(o,null);
System.Func<object,string,float> n=(o,k)=>(float)field(o,k);
Terrain terrain=null;
foreach(var t in Terrain.activeTerrains)if(t.name=="Terrain_6_6")terrain=t;
if(!terrain)return "지형 없음";
System.Func<Vector3,float> ground=p=>terrain.SampleHeight(p)+terrain.GetPosition().y;
var doors=new[]{-.79f,.74f,0,-1.63f,1.22f,-.95f,0,.6f,-1.22f,0};
var yards=new[]{"YardCart","YardWash","YardTimber","YardWash","YardCart","YardTimber","YardCart"};
int yard=0,houses=0;
var root=PrefabUtility.LoadPrefabContents(path);
try{
    var all=root.GetComponentsInChildren<Transform>(true);
    var street=root.transform.Find("거리와 광장");
    var pad=street.Find("WB_P04_Road_건물별 석축").GetComponent<MeshFilter>();
    Mesh stone=null;
    foreach(var o in AssetDatabase.LoadAllAssetsAtPath(path.Replace("City.prefab","CitySurfaces.asset")))if(o is Mesh&&o.name==pad.name)stone=(Mesh)o;
    if(!stone)return "석축 원본 "+pad.sharedMesh.name;
    var trim=System.Array.Find(all,t=>t.name=="Terraces").GetComponent<MeshFilter>();
    var band=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Terraces.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
    var vs=stone.vertices;
    var normals=stone.normals;
    var ts=band.vertices;
    var shading=band.normals;
    var tops=new System.Collections.Generic.List<int>();
    for(int i=0;i<vs.Length;i+=4)if(normals[i].y>.999f&&normals[i+1].y>.999f&&normals[i+2].y>.999f&&normals[i+3].y>.999f)tops.Add(i);
    tops.Add(vs.Length);
    if(tops.Count!=81)return "석축 수 "+tops.Count;
    var used=new System.Collections.Generic.HashSet<int>();
    var assigned=new bool[ts.Length];
    var sb=new System.Text.StringBuilder();
    System.Action<UnityEngine.Object> record=o=>{if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);};
    var colors=new[]{"Roof","RoofPine","RoofClay"};
    var tints=new[]{Color.white,new Color(.14f,.35f,.34f),new Color(.46f,.22f,.16f)};
    for(int i=1;i<3;i++){
        string dest=dir+colors[i]+".mat";
        if(AssetDatabase.LoadAssetAtPath<Material>(dest))continue;
        var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(dir+"Roof.mat"));
        mat.name=colors[i];
        mat.SetColor("_BaseColor",tints[i]);
        AssetDatabase.CreateAsset(mat,dest);
    }
    System.Action<GameObject,string,int> bind=(go,key,color)=>{
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(dir+key+".fbx").GetComponentInChildren<MeshFilter>();
        var f=go.GetComponent<MeshFilter>();if(!f)f=go.AddComponent<MeshFilter>();
        var r=go.GetComponent<MeshRenderer>();if(!r)r=go.AddComponent<MeshRenderer>();
        var slots=src.GetComponent<MeshRenderer>().sharedMaterials;
        for(int j=0;j<slots.Length;j++){
            string slot=slots[j].name.Replace("Village_","");
            slots[j]=AssetDatabase.LoadAssetAtPath<Material>(dir+(slot=="Roof"?colors[color]:slot)+".mat");
            if(!slots[j])throw new System.Exception("재질 없음 "+slot);
        }
        r.sharedMaterials=slots;
        f.sharedMesh=src.sharedMesh;
        record(f);record(r);
        if(key=="Footing")go.AddComponent<BoxCollider>().size=Vector3.one;
        else{
            var mc=go.GetComponent<MeshCollider>();if(!mc)mc=go.AddComponent<MeshCollider>();
            mc.sharedMesh=f.sharedMesh;record(mc);
        }
    };
    int extra=0;
    System.Func<string,Vector3,Quaternion,Vector3,GameObject> add=(key,pos,rot,size)=>{
        var go=new GameObject("WB_P04_Road_Quarter_"+key+"_"+extra++);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,root.scene);
        go.transform.SetParent(street,false);
        go.layer=street.gameObject.layer;
        go.transform.SetPositionAndRotation(pos,rot);
        go.transform.localScale=size;
        bind(go,key,0);
        return go;
    };
    int index=0;
    foreach(var group in new[]{"supports","links"})foreach(var row in (System.Array)field(steps,group)){
        var old=street.Find("WB_P04_Road_Footing_"+group+"_"+index++);
        if(!old)return "받침 확인 "+index;
        if(((string)field(row,"kind")).StartsWith("House"))UnityEngine.Object.DestroyImmediate(old.gameObject);
    }
    foreach(var row in (System.Array)field(plan,"buildings")){
        object prev=null;
        foreach(var b in (System.Array)field(source,"buildings"))if((string)field(b,"id")==(string)field(row,"id"))prev=b;
        if(prev==null)return "기존 주택 없음";
        var house=System.Array.Find(all,t=>t!=null&&t.name=="Village_House_Snow"+field(prev,"kind")&&Mathf.Abs(t.position.x-n(prev,"x"))<.02f&&Mathf.Abs(t.position.z-n(prev,"z"))<.02f);
        if(!house)return "기존 위치 불일치 "+field(row,"id");
        var o=field(prev,"old");
        var p=field(prev,"pad");
        var center=new Vector3(n(o,"x"),n(o,"y"),n(o,"z"));
        var inv=Quaternion.Euler(0,-n(p,"yaw"),0);
        float w=n(p,"width"),d=n(p,"depth");
        int idx=tops.FindIndex(i=>i<vs.Length&&((vs[i]+vs[i+1]+vs[i+2]+vs[i+3])*.25f-center).sqrMagnitude<.0004f);
        if(idx<0||!used.Add(idx))return "석축 원본 확인 "+center;
        string key=(string)field(row,"kind");
        bool open=key=="Yard";
        if(open)key=yards[yard++];else houses++;
        float scale=n(row,"scale"),width=n(row,"width")+.31f,depth=n(row,"depth")+.26f;
        float door=open?0:doors[key[5]-'A'];
        var rot=Quaternion.Euler(0,n(row,"yaw"),0);
        var pos=new Vector3(n(row,"x"),0,n(row,"z"));
        float low=999,high=-999;
        for(int a=-3;a<=3;a++)for(int b=-2;b<=2;b++){
            float h=ground(pos+rot*new Vector3(width*a/6,0,depth*b/4));
            low=Mathf.Min(low,h);
            high=Mathf.Max(high,h);
        }
        pos.y=Mathf.Max(high-.24f,ground(pos)+.04f);
        if(!open)for(int a=-1;a<=1;a++)pos.y=Mathf.Max(pos.y,ground(pos+rot*new Vector3(door+a,0,-3.6f)*scale)-.04f);
        low=Mathf.Min(low-.32f,pos.y-.41f);
        System.Func<Vector3,Vector3> move=v=>{
            var local=inv*(v-center);
            local.x*=width/w;local.z*=depth/d;
            if(local.y<-.22f)local.y=low-pos.y;
            return pos+rot*local;
        };
        for(int j=tops[idx];j<tops[idx+1];j++)vs[j]=move(vs[j]);
        int found=0;
        for(int j=0;j<ts.Length;j++){
            if(assigned[j])continue;
            var v=ts[j]+trim.transform.position;
            var local=inv*(v-center);
            if(Mathf.Abs(local.x)>w*.5f+.10f||Mathf.Abs(local.z)>d*.5f+.10f)continue;
            assigned[j]=true;
            found++;
            // 상단 장식의 굵기와 각 모서리 기둥의 단면을 유지한다.
            local.x+=Mathf.Sign(local.x)*(width-w)*.5f;
            local.z+=Mathf.Sign(local.z)*(depth-d)*.5f;
            shading[j]=rot*(inv*shading[j]);
            ts[j]=pos+rot*local-trim.transform.position;
        }
        if(found<300)return "마감 누락 "+found;
        house.name=open?"Snow"+key:"Village_House_Snow"+key;
        house.SetPositionAndRotation(pos,rot);
        house.localScale=Vector3.one*scale;
        record(house.gameObject);record(house);
        bind(house.gameObject,key,(idx+houses*2)%3);
        if(open){
            add("Fence",pos+rot*new Vector3(yard%2==0?1:-1,0,1.79f),rot,Vector3.one);
            if(yard%2==1)add("Rack",pos+rot*new Vector3(.73f,0,-1.58f),rot,Vector3.one*.81f);
            continue;
        }
        float front=3.63f*scale;
        float drop=0;
        for(int i=0;i<=4;i++){
            float len=i==0?front-depth*.5f+.06f:.30f;
            float edge=front+Mathf.Max(0,i)*.30f;
            float span=(i==0?2.82f:2.06f)*scale;
            var mid=pos+rot*new Vector3(door*scale,0,-edge+len*.5f);
            float bottom=999;
            foreach(float u in new[]{-.5f,0,.5f})foreach(float v in new[]{-.5f,.5f})bottom=Mathf.Min(bottom,ground(mid+rot*new Vector3(span*u,0,len*v)));
            float level=pos.y-i*.185f;
            if(i>0&&level<ground(mid)-.10f)break;
            float height=level-bottom+.19f;
            if(height<.06f)break;
            mid.y=level-height*.5f;
            add("Footing",mid,rot,new Vector3(span,height,len));
            drop=level-ground(mid+rot*Vector3.back*len*.5f);
            if(drop<.22f)break;
        }
        if(drop>.26f)sb.AppendLine(key+" "+pos+" 차이 "+drop+" 높이 "+(pos.y-low));
    }
    if(houses!=43||yard!=7)return "수량 불일치";
    System.Action<MeshFilter,Mesh,Vector3[],string> save=(filter,src,vertices,name)=>{
        var mesh=UnityEngine.Object.Instantiate(src);
        mesh.name=name;
        mesh.vertices=vertices;
        if(src==band)mesh.normals=shading;else mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if(mesh.uv.Length==mesh.vertexCount)mesh.RecalculateTangents();
        string file=dir+name+".asset";
        var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(oldMesh){EditorUtility.CopySerialized(mesh,oldMesh);mesh=oldMesh;}
        else AssetDatabase.CreateAsset(mesh,file);
        filter.sharedMesh=mesh;record(filter);
        var mc=filter.GetComponent<MeshCollider>();
        if(mc){mc.sharedMesh=mesh;record(mc);}
    };
    save(pad,stone,vs,"QuarterPlinths");
    save(trim,band,ts,"QuarterBands");
    bool saved;
    PrefabUtility.SaveAsPrefabAsset(root,path,out saved);
    return saved+" 주택 "+houses+" 마당 "+yard+" 부속 "+extra+" "+sb;
}finally{PrefabUtility.UnloadPrefabContents(root);}
