"""기존 홀을 임시 복사로 이격해 회랑 연결과 마당 실루엣을 확인한다."""
from pathlib import Path
import bpy
from mathutils import Vector
ROOT=Path(__file__).parent
code=(ROOT.parent/'preview.py').read_text(encoding='utf-8')
exec(code[code.index('scene=bpy.data'):code.index('for tag,eye,target,ortho')].replace('SealHalls_Workshop','SealPassages_Workshop').replace('SealHalls_Review','Passages_Review'),globals())
with bpy.data.libraries.load(str(ROOT.parent/'SealHalls.blend')) as (src,dst):
    dst.objects=[n for n in src.objects if n.startswith(('Floor_','Wall_','Roof_','Decor_'))]
offsets={'Library':(0,-36,0),'Vestibule':(40,0,0),'Crypt':(0,28,0),'Gallery':(-32,0,0),'Sanctum':(0,0,0)}
for o in dst.objects:
    scene.collection.objects.link(o)
    o.location=offsets[o.name.split('_')[-1]]
scene.world.color=(.87,.9,1)
scene.render.resolution_x=1100
scene.render.resolution_y=830
scene.cycles.samples=2
for tag,eye,target,orth in [('Passages',(117,156,145),(0,0,0),239),('North',(-1,-29,1.8),(-4,-45,3.4),0),('Plan',(0,0,218),(0,0,0),189)]:
    obj.location=eye
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    cam.type='ORTHO' if orth else 'PERSP'
    if orth:cam.ortho_scale=orth
    cam.lens=19
    if tag=='Plan':
        obj.rotation_euler=(0,0,3.141592654)
        scene.render.resolution_y=1100
        for o in dst.objects:
            if o.name.startswith('Roof_'):scene.collection.objects.unlink(o)
    scene.render.filepath=str(ROOT/(tag+'.png'))
    bpy.ops.render.render(scene=scene.name,write_still=True)
result={'preview':scene.name}
temp=[o for o in scene.objects if o.type in ('CAMERA','LIGHT')]
world=scene.world
bpy.data.scenes.remove(scene)
for o in temp+dst.objects:
    m=o.data
    if not o.users:
        bpy.data.objects.remove(o)
        if not m.users:
            if isinstance(m,bpy.types.Mesh):bpy.data.meshes.remove(m)
            elif isinstance(m,bpy.types.Camera):bpy.data.cameras.remove(m)
            elif isinstance(m,bpy.types.Light):bpy.data.lights.remove(m)
if not world.users:bpy.data.worlds.remove(world)
