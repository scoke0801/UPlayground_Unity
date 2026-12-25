from pathlib import Path
import bpy,sys,json
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
src=Path(__file__).resolve().parent
root=src.parents[2]
name=sys.argv[sys.argv.index('--')+1]
s=bpy.context.scene
assert not s.objects
bpy.ops.import_scene.fbx(filepath=str(src/(name+'.fbx')),use_image_search=False)
data={}
for ob in s.objects:
    ob.hide_render=not ob.name.endswith('0')
    if ob.type=='EMPTY':
        data[ob.name]=list(ob.matrix_world.translation)
        continue
    mesh=ob.data
    item=data[ob.name]={'tris':len(mesh.loop_triangles)}
    if ob.name.startswith('COL_'):
        bvh=BVHTree.FromPolygons([ob.matrix_world@vert.co for vert in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
        continue
    item['materials']=[m.name for m in mesh.materials]
    assert item['materials']==[{'VIS':'Supply','Stone':'StonegateEast','Lime':'Guild_Plaster'}[ob.name.split('_')[0]]]
    uv=mesh.uv_layers.active.data
    flat=0
    for tri in mesh.loop_triangles:
        a,b,c=[V(uv[i].uv) for i in tri.loops]
        flat+=abs((b-a).cross(c-a))<1e-10
    item['flatUV']=flat
    assert not flat
    if name=='Furnishings':
        assert (ob.matrix_world @ V((1,2,3))-V((1,-3,2))).length<.0001,ob.matrix_world
        ob.hide_render=ob.name!='VIS_CourtyardFarm_Clay_LOD0'
if name=='Furnishings':
    assert len(data)==45
if name=='OuterHome':
    tests=[]
    for i in range(101):
        for delta in (-.831,-.42,0,.42,.831):
            tests.extend([(-.971+delta,-4.9+.098*i,1.017),(-.971-.067*i,delta,1.289)])
    data['rays']=len(tests)
    data['blocked']=[p for p in tests if bvh.ray_cast(V(p),V((0,0,1)),3.705)[0] is not None]
print(data,flush=True)
(src/(name+'.json')).write_text(json.dumps(data,indent=2))
for mat in bpy.data.materials:
    if mat.name not in ('Supply','Guild_Plaster','StonegateEast'):continue
    p=src.parent/'export/Supply.png' if mat.name=='Supply' else root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png'
    node=mat.node_tree.nodes.new('ShaderNodeTexImage')
    if mat.name=='StonegateEast':p=root/'Assets/04.Images/Environment/WorldCities/Stonegate/StonegateAtlas.png'
    node.image=bpy.data.images.load(str(p))
    mat.node_tree.links.new(node.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs[0])
s.render.engine='CYCLES'
s.cycles.samples=3
s.render.resolution_percentage=100
s.render.resolution_x=720
s.render.resolution_y=555
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.71,.76,.87)
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.81,-.43,.12)
sun.data.energy=2.7
bpy.ops.object.light_add(type='POINT',location=(-1,-3,2.59))
bpy.context.object.data.energy=376
bpy.context.object.data.shadow_soft_size=1.33
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
p,t={'Furnishings':((-1.47,-.61,1.67),(-2.5,-.11,1.145)),'CourtyardWell':((3.63,-9.1,4.123),(0,0,1.974)),'OuterHome':((-10.181,-22,8.257),(-2.11,0,4.3)),'CornerTower':((13.689,-26.5,15.21),(0,0,8.98))}[name]
cam.location=p
if name=='CornerTower':
    cam.location=(16,-32,17)
    t=(0,0,8)
if name=='OuterHome' and 'bed' in sys.argv:
    p,t=(.064,-1.343,3.974),(3.78,.122,1.755)
    cam.location=p
    name='OuterHomeBed'
    bpy.ops.object.light_add(type='POINT',location=(2.097,-.416,4.611))
    bpy.context.object.data.energy=427
    bpy.context.object.data.shadow_soft_size=1.12
cam.data.lens=37
cam.rotation_euler=(V(t)-V(p)).to_track_quat('-Z','Y').to_euler()
s.render.filepath=str(src/(name+'.png'))
bpy.ops.render.render(write_still=True)
