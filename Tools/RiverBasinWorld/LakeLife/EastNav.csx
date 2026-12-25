var name="호수 마을 동쪽 나루 보행";
var path="Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/EastWalk.asset";
if(GameObject.Find(name)||System.IO.File.Exists(path))return "이미 생성";
var go=new GameObject(name);
var temp=new List<GameObject>();
try{
go.transform.position=new Vector3(2429,33,1026);
var surf=go.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
surf.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;
surf.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
surf.size=new Vector3(132,29,176);surf.center=Vector3.zero;
surf.overrideVoxelSize=true;surf.voxelSize=.16f;
Action<Vector3,Vector3,Quaternion> exclude=(pos,size,rot)=>{
var t=new GameObject("보행 제외");temp.Add(t);t.transform.position=pos;t.transform.rotation=rot;
var mod=t.AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();mod.center=Vector3.zero;mod.size=size;mod.area=1;};
foreach(var b in root.GetComponentsInChildren<BoxCollider>().Where(b=>b.name.StartsWith("Roof")&&b.bounds.max.x>2362)){
exclude(b.transform.TransformPoint(b.center),new Vector3(b.size.x+.8f,1.5f,b.size.z+.8f),b.transform.rotation);}
exclude(new Vector3(2455,20,1026),new Vector3(100,8.04f,180),Quaternion.identity);
Physics.SyncTransforms();surf.BuildNavMesh();
if(!surf.navMeshData)throw new Exception("보행 데이터 없음");
int count=0;
foreach(float z in new[]{950f,973f,1008f,1031f,1053f,1083f}){
var ray=Physics.RaycastAll(new Vector3(2362,65,z),Vector3.down,50).First(a=>a.collider is TerrainCollider);
UnityEngine.AI.NavMeshHit a0,b0;
if(!UnityEngine.AI.NavMesh.SamplePosition(ray.point+Vector3.left*1.2f,out a0,1.3f,-1)||!UnityEngine.AI.NavMesh.SamplePosition(ray.point+Vector3.right*2.4f,out b0,1.3f,-1))continue;
if(a0.position.x>=2362||b0.position.x<=2363||Math.Abs(a0.position.y-b0.position.y)>.8f)continue;
if(Physics.CapsuleCastAll(a0.position+Vector3.up*.6f,a0.position+Vector3.up*1.55f,.48f,b0.position-a0.position,Vector3.Distance(a0.position,b0.position)).Any(c=>!(c.collider is TerrainCollider)&&!c.collider.isTrigger))continue;
var l=new GameObject("동서 연결 "+z);l.transform.SetParent(go.transform,false);
var link=l.AddComponent<Unity.AI.Navigation.NavMeshLink>();link.startPoint=l.transform.InverseTransformPoint(a0.position);link.endPoint=l.transform.InverseTransformPoint(b0.position);link.width=.6f;link.bidirectional=true;link.UpdateLink();count++;
}
if(count==0)throw new Exception("동서 연결 없음");
AssetDatabase.CreateAsset(surf.navMeshData,path);
Undo.RegisterCreatedObjectUndo(go,name);return count;
}catch{UnityEngine.Object.DestroyImmediate(go);throw;}
finally{foreach(var item in temp)UnityEngine.Object.DestroyImmediate(item);}
