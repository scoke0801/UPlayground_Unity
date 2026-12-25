"""Tripo 입력 형상과 최종 수작업 모델을 구분하기 위한 비교 렌더."""
from pathlib import Path
import bpy
from mathutils import Vector

src=Path(bpy.data.filepath).resolve().parent
proof=src.parents[1]/'docs/work-status/evidence/citadel/supply'
s=bpy.context.scene
assert not s.objects
bpy.ops.import_scene.gltf(filepath=str(src/'WeighHouseRaw.glb'))
points=[]
for ob in s.objects:
    if ob.type!='MESH':continue
    print(ob.name,len(ob.data.loop_triangles),list(ob.dimensions),len(ob.data.uv_layers))
    points.extend(ob.matrix_world@Vector(p) for p in ob.bound_box)
lo=Vector([min(p[i] for p in points) for i in range(3)])
hi=Vector([max(p[i] for p in points) for i in range(3)])
target=(hi+lo)*.5
s.render.engine='CYCLES'
s.cycles.samples=5
s.render.resolution_percentage=100
s.render.resolution_x=900
s.render.resolution_y=720
s.world=bpy.data.worlds.new('Studio')
s.world.color=(.65,.68,.75)
bpy.ops.object.light_add(type='SUN')
light=bpy.context.object
light.rotation_euler=(.54,-.51,.31)
light.data.energy=3
bpy.ops.object.camera_add()
cam=bpy.context.object
s.camera=cam
for name,p in [('raw-front',(.33,-1,.21)),('raw-back',(-.63,1,.35))]:
    cam.location=target+Vector(p).normalized()*(hi-lo).length*1.48
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(proof/(name+'.png'))
    bpy.ops.render.render(write_still=True)
