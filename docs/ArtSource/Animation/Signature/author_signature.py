"""구매 리그를 보존하면서 시그니처의 부족한 팔 동작만 별도 베이크한다."""
import bpy
import math
import json
import re
from pathlib import Path
from mathutils import Vector, Matrix, Quaternion

ROOT = Path('C:/UsingProject/UnityProject/UPlayground')
OUT = ROOT / 'docs/ArtSource/Animation/Signature'

def smooth(a, b, x):
    t = min(1.0, max(0.0, (x-a)/(b-a)))
    return t*t*(3-2*t)

def world(rig, name):
    return (rig.matrix_world @ rig.pose.bones[name].matrix).translation.copy()

def turn_bone(rig, name, destination, tip_name):
    bone = rig.pose.bones[name]
    mat = rig.matrix_world @ bone.matrix
    v = world(rig, tip_name) - mat.translation
    w = Vector(destination) - mat.translation
    if v.length < 1e-6 or w.length < 1e-6:
        return
    rot = v.rotation_difference(w)
    m = rot.to_matrix().to_4x4() @ mat
    m.translation = mat.translation
    bone.matrix = rig.matrix_world.inverted() @ m
    bpy.context.view_layer.update()

def limb(rig, upper, lower, end, destination, pole):
    shoulder = world(rig, upper)
    elbow = world(rig, lower)
    wrist = world(rig, end)
    length_a = (elbow-shoulder).length
    length_b = (wrist-elbow).length
    target = Vector(destination)
    offset = target - shoulder
    distance = min(max(offset.length, abs(length_a-length_b)+0.001), length_a+length_b-0.002)
    direction = offset.normalized()
    target = shoulder + direction * distance
    projection = Vector(pole)-shoulder
    projection -= direction * projection.dot(direction)
    if projection.length < 1e-5:
        projection = Vector((1,0,0))
    projection.normalize()
    axial = (length_a*length_a-length_b*length_b+distance*distance)/(2*distance)
    lateral = math.sqrt(max(0.0, length_a*length_a-axial*axial))
    desired_elbow = shoulder+direction*axial+projection*lateral
    turn_bone(rig, upper, desired_elbow, lower)
    turn_bone(rig, lower, target, end)
    return (world(rig,end)-target).length

def arm(rig, side, target, pole):
    return limb(rig, side+'_UpperArm', side+'_LowerArm', side+'_Hand', target, pole)

def create_scene(label, source):
    previous=bpy.data.scenes.get('Signature_'+label)
    if previous:
        bpy.data.scenes.remove(previous)
    scene = bpy.data.scenes.new('Signature_'+label)
    bpy.context.window.scene = scene
    scene.render.fps = 30
    scene.unit_settings.system = 'METRIC'
    bpy.ops.import_scene.fbx(filepath=str(ROOT/source), use_anim=True, automatic_bone_orientation=False)
    scene.render.fps = 30
    rig = next(o for o in scene.objects if o.type=='ARMATURE')
    # 다른 제작 씬 때문에 붙는 Blender 접미사가 Avatar 계층 이름으로 새지 않게 한다.
    for obj in list(scene.objects):
        name=re.sub(r'\.\d{3}$','',obj.name)
        collision=bpy.data.objects.get(name)
        if collision and collision!=obj:
            collision.name='SignatureStored_'+collision.name
        obj.name=name
    return scene, rig

def bake(label, source, frames, pose, time_map=None):
    scene,rig=create_scene(label, source)
    scene.frame_set(1)
    transforms={b.name:b.matrix_basis.copy() for b in rig.pose.bones}
    sampled=[]
    if time_map:
        for frame in range(frames+1):
            sample=time_map(frame)
            if isinstance(sample,tuple):
                a,b,amount=sample
                scene.frame_set(int(a),subframe=a-int(a))
                left={p.name:p.matrix_basis.copy() for p in rig.pose.bones}
                scene.frame_set(int(b),subframe=b-int(b))
                blended={}
                for p in rig.pose.bones:
                    lp,lq,ls=left[p.name].decompose();rp,rq,rs=p.matrix_basis.decompose()
                    blended[p.name]=Matrix.LocRotScale(lp.lerp(rp,amount),lq.slerp(rq,amount),ls.lerp(rs,amount))
                sampled.append(blended)
            else:
                scene.frame_set(int(sample),subframe=sample-int(sample))
                sampled.append({b.name:b.matrix_basis.copy() for b in rig.pose.bones})
    objects={o:(o.location.copy(),o.rotation_quaternion.copy(),o.rotation_euler.copy(),o.scale.copy()) for o in scene.objects}
    for obj in scene.objects:
        obj.animation_data_clear()
    action=bpy.data.actions.new(label+'_Signature')
    rig.animation_data_create()
    rig.animation_data.action=action
    for b in rig.pose.bones:
        b.rotation_mode='QUATERNION'
    errors=[]
    for frame in range(frames+1):
        scene.frame_set(frame)
        for b in rig.pose.bones:
            b.matrix_basis=sampled[frame][b.name] if sampled else transforms[b.name]
        bpy.context.view_layer.update()
        pose(rig,frame,errors)
        for b in rig.pose.bones:
            b.keyframe_insert(data_path='location',frame=frame,group=b.name)
            b.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=b.name)
            b.keyframe_insert(data_path='scale',frame=frame,group=b.name)
    scene.frame_start=0
    scene.frame_end=frames
    folder=OUT/label
    folder.mkdir(parents=True,exist_ok=True)
    scene.frame_set(0)
    # 선택한 원본 리그·상위 변환만 내보내며 사용자 기본 씬은 수정하지 않는다.
    for obj in bpy.context.view_layer.objects:
        obj.select_set(False)
    for obj in scene.objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(folder/(label+'_Signature.fbx')),use_selection=True,object_types={'ARMATURE','EMPTY'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_step=1.0,bake_anim_simplify_factor=0.0,axis_forward='-Z',axis_up='Y')
    bpy.data.libraries.write(str(folder/(label+'_Signature.blend')),{scene},fake_user=True)
    card={'weapon':label,'source':source,'fps':30,'startFrame':0,'endFrame':frames,'duration':frames/30,'action':action.name,'armature':rig.name,'boneCount':len(rig.data.bones),'maxHandSolveErrorM':max(errors) if errors else 0,'status':'Blender 베이크 반영, Unity 실제 모델 검사 대기','export':{'forward':'-Z','up':'Y','leafBones':False,'sampleStep':1,'simplify':0},'originalScenePreserved':'Scene','unityImport':'Humanoid 원본 Avatar 복사 후 검사'}
    # 제작 카드는 원본과 임포트 확인 범위를 구분한다.
    card['status']='Blender 베이크 반영, Unity Avatar·실제 모델 검사 대기'
    card['unityImport']='Humanoid / CopyFromOther / 원본 FBX Avatar로 확인. 생성 FBX의 자동 T 포즈 추정을 승인하지 않는다.'
    (folder/'production-card.json').write_text(json.dumps(card,ensure_ascii=False,indent=2),encoding='utf-8')
    return card

def staff_pose(rig,f,errors):
    wind=smooth(0,20,f)
    emit=smooth(21,27,f)
    recover=smooth(75,90,f)
    power=wind*(1-recover)
    spine=rig.pose.bones['Spine']
    spine_world=rig.matrix_world@spine.matrix
    tilted=Quaternion((1,0,0),math.radians(-6)*emit*(1-recover)).to_matrix().to_4x4()@spine_world
    tilted.translation=spine_world.translation
    spine.matrix=rig.matrix_world.inverted()@tilted
    bpy.context.view_layer.update()
    left0=world(rig,'Left_Hand');right0=world(rig,'Right_Hand')
    # 한 손은 지팡이를 정면으로 내밀고 보조손은 그 뒤를 받친다.
    left=Vector((0.14,-0.42,1.18)).lerp(Vector((0.12,-0.55,1.18)),emit)
    right=Vector((-0.14,-0.27,1.18)).lerp(Vector((-0.10,-0.67,1.18)),emit)
    if 27<=f<=75:
        recoil=0.008*math.sin((f-27)*math.pi/8)
        left.y+=recoil;right.y+=recoil
    errors.append(arm(rig,'Left',left0.lerp(left,power),(0.65,-0.10,1.0)) or 0)
    errors.append(arm(rig,'Right',right0.lerp(right,power),(-0.65,0.05,0.95)) or 0)

def bow_pose(rig,f,errors):
    raise_amount=smooth(0,10,f)*(1-smooth(26,48,f))
    draw=smooth(10,21,f)
    release=smooth(22,26,f)
    left0=world(rig,'Left_Hand');right0=world(rig,'Right_Hand')
    # 양팔을 올린 뒤 시위 손을 얼굴 옆으로 당겼다가 뒤로 놓는다.
    left=Vector((0.02,-0.14,1.88))
    right=Vector((-0.14,-0.05,1.62)).lerp(Vector((0.02,0.08,1.42)),draw)
    right=right.lerp(Vector((-0.22,0.25,1.56)),release)
    errors.append(arm(rig,'Left',left0.lerp(left,raise_amount),(0.52,-0.15,1.4)) or 0)
    errors.append(arm(rig,'Right',right0.lerp(right,raise_amount),(-0.58,0.15,1.32)) or 0)
    neck=rig.pose.bones['Neck']
    matrix=rig.matrix_world@neck.matrix
    look_up=Quaternion((1,0,0),math.radians(-25)*raise_amount).to_matrix().to_4x4()@matrix
    look_up.translation=matrix.translation
    neck.matrix=rig.matrix_world.inverted()@look_up

def spear_pose(rig,f,errors):
    # 원본 점프의 루트 상승은 KCC 도약과 이중 적용되지 않게 분리한다.
    rig.pose.bones['root'].location=(0,0,0)
    bpy.context.view_layer.update()
    pelvis=rig.pose.bones['pelvis']
    matrix=rig.matrix_world@pelvis.matrix
    if matrix.translation.z>0.9:
        matrix.translation.z=0.9
        pelvis.matrix=rig.matrix_world.inverted()@matrix
        bpy.context.view_layer.update()
    if 24<=f<=55:
        upper=world(rig,'upperarm_r')
        target=upper+Vector((0.04,0.25,0.34))
        target=target.lerp(upper+Vector((0.03,-0.53,-0.25)),smooth(27,31,f))
        blend=smooth(24,27,f)*(1-smooth(45,55,f))
        target=world(rig,'hand_r').lerp(target,blend)
        errors.append(limb(rig,'upperarm_r','lowerarm_r','hand_r',target,upper+Vector((-.4,.2,-.1))) or 0)
        if f>=30:
            for name in ['index_01_r','middle_01_r','ring_01_r','pinky_01_r']:
                rig.pose.bones[name].rotation_quaternion=Quaternion()
        upper_left=world(rig,'upperarm_l')
        retract=smooth(30,36,f)*(1-smooth(45,55,f))
        target_left=world(rig,'hand_l').lerp(upper_left+Vector((.15,-.15,-.25)),retract)
        errors.append(limb(rig,'upperarm_l','lowerarm_l','hand_l',target_left,upper_left+Vector((.5,.1,-.1))) or 0)

def shield_pose(rig,f,errors):
    rig.pose.bones['root'].location=(0,0,0)
    bpy.context.view_layer.update()
    left=world(rig,'hand_l')
    upper=world(rig,'upperarm_l')
    # 보조 슬롯 방패를 낮게 끌어온 뒤 머리 위로 놓는다.
    wind=smooth(0,11,f)
    throw=smooth(11,17,f)
    recover=smooth(24,51,f)
    low=upper+Vector((.12,-.23,-.45))
    high=upper+Vector((.06,-.12,.52))
    target=low.lerp(high,throw)
    amount=wind*(1-recover)
    errors.append(limb(rig,'upperarm_l','lowerarm_l','hand_l',left.lerp(target,amount),upper+Vector((.5,0,0))) or 0)
    upper_right=world(rig,'upperarm_r')
    point=smooth(17,23,f)*(1-smooth(45,57,f))
    right=world(rig,'hand_r').lerp(upper_right+Vector((-.05,-.20,.50)),point)
    errors.append(limb(rig,'upperarm_r','lowerarm_r','hand_r',right,upper_right+Vector((-.4,0,.1))) or 0)
    if 17<=f<=45:
        for name in ['index_01_l','middle_01_l','ring_01_l','pinky_01_l']:
            rig.pose.bones[name].rotation_quaternion=Quaternion()

def run():
    cards=[]
    cards.append(bake('Staff','Assets/ExternalAssets/AnimationOnly/RPG_Animations_Pack/FBX_Animations/Magic/Magic_Attack_2.fbx',90,staff_pose))
    cards.append(bake('Bow','Assets/ExternalAssets/AnimationOnly/RPG_Animations_Pack/FBX_Animations/Bow/Attack A/Bow_Attack_A_1_All_Fast.fbx',48,bow_pose))
    return cards

def run_throw():
    cards=[]
    cards.append(bake('Spear','Assets/ExternalAssets/AnimationOnly/Frank_Slash_Pack/Assets/Animations/Frank_SlashPack_Spear/FBX_Animation/Frank_RPG_Spear_Skill02.FBX',60,spear_pose,spear_time))
    cards.append(bake('SwordShield','Assets/ExternalAssets/AnimationOnly/Frank_Slash_Pack/Assets/Animations/Frank_SlashPack_Warrior/FBX Animation/Root_Motion/Frank_RPG_Warrior_ShieldSkill02.FBX',60,shield_pose,shield_time))
    return cards

def spear_time(f):
    if f>=30:return (55,161,smooth(36,60,f))
    points=[(0,1),(9,19),(27,45),(30,55)]
    for (a,x),(b,y) in zip(points,points[1:]):
        if a<=f<=b:return x+(y-x)*(f-a)/(b-a)
    return 161

def shield_time(f):
    if f>=18:return (37,166,smooth(45,60,f))
    return 1+f*2

def katana_pose(rig,f,errors):
    root=rig.pose.bones['root']
    root.location=(0,0,0)
    bpy.context.view_layer.update()
    matrix=rig.matrix_world@root.matrix
    matrix.translation=Vector((0,-8*smooth(15,21,f),0))
    root.matrix=rig.matrix_world.inverted()@matrix
    bpy.context.view_layer.update()

def katana_time(f):
    if f>=24:return (86,208,smooth(30,51,f))
    points=[(0,1),(12,65),(15,75),(21,82),(24,86)]
    for (a,x),(b,y) in zip(points,points[1:]):
        if a<=f<=b:return x+(y-x)*(f-a)/(b-a)
    return 86

def run_katana():
    return bake('Katana','Assets/ExternalAssets/AnimationOnly/Frank_Slash_Pack/Assets/Animations/Frank_SlashPack_Katana/FBX_Animation/Root_Motion/Frank_RPG_Katana_S3_Skill02.FBX',51,katana_pose,katana_time)

if __name__=='__main__':
    result=run()
