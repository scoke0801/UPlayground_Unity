var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";

if(td.heightmapResolution!=513||td.size!=new Vector3(512,800,512)||tr.transform.position!=new Vector3(2048,-32,1536)||EditorUtility.IsDirty(td))throw new Exception("지형 확인");
var plots=root.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("RB_Stonegate_Structure_")).ToArray();
var report=new List<string>{"건물,X,Z,수정표본,최대절삭m"};
Undo.IncrementCurrentGroup();var group=Undo.GetCurrentGroup();
try{
Undo.RegisterCompleteObjectUndo(td,"마루 아래 지표 정리");
foreach(var t in plots){
var origin=t.position;
if(!new[]{2316,2391,2456,2299}.Contains(Mathf.RoundToInt(origin.x)))continue;
int x0=Mathf.RoundToInt(origin.x)-2048-10,z0=Mathf.RoundToInt(origin.z)-1536-10;
var grid=td.GetHeights(x0,z0,21,21);int changes=0;float maxCut=0;
// 관통 표본을 보간하는 지점만 낮춰 건물 밖 능선과 도로는 유지한다.
var targets=new HashSet<int>();
for(int j=-9;j<=9;j++)for(int i=-13;i<=13;i++){
var p=t.TransformPoint(i*.25f,0,j*.25f);
if(height(p)<origin.y+.292f)continue;
if(!Physics.RaycastAll(p+Vector3.up*.6f,Vector3.down,.4f,-1,QueryTriggerInteraction.Ignore).Any(h=>h.collider.name.StartsWith("RB_Stonegate_Walk_")&&h.transform.IsChildOf(t.parent)))continue;
int x=Mathf.FloorToInt(p.x-2048)-x0,z=Mathf.FloorToInt(p.z-1536)-z0;
for(int a=0;a<=1;a++)for(int b=0;b<=1;b++)targets.Add((z+a)*21+x+b);}
foreach(int v in targets){
int i=v%21,j=v/21;float cut=grid[j,i]*800-32-origin.y-.224f;
if(cut<=.012f)continue;
if(cut>2.6f)throw new Exception(t.name+" 가장자리 높이 확인 "+cut);
grid[j,i]-=cut/800;maxCut=Mathf.Max(maxCut,cut);changes++;}
if(changes==0)continue;
td.SetHeightsDelayLOD(x0,z0,grid);report.Add(t.name+","+origin.x+","+origin.z+","+changes+","+maxCut.ToString("F3"));}
td.SyncHeightmap();tr.Flush();Physics.SyncTransforms();
if(report.Count>1){EditorUtility.SetDirty(td);AssetDatabase.SaveAssetIfDirty(td);System.IO.File.WriteAllLines(proof+"underfloor-edge.csv",report.ToArray());}
Undo.CollapseUndoOperations(group);return string.Join("\n",report.ToArray());
}catch{Undo.RevertAllDownToGroup(group);throw;}
