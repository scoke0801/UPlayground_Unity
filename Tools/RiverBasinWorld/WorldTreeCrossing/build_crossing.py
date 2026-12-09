"""세계수 수문길. Blender 백그라운드의 독립 씬에서만 실행한다."""
import bpy
import math
import random
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi

ROOT = Path(__file__).resolve().parent
previous_scene = bpy.context.scene
scene = bpy.data.scenes.new('WorldTreeCrossing_Production')
bpy.context.window.scene = scene
scene.unit_settings.system = 'METRIC'
random.seed(35)

def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*color, 1)
    shader.inputs['Roughness'].default_value = .78
    return mat

bark = material('WorldTreeBark', (.29,.16,.085))
image = bpy.data.images.load(str(ROOT/'WorldTreeBark.png'))
image.pack()
tex = bark.node_tree.nodes.new('ShaderNodeTexImage')
tex.image = image
bark.node_tree.links.new(tex.outputs['Color'], bark.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
wood = material('HoneyOak', (.33,.155,.063))
endwood = material('GoldenTimberTrim', (.49,.275,.10))
iron = material('ForgedIron', (.072,.088,.082))
stone = [material('SlateMasonry'+str(i), c) for i,c in enumerate([(.32,.33,.28),(.40,.38,.31),(.26,.29,.26)])]
tile = [material('VerdigrisShingle'+str(i), c) for i,c in enumerate([(.048,.22,.215),(.09,.30,.27),(.036,.15,.17)])]
cloth = material('SaffronPennant', (.99,.55,.017))
rope = material('HempRope', (.46,.32,.16))

def select(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj

def block(name, loc, size, mat, bevel=.04):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    ob=bpy.context.object
    ob.name=name
    ob.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.data.materials.append(mat)
    if bevel:
        mod=ob.modifiers.new('모서리','BEVEL')
        mod.width=bevel
        mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return ob

def beam(name,a,b,width,depth,mat):
    a,b=Vector(a),Vector(b)
    ob=block(name,(a+b)/2,(width,depth,(b-a).length),mat,.025)
    ob.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    return ob

def mesh(name,verts,faces,mat,uv=None):
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.update()
    ob=bpy.data.objects.new(name,data)
    scene.collection.objects.link(ob)
    data.materials.append(mat)
    layer=data.uv_layers.new(name='UVMap')
    for poly in data.polygons:
        for j,k in enumerate(poly.loop_indices):
            v=data.vertices[data.loops[k].vertex_index].co
            layer.data[k].uv = uv[poly.index][j] if uv else (v.x+v.y*.3,v.z+v.y*.2)
    return ob

def group(name,items):
    select(items[0])
    for ob in items: ob.select_set(True)
    bpy.ops.object.join()
    ob=bpy.context.object
    ob.name=name
    scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    return ob

def export(name,items):
    select(items[0])
    for ob in items: ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ROOT/(name+'.fbx')),use_selection=True,
        apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',
        bake_space_transform=True,bake_anim=False,path_mode='RELATIVE')

# 경로 좌표는 블렌더의 (동, 북, 높이) 순서, 폭은 상단 유효 폭이다.
main=[(7,-6,.05,3.3),(5.5,-2,1,3.15),(3.9,1.5,2.6,3.2),(4,6,4.4,3.25),(5.6,11,6.2,3.55),(6.8,15,6.8,3.05),(6.2,19,6.8,3.1),(5,22.1,6.8,3.15),(2.7,25.5,6.7,3.25),(-.7,29,6.6,3.35),(-1.6,39,6.6,3.15),(-.5,47,6.4,3.25),(1,49,6.4,3.5)]
short=[(3.4,13.4,5.35,2.45),(3.2,15,5.35,2.55),(3.65,18,6.30,2.55),(3.70,19.25,6.77,2.5),(3.8,21,6.80,2.5),(4.65,22.65,6.79,2.55)]

def bough(name,controls):
    controls=[Vector(p) for p in controls]
    samples=[]
    for i in range(len(controls)-1):
        a,b,c,d=[controls[max(0,min(j,len(controls)-1))] for j in (i-1,i,i+1,i+2)]
        n=max(4,round((c-b).length*2.5))
        for j in range(n):
            t=j/n
            samples.append(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
    samples.append(controls[-1])
    verts=[]; faces=[]; uvs=[]; walk=[]; wf=[]
    perimeter=36
    distance=0
    for i,p in enumerate(samples):
        if i: distance+=(p-samples[i-1]).length
        delta=samples[min(i+1,len(samples)-1)]-samples[max(i-1,0)]
        side=Vector((delta.y,-delta.x)).normalized()
        for j in range(perimeter):
            a=2*pi*j/perimeter
            h=cos(a)
            width=p.w*.63*(1+.030*sin(distance*.59+sin(a)*3)+.020*cos(7*a+distance*.16))
            # 넓은 등면과 깊이 파인 종방향 능선.
            lat=width*sin(a)
            depth=(1.75 if name=='CrownBough' else .88)*(1+.14*sin(distance*.26))
            z=p.z-(max(0,1-h)**2)*depth*.49 + .055*sin(12*a+distance*.32)*(1-h)
            verts.append((p.x+side.x*lat,p.y+side.y*lat,z))
        for frac in (-.5,0,.5):
            walk.append((p.x+side.x*frac*p.w,p.y+side.y*frac*p.w,p.z-abs(frac)*.13))
        if i:
            for j in range(perimeter):
                k=(j+1)%perimeter
                q=(i-1)*perimeter
                faces.append((q+j,q+k,q+perimeter+k,q+perimeter+j))
                v=distance/4
                old=v-(p-samples[i-1]).length/4
                uvs.append([(j/perimeter*2,old),((j+1)/perimeter*2,old),((j+1)/perimeter*2,v),(j/perimeter*2,v)])
            q=(i-1)*3
            for j in (0,1): wf.append((q+j,q+j+1,q+3+j+1,q+3+j))
    for ring,reverse in [(0,True),(len(samples)-1,False)]:
        ids=list(range(perimeter))
        if reverse: ids.reverse()
        faces.append(tuple(ring*perimeter+j for j in ids))
        uvs.append([(.5+.5*sin(2*pi*j/perimeter),.5+.5*cos(2*pi*j/perimeter)) for j in ids])
    ob=mesh(name,verts,faces,bark,uvs)
    for poly in ob.data.polygons: poly.use_smooth=True
    return ob,mesh('Walk_'+name,walk,wf,wood)

big,walk1=bough('CrownBough',main)
small,walk2=bough('DropShelf',short)
# 줄기에 파고드는 부채꼴 판근과 협곡에서 갈라져 올라오는 곁가지.
def spur(controls):
    controls=[Vector(p) for p in controls]
    points=[]
    for i in range(len(controls)-1):
        a,b,c,d=[controls[max(0,min(k,len(controls)-1))] for k in (i-1,i,i+1,i+2)]
        for j in range(9):
            t=j/9
            points.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
    points.append(controls[-1])
    verts=[]; faces=[]; uvs=[]; dist=0
    for i,p in enumerate(points):
        center=p.to_3d()
        direction=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).to_3d().normalized()
        side=direction.cross(Vector((0,0,1))).normalized()
        up=side.cross(direction)
        if i: dist+=(center-points[i-1].to_3d()).length
        n=20
        for j in range(n):
            a=2*pi*j/n
            r=max(.018,p.w)*(1+.095*sin(5*a+dist*.3)+.045*cos(3*a-dist*.21))
            verts.append(center+side*(r*sin(a))+up*(r*cos(a)*.83))
            if i:
                q=(i-1)*n; k=(j+1)%n
                faces.append((q+j,q+k,q+n+k,q+n+j))
                v=dist/3
                w=v-(center-points[i-1].to_3d()).length/3
                uvs.append([(j/n,w),((j+1)/n,w),((j+1)/n,v),(j/n,v)])
    ob=mesh('판근과 곁가지',verts,faces,bark,uvs)
    for poly in ob.data.polygons: poly.use_smooth=True
    return ob

spurs=[spur(coords) for coords in [
    [(4,4,2.2,1.7),(2.2,2.6,1.25,1.4),(.6,.1,.1,1.22),(-1,-3,-.85,.6),(-2.8,-6,-1,.04)],
    [(5.4,9,4.1,1.4),(3.4,7.3,3.3,1.45),(1,4,2,1.2),(-.9,2,.9,.76),(-2,.1,-.4,.04)],
    [(4.7,23.1,4.65,1.35),(1,25,3.65,1.2),(-3.3,26,3.05,.86),(-4.7,28.7,3.15,.51),(-5.6,31.5,4,.2),(-5.7,32.5,4.75,.03)],
    [(-3.2,26,3.05,.66),(-4.8,26.4,2.65,.45),(-6.4,27.4,2.9,.24),(-7.55,28.9,3.5,.035)],
    [(-1.3,32,4.35,1.35),(.35,34.3,3.72,.96),(2.4,36.3,3.25,.71),(3.8,37.5,3.47,.42),(5.05,39.8,4.55,.065)],
    [(2.4,36.3,3.25,.49),(3.5,35.9,3.1,.26),(5.2,36.1,3.37,.04)],
    [(-.75,42,4.7,1.1),(-2.7,44.3,4,.83),(-3.5,47.1,4.1,.49),(-3.05,49.7,4.65,.23),(-1.65,51,5.2,.035)]
]]
big=group('CrownBough',[big]+spurs)
export('WorldTreeRoute',[big,small])
export('WorldTreeWalk',[walk1,walk2])
walk1.hide_render=walk2.hide_render=True

# 독립 수문 작업장. 남쪽 진입면과 작업판 사이를 비운다.
parts=[]
for level in range(3):
    for row in range(4):
        for col in range(5):
            x=(col-2)*1.05+(.13 if row%2 else -.13)
            y=(row-1.5)*1.17
            parts.append(block('기단',(x,y,-.24-level*.45),(1.05,1.17,.47),random.choice(stone),.064))
for x in (-1.72,1.72):
    for y in (-1.44,1.44):
        parts.append(block('주춧돌',(x,y,.22),(.56,.56,.44),stone[0]))
        parts.append(block('기둥',(x,y,1.62),(.24,.25,2.55),wood))
        for sign in (-1,1):
            parts.append(beam('공포',(x,y,2.25),(x+sign*.42,y,2.8),.13,.15,endwood))
for y in (-1.52,1.52):
    parts.append(block('보',(0,y,2.83),(4.6,.23,.25),endwood))
for side in (-1,1):
    def roof(x):
        return 4.25-1.40*sin(x/2.45*pi*.55)+.19*(x/2.45)**5
    for row in range(6):
        u=row*2.45/6; v=(row+1)*2.45/6
        for col in range(9):
            y=(col-4)*.46
            ob=block('청록 기와',(side*(u+v)/2,y,(roof(u)+roof(v))/2),(((v-u)**2+(roof(u)-roof(v))**2)**.5+.08,.475,.105),random.choice(tile),.027)
            ob.rotation_euler.y=-math.atan2(roof(v)-roof(u),side*(v-u)) if side==1 else math.atan2(roof(v)-roof(u),v-u)
            parts.append(ob)
        for y in (-2.11,2.11):
            parts.append(beam('처마 테두리',(side*u,y,roof(u)+.015),(side*v,y,roof(v)+.015),.16,.15,endwood))
parts.append(beam('용마루',(0,-2.22,4.28),(0,2.22,4.28),.18,.17,endwood))
parts.append(beam('깃대',(1.7,.8,2),(1.7,.8,6.25),.10,.10,wood))
verts=[]; faces=[]
for i in range(19):
    t=i/18
    for j in range(3):
        verts.append((1.7-2.45*t,.8+t*(.23*sin(9*t+j*.31)+.11*cos(17*t)),6.04-.19*t+.13*sin(7*t)-j*.31*(1-t*.67)))
    if i:
        for j in (0,1):
            q=3*(i-1)+j
            faces.append((q,q+1,q+4,q+3))
flag=mesh('제비꼬리 수문기',verts,faces,cloth)
select(flag)
mod=flag.modifiers.new('천 두께','SOLIDIFY');mod.thickness=.015
bpy.ops.object.modifier_apply(modifier=mod.name)
parts.append(flag)
# 바퀴 축은 남쪽 진입면을 향한다.
cx,cy,cz=.65,-.55,1.03
parts.append(beam('축대',(cx,cy+.3,0),(cx,cy+.3,cz),.3,.32,wood))
bpy.ops.mesh.primitive_torus_add(location=(cx,cy,cz),rotation=(pi/2,0,0),major_radius=.86,minor_radius=.083,major_segments=48,minor_segments=10)
rim=bpy.context.object;rim.data.materials.append(endwood)
wheel=[rim]
for i in range(8):
    a=pi*i/4
    wheel.append(beam('바퀴살',(cx,cy,cz),(cx+.83*cos(a),cy,cz+.83*sin(a)),.075,.09,wood))
wheel.append(beam('철축',(cx,cy-.18,cz),(cx,cy+.37,cz),.22,.22,iron))
wheel=group('Handwheel',wheel)
scene.cursor.location=(cx,cy,cz)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
shelter=group('SluicePavilion',parts)
export('SluicePavilion',[shelter,wheel])

parts=[]
for i in range(35):
    parts.append(block('교판',(0,(i+.5)*.4,-.085),(3.03+random.uniform(-.045,.045),.393,.17),random.choice([wood,wood,endwood]),.023))
for x in (-1.24,1.24):
    parts.append(block('보강보',(x,7,-.26),(.20,14,.24),wood))
for x in (-1.47,1.47):
    for y in (.28,3.55,7,10.45,13.72):
        parts.append(block('난간 기둥',(x,y,.5),(.14,.16,1.04),wood))
        parts.append(block('기둥 머리',(x,y,1.04),(.17,.18,.08),iron))
    for height in (.55,.97):
        for a,b in zip((.28,3.55,7,10.45),(3.55,7,10.45,13.72)):
            prev=(x,a,height)
            for i in range(1,7):
                t=i/6
                nxt=(x,a+(b-a)*t,height-.12*sin(t*pi))
                parts.append(beam('밧줄',prev,nxt,.045,.045,rope))
                prev=nxt
bridge=group('HingedDrawbridge',parts)
export('HingedDrawbridge',[bridge])

# 검토용 씬에서만 독립 모듈을 나란히 둔다. FBX는 각자 로컬 피벗을 쓴다.
shelter.location=(1,52,6.4)
wheel.location+=Vector((1,52,6.4))
bridge.location=(10,46,.2)
bridge.rotation_euler.z=pi
scene.cursor.location=(0,0,0)
for ob in [walk1,walk2]: ob.hide_set(True)
bpy.data.libraries.write(str(ROOT/'WorldTreeCrossing.blend'),{scene},path_remap='RELATIVE_ALL',compress=True)
bpy.context.window.scene=previous_scene
