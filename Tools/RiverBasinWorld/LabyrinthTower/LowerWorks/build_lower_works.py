"""구름층 하부 승강장·시준틀·문패·엄폐석. Blender MCP에서 독립 씬으로 제작한다."""
from math import cos, sin, pi, tau
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

folder = Path(__file__).resolve().parent
scene = bpy.data.scenes.new("CloudspireLowerWorks")
palette = [
    ("TowerLimestone", (.53,.46,.34)),
    ("TowerBasalt", (.15,.17,.17)),
    ("TowerCoping", (.65,.59,.45)),
    ("TowerBronze", (.45,.26,.11)),
    ("TowerPaving", (.42,.38,.30)),
]
stone, basalt, coping, bronze, paving = range(len(palette))
materials = []
for name,color in palette:
    material = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    material.diffuse_color=(*color,1)
    materials.append(material)

verts,faces,slots=[],[],[]


def sweep(rows,material,loop=False):
    rows=list(rows)
    offset=len(verts)
    width=len(rows[0])
    for row in rows:
        verts.extend(row)
    for j in range(len(rows) if loop else len(rows)-1):
        lo=offset+j*width
        hi=offset+(j+1)%len(rows)*width
        for i in range(width):
            k=(i+1)%width
            faces.append((lo+i,lo+k,hi+k,hi+i))
            slots.append(material)
    if not loop:
        faces.extend((tuple(offset+i for i in reversed(range(width))),
                      tuple(offset+(len(rows)-1)*width+i for i in range(width))))
        slots.extend((material,material))


def beam(a,b,r,material,n=10):
    a,b=Vector(a),Vector(b)
    direction=(b-a).normalized()
    u=direction.orthogonal().normalized()*r
    v=direction.cross(u)
    ring=[u*cos(tau*i/n)+v*sin(tau*i/n) for i in range(n)]
    sweep([[p+v for v in ring] for p in (a,b)],material)


def annulus(center,normal,profile,material,n=64):
    center,normal=Vector(center),Vector(normal).normalized()
    u=normal.orthogonal().normalized()
    v=normal.cross(u)
    rows=[]
    for i in range(n):
        radial=u*cos(tau*i/n)+v*sin(tau*i/n)
        rows.append([center+r*radial+h*normal for r,h in profile])
    sweep(rows,material,True)


def block(x,y,z,levels,material):
    """각 높이에서 폭·깊이·깎인 모서리를 정한 석재를 만든다."""
    rows=[]
    for h,w,d,c in levels:
        a,b=w/2,d/2
        ring=[(a-c,-b),(a,-b+c),(a,b-c),(a-c,b),(-a+c,b),(-a,b-c),(-a,-b+c),(-a+c,-b)]
        rows.append([(x+dx,y+dy,z+h) for dx,dy in ring])
    sweep(rows,material)


def finish(name,pivot=(0,0,0),material_slots=None):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([Vector(v)-Vector(pivot) for v in verts],[],faces)
    for mat in materials if material_slots is None else material_slots:
        mesh.materials.append(mat)
    for p,slot in zip(mesh.polygons,slots):
        p.material_index=slot
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name="SurfaceMeters")
    for p in mesh.polygons:
        axes=(0,1) if abs(p.normal.z)>.58 else (1,2) if abs(p.normal.x)>abs(p.normal.y) else (0,2)
        for k in p.loop_indices:
            co=mesh.vertices[mesh.loops[k].vertex_index].co
            uv.data[k].uv=tuple(co[a]*(1 if p.material_index==bronze else .5) for a in axes)
    obj=bpy.data.objects.new(name,mesh)
    obj.location=pivot
    scene.collection.objects.link(obj)
    verts.clear()
    faces.clear()
    slots.clear()
    return obj


def station_deck():
    # 판석과 테두리가 같은 꼭짓점을 공유하는 닫힌 판을 만든다. 디딤면은 위에서 앞면이다.
    arrow=[Vector((0,1.42)),Vector((-.84,-.82)),Vector((.84,-.82))]
    angles={tau*i/72 for i in range(72)}
    import math
    angles.update(math.atan2(p.y,p.x)%tau for p in arrow)
    angles=sorted(angles)
    rows=[]
    center=len(verts)
    verts.append((0,0,.12))
    for a in angles:
        d=Vector((cos(a),sin(a)))
        distances=[]
        for p,q in zip(arrow,arrow[1:]+arrow[:1]):
            edge=q-p
            denom=d.x*edge.y-d.y*edge.x
            if abs(denom)<1e-7:
                continue
            r=(p.x*edge.y-p.y*edge.x)/denom
            t=(p.x*d.y-p.y*d.x)/denom
            if r>0 and -.00001<=t<=1.00001:
                distances.append(r)
        r=min(distances)
        row=[(d.x*rad,d.y*rad,h) for rad,h in (
            (r,.12),(r+.085,.12),(1.84,.12),(1.93,.12),(2.36,.12),
            (2.47,.12),(2.68,.023),(2.70,0))]
        rows.append(range(len(verts),len(verts)+len(row)))
        verts.extend(row)
    for i,row in enumerate(rows):
        nextrow=rows[(i+1)%len(rows)]
        faces.append((center,row[0],nextrow[0]))
        slots.append(coping)
        for j,mat in enumerate((basalt,paving,bronze,paving,basalt,coping,basalt)):
            faces.append((row[j],row[j+1],nextrow[j+1],nextrow[j]))
            slots.append(mat)
    faces.append(tuple(row[-1] for row in reversed(rows)))
    slots.append(basalt)


station_deck()
deck_vertex_count=len(verts)
block(-1.75,-.45,.115,[(0,.73,.86,.12),(.16,.73,.86,.12),(.24,.55,.62,.09),
                        (.75,.55,.62,.09),(.95,.48,.48,.10)],basalt)
beam((-1.75,-.36,1.05),(-1.75,-.70,1.05),.14,bronze,16)
station=finish("LiftStation")
for polygon in station.data.polygons:
    if max(polygon.vertices)<deck_vertex_count:
        bottom=all(station.data.vertices[k].co.z==0 for k in polygon.vertices)
        if polygon.normal.z * (-1 if bottom else 1)<=0:
            raise ValueError("승강판의 바닥 또는 디딤면 법선이 뒤집혔습니다.")
hub=(-1.75,-.70,1.05)
annulus(hub,(0,1,0),[(.31,-.06),(.41,-.06),(.44,-.025),(.44,.035),(.39,.075),(.31,.075)],bronze,36)
for i in range(4):
    a=tau*i/4
    beam(hub,(-1.75+.36*cos(a),-.70,1.05+.36*sin(a)),.052,bronze)
beam((-1.75,-.80,1.05),(-1.75,-.62,1.05),.12,bronze)
beam((-1.40,-.91,1.05),(-1.40,-.70,1.05),.072,bronze)
finish("LiftLever",hub)

# 평형추 프레임은 후방에 붙여 입장 중 머리와 시준 방향을 가리지 않는다.
cy=1.73
for x in (-.72,.72):
    block(x,cy,.115,[(0,.51,.66,.10),(.24,.51,.66,.10),(.34,.30,.36,.06),
                       (3.43,.30,.36,.06),(3.53,.46,.55,.09)],stone)
    beam((x*.84,cy-.15,.35),(x*.84,cy-.15,3.4),.050,bronze)
block(0,cy,3.61,[(0,1.94,.60,.09),(.19,1.94,.60,.09)],coping)
annulus((0,cy,3.18),(0,1,0),[(.26,-.11),(.39,-.11),(.39,-.055),
        (.342,-.045),(.342,.045),(.39,.055),(.39,.11),(.26,.11)],bronze,36)
for i in range(5):
    a=tau*i/5
    beam((0,cy,3.18),(.29*cos(a),cy,3.18+.29*sin(a)),.046,bronze)
beam((0,cy-.16,3.18),(0,cy+.16,3.18),.10,bronze,12)
# 양쪽 와이어가 홈을 타고 꺾인다. 추를 올리면 가려지는 길이만큼 줄이 짧아 보인다.
for x in (-.34,.34):
    beam((x,cy,1.73),(x,cy,3.18),.026,bronze)
for x in (-.72,.72):
    for h in (.62,2.96):
        block(x,cy,h,[(0,.34,.40,.04),(.09,.34,.40,.04)],bronze)
finish("LiftCounterweight")
for h in (1.20,1.47,1.74,2.01):
    block(0,cy,h,[(0,.85,.50,.08),(.20,.85,.50,.08),(.24,.76,.46,.06)],basalt)
for x in (-.34,.34):
    beam((x,cy-.23,1.18),(x,cy-.23,2.27),.046,bronze)
    beam((x,cy-.29,2.19),(x,cy+.03,2.19),.067,bronze)
finish("LiftWeightCarriage",(0,cy,1.20))

# 가까운 쪽 큰 눈과 먼 쪽 작은 눈이 아래로 18도 기운 같은 축을 가리킨다.
near=Vector((0,-.48,1.68))
far=Vector((0,.57,1.34))
axis=(far-near).normalized()
block(0,0,0,[(0,.73,1.52,.18),(.16,.73,1.52,.18),(.26,.49,1.24,.12)],basalt)
for center,radius in ((near,.29),(far,.20)):
    block(0,center.y,0,[(.20,.31,.35,.06),(center.z-radius-.09,.24,.31,.05),
                          (center.z-radius,.35,.38,.07)],stone)
    annulus(center,axis,[(radius,-.055),(radius+.075,-.055),(radius+.095,-.025),
                          (radius+.095,.035),(radius+.07,.067),(radius,.067)],bronze,48)
    for i in range(4):
        a=pi*i/2
        radial=Vector((1,0,0))*cos(a)+axis.cross(Vector((1,0,0)))*sin(a)
        beam(center+radial*(radius-.047),center+radial*(radius+.025),.014,bronze,8)
for x in (-.22,.22):
    beam((x,near.y,near.z-.24),(x,far.y,far.z-.18),.032,bronze)
finish("SightFrame")

# 문패는 같은 판석 바탕에 서로 다른 실루엣을 새긴다. +Z(Unity)에서 볼 때 정면이다.
for glyph in "ABC":
    block(0,.065,0,[(0,.98,.13,.05),(.08,1.10,.13,.06),
                       (1.11,1.10,.13,.06),(1.20,.95,.13,.06)],basalt)
    center=Vector((0,-.05,.66))
    for x in (-.41,.41):
        for z in (.14,1.06):
            beam((x,-.025,z),(x,.008,z),.038,bronze,8)
    if glyph=="A":
        annulus(center,(0,1,0),[(.228,-.04),(.36,-.04),(.36,.035),(.228,.035)],coping,40)
    else:
        # 한 조각의 석회암 띠로 접합부 틈과 봉 단부를 없앤다.
        outer=([(-.40,-.28),(0,.405),(.40,-.28)] if glyph=="B"
               else [(-.37,-.30),(-.37,.30),(.37,.30),(.37,-.30)])
        rows=[]
        for x,z in outer:
            rows.append([center+Vector((x*scale,y,z*scale)) for scale,y in
                         ((1,-.055),(.58,-.055),(.58,.045),(1,.045))])
        sweep(rows,coping,True)
    finish("Glyph"+glyph)

# 기존 수조 앞 왼편에 독립 눈금판을 설치한다. 긴 표시·점 한두세 개로 수위를 구별한다.
# 상호작용 손잡이, 수면, 부표의 운동 영역과 겹치지 않는다.
gx,gy=-1.36,-2.28
block(gx,gy,.09,[(0,.57,.32,.07),(.20,.57,.32,.07),(.25,.41,.21,.05),
                 (2.25,.41,.21,.05),(2.37,.54,.24,.05)],basalt)
for x in (gx-.21,gx+.21):
    beam((x,gy-.075,.30),(x,gy-.075,2.40),.027,bronze,8)
for count,h in enumerate((.64,1.32,2.00),1):
    block(gx,gy-.116,h-.034,[(0,.40,.045,.012),(.068,.40,.045,.012)],coping)
    for j in range(count):
        x=gx+.09*(j-(count-1)/2)
        beam((x,gy-.135,h+.145),(x,gy-.101,h+.145),.033,coping,12)
# 휜 물받이 입구와 조임쇠는 뒤쪽 석회암 벽체 위에 얹힌다.
for side in (-1,1):
    ax,ay=side*1.72,1.73
    annulus((ax,ay,2.28),(0,0,1),[(.17,-.06),(.25,-.06),(.27,-.04),
            (.27,.04),(.24,.07),(.17,.07)],bronze,20)
    beam((ax,ay,2.33),(ax,ay,2.60),.148,bronze,16)
    beam((ax,ay,2.60),(ax,ay-.35,2.60),.148,bronze,16)
    annulus((ax,ay-.35,2.60),(0,1,0),[(.088,-.075),(.19,-.075),
            (.19,.030),(.088,.030)],coping,20)
finish("WaterGaugeFace")

# 엄폐석은 사각 몸체를 두껍게 잡고 상단을 안쪽으로 물려 카메라가 코너를 따라 돌 수 있게 한다.
block(0,0,0,[(0,2.08,1.21,.15),(.17,2.08,1.21,.15),(.28,1.89,1.09,.17)],basalt)
block(0,0,0,[(.27,1.87,1.06,.15),(.90,1.87,1.06,.15),(.96,1.81,1.02,.15)],stone)
block(0,0,0,[(.96,1.80,1.03,.15),(1.02,1.87,1.06,.15),(1.80,1.87,1.06,.15)],stone)
block(0,0,0,[(1.80,1.88,1.07,.15),(1.88,2.00,1.16,.15),
               (2.06,2.00,1.16,.15),(2.15,1.88,1.08,.15)],coping)
for x in (-.63,.63):
    block(x,-.54,.32,[(0,.105,.075,.02),(1.39,.105,.075,.02)],bronze)
finish("CoverPillar")

def bypass_ramp():
    # Unity +X로 올라가 기존 단상 끝벽을 넘은 뒤 석대 쪽으로 완만하게 내려온다.
    sections=((29,0),(13,5.75),(11.55,5.75),(9.05,4.50))
    rows=[]
    for x,h in sections:
        rows.append([(x,-2,h-.42),(x,2,h-.42),(x,2,h),(x,-2,h)])
    sweep(rows,paving)
    for y in (-1.96,1.96):
        for (x0,h0),(x1,h1) in zip(sections,sections[1:]):
            for rail in (.46,1.12):
                beam((x0,y,h0+rail),(x1,y,h1+rail),.068,bronze)
        pillars=[(29-16*j/7,5.75*j/7) for j in range(8)]
        for x,h in pillars+list(sections[2:]):
            beam((x,y,h),(x,y,h+1.12),.090,bronze)
            block(x,y,h,[(0,.24,.22,.035),(.16,.24,.22,.035)],coping)
    finish("BypassRamp")


bypass_ramp()

def water_column():
    # 벽만 이어 붙인다. 아래는 수조 바닥, 위는 기존 수면 디스크가 닫는다.
    # 디스크와 같은 64분할과 시작 각도를 사용해 바깥 둘레를 일치시킨다.
    water=[]
    for name,color in (("CloudspireWaterBody",(.045,.15,.18)),
                       ("CloudspireWaterRipple",(.085,.24,.27))):
        mat=bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.diffuse_color=(*color,1)
        water.append(mat)
    segments=64
    for i in range(segments):
        a=tau*i/segments
        low=.42+.021*sin(3*a)+.012*sin(7*a)
        high=.77+.016*sin(4*a+.7)+.011*sin(9*a)
        for h in (0,low,low+.017,high,high+.024,1):
            verts.append((2.36*cos(a),2.36*sin(a),h))
    for i in range(segments):
        for k in range(5):
            j=(i+1)%segments
            faces.append((6*i+k,6*j+k,6*j+k+1,6*i+k+1))
            # 잔물결의 밝은 호는 서로 다른 곳에서 끊어져 고정 눈금과 구분된다.
            slots.append(int((k==1 and i%27<14) or (k==3 and (i+9)%31<21)))
    ob=finish("WaterColumn",material_slots=water)
    for polygon in ob.data.polygons:
        polygon.use_smooth=True


water_column()

with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
    bpy.ops.export_scene.fbx(filepath=str(folder/"CloudspireLowerWorks.fbx"),use_selection=False,
                             object_types={"MESH"},use_mesh_modifiers=False,add_leaf_bones=False,
                             axis_forward="-Z",axis_up="Y",bake_anim=False)
bpy.data.libraries.write(str(folder/"CloudspireLowerWorks.blend"),{scene},fake_user=True,compress=True)
