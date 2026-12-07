"""갈대물 늪의 수문과 관리초소. Blender 5.2, 1단위 = 1m."""
from pathlib import Path
from math import sin, cos, pi
import random

import bpy
import bmesh
from mathutils import Vector

OUT = Path(__file__).resolve().parent
rng = random.Random(4711)
colors = {
    "Foundation_Stone": (.29, .31, .24),
    "Trim_Wood": (.12, .075, .043),
    "Wall_Wood": (.28, .20, .12),
    "Roof_Shingle": (.17, .20, .16),
    "Swamp_OchreCloth": (.77, .38, .075),
}


class Model:
    def __init__(self, name):
        self.name = name
        self.parts = []

    def prism(self, lower, upper, material):
        count = len(lower)
        faces = [list(range(count))[::-1], list(range(count, count * 2))]
        for i in range(count):
            j = (i + 1) % count
            faces.append([i, j, j + count, i + count])
        self.parts.append((lower + upper, faces, material))

    def beam(self, a, b, width, depth, material="Trim_Wood"):
        a, b = Vector(a), Vector(b)
        z = (b-a).normalized()
        guide = Vector((0, 1, 0)) if abs(z.y) < .95 else Vector((1, 0, 0))
        x = guide.cross(z).normalized() * width / 2
        y = z.cross(x).normalized() * depth / 2
        ring = [-x-y, x-y, x+y, -x+y]
        self.prism([a+p for p in ring], [b+p for p in ring], material)

    def box(self, x, y, bottom, w, d, h, mat):
        self.beam((x,y,bottom), (x,y,bottom+h), w, d, mat)

    def finish(self, scene):
        vertices, faces, indices = [], [], []
        slots = list(dict.fromkeys(m for _, _, m in self.parts))
        for points, polygons, material in self.parts:
            offset = len(vertices)
            vertices.extend(points)
            faces.extend([[offset+i for i in f] for f in polygons])
            indices.extend([slots.index(material)] * len(polygons))
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(vertices, [], faces)
        obj = bpy.data.objects.new(self.name, mesh)
        scene.collection.objects.link(obj)
        for name in slots:
            mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            if mat.users == 0:
                mat.diffuse_color = (*colors[name], 1)
            mesh.materials.append(mat)
        for poly, idx in zip(mesh.polygons, indices):
            poly.material_index = idx
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=.012, segments=1, affect='EDGES')
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        uv = mesh.uv_layers.new(name="UVMap")
        for poly in mesh.polygons:
            axis = max(range(3), key=lambda i: abs(poly.normal[i]))
            first, second = ((1,2),(0,2),(0,1))[axis]
            for i in poly.loop_indices:
                co = mesh.vertices[mesh.loops[i].vertex_index].co
                uv.data[i].uv = (co[first],co[second])
        return obj


def sluice():
    m = Model("SM_SwampSluice")
    for side in (-1,1):
        for row in range(6):
            edges = [2.24, 3.04, 4.04, 5] if row%2 else [2.24, 3.55, 5]
            for a,b in zip(edges,edges[1:]):
                m.box(side*(a+b)/2, 0, row*.45, b-a-.018,
                      2.86+rng.uniform(-.08,.08), .446, "Foundation_Stone")
    # 아치의 홍예석과 그 위에 쌓은 스팬드럴을 분리한다.
    for i in range(15):
        a, b = pi*(i+.015)/15, pi*(i+.985)/15
        def arc(t, outer):
            return ((2.24 if outer else 1.79)*cos(t),
                    .65+ (1.87 if outer else 1.42)*sin(t))
        inner_a,inner_b,outer_a,outer_b = arc(a,False),arc(b,False),arc(a,True),arc(b,True)
        ring=[inner_a,inner_b,outer_b,outer_a]
        for section,depth in [(ring,1.47),([outer_a,outer_b,(outer_b[0],2.70),(outer_a[0],2.70)],1.38)]:
            m.prism([(x,-depth,z) for x,z in section],[(x,depth,z) for x,z in section],"Foundation_Stone")
    for side in (-1,1):
        m.box(side*2.01,0,0,.46,2.94,.65,"Foundation_Stone")
    for i in range(13):
        m.box(-4.62+i*.77,0,2.70,.758,3,.16,"Foundation_Stone")
    for y in (-1.32,1.32):
        for x in (-4.55,-2.38,.0,2.35,4.55):
            m.box(x,y,2.83,.145,.16,.79+rng.uniform(-.08,.08),"Trim_Wood")
        for a,b in zip([-4.55,-2.38,0,2.35],[-2.38,0,2.35,4.55]):
            m.beam((a,y,3.44),(b,y,3.47),.12,.12)
    for x in (-.45,2.18):
        m.box(x,1.28,2.86,.14,.14,2.13,"Trim_Wood")
    m.beam((-.55,1.28,4.86),(2.30,1.28,4.86),.12,.13)
    for i in range(12):
        def hem(j,low):
            t=j/12
            return (-.43+2.59*t,1.25+.15*sin(pi*t)*sin(3*pi*t),
                    4.78-.19*sin(pi*t)-( (.57+.44*sin(pi*t)+.07*cos(7*pi*t)) if low else 0))
        sheet=[hem(i,False),hem(i+1,False),hem(i+1,True),hem(i,True)]
        m.prism(sheet,[(x,y+.025,z) for x,y,z in sheet],"Swamp_OchreCloth")
    # 수문 홈에 남은 목제 권양판과 수직 안내대.
    for x in (-1.30,1.30):
        m.box(x,.3,0,.21,.22,1.58,"Trim_Wood")
    for i in range(3):
        m.box(0,.31,.32+i*.17,2.6,.13,.16,"Wall_Wood")
    return m


def hut():
    m=Model("SM_SwampWatchHut")
    for x in (-2.48,0,2.48):
        for y in (-1.40,1.40):
            if x == 0 and y < 0: continue
            m.box(x,y,0,.42,.43,.30,"Foundation_Stone")
            m.box(x,y,.24,.23,.23,2.39,"Trim_Wood")
    for y in (-1.40,1.40):
        m.beam((-2.66,y,2.52),(2.66,y,2.52),.21,.21)
        for x in (-2.48,2.48):
            m.beam((x,y,1.92),(x*.77,y,2.50),.145,.15)
    for i in range(21):
        x=-2.43+i*.242
        if 8 <= i <= 13: height=1.12
        else: height=rng.uniform(2.22,2.42)
        m.box(x,1.42,.07,.226,.11,height,"Wall_Wood")
    for side in (-1,1):
        for i in range(11):
            y=-1.2+i*.246
            height=rng.uniform(.77,1.02) if i<6 else rng.uniform(1.97,2.28)
            m.box(side*2.47,y,.08,.12,.225,height,"Wall_Wood")
        m.beam((side*2.47,-1.4,.83),(side*2.47,1.4,.83),.15,.14)
    for x in (-2.65,0,2.65):
        for side in (-1,1):
            m.beam((x,side*1.92,2.39),(x,0,3.73),.17,.17)
    # 판재를 겹쳐 올리고 처마 끝을 어긋나게 남긴다.
    for side in (-1,1):
        for row in range(4):
            for i in range(15):
                x=-2.78+i*.395
                jitter=rng.uniform(-.036,.036)
                outer=1.99-row*.46+jitter
                inner=max(0,outer-.61)
                z=lambda d: 3.79-.69*d+row*.016
                m.beam((x,side*outer,z(outer)),(x,side*inner,z(inner)),.381,.075,"Roof_Shingle")
    m.beam((-3,0,3.84),(3,0,3.84),.18,.14)
    # 초소 안쪽 물높이 기록대와 선반.
    m.box(-1.55,.86,.83,1.45,.54,.09,"Wall_Wood")
    for x in (-2.12,-.98):
        m.box(x,.86,0,.12,.34,.83,"Trim_Wood")
    return m


def build():
    window=bpy.context.window
    original=window.scene
    results={}
    for model in (sluice(),hut()):
        scene=bpy.data.scenes.new(model.name)
        window.scene=scene
        try:
            obj=model.finish(scene)
            obj.select_set(True)
            bpy.context.view_layer.objects.active=obj
            bpy.context.view_layer.update()
            mesh=obj.data
            mesh.calc_loop_triangles()
            results[model.name]=dict(dimensions=list(obj.dimensions),tris=len(mesh.loop_triangles),
                                     slots=[m.name for m in mesh.materials],invalid=mesh.validate())
            bpy.data.libraries.write(str(OUT/(model.name+".blend")),{scene})
            bpy.ops.export_scene.fbx(filepath=str(OUT/(model.name+".fbx")),use_selection=True,
                                     axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',
                                     bake_space_transform=True,add_leaf_bones=False)
            cam_data=bpy.data.cameras.new(model.name+"_Review")
            cam=bpy.data.objects.new(cam_data.name,cam_data)
            scene.collection.objects.link(cam)
            cam.location=(6,-14,7)
            cam.rotation_euler=(Vector((0,0,2))-cam.location).to_track_quat('-Z','Y').to_euler()
            cam_data.type='ORTHO'
            cam_data.ortho_scale=11.6 if "Sluice" in model.name else 8.7
            scene.camera=cam
            scene.render.engine='BLENDER_WORKBENCH'
            shade=scene.display.shading
            shade.color_type='MATERIAL'
            shade.show_shadows=True
            shade.show_cavity=True
            shade.cavity_type='WORLD'
            scene.render.resolution_x=840
            scene.render.resolution_y=540
            scene.render.resolution_percentage=100
            scene.render.filepath=str(OUT/(model.name+".png"))
            bpy.ops.render.render(write_still=True)
        finally:
            window.scene=original
            for obj in list(scene.objects):
                bpy.data.objects.remove(obj,do_unlink=True)
            bpy.data.scenes.remove(scene)
    return results


if __name__ == "__main__":
    print(build())
