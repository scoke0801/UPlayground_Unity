"""미궁탑 내부 오르막과 돌다리 모듈. Blender 5.2에서 runpy.run_path로 실행한다."""
import bpy
from pathlib import Path
from mathutils import Vector

folder = Path(__file__).resolve().parent
assets = next(folder.parents[3].glob('Assets/WorldBuilder/Worlds/*/Authoring/LabyrinthTower'))
textures = {p.stem:p for p in (assets/'SurfaceDetail').rglob('*.png')}
palette = ['DressedLimestone','DarkBasalt','HonedLimestone','CastBronze','BasaltFlagstone']
surface = ['CutLimestone','BasaltPaving','CutLimestone','AgedBronze','BasaltPaving']
modules = ['StairRun','StairWalk','FlatRun','FlatWalk','UnitDeck']
assert not any(bpy.data.objects.get(n) for n in modules)
scene = bpy.data.scenes.new('Footway')
objects = []
materials = []
vertices, faces, slots = [], [], []

def face(ids, slot):
    faces.append(ids)
    slots.append(slot)

def solid(x, stop, left, right, lo, hi, mat, slope=0):
    # 위에서 본 반시계 방향 사각형을 오르막 기울기에 맞춰 밀어낸다.
    n = len(vertices)
    for h in (lo,hi):
        for a,b in ((x,left),(stop,left),(stop,right),(x,right)):
            vertices.append((-a,-b,h+a*slope))
    for ids in ((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)):
        face([n+i for i in ids],mat)

def finish(name):
    used = sorted(set(slots))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    for idx in used:
        mesh.materials.append(materials[idx])
    mesh.update()
    uv = mesh.uv_layers.new(name='UVMap')
    for poly,slot in zip(mesh.polygons,slots):
        poly.material_index = used.index(slot)
        assert poly.area > 1e-7
        # 각 면에서 가장 긴 모서리를 타일의 첫 축으로 사용한다.
        points = [mesh.vertices[i].co for i in poly.vertices]
        u = max((p-q for p,q in zip(points,points[1:]+points[:1])),key=lambda v:v.length_squared).normalized()
        v = poly.normal.cross(u)
        for loop,p in zip(poly.loop_indices,points):
            uv.data[loop].uv = (p.dot(u)/2,p.dot(v)/2)
    assert not mesh.validate()
    obj = bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    objects.append(obj)
    vertices.clear()
    faces.clear()
    slots.clear()

def span(height):
    slope = height/40
    tag = 'Stair' if height else 'Flat'
    solid(0,40,-2.4,2.4,-.45,0,1,slope)
    for side in (-2.26,2.26):
        solid(0,40,side-.14,side+.14,-.035,1.10,1,slope)
    finish(tag+'Walk')
    # 매끈한 접지면 양쪽으로 디딤판이 반 단씩 균등하게 걸친다.
    count = 128 if height else 32
    depth = 40/count
    solid(0,40,-2.4,2.4,-.45,-.113,1,slope)
    for j in range(count):
        x = j*depth
        z = (j+.5)*height/count
        solid(x,x+depth,-2.4,2.4,z-.22,z-.014,0)
        solid(x+.004,x+depth,-2.4,2.4,z-.02,z,4 if j%8 else 2)
        for sign in (-1,1):
            y = 1.82*sign
            solid(x+.015,x+depth,y-.048,y+.048,z-.01,z+.004,3)
            if height and j:
                solid(x-.004,x+.015,y-.048,y+.048,z-height/count,z+.004,3)
            if j%8 in (1,2,3):
                y = (4-j%8)*.23*sign
                solid(x+.018,x+depth-.01,y-.13,y+.13,z-.008,z+.007,3)
                # 오를 때도 문양이 읽히도록 수직면으로 접어 내린다.
                if height:
                    solid(x-.005,x+.018,y-.13,y+.13,z-height/count,z+.007,3)
        if j%8==4:
            solid(x+.018,x+depth-.01,-.14,.14,z-.008,z+.007,3)
            if height:
                solid(x-.005,x+.018,-.14,.14,z-height/count,z+.007,3)
    for sign in (-1,1):
        y = sign*2.26
        for width,base,cap,material in ((.25,-.12,.21,1),(.27,.21,.255,2),(.13,.81,.95,0),(.24,.95,1.04,2),(.14,1.04,1.10,3),(.08,.49,.55,3)):
            solid(0,40,y-width/2,y+width/2,base,cap,material,slope)
        for i in range(21):
            x = .15+39.7*i/20
            for width,base,cap,material in ((.27,.245,.36,1),(.17,.36,.74,0),(.24,.74,.82,3)):
                solid(x-width/2,x+width/2,y-width/2,y+width/2,base,cap,material,slope)
    finish(tag+'Run')

try:
    for name,tex in zip(palette,surface):
        material = bpy.data.materials.new(name)
        materials.append(material)
        material.use_nodes = True
        nodes = material.node_tree.nodes
        image = nodes.new('ShaderNodeTexImage')
        image.image = bpy.data.images.load(str(textures[tex]),check_existing=True)
        shader = next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
        material.node_tree.links.new(image.outputs[0],shader.inputs[0])
    span(23)
    span(0)
    solid(-.5,.5,-.5,.5,-.45,0,4)
    finish('UnitDeck')
    with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
        bpy.context.view_layer.update()
        stats = {o.name: (list(o.dimensions),len(o.data.polygons)) for o in objects}
        assert bpy.ops.export_scene.fbx(filepath=str(folder/'CloudspireFootway.fbx'),object_types={'MESH'},
            use_selection=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')=={'FINISHED'}
finally:
    for obj in objects:
        mesh = obj.data
        bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.meshes.remove(mesh)
    bpy.data.scenes.remove(scene)
    for material in materials:
        bpy.data.materials.remove(material)
