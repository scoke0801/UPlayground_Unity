// Neck.csx에서 만든 착의용 파생본에서 변 중간 두 점의 스킨 가중치를 맞춘다.
if(Application.isPlaying)return "편집 전용";
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/08.Models/Characters/Runtime/Player/Mukhwa/Meshes/NeckMesh25_Joined.asset");
var v=mesh.vertices;var w=mesh.boneWeights;
if(v.Length!=881)return "다른 버전";
var ring=new[]{500,497,496,494,4,2};
for(int i=1;i<ring.Length;i+=3){
    int a=ring[i-1],b=ring[i],c=ring[i+1];
    float t=Vector3.Dot(v[b]-v[a],v[c]-v[a])/(v[c]-v[a]).sqrMagnitude;
    if(t<0||t>1||w[b].boneIndex0!=4||w[b].boneIndex1!=5)return "가중치 확인";
    for(int k=0;k<v.Length;k++)if((v[k]-v[b]).sqrMagnitude<1e-12f){
        w[k].weight1=Mathf.Lerp(w[a].weight1,w[c].weight1,t);
        w[k].weight0=1-w[k].weight1;
    }
}
Undo.RecordObject(mesh,"착의용 목 보간");
mesh.boneWeights=w;
EditorUtility.SetDirty(mesh);
AssetDatabase.SaveAssetIfDirty(mesh);
return w[4].weight1+" "+w[497].weight1;
