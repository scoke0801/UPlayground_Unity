import bpy
from pathlib import Path
D=Path(__file__).resolve().parent
E=D.parents[2]/'docs/work-status/evidence/stump-treant'
sc=bpy.context.scene;sc.render.fps=30
sc.render.resolution_x=4*320;sc.render.resolution_y=7*320;sc.render.resolution_percentage=100
sc.view_settings.view_transform='Standard';sc.render.use_sequencer=True
ed=sc.sequence_editor_create()
poses={'Move':[1,8,15,22],'Hit':[1,3,6,14],'Hurt':[1,4,17,33],'Die':[1,17,30,57],'Attack01':[1,13,17,25],'Attack02':[1,19,26,36],'Attack03':[1,12,19,29]}
for row,(name,fs) in enumerate(poses.items()):
 for column,frame in enumerate(fs):
  st=ed.strips.new_movie(name=name,filepath=str(E/('blender-animation-'+name+'.mp4')),channel=1+column+row*4,frame_start=2-frame,fit_method='ORIGINAL')
  assert st.frame_duration>=frame
  st.transform.offset_x=(column-1.5)*320;st.transform.offset_y=(3-row)*320
sc.frame_set(1);sc.render.filepath=str(E/'blender-animation-poses.jpg')
sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=90
bpy.ops.render.render(write_still=True)
