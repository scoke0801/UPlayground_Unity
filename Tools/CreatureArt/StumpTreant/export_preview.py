import bpy,sys,json,bmesh
from pathlib import Path
from mathutils import Vector
D=Path(bpy.data.filepath).parent
E=D.parents[2]/'docs/work-status/evidence/stump-treant'
sc=bpy.data.scenes['StumpTreant_Studio']
bpy.context.window.scene=sc
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   sp=area.spaces.active;sp.region_3d.view_rotation=sc.camera.rotation_euler.to_quaternion()
   sp.region_3d.view_location=(0,0,.49);sp.region_3d.view_distance=1.8;sp.shading.color_type='MATERIAL'
col=bpy.data.collections['StumpTreant_Visual'];obs=list(col.objects)
verts=[tuple(v.co) for ob in obs for v in ob.data.vertices]
bounds=[[min(p[i] for p in verts),max(p[i] for p in verts)] for i in range(3)]
bad=[];tris=0
for ob in obs:
 bm=bmesh.new();bm.from_mesh(ob.data)
 bmesh.ops.triangulate(bm,faces=list(bm.faces),quad_method='BEAUTY',ngon_method='BEAUTY')
 bm.normal_update();bm.to_mesh(ob.data);ob.data.update()
 if any(not e.is_manifold for e in bm.edges) or any(f.calc_area()<1e-12 for f in bm.faces):bad.append(ob.name)
 bm.free();ob.data.calc_loop_triangles();tris+=len(ob.data.loop_triangles)
stats=dict(parts=len(obs),tris=tris,bounds=bounds,topology_issues=bad,uv_missing=[o.name for o in obs if not o.data.uv_layers],packed_images=[im.name for im in bpy.data.images if im.packed_file],materials=[m.name for m in bpy.data.materials if m.name.startswith('MAT_')])
print(stats,flush=True)
if bad:
 raise ValueError(f'삼각형 메시 검사 실패: {bad}')
for obj in bpy.context.selected_objects:obj.select_set(False)
for obj in obs:obj.select_set(True)
bpy.context.view_layer.objects.active=next(o for o in obs if o.name.startswith('Heartwood'))
bpy.ops.object.join();joined=bpy.context.object;joined.name='StumpTreant_Visual'
rig=bpy.data.objects['StumpTreantRig']
rig.select_set(True)
for track in rig.animation_data.nla_tracks:
 track.mute=False
bpy.ops.export_scene.fbx(filepath=str(D/'StumpTreant.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=False,add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='STRIP')
for track in rig.animation_data.nla_tracks:
 track.mute=True
sc.frame_set(1)
(E/'blender-mesh-check.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
for view,pos in [('front',(.68,-2.6,1.67)),('rear',(-1.3,2.6,1.58))]:
 sc.camera.location=pos;sc.camera.rotation_euler=(Vector((0,0,.485))-sc.camera.location).to_track_quat('-Z','Y').to_euler()
 sc.render.filepath=str(E/('blender-'+view+'.png'));bpy.ops.render.render(write_still=True)
