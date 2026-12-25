var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";
if(EditorUtility.IsDirty(td)||td.heightmapResolution!=513||tr.transform.position!=new Vector3(2048,-32,1536))throw new Exception("지형 재확인");
var left=court.Find("CitadelTeaGarden");var right=court.Find("CitadelWatchGarden");
if(!left||!right)throw new Exception("정자 확인");
if(left.forward.x>.99f)return "적용됨";
Undo.RegisterCompleteObjectUndo(td,"누각 마당 지반 정리");
foreach(var t in new[]{left,right}){
Undo.RecordObject(t,"정자 진입 방향");t.rotation=Quaternion.Euler(0,t==left?90:-90,0);PrefabUtility.RecordPrefabInstancePropertyModifications(t);
int offset=t==left?322:346;var grid=td.GetHeights(offset,319,13,13);
for(int i=0;i<13;i++)for(int j=0;j<13;j++){
float d=Mathf.Max(Mathf.Abs(i-6),Mathf.Abs(j-6));
float w=1-Mathf.SmoothStep(0,1,(d-3)/3);
grid[j,i]=Mathf.Lerp(grid[j,i],(t.position.y-.047f+32)/800,w);}
td.SetHeights(offset,319,grid);}
td.SyncHeightmap();tr.Flush();EditorUtility.SetDirty(td);AssetDatabase.SaveAssetIfDirty(td);
foreach(Transform t in court)if(t.name.StartsWith("Prop_Stone")||t.name.StartsWith("Deco_")){
Undo.RecordObject(t,"주변 석등과 군기 접지");t.position+=Vector3.up*(height(t.position)-.014f-t.position.y);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
Physics.SyncTransforms();return left.position;
