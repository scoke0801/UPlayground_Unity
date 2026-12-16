sc.render.engine='BLENDER_WORKBENCH'
use(preview)
sh.color_type='TEXTURE'
preview.node_tree.nodes.active=next(n for n in preview.node_tree.nodes if n.type=='TEX_IMAGE')
sc.frame_start=1;sc.frame_end=144;sc.render.fps=24
sc.render.resolution_x=600;sc.render.resolution_y=960
sc.display.render_aa='5'
cam.data.type='ORTHO';cam.data.ortho_scale=1.85
for frame in range(1,146):
    a=tau*(frame-1)/144
    cam.location=(4*sin(a),-4*cos(a),.85)
    cam.rotation_euler=(pi/2,0,a)
    cam.keyframe_insert(data_path='location',frame=frame)
    cam.keyframe_insert(data_path='rotation_euler',frame=frame)
sc.render.image_settings.media_type='VIDEO'
sc.render.image_settings.file_format='FFMPEG'
sc.render.ffmpeg.format='MPEG4'
sc.render.ffmpeg.codec='H264'
sc.render.ffmpeg.constant_rate_factor='HIGH'
sc.render.filepath=str(out/'Turntable.mp4')
bpy.ops.render.render(animation=True,scene=sc.name)
sc.frame_set(1)
cam.animation_data_clear()
sc.render.image_settings.media_type='IMAGE'
sc.render.image_settings.file_format='PNG'
