import bpy, math
from pathlib import Path
from mathutils import Vector
scene=bpy.context.scene
rig=scene.objects['Sandworm_Rig']
rig.animation_data.action=bpy.data.actions['Breach_Cycle']
rig.animation_data.action_slot=rig.animation_data.action.slots[0]
meshes=[o for o in scene.objects if o.type=='MESH']
out=Path(bpy.data.filepath).parents[3]/'docs/work-status/evidence/sandworm'
for f in [0,6,12,18,22,27,30,35,45]:
    scene.frame_set(f)
    head=rig.pose.bones['Head']
    mouth=head.matrix @ Vector((0,1.37,0))
    graph=bpy.context.evaluated_depsgraph_get()
    z={}
    for o in meshes:
        g=o.evaluated_get(graph)
        name=o.name.split('_')[0]
        z[name]=max(z.get(name,-99),max((g.matrix_world@v.co).z for v in g.data.vertices))
    print('MOUTH',f,tuple(round(v,2) for v in mouth),{k:round(v,2) for k,v in z.items()})
scene.render.engine='CYCLES'
scene.cycles.samples=12
scene.render.resolution_x=620
scene.render.resolution_y=400
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('검수')
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.85,.85,.85,1)
scene.world.node_tree.nodes.get('Background').inputs[1].default_value=.24
lamp=bpy.data.lights.new('측면광','AREA')
lamp.energy=850
lamp.shape='DISK'
lamp.size=4
light=bpy.data.objects.new(lamp.name,lamp)
scene.collection.objects.link(light)
light.location=(-4,4,7)
light.rotation_euler=(Vector((0,5,0))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.04324))
ground=bpy.context.object
mat=bpy.data.materials.new('검수 지면')
mat.diffuse_color=(.44,.28,.12,1)
ground.data.materials.append(mat)
cam=bpy.data.cameras.new('검수')
ob=bpy.data.objects.new('검수',cam)
scene.collection.objects.link(ob)
scene.camera=ob
cam.type='ORTHO'
cam.ortho_scale=7.4
for f in [6,27,35]:
    scene.frame_set(f)
    for view,pos in [('oblique',(5,11,5)),('top',(0,5.051,12))]:
        ob.location=pos
        ob.rotation_euler=(Vector((0,5.05,.25))-ob.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(out/f'mouth-tell-{view}-{f:03}.jpg')
        scene.render.image_settings.file_format='JPEG'
        bpy.ops.render.render(write_still=True)
