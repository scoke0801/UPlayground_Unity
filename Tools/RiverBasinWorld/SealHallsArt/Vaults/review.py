"""합성한 외부와 실제 출입 시야의 렌더 샘플."""
import bpy
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).parent
s=bpy.data.scenes[sorted(s.name for s in bpy.data.scenes if s.name.startswith('SealVaults_Assembly'))[-1]]
scene=bpy.data.scenes.new('Vaults_Review')
offsets={'Library':(0,-36,0),'Vestibule':(40,0,0),'Crypt':(0,28,0),'Gallery':(-32,0,0)}
for o in s.objects:
    obj=o.copy()
    scene.collection.objects.link(obj)
    obj.location=offsets.get(o.name.split('_')[-1][:].split('.')[0],(0,0,0))
code=(ROOT.parent/'preview.py').read_text(encoding='utf-8')
exec(code[code.index("scene.render.engine"):code.index('for tag,eye,target,ortho')].replace("(0,-33),(0,33),(-36,0),(36,0)","(-3,-42),(0,38),(-40,0),(44,3),(76,0),(0,-72),(-68,0),(0,64)").replace("7400","5800").replace("(x,y,7)","(x,y,5.2)"))
scene.world.color=(.68,.76,.94)
lamp.energy=4.6
sun.rotation_euler=(.34,.59,.57)
scene.render.resolution_x=1050
scene.render.resolution_y=750
scene.cycles.samples=2
for tag,eye,target,orth in [('Aerial',(113,137,139),(0,0,5),252),('West',(95,4,1.7),(80,0,5),0),('North',(-1,-31,1.72),(-4,-45,4),0),('RoofPlan',(0,0,211),(0,0,0),192)]:
    obj.location=eye
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
    cam.type='ORTHO' if orth else 'PERSP'
    if orth:cam.ortho_scale=orth
    cam.lens=20
    if tag=='RoofPlan':
        obj.rotation_euler=(0,0,3.141592654)
        scene.render.resolution_y=1050
    scene.render.filepath=str(ROOT/(tag+'.png'))
    bpy.ops.render.render(scene=scene.name,write_still=True)
result={'preview':scene.name}
temp=list(scene.objects)
world=scene.world
bpy.data.scenes.remove(scene)
for o in temp:
    m=o.data
    if not o.users:
        bpy.data.objects.remove(o)
        if not m.users:
            if isinstance(m,bpy.types.Camera):bpy.data.cameras.remove(m)
            elif isinstance(m,bpy.types.Light):bpy.data.lights.remove(m)
if not world.users:bpy.data.worlds.remove(world)
