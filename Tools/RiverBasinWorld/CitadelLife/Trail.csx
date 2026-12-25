if(EditorApplication.isPlayingOrWillChangePlaymode||!s.path.EndsWith("/Preview/RiverBasin4km.unity"))throw new Exception("편집 씬 확인");
var yard=GameObject.Find("성채 삼중 성곽").transform.Find("남동 군수 검량소");
var title="검량소 · 운반길과 다짐마당";
var path="Assets/Art/CitadelSupply/Trail.asset";
if(!yard||Vector3.Distance(yard.position,new Vector3(2456,59.52f,1721))>.05f)throw new Exception("검량소 위치 확인");
var garden=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LakeNext/VillageGarden.prefab");
var mat=garden.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.sharedMesh&&AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(f.sharedMesh))=="cb2f40d6a3be2e044a807fdd74d601af").GetComponent<MeshRenderer>().sharedMaterial;
if(!mat||!mat.GetTexture("_Surface")||!mat.GetTexture("_Gravel"))throw new Exception("호수 마을 흙 재질 확인");
var grounds=Terrain.activeTerrains.Select(t=>t.GetComponent<TerrainCollider>()).Where(c=>c&&c.bounds.max.x>=2447&&c.bounds.min.x<=2456&&c.bounds.max.z>=1716&&c.bounds.min.z<=1730).ToArray();
var previous=yard.Find(title);
var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
if(previous&&(!saved||previous.GetComponent<MeshFilter>().sharedMesh!=saved))throw new Exception("기존 다짐마당 참조 확인");
if(!saved&&System.IO.File.Exists(path))throw new Exception("기존 메시 파일 확인");
// 하나의 격자에서 발자국과 하역장을 합쳐 투명 표면의 겹침을 없앤다.
const int nx=41,nz=71;
var positions=new Vector3[nx*nz];
var uv=new Vector2[nx*nz];
var colors=new Color32[nx*nz];
var faces=new List<int>();
Func<float,float> fade=t=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
for(int j=0;j<nz;j++)for(int i=0;i<nx;i++){
int k=j*nx+i;
float x=2447.08f+i*.2f,z=1716+j*.2f;
float a=x-2451,b=z-1721;
float noise=(Mathf.PerlinNoise(a*.82f+12,b*.82f+19)-.5f)*.52f;
float turn=fade((b-.25f)/8);
float lateral=Mathf.Abs(a+3.45f*turn-.23f*Mathf.Sin(b*1.25f));
float track=fade((1.59f+.18f*Mathf.Cos(b*1.6f)+noise-lateral)/.83f)*fade((b+1.5f)/1.4f)*fade((8.85f-b)/1.7f);
float pad=fade((1.08f+noise*.33f-new Vector2((a-.58f)/2.92f,(b+.12f)/4.03f).magnitude)/.46f);
float sill=fade((1.37f+noise-Mathf.Abs(b))/.74f)*fade(a+1)*fade((2.99f-a)/.38f);
float cover=Mathf.Max(track*.82f,Mathf.Max(pad*.69f,sill*.91f))*fade(i*.32f)*fade((nx-1-i)*.4f);
colors[k]=new Color(1,1,1,cover);
RaycastHit hit=new RaycastHit();
bool found=false;
foreach(var ground in grounds)if(ground.Raycast(new Ray(new Vector3(x,65,z),Vector3.down),out hit,12)){found=true;break;}
if(!found||Mathf.Abs(hit.point.y-59.52f)>2)throw new Exception("지면 확인 "+x+" "+z);
positions[k]=yard.InverseTransformPoint(hit.point+Vector3.up*.014f);
uv[k]=new Vector2(a,b)/2.6f;
if(i==0||j==0||colors[k].a+colors[k-1].a+colors[k-nx].a+colors[k-nx-1].a==0)continue;
faces.AddRange(new[]{k-nx-1,k-1,k,k-nx-1,k,k-nx});
}
Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();
try{
var mesh=saved?saved:new Mesh();
if(saved)Undo.RegisterCompleteObjectUndo(mesh,title);
mesh.Clear();mesh.name="CitadelSupplyTrail";mesh.vertices=positions;mesh.uv=uv;mesh.colors32=colors;mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
var obj=previous?previous.gameObject:new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
if(!previous){Undo.RegisterCreatedObjectUndo(obj,title);obj.transform.SetParent(yard,false);}
var filter=obj.GetComponent<MeshFilter>();var renderer=obj.GetComponent<MeshRenderer>();
Undo.RecordObjects(new UnityEngine.Object[]{filter,renderer},title);
filter.sharedMesh=mesh;renderer.sharedMaterial=mat;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
if(!saved)AssetDatabase.CreateAsset(mesh,path);
EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);
Undo.CollapseUndoOperations(undo);
return new{triangles=faces.Count/3,material=mat.name,renderer.bounds};
}catch{Undo.RevertAllDownToGroup(undo);throw;}
