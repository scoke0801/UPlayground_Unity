"""전신 합본에서 표정·시선·고개 회전의 연결을 확인하는 Blender 전용 영상."""
from pathlib import Path
from math import sin,cos,pi,radians,exp
from mathutils import Vector, Matrix
import bpy
if not bpy.app.background:
    raise RuntimeError('백그라운드 전용')
out=Path('ArtSource/Hanbok/FaceLab/Silk').resolve()
bpy.ops.wm.open_mainfile(filepath=str(out/'Maehwa.blend'))
sc=bpy.context.scene
cam=sc.camera
rig=sc.objects['Hanbok']
keys=sc.objects['MH_Head'].data.shape_keys
sc.render.fps=30
sc.frame_start=1
sc.frame_end=120
sc.render.resolution_x=sc.render.resolution_y=720
sc.cycles.samples=5
sc.render.use_persistent_data=True
def rotate(name,amount,tilt=0):
    p=rig.pose.bones[name]
    local=p.bone.matrix_local.to_3x3()
    p.matrix_basis=(local.inverted()@Matrix.Rotation(radians(amount),3,'Z')@Matrix.Rotation(radians(tilt),3,'X')@local).to_4x4()
    p.keyframe_insert(data_path='rotation_quaternion',frame=f)
for f in range(1,122):
    t=(f-1)/120
    a=2*pi*t
    angle=sin(a)
    rotate('Head',21*angle,3.4*sin(2*a))
    rotate('Neck',7*angle)
    rotate('Chest',3*angle,1.3*(1-cos(a)))
    for side in ('Left','Right'):
        rotate(side+'Eye',6*sin(a+.58),1.8*sin(2*a))
    blink=sum(exp(-((f-mid)/2.15)**2) for mid in (24,91))
    for key,value in [('Blink_Left',blink),('Blink_Right',blink),('Smile',.92*(.5-.5*cos(a))**2),('BrowUp',.28*(.5-.5*cos(a)))]:
        k=keys.key_blocks[key]
        k.value=value
        k.keyframe_insert(data_path='value',frame=f)
    target=Vector((0,0,1.49))
    cam.location=target+Vector((-sin(.245*angle),-cos(.245*angle),.04))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=.428+.042*(1-cos(a))
    cam.keyframe_insert(data_path='location',frame=f)
    cam.keyframe_insert(data_path='rotation_euler',frame=f)
    cam.data.keyframe_insert(data_path='ortho_scale',frame=f)
for data in (rig,keys,cam,cam.data):
    data.animation_data.action.use_fake_user=True
sc.frame_set(1)
sc.render.image_settings.media_type='VIDEO'
sc.render.image_settings.file_format='FFMPEG'
sc.render.ffmpeg.format='MPEG4'
sc.render.ffmpeg.codec='H264'
sc.render.ffmpeg.constant_rate_factor='HIGH'
sc.render.filepath=str(out/'Portrait.mp4')
bpy.ops.render.render(animation=True,scene=sc.name)
