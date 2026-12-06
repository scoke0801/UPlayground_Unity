import bpy, json, hashlib
from pathlib import Path
from mathutils import Vector
D=Path(__file__).resolve().parent
E=D.parents[2]/'docs/work-status/evidence/stump-treant'
sc=bpy.context.scene;sc.render.fps=30
path=D/'StumpTreant.fbx'
bpy.ops.import_scene.fbx(filepath=str(path),anim_offset=0)
rig=next(o for o in bpy.context.selected_objects if o.type=='ARMATURE')
ob=next(o for o in bpy.context.selected_objects if o.type=='MESH')
def points():
 obj=ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
 return [obj.matrix_world@v.co for v in obj.data.vertices]
def delta(first,second):return max((a-b).length for a,b in zip(first,second))
report={'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'fps':sc.render.fps,'bones':len(rig.pose.bones),'vertices':len(ob.data.vertices),'triangles':len(ob.data.polygons),'max_weight_sum_error':max(abs(1-sum(g.weight for g in v.groups)) for v in ob.data.vertices),'clips':{}}
for act in bpy.data.actions:
 name=act.name.split('|')[-1];ad=rig.animation_data;ad.action=act;ad.action_slot=act.slots[0];a,b=map(int,act.frame_range)
 sc.frame_set(a);first=points();min_z=1000;max_travel=0;rootmax=0
 for f in range(a,b+1):
  sc.frame_set(f);coords=points()
  min_z=min(min_z,min(v.z for v in coords));max_travel=max(max_travel,delta(first,coords));rootmax=max(rootmax,(rig.matrix_world@rig.pose.bones['Root'].head).length)
 item={'sample_intervals':b-a,'duration_seconds':(b-a)/30,'max_vertex_travel_m':round(max_travel,5),'minimum_ground_z_m':round(min_z,6),'max_root_origin_distance_m':round(rootmax,6),'endpoint_delta_m':round(delta(first,coords),6)}
 if name=='Die':
  sc.frame_set(b-10);item['last_ten_intervals_delta_m']=round(delta(coords,points()),6)
 report['clips'][name]=item
assert len(report['clips'])==7 and report['triangles']==19070
assert report['max_weight_sum_error']<1e-5
assert report['clips']['Move']['endpoint_delta_m']<1e-4
assert report['clips']['Die']['last_ten_intervals_delta_m']<1e-4
assert all(c['minimum_ground_z_m']>=-1e-5 for c in report['clips'].values())
assert all(c['max_vertex_travel_m']>.05 and c['max_root_origin_distance_m']<.0001 for c in report['clips'].values())
(E/'blender-animation-check.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(report)
