if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var t0=GameObject.Find("CitadelMarketArcade").transform;
var ramp=t0.parent.Find("석축과 진입 경사로").GetComponent<Collider>();
var filters=new[]{t0.root.Find("마을 순환 골목과 누각 앞마당").GetComponent<MeshFilter>(),GameObject.Find("MarketArcade 마당").GetComponent<MeshFilter>()};
if(!AssetDatabase.GetAssetPath(filters[0].sharedMesh).EndsWith("/RegionArt/RiverBasinCitadelStreetFinish.asset")||AssetDatabase.GetAssetPath(filters[1].sharedMesh)!="Assets/Art/CitadelDistricts/MarketArcadeLane.asset")throw new Exception("장터 길 원본 확인");
if(filters.Any(f=>EditorUtility.IsDirty(f.sharedMesh)))throw new Exception("미저장 길 메시 확인");
Undo.IncrementCurrentGroup();int g=Undo.GetCurrentGroup();
try{
var changed=new List<string>();
foreach(var filter in filters){
var src=filter.sharedMesh;var mesh=src;var vs=mesh.vertices;int count=0;
for(int k=0;k<vs.Length;k++){
var p=filter.transform.TransformPoint(vs[k]);var local=t0.InverseTransformPoint(p);
if(Mathf.Abs(local.x)>1.95f||local.z<2.65f||local.z>10.27f)continue;
var q=t0.TransformPoint(Mathf.Clamp(local.x,-1.58f,1.58f),3,Mathf.Clamp(local.z,2.9f,10.04f));
RaycastHit hit;if(!ramp.Raycast(new Ray(q,Vector3.down),out hit,5))continue;
float limit=hit.point.y-.033f;if(p.y<limit)continue;
p.y=limit;vs[k]=filter.transform.InverseTransformPoint(p);count++;}
if(count==0)continue;Undo.RegisterCompleteObjectUndo(mesh,"포석 아래 흙길 정리");mesh.vertices=vs;mesh.RecalculateBounds();mesh.RecalculateNormals();
changed.Add(src.name+" "+count);EditorUtility.SetDirty(mesh);}
foreach(var f in filters)AssetDatabase.SaveAssetIfDirty(f.sharedMesh);
Undo.CollapseUndoOperations(g);return string.Join("/",changed.ToArray());
}catch{Undo.RevertAllDownToGroup(g);throw;}
