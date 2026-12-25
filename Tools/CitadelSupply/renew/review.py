"""교체 저작 파일을 빈 Blender에 불러와 치수, UV, 충돌 및 사진을 남긴다."""
import bpy,sys,json
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
src=Path(__file__).resolve().parent
root=src.parents[2]
proof=root/'docs/work-status/evidence/citadel/renew'
s=bpy.context.scene
assert not s.objects
name=sys.argv[sys.argv.index('--')+1]
bpy.ops.import_scene.fbx(filepath=str(src/(name+'.fbx')),use_image_search=False)
data={}
for ob in s.objects:
    ob.hide_render=not ob.name.endswith('0')
    if ob.type=='EMPTY':
        data[ob.name]=list(ob.matrix_world.translation)
        continue
    mesh=ob.data
    info=data[ob.name]=dict(tris=len(mesh.loop_triangles),size=list(ob.dimensions))
    if ob.name.startswith('COL'):
        bvh=BVHTree.FromPolygons([ob.matrix_world@vert.co for vert in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
        areas=[(-.5,-1.82,1.14),(1.98,-1.95,.77)] if name=='GuardPost' else [(-2.45,-1.9,2.014),(5.8,-2.135,2.56)]
        misses=[]
        for x0,y0,y1 in areas:
            for i in range(51):
                for side in (-.35,0,.35):
                    x=x0+side
                    y=y0+(y1-y0)*i/50
                    pos,_,_,_=bvh.ray_cast(V((x,y,.145)),V((0,0,1)),1.95)
                    if pos is not None:misses.append([x,y])
        info.update(blocked=misses,rays=306)
        continue
    coords=mesh.uv_layers.active.data
    flat=0
    for tri in mesh.loop_triangles:
        a,b,c=[V(coords[i].uv) for i in tri.loops]
        flat+=abs((b-a).cross(c-a))<1e-10
    info.update(flatUV=flat,slots=[m.name for m in mesh.materials])
for mat in bpy.data.materials:
    if mat.name not in ('Supply','Guild_Plaster'):continue
    p=src.parent/'export/Supply.png' if mat.name=='Supply' else root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png'
    nt=mat.node_tree
    node=nt.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(p),check_existing=False)
    nt.links.new(node.outputs[0],nt.nodes.get('Principled BSDF').inputs[0])
print(data)
(src/(name+'.json')).write_text(json.dumps(data,indent=2))
s.render.engine='CYCLES'
s.cycles.samples=3
s.render.resolution_percentage=100
s.render.resolution_x=880
s.render.resolution_y=560
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.71,.76,.87)
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.81,-.43,.12)
sun.data.energy=2.7
bpy.ops.object.light_add(type='POINT',location=(-1,-3,2.59))
bpy.context.object.data.energy=240
bpy.context.object.data.shadow_soft_size=1.33
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
views=[((2.18,-10.4,3.46),(0,0,1.94),38),((.337,-3,1.536),(-.843,0,1.264),24)] if name=='GuardPost' else [((-4.521,-18.4,4.51),(-.18,.32,2.64),35),((-.148,-6.057,1.8),(-2.69,.2,1.61),24)]
for i,(p,t,lens) in enumerate(views):
    cam.location=p
    cam.data.lens=lens
    cam.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(proof/(name+str(i)+'.png'))
    bpy.ops.render.render(write_still=True)
