// 격리 세션의 실제 카메라와 체력, 동작을 기록한다. LIVE와 FRAMES를 치환하고 uplay_input은 별도로 호출한다.
var job=UPlayGround.Tool.Editor.AgentMcp.UplaySession.Current;
if(!Application.isPlaying || job==null || job.phase!=UPlayGround.Tool.Editor.AgentMcp.UplaySession.Phase.Ready || string.IsNullOrEmpty(job.saveFolder))return "격리 세션 필요";
var cam=Camera.main;
var root="output/CharacterSkinRefinement/LIVE/";
System.IO.Directory.CreateDirectory(root);
var rt=RenderTexture.GetTemporary(3840,2160,24,RenderTextureFormat.ARGB32);
var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
var oldStep=Time.captureDeltaTime;
Time.captureDeltaTime=1f/30;
int k=0,last=-1;
var log=new System.Text.StringBuilder();
EditorApplication.CallbackFunction tick=null;
tick=()=>{
    if(last==Time.frameCount&&Application.isPlaying)return;
    last=Time.frameCount;
    if(!Application.isPlaying||!cam||k>=FRAMES)
    {
        EditorApplication.update-=tick;
        Time.captureDeltaTime=oldStep;
        UnityEngine.Object.DestroyImmediate(tex);
        RenderTexture.ReleaseTemporary(rt);
        System.IO.File.WriteAllText(root+"frames.txt",log.ToString());
        return;
    }
    var target=cam.targetTexture;
    var active=RenderTexture.active;
    try
    {
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
        System.IO.File.WriteAllBytes(root+k.ToString("D4")+".jpg",tex.EncodeToJPG(93));
        var player=UPlayGround.Manager.PartyManager.Instance.ActiveCharacter; log.AppendLine(k+" "+player.CurrentHealth+" "+player.ActorController.CurrentState.StateId+" "+last+" "+Time.time+" "+cam.transform.position+" "+cam.fieldOfView+" "+UPlayGround.Manager.GameTimeManager.Instance.MinuteOfDay);
        k++;
    }
    catch(System.Exception e){log.AppendLine(e.ToString());k=FRAMES;}
    finally{cam.targetTexture=target;RenderTexture.active=active;}
};
EditorApplication.update+=tick;
return root;
