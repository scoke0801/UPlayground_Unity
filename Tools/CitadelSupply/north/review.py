# FBX 두 파일의 앵커를 비교하고 경비·운반·수감자 지점을 검사한다.
from pathlib import Path
import sys,bpy,json
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
src=Path(__file__).resolve().parent
root=src.parents[2]
name=sys.argv[sys.argv.index('--')+1]
s=bpy.context.scene
assert not s.objects
bpy.ops.import_scene.fbx(filepath=str(src/(name+'.fbx')),use_image_search=False)
report={'meshes':{},'points':{}}
for ob in s.objects:
    ob.hide_render=not ob.name.endswith('0')
    if ob.type=='EMPTY':
        report['points'][ob.name]=list(ob.matrix_world.translation)
        continue
    mesh=ob.data
    stats=report['meshes'][ob.name]={'tris':len(mesh.loop_triangles)}
    if ob.name.startswith('COL_'):
        bvh=BVHTree.FromPolygons([ob.matrix_world@vert.co for vert in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
        continue
    stats['materials']=[m.name for m in mesh.materials]
    assert stats['materials']==(['Supply'] if ob.name.startswith('VIS_') else ['Guild_Plaster'])
    uv=mesh.uv_layers.active.data
    flat=0
    for tri in mesh.loop_triangles:
        a,b,c=[V(uv[i].uv) for i in tri.loops]
        flat+=abs((b-a).cross(c-a))<1e-10
    stats['flatUV']=flat
    assert not flat
assert len(report['meshes'])==7
paths={'Jail':[(0,-7.98,0,1.102),(-5.35,1.102,5.35,1.102)],'Barracks':[(0,-3.42,0,2.151)],'Bakehouse':[(-1.63,-4.12,-1.63,1.832)]}
garden=name in ('TeaGarden','WatchGarden')
if garden:paths[name]=[(0,-3.012,0,1.839)]
checks=[]
for x0,y0,x1,y1 in paths[name]:
    for j in range(101):
        for side in (-.5,-.25,0,.25,.5):
            x=x0+(x1-x0)*j/100+(side if x0==x1 else 0)
            y=y0+(y1-y0)*j/100+(side if y0==y1 else 0)
            checks.append((x,y))
for p in report['points'].values():
    for dx in (-.45,0,.45):
        for dy in (-.45,0,.45):checks.append((p[0]+dx,p[1]+dy))
report['rays']=len(checks)
report['blocked']=[(x,y) for x,y in checks if bvh.ray_cast(V((x,y,.124)),V((0,0,1)),2.0)[0] is not None]
if name=='Jail':
    assert all(bvh.ray_cast(V((x,1.05,1.27)),V((0,1,0)),1.6)[0] is not None for x in (-4.45,0,4.45))
    report['cellBars']=3
old=bpy.data.scenes.new('Original')
bpy.context.window.scene=old
original='Assets/08.Models/WorldCities/Stonegate/Prop_Pavilion.fbx' if garden else 'Assets/08.Models/Environment/CitadelExpansion/RB_'+name+'.fbx'
bpy.ops.import_scene.fbx(filepath=str(root/original),use_image_search=False)
before={o.name.split('.')[0]:list(o.matrix_world.translation) for o in old.objects if o.type=='EMPTY'}
if garden:
    report['originalPavilionTriangles']=sum(len(o.data.loop_triangles) for o in old.objects if o.type=='MESH')
    assert (V(report['points']['Entry'])-V((0,-2.86,.02))).length<.001
else:
    assert before==report['points'],(before,report['points'])
    report['originalPointsEqual']=True
print(report,flush=True)
(src/(name+'.json')).write_text(json.dumps(report,indent=2))
bpy.context.window.scene=s
for mat in bpy.data.materials:
    if mat.name not in ('Supply','Guild_Plaster'):continue
    p=src.parent/'export/Supply.png' if mat.name=='Supply' else root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png'
    node=mat.node_tree.nodes.new('ShaderNodeTexImage')
    node.image=bpy.data.images.load(str(p))
    mat.node_tree.links.new(node.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])
s.render.engine='CYCLES'
s.cycles.samples=2
s.render.resolution_percentage=100
s.render.resolution_x=720
s.render.resolution_y=480
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.71,.76,.87)
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.81,-.43,.12)
sun.data.energy=2.7
bpy.ops.object.light_add(type='POINT',location=(-1,-3,2.59))
bpy.context.object.data.energy=430
bpy.context.object.data.shadow_soft_size=1.33
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
p,t=((3.97,-11.42,4.635),(0,0,1.94)) if garden else {'Jail':((-7,-23.4,12.63),(0,0,1.7)),'Barracks':((-4.38,-18.8,6.2),(0,0,2.03)),'Bakehouse':((5.038,-16.6,5.724),(-.58,0,2.48))}[name]
cam.location=p
cam.data.lens=37
cam.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
s.render.filepath=str(src/(name+'.png'))
bpy.ops.render.render(write_still=True)
