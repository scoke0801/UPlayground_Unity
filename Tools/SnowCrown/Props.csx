if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";

Terrain terrain=null;foreach(var tile in Terrain.activeTerrains)if(tile.name=="Terrain_6_6")terrain=tile;
System.Func<Vector3,float> ground=p=>terrain.SampleHeight(p)-32;
var city=PrefabUtility.LoadPrefabContents(path);
try{
string s="";
foreach(var t in city.GetComponentsInChildren<Transform>(true)){
    bool rail=t.name=="PF_Farm_Railways_400_01"&&Mathf.Abs(t.position.x-3255)<.2f&&Mathf.Abs(t.position.z-3308)<.2f;
    if(!rail&&t.name!="Prop_Barrel_Crates")continue;
    var f=t.GetComponentInChildren<MeshFilter>();
    var mesh=f.sharedMesh;
    var pivot=t.position;
    var before=t.rotation;
    Vector3 center=f.transform.TransformPoint(mesh.bounds.center);
    float score=999;
    Vector3 dest=pivot;
    Quaternion aim=before;
    for(int i=-3;i<=3;i++)for(int j=-3;j<=3;j++){
        
        var point=rail?center:center+new Vector3(i*.6f,0,j*.6f);
        point.y=ground(point);
        float dx=(ground(point+Vector3.right)-ground(point-Vector3.right))*.5f;
        float dz=(ground(point+Vector3.forward)-ground(point-Vector3.forward))*.5f;
        var normal=new Vector3(-dx,1,-dz).normalized;
        var tilt=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(Vector3.up,normal),rail?36:14);
        var rot=tilt*Quaternion.Euler(0,before.eulerAngles.y,0);
        if(rail)rot=rot*Quaternion.Euler(i*2.5f,0,j*2.5f);
        var start=point-rot*Vector3.Scale(new Vector3(mesh.bounds.center.x,mesh.bounds.min.y,mesh.bounds.center.z),f.transform.lossyScale);
        t.SetPositionAndRotation(start,rot);
        float high=-999,low=999;
        foreach(var v in mesh.vertices)if(v.y<mesh.bounds.min.y+.03f){
            var p=f.transform.TransformPoint(v);var h=p.y-ground(p);low=Mathf.Min(low,h);high=Mathf.Max(high,h);
        }
        float cost=high-low+(i*i+j*j)*(rail?.001f:.029f);
        if(cost>=score)continue;
        if(!rail){
            bool blocked=false;
            foreach(var other in Physics.OverlapBox(point+Vector3.up*.65f,new Vector3(2.03f,.64f,1.21f),rot)){
                if(other is TerrainCollider||other.name==t.name)continue;
                if(other.name.StartsWith("WB_")&&other.name.Contains("석축"))continue;
                blocked=true;
            }
            if(blocked)continue;
        }
        score=cost;aim=rot;dest=start-Vector3.up*(high+(rail?-.04f:.025f));
    }
    t.SetPositionAndRotation(dest,aim);
    if(rail){
        var cart=t.parent.Find("PF_Farm_MineCart_01");
        if(!cart)return "광차 확인";
        var delta=aim*Quaternion.Inverse(before);
        cart.SetPositionAndRotation(dest+delta*(cart.position-pivot),delta*cart.rotation);
        PrefabUtility.RecordPrefabInstancePropertyModifications(cart);
    }
    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    s+=score+" ";
    float hi=-999,lo=999;
    foreach(var v in mesh.vertices)if(v.y<mesh.bounds.min.y+.03f){
        var p=f.transform.TransformPoint(v);var h=p.y-ground(p);lo=Mathf.Min(lo,h);hi=Mathf.Max(hi,h);
    }
    s+=t.name+" "+t.position+" "+lo+" "+hi+" "+mesh.bounds+"\n";
}
bool ok;PrefabUtility.SaveAsPrefabAsset(city,path,out ok);return ok+" "+s;
}finally{PrefabUtility.UnloadPrefabContents(city);}
