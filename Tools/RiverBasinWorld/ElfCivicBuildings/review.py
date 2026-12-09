"""저장된 Blender 원본에서 다섯 건물의 외관·실내 연락판을 촬영한다."""
from pathlib import Path
import bpy
from mathutils import Vector

root=Path(bpy.data.filepath).parent
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=3
scene.render.resolution_x=650
scene.render.resolution_y=475
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='JPEG'
world=bpy.data.worlds.new('검토 환경')
scene.world=world
world.use_nodes=True
world.node_tree.nodes.get('Background').inputs[0].default_value=(.48,.52,.54,1)
sun=bpy.data.lights.new('검토광','SUN')
light=bpy.data.objects.new(sun.name,sun)
scene.collection.objects.link(light)
light.rotation_euler=(.55,-.48,-.56)
sun.energy=3.0
sun.angle=.14
cam=bpy.data.cameras.new('검토 카메라')
eye=bpy.data.objects.new(cam.name,cam)
scene.collection.objects.link(eye)
scene.camera=eye
collections=[c for c in bpy.data.collections if c.name.startswith('SM_Elf')]
for c in collections:
    for other in collections:
        other.hide_render=other!=c
    cx=next(iter(c.objects)).location.x
    for inside in [False,True]:
        eye.location=Vector((cx+(.0 if inside else 5.8),-3 if inside else -15,1.72 if inside else 6.8))
        target=Vector((cx,1.6 if inside else 0,1.08 if inside else 3.0))
        eye.rotation_euler=(target-eye.location).to_track_quat('-Z','Y').to_euler()
        cam.type='PERSP' if inside else 'ORTHO'
        cam.ortho_scale=13.3
        cam.lens=18
        scene.render.filepath=str(root/(c.name+('_Interior' if inside else '_Exterior')+'.jpg'))
        bpy.ops.render.render(write_still=True)
