// 원본 모캡의 골반·발과 양팔의 관성은 유지하고 낮은 대상의 높이에 따라 시선을 조정한다.
if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("편집 모드 확인");
var source=AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath("2df17a3981d2b4b4eb9c47d7568e8f28")).OfType<AnimationClip>().Single(c=>c.name=="Dialogue_10");
var output=new List<string>();
foreach(var pair in new[]{new {name="LW_ReadSurface",strength=.55f},new {name="LW_CheckLowTable",strength=1f}}){
var path="Assets/07.Animations/LivingWorld/NPC/"+pair.name+".anim";
if(System.IO.File.Exists(path))throw new Exception(path+" 기존 파일 유지");
var clip=UnityEngine.Object.Instantiate(source);clip.name=pair.name;clip.hideFlags=HideFlags.None;
foreach(var binding in AnimationUtility.GetCurveBindings(source)){
var prop=binding.propertyName;
float depth=prop=="Spine Front-Back" ? .035f:prop=="Chest Front-Back" ? .05f:prop=="Neck Nod Down-Up" ? .32f:prop=="Head Nod Down-Up" ? .44f:0;
if(depth==0)continue;
float lag=prop.StartsWith("Head")?0:prop.StartsWith("Neck") ? .06f:prop.StartsWith("Chest") ? .14f:.24f;
var original=AnimationUtility.GetEditorCurve(source,binding);
var curve=new AnimationCurve();
for(int i=0;i<=150;i++){
float time=i/30f;
float entering=Mathf.SmoothStep(0,1,(time-lag)/.91f);
float leaving=Mathf.SmoothStep(0,1,(source.length-time-.25f+lag)/.88f);
curve.AddKey(time,original.Evaluate(time)-depth*pair.strength*entering*leaving);
}
for(int i=1;i<curve.length-1;i++)curve.SmoothTangents(i,0);
AnimationUtility.SetEditorCurve(clip,binding,curve);
}
if(!clip.humanMotion||Math.Abs(clip.length-source.length)>.001f)throw new Exception("원본 길이 또는 휴머노이드 확인");
AssetDatabase.CreateAsset(clip,path);output.Add(path+" "+AssetDatabase.AssetPathToGUID(path));}
return output;
