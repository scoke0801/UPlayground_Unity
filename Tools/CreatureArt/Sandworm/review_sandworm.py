import bpy
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[3]
out=root/'docs/work-status/evidence/sandworm'
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=12
sc.cycles.use_denoising=True
sc.render.resolution_x=1080
sc.render.resolution_y=640
sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new('Studio')
sc.world.use_nodes=True
sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.36,.32,.29,1)
sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.65
def aim(ob,target):
    ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
for pos,power,size in [((1,4,9),1250,6),((5,0,4),700,7),((-5,-3,5),1050,4)]:
    data=bpy.data.lights.new('Softbox','AREA')
    data.energy=power
    data.shape='DISK'
    data.size=size
    ob=bpy.data.objects.new('Softbox',data)
    sc.collection.objects.link(ob)
    ob.location=pos
    aim(ob,(0,0,1))
cam=bpy.data.cameras.new('Camera')
ob=bpy.data.objects.new('Camera',cam)
sc.collection.objects.link(ob)
sc.camera=ob
cam.type='ORTHO'
for name,pos,target,size in [('body',(12,8,6.3),(0,.12,1.04),13.3),('mouth-front',(0,12,1.47),(0,5.43,1.42),5.2),('mouth-oblique',(3.4,11.4,2.6),(0,5.18,1.43),5.6),('head-profile',(9,4.2,2.45),(0,4.05,1.36),6.0)]:
    ob.location=pos
    aim(ob,target)
    cam.ortho_scale=size
    sc.render.filepath=str(out/f'blender-{name}.png')
    bpy.ops.render.render(write_still=True)

