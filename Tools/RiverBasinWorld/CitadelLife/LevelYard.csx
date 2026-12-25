var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
if(td.heightmapResolution!=513||td.size!=new Vector3(512,800,512)||tr.transform.position!=new Vector3(2048,-32,1536)||EditorUtility.IsDirty(td)||yard.position!=new Vector3(2456,59.52f,1721))throw new Exception("지형 저장 상태 및 기준 좌표 확인");
var grid=td.GetHeights(401,178,15,15);
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
Undo.RegisterCompleteObjectUndo(td,"검량소 바닥 다짐");
for(int z=0;z<15;z++)for(int x=0;x<15;x++){
float dx=Mathf.Max(0,Mathf.Abs(x-7)-3),dz=Mathf.Max(0,Mathf.Abs(z-7)-3);
float w=1-Mathf.SmoothStep(0,1,new Vector2(dx,dz).magnitude/3.5f);
grid[z,x]=Mathf.Lerp(grid[z,x],(yard.position.y-.135f+32)/800,w);}
td.SetHeights(401,178,grid);td.SyncHeightmap();tr.Flush();Physics.SyncTransforms();
var log=new List<string>();
foreach(Transform t in yard){
if(!t.name.StartsWith("LakeCraft_")&&!t.name.StartsWith("TGV_")&&!t.name.StartsWith("PF_"))continue;
var bottom=t.GetComponentsInChildren<MeshRenderer>().Min(r=>r.bounds.min.y);
Undo.RecordObject(t,"짐 접지");t.position+=Vector3.up*(height(t.position)-bottom-.012f);
PrefabUtility.RecordPrefabInstancePropertyModifications(t);log.Add(t.name+" "+t.position);}
Physics.SyncTransforms();EditorUtility.SetDirty(td);AssetDatabase.SaveAssetIfDirty(td);
Undo.CollapseUndoOperations(g);return log.ToArray();
}catch{Undo.RevertAllDownToGroup(g);throw;}
