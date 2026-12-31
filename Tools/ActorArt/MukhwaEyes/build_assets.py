"""묵화 전용. Blender에서 make_eyes.py 실행 후 루트에서 numpy, scipy, Pillow 환경으로 실행한다."""
from pathlib import Path
import numpy as np,re
from PIL import Image
d=Path('Assets/08.Models/Characters/Runtime/Player/Mukhwa')
o=Path('output/mukeyes');o.mkdir(exist_ok=True,parents=True)
assert all((o/('Eye_'+side+'.bin')).stat().st_size==27404 for side in 'LR')
s=(d/'Meshes/face_r02.asset').read_text()
b=bytes.fromhex(s.split('_typelessdata: ')[1].splitlines()[0])
n=29357
v=np.frombuffer(b,'f',10*n).reshape(n,10)[:,:3]*1000
uv=np.frombuffer(b,'f',9*n,1174288).reshape(n,9)[:,1:3]
f=np.frombuffer(bytes.fromhex(s.split('m_IndexBuffer: ')[1].splitlines()[0]),'H').reshape(-1,3)
im=Image.open(d/'Textures/BlackPlumHead25.png').convert('RGB')
from scipy.spatial import ConvexHull
# 정면 투영에서 확인한 속눈썹 안쪽 윤곽
fcopy=np.ones(len(f),bool);out=[];extra=[];edges=[]
p=v[:,[0,2]]*[8,-8]+[512,12400]
for side,points in enumerate([[(37,253),(77,236),(125,226),(177,223),(221,228),(270,241),(316,262),(348,286),(352,312),(330,332),(284,345),(196,348),(130,345),(91,326),(65,300)],[(680,299),(717,267),(765,242),(823,227),(879,223),(924,228),(981,243),(1028,258),(995,306),(957,334),(897,350),(807,348),(755,343),(709,331)]]):
 eq=ConvexHull(points).equations
 dist=np.c_[p,np.ones(n)]@eq.T
 X=abs(v[:,0])-36
 dist=np.c_[dist,(-v[:,1]-(91-.25*X-.012*X**2))*6,(v[:,1]+65)*6]
 for i in np.where((dist[f].min(1)<0).all(1))[0]:
  t=f[i]; poly=list(np.eye(3));pieces=[]
  for D in dist[t].T:
   inside=[];outside=[]
   for a,b1 in zip(poly,poly[1:]+poly[:1]):
    j,k=a@D,b1@D
    (inside if j<=0 else outside).append(a)
    if (j<=0)!=(k<=0):
     q=a+(b1-a)*j/(j-k);inside.append(q);outside.append(q)
   pieces.append(outside);poly=inside
   if len(poly)<3:break
  if len(poly)<3:continue
  cache={}
  def add(a):
   if a.max()>.999999:return int(t[a.argmax()])
   key=tuple(a.round(7))
   if key not in cache:
    cache[key]=n+len(extra);extra.append((t,a,0))
   return cache[key]
  for piece in pieces:
   l=list(map(add,piece))
   for j in range(2,len(l)):
    if len({l[0],l[j-1],l[j]})==3:out.append([l[0],l[j-1],l[j]])
  for a,b1 in zip(poly,poly[1:]+poly[:1]):
   if np.min(np.maximum(a,b1))>1e-7:edges.append((add(a),add(b1)))
  fcopy[i]=0
F=np.vstack([f[fcopy],out])
def extend(V):
 return np.vstack([V,[a@V[t] for t,a,_ in extra]])
V=extend(v);U=extend(uv)
print(len(extra),len(edges),len(F))
# 눈꺼풀 안쪽으로 짧은 테두리를 연장한다.
rim={}
walls=[]
for i,j in edges:
 for h in (i,j):
  if h not in rim:
   rim[h]=n+len(extra)
   t,a,_=extra[h-n] if h>=n else (np.array([h]*3),np.array([1.,0,0]),0)
   extra.append((t,a,1))
 walls.extend([[i,j,rim[j]],[i,rim[j],rim[i]]])
F=np.vstack([F,walls]).astype('<u2')
N=n+len(extra)
def pad(x):return x+bytes(-len(x)%16)
A=extend(np.frombuffer(b,'f',10*n).reshape(n,10)).astype('f')
A[list(rim.values()),1]+=.0012
for i in rim.values():
 x,y,z=A[i,:3]*1000
 center=1514.8+.0015*(abs(x)-37)**2
 A[i,2]-=(.0011+.00032*np.exp(-((abs(x)-32)/5)**2))*np.tanh((z-center)/1.7)
B=np.frombuffer(b,'f',9*n,1174288).reshape(n,9)
C=extend(B[:,1:]).astype('f')
colors=extend(B.copy().view('B')[:,:4]).round().astype('B')
D=np.frombuffer(b,'i',8*n,2231152).reshape(n,8)
assert all((D[t]==D[t[0]]).all() for t,a,_ in extra)
data=pad(A.tobytes())+pad(np.hstack([colors,C.view('B')]).tobytes())+np.vstack([D,[D[t[0]] for t,a,_ in extra]]).tobytes()
pre,rest=s.split('    vertices:\n',1)
verts,rest=rest.split('    shapes:\n')
shapes,rest=rest.split('    channels:\n')
blocks=verts.split('    - vertex: ')[1:]
new=[];desc=''
for part in shapes.split('    - firstVertex: ')[1:]:
 start,count=map(int,re.findall(r'\d+',part)[:2])
 first=len(new);values=np.zeros((n,9))
 for block in blocks[start:start+count]:
  new.append(block)
  values[int(block.split('index: ')[1])]=[float(x) for x in re.findall('\\b[xyz]: ([^,}]+)',block)]
 for i,(t,a,_) in enumerate(extra,n):
  vals=a@values[t]
  if not vals.any():continue
  new.append(('{x: %.9g, y: %.9g, z: %.9g}\n      normal: {x: %.9g, y: %.9g, z: %.9g}\n      tangent: {x: %.9g, y: %.9g, z: %.9g}\n      index: %d\n')%(*vals,i))
 desc+=f'    - firstVertex: {first}\n      vertexCount: {len(new)-first}\n      hasNormals:'+part.split('      hasNormals:')[1]
pre=pre.replace('indexCount: 91074','indexCount: '+str(F.size)).replace('vertexCount: 29357','vertexCount: '+str(N)).replace('m_Name: face_r02','m_Name: Mukhwa_Eyelids')
rest=re.sub('m_IndexBuffer: .*','m_IndexBuffer: '+F.tobytes().hex(),rest)
rest=re.sub('_typelessdata: .*','_typelessdata: '+data.hex(),rest).replace('m_DataSize: 3170576','m_DataSize: '+str(len(data))).replace('m_VertexCount: 29357','m_VertexCount: '+str(N))
from eyelid_paint import refine_lids
separated=pre+'    vertices:\n'+''.join('    - vertex: '+x for x in new)+'    shapes:\n'+desc+'    channels:\n'+rest
(d/'Meshes/Mukhwa_Eyelids.asset').write_text(refine_lids(separated),encoding='utf8',newline='\n')
print(N,len(F),len(new))
import uuid
def save(path,value):
 path.write_text(value,encoding='utf8',newline='\n')
def meta(path,fid):
 m=Path(str(path)+'.meta')
 if not m.exists():
  template=(d/'Meshes/face_r02.asset.meta').read_text().replace('4300000',str(fid))
  if not fid:template=template.replace('NativeFormatImporter','ShaderImporter').replace('  mainObjectFileID: 0','  defaultTextures: []\n  nonModifiableTextures: []')
  save(m,re.sub('guid: .*','guid: '+uuid.uuid4().hex,template))
 return m.read_text().split('guid: ')[1][:32]
shader=meta(Path('Assets/06.Shaders/MukhwaEye.shader'),0)
mat=d/'Materials/MukhwaEye.mat'
save(mat,(d/'Materials/Sway_Face.mat').read_text().split('  m_ValidKeywords:')[0].replace('Sway_Face','MukhwaEye').replace('8e6494b111384e1195903742e4a7c8d4',shader)+'''  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_CustomRenderQueue: -1
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs: []
    m_Ints: []
    m_Floats: []
    m_Colors: []
''')
mg=meta(mat,2100000)
fg=meta(d/'Meshes/Mukhwa_Eyelids.asset',4300000)
pref=Path('Assets/03.Prefabs/Actor/Player/Models/PlayerModel_Mukhwa.prefab')
src=pref.read_text()
source='13f99c70e63cd784f8bc120e8b00803e'
if 'm_Name: Eye_L' not in src:
 src=src.replace('    m_RemovedComponents:',f'''    - target: {{fileID: 1268382250540372308, guid: {source}, type: 3}}
      propertyPath: m_Mesh
      value: 
      objectReference: {{fileID: 4300000, guid: {fg}, type: 2}}
    m_RemovedComponents:''')
for sign,name,id in [(-1,'Eye_L',7896452310020101000),(1,'Eye_R',7896452310020102000)]:
 raw=(o/(name+'.bin')).read_bytes()
 center=np.frombuffer(raw,'f',3,8)
 pts=np.frombuffer(raw,'f',762*3,20).reshape(-1,3)
 tris=np.frombuffer(raw,'i',1520*3,20+762*12).reshape(-1,3)
 assert center[0]==39*sign and len(raw)==27404
 rot=np.array([[1,0,0],[0,-.0054944,.9999848],[0,-.9999848,-.0054944]])
 pos=rot@center*.001+[0,-1.457972,.0090109]
 xyz=pts@rot.T*.001
 normals=np.zeros_like(xyz)
 a,b1,c=xyz[tris].transpose(1,0,2)
 for j in range(3):np.add.at(normals,tris[:,j],np.cross(b1-a,c-a))
 normals/=np.linalg.norm(normals,axis=1)[:,None]
 # 좌우 눈매에 맞춘 동공 중심의 안구 로컬 X 좌표(mm).
 pupil_x=-0.47 if name=='Eye_L' else 3.36
 tex=(pts[:,[0,2]]-[pupil_x,0])/[11.2,12.4]
 stream=np.c_[xyz,normals,tex].astype('<f').tobytes()
 channels=''.join('    - stream: 0\n      offset: %d\n      format: 0\n      dimension: %d\n'%pair for pair in [(0,3),(12,3),(0,0),(0,0),(24,2)]+[(0,0)]*9)
 mesh=s.split('  m_Shapes:')[0].replace('face_r02',name).replace('91074','4560').replace('29357','762')+'''  m_Shapes:
    vertices: []
    shapes: []
    channels: []
    fullWeights: []
  m_BindPose: []
  m_BoneNameHashes: 
  m_RootBoneNameHash: 0
  m_BonesAABB: []
  m_VariableBoneCountWeights:
    m_Data: 
  m_MeshCompression: 0
  m_IsReadable: 0
  m_KeepVertices: 1
  m_KeepIndices: 0
  m_IndexFormat: 0
  m_IndexBuffer: '''+tris.astype('<u2').tobytes().hex()+'''
  m_VertexData:
    serializedVersion: 3
    m_VertexCount: 762
    m_Channels:
'''+channels+'    m_DataSize: '+str(len(stream))+'\n    _typelessdata: '+stream.hex()+'\n  m_CompressedMesh:'+s.split('  m_CompressedMesh:')[1]
 mesh=re.sub('m_Center: .*','m_Center: {x: 0, y: 0, z: 0}',mesh)
 mesh=re.sub('m_Extent: .*','m_Extent: {x: 0.031, y: 0.024, z: 0.020}',mesh)
 asset=d/('Meshes/'+name+'.asset')
 save(asset,mesh)
 guid=meta(asset,4300000)
 if 'm_Name: '+name+'\n' in src:
  src=re.sub('(&'+str(id+1)+'\\nTransform:[^&]*?m_LocalPosition: ).*',lambda m:m[1]+f'{{x: {pos[0]}, y: {pos[1]}, z: {pos[2]}}}',src)
  continue
 src=src.replace('    m_AddedGameObjects:\n',f'''    m_AddedGameObjects:
    - targetCorrespondingSourceObject: {{fileID: 5951727771879911625, guid: {source}, type: 3}}
      insertIndex: -1
      addedObject: {{fileID: {id+1}}}
''')
 common='''  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}'''
 src+=f'''--- !u!1 &{id}
GameObject:
{common}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {id+1}}}
  - component: {{fileID: {id+2}}}
  - component: {{fileID: {id+3}}}
  m_Layer: 6
  m_Name: {name}
  m_TagString: Untagged
  m_IsActive: 1
--- !u!4 &{id+1}
Transform:
{common}
  m_GameObject: {{fileID: {id}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: {pos[0]}, y: {pos[1]}, z: {pos[2]}}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_Children: []
  m_Father: {{fileID: 9117987287072951629}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!33 &{id+2}
MeshFilter:
{common}
  m_GameObject: {{fileID: {id}}}
  m_Mesh: {{fileID: 4300000, guid: {guid}, type: 2}}
--- !u!23 &{id+3}
MeshRenderer:
{common}
  m_GameObject: {{fileID: {id}}}
  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 0
  m_LightProbeUsage: 1
  m_RenderingLayerMask: 1
  m_Materials:
  - {{fileID: 2100000, guid: {mg}, type: 2}}
  m_SortingLayerID: 0
  m_SortingOrder: 0
'''
assert src.count('propertyPath: m_Mesh\n')>=1 and '&9117987287072951629 stripped' in src
save(pref,src)
