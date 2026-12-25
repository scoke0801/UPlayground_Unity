// 프리뷰 전용 카메라. 실제 플레이 카메라는 별도로 검증한다.
var folder="docs/work-status/evidence/river-basin-settlements/life/";
System.IO.Directory.CreateDirectory(folder);
var go=new GameObject("마을 기록용 카메라"){hideFlags=HideFlags.HideAndDontSave};
var cam=go.AddComponent<Camera>();cam.enabled=false;cam.farClipPlane=800;cam.nearClipPlane=.08f;
var rt=RenderTexture.GetTemporary(1440,900,24);
var old=RenderTexture.active;
var pic=new Texture2D(1440,900,TextureFormat.RGB24,false);
try{
cam.targetTexture=rt;
System.Action<string,Vector3,Vector3,float> shot=(id,eye,focus,size)=>{
cam.orthographic=size>0;cam.orthographicSize=Mathf.Max(1,size);cam.fieldOfView=54;
go.transform.position=eye;go.transform.rotation=Quaternion.LookRotation(focus-eye,size>0?Vector3.forward:Vector3.up);
cam.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,1440,900),0,0);pic.Apply();
System.IO.File.WriteAllBytes(folder+prefix+"-"+id+".jpg",pic.EncodeToJPG(90));};
var c=new Vector3(2394,35,1016);
if(prefix=="people"){
foreach(Transform b in GameObject.Find("RiverBasin · 호수 마을 생활 일과").transform){
if(!b.gameObject.activeSelf)continue;
var actor=b.GetChild(3);var c0=actor.position+Vector3.up;
if(b.name.Contains("lake_ship ")||b.name.Contains("lake_seller ")||b.name.Contains("lake_cook ")||b.name.Contains("lake_porter ")||b.name.Contains("lake_net ")){
shot(b.name.Split(' ')[0],c0+actor.right*2.8f+actor.forward*.8f+Vector3.up*.6f,c0,0);}}
}
if(prefix=="clock"){
var group=GameObject.Find("RiverBasin · 호수 마을 처마등");
var controller=new SerializedObject(group.GetComponent<UPlayGround.Gameplay.World.WorldTimeFixtureGroup>());
var curve=controller.FindProperty("_intensityByHour").animationCurveValue;
var color=controller.FindProperty("_nightEmission").colorValue;
var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(a=>a.type==LightType.Directional&&a.enabled);
var spin=sun.transform.rotation;var brightness=sun.intensity;var tint=sun.color;
var lamps=group.GetComponentsInChildren<Light>();var levels=lamps.Select(l=>l.intensity).ToArray();
var glass=group.GetComponentsInChildren<Renderer>().Where(m=>m.name=="따뜻한 유리").ToArray();
var blocks=glass.Select(m=>{var b=new MaterialPropertyBlock();m.GetPropertyBlock(b);return b;}).ToArray();
var ambient=RenderSettings.ambientIntensity;var fog=RenderSettings.fogColor;
try{
foreach(int hour in new[]{6,12,19,22}){
bool night=hour==22;bool noon=hour==12;
sun.intensity=brightness*(night?.065f:noon?1:.48f);
sun.color=night?new Color(.48f,.62f,1):noon?tint:new Color(1,.58f,.32f);
sun.transform.rotation=noon?spin:Quaternion.Euler(night?40:12,hour==6?85:265,0);
RenderSettings.ambientIntensity=ambient*(night?.09f:noon?1:.48f);
cam.clearFlags=noon?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
cam.backgroundColor=night?new Color(.03f,.06f,.13f):new Color(.92f,.57f,.42f);
RenderSettings.fogColor=noon?fog:cam.backgroundColor;
for(int i=0;i<lamps.Length;i++)lamps[i].intensity=levels[i]*curve.Evaluate(hour);
var block=new MaterialPropertyBlock();block.SetColor("_EmissionColor",color*curve.Evaluate(hour));foreach(var m in glass)m.SetPropertyBlock(block);
foreach(var key in new[]{"08_01","07_04","03_02"}){
var l=group.transform.Find("LakeLight_"+key);
var p=l.position-Vector3.up*.78f;
shot(key+"-"+hour,p+l.forward*6+l.right*1.6f,p,0);}
}
}finally{
sun.intensity=brightness;sun.color=tint;sun.transform.rotation=spin;RenderSettings.ambientIntensity=ambient;RenderSettings.fogColor=fog;
for(int i=0;i<lamps.Length;i++)lamps[i].intensity=levels[i];
for(int i=0;i<glass.Length;i++)glass[i].SetPropertyBlock(blocks[i]);
}
}
if(prefix=="vessels"){
var visible=GameObject.Find("RiverBasin · 호수 마을 생활 일과").GetComponentsInChildren<Renderer>().Where(r=>!r.forceRenderingOff).ToArray();
try{
foreach(var r in visible)r.forceRenderingOff=true;
foreach(var key in new[]{"03_01","06_02","07_03","07_05","05_02","12_01"}){
var yard=GameObject.Find("LakeLife_"+key).transform;
var items=yard.Cast<Transform>().Where(z=>z.name.StartsWith("LakeCraft")).Select(z=>z.GetComponentInChildren<MeshRenderer>().bounds).ToArray();
if(items.Length<1)continue;
var b=items.Aggregate((a,q)=>{a.Encapsulate(q);return a;});
var axis=Vector3.Cross(items.Last().center-items.First().center,Vector3.up).normalized;
if(axis==Vector3.zero)axis=Vector3.forward;
if(Vector3.Dot(axis,b.center-root.Find("LakeHouse_"+key).position)<0)axis=-axis;
shot(key,b.center+axis*Mathf.Clamp(b.size.magnitude*.74f,1.25f,3f)+Vector3.up*.72f,b.center,0);}
var bar=root.Find("LakeHouse_07_01/Interior").GetComponentsInChildren<MeshRenderer>().First(r=>r.name.StartsWith("LakeCraft_Barrel")).bounds.center;
for(int j=0;j<4;j++)shot("inside"+j,bar+Quaternion.Euler(0,90*j,0)*Vector3.forward*1.32f+Vector3.up*.36f,bar,0);
}finally{foreach(var r in visible)r.forceRenderingOff=false;}
}
if(prefix.StartsWith("craft")){
shot("wharf",new Vector3(2473.7f,26.1f,1064.8f),new Vector3(2483,24.95f,1065.35f),0);
shot("mooring",new Vector3(2481.45f,25.87f,1062.85f),new Vector3(2481.65f,24.64f,1064.64f),0);
shot("boat",new Vector3(2480.47f,26.18f,1063.22f),new Vector3(2483.36f,24.63f,1065.02f),0);
foreach(string key in new[]{"03_01","03_03","06_02","07_01","07_03","07_05","11_02","12_01","05_02","04_01"}){
var t=GameObject.Find("LakeLife_"+key).transform;var house=root.Find("LakeHouse_"+key);
var bs=t.Cast<Transform>().SelectMany(v=>v.GetComponentsInChildren<MeshRenderer>()).Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
var focus=bs.center+Vector3.up*.07f;
var dir=Vector3.ProjectOnPlane(focus-house.position,Vector3.up).normalized;
var eye=focus+dir*2.45f+Vector3.up*1.05f;
foreach(float angle in new[]{0f,28f,-28f,55f,-55f,85f,-85f,130f,-130f,180f}){
var from=focus+Quaternion.Euler(0,angle,0)*dir*Mathf.Clamp(bs.size.magnitude*.82f,1.8f,3.3f)+Vector3.up*1.1f;
if(Physics.RaycastAll(from,(focus-from).normalized,(focus-from).magnitude).Any(a=>!a.collider.isTrigger&&!a.collider.transform.IsChildOf(t)))continue;
eye=from;break;}
shot(key,eye,focus,0);
}}
if(prefix=="jobs"){
foreach(Transform t in GameObject.Find("호수 마을 빨랫줄").transform)
shot(t.name,t.position+t.forward*3.6f+Vector3.up*1.54f,t.position+Vector3.up*.86f,0);
foreach(Transform t in GameObject.Find("RiverBasin · 호수 마을 작업 도구").transform)
shot(t.name.Substring(t.name.Length-5),t.position+new Vector3(.74f,.9f,-1.05f),t.position+Vector3.up*.13f,0);
}
if(prefix=="detail"){
shot("line",new Vector3(2481.45f,25.87f,1062.85f),new Vector3(2481.65f,24.64f,1064.64f),0);
shot("pier",new Vector3(2473.4f,26.15f,1064.98f),new Vector3(2481,25.3f,1065.35f),0);
foreach(var key in new[]{"08_01","08_02"}){
var b=GameObject.Find("LakeLife_"+key).transform.GetChild(0).GetComponentInChildren<MeshRenderer>().bounds;
shot(key,b.center+new Vector3(1.45f,1.18f,-1.24f),b.center+Vector3.up*.31f,0);}
}
if(prefix.StartsWith("shore")){
shot("deck",new Vector3(2473.7f,26.1f,1064.8f),new Vector3(2483,24.95f,1065.35f),0);
shot("east",new Vector3(2506,32,1063),new Vector3(2481,23,1066),0);
shot("pier",new Vector3(2488,26,1089),new Vector3(2482,24,1074),0);
shot("lake",new Vector3(2498,26,1054),new Vector3(2485,24,1060),0);
}
if(overview){
shot("top",c+Vector3.up*215,c,95);
shot("air",c+new Vector3(98,99,-135),c,0);
}
foreach(var id in ids.Split(',')){
if(id=="")continue;
var h=root.Find("LakeHouse_"+id);
var q=GameObject.Find((prefix=="garden"?"LakePlot_":"LakeLife_")+id);
var p=q==null?h.position:q.transform.GetChild(0).position;
var dir=(p-h.position);dir.y=0;
if(q!=null){dir=-q.transform.GetChild(0).forward;dir.y=0;if(Vector3.Dot(dir,p-h.position)<0)dir=-dir;}
if(dir.magnitude<1)dir=-h.forward;
var focus=p+Vector3.up*.67f;
if(q!=null){
var arr=q.transform.Cast<Transform>().SelectMany(t=>t.GetComponentsInChildren<MeshRenderer>()).ToArray();
if(arr.Length>0)focus=arr.Select(a=>a.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;}).center+Vector3.up*.23f;}
var eye=focus+dir.normalized*3.6f+Vector3.up*1.1f;
foreach(int angle in new[]{0,25,-25,53,-53,86,-86,130,-130,180}){
var from=focus+Quaternion.Euler(0,angle,0)*dir.normalized*3.8f+Vector3.up*1.08f;
if(Physics.RaycastAll(from,(focus-from).normalized,3.9f).Any(a=>!a.collider.isTrigger&&(q==null||!a.collider.transform.IsChildOf(q.transform))))continue;
eye=from;break;}
shot(id,eye,focus,0);
}
}finally{cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);UnityEngine.Object.DestroyImmediate(go);}
return scene.isDirty;
