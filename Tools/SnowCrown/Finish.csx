if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return "busy";
string dir="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/SnowFortressCitadel/SnowCrown/";
string path=AssetDatabase.GUIDToAssetPath("8a68b3aa290871147b7fd71d8fef917a");
if(path!="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Production/RegionArt/RiverBasinSnowFortressCity.prefab")return "도시 원본 경로 확인 필요";
System.Func<string, System.Type, object> read = (name,type) => {
    var json = System.IO.File.ReadAllText("Tools/SnowCrown/Layout/"+name+".json");
    var convert=System.Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json",true);
    return convert.GetMethod("DeserializeObject",new[]{typeof(string),typeof(System.Type)}).Invoke(null,new object[]{json,type});
};
var dataShape=new{trees=new[]{new{x=0f,z=0f,scale=0f,yaw=0f}}};
var data=read("firs",dataShape.GetType());
System.Func<object,string,float> number=(o,k)=>(float)o.GetType().GetProperty(k).GetValue(o,null);
Terrain terrain=null;
foreach(var t in Terrain.activeTerrains)if(t.name=="Terrain_6_6")terrain=t;
if(!terrain)return "지형 확인 필요";
var fir=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath("77e842542dc470c4cacb99376e9140d7"));
var terraces=AssetDatabase.LoadAssetAtPath<GameObject>(dir+"Terraces.fbx");
if(!fir||!terraces)return "원본 확인 필요";
var city=PrefabUtility.LoadPrefabContents(path);
try{
    if(city.transform.Find("설산 전나무"))return "이미 반영됨";
    var trees=new GameObject("설산 전나무");
    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(trees,city.scene);
    trees.transform.SetParent(city.transform,false);
    int count=0;
    foreach(var row in (System.Array)dataShape.GetType().GetProperty("trees").GetValue(data,null)){
        var p=new Vector3(number(row,"x"),0,number(row,"z"));
        float scale=number(row,"scale");
        p.y=terrain.SampleHeight(p)+terrain.GetPosition().y-.18f*scale;
        var tr=((GameObject)PrefabUtility.InstantiatePrefab(fir,trees.transform)).transform;
        tr.position=p;tr.rotation=Quaternion.Euler(0,number(row,"yaw"),0);
        tr.localScale=Vector3.one*scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(tr);
        count++;
    }
    var stone=(GameObject)PrefabUtility.InstantiatePrefab(terraces,city.transform.Find("거리와 광장"));
    stone.transform.position=new Vector3(3247,181,3225);
    PrefabUtility.RecordPrefabInstancePropertyModifications(stone.transform);
    foreach(var r in stone.GetComponentsInChildren<MeshRenderer>()){
        var list=r.sharedMaterials;
        for(int i=0;i<list.Length;i++){
            var key=list[i].name.Replace("Village_","");
            list[i]=AssetDatabase.LoadAssetAtPath<Material>(dir+key+".mat");
            if(!list[i])return "재질 확인 "+key;
        }
        r.sharedMaterials=list;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }
    int legacy=0;
    foreach(var r in city.GetComponentsInChildren<MeshRenderer>(true)){
        if(!r.enabled)continue;
        if(r.name=="Keep_CarvedStone"){
            // 이전 첨탑의 원형 띠가 새 천장과 관통한다. 새 부벽과 볼트가 조각재를 대신한다.
            r.enabled=false;
            legacy++;
        }else if(r.name=="Castle_Well"){
            var materials=r.sharedMaterials;
            for(int i=0;i<materials.Length;i++){
                string old=materials[i].name;
                string key=old.Contains("Roof")?"Ice":old.Contains("Wood")?"Gold":old.Contains("Ground")?"Slate":"Ivory";
                materials[i]=AssetDatabase.LoadAssetAtPath<Material>(dir+key+".mat");
            }
            r.sharedMaterials=materials;
        }else continue;
        PrefabUtility.RecordPrefabInstancePropertyModifications(r);
    }
    if(count!=63||legacy!=1)return "수량 확인 "+count+" "+legacy;
    bool ok;
    PrefabUtility.SaveAsPrefabAsset(city,path,out ok);
    return "저장 "+ok+" 전나무 "+count;
}finally{PrefabUtility.UnloadPrefabContents(city);}
