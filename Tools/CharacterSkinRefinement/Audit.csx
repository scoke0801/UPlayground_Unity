var b=new System.Text.StringBuilder();
var scene="Assets/01.Scenes/Tests/Equipment/ActorLineup.unity";
var deps=new HashSet<string>(AssetDatabase.GetDependencies(scene));
foreach(var id in "Bom Mukhwa Cheongun Danhong Seolhwa Eunseol Geumhwi Woryeong".Split(' ')){
 var path="Assets/03.Prefabs/Actor/Player/Models/PlayerModel_"+id+".prefab";
 var g=AssetDatabase.LoadAssetAtPath<GameObject>(path);
 b.AppendLine(id+" "+deps.Contains(path));
 foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
 foreach(var m in r.sharedMaterials){
 if(!m||m.shader.name!="UPlayground/Character/Player Skin")continue;
 var mesh=r.sharedMesh;
 b.AppendLine(r.name+" "+AssetDatabase.GetAssetPath(mesh)+" "+mesh.vertexCount+" uv4 "+mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord4)+" "+m.name+" "+deps.Contains(AssetDatabase.GetAssetPath(m))+" "+m.parent.name+" "+string.Join(",",new[]{"_Face","_Layout","_NeckStrength","_JawMap","_Masked","_DetailUV","_InkWidth","_Bounce","_Blush"}.Select(k=>m.GetFloat(k).ToString())));
 foreach(var key in new[]{"_BaseMap","_DetailMap","_SkinMask","_ZoneMap"}){var t=m.GetTexture(key) as Texture2D;if(t)b.AppendLine(key+" "+AssetDatabase.GetAssetPath(t)+" "+t.width+" "+t.format+" "+t.mipmapCount+" "+t.isDataSRGB);}
 }}}
System.IO.File.WriteAllText("output/CharacterSkinRefinement/material-check.txt",b.ToString());return b.Length;
