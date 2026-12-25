var life=GameObject.Find("RiverBasin · 호수 마을 생활 일과");
if(life==null||scene.name!="RiverBasin4km"||Application.isPlaying!=preview)return "씬과 모드 확인";
var actors=life.GetComponentsInChildren<UPlayGround.NpcActor>();
var added=new List<LODGroup>();
try{
foreach(var npc in actors){
if(npc.GetComponentInChildren<LODGroup>(true))continue;
var meshes=npc.GetComponentsInChildren<Renderer>(true).Where(m=>m is MeshRenderer||m is SkinnedMeshRenderer).ToArray();
if(meshes.Length==0)continue;
var group=preview?npc.gameObject.AddComponent<LODGroup>():Undo.AddComponent<LODGroup>(npc.gameObject);
added.Add(group);group.SetLODs(new[]{new LOD(.031f,meshes)});
group.localReferencePoint=Vector3.up*.94f;group.size=1.98f;group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=true;
}
return added.Count;
}catch{foreach(var g in added)UnityEngine.Object.DestroyImmediate(g);throw;}
