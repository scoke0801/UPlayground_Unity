import bpy
from pathlib import Path
from mathutils import Vector
from io_scene_fbx import parse_fbx
src=Path(bpy.data.filepath).parent
exported=src/'Sandworm_Rigged.fbx'
if not exported.exists():
    exported=src.parents[2]/'Assets/08.Models/Characters/Runtime/Monster/Sandworm/Sandworm.fbx'
root,_=parse_fbx.parse(str(exported))
objects=next(o for o in root.elems if o.id==b'Objects')
takes=[o.props[1].split(b'\x00')[0].decode() for o in objects.elems if o.id==b'AnimationStack']
print("TAKES",takes)
assert len(takes)==9
scene=bpy.context.scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
rig.animation_data.action=bpy.data.actions['Breach_Cycle']
rig.animation_data.action_slot=bpy.data.actions['Breach_Cycle'].slots[0]
out=src.parents[2]/'docs/work-status/evidence/sandworm'
out.mkdir(exist_ok=True,parents=True)
scene.render.engine='CYCLES'
scene.cycles.samples=2
scene.render.resolution_x=560
scene.render.resolution_y=320
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new("검수 조명")
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.77,.77,.77,1)
cam=bpy.data.cameras.new('검수 카메라')
ob=bpy.data.objects.new(cam.name,cam)
scene.collection.objects.link(ob)
scene.camera=ob
cam.type='ORTHO'
cam.ortho_scale=14
for f in [0,27,35,38,45,93,114]:
    scene.frame_set(f)
    pts=[rig.pose.bones[n].head.copy() for n in ['Head','Neck']]
    print("FRAME",f,[[round(v,3) for v in p] for p in pts])
    if f not in [27,38,45]: continue
    for view,pos in [('side',(15,5,3)),('front',(3,15,4))]:
        ob.location=pos
        ob.rotation_euler=(Vector((0,0,-.55))-ob.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(out/f'rig-{view}-{f:03}.jpg')
        scene.render.image_settings.file_format='JPEG'
        bpy.ops.render.render(write_still=True)
