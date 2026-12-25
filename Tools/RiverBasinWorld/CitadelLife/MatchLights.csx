var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var house=yard.Find("CitadelWeighHouse");
var lamps=yard.Find("검량소 야간 조명");
if(lamps)Undo.SetTransformParent(lamps,house,"검량소 가림 연동");
var source=house.Find("검량소 야간 조명");
var post=gran.parent.Find("GuardPost 부지/CitadelGuardPost");
if(!post.Find("초소 처마등")){
var guard=UnityEngine.Object.Instantiate(source,post,false);guard.name="초소 처마등";
Undo.RegisterCreatedObjectUndo(guard.gameObject,"초소 등잔 연결");
guard.localPosition=Vector3.zero;guard.localRotation=Quaternion.identity;
int n=0;foreach(Transform t in guard){t.localPosition=new Vector3(n++==0?2.64f:-1.2f,2.27f,1.65f);t.localRotation=Quaternion.identity;}}
return new[]{house.GetComponentsInChildren<Renderer>().Length,post.GetComponentsInChildren<Renderer>().Length};
