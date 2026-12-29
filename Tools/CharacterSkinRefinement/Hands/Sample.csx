// Unity 격리 프리뷰에서 원본·후보의 스키닝 행렬과 결과를 추출한다. STAGE와 TARGETS를 지정해 실행한다.
if(Application.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return "busy";
var dir="output/skin-hands/STAGE/";
System.IO.Directory.CreateDirectory(dir);
var log=new System.Text.StringBuilder();
var targets="TARGETS".Split(' ');
var folder="Assets/03.Prefabs/Actor/Player/Models/";
foreach(var row in System.IO.File.ReadAllLines("ArtSource/BodyLayers/CombatFit/models.txt")){
 var fields=row.Split('|');var id=fields[0];if(System.Array.IndexOf(targets,id)<0)continue;
 var pv=new PreviewRenderUtility();var mesh=new Mesh();var graph=UnityEngine.Playables.PlayableGraph.Create();
 try{
 var g=pv.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>(folder+"PlayerModel_"+id+".prefab"));g.SetActive(true);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
 var an=g.GetComponentInChildren<Animator>(true);an.enabled=true;an.applyRootMotion=false;an.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 if(id=="Seolhwa"){
 var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa_Fit.fbx");
 var rest=source.GetComponentsInChildren<Transform>(true);
 foreach(var t in g.GetComponentsInChildren<Transform>(true)){
 var b=System.Array.Find(rest,x=>x.name==t.name);
 if(b&&b.parent&&t.parent&&b.parent.name==t.parent.name){t.localRotation=b.localRotation;t.localPosition=b.localPosition;}
 }
 }
 var renderers=new System.Collections.Generic.List<SkinnedMeshRenderer>();
 const string skin="UPlayground/Character/Player Skin";
 var human=new System.Collections.Generic.Dictionary<Transform,string>();
 for(int j=0;j<(int)HumanBodyBones.LastBone;j++){var h=(HumanBodyBones)j;var t=an.GetBoneTransform(h);if(t)human[t]=h.ToString();}
 foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
  if(!r.sharedMesh)continue;
  if(r.name=="Palm" || System.Array.Exists(r.sharedMaterials,m=>m && m.shader.name==skin && m.GetFloat("_Face")<.5f))renderers.Add(r);
 }
 log.Append(id+" "+renderers.Count+" ");
 using(var w=new System.IO.BinaryWriter(System.IO.File.Create(dir+id+".bin"))){
 w.Write(human.Count);foreach(var v in human){w.Write(v.Value);w.Write(v.Key.position.x);w.Write(v.Key.position.y);w.Write(v.Key.position.z);}
 w.Write(renderers.Count);
 foreach(var r in renderers){
 var m=r.sharedMesh;var bs=r.bones;
 w.Write(r.name);w.Write(AssetDatabase.GetAssetPath(m));w.Write(m.name);w.Write((r.enabled&&r.gameObject.activeInHierarchy));
 log.Append(((r.enabled&&r.gameObject.activeInHierarchy)?"":"-")+r.name+" ");
 w.Write(bs.Length);foreach(var b in bs){
 var t=b;
 if(t&&t.name=="SurfaceOffset")t=t.parent;
 while(t && (t.name=="SurfaceOffset"||t.name.Contains("Offset")||t.name=="Corrective"))t=t.parent;
 string s=t?t.name.Replace("Skin_",""):"-";
 w.Write(b&&human.ContainsKey(b)?human[b]:s);
 }
 w.Write(m.vertexCount);
 var data=m.vertices;var normals=m.normals;
 var uv1=new System.Collections.Generic.List<Vector4>();m.GetUVs(1,uv1);
 for(int j=0;j<data.Length;j++){
 var pos=data[j];var nn=normals[j];var c1=uv1.Count>j?uv1[j]:Vector4.zero;
 w.Write(pos.x);w.Write(pos.y);w.Write(pos.z);w.Write(nn.x);w.Write(nn.y);w.Write(nn.z);
 w.Write(c1.x);w.Write(c1.y);w.Write(c1.z);
 }
 var binds=m.bindposes;w.Write(binds.Length);
 foreach(var bb in binds)for(int j=0;j<12;j++)w.Write(bb[j/4,j%4]);
 var wt=m.boneWeights;var uv=m.uv;var a=m.uv4;
 for(int j=0;j<m.vertexCount;j++){
  var v=j<wt.Length?wt[j]:default(BoneWeight);
  w.Write(v.boneIndex0);w.Write(v.boneIndex1);w.Write(v.boneIndex2);w.Write(v.boneIndex3);
  w.Write(v.weight0);w.Write(v.weight1);w.Write(v.weight2);w.Write(v.weight3);
  var z=j<uv.Length?uv[j]:Vector2.zero;w.Write(z.x);w.Write(z.y);
  var c=j<a.Length?a[j]:Vector2.zero;w.Write(c.x);w.Write(c.y);
 }
 var mats=r.sharedMaterials;w.Write(m.subMeshCount);
 for(int j=0;j<m.subMeshCount;j++){
 var mat=j<mats.Length?mats[j]:null;bool body=mat && mat.shader.name==skin && mat.GetFloat("_Face")<.5f;
 w.Write(mat?mat.name:"-");w.Write(body?(int)mat.GetFloat("_UseZones"):(r.name=="Palm"?0:-1));w.Write(body?(int)mat.GetFloat("_Layout"):-1);
 w.Write(body && mat.GetTexture("_ZoneMap")?AssetDatabase.GetAssetPath(mat.GetTexture("_ZoneMap")):"");
 w.Write(body?mat.GetFloat("_NeckStrength"):0f);
 var tri=m.GetTriangles(j);w.Write(tri.Length);foreach(var x in tri)w.Write(x);
 }
 }
 var joints=g.GetComponentsInChildren<UPlayGround.Animation.JointPoseCorrective>(true);
 System.Action<string> pose=key=>{
 w.Write(key);
 foreach(var j in joints)if(j.isActiveAndEnabled)j.RefreshPose();
 foreach(var r in renderers){
 var bones=r.bones;var binds=r.sharedMesh.bindposes;
 for(int i=0;i<binds.Length;i++){var b=bones[i];var mat=b?b.localToWorldMatrix*binds[i]:Matrix4x4.identity;
 for(int j=0;j<12;j++)w.Write(mat[j/4,j%4]);}
 r.BakeMesh(mesh,false);
 var tr=Matrix4x4.TRS(r.transform.position,r.transform.rotation,Vector3.one);
 foreach(var v in mesh.vertices){var q=tr.MultiplyPoint3x4(v);w.Write(q.x);w.Write(q.y);w.Write(q.z);}
 }
 };
 pose("rest");
 var output=UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"손",an);
 graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
 graph.Play();
 var hp=g.GetComponentInChildren<UPlayGround.Components.WeaponHandPose>(true);
 var ctl=g.GetComponentInChildren<UPlayGround.Animation.PlayerActorAnimator>();
 var late=typeof(UPlayGround.Components.WeaponHandPose).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
 var src=ctl.PlayerMotionSet.GetDefaultMotionSet().GetMotionSetAsset(UPlayGround.Data.Actor.Animation.MotionTags.Idle).motionSet.motions[0].motionClip;
 if(src){
 var nd=UnityEngine.Animations.AnimationClipPlayable.Create(graph,src);
 UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output,nd);
 UnityEngine.Playables.PlayableExtensions.SetSpeed(nd,0);
 if(hp){using(var so=new SerializedObject(hp)){foreach(var k in new[]{"_blade","_supportBlade"}){var blade=so.FindProperty(k).objectReferenceValue as Renderer;if(blade)blade.enabled=false;}}}
 for(int j=0;j<5;j++){
 UnityEngine.Playables.PlayableExtensions.SetTime(nd,src.length*(j+.5)/5);graph.Evaluate(0);
 if(hp&&late!=null)late.Invoke(hp,null);pose("unarmed@"+j);}
 }
 if(hp){using(var so=new SerializedObject(hp)){foreach(var k in new[]{"_blade","_supportBlade"}){var blade=so.FindProperty(k).objectReferenceValue as Renderer;if(blade){blade.enabled=true;blade.gameObject.SetActive(true);}}}}
 foreach(var n in new[]{0,1,3,2,4}){
 var key=fields[3].Split(' ')[n];
 var asset=AssetDatabase.LoadMainAssetAtPath("Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Player/"+key+".asset");
 if(!asset){log.Append("없음 "+key);continue;}
 using(var so=new SerializedObject(asset)){
 var it=so.GetIterator();AnimationClip clip=null;
 while(it.Next(true))if(it.name=="motionClip"&&it.propertyType==SerializedPropertyType.ObjectReference){clip=it.objectReferenceValue as AnimationClip;if(clip)break;}
 if(!clip){log.Append("누락 "+key);continue;}
 var node=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);
 UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output,node);
 UnityEngine.Playables.PlayableExtensions.SetSpeed(node,0);
 for(int j=0;j<5;j++){
 UnityEngine.Playables.PlayableExtensions.SetTime(node,clip.length*(j+.5)/5);graph.Evaluate(0);if(hp&&late!=null)late.Invoke(hp,null);pose(key+"@"+j);
 }
 }
 }
 w.Write("end");
 }
 log.AppendLine();
 }catch(System.Exception ex){log.AppendLine(id+" "+ex.Message+" "+ex.StackTrace);}
 finally{graph.Destroy();UnityEngine.Object.DestroyImmediate(mesh);pv.Cleanup();}
}
return log.ToString();
