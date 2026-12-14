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
var map=data.GetHeights(0,0,513,513);
var original=(float[,])map.Clone();
var locked=new bool[513,513];
var weight=new float[513,513];
var root=PrefabUtility.LoadPrefabContents(path);
try{
    var all=root.GetComponentsInChildren<Transform>(true);
    var street=root.transform.Find("거리와 광장");
    var pad=street.Find("WB_P04_Road_건물별 석축").GetComponent<MeshFilter>();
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
    var sb=new System.Text.StringBuilder();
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

        for(int i=-10;i<=10;i++)for(int j=-10;j<=10;j++){
            int r=(int)pos.z-3072+j,c=(int)pos.x-3072+i;
            if(locked[r,c])continue;
            var sample=new Vector3(c+3072,0,r+3072);
            var local=inv*(sample-center);
            var near=Quaternion.Inverse(rot)*(sample-entry);
            float dx=Mathf.Max(0,Mathf.Abs(local.x)-width*.5f);
            float dz=Mathf.Max(0,Mathf.Abs(local.z)-depth*.5f);
            float dist=Mathf.Sqrt(dx*dx+dz*dz);
            float ledge=Mathf.Max(0,Mathf.Abs(near.x)-1.25f*scale);
            float edge=Mathf.Sqrt(ledge*ledge+near.z*near.z);
            float h=map[r,c]*800-32;
            if(dist<1.8f)h=Mathf.Max(h,level-.31f-.31f*dist);
            if(!yard&&edge<1.6f)h=Mathf.Lerp(h,level-.095f,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.76f,1.6f,edge)));
            if(Mathf.Abs(h+32-map[r,c]*800)>.001f)map[r,c]=(h+32)/800;
        }
    }
    int changes=0;
    for(int z=0;z<513;z++)for(int x=0;x<513;x++)if(original[z,x]!=map[z,x]){
        changes++;if(locked[z,x])return "도로 변경";
    }
    sb.AppendLine("모서리 보정 "+changes);
    System.Action<UnityEngine.Object> record=o=>{if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);};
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
        sb.AppendLine(t.name+" "+p+" "+change);t.position+=Vector3.up*change;record(t);adjusted++;
    }
    bool saved;
    Undo.RegisterCompleteObjectUndo(data,"설산 마을 경사면 다듬기");
    try{
        data.SetHeights(0,0,map);
        AssetDatabase.SaveAssetIfDirty(data);
        PrefabUtility.SaveAsPrefabAsset(root,path,out saved);
        if(!saved)throw new System.Exception("프리팹 저장 실패");
    }catch{
        data.SetHeights(0,0,original);
        AssetDatabase.SaveAssetIfDirty(data);throw;
    }
    return sb.ToString()+" 주변 소품 "+adjusted;
}finally{PrefabUtility.UnloadPrefabContents(root);}
