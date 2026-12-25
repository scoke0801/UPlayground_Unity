# 중앙 성채의 기존 곡물창고를 같은 원점과 앞마당 한계 안에서 재건한다.
from pathlib import Path
import bpy, ast, math
from math import sin, cos, tau
from mathutils import Vector as V
src=Path(__file__).resolve().parent
root=src.parents[2]
proof=root/'docs/work-status/evidence/citadel/granary'
proof.mkdir(parents=True,exist_ok=True)
s=bpy.context.scene
assert not s.objects
parts=ast.parse((src.parent/'build.py').read_text(encoding='utf-8'))
exec(compile(ast.Module(body=[t for t in parts.body if isinstance(t,ast.FunctionDef) and t.name in ('sweep','turn','beam')],type_ignores=[]),'supply','exec'))
def material(name,image):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes=mat.node_tree
    tex=nodes.nodes.new('ShaderNodeTexImage')
    tex.image=bpy.data.images.load(str(image))
    nodes.links.new(tex.outputs[0],nodes.nodes.get('Principled BSDF').inputs[0])
    return mat
supply=material('Supply',src.parent/'export/Supply.png')
lime=material('Guild_Plaster',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png')
# 충돌체는 보행면과 막히는 면을 각각 독립된 폐곡면으로 만든다.
cv,cf=[],[]
def col(x,y,z,w,d,h,angle=0):
    k=len(cv)
    for dz in (-1,1):
        for dx,dy in ((-1,-1),(1,-1),(1,1),(-1,1)):
            cv.append((x+(dx*w*cos(angle)-dy*d*sin(angle))*.5,y+(dx*w*sin(angle)+dy*d*cos(angle))*.5,z+dz*h*.5))
    for face in [(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:
        cf.append([k+i for i in face])
def plank(x,y,z,w,d,h,mat=0):
    start=len(f)
    if w>=d:beam((x-w/2,y,z),(x+w/2,y,z),d,h,mat%4)
    else:beam((x,y-d/2,z),(x,y+d/2,z),w,h,mat%4)
    if mat==4:
        for i in range(start,len(f)):
            plaster.add(i)
            pts=[v[k] for k in f[i]]
            n=(pts[1]-pts[0]).cross(pts[2]-pts[0]).normalized()
            ref=V((0,0,1)) if abs(n.z)<.9 else V((1,0,0))
            u=ref.cross(n).normalized()
            uv[i]=[(p.dot(u)/1.9,p.dot(n.cross(u))/1.9) for p in pts]
def post(x,y,h):
    turn(x,y,[(0,.218),(.28,.212),(.36,.179),(.39,.152)],1,8)
    turn(x,y,[(.38,.148),(.58,.151),(h-.61,.126),(h,.143)],0,[16,10,8][level])
    if level<2:
        for z in [.52,h-.62]:
            turn(x,y,[(z,.154),(z+.041,.154)],1,12)
        for z in [h-.34,h-.19]:
            plank(x,y,z,.46,.42,.124)
            if not level:plank(x,y,z-.062,.45,.41,.018,2)
    if not level:col(x,y,h/2,.31,.31,h)
def floor(cx,cy,w,d):
    plank(cx,cy,-.28,w+.26,d+.26,.56,1)
    count=round(d/.245) if level<2 else 1
    for i in range(count):
        y=cy-d/2+(i+.5)*d/count
        start=len(uv)
        plank(cx,y,.04,w,d/count-.001,.08)
        for j in range(start,len(uv)):
            uv[j]=[(u if i%2 else .5-u,.508+(t-.5)*.64+(i%5)*.036) for u,t in uv[j]]
    if not level:
        col(cx,cy,-.24,w,d,.64)
        for i in range(round(w/.74)):
            plank(cx-w/2+(i+.5)*w/round(w/.74),cy-d/2-.075,-.26,w/round(w/.74)-.008,.158,.518,1)
def facade(cx,y,w,h,front):
    # 정면에는 문과 두 개의 통풍창, 뒷벽에는 환기창만 둔다.
    left=cx-w/2
    right=cx+w/2
    mid=1.22 if front else 0
    for side in (-1,1):
        a,b=sorted((cx+side*mid,cx+side*w/2))
        win=(a+b)/2
        for z0,z1 in [(.08,1.44),(2.69,h)]:
            plank(win,y,(z0+z1)*.5,b-a,.16,z1-z0,4)
        for u,t in [(a,win-.76),(win+.76,b)]:
            plank((u+t)/2,y,2.065,t-u,.16,1.25,4)
        for x in (win-.755,win+.755):
            beam((x,y,1.37),(x,y,2.74),.11,.244)
        for z in (1.44,2.69):
            plank(win,y,z,1.78,.32,.119)
        if level<2:
            for j in range(-5,6):
                beam((win+j*.13,y,1.49),(win+j*.13,y,2.65),.039,.08)
            for z in (1.73,2.4):plank(win,y-.039,z,1.46,.049,.048)
        for z in (.177,1.155,h-.38):plank(win,y,z,b-a,.23,.133)
        if level<2:
            count=round((b-a)/.2)
            for j in range(count):
                x=a+(j+.5)*(b-a)/count
                beam((x,y,.23),(x,y,1.11),(b-a)/count-.004,.19)
        if not level:col(win,y,h/2,b-a,.2,h)
    if front:
        plank(cx,y,(h+2.96)*.5,2.44,.165,h-2.96,4)
        plank(cx,y,3.035,3.11,.34,.24)
        # 글자를 읽지 않아도 창고의 용도가 보이도록 놋쇠 볏이삭을 단다.
        plank(cx,y-.141,3.764,1.814,.161,1.014,1)
        for sgn in (-1,1):
            plank(cx,y-.222,3.764+sgn*.49,1.921,.058,.074)
            beam((cx+.885*sgn,y-.222,3.25),(cx+.885*sgn,y-.222,4.282),.061,.066)
        if level<2:
            for a in (-.55,0,.55):
                def sign(u,v):
                    return V((cx+u*cos(a)+v*sin(a),y-.25,3.39+v*cos(a)-u*sin(a)))
                beam(sign(0,0),sign(0,.735),.024,None,2,6)
                for j in range(4):
                    for direction in (-1,1):
                        beam(sign(0,.24+.106*j),sign(.113*direction,.364+.106*j),.058,None,2,8)
            for side in (-1,1):
                plank(cx+.689*side,y-.241,3.767,.161,.037,.047,2)
        for x in [cx-1.225,cx+1.225]:post(x,y,h)
        if not level:col(cx,y,(h+2.91)/2,2.45,.22,h-2.91)
        for side in (-1,1):
            hinge=V((cx+1.227*side,y-.154,0))
            d=V((side*.46,-.8879,0)).normalized()
            n=V((-d.y,d.x,0))
            def pt(t,b,z):return hinge+t*d+b*n+V((0,0,z))
            boards=7 if level<2 else 1
            for j in range(boards):
                a=j*1.19/boards
                b=(j+1)*1.19/boards-.002
                sweep([[pt(t,offset,z) for t,offset in [(a,-.042),(b,-.042),(b,.042),(a,.042)]] for z in (.107,2.83)],0)
            for z in (.32,1.34,2.59):
                beam(pt(-.014,0,z),pt(1.196,0,z),.138,.125,1)
                if not level:
                    for t in [.078,.28,.93,1.12]:
                        beam(pt(t,-.08,z),pt(t,.08,z),.042,None,2,8)
                    turn(hinge.x,hinge.y,[(z-.12,.072),(z+.12,.072)],1,12)
            if not level:
                c=pt(.59,0,1.47)
                col(c.x,c.y,c.z,1.2,.138,2.73,math.atan2(d.y,d.x))
                for j in range(14):
                    a,b=j*tau/14,(j+1)*tau/14
                    beam(pt(1+.092*cos(a),-.094*side,1.25+.092*sin(a)),pt(1+.092*cos(b),-.094*side,1.25+.092*sin(b)),.018,None,2,6)
                beam(pt(1,0,1.34),pt(1,-.112*side,1.34),.032,None,2,8)
def roof(cx,cy,hw,hd,base,rise):
    # 끝으로 갈수록 처마를 들어 올리고 기와 이음과 막새를 형상으로 만든다.
    def z(x,y):return base+rise*(1-abs(y)/hd)**1.65+.285*(x/hw)**6
    steps=(8,5,3)[level]
    ys=[i*hd/steps for i in range(-steps,steps+1)]
    columns=round(hw/.135)
    for j in range(columns):
        a=-hw+2*hw*j/columns
        b=-hw+2*hw*(j+1)/columns
        sweep([[V((cx+x,cy+y,z(x,y)+dz)) for x,dz in [(a,-.145),(a,0),(b,0),(b,-.145)]] for y in ys],1)
        if j%2==0 and level<2:
            for y1,y2 in zip(ys,ys[1:]):
                beam((cx+a,cy+y1,z(a,y1)-.18),(cx+a,cy+y2,z(a,y2)-.18),.117,.134)
    if level<2:
        for i in range(columns+1):
            x=-hw+2*hw*i/columns
            n=10 if not level else 6
            sweep([[V((cx+x+.087*cos(k*tau/n),cy+y,z(x,y)+.083*sin(k*tau/n))) for k in range(n)] for y in reversed(ys)],1,True)
            if not level:
                for y in (-hd,hd):
                    end=cy+1.009*y
                    beam((cx+x,cy+y,z(x,y)),(cx+x,end,z(x,y)),.197,None,1,14)
                    beam((cx+x,end,z(x,y)),(cx+x,cy+y*1.012,z(x,y)),.087,None,2,10)
                for y in ys[2:-1:2]:
                    if abs(y)>.01:beam((cx+x,cy+y-.014,z(x,y)),(cx+x,cy+y+.014,z(x,y)),.186,None,1,8)
    xs=[hw*j/10 for j in range(-10,11)]
    sweep([[V((cx+x,cy+.168*cos(i*tau/12),z(x,0)+.096+.168*sin(i*tau/12))) for i in range(12)] for x in xs],1,True)
    for side in (-1,1):
        for a,b in zip(xs,xs[1:]):
            beam((cx+a,cy+side*(hd-.14),z(a,hd)-.153),(cx+b,cy+side*(hd-.14),z(b,hd)-.153),.143,.197)
        for y1,y2 in zip(ys,ys[1:]):
            x=hw*side
            beam((cx+x,cy+y1,z(x,y1)-.11),(cx+x,cy+y2,z(x,y2)-.11),.181,.191)
    if not level:col(cx,cy,base-.04,hw*2,hd*2,.31)
def house(cx,cy,w,d,h,hw,hd,rise,open_bay=False):
    floor(cx,cy,w,d)
    front=cy-d/2
    back=cy+d/2
    if not open_bay:
        facade(cx,front,w,h,True)
        facade(cx,back,w,h,False)
    else:
        plank(cx,back,h/2,w,.16,h,4)
        if not level:col(cx,back,h/2,w,.18,h)
    for side in (-1,1):
        x=cx+side*w/2
        for y in [front,cy,back]:post(x,y,h+.15 if y!=cy else h+rise-.15)
        plank(x,cy,h/2,.162,d,h,4)
        if not level:col(x,cy,h/2,.2,d,h)
        for z in (.32,1.17,h-.31):plank(x,cy,z,.23,d,.168)
        for y in [front,back]:
            if level<2:
                dy=1 if y==front else -1
                beam((x,y,h-.86),(x-side*.67,y,h-.22),.135,.166)
                beam((x,y,h-.86),(x,y+.69*dy,h-.22),.135,.166)
        # 박공의 폭별로 실제 경사에 맞춘 널벽을 덧댄다.
        count=round(d/.17)
        for j in range(count):
            y=-d/2+(j+.5)*d/count
            top=h+.195+rise*(1-abs(y)/hd)**1.65
            beam((x,cy+y,h-.25),(x,cy+y,top),.175,d/count)
        plank(cx,cy+side*d/2,h-.077,w+.57,.32,.224)
        plank(cx,cy+side*d/2,h+.087,w+.88,.276,.155)
        if level<2:
            for i in range(-3,4):
                x=cx+w*i/8
                plank(x,cy+side*d/2,h+.03,.125,.75,.193)
    for j in [-1,0,1]:
        x=cx+j*w*.44
        plank(x,cy,h-.17,.24,d+.34,.23)
        beam((x,cy,h-.18),(x,cy,h+rise-.026),.193,.187)
        for side in (-1,1):
            beam((x,cy+side*d*.395,h-.135),(x,cy,h+rise-.12),.156,.158)
    plank(cx,cy,h+rise-.055,w+.4,.247,.216)
    roof(cx,cy,hw,hd,h+.192,rise)
def pallet(x,y,w,d,rows,cols):
    for side in (-1,1):
        plank(x+side*(w*.43),y,.158,.122,d-.093,.156)
    plank(x,y,.158,.12,d-.093,.156)
    for j in range(6):
        plank(x,y+d*((j+.5)/6-.5),.27,w,d/6-.009,.068)
    if level<2:
        for i in range(rows):
            for j in range(cols):
                a=x+w*((j+.5)/cols-.5)
                b=y+d*((i+.5)/rows-.5)
                r=min(d/rows,w/cols)*.419
                h=(.91+.078*sin(3*x+5*i+j))*(r/.312)
                n=20 if not level else 10
                turn(a,b,[(.304+h*z,r*t) for z,t in [(0,.68),(.058,.86),(.19,.987),(.42,1),(.63,.847),(.724,.636),(.814,.227),(.852,.204),(.934,.395),(.981,.288),(.968,.116)]],3,n,.056)
                turn(a,b,[(.304+h*.798,r*.331),(.304+h*.849,r*.272)],0,10)
                if not level:
                    turn(a,b,[(.304+h*.815,r*.329),(.304+h*.827,r*.32)],2,10)
                    beam((a,b-r*.24,.304+h*.821),(a+r*.28,b-r*.74,.304+h*.69),.016,None,0,6)
    if not level:col(x,y,.632,w,d,1.104)
def bins():
    for i in range(3):
        x=-5.23+i*2.414
        y=3.343
        for j in range(5):
            z=.18+j*.193
            for side in [-1,1]:
                plank(x,y+.492*side,z,2.229,.081,.187)
                plank(x+1.085*side,y,z,.076,.91,.187)
        for offset in [-1.081,0,1.081]:
            beam((x+offset,y-.551,.08),(x+offset,y-.551,1.108),.079,.085,1)
        if not level:
            col(x,y,.638,2.242,1.113,1.116)
            # 곡물을 쌓아 둔 칸은 낮은 둔덕과 낟알로 표면을 구분한다.
            start=len(f)
            shift=(i-1)*.247
            amount=(.86,1,.72)[i]
            sweep([[V((x+rx*cos(k*tau/24)+shift*(1-rx),y+ry*sin(k*tau/24),.821+(z-.821)*amount+.012*sin(k*4))) for k in range(24)] for rx,ry,z in [(1,.42,.82),(.91,.376,1.02),(.62,.31,1.116),(.19,.103,1.218)]],2,False)
            for j in range(start,len(f)):
                uv[j]=[(.25+(v[k].x-x)*.228,.25+(v[k].y-y)*.228) for k in f[j]]
            for j in range(70):
                a=j*2.39996
                t=(j/69)**.5
                r=.62*t
                p=V((x+r*cos(a)+shift*(1-r),y+.309*t*sin(a),.821+(.397-.101*max(0,(r-.19)/.43))*amount))
                beam(p,p+V((.034*cos(3*a),.033*sin(3*a),.009)),.015,None,3,5)
def save(name,verts,faces,visible=True,only_lime=None):
    indices=range(len(faces))
    if only_lime is not None:
        indices=[i for i in indices if (i in plaster)==only_lime]
        used=sorted({k for i in indices for k in faces[i]})
        remap={old:new for new,old in enumerate(used)}
        verts=[verts[k] for k in used]
        faces=[[remap[k] for k in faces[i]] for i in indices]
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    assert not mesh.validate()
    if visible:
        if only_lime is not True:mesh.materials.append(supply)
        if only_lime is not False:mesh.materials.append(lime)
        layer=mesh.uv_layers.new()
        for p,source in zip(mesh.polygons,indices):
            p.use_smooth=shading[source]
            p.material_index=int(only_lime is None and source in plaster)
            for i,coord in zip(p.loop_indices,uv[source]):layer.data[i].uv=coord
    ob=bpy.data.objects.new(mesh.name,mesh)
    s.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.update()
    print(ob.name,len(mesh.loop_triangles),list(ob.dimensions))
for level in range(3):
    v,f,uv,shading,plaster=[],[],[],[],set()
    house(-2.81,1.15,7.6,6,4.83,4.343,3.532,1.56)
    house(3.65,1.1,4.18,5,2.85,2.359,3,.97,True)
    if level<2:
        bins()
        # 하역채는 짐을 벽 쪽 한 줄로 붙여 받침 사이에 2m를 남긴다.
        for args in [(-5.65,.57,1.45,2.2,3,2),(-.076,-.058,1.52,1.47,2,2),(.031,1.543,1.398,1.32,2,2),
                     (2.23,1.768,.84,2.645,4,1),(5.07,2.26,.84,1.38,2,1),(5.07,-.429,.84,1.303,2,1)]:
            pallet(*args)
    save('VIS_Granary_LOD'+str(level),v,f,only_lime=False)
    save('Lime_Granary_LOD'+str(level),v,f,only_lime=True)
save('COL_Granary',cv,cf,False)
marker=bpy.data.objects.new('Entry',None)
s.collection.objects.link(marker)
marker.location=(-2.81,-2.10,.02)
marker.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(src/'Granary.fbx'),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
import sys
if '--fbx-only' in sys.argv:
    sys.exit(0)
for ob in s.objects:ob.hide_render=not ob.name.endswith('0')
s.render.engine='CYCLES'
s.cycles.samples=5
s.render.resolution_percentage=100
s.render.resolution_x=1050
s.render.resolution_y=720
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.65,.75,.87)
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.84,-.43,.18)
sun.data.energy=2.2
for point,energy in [((-2,-5,4),450),((-2.81,0,3.6),228),((3.65,.74,2.49),121)]:
    bpy.ops.object.light_add(type='POINT',location=point)
    light=bpy.context.object
    light.data.energy=energy
    light.data.shadow_soft_size=1.3
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
for name,p,t,lens in [('front',(-4.8,-17,3.45),(-.45,.2,2.96),36),('door',(-3.12,-6.65,1.72),(-2.86,-1,1.74),32),('aisle',(-2.47,-1.47,1.69),(-3.38,3.55,1.19),22),('load',(3.46,-5.14,1.57),(3.67,-.4,1.52),31)]:
    cam.location=p
    cam.data.lens=lens
    cam.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(proof/(name+'.png'))
    bpy.ops.render.render(write_still=True)
