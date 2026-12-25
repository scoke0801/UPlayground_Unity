# 중앙 성채 곡물 검량소. 비어 있는 Blender 배경 파일에서 실행한다.
import bpy, json
from math import pi,cos,sin,tau
from mathutils import Vector as V
from pathlib import Path
src=Path(bpy.data.filepath).resolve().parent
root=src.parents[1]
out=src/'export'
proof=root/'docs/work-status/evidence/citadel/supply'
s=bpy.context.scene
assert len(s.objects)==0
tex=bpy.data.images.load(str(out/'Supply.png'))
m=bpy.data.materials.new('Supply')
m.use_nodes=True
nt=m.node_tree
node=nt.nodes.new('ShaderNodeTexImage')
node.image=tex
bs=nt.nodes.get('Principled BSDF')
nt.links.new(node.outputs[0],bs.inputs[0])
bs.inputs['Roughness'].default_value=.61
report={}
def sweep(rings,mat,sm=False):
    n=len(rings[0])
    idx=len(v)
    for ring in rings:v.extend(ring)
    def face(ids,coords,smooth=False):
        f.append(ids)
        uv.append([((mat%2)*.5+.016+.468*u,(1-mat//2)*.5+.016+.468*w) for u,w in coords])
        shading.append(smooth)
    def cap(start,first):
        circ=[(0.5+.48*cos(tau*i/n),.5+.48*sin(tau*i/n)) for i in range(n)]
        ids=tuple(range(start,start+n))
        face(ids[::-1] if first else ids,circ[::-1] if first else circ)
    cap(idx,True)
    lengths=[0]
    for a,b in zip(rings,rings[1:]):lengths.append(lengths[-1]+max((x-y).length for x,y in zip(a,b)))
    per=[0]
    for i in range(n):per.append(per[-1]+max((r[i]-r[(i+1)%n]).length for r in rings))
    for j in range(len(rings)-1):
        a,b=[l/lengths[-1]*min(1,lengths[-1]/1.35) for l in lengths[j:j+2]]
        for i in range(n):
            c,d=[l/per[-1]*min(1,per[-1]/1.35) for l in per[i:i+2]]
            p=idx+j*n+i
            q=idx+j*n+(i+1)%n
            face((p,q,q+n,p+n),((a,c),(a,d),(b,d),(b,c)),sm)
    cap(idx+n*(len(rings)-1),False)
def beam(a,b,w,h=None,mat=0,n=0):
    a,b=V(a),V(b)
    t=(b-a).normalized()
    u=(V((0,0,1)) if abs(t.z)<.99 else V((0,1,0))).cross(t).normalized()
    d=t.cross(u)
    h=h or w
    if n: shape=[(cos(tau*i/n),sin(tau*i/n)) for i in range(n)]
    elif level: shape=[(-1,-1),(1,-1),(1,1),(-1,1)]
    else:shape=[(-.88,-1),(.88,-1),(1,-.88),(1,.88),(.88,1),(-.88,1),(-1,.88),(-1,-.88)]
    sweep([[point+u*(x*w/2)+d*(y*h/2) for x,y in shape] for point in (a,b)],mat,n>6)
def turn(x,y,profile,mat,n,wave=0):
    rings=[]
    for z,r in profile:
        ring=[]
        for i in range(n):
            a=tau*i/n
            rr=r*(1+wave*(sin(5*a+z*8)+.55*cos(8*a-z*7)))
            ring.append(V((x+cos(a)*rr,y+sin(a)*rr,z)))
        rings.append(ring)
    sweep(rings,mat,n>8)
for level in range(3):
    v,f,uv,shading=[],[],[],[]
    N=(24,12,8)[level]
    for row in range(4):
        for j in range(5):
            z=-.846+row*.209
            start=-2.24+.896*j
            beam((start,0,z),(start+.894,0,z),4.06,.21,1)
    for j in range(18):
        y=-1.955+j*.23
        beam((-2.29,y,-.057),(2.29,y,-.057),.229,.114)
    for x in [-2.12,-1.06,0,1.06,2.12]:
        beam((x,-1.87,0),(x,-1.87,.95),.11,.11)
        if not level:turn(x,-1.87,[(.95,.086),(.99,.086),(1.05,.045)],2,8)
    for z in (.24,.84):
        beam((-2.17,-1.87,z),(2.17,-1.87,z),.108,.104)
    if level<2:
        for i in range(-7,8):
            if i%4:beam((i*.265,-1.87,.28),(i*.265,-1.87,.8),.05,.05)
    for side in [-1,1]:
        x=1.8*side
        y=1.35*side
        for yy in [-1.35,1.35]:
            turn(x,yy,[(0,.26),(.19,.25),(.26,.225),(.30,.175)],1,8)
            turn(x,yy,[(.29,.159),(.42,.166),(2.39,.137),(2.69,.157)],0,N)
            if level<2:
                for z in (.39,2.37,2.60):turn(x,yy,[(z,.17),(z+.032,.17)],2,12)
                for dx,dy in [(-side,0),(0,1 if yy<0 else -1)]:
                    beam((x,yy,2.19),(x+.53*dx,yy+.53*dy,2.62),.13,.17)
                    if not level:beam((x,yy,2.12),(x+.53*dx,yy+.53*dy,2.55),.142,.025,2)
        beam((-2.16,y,2.62),(2.16,y,2.62),.23,.23)
        beam((x,-1.83,2.8),(x,1.83,2.8),.22,.2)
        beam((x,0,2.85),(x,0,3.91),.21,.24)
        for yy in [-1.35,1.35]:beam((x,yy,2.86),(x,0,3.85),.13,.16)
        beam((-2.4,y,2.95),(2.4,y,2.95),.2,.19)
    beam((-2.48,0,3.86),(2.48,0,3.86),.22,.24)
    beam((-1.8,0,2.78),(1.8,0,2.78),.22,.22)
    def roof(x,y):
        return 2.94+1.13*(1-abs(y)/2.25)**2+.22*(x/2.7)**6
    divisions=(8,5,3)[level]
    for side in (-1,1):
        ys=[side*2.16*i/divisions for i in range(divisions+1)]
        for j in range(-9,10,1 if not level else 3):
            x=j*.27
            for a,b in zip(ys,ys[1:]):
                beam((x,a,roof(x,a)-.129),(x,b,roof(x,b)-.129),.11,.15)
    ys=[2.16*j/divisions for j in range(-divisions,divisions+1)]
    for j in range(-9,9,1 if level<2 else 3):
        l=.285*j
        r=l+.285*(3 if level==2 else 1)
        sweep([[V((x,y,roof(x,y)+z)) for x,z in [(l,-.07),(l,0),(r,0),(r,-.07)]] for y in ys],1)
    if level<2:
        for j in range(-9,10):
            x=j*.285
            k=10 if not level else 6
            sweep([[V((x+.092*cos(i*tau/k),y,roof(x,y)+.086*sin(i*tau/k))) for i in range(k)] for y in reversed(ys)],1,True)
            if not level:
                for y in ys[1:-1]:
                    if abs(y)>.01:beam((x,y-.016,roof(x,y)),(x,y+.016,roof(x,y)),.192,None,1,10)
                for side in (-1,1):
                    z=roof(x,2.16)
                    beam((x,side*2.155,z),(x,side*2.19,z),.20,None,1,16)
                    beam((x,side*2.19,z),(x,side*2.198,z),.078,None,2,12)
    sweep([[V((x,.135*cos(i*tau/N),roof(x,0)+.10+.145*sin(i*tau/N))) for i in range(N)] for x in [j*.27 for j in range(-10,11)]],1,True)
    for x in [-1.12,1.12]:
        for y in [-.31,.31]:beam((x*1.05,y,0),(x,y,.77),.105,.105)
        beam((x,-.4,.715),(x,.4,.715),.13,.13)
    for y in [-.31,.31]:beam((-1.15,y,.615),(1.15,y,.615),.094,.14)
    for y in [-.32,-.106,.106,.32]:beam((-1.3,y,.812),(1.3,y,.812),.211,.076)
    if level<2:
        beam((0,0,2.7),(0,0,1.88),.026,None,2,8)
        beam((-.67,0,1.88),(.67,0,1.88),.045,.048,2)
        turn(0,0,[(1.77,.017),(1.87,.08),(2.01,.045)],2,N)
        for x in (-.59,.59):
            for i in range(3):
                a=tau*i/3
                beam((x,0,1.88),(x+.217*cos(a),.217*sin(a),1.23),.012,None,2,5)
            turn(x,0,[(1.125,.055),(1.135,.123),(1.17,.18),(1.22,.218),(1.235,.224),(1.234,.212),(1.18,.173),(1.15,.105),(1.141,.054)],2,N)
        for x,y in [(-.8,-.05),(-.42,.08),(.77,.04)]:
            turn(x,y,[(0,.129),(.049,.17),(.22,.186),(.38,.159),(.465,.058),(.51,.041),(.551,.087),(.569,.071)],3,N,.052)
            turn(x,y,[(.46,.065),(.5,.06)],0,10)
        for j in range(3):
            z=.87+j*.049
            beam((.89,.032,z),(1.23,.032,z),.265,.04,3)
            beam((.88,.032,z+.024),(1.24,.032,z+.024),.275,.009,1)
        for x in [-1.13,-.965]:
            turn(x,0,[(.85,.064),(.91,.064),(.95,.038),(.98,.026),(.991,.033)],2,N)
        for side in (-1,1):
            beam((0,-.1,.882),(.217*side,-.1,.863),.27,.022,3)
            if not level:
                for i in range(6):
                    x=side*(.036+i*.028)
                    beam((x,-.19,.895-abs(x)*.087),(x,-.001,.895-abs(x)*.087),.005,.005,1)
    mesh=bpy.data.meshes.new('WeighHouse_LOD'+str(level))
    mesh.from_pydata(v,[],f)
    assert not mesh.validate()
    mesh.materials.append(m)
    layer=mesh.uv_layers.new()
    for p,coords,smooth in zip(mesh.polygons,uv,shading):
        p.use_smooth=smooth
        for i,coord in zip(p.loop_indices,coords):layer.data[i].uv=coord
    ob=bpy.data.objects.new(mesh.name,mesh)
    s.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.update()
    report[mesh.name]=dict(tris=len(mesh.loop_triangles),size=list(ob.dimensions),vertices=len(mesh.vertices))
bpy.ops.export_scene.fbx(filepath=str(out/'WeighHouse.fbx'),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
for o in s.objects:o.hide_render=not o.name.endswith('0')
s.render.engine='CYCLES'
s.cycles.samples=5
s.render.resolution_percentage=100
s.render.resolution_x=1100
s.render.resolution_y=880
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.62,.69,.82)
bpy.ops.object.light_add(type='AREA',location=(1,-4,7))
light=bpy.context.object
light.data.energy=850
light.data.size=4
bpy.ops.object.light_add(type='AREA',location=(-2,4,2.6))
fill=bpy.context.object
fill.rotation_euler=(V((0,0,1.3))-fill.location).to_track_quat('-Z','Y').to_euler()
fill.data.energy=690
fill.data.size=3.2
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
for name,p,t in [('overview',(-6.5,12,5.1),(0,0,1.8)),('scales',(.66,4.1,1.84),(0,0,1.21))]:
    cam.location=p
    cam.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(proof/(name+'.png'))
    bpy.ops.render.render(write_still=True)
(src/'stats.json').write_text(json.dumps(report,indent=2))
print(report)
