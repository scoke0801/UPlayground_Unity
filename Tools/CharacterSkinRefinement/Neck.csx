// 착의용 목의 윗단을 얼굴의 경계에 맞춘 파생본만 만든다. 원본 그대로 재생성한다.
if(Application.isPlaying)return "편집 전용";
var folder="Assets/08.Models/Characters/Runtime/Player/Mukhwa/";
var g=AssetDatabase.LoadAssetAtPath<GameObject>(UPlayGround.Data.Editor.Party.PlayerModelAssets.PathFor("Mukhwa"));
var skins=g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
var f=skins.First(r=>r.name=="face_r02");
var b=skins.First(r=>r.name=="NeckMesh25");
var src=AssetDatabase.LoadAssetAtPath<Mesh>(folder+"Meshes/NeckMesh25.asset");
var dst=folder+"Meshes/NeckMesh25_Joined.asset";
if(AssetDatabase.LoadAssetAtPath<Mesh>(dst))return "기존 파생본 보존";
var face=f.sharedMesh;
if(face.vertexCount!=37275||src.vertexCount!=881)return "정점 순서 재검사";
var fv=face.vertices;var v=src.vertices;var nv=src.normals;var fn=face.normals;
var neck=f.bones.First(t=>t&&t.name=="Skin_Neck");
var map=src.bindposes[Array.IndexOf(b.bones,neck)].inverse*face.bindposes[Array.IndexOf(f.bones,neck)];
var ring=new[]{531,528,527,522,520,518,515,514,510,508,506,503,500,497,496,494,4,2,0,565,563,560,556,552,547,543,541,536};
var target=new[]{12770,-1,12788,18491,-1,18493,18495,-1,14864,-1,14861,14859,14854,-1,14851,11712,-1,11707,11704,11703,-1,6959,6957,6951,6948,12763,-1,12767};
var old=(Vector3[])v.Clone();
float maxMove=0;
for(int i=0;i<ring.Length;i++){
    var a=ring[i];var j=target[i];
    Vector3 next,normal;
    if(j>=0){next=map.MultiplyPoint3x4(fv[j]);normal=map.inverse.transpose.MultiplyVector(fn[j]).normalized;}
    else{
        var left=target[i-1];var right=target[i+1];
        var l=map.MultiplyPoint3x4(fv[left]);var r=map.MultiplyPoint3x4(fv[right]);
        var t=Mathf.Clamp(Vector3.Dot(old[a]-l,r-l)/(r-l).sqrMagnitude,.15f,.85f);
        next=Vector3.Lerp(l,r,t);
        normal=map.inverse.transpose.MultiplyVector(Vector3.Lerp(fn[left],fn[right],t)).normalized;
    }
    maxMove=Mathf.Max(maxMove,(next-old[a]).magnitude);
    for(int k=0;k<v.Length;k++)if((old[k]-old[a]).sqrMagnitude<1e-12f){
        v[k]=next;nv[k]=normal;
    }
}
var tri=src.triangles;
for(int j=0;j<tri.Length;j+=3){
    int a=tri[j],c=tri[j+1],d=tri[j+2];
    if(Vector3.Dot(Vector3.Cross(old[c]-old[a],old[d]-old[a]),Vector3.Cross(v[c]-v[a],v[d]-v[a]))<=0 && (v[c]!=old[c]||v[d]!=old[d]||v[a]!=old[a]))return "뒤집힘 "+j+" "+maxMove;
}
if(maxMove>.005f)return "좌표 재검사 "+maxMove;
var copy=UnityEngine.Object.Instantiate(src);
copy.name="NeckMesh25_Joined";copy.vertices=v;copy.normals=nv;
AssetDatabase.CreateAsset(copy,dst);
return AssetDatabase.AssetPathToGUID(dst)+" "+maxMove;
