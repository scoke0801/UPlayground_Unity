import bpy,re,struct
from pathlib import Path
from mathutils import Vector as V
base=Path(__file__).parent
repo=base.parents[2]
assets=repo/'Assets/03.Prefabs/Environment/HarborRevision'
def read(key):
    src=(assets/('Harbor_'+key+'_Wood.asset')).read_text()
    data=bytes.fromhex(re.search('_typelessdata: (.*)',src)[1])
    count=int(re.search('m_VertexCount: (.*)',src)[1])
    assert len(data)==56*count
    verts=[]
    for i in range(count):
        x,y,z=struct.unpack_from('<fff',data,56*i)
        verts.append(V((z*.69,y*.69,-x*.69)) if key.startswith('Mooring') else V((2.58+x*.62,-.64+y*.62,1.06+z*.62)))
    return verts

from math import sin,cos,tau
import bmesh
# Harbor.csx의 월드 좌표를 말뚝 기준으로 변환한 뒤 밧줄 접점을 찾는다.
post=read('Mooring_Trim')
base_ring=read('Mooring_Wall')
rail=read('FishingSkiff_Trim')
hull=read('FishingSkiff_Wall')
lip=max(p.y for p in base_ring)
radius=max(p.x for p in post)
x,_,z=min(hull,key=lambda p:(p-V((1.6,.012,.465))).length)
section=[p for p in rail if abs(p.z-z)<.014 and abs(p.x-x)<.06]
assert len(section)>=8 and .18<radius<.20
top=max(p.y for p in section)
bottom=min(p.y for p in section)
r=.023
# 말뚝 한쪽에서 내려온 짧은 여유분과 두 겹 감기
path=[]
for j in range(34):
    t=j/33
    a=tau*(2.0625*(1-t))
    path.append(V(((radius+.022)*sin(a),lip+.027+t*.105,(radius+.022)*cos(a))))
a=path[-1]
b=V((x-.039,top+.024,z-.044))
for j in range(1,17):
    t=j/16
    path.append(a.lerp(b,t)-V((0,.132*4*t*(1-t),0)))
# 뱃전 목재의 안쪽 밑으로 돌아 나오는 고리 두 겹
for i in range(2):
    for j,(dx,y) in enumerate([(.045,top+.024),(.072,top+.005),(.074,bottom),(.052,bottom-.018),(.018,bottom-.021),(-.054,bottom-.021),(-.074,bottom),(-.074,top+.002),(-.042,top+.024)]):
        path.append(V((x+dx,y,z-.044+.049*(i+(j+1)/9))))
path.extend([V((x+.054,top+.023,z+.07)),V((x+.088,top-.007,z+.085)),V((x+.103,bottom-.069,z+.1))])
# 6각 단면의 회전을 차례로 운반해 주름을 방지한다.
verts=[]; faces=[]; uv=[]
n=6
u=V((0,1,0))
d=0
for j,p in enumerate(path):
    t=(path[min(j+1,len(path)-1)]-path[max(0,j-1)]).normalized()
    u=(u-u.dot(t)*t).normalized()
    v=t.cross(u)
    prev=d
    if j: d+=(path[j]-path[j-1]).length
    for i in range(n):
        theta=tau*i/n+d*4
        X,Y,Z=p+r*(u*cos(theta)+v*sin(theta))
        verts.append((-X,-Z,Y))
        if j:
            k=j*n
            h=(i+1)%n
            faces.append((k+i-n,k+i,k+h,k+h-n))
            uv.extend([(prev*3,i/n*.42),(d*3,i/n*.42),(d*3,(i+1)/n*.42),(prev*3,(i+1)/n*.42)])
for k,ids in [(0,list(range(n))),(len(verts)-n,list(reversed(range(n))))]:
    faces.append([k+i for i in ids])
    uv.extend([(.5+.08*cos(tau*i/n),.5+.08*sin(tau*i/n)) for i in ids])
old=bpy.context.window.scene
sc=bpy.data.scenes.new('Mooring Review')
mesh=bpy.data.meshes.new('MooringLine')
mat=bpy.data.materials.new('LakeFlax')
ob=bpy.data.objects.new('MooringLine',mesh)
try:
    bpy.context.window.scene=sc
    sc.collection.objects.link(ob)
    mesh.from_pydata(verts,[],faces)
    assert not mesh.validate()
    for f in mesh.polygons: f.use_smooth=len(f.vertices)==4
    for loop,coord in zip(mesh.uv_layers.new().data,uv): loop.uv=coord
    mesh.materials.append(mat)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
    assert bm.calc_volume(signed=True)>0
    bm.free()
    ob.select_set(True)
    bpy.context.view_layer.update()
    result=dict(tris=len(mesh.loop_triangles),rail=[x,z,top,bottom],length=d,minimum=list(map(min,zip(*[(-a,c,-b) for a,b,c in verts]))),maximum=list(map(max,zip(*[(-a,c,-b) for a,b,c in verts]))))
    assert bpy.ops.export_scene.fbx(filepath=str(base/'MooringLine.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False)=={'FINISHED'}
finally:
    bpy.context.window.scene=old
    bpy.data.batch_remove(ids=[ob,mesh,mat,sc])
