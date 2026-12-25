var root=GameObject.Find("성채 삼중 성곽").transform; if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var dir="Assets/Art/CitadelSupply/";
var craft="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/Workshop/";
var title="남동 군수 검량소";
var tr=Terrain.activeTerrains.Single(t=>t.name=="Terrain_4_3");var td=tr.terrainData;var gate=root.Find("성마을 샛문/외성 남문/Castle_Gate");var yard=root.Find(title);var gran=root.Find("성채 생활 시설 · 감옥과 외성 마당/Granary 부지");Func<Vector3,float> height=p=>tr.SampleHeight(p)+tr.transform.position.y;
var sites=gran.parent;var keys=new[]{"Jail","Barracks","Bakehouse","CourtHomes","Stable","WashCourt","MarketArcade","WorkShed"};dir="Assets/Art/CitadelDistricts/";var court=root.Find("내성 누각 앞마당");
var gardenKeys=new[]{"TeaGarden","WatchGarden"};
var proof="docs/work-status/evidence/citadel/";

const string label="실내와 툇마루 살림";
if(root.Find(label))return "기존 살림 유지";
var lines=System.IO.File.ReadAllLines("Tools/RiverBasinWorld/CitadelLife/Furnish.tsv").Skip(1).Where(v=>v.Length>0).ToArray();
var rooms=root.GetComponentsInChildren<Transform>().Where(t=>lines.Any(line=>line.StartsWith(t.name+"\t"))).ToDictionary(t=>t.name);
var parent=new GameObject(label).transform;parent.SetParent(root);Undo.RegisterCreatedObjectUndo(parent.gameObject,label);
var records=new List<string>{"건물,용도,원본,X,Y,Z,너비,높이,깊이,바닥오차"};
try{
foreach(var line in lines){
var f=line.Split('\t');var room=rooms[f[0]];var asset=AssetDatabase.LoadAssetAtPath<GameObject>(f[1]);
if(!asset)throw new Exception(f[1]);
Func<int,float> value=i=>float.Parse(f[i],System.Globalization.CultureInfo.InvariantCulture);
var obj=((GameObject)PrefabUtility.InstantiatePrefab(asset,parent)).transform;
obj.localScale*=value(6);obj.rotation=room.rotation*Quaternion.Euler(0,value(5),0);
var target=room.TransformPoint(value(2),value(3),value(4));
obj.position=target;
var rs=obj.GetComponentsInChildren<MeshRenderer>().Where(a=>!a.name.Contains("LOD1")&&!a.name.Contains("LOD2")).ToArray();
if(rs.Length==0)throw new Exception(f[7]);
var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
obj.position+=target-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
if(!obj.GetComponentInChildren<Collider>()){
var box=Undo.AddComponent<BoxCollider>(obj.gameObject);box.center=obj.InverseTransformPoint(target+Vector3.up*bounds.extents.y);
float w=Mathf.Min(bounds.size.x,bounds.size.z)*.81f;
box.size=new Vector3(w/obj.lossyScale.x,bounds.size.y/obj.lossyScale.y,w/obj.lossyScale.z);}
PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
var baseHit=Physics.RaycastAll(target+Vector3.up*.18f,Vector3.down,.36f,-1,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(parent)).OrderBy(h=>Mathf.Abs(h.point.y-target.y)).FirstOrDefault();
if(!baseHit.collider||Mathf.Abs(baseHit.point.y-target.y)>.05f)throw new Exception(f[0]+f[7]+" 접지 "+target+" "+baseHit.point);
records.Add(string.Join(",",new[]{room.name,f[7],asset.name,target.x.ToString("F3"),target.y.ToString("F3"),target.z.ToString("F3"),bounds.size.x.ToString("F3"),bounds.size.y.ToString("F3"),bounds.size.z.ToString("F3"),(baseHit.point.y-target.y).ToString("F4")}));
}
Physics.SyncTransforms();System.IO.File.WriteAllLines(proof+"living-items.csv",records.ToArray());return parent.childCount;
}catch{Undo.DestroyObjectImmediate(parent.gameObject);throw;}
