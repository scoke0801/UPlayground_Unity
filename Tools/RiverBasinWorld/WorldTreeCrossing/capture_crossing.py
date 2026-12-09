"""저장한 세계수 검토 씬에서 수문과 이동 경로를 촬영한다."""
from pathlib import Path
import bpy
from mathutils import Vector

root=Path(__file__).resolve().parent
scene=next(s for s in bpy.data.scenes if s.objects.get('CrownBough'))
previous=bpy.context.window.scene
bpy.context.window.scene=scene
scene.render.engine='CYCLES'
scene.cycles.samples=3
scene.render.resolution_x=840
scene.render.resolution_y=540
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='JPEG'
world=bpy.data.worlds.new('수문길 검토 환경')
scene.world=world
world.use_nodes=True
world.node_tree.nodes.get('Background').inputs[0].default_value=(.46,.54,.61,1)
world.node_tree.nodes.get('Background').inputs[1].default_value=.8
sun=bpy.data.lights.new('수문길 검토광','SUN')
light=bpy.data.objects.new(sun.name,sun)
scene.collection.objects.link(light)
light.rotation_euler=(.56,-.47,-.65)
sun.energy=3.1
sun.angle=.18
camera_data=bpy.data.cameras.new('수문길 카메라')
camera=bpy.data.objects.new(camera_data.name,camera_data)
scene.collection.objects.link(camera)
scene.camera=camera
try:
    for name,eye,target,size in [
        ('Blender-Sluice.jpg',(9,41,11),(1,52,9.2),14.5),
        ('Blender-Fork.jpg',(1,15,25),(3,15,6),19),
        ('Blender-Route.jpg',(60,6,38),(3,24,4),64)]:
        camera.location=eye
        camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler()
        camera_data.type='ORTHO'
        camera_data.ortho_scale=size
        scene.render.filepath=str(root/name)
        bpy.ops.render.render(write_still=True)
finally:
    bpy.context.window.scene=previous
