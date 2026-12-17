"""저장한 결합본에서 내장 텍스처와 헤어 전체를 확인한다."""
import bpy
from math import sin,cos,radians
from mathutils import Vector
from pathlib import Path

out=Path('ArtSource/Hanbok/FaceLab/Petal').resolve()
if not bpy.app.background:
    raise RuntimeError('백그라운드 전용')
bpy.ops.wm.open_mainfile(filepath=str(out/'WithHair.blend'))
sc=bpy.context.scene
cam=sc.camera
target=Vector((0,.028,1.556))
for key,deg in [('front',0),('right',45),('side',90),('left',-45)]:
    cam.data.ortho_scale=.384
    a=radians(deg)
    cam.location=target+Vector((sin(a),-cos(a),0))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(out/('Portrait_'+key+'.png'))
    bpy.ops.render.render(write_still=True)
