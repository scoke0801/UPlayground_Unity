"""리그 관절과 손발 실루엣을 Blender에서 검사한다. 실제 캐릭터 검수를 대체하지 않는다."""
import bpy
from pathlib import Path
from mathutils import Vector

OUT=Path('C:/UsingProject/UnityProject/UPlayground/docs/ArtSource/Animation/Signature')
def preview(label,frame,angle='threequarter'):
    source=bpy.data.scenes['Signature_'+label]
    rig=next(o for o in source.objects if o.type=='ARMATURE')
    source.frame_set(frame)
    scene=bpy.data.scenes.new('Preview_'+label+'_'+str(frame)+'_'+angle)
    bpy.context.window.scene=scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=16
    scene.render.resolution_x=700
    scene.render.resolution_y=700
    scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new(scene.name+'_World')
    scene.world.color=(0.17,0.17,0.17)
    body=bpy.data.materials.new(scene.name+'_Body');body.diffuse_color=(0.25,0.40,0.55,1)
    hand=bpy.data.materials.new(scene.name+'_Hand');hand.diffuse_color=(0.84,0.54,0.20,1)
    names={'Hips':'pelvis','Spine':'spine_01','Chest':'spine_02','UpperChest':'spine_03','Neck':'neck_01','Head':'head'}
    for side,suffix in [('Left','l'),('Right','r')]:
        for long,short in [('Shoulder','clavicle'),('UpperArm','upperarm'),('LowerArm','lowerarm'),('Hand','hand'),('UpperLeg','thigh'),('LowerLeg','calf'),('Foot','foot'),('Toes','ball')]:
            names[side+'_'+long]=short+'_'+suffix
    base=(rig.matrix_world@rig.pose.bones['root'].matrix).translation.copy() if 'root' in rig.pose.bones else Vector((0,0,0))
    def p(n):return (rig.matrix_world@rig.pose.bones[n if n in rig.pose.bones else names[n]].matrix).translation.copy()-base
    def sphere(position,radius,mat):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=radius,location=position)
        o=bpy.context.object;o.data.materials.append(mat)
    def segment(a,b,radius):
        a,b=Vector(a),Vector(b);delta=b-a
        bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=radius,depth=delta.length,location=(a+b)*0.5)
        o=bpy.context.object;o.rotation_mode='QUATERNION';o.rotation_quaternion=Vector((0,0,1)).rotation_difference(delta.normalized());o.data.materials.append(body)
    pairs=[('Hips','Spine',.10),('Spine','Chest',.13),('Chest','UpperChest',.14),('UpperChest','Neck',.12),('Neck','Head',.055)]
    for side in ['Left','Right']:
        pairs.extend([(side+'_Shoulder',side+'_UpperArm',.055),(side+'_UpperArm',side+'_LowerArm',.046),(side+'_LowerArm',side+'_Hand',.037),(side+'_UpperLeg',side+'_LowerLeg',.065),(side+'_LowerLeg',side+'_Foot',.045),(side+'_Foot',side+'_Toes',.045)])
    for a,b,r in pairs:segment(p(a),p(b),r)
    sphere(p('Head')+Vector((0,0,.09)),.12,body)
    for side in ['Left','Right']:sphere(p(side+'_Hand'),.055,hand)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0))
    floor=bpy.data.materials.new(scene.name+'_Floor');floor.diffuse_color=(.12,.12,.12,1);bpy.context.object.data.materials.append(floor)
    bpy.ops.object.camera_add(location={'threequarter':(2.5,-4,2),'side':(4,0,1.7),'front':(0,-4,1.7)}[angle])
    camera=bpy.context.object;camera.rotation_euler=(Vector((0,0,1.0))-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.type='ORTHO';camera.data.ortho_scale=2.5;scene.camera=camera
    for pos,energy in [((3,-4,5),700),((-3,-2,3),500)]:
        bpy.ops.object.light_add(type='AREA',location=pos);light=bpy.context.object;light.data.energy=energy;light.data.shape='DISK';light.data.size=4;light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
    path=OUT/label/'preview'/f'{label}_{frame:03d}_{angle}.png';path.parent.mkdir(parents=True,exist_ok=True)
    scene.render.filepath=str(path);bpy.ops.render.render(write_still=True)
    bpy.context.window.scene=source
    return str(path)
