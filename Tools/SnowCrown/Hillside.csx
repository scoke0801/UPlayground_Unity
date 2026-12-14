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
if(EditorUtility.IsDirty(data))return "미저장 지형 편집 확인";
if(data.heightmapResolution!=513||data.size!=new Vector3(512,800,512))return "지형 크기 확인";
var map=data.GetHeights(0,0,513,513);
var original=(float[,])map.Clone();
var locked=new bool[513,513];
var weight=new float[513,513];
var root=PrefabUtility.LoadPrefabContents(path);
try{
    var all=root.GetComponentsInChildren<Transform>(true);
    var street=root.transform.Find("거리와 광장");
    var pad=street.Find("WB_P04_Road_건물별 석축").GetComponent<MeshFilter>();
    var trim=System.Array.Find(all,t=>t.name=="Terraces").GetComponent<MeshFilter>();
    if(pad.sharedMesh.name!="QuarterPlinths"||trim.sharedMesh.name!="QuarterBands")return "적용 단계 확인";
    // 포석과 광장을 받치는 지형 격자를 보존한다.
    foreach(Transform t in street){
        if(!t.name.StartsWith("WB_P04_Road_")||t.name.Contains("Quarter")||t.name.Contains("Footing")||t==pad.transform)continue;
        var m=t.GetComponent<MeshFilter>().sharedMesh;
        var vv=m.vertices;
        var tr=m.triangles;
        for(int i=0;i<tr.Length;i+=3){
            var a=vv[tr[i]];var b=vv[tr[i+1]];var c=vv[tr[i+2]];
            var lo=Vector3.Min(a,Vector3.Min(b,c));var hi=Vector3.Max(a,Vector3.Max(b,c));
            for(int x=Mathf.FloorToInt(lo.x);x<=Mathf.CeilToInt(hi.x);x++)
            for(int z=Mathf.FloorToInt(lo.z);z<=Mathf.CeilToInt(hi.z);z++)locked[z-3072,x-3072]=true;
        }
    }
    var doors=new[]{-.79f,.74f,0,-1.63f,1.22f,-.95f,0,.6f,-1.22f,0,0,0,0,0,0};
    var vs=pad.sharedMesh.vertices;var ts=trim.sharedMesh.vertices;
    Mesh source=null;
    foreach(var m in AssetDatabase.LoadAllAssetsAtPath(path.Replace("City.prefab","CitySurfaces.asset")))if(m.name==pad.name)source=m as Mesh;
    var normals=source.normals;
    var tops=new System.Collections.Generic.List<int>();
    for(int i=0;i<vs.Length;i+=4)if(normals[i].y>.999f&&normals[i+1].y>.999f&&normals[i+2].y>.999f&&normals[i+3].y>.999f)tops.Add(i);
    tops.Add(vs.Length);
    if(tops.Count!=81)return "석축 수 "+tops.Count;
    var used=new System.Collections.Generic.HashSet<int>();
    var assigned=new bool[ts.Length];
    var sb=new System.Text.StringBuilder();
    var levels=new System.Collections.Generic.List<float>();
    var heads=new System.Collections.Generic.List<Vector3>();
    var positions=new System.Collections.Generic.List<Vector3>();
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
            if(key.StartsWith("House")||key=="Workshop"){
                string special=slot=="Wood"?"Timber"+((int)(go.transform.position.x*3+go.transform.position.z)%4):"Royal"+slot;
                var finish=AssetDatabase.LoadAssetAtPath<Material>(dir+"Relief/"+special+".mat");
                if(finish&&slot!="Gold"&&slot!="Ice")slots[j]=finish;
            }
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
        var go=new GameObject("WB_P04_Road_Landing_"+key+"_"+extra++);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,root.scene);
        go.transform.SetParent(street,false);
        go.layer=street.gameObject.layer;
        go.transform.SetPositionAndRotation(pos,rot);
        go.transform.localScale=size;
        bind(go,key,0);
        return go;
    };

    var wood=AssetDatabase.LoadAssetAtPath<Material>(dir+"Relief/RoyalWood.mat");
    var colorsWood=new[]{new Color(.38f,.205f,.146f),new Color(.185f,.312f,.356f),new Color(.47f,.31f,.191f),new Color(.326f,.19f,.189f)};
    for(int i=0;i<colorsWood.Length;i++){
        string file=dir+"Relief/Timber"+i+".mat";
        if(AssetDatabase.LoadAssetAtPath<Material>(file))continue;
        var mat=new Material(wood);mat.name="Timber"+i;mat.SetColor("_BaseColor",colorsWood[i]);AssetDatabase.CreateAsset(mat,file);
    }
    foreach(var t in all)if(t.name.StartsWith("WB_P04_Road_Footing_")||t.name.StartsWith("WB_P04_Road_Quarter_Footing_"))UnityEngine.Object.DestroyImmediate(t.gameObject);
    float biggest=0;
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
        int idx=tops.FindIndex(i=>i<vs.Length&&Vector3.ProjectOnPlane((vs[i]+vs[i+1]+vs[i+2]+vs[i+3])*.25f-center,Vector3.up).sqrMagnitude<.0004f);
        if(idx<0||!used.Add(idx))return "석축 확인 "+center;
        var baseY=vs[tops[idx]].y;
        float y=data.GetInterpolatedHeight((pos.x-3072)/512,(pos.z-3072)/512)-32;
        float ey=data.GetInterpolatedHeight((entry.x-3072)/512,(entry.z-3072)/512)-32;
        float level=Mathf.Min(baseY,y+.12f+(yard?0:Mathf.Clamp((ey-y)*.32f,-.52f,.38f)));
        levels.Add(level);heads.Add(entry);positions.Add(pos);
        if(!key.StartsWith("House")&&!yard)sb.AppendLine(key+" "+baseY+" → "+level);
        // 집터를 평탄하게 하고 바깥쪽에서 원래 경사로 돌아간다.
        for(int x=(int)pos.x-12;x<=pos.x+12;x++)
        for(int z=(int)pos.z-12;z<=pos.z+12;z++){
            int r=z-3072,c=x-3072;
            if(locked[r,c])continue;
            var sample=new Vector3(x,0,z);
            var local=inv*(sample-center);
            float dx=Mathf.Max(0,Mathf.Abs(local.x)-width*.5f);
            float dz=Mathf.Max(0,Mathf.Abs(local.z)-depth*.5f);
            float dist=Mathf.Sqrt(dx*dx+dz*dz);
            var porch=Quaternion.Inverse(rot)*(sample-pos);
            if(!yard&&porch.z<0){
                dx=Mathf.Max(0,Mathf.Abs(porch.x-door*scale)-1.23f*scale);
                dz=Mathf.Max(0,-porch.z-front*scale);
                dist=Mathf.Min(dist,Mathf.Sqrt(dx*dx+dz*dz));
            }
            float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,4.9f,dist));
            if(blend<=weight[r,c])continue;
            weight[r,c]=blend;
            float target=level-(yard?.045f:.135f);
            map[r,c]=Mathf.Lerp(original[r,c],(target+32)/800,blend);
            biggest=Mathf.Max(biggest,Mathf.Abs(map[r,c]-original[r,c])*800);
        }

        var house=System.Array.Find(all,t=>t!=null&&(t.name.StartsWith("Village_House_Snow")||t.name.StartsWith("SnowYard"))&&Vector3.ProjectOnPlane(t.position-pos,Vector3.up).sqrMagnitude<.0004f);
        if(!house||Mathf.Abs(house.position.y-baseY)>.02f)return "기존 집터 확인 "+pos;
        float shift=level-baseY;
        house.position+=Vector3.up*shift;record(house);
        if(key.StartsWith("House")||key=="Workshop"){
            house.name="Village_House_Snow"+key;record(house.gameObject);
            bind(house.gameObject,key,(idx+levels.Count)%3);
        }
        for(int j=tops[idx];j<tops[idx+1];j++){
            if(vs[j].y<baseY-.15f)vs[j].y=level-.64f;
            else vs[j].y=level;
        }
        int count=0;
        for(int j=0;j<ts.Length;j++){
            if(assigned[j])continue;
            var local=inv*(ts[j]+trim.transform.position-center);
            if(Mathf.Abs(local.x)>width*.5f+.16f||Mathf.Abs(local.z)>depth*.5f+.16f)continue;
            ts[j].y+=shift;assigned[j]=true;count++;
        }
        if(count<300)return "장식 검사 "+pos;
        if(yard){
            foreach(Transform t in street)if((t.name.Contains("_Quarter_Fence_")||t.name.Contains("_Quarter_Rack_"))&&Vector3.ProjectOnPlane(t.position-pos,Vector3.up).sqrMagnitude<12)t.position+=Vector3.up*shift;
            continue;
        }
        System.Action<float,float,float,float> ledge=(x,z,w,d)=>{
            var mid=pos+rot*new Vector3(x*scale,0,z*scale);
            mid.y=level-.265f;
            add("Footing",mid,rot,new Vector3(w*scale,.52f,d*scale));
        };
        if(key!="Belfry"){
            float back=key=="Bath"?3.09f:key=="Workshop"||key=="Inn"?2.56f:2.22f;
            ledge(door,-(front+back)*.5f,key=="HouseD"?2.06f:2.86f,front-back+.025f);
        }
        if(key=="HouseD")ledge(1.16f,-2.68f,3.31f,1.02f);
    }
    int changes=0;
    for(int z=0;z<513;z++)for(int x=0;x<513;x++)if(Mathf.Abs(map[z,x]-original[z,x])>.00001f){
        changes++;if(locked[z,x])return "도로 변경";
    }
    float high=0,low=0;
    for(int i=0;i<heads.Count;i++){
        var p=heads[i];var row=plots.GetValue(i);
        if(((string)field(row,"kind")).StartsWith("Yard"))continue;
        float h=levels[i]+32-map[Mathf.RoundToInt(p.z)-3072,Mathf.RoundToInt(p.x)-3072]*800;
        if(h>.28f||h<-.04f)sb.AppendLine(field(row,"kind")+" "+p+" "+h);
        high=Mathf.Max(high,h);low=Mathf.Min(low,h);
    }
    sb.AppendLine("기존 지형 변경 지점 "+changes+" 최대 "+biggest+" 입구 "+low+" ~ "+high);

    if(changes==0||biggest>4.3f||high>.28f||low<-.1f||levels.Count!=56)return sb.ToString()+" 중단";
    int adjusted=0;
    foreach(var t in all){
        if(!t||!t.parent||!(t.parent.name=="설산 전나무"||t.parent.name=="생활 소품과 사면"))continue;
        var p=t.position;
        float x=p.x-3072,z=p.z-3072;
        if(x<1||z<1||x>511||z>511)continue;
        int u=(int)x,v=(int)z;
        System.Func<int,int,float> delta=(i,j)=>(map[j,i]-original[j,i])*800;
        float change=Mathf.Lerp(Mathf.Lerp(delta(u,v),delta(u+1,v),x-u),Mathf.Lerp(delta(u,v+1),delta(u+1,v+1),x-u),z-v);
        if(Mathf.Abs(change)<.035f)continue;
        t.position+=Vector3.up*change;record(t);adjusted++;
    }
    System.Action<MeshFilter,Vector3[],string> save=(filter,vertices,name)=>{
        var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);
        mesh.name=name;mesh.vertices=vertices;mesh.RecalculateBounds();
        if(filter==pad){
            var corrected=pad.sharedMesh.normals;
            for(int i=0;i<vs.Length;i++)if(normals[i].y>.999f)corrected[i]=Vector3.up;
            mesh.normals=corrected;
        }
        if(mesh.uv.Length==mesh.vertexCount)mesh.RecalculateTangents();
        string file=dir+name+".asset";
        var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
        if(oldMesh){EditorUtility.CopySerialized(mesh,oldMesh);mesh=oldMesh;}
        else AssetDatabase.CreateAsset(mesh,file);
        filter.sharedMesh=mesh;record(filter);
        var mc=filter.GetComponent<MeshCollider>();if(mc){mc.sharedMesh=mesh;record(mc);}
    };
    save(pad,vs,"HillsidePlinths");
    save(trim,ts,"HillsideBands");
    bool saved;
    Undo.RegisterCompleteObjectUndo(data,"설산 마을 집터 높이 조정");
    try{
        data.SetHeights(0,0,map);
        AssetDatabase.SaveAssetIfDirty(data);
        PrefabUtility.SaveAsPrefabAsset(root,path,out saved);
        if(!saved)throw new System.Exception("프리팹 저장 실패");
    }catch{
        data.SetHeights(0,0,original);
        AssetDatabase.SaveAssetIfDirty(data);throw;
    }
    return sb.ToString()+" 집터 "+used.Count+" 부속 "+extra+" 주변 소품 "+adjusted;
}finally{PrefabUtility.UnloadPrefabContents(root);}
