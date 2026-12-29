// frame.py로 추출한 메시를 수정 전과 후로 나란히 검사할 수 있게 각각 촬영한다.
if(Application.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return "busy";
var dir="output/skin-hands/";
var log=new System.Text.StringBuilder();
foreach(var id in "TARGETS".Split(' ')){
var pv=new PreviewRenderUtility();
var temp=new System.Collections.Generic.List<UnityEngine.Object>();
try{
var g=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Actor/Player/Models/PlayerModel_"+id+".prefab");
var rs=g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
var clay=new Material(Shader.Find("Universal Render Pipeline/Lit"));temp.Add(clay);clay.SetColor("_BaseColor",new Color(.78f,.8f,.83f,1));clay.SetFloat("_Smoothness",.19f);
var shell=new Material(clay);temp.Add(shell);shell.SetColor("_BaseColor",new Color(.72f,.46f,.27f,1));
using(var f=new System.IO.BinaryReader(System.IO.File.OpenRead(dir+id+".pair"))){
for(int k=0;k<4;k++){
 var draws=new System.Collections.Generic.List<GameObject>();
 var extra=new System.Collections.Generic.List<GameObject>();
 for(int side=0;side<2;side++){
 int count=f.ReadInt32();
 for(int i=0;i<count;i++){
 string name=f.ReadString();int n=f.ReadInt32();var source=System.Array.Find(rs,r=>r.name==name&&r.sharedMesh&&r.sharedMesh.vertexCount==n);
 if(!source)throw new System.Exception("다른 메시 "+name);
 var mesh=new Mesh();temp.Add(mesh);
 var vs=new Vector3[n];for(int j=0;j<n;j++)vs[j]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
 if(n>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.vertices=vs;
 var ts=new System.Collections.Generic.List<int>();int slots=f.ReadInt32();
 for(int j=0;j<slots;j++){int c=f.ReadInt32();for(int b=0;b<c;b++)ts.Add(f.ReadInt32());}
 mesh.triangles=ts.ToArray();
 mesh.RecalculateNormals();var normal=mesh.normals;
 var dict=new System.Collections.Generic.Dictionary<Vector3Int,Vector3>();
 var unique=new System.Collections.Generic.HashSet<int>(ts);
 foreach(var u in unique){
 Vector3Int key=Vector3Int.RoundToInt(vs[u]*50000f);Vector3 sum;
 dict.TryGetValue(key,out sum);dict[key]=sum+normal[u];
 }
 foreach(var u in unique)normal[u]=dict[Vector3Int.RoundToInt(vs[u]*50000f)].normalized;
 mesh.normals=normal;
 var o=new GameObject("손 검사");pv.AddSingleGO(o);draws.Add(o);
 o.AddComponent<MeshFilter>().sharedMesh=mesh;
 var ren=o.AddComponent<MeshRenderer>();ren.sharedMaterial=name=="Palm"?shell:clay;
 if(name=="Palm")extra.Add(o);
 }
 }
 for(int h=0;h<=(extra.Count>0?1:0);h++){
 if(h>0)foreach(var o in extra)o.SetActive(false);
 pv.BeginStaticPreview(new Rect(0,0,768,392));
 var cam=pv.camera;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.25f,.31f,.38f);
 cam.orthographic=true;cam.orthographicSize=.66f;
 cam.transform.position=new Vector3(0,0,-3);cam.transform.rotation=Quaternion.identity;
 cam.nearClipPlane=.05f;cam.farClipPlane=8;
 pv.ambientColor=new Color(.32f,.34f,.38f);pv.lights[0].intensity=1.30f;pv.lights[1].intensity=.4f;
 pv.lights[0].transform.rotation=Quaternion.Euler(37,-30,0);pv.lights[1].transform.rotation=Quaternion.Euler(-30,64,0);
 pv.Render(true);var tex=pv.EndStaticPreview();temp.Add(tex);
 System.IO.File.WriteAllBytes(dir+id+"hand"+k+h+".png",tex.EncodeToPNG());}
 foreach(var o in draws)o.SetActive(false);
}
}
log.Append(id+" ");
}catch(System.Exception ex){log.AppendLine(id+" "+ex.Message);}
finally{pv.Cleanup();foreach(var item in temp)if(item)UnityEngine.Object.DestroyImmediate(item);}
}return log.ToString();
