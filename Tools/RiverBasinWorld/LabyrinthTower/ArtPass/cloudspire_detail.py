"""기존 미궁탑 좌표에 끼우는 석조 마감과 천구의. Blender MCP에서 실행한다."""
from math import cos, sin, pi, tau, radians
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

folder = Path(__file__).parent
scene = bpy.data.scenes.new("Cloudspire Detail")
arrival = radians(290) + tau * .9
axis = arrival + pi
roof = 1743
materials = []
surface = next(folder.parents[3].glob("Assets/WorldBuilder/Worlds/*/Authoring/LabyrinthTower/SurfaceDetail"))
for name, color in (("RB_CutLimestone", (.52,.43,.30)), ("RB_AgedBronze", (.37,.22,.09)), ("RB_DarkBasalt", (.10,.13,.14))):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    stem = {"RB_CutLimestone":"CutLimestone","RB_AgedBronze":"AgedBronze","RB_DarkBasalt":"BasaltPaving"}[name]
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
    shader.inputs["Metallic"].default_value = .68 if name=="RB_AgedBronze" else 0
    shader.inputs["Roughness"].default_value = .46 if name=="RB_AgedBronze" else .82
    for suffix in ("", "_Normal"):
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = bpy.data.images.load(str(surface/(stem+suffix+".png")),check_existing=True)
        if suffix:
            texture.image.colorspace_settings.name = "Non-Color"
            normal = nodes.new("ShaderNodeNormalMap")
            normal.inputs["Strength"].default_value = .55
            links.new(texture.outputs["Color"],normal.inputs["Color"])
            links.new(normal.outputs["Normal"],shader.inputs["Normal"])
        else:
            links.new(texture.outputs["Color"],shader.inputs["Base Color"])
        texture.image.pack()
    materials.append(m)
verts, faces, slots = [], [], []

def polar(r, a, z):
    return Vector((r*cos(a), r*sin(a), z))

def sweep(rows, mat, closed=False):
    """동일 단면을 이은 닫힌 입체. 단면 경계의 정점을 공유한다."""
    rows = list(rows)
    start, n = len(verts), len(rows[0])
    for row in rows:
        verts.extend(row)
    for j in range(len(rows) if closed else len(rows)-1):
        a = start + j*n
        b = start + ((j+1)%len(rows))*n
        for k in range(n):
            h = (k+1)%n
            faces.append((a+k,a+h,b+h,b+k))
            slots.append(mat)
    if not closed:
        faces.extend((tuple(start+k for k in reversed(range(n))),tuple(start+(len(rows)-1)*n+k for k in range(n))))
        slots.extend((mat,mat))

def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    for m in materials:
        mesh.materials.append(m)
    for p, idx in zip(mesh.polygons, slots):
        p.material_index = idx
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    uv = mesh.uv_layers.new(name="SurfaceMeters")
    for p in mesh.polygons:
        u,v = ((0,1) if abs(p.normal.z)>.60 else (1,2) if abs(p.normal.x)>abs(p.normal.y) else (0,2))
        scale = 1 if p.material_index==1 else .5
        for i in p.loop_indices:
            co = mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv = (co[u]*scale,co[v]*scale)
    ob = bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(ob)
    verts.clear()
    faces.clear()
    slots.clear()
    return ob

def coping(a,b,profile,mat,steps):
    sweep([[polar(r,a+(b-a)*j/steps,z) for r,z in profile] for j in range(steps+1)],mat)

# 31개 쐐기돌과 종석을 분리해 이음새를 드러낸다. 내측·외측을 함께 마감한다.
for j in range(31):
    rows = []
    # 넓은 종석이 기존 중앙 직육면체 전체를 덮도록 중앙 구간을 잡는다.
    join = .135
    if j < 15:
        start, end = j*(pi/2-join)/15,(j+1)*(pi/2-join)/15
    elif j == 15:
        start, end = pi/2-join,pi/2+join
    else:
        start, end = pi/2+join+(j-16)*(pi/2-join)/15,pi/2+join+(j-15)*(pi/2-join)/15
    for k in range(5):
        lo=start+(.001 if j else 0)
        hi=end-(.001 if j!=30 else 0)
        t=lo+(hi-lo)*k/4
        key=j==15
        # 같은 중심의 내호와 외호를 따로 샘플링한다. 기점 단면은 주두 상판과 겹친다.
        def point(r,layer):
            inner_x,outer_x=.133,.204
            inner_z,outer_z=(4.00,6.77) if key else (4.32,6.22)
            angle=axis+(inner_x+(outer_x-inner_x)*layer)*cos(t)
            height=roof+7.60+(inner_z+(outer_z-inner_z)*layer)*sin(t)
            return polar(r,angle,height)
        front,back=(36.03,39.16) if key else (36.15,39.01)
        rows.append([point(r,l) for r,l in ((front+.11,0),(back-.11,0),(back,.055),(back,.945),
                                             (back-.11,1),(front+.11,1),(front,.945),(front,.055))])
    sweep(rows,1 if j==15 else 0)
for side in (-1,1):
    a = axis + side*.165
    for j in range(7):
        z = roof+1.11+j*.848
        coping(a-.030,a+.030,[(36.34,z+.035),(38.84,z+.035),(38.89,z+.09),(38.89,z+.77),(38.84,z+.823),(36.34,z+.823),(36.29,z+.77),(36.29,z+.09)],0,4)
    for z in (.22,.86,6.92,7.46):
        coping(a-.039,a+.039,[(35.95,roof+z),(39.22,roof+z),(39.27,roof+z+.08),(39.21,roof+z+.17),(35.96,roof+z+.17),(35.90,roof+z+.08)],2,5)
arch=finish("Roof_Voussoirs")
for j in range(96):
    a,b=tau*(j+.015)/96,tau*(j+.985)/96
    coping(a,b,[(42.03,roof+2.78),(43.21,roof+2.78),(43.25,roof+2.89),(43.15,roof+3.00),(42.13,roof+3.00),(41.99,roof+2.89)],0,4)
    if j%4==0:
        coping(a,a+.013,[(42.04,roof+.02),(43.14,roof+.02),(43.14,roof+2.57),(42.04,roof+2.57)],2,2)
rail=finish("Roof_Coping")

# 원본 15개 치첩의 3.8m 높이 현무암 두부를 감싼다. 상단 박공을 낮은 팔각면으로 깎는다.
def merlon_section(a,h,width,depth,chamfer):
    corners = [(-width+chamfer,-depth),(width-chamfer,-depth),(width,-depth+chamfer),(width,depth-chamfer),
               (width-chamfer,depth),(-width+chamfer,depth),(-width,depth-chamfer),(-width,-depth+chamfer)]
    return [polar(42.64+y,a+x/42.64,roof+h) for x,y in corners]

for j in range(15):
    a = -pi/2 + tau*(j-.59)/15 + .055
    for z0,z1,w,d,mat in ((4.78,5.08,2.39,.66,0),(5.08,5.23,2.26,.65,1),(5.23,6.86,1.98,.55,2),
                            (6.87,7.02,2.03,.59,1),(7.03,8.70,1.98,.55,2),(8.70,8.93,2.12,.64,0)):
        sweep([merlon_section(a,z0,w-.045,d-.04,.14),merlon_section(a,z0+.05,w,d,.16),
               merlon_section(a,z1-.05,w,d,.16),merlon_section(a,z1,w-.045,d-.04,.14)],mat)
    sweep([merlon_section(a,8.93,2.05,.59,.17),merlon_section(a,9.10,1.91,.56,.20),
           merlon_section(a,9.45,1.08,.39,.18),merlon_section(a,9.69,.39,.24,.11)],2)
    sweep([merlon_section(a,9.68,.40,.25,.11),merlon_section(a,9.78,.32,.21,.09)],1)
finials=finish("Roof_CrownCaps")

def ring(center,u,v,r,wire,steps=64):
    normal=u.cross(v).normalized()
    rows=[]
    for j in range(steps):
        radial=u*cos(tau*j/steps)+v*sin(tau*j/steps)
        rows.append([center+radial*(r+wire*cos(tau*k/8))+normal*wire*sin(tau*k/8) for k in range(8)])
    sweep(rows,1,True)

X,Y,Z = Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))
center = Z*1.92
ring(center,X,Z,.45,.032)
ring(center,Y,(X*.72+Z*.69).normalized(),.37,.026)
ring(center,X,(Y*.86-Z*.51).normalized(),.31,.026)
ring(center,X,Y,.46,.025)
for j in range(24):
    a = tau*j/24
    coping(a-.013,a+.013,[(.435,1.922),(.51 if j%3==0 else .485,1.922),(.51 if j%3==0 else .485,1.946),(.435,1.946)],1,1)
for r,h,b in ((.12,1.51,.16),(.062,1.65,.38),(.10,1.98,.075)):
    sweep([[polar(r,a*tau/24,z) for a in range(24)] for z in (h,h+b)],1)
prop=finish("Seal_Armillary_01")
for i in range(64):
    f = i/63
    r = (72-29*f+2*f*(f-1)-6.3)*.72
    ob = prop if i==0 else bpy.data.objects.new(f"Seal_Armillary_{i+1:02}",prop.data)
    if i:
        scene.collection.objects.link(ob)
    ob.location = polar(r,arrival+pi-.03,207+24*i+(5 if i==0 else 0))
    ob.rotation_euler.z = arrival + i*pi/12

with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
    bpy.ops.export_scene.fbx(filepath=str(folder/"CloudspireDetail.fbx"),use_selection=False,object_types={'MESH'},use_mesh_modifiers=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_anim=False)
bpy.data.libraries.write(str(folder/"CloudspireDetail.blend"),{scene},fake_user=True,compress=True)
