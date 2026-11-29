"""Blender MCP에서 짐꾼 그늘터 전용 시각 메시를 제작한다."""
from math import cos, pi, sin
from pathlib import Path
from random import Random

import bmesh
import bpy
from mathutils import Vector
from mathutils.noise import noise_vector


ROOT = Path(__file__).resolve().parents[3]
AUTHORING = ROOT / "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring"
DEST = AUTHORING / "DesertPorterRefinement"
SOURCE = ROOT / "Tools/RiverBasinWorld/DesertPorterRefinement"
ROCKS = ROOT / "Assets/ExternalAssets/Environment/PolyartStudio/DreamscapeEastLands/Meshes/Stones"
PREFIX = "RB_Porter"


def atlas_uv(u, v, tile):
    x, y = ((0, 1), (1, 1), (0, 0), (1, 0))[tile]
    return (x * .5 + .022 + .456 * u, y * .5 + .022 + .456 * v)


def assign_uv(mesh, tiles, directions=None):
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv = mesh.uv_layers.active.data
    for poly, tile in zip(mesh.polygons, tiles):
        axis = max(range(3), key=lambda i: abs(poly.normal[i]))
        axes = [i for i in range(3) if i != axis]
        if directions and directions[poly.index] == axes[0]:
            axes.reverse()
        coords = [mesh.vertices[mesh.loops[i].vertex_index].co for i in poly.loop_indices]
        base = [min(co[i] for co in coords) for i in axes]
        span = [max(co[i] for co in coords) - base[j] for j, i in enumerate(axes)]
        for li, co in zip(poly.loop_indices, coords):
            values = [(co[i] - base[j]) / max(.001, span[j]) for j, i in enumerate(axes)]
            uv[li].uv = atlas_uv(*values, tile)


class KitMesh:
    def __init__(self):
        self.vertices, self.faces, self.tiles, self.grain = [], [], [], []

    def solid(self, rings, tile, grain=None):
        start, count = len(self.vertices), len(rings[0])
        self.vertices.extend(co for ring in rings for co in ring)
        polys = [tuple(reversed(range(count)))]
        for a in range(len(rings)-1):
            for i in range(count):
                j = (i+1) % count
                polys.append((a*count+i, a*count+j, (a+1)*count+j, (a+1)*count+i))
        polys.append(tuple(range((len(rings)-1)*count, len(rings)*count)))
        self.faces.extend(tuple(start+i for i in poly) for poly in polys)
        self.tiles.extend([tile] * len(polys))
        self.grain.extend([grain] * len(polys))

    def block(self, x, y, z, w, d, h, edge, tile=2, wear=0, rng=None):
        chamfer = min(edge, w*.24, d*.24, h*.24)
        outline = [(-w/2+chamfer,-d/2),(w/2-chamfer,-d/2),(w/2,-d/2+chamfer),
                   (w/2,d/2-chamfer),(w/2-chamfer,d/2),(-w/2+chamfer,d/2),
                   (-w/2,d/2-chamfer),(-w/2,-d/2+chamfer)]
        rings = []
        for level, scale in ((z,.91),(z+chamfer,1),(z+h-chamfer,1),(z+h,.91)):
            rings.append([(x+a*scale,y+b*scale,level+(rng.uniform(-wear,wear) if wear else 0))
                          for a,b in outline])
        grain = max(range(3), key=(w,d,h).__getitem__) if tile == 2 else None
        self.solid(rings,tile,grain)

    def object(self, name, scene, material):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        mesh.update()
        obj = bpy.data.objects.new(name,mesh)
        scene.collection.objects.link(obj)
        mesh.materials.append(material)
        assign_uv(mesh,self.tiles,self.grain)
        return obj


def rubble(seed, courses):
    rng = Random(seed)
    kit = KitMesh()
    if courses > 1:
        kit.block(0,0,-.497,.991,.54,.895,.025,1,.004,rng)
    for course in range(courses):
        offset = .13 if course % 2 else -.04
        splits = [-.503, -.23+offset+rng.uniform(-.075,.05), .20+offset+rng.uniform(-.065,.04), .503]
        level = -.5+course/courses
        for cell, (left,right) in enumerate(zip(splits,splits[1:])):
            inset = rng.uniform(.009,.035)
            width = right-left-.014
            if course == courses-1 and cell == seed%3:
                inset += .065
            kit.block((left+right)/2,rng.uniform(-.04,.04),level+.006,width,
                      rng.uniform(.86,.98),1/courses-.011-inset,.049,1,.007,rng)
    return kit


def stall(post_bottom=-.19):
    kit=KitMesh()
    for x in (-2.0,2.0):
        for y in (-1.5,1.5):
            kit.block(x,y,post_bottom,.21,.21,3.0-post_bottom,.027)
            kit.block(x,y,2.63,.29,.28,.14,.018)
        kit.block(x,0,2.87,.175,3.94,.13,.026)
    kit.block(0,0,3.415,.16,4.02,.115,.025)
    for y in (-1.77,-.59,.59,1.77):
        for side in (-1,1):
            start=len(kit.vertices)
            kit.block(side*1.24,y,3.38,2.49,.105,.11,.02)
            kit.vertices[start:]=[(a,b,c-.276*abs(a)) for a,b,c in kit.vertices[start:]]
    # 천을 가로대에 고정하고 처마와 가운데의 장력을 다르게 준다.
    start=len(kit.vertices)
    sx,sy=28,16
    for layer in (0,1):
        for j in range(sy+1):
            v=j/sy
            for i in range(sx+1):
                u=i/sx
                x=(u-.5)*5.10
                y=(v-.5)*4.16
                sag=sin(pi*(2*u%1))*sin(pi*v)
                wave=.018*sin(u*16*pi+.7*sin(v*2*pi))
                hem=.035*cos(18*pi*u)*(abs(2*v-1)**5)
                kit.vertices.append((x,y,3.59-.276*abs(x)-.07*sag+wave+hem-layer*.026))
    stride=sx+1
    layer_size=stride*(sy+1)
    for j in range(sy):
        for i in range(sx):
            a=start+j*stride+i
            top=(a,a+1,a+stride+1,a+stride)
            kit.faces.extend((top,tuple(k+layer_size for k in reversed(top))))
            kit.tiles.extend((3,3))
            kit.grain.extend((None,None))
    border=[*range(sx+1),*(j*stride+sx for j in range(1,sy+1)),
            *(sy*stride+i for i in range(sx-1,-1,-1)),*(j*stride for j in range(sy-1,0,-1))]
    for a,b in zip(border,border[1:]+border[:1]):
        kit.faces.append((start+b,start+a,start+a+layer_size,start+b+layer_size))
        kit.tiles.append(3)
        kit.grain.append(None)
    # 측면 판벽과 하역 선반의 틈을 그대로 읽을 수 있게 한다.
    for x in (-1.99,1.99):
        for y in (-1.49,-.72):
            kit.block(x,y,.045,.23,.20,1.72,.023)
    for i in range(18):
        x=(i-8.5)*.228
        height=1.60+.04*cos(i*1.8)
        for y in (-1.53,-.68):
            kit.block(x,y,.12,.22,.135,height,.019)
    for side in (-1,1):
        for i in range(4):
            kit.block(side*2.056,-1.426+i*.21,.12,.14,.201,1.67,.017)
    for z in (.32,1.34):
        kit.block(0,-1.59,z,4.16,.09,.13,.022)
    kit.block(0,-1.1,1.775,4.29,1.01,.125,.021)
    for x in (-1.4,0,1.4):
        kit.block(x,-1.18,1.89,.91,.57,.25,.028)
        for dx in (-.405,.405):
            kit.block(x+dx,-1.18,1.91,.085,.60,.33,.017)
    return kit


def waystone(bronze):
    rng=Random(44 if bronze else 17)
    kit=KitMesh()
    kit.block(0,0,-.16,1.14,.83,.30,.105,1,.022,rng)
    kit.block(.02,0,.11,.91,.72,.18,.088,1,.012,rng)
    kit.block(.02,-.01,.27,.55,.55,.71,.086,1,.022,rng)
    kit.block(.02,-.01,.93,.56,.56,.09,.024,1,.008,rng)
    kit.block(.02,-.01,1.01,.51,.51,.045,.02,1,.008,rng)
    for side in (-1,1):
        y=side*.284
        kit.block(.02,y,.465,.39,.045,.41,.025,3 if bronze else 0)
        kit.block(-.145,y+side*.012,.448,.067,.053,.46,.014,1)
        kit.block(.185,y+side*.012,.448,.062,.053,.46,.014,1)
        kit.block(.02,y+side*.015,.68,.18,.045,.047,.012,1)
        kit.block(.02,y+side*.015,.61,.115,.045,.038,.012,1)
    return kit


def crate():
    rng=Random(11)
    kit=KitMesh()
    for x in (-.63,.63):
        for y in (-.56,.49):
            kit.block(x,y,-.015,.22,.22,1.35,.025)
    for i in range(6):
        z=.115+i*.173
        for side in (-1,1):
            kit.block(0,-.04+side*.607,z,1.27,.115,.164,.017,2,.004,rng)
            kit.block(side*.679,-.04,z,.11,1.1,.164,.018,2,.004,rng)
    for i in range(7):
        kit.block((i-3)*.19,-.04,1.184,.182,1.24,.135,.016)
    return kit


def barrel():
    kit=KitMesh()
    n=24
    profile=((.005,.435),(.09,.486),(.28,.543),(.58,.58),(.88,.543),(1.075,.486),(1.15,.435))
    for i in range(n):
        a,b=(i+.024)*2*pi/n,(i+.976)*2*pi/n
        rings=[[(cos(ang)*r,sin(ang)*r,z) for ang,r in
                ((a,radius-.064),(a,radius),(b,radius),(b,radius-.064))]
               for z,radius in profile]
        kit.solid(rings,2,2)
    for z,radius in ((.095,.495),(.255,.547),(.846,.553),(1.014,.515)):
        angles=[i*2*pi/n for i in range(n)]
        start=len(kit.vertices)
        for local_z,r in ((z,radius-.025),(z,radius),(z+.062,radius),(z+.062,radius-.025)):
            kit.vertices.extend((r*cos(a),r*sin(a),local_z) for a in angles)
        for row in range(4):
            for i in range(n):
                j=(i+1)%n
                a,b=row*n,((row+1)%4)*n
                kit.faces.append(tuple(start+k for k in (a+i,a+j,b+j,b+i)))
                kit.tiles.append(1)
                kit.grain.append(None)
    # 원형 몸체 안쪽에 나뉜 뚜껑판을 둔다.
    for i in range(7):
        x=(i-3)*.101
        half=(.404**2-(abs(x)+.048)**2)**.5
        kit.block(x,0,1.082,.094,half*2,.05,.012)
    angles=[i*2*pi/n for i in range(n)]
    kit.solid([[(.405*cos(a),.405*sin(a),z) for a in angles] for z in (.017,.055)],2)
    return kit


def cleanup_normals(mesh):
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


def stall_cloth_uv(mesh):
    uv=mesh.uv_layers.active.data
    for poly in mesh.polygons:
        if len(poly.vertices)!=4 or abs(poly.normal.z)<=.5 or poly.area>=.1:
            continue
        for index in poly.loop_indices:
            if uv[index].uv.x<=.5:
                continue
            co=mesh.vertices[mesh.loops[index].vertex_index].co
            uv[index].uv=atlas_uv(co.x/5.1+.5,co.y/4.16+.5,3)
            poly.use_smooth=True


def import_meshes(path, scene):
    previous={o.name for o in scene.objects}
    bpy.ops.import_scene.fbx(filepath=str(path))
    bpy.context.view_layer.update()
    selected=[o for o in scene.objects if o.name not in previous and o.type=="MESH"]
    for obj in selected:
        transform=obj.matrix_world.copy()
        obj.parent=None
        obj.data.transform(transform)
        obj.matrix_world.identity()
        obj.data.update()
    return selected


def adobe_model(scene, material, source_name, model_name):
    obj=import_meshes(AUTHORING/"DesertArchitecture"/(source_name+".fbx"),scene)[0]
    obj.name=model_name
    bevel=obj.modifiers.new("흙벽과 창호 모서리","BEVEL")
    bevel.width=.018
    bevel.segments=1
    bevel.angle_limit=.35
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    mesh=obj.data
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.dissolve_degenerate(bm,dist=.0001,edges=bm.edges)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    tiles=[(0,1,0,2,2)[p.material_index] for p in mesh.polygons]
    assign_uv(mesh,tiles)
    mesh.materials.clear()
    mesh.materials.append(material)
    for poly in mesh.polygons:
        poly.material_index=0
    return obj


def rock_family(name, scene, material):
    directory="Flat" if name.startswith("Flat") else "Boulders"
    objects=import_meshes(ROCKS/directory/f"SM_EastLands_{name}.fbx",scene)
    lod_zero=next(o for o in objects if o.name.endswith("_LOD0"))
    points=[v.co for v in lod_zero.data.vertices]
    lo=Vector(tuple(map(min,zip(*points))))
    hi=Vector(tuple(map(max,zip(*points))))
    extent=hi-lo
    for obj in objects:
        lod=obj.name.split("_LOD")[1][0]
        obj.name=f"{PREFIX}{name}_LOD{lod}"
        mesh=obj.data
        for v in mesh.vertices:
            co=v.co.copy()
            noise=noise_vector((co.x*2.2,co.y*2.2,co.z*5))
            strength=.014 if directory=="Flat" else .024
            v.co+=v.normal*(noise.x*strength + sin(co.z*18+co.x*2)*strength*.35)
        for p in mesh.polygons:
            p.use_smooth=True
        if mesh.has_custom_normals:
            mesh.normals_split_custom_set([(0,0,0)]*len(mesh.loops))
        if mesh.attributes.get("sharp_edge"):
            mesh.attributes.remove(mesh.attributes["sharp_edge"])
        uv=mesh.uv_layers.active.data
        # 분리된 원본 UV 섬의 이음 대신 모든 LOD에서 같은 사암 투영을 쓴다.
        for loop in mesh.loops:
            co=mesh.vertices[loop.vertex_index].co
            ratio=[max(0,min(1,(co[i]-lo[i])/extent[i])) for i in range(3)]
            u=ratio[0] if directory=="Flat" else .72*ratio[0]+.28*ratio[1]
            v=ratio[1] if directory=="Flat" else ratio[2]
            uv[loop.index].uv=atlas_uv(u,v,1)
        mesh.materials.clear()
        mesh.materials.append(material)
        mesh.update()
    return objects


def export(scene, models, file_name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in models:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=models[0]
    bpy.ops.export_scene.fbx(filepath=str(DEST/(file_name+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
        apply_scale_options="FBX_SCALE_UNITS",bake_anim=False,add_leaf_bones=False)


def build():
    window=bpy.context.window
    previous=window.scene
    scene=bpy.data.scenes.new("RiverBasin Porter Shelter Art")
    scene.unit_settings.system="METRIC"
    window.scene=scene
    material=bpy.data.materials.new("RB_Porter_Atlas")
    material.use_nodes=True
    nodes=material.node_tree.nodes
    shader=next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value=.88
    tex=nodes.new("ShaderNodeTexImage")
    tex.image=bpy.data.images.load(str(DEST/"DesertPorterAlbedo.png"),check_existing=True)
    tex.image.pack()
    material.node_tree.links.new(tex.outputs["Color"],shader.inputs["Base Color"])
    groups={}
    try:
        for kind,factory in (("Stall",stall),("Crate",crate),("Barrel",barrel)):
            name=PREFIX+kind
            obj=factory().object(name,scene,material)
            cleanup_normals(obj.data)
            if kind=="Stall":
                stall_cloth_uv(obj.data)
            groups[name]=[obj]
        for kind,bronze in (("Waystone",False),("WaystoneBronze",True)):
            name=PREFIX+kind
            groups[name]=[waystone(bronze).object(name,scene,material)]
        for kind,courses in (("Wall",3),("WallCap",1)):
            name=PREFIX+kind
            groups[name]=[rubble(i,courses).object(name+str(i),scene,material) for i in range(4)]
        groups[PREFIX+"Annex"]=[adobe_model(scene,material,"RB_AdobeAnnex",PREFIX+"Annex")]
        for name in ("BigBoulder_02","MedBoulder_05","MedBoulder_03","SmallBoulder_02","FlatStone_03"):
            groups[PREFIX+name]=rock_family(name,scene,material)

        report={}
        for name,models in groups.items():
            for o in models:
                o.data.calc_loop_triangles()
                uv=o.data.uv_layers.active.data
                assert all(.001<u.uv.x<.999 and .001<u.uv.y<.999 for u in uv),o.name
                report[o.name]=len(o.data.loop_triangles)
            export(scene,models,name)

        # 원본의 검수 배치는 내보낸 피벗과 독립적이다.
        for i,models in enumerate(groups.values()):
            for j,obj in enumerate(models):
                obj.location.x=(i%4)*10+j*1.15
                obj.location.y=(i//4)*8
                if "_LOD" in obj.name and not obj.name.endswith("_LOD0"):
                    obj.hide_render=True
                    obj.hide_set(True)
        bpy.data.libraries.write(str(SOURCE/"DesertPorterRefinement.blend"),{scene},compress=True)
        return report
    finally:
        window.scene=previous


if globals().get("__name__", "__main__") == "__main__":
    result=build()
