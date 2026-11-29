"""전망실 지도대 저작. Blender에서 프로젝트 루트 Path를 root로 전달한다."""
import bpy
import math
import numpy as np
from pathlib import Path
from mathutils import Vector

out = root / 'Tools/RiverBasinWorld/Source/LookoutMapTable'
paper_path = out / 'SurveyPaper_ImageGen.png'
world_dir = root / 'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34'
height = np.fromfile(world_dir / 'Production/Height.bytes', dtype='<u2').reshape(4097,4097)
scene = bpy.data.scenes.new('Lookout map table workshop')
old_scene = bpy.context.window.scene
bpy.context.window.scene = scene
scene.unit_settings.system = 'METRIC'

def sample_image(path, n):
    im = bpy.data.images.load(str(path), check_existing=False)
    im.colorspace_settings.name = 'Non-Color'
    im.scale(n,n)
    px = np.empty(n*n*4, dtype=np.float32)
    im.pixels.foreach_get(px)
    bpy.data.images.remove(im)
    return px.reshape(n,n,4)[:,:,:3]

n = 1024
src = sample_image(root / 'Assets/10.Datas/Map/RiverBasin4km/Minimap.png', n)
paper = sample_image(paper_path,n).mean(2)
axis = np.rint(np.linspace(0,4096,n)).astype(int)
h = height[np.ix_(axis,axis)].astype(float) / 65535 * 384 - 32
water = np.clip((src[:,:,2]-src[:,:,0]-.11)*10,0,1)*np.clip((src[:,:,2]-src[:,:,1]+.015)*9,0,1)
ygrad,xgrad = np.gradient(h)
hill = np.clip((ygrad*.46-xgrad*.78)/7,-.55,.55)
val = src.mean(2)
land = np.stack((.75+.10*val,.63+.12*val,.43+.12*val),axis=-1)
land += hill[:,:,None]*.16
distance = np.abs((h+6)%12-6)
ink = np.clip(1-distance/(.3+np.clip(np.hypot(xgrad,ygrad),.1,3)*.42),0,1)
land *= 1-ink[:,:,None]*.29
col = land*(1-water[:,:,None])+np.array([.20,.46,.46])*water[:,:,None]
# 원화의 고주파 종이 결과 약한 얼룩만 채택해 하천과 지형 형상을 보존한다.
blur = sum(np.roll(np.roll(paper,dy,0),dx,1) for dy in (-6,0,6) for dx in (-6,0,6))/9
col *= (1+np.clip(paper-blur,-.2,.2)*.58+np.clip(blur-paper.mean(),-.3,.3)*.13)[:,:,None]
img = bpy.data.images.new('RiverBasinSurveyChart',width=n,height=n,alpha=False)
img.colorspace_settings.name='Non-Color'
img.pixels.foreach_set(np.dstack((np.clip(col,0,1),np.ones((n,n)))).astype('f').ravel())
img.filepath_raw=str(out/'RiverBasinSurveyChart.png')
img.file_format='PNG'
img.save()
img.colorspace_settings.name='sRGB'
img.pack()

materials=[]
def material(name,rgb,metal=0,rough=.52):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*rgb,1)
    b.inputs['Metallic'].default_value=metal
    b.inputs['Roughness'].default_value=rough
    m.diffuse_color=(*rgb,1)
    materials.append(m)
    return len(materials)-1

wood=material('Lookout_CourtWood',(.19,.055,.028))
dark=material('Lookout_BlackLacquer',(.036,.019,.014),0,.36)
brass=material('Lookout_AntiqueBrass',(.50,.27,.082),.62,.4)
jade=material('Lookout_Jade',(.05,.25,.19),.1,.35)
chart=material('Lookout_SurveyChart',(1,1,1),0,.85)
mat=materials[chart]
tex=mat.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=img
mat.node_tree.links.new(tex.outputs['Color'],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
V=[]; F=[]; M=[]; U=[]
def face(indices,mat,uv=None):
    F.append(indices); M.append(mat); U.append(uv)
def profile(rings,mat):
    base=len(V); count=len(rings[0])
    for ring in rings: V.extend(ring)
    face(list(reversed(range(base,base+count))),mat)
    for j in range(len(rings)-1):
        for k in range(count):
            a=base+j*count+k; b=base+j*count+(k+1)%count
            face((a,b,b+count,a+count),mat)
    a=base+(len(rings)-1)*count
    face(list(range(a,a+count)),mat)
def rect(x,y,z,w,d,r):
    r=min(w/2,d/2,r)
    return [(x+sx*w/2+dx,y+sy*d/2+dy,z) for sx,sy,dx,dy in
      [(-1,-1,r,0),(1,-1,-r,0),(1,-1,0,r),(1,1,0,-r),(1,1,-r,0),(-1,1,r,0),(-1,1,0,-r),(-1,-1,0,r)]]
def rail(x,y,levels,mat):
    profile([rect(x+ox,y+oy,z,w,d,r) for z,w,d,r,ox,oy in levels],mat)
def block(x,y,z,w,d,t,mat,r=.007):
    b=min(.004,t*.18,w*.12,d*.12)
    rail(x,y,[(z,w-b,d-b,r,0,0),(z+b,w,d,r,0,0),(z+t-b,w,d,r,0,0),(z+t,w-b,d-b,r,0,0)],mat)
def turned(x,y,levels,mat,n=32):
    profile([[(x+r*math.cos(k*math.tau/n),y+r*math.sin(k*math.tau/n),z) for k in range(n)] for z,r in levels],mat)
def bar(p,q,rad,mat,n=8):
    a,b=Vector(p),Vector(q)
    f=(b-a).normalized()
    u=f.orthogonal().normalized()*rad
    v=f.cross(u)
    profile([[tuple(c+u*math.cos(k*math.tau/n)+v*math.sin(k*math.tau/n)) for k in range(n)] for c in (a,b)],mat)

# 다리의 굽, 족대와 어깨를 서로 다른 단면으로 깎고, 가로대는 다리에 물린다.
for sx in (-1,1):
    for sy in (-1,1):
        x,y=sx*.67,sy*.35
        levels=[(0,.114,.104,.015,.017*sx,.013*sy),(.018,.124,.112,.018,.017*sx,.013*sy),(.055,.123,.11,.018,.016*sx,.013*sy),(.078,.085,.083,.011,.006*sx,.005*sy),(.15,.071,.075,.011,0,0),(.43,.081,.084,.012,-.014*sx,-.013*sy),(.68,.094,.098,.015,-.008*sx,-.006*sy),(.735,.123,.125,.015,0,0),(.81,.117,.119,.015,0,0),(.88,.102,.102,.01,0,0)]
        rail(x,y,levels,wood)
        block(x+.017*sx,y+.013*sy,.023,.125,.115,.012,brass)
        block(x,y,.741,.124,.126,.012,brass)
    block(sx*.67,0,.245,.047,.70,.043,wood)
for sy in (-1,1):
    block(0,sy*.35,.265,1.34,.045,.043,wood)
    block(0,sy*.35,.753,1.36,.056,.103,wood)
    block(0,sy*.38,.78,1.29,.007,.009,brass,.002)
for sx in (-1,1):
    block(sx*.67,0,.753,.055,.70,.103,wood)
for z,w,d,t,m in [(.837,1.52,.87,.036,dark),(.868,1.57,.92,.025,wood),(.893,1.588,.934,.009,brass),(.902,1.64,.98,.035,wood),(.937,1.608,.948,.014,dark),(.951,1.58,.93,.012,wood)]:
    block(0,0,z,w,d,t,m,.023)

# 지도는 정사각 투영을 유지하고 좌우에 문방구와 방위반을 놓는다.
cx=-.062
sz=.81
for s in (-1,1):
    block(cx,s*(sz/2+.007),.963,sz+.033,.014,.014,brass,.003)
    block(cx+s*(sz/2+.007),0,.963,.014,sz,.014,brass,.003)
g=65
base=len(V)
for j in range(g):
    for i in range(g):
        u,v=i/(g-1),j/(g-1)
        z=.966+np.clip((h[round(v*(n-1)),round(u*(n-1))]+30)/370,0,1)*.047
        V.append((cx+(u-.5)*sz,(v-.5)*sz,z))
for j in range(g-1):
    for i in range(g-1):
        k=base+j*g+i
        face((k,k+1,k+g+1,k+g),chart,[(i/(g-1),j/(g-1)),((i+1)/(g-1),j/(g-1)),((i+1)/(g-1),(j+1)/(g-1)),(i/(g-1),(j+1)/(g-1))])
# 방위반의 중첩 선반, 방위 눈금과 비취 나침반 바늘.
dx,dy=.545,.018
turned(dx,dy,[(.962,.139),(.97,.148),(.985,.146),(.992,.137)],brass,64)
turned(dx,dy,[(.991,.132),(.997,.132)],dark,64)
for k in range(32):
    a=k*math.tau/32
    r=.095 if k%4==0 else .113
    bar((dx+r*math.cos(a),dy+r*math.sin(a),.998),(dx+.123*math.cos(a),dy+.123*math.sin(a),.998),.0026,brass)
for k,m in [(0,jade),(1,brass)]:
    s=1-2*k
    a=len(V)
    V.extend([(dx-.018,dy,1.002),(dx+.018,dy,1.002),(dx,dy+s*.104,1.003),(dx,dy,1.016)])
    for idx in [(0,1,2),(0,2,3),(2,1,3),(1,0,3)]: face(tuple(a+i for i in (idx if s==1 else idx[::-1])),m)
turned(dx,dy,[(1.009,.014),(1.019,.009)],brass)
# 좌측에 꽂아 둔 옥 장식 청동 추 세 개. 받침에는 각각의 자리가 파여 있다.
block(-.61,.005,.962,.184,.62,.019,dark)
for y,top in [(-.195,1.049),(.005,1.061),(.205,1.076)]:
    turned(-.61,y,[(.979,.056),(.985,.059),(.989,.052),(.997,.052),(1.001,.035)],brass)
    turned(-.61,y,[(1.0,.034),(1.012,.034),(top-.016,.019),(top-.010,.024),(top-.002,.017),(top,.009)],jade,16)
# 두 면의 모서리를 덮는 금속 판, 핀, 방위 눈금의 길고 짧은 간격.
for sx in (-1,1):
    for sy in (-1,1):
        block(sx*.703,sy*.423,.963,.13,.038,.006,brass)
        block(sx*.75,sy*.3565,.963,.035,.095,.006,brass)
        for x,y in [(sx*.666,sy*.423),(sx*.75,sy*.33)]:
            turned(x,y,[(.968,.006),(.973,.0045)],dark,12)
for k in range(31):
    x=cx+(k-15)*.025
    block(x,-.438,.963,.002,.016 if k%5==0 else .008,.002,brass,.0004)

mesh=bpy.data.meshes.new('LookoutMapTable')
mesh.from_pydata(V,[],F)
mesh.update()
obj=bpy.data.objects.new('LookoutMapTable',mesh)
scene.collection.objects.link(obj)
for m in materials: mesh.materials.append(m)
uv=mesh.uv_layers.new(name='UVMap')
for p,m,coords in zip(mesh.polygons,M,U):
    p.material_index=m
    for j,li in enumerate(p.loop_indices):
        pos=mesh.vertices[mesh.loops[li].vertex_index].co
        uv.data[li].uv=coords[j] if coords else ((pos.x+pos.y)*.8,pos.z) if abs(p.normal.z)<.6 else (pos.x,pos.y)
    if m==chart: p.use_smooth=True
bpy.context.view_layer.objects.active=obj
obj.select_set(True)
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(out/'LookoutMapTable.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
bpy.data.libraries.write(str(out/'LookoutMapTable.blend'),{scene},fake_user=True,compress=True)
bpy.context.window.scene=old_scene
