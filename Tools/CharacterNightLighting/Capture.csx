// 격리된 RiverBasin Play에서만 호출. 실행 전 BATCH, HEIGHT, SHOTS를 치환한다.
var job=UPlayGround.Tool.Editor.AgentMcp.UplaySession.Current;
if(!Application.isPlaying || job==null || job.phase!=UPlayGround.Tool.Editor.AgentMcp.UplaySession.Phase.Ready || string.IsNullOrEmpty(job.saveFolder)) return "격리 세션 필요";
var cam=Camera.main;
var clock=UPlayGround.Manager.GameTimeManager.Instance;
var sky=UnityEngine.Object.FindFirstObjectByType<UPlayGround.Gameplay.World.SceneEnvironmentRendering>();
var world=UnityEngine.Object.FindFirstObjectByType<UPlayGround.Gameplay.World.WorldLightingController>();
var weather=UnityEngine.Object.FindFirstObjectByType<UPlayGround.Gameplay.World.LivingWorld.EnvironmentController>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var key=world.GetType();
var sun=(Light)key.GetField("_sunLight",flags).GetValue(world);
var moon=(Light)key.GetField("_moonLight",flags).GetValue(world);
var spot=(Light)key.GetField("_characterFillLight",flags).GetValue(world);
var origin=new Vector3(2315.4f,36.04f,958.8f);
var inside=new Vector3(2287,36.54f,968);
var tree=new Vector3(2311.5f,36.65f,1000.6f);
var clipPath=AssetDatabase.GUIDToAssetPath("68e508f578320314fa36b7bb3e77ff2a");
AnimationClip idle=null;
foreach(var path in AssetDatabase.GetDependencies(clipPath))
{
    var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    if(c!=null){idle=c;break;}
}
if(!idle)return "대기 모션 없음 "+clipPath;
var root="output/CharacterNightLighting/BATCH/";
System.IO.Directory.CreateDirectory(root);
string log=root+"measure.txt";
System.IO.File.WriteAllText(log,cam.name+" "+cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing+" "+idle.name+" "+QualitySettings.activeColorSpace+" "+RenderSettings.ambientMode+"\n");
var shots="SHOTS".Split(' ');
var rt=RenderTexture.GetTemporary(HEIGHT*2/3,HEIGHT,24,RenderTextureFormat.ARGB32);
var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
var oldScale=Time.timeScale;
var oldClock=clock.TotalGameMinutes;
Time.timeScale=0;
var lamp=new GameObject("촬영용 점광원").AddComponent<Light>();
lamp.type=LightType.Point; lamp.range=4; lamp.enabled=false;
GameObject actor=null;
string id="";
int k=0;
Vector3 head=Vector3.zero;
var cloud=sky.GetType().GetField("_cloudLayoutOffset",flags);
var offset=cloud.GetValue(sky);
cloud.SetValue(sky,Vector2.zero);
var prevFrame=-1;
EditorApplication.CallbackFunction tick=null;
tick=()=>{
    if(Time.frameCount==prevFrame && Application.isPlaying)return;
    prevFrame=Time.frameCount;
    if(!cam||!Application.isPlaying||k>=shots.Length||System.IO.File.Exists(root+"stop"))
    {
        EditorApplication.update-=tick;
        if(actor)UnityEngine.Object.DestroyImmediate(actor);
        if(lamp)UnityEngine.Object.DestroyImmediate(lamp.gameObject);
        if(sky)cloud.SetValue(sky,offset);
        if(Application.isPlaying){clock.SetTotalGameMinutes(oldClock);Time.timeScale=oldScale;}
        UnityEngine.Object.DestroyImmediate(tex);
        RenderTexture.ReleaseTemporary(rt);
        System.IO.File.AppendAllText(log,"끝 "+k+"\n");
        return;
    }
    var pos=cam.transform.position;var rot=cam.transform.rotation;var fov=cam.fieldOfView;var near=cam.nearClipPlane;
    var target=cam.targetTexture;var active=RenderTexture.active;
    var fog=RenderSettings.fog; var density=RenderSettings.fogDensity;
    try
    {
        var shot=shots[k].Split('_');
        var scene=shot[1];var view=shot[2];
        var frame=shot.Length>3?int.Parse(shot[3]):0;
        if(id!=shot[0])
        {
            if(actor)UnityEngine.Object.DestroyImmediate(actor);
            id=shot[0];
            actor=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_"+id+".prefab"));
            actor.SetActive(true);
            var anim=actor.GetComponentInChildren<Animator>();
            foreach(var b in actor.GetComponentsInChildren<Behaviour>())
                if(b.GetType().Name.Contains("Magica")||b.GetType().Name.Contains("Animancer")) b.enabled=false;
            foreach(var r in actor.GetComponentsInChildren<Renderer>())if(!(r is SkinnedMeshRenderer)&&!r.name.Contains("Eye"))r.enabled=false;
            anim.Rebind();
            idle.SampleAnimation(anim.gameObject,.5f);
            head=actor.transform.InverseTransformPoint(anim.GetBoneTransform(HumanBodyBones.Head).position);
            anim.enabled=false;
            foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
            System.IO.File.AppendAllText(log,id+" "+head.ToString("F4")+"\n");
        }
        int hour;
        float time=int.TryParse(scene,out hour)?(hour/100)*60+hour%100:1370;
        if(scene=="time")time=750+frame*4;
        if(scene=="fine")time=frame<61?1037+frame*.1f:frame<122?1242+(frame-61)*.1f:46+(frame-122)*.1f;
        clock.SetTotalGameMinutes(time);
        weather.EvaluateAt(clock.CurrentDay,time);
        sky.GetType().GetField("_cloudShadowFrame",flags).SetValue(sky,-1);
        var p=scene=="1240"||scene=="indoor"||scene=="dark"?inside:scene=="shade"?new Vector3(2315.4f,36.2f,956.0f):scene=="tree"?tree:origin;
        float yaw=scene=="strong"?210:scene=="rotate"?frame*3:0;
        actor.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
        var center=actor.transform.TransformPoint(head+new Vector3(0,.059f,.04f));
        float d=1.04f;
        if(view=="eye"){d=.59f;center.y+=.016f;}
        if(view=="neck"){d=.78f;center.y-=.106f;}
        if(view=="upper"||shot.Length>3){d=2.48f;center.y-=.234f;}
        if(view=="full"){d=5.64f;center.y=p.y+.88f;}
        var angle=view=="left"?-45:view=="right"?45:view=="side"?90:0;
        if(scene=="zoom")
        {
            float u=Mathf.SmoothStep(0,1,frame/100f);
            d=Mathf.Lerp(4.5f,.59f,u);
            center.y+=Mathf.Lerp(-.27f,.25f,u);
            angle=(int)(45*Mathf.Cos(frame*.0314159f));
        }
        var dir=Quaternion.Euler(0,angle+(scene=="rotate"?0:yaw),0)*Vector3.forward;
        cam.transform.SetPositionAndRotation(center+dir*d,Quaternion.LookRotation(-dir));
        cam.fieldOfView=22;cam.nearClipPlane=.025f;
        cam.targetTexture=rt;
        sky.GetType().GetField("_hasSkySample",flags).SetValue(sky,false);
        sky.GetType().GetField("_skyFrame",flags).SetValue(sky,-1);
        sky.SendMessage("ApplyRegionalSky");
        world.SendMessage("Update");
        if(scene=="back"||scene=="strong"){moon.transform.rotation=Quaternion.Euler(14,0,0);moon.intensity=2.1f;world.SendMessage("ApplyPlayerLighting",SendMessageOptions.DontRequireReceiver);}
        if(scene=="dark"){sun.enabled=false;moon.enabled=false;spot.enabled=false;world.SendMessage("ApplyPlayerLighting",SendMessageOptions.DontRequireReceiver);}
        if(scene=="fog"){RenderSettings.fog=true;RenderSettings.fogDensity=.08f;}
        lamp.enabled=scene=="lamp"||scene=="fx";
        if(lamp.enabled)
        {
            float t=shot.Length>3?frame/89f:.5f;
            lamp.transform.position=p+new Vector3((t-.5f)*3,1.37f+.24f*Mathf.Sin(t*9),.68f);
            lamp.color=scene=="lamp"?new Color(1,.61f,.26f):new Color(.38f,.77f,1);
            lamp.intensity=scene=="lamp"?1.45f+.15f*Mathf.Sin(t*46):9*Mathf.Pow(Mathf.Sin(t*3*Mathf.PI),8);
        }
        cam.Render();
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
        System.IO.File.WriteAllBytes(root+shots[k]+".jpg",tex.EncodeToJPG(96));
        System.IO.File.AppendAllText(log,shots[k]+" "+time+" "+p+" "+cam.transform.position+" "+sun.enabled+" "+sun.intensity+" "+sun.color+" "+sun.transform.forward+" "+sun.shadows+" "+moon.enabled+" "+moon.intensity+" "+moon.color+" "+moon.transform.forward+" "+moon.shadows+" "+spot.enabled+" "+spot.intensity+" "+RenderSettings.ambientLight+" "+RenderSettings.ambientIntensity+" "+Shader.GetGlobalVector("_MainLightColor")+" "+Shader.GetGlobalVector("_MainLightPosition")+" "+RenderSettings.fogDensity+"\n");
        ++k;
    }
    catch(System.Exception e){System.IO.File.AppendAllText(log,e.ToString());k=shots.Length;}
    finally
    {
        cam.transform.SetPositionAndRotation(pos,rot);
        cam.targetTexture=target;cam.fieldOfView=fov;cam.nearClipPlane=near;RenderTexture.active=active;
        RenderSettings.fog=fog;RenderSettings.fogDensity=density;
        lamp.enabled=false;
        world.SendMessage("Update");
    }
};
EditorApplication.update+=tick;
return log;
