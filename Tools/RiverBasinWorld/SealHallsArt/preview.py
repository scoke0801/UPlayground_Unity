"""저장한 작업용 장면을 기반으로 전경과 보행 시점 렌더."""
import bpy
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).parent
scene=bpy.data.scenes['SealHalls_Workshop'].copy()
scene.name='SealHalls_Review'
scene.render.engine='CYCLES'
scene.cycles.samples=3
scene.cycles.use_denoising=True
scene.cycles.max_bounces=3
scene.render.resolution_x=1000
scene.render.resolution_y=760
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.world=bpy.data.worlds.new('SH_Daylight')
scene.world.color=(.47,.56,.75)
lamp=bpy.data.lights.new('SH_Sun','SUN')
lamp.energy=3.8
lamp.angle=.095
sun=bpy.data.objects.new('SH_Sun',lamp)
sun.rotation_euler=(.52,-.51,-.62)
scene.collection.objects.link(sun)
for x,y in [(0,0),(0,-33),(0,33),(-36,0),(36,0)]:
    light=bpy.data.lights.new('SH_Glow','POINT')
    light.energy=18000 if x==y else 7400
    light.color=(1,.72,.42)
    light.shadow_soft_size=3
    point=bpy.data.objects.new('SH_Bounce',light)
    point.location=(x,y,7)
    scene.collection.objects.link(point)
cam=bpy.data.cameras.new('SH_View')
obj=bpy.data.objects.new('SH_View',cam)
scene.collection.objects.link(obj)
scene.camera=obj
for tag,eye,target,ortho in [('Exterior',(97,151,109),(0,0,4),153),('Gate',(4,-65,1.73),(0,-48,5),0),('Interior',(3,-15,1.85),(-3,17,6),0)]:
    obj.location=eye
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    cam.type='ORTHO' if ortho else 'PERSP'
    if ortho:cam.ortho_scale=ortho
    cam.lens=24
    scene.render.filepath=str(ROOT/(tag+'.png'))
    bpy.ops.render.render(scene=scene.name,write_still=True)
# 이 장면 링크만 끊고 원본 메시와 이름은 유지한다.
for o in list(scene.objects):
    if o.name.startswith('Roof_'):scene.collection.objects.unlink(o)
obj.location=(0,0,130)
obj.rotation_euler=(0,0,3.141592654)
cam.type='ORTHO'
cam.ortho_scale=106
scene.render.resolution_x=960
scene.render.resolution_y=960
scene.render.filepath=str(ROOT/'Plan.png')
bpy.ops.render.render(scene=scene.name,write_still=True)
for o in list(scene.objects):
    if o.type=='MESH':scene.collection.objects.unlink(o)
for i,key in enumerate(('Moon','Star','Sun','Ring','Shield','Gate','Portal','Button','Bridge')):
    o=bpy.data.scenes['SealHalls_Workshop'].objects['Seal_'+key].copy()
    scene.collection.objects.link(o)
    o.hide_render=False
    scale=2.6/max(o.dimensions)
    o.scale=(scale,)*3
    o.location=((1-i%3)*3,0,(1-i//3)*3)
    if key=='Gate':o.location.z-=1.3
    if i>=6:o.rotation_euler=(-1.02,0,0)
obj.location=(0,14,1.9)
obj.rotation_euler=(Vector((0,0,0))-obj.location).to_track_quat('-Z','Y').to_euler()
cam.ortho_scale=9.2
scene.render.filepath=str(ROOT/'Details.png')
bpy.ops.render.render(scene=scene.name,write_still=True)
result={'preview':scene.name}
