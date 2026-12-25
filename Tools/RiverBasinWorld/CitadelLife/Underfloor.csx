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
if(!new[]{2316,2391,2456,2299,2353,2311,2338,2372}.Contains(Mathf.RoundToInt(origin.x)))continue;
int x0=Mathf.RoundToInt(origin.x)-2048-10,z0=Mathf.RoundToInt(origin.z)-1536-10;
var grid=td.GetHeights(x0,z0,21,21);int changes=0;float maxCut=0;
for(int j=0;j<21;j++)for(int i=0;i<21;i++){
var p=tr.transform.position+new Vector3(x0+i,grid[j,i]*800,z0+j);
if(p.y<origin.y+.228f)continue;
var local=t.InverseTransformPoint(p);
if(Mathf.Abs(local.x)>5.4f||Mathf.Abs(local.z)>3.9f)continue;
var q=t.TransformPoint(Mathf.Clamp(local.x,-3.15f,3.15f),.55f,Mathf.Clamp(local.z,-2.04f,2.04f));
if(!Physics.RaycastAll(q,Vector3.down,.45f,-1,QueryTriggerInteraction.Ignore).Any(h=>h.collider.name.StartsWith("RB_Stonegate_Walk_")&&h.transform.IsChildOf(t.parent)))continue;
float blend=1-Mathf.SmoothStep(0,1,Mathf.Max(0,Mathf.Abs(local.x)-4.35f,Mathf.Abs(local.z)-3.04f));
float cut=(p.y-origin.y-.224f)*blend;
if(cut<.012f)continue;
if(cut>1.55f)throw new Exception(t.name+" 절토량 "+cut);
grid[j,i]-=cut/800;maxCut=Mathf.Max(maxCut,cut);changes++;
}
if(changes==0)continue;
td.SetHeightsDelayLOD(x0,z0,grid);report.Add(t.name+","+origin.x+","+origin.z+","+changes+","+maxCut.ToString("F3"));}
td.SyncHeightmap();tr.Flush();Physics.SyncTransforms();
if(report.Count>1){EditorUtility.SetDirty(td);AssetDatabase.SaveAssetIfDirty(td);System.IO.File.WriteAllLines(proof+"underfloor.csv",report.ToArray());}
Undo.CollapseUndoOperations(group);return string.Join("\n",report.ToArray());
}catch{Undo.RevertAllDownToGroup(group);throw;}
