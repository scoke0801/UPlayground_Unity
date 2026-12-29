// 수정 전 금희와 설화의 FBX 몸체만 새 에셋으로 복제한다.
if(Application.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return "busy";
var log="";
foreach(var id in new[]{"Geumhwi","Seolhwa"}){
var root="Assets/08.Models/Characters/Runtime/Player/"+id+"/";
var path=root+id+"_BodyFit.asset";
var p=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_"+id+".prefab");
var r=System.Array.Find(p.GetComponentsInChildren<SkinnedMeshRenderer>(true),x=>x.name==(id=="Geumhwi"?"GH_Astera":"AsterBody"));
string guid;long fileId;
if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(r.sharedMesh,out guid,out fileId)||guid!=(id=="Geumhwi"?"16ee8022aeb4050418c3320ae1c9a940":"7d16a3c092d74fa3af61b96abbe2dab9"))return "원본 확인 "+id;
if(System.IO.File.Exists(path)||System.IO.File.Exists(path+".meta"))return "기존 파일 확인 "+path;
var m=UnityEngine.Object.Instantiate(r.sharedMesh);m.name=id+"_BodyFit";
AssetDatabase.CreateAsset(m,path);AssetDatabase.SaveAssetIfDirty(m);
log+=path+" "+AssetDatabase.AssetPathToGUID(path)+" "+m.vertexCount+" "+m.blendShapeCount+" "+fileId+"\n";
}
return log;
