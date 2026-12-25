if(!Application.isPlaying||scene.name!="RiverBasin4km")return "격리 플레이 필요";
// 편집기 렌더 통계만 수집한다. 기존 월드의 오브젝트와 동작은 유지한다.
var rr=GameObject.Find("RiverBasin · 호수 마을 생활 일과").GetComponentsInChildren<LODGroup>();
if(rr.Length!=24)throw new Exception("주민 LOD 수 확인");
var list=new List<string>{"구간,프레임,DrawCalls,SetPass,삼각형,프레임간격ms"};
var frame=-1;int n=0;
EditorApplication.CallbackFunction sample=null;
sample=()=>{
if(Application.isPlaying&&Time.frameCount==frame)return;
frame=Time.frameCount;
bool done=!Application.isPlaying||n>=72;
try{
if(done)return;
if(n==24||n==48)foreach(var r in rr)if(r)r.ForceLOD(n==24?0:-1);
if(n%24>=6)list.Add((n<24?"적용":n<48?"원거리표시":"복원")+","+frame+","+UnityStats.drawCalls+","+UnityStats.setPassCalls+","+UnityStats.triangles+","+(Time.unscaledDeltaTime*1000).ToString("F2"));
n++;
}catch{done=true;throw;}
finally{
if(done){
EditorApplication.update-=sample;
foreach(var r in rr)if(r)r.ForceLOD(-1);
System.IO.File.WriteAllLines("docs/work-status/evidence/river-basin-settlements/life/distance.csv",list);
}}
};
EditorApplication.update+=sample;
return rr.Length;
