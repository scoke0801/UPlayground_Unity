import bpy, math, json, sys
from pathlib import Path
from mathutils import Vector
D=Path(bpy.data.filepath).parent
E=D.parents[2]/'docs/work-status/evidence/stump-treant'
sc=bpy.context.scene
rig=bpy.data.objects['StumpTreantRig'];ad=rig.animation_data;col=bpy.data.collections['StumpTreant_Visual']
def bind(act):
 ad.action=act;ad.action_slot=act.slots[0]
def floor():
 dg=bpy.context.evaluated_depsgraph_get()
 return min(v.co.z for ob in col.objects for v in ob.evaluated_get(dg).data.vertices)
def check():
 for name in ('Move','Die','Attack01','Attack02','Attack03'):
  act=bpy.data.actions[name];bind(act);end=int(act.frame_range[1]);samples={}
  for i in range(1,end+1,4):
   sc.frame_set(i);samples[i]=round(floor(),3)
  print(name,samples)
if '--check' in sys.argv:check()
else:
 sc.camera.location=(1.18,-2.58,1.47);sc.camera.rotation_euler=(Vector((.06,0,.475))-sc.camera.location).to_track_quat('-Z','Y').to_euler();sc.camera.data.ortho_scale=1.58
 bpy.ops.mesh.primitive_plane_add(size=200);plane=bpy.context.object
 mat=bpy.data.materials.new('바닥');mat.diffuse_color=(.15,.135,.12,1);plane.data.materials.append(mat);plane.location.z=-.01
 sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.use_denoising=True;sc.render.use_persistent_data=True
 sc.render.resolution_x=320;sc.render.resolution_y=320;sc.render.resolution_percentage=100
 sc.render.image_settings.media_type='VIDEO';sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264'
 for name in ('Move','Hit','Hurt','Die','Attack01','Attack02','Attack03'):
  if '--only' in sys.argv and name!=sys.argv[sys.argv.index('--only')+1]:
   continue
  target=Vector((.18,0,.51)) if name=='Die' else Vector((.06,0,.475))
  sc.camera.rotation_euler=(target-sc.camera.location).to_track_quat('-Z','Y').to_euler()
  sc.camera.data.ortho_scale=1.82 if name=='Die' else 1.58
  act=bpy.data.actions[name];bind(act);sc.frame_start=1;sc.frame_end=int(act.frame_range[1]);sc.frame_set(1)
  sc.render.filepath=str(E/('blender-animation-'+name+'.mp4'))
  bpy.ops.render.render(animation=True)
