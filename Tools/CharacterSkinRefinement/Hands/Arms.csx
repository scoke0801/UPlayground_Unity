// 양팔을 같은 조명으로 촬영한다. 두 번째 사진은 목 영역의 가림을 끈 대조군이다.
if(Application.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return "busy";
var dir="output/skin-hands/";
var log=new System.Text.StringBuilder();
foreach(var id in "TARGETS".Split(' ')){
 var pv=new PreviewRenderUtility();
 var temp=new System.Collections.Generic.List<UnityEngine.Object>();
 try{
 var g=pv.InstantiatePrefabInScene(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_"+id+".prefab"));
 g.SetActive(true);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
 var an=g.GetComponentInChildren<Animator>(true);
 if(id=="Seolhwa"){
 var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/08.Models/Characters/Production/Player/Seolhwa/Seolhwa_Fit.fbx");
 var rest=source.GetComponentsInChildren<Transform>(true);
 foreach(var t in g.GetComponentsInChildren<Transform>(true)){
 var b=System.Array.Find(rest,x=>x.name==t.name);
 if(b&&b.parent&&t.parent&&b.parent.name==t.parent.name){t.localRotation=b.localRotation;t.localPosition=b.localPosition;}
 }
 }
 var hands=new[]{an.GetBoneTransform(HumanBodyBones.LeftHand),an.GetBoneTransform(HumanBodyBones.RightHand)};
 float wrist=(Mathf.Abs(hands[0].position.x)+Mathf.Abs(hands[1].position.x))*.5f;
 float y=(hands[0].position.y+hands[1].position.y)*.5f;
 float low=wrist*.52f;float high=wrist+.205f;
 float cx=(high+low)/2;
 var clear=new Texture2D(2,2,TextureFormat.RGBA32,false,true);temp.Add(clear);clear.SetPixels(new Color[4]);clear.Apply();var mats=new System.Collections.Generic.List<Material>();
 int count=0;
 foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
 if(!r.enabled||!r.gameObject.activeInHierarchy||!r.sharedMesh)continue;
 var src=r.sharedMaterials;
 if(!System.Array.Exists(src,m=>m && (r.name=="Palm"||m.shader.name=="UPlayground/Character/Player Skin" && m.GetFloat("_Face")<.5f)))continue;
 var m1=new Mesh();temp.Add(m1);r.BakeMesh(m1,false);
 var verts=m1.vertices;var normals=m1.normals;
 var safe=new bool[verts.Length];var tr=Matrix4x4.TRS(r.transform.position,r.transform.rotation,Vector3.one);
 for(int i=0;i<verts.Length;i++){
 var v=tr.MultiplyPoint3x4(verts[i]);
 safe[i]=Mathf.Abs(v.x)>low && Mathf.Abs(v.x)<high && Mathf.Abs(v.y-y)<.09f;verts[i]=new Vector3(v.x+(v.x<0?cx:-cx),v.y-y+(v.x<0?.069f:-.069f),v.z);
 normals[i]=tr.MultiplyVector(normals[i]);
 }
 var slot=new Material[m1.subMeshCount];
 for(int j=0;j<m1.subMeshCount;j++){
 var keep=new System.Collections.Generic.List<int>();var ti=m1.GetTriangles(j);
 if(j<src.Length && src[j] && (r.name=="Palm"||src[j].shader.name=="UPlayground/Character/Player Skin" && src[j].GetFloat("_Face")<.5f)){
 for(int i=0;i<ti.Length;i+=3){
 if(!safe[ti[i]]||!safe[ti[i+1]]||!safe[ti[i+2]])continue;var pt=(verts[ti[i]]+verts[ti[i+1]]+verts[ti[i+2]])/3;
 if(Mathf.Abs(pt.x)<(high-low)*.5f&&Mathf.Abs(pt.y)<.133f&&Mathf.Abs(pt.z)<.18f){
 keep.Add(ti[i]);keep.Add(ti[i+1]);keep.Add(ti[i+2]);}
 }
 slot[j]=new Material(src[j]);temp.Add(slot[j]);mats.Add(slot[j]);
 }
 m1.SetTriangles(keep,j);count+=keep.Count/3;
 }
 m1.vertices=verts;m1.normals=normals;m1.RecalculateBounds();
 var go=new GameObject("양팔 검사");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,g.scene);
 go.AddComponent<MeshFilter>().sharedMesh=m1;go.AddComponent<MeshRenderer>().sharedMaterials=slot;
 }
 g.SetActive(false);log.AppendLine(id+" "+count+" "+wrist.ToString("F3"));
 for(int pass=0;pass<2;pass++){
 if(pass==1)foreach(var m in mats){if(!m.HasProperty("_UseZones"))continue;if(m.GetFloat("_UseZones")>0){m.SetTexture("_ZoneMap",clear);m.SetFloat("_UseZones",1f);}else m.SetFloat("_NeckStrength",0f);}
 pv.BeginStaticPreview(new Rect(0,0,720,384));
 var cam=pv.camera;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.25f,.31f,.38f);
 cam.orthographic=true;cam.orthographicSize=.144f;
 cam.transform.position=new Vector3(0,0,3);cam.transform.rotation=Quaternion.Euler(0,180,0);
 cam.nearClipPlane=.05f;cam.farClipPlane=8;
 pv.ambientColor=new Color(.53f,.54f,.56f);pv.lights[0].intensity=1.08f;pv.lights[1].intensity=.36f;
 pv.lights[0].transform.rotation=cam.transform.rotation*Quaternion.Euler(32,-30,0);
 pv.Render(true);var tex=pv.EndStaticPreview();temp.Add(tex);
 System.IO.File.WriteAllBytes(dir+id+pass+".png",tex.EncodeToPNG());}
 }catch(System.Exception ex){log.AppendLine(id+" "+ex.Message);}
 finally{pv.Cleanup();foreach(var item in temp)if(item)UnityEngine.Object.DestroyImmediate(item);}
}
return log.ToString();
