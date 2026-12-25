// 프리뷰 전용 카메라. 실제 플레이 카메라는 별도로 검증한다.
var folder="docs/work-status/evidence/citadel/";
System.IO.Directory.CreateDirectory(folder);
var go=new GameObject("마을 기록용 카메라"){hideFlags=HideFlags.HideAndDontSave};
var cam=go.AddComponent<Camera>();cam.enabled=false;cam.farClipPlane=800;cam.nearClipPlane=.08f;
var rt=RenderTexture.GetTemporary(1440,900,24);
var old=RenderTexture.active;
var pic=new Texture2D(1440,900,TextureFormat.RGB24,false);
try{
cam.targetTexture=rt;
System.Action<string,Vector3,Vector3,float> shot=(id,eye,focus,size)=>{
cam.orthographic=size>0;cam.orthographicSize=Mathf.Max(1,size);cam.fieldOfView=54;
go.transform.position=eye;go.transform.rotation=Quaternion.LookRotation(focus-eye,size>0?Vector3.forward:Vector3.up);
cam.Render();RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,1440,900),0,0);pic.Apply();
System.IO.File.WriteAllBytes(folder+prefix+"-"+id+".jpg",pic.EncodeToJPG(90));};
shot("map",new Vector3(2390f,410f,1815f),new Vector3(2390f,63f,1815f),168f);
shot("sky",new Vector3(2340f,205f,1580f),new Vector3(2390f,60f,1815f),0f);
shot("yard",new Vector3(2442f,115f,1716f),new Vector3(2442f,62f,1716f),26f);
shot("gate",new Vector3(2390f,72f,1660f),new Vector3(2390f,65f,1760f),0f);
shot("south",new Vector3(2423f,66f,1681f),new Vector3(2418f,67f,1695f),0f);
shot("scales",new Vector3(2449f,61.8f,1726f),new Vector3(2456f,60.7f,1721f),0f);
shot("store",new Vector3(2438f,64.6f,1727f),new Vector3(2442f,64f,1718f),0f);
shot("shop",new Vector3(2378f,75f,1735f),new Vector3(2376f,74.5f,1742f),0f);}finally{cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(pic);UnityEngine.Object.DestroyImmediate(go);}
return s.isDirty;
