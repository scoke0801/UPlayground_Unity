"""구매 FBX의 액션을 복제해 준비, 반동, 버티기와 후행 동작 키를 만든다. 원본은 저장하지 않는다."""
import bpy, math, json
from pathlib import Path
from mathutils import Quaternion
from bpy_extras import anim_utils
root=Path(__file__).resolve().parents[2]
base=root/'Assets/ExternalAssets/Character'
folder=root/'Tools/BossPort'
files={
'Usurper':('FourEvilDragonsPBR/Animations/DragonUsurper/attackFlame.fbx','breath',.38,'Chest Neck01 Neck02 Neck03 Head Wing01_L Wing01_R Tail01 UpperArm_L UpperArm_R'),
'SoulEater':('FourEvilDragonsPBR/Animations/DragonSoulEater/Fireball Shoot.fbx','breath',.68,'Chest Spine Neck Head Wing01_Left Wing01_Right Tail01 UpperArm_Left UpperArm_Right'),
'TerrorBringer':('FourEvilDragonsPBR/Animations/DragonTerrorBringer/Flame Attack.fbx','breath',.31,'Chest Neck1 Neck2 Neck3 Neck4 Head Wing1_L Wing1_R Tail1 UpperArm_L UpperArm_L1'),
'SakuraDragon':('DZTFIX KATSU Sakura Dragon/SK_Dragon_Sakura_Anims.fbx','breath',.31,'spine_03 neck_01 neck_02 neck_03 head wing_upper_l wing_upper_r'),
'SpiderQueen':('SpiderQueen/AnimationClips/Anim_Attack_3.fbx','silkRush',.55,'Chest_M Neck1_M Head1_M FrontLeg1_R FrontLeg1_L FrontLeg2_R FrontLeg2_L'),
'Griffin':('Griffin Character/AnimationClips/Griffin Animation.fbx','dive',.54,'spine_03 spine_05 Neck1 Neck2 head Wing1_r Wing1_l Tail1'),
'Dryad':('Suriyun/Monster Pack Forest/Animations/Flower Dryad/Anim_Dryad_Skill_AOE.fbx','fullBloom',.44,'spine_02 spine_03 upperarm_l upperarm_r head'),
'LavaBrute':('SiuniaevCharacters/02_Golem/Models/FBX/Golem.FBX','horns',.48,'Bn_1 Bn_2 Bone007 Bone004(mirrored)(mirrored) Bone004(mirrored)(mirrored)(mirrored)'),
'Golem':('Stone_Golem/mesh/SKM_Golem.fbx','counterweight',.43,''),
'ForestWarden':('Ent/AnimationClips/Humanoid/Anim_Healing.fbx','regrowth',.42,'')}
# 위턱에서 아래턱으로 열린 각을 해당 리그의 로컬 축으로 환산한다.
def animate_jaw(rig, action, channels):
    desc={'Usurper':('Jaw01','Jaw02','UpperMouth02',.38,.84),
          'SoulEater':('Jaw','JawTip','UpperMouth',.68,.84),
          'TerrorBringer':('Jaw1','Jaw3','UpperHead2',.31,.78)}.get(rig.name)
    if not desc:return
    bone,tip,upper,begin,finish=desc
    pivot=rig.data.bones[bone]
    local=pivot.matrix_local.to_3x3().inverted()
    def axis(name):return (local@(rig.data.bones[name].head_local-pivot.head_local)).normalized()
    normal=axis(upper).cross(axis(tip)).normalized()
    assert abs(normal.z)>.99
    curves=action.layers[0].strips[0].channelbag(action.slots[0]).fcurves
    path=rig.pose.bones[bone].path_from_id('rotation_quaternion')
    src=[curves.find(path,index=i) for i in range(4)]
    assert all(src),path
    start,end=action.frame_range
    key='LoadJaw'
    rig[key]=0.
    track=curves.ensure('["'+key+'"]',index=0)
    # 들숨 막바지에 다물고, 발사 직전에 크게 벌린 뒤 분출이 끝날 때 힘을 푼다.
    for u,d in [(0,0),(begin*.76,-2),(begin,6.8),(begin+(finish-begin)*.18,3.2),
                (begin+(finish-begin)*.57,4.7),(finish,1.2),(1,0)]:
        k=track.keyframe_points.insert(start+u*(end-start),d*normal.z)
        k.handle_left_type=k.handle_right_type='AUTO_CLAMPED'
    track.update()
    values=[]
    poses=[]
    for i in range(61):
        t=start+(end-start)*i/60
        value=round(track.evaluate(t),6)
        values.append(value)
        q=Quaternion([c.evaluate(t) for c in src]).normalized()
        poses.append((t,q@Quaternion((0,0,1),math.radians(value))))
    for j,c in enumerate(src):
        c.keyframe_points.clear()
        for t,q in poses:c.keyframe_points.insert(t,q[j],options={'FAST'})
        c.update()
    channels.append(dict(key=bone,values=values))

out=[]
scene=bpy.context.scene
scene.render.fps=30
for name,(path,move,at,bones) in files.items():
    prev=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(base/path),use_image_search=False)
    rig=next(o for o in bpy.data.objects if o not in prev and o.type=='ARMATURE')
    source=rig.animation_data.action if rig.animation_data else None
    if source: source.use_fake_user=True
    rig.name=name
    rig.location.x+=len(out)*15
    for reaction in [False,True]:
        action=source.copy() if source else bpy.data.actions.new(name)
        action.name=name+('_Brace' if reaction else '_Strike')
        action.use_fake_user=True
        rig.animation_data_create()
        rig.animation_data.action=action
        if not action.slots: action.slots.new(id_type='OBJECT',name=rig.name)
        rig.animation_data.action_slot=action.slots[0]
        bag=anim_utils.action_ensure_channelbag_for_slot(action,action.slots[0])
        start,end=action.frame_range
        if end<=start:end=start+60
        channels=[]
        jobs=[(b,None) for b in bones.split() if rig.pose.bones.get(b)]
        if not bones:
            jobs=[('Chest Front-Back',.103),('Spine Front-Back',.067),('Left Arm Down-Up',-.087),('Right Arm Down-Up',.073),('Left Upper Leg Front-Back',.045),('Right Upper Leg Front-Back',.04),('RootT.y',-.032)]
        for i,(b,muscle) in enumerate(jobs):
            tag=b.lower()
            lag=.063 if 'wing' in tag or 'tail' in tag else .032 if 'head' in tag else .018 if 'neck' in tag else 0
            val= -4.4 if 'head' in tag else 2 if 'neck' in tag else 6 if 'wing' in tag else -3.2 if 'arm' in tag or 'bone' in tag else 5.5 if 'leg' in tag else 3.2
            if reaction: val*=-1.25
            if 'leg2' in tag: val*=-1
            if 'wing' in tag and tag.endswith(('_r','_right')): val*=-1
            if muscle is not None:val=muscle*(-1 if reaction and b!='RootT.y' else 1)
            keys=[(0,0),(.45,.82),(.76,1),(1,.87)] if reaction else [(0,0),(at*.42,.38),(at*.82,1),(at,-.62),(at+.085,-.25),(min(at+.15,.94),.14),(1,0)]
            key='Load%02d'%i
            rig[key]=0.
            curve=bag.fcurves.ensure('["'+key+'"]',index=0)
            for x,y in keys:
                u=x+lag if 0<x<1 else x
                k=curve.keyframe_points.insert(start+u*(end-start),val*y)
                k.handle_left_type=k.handle_right_type='AUTO_CLAMPED'
            curve.update()
            values=[round(curve.evaluate(start+(end-start)*f/60),6) for f in range(61)]
            channels.append(dict(key=b,values=values))
            if muscle is not None:continue
            bone=rig.pose.bones[b]
            if bone.rotation_mode!='QUATERNION':continue
            cur=[bag.fcurves.find(bone.path_from_id('rotation_quaternion'),index=j) for j in range(4)]
            if not all(cur):continue
            poses=[]
            for f,v in enumerate(values):
                t=start+(end-start)*f/60
                q=Quaternion([c.evaluate(t) for c in cur])
                poses.append((t,q@Quaternion((0,0,1),math.radians(v))))
            for j,c in enumerate(cur):
                c.keyframe_points.clear()
                for t,q in poses:c.keyframe_points.insert(t,q[j],options={'FAST'})
                c.update()
        if not reaction:animate_jaw(rig,action,channels)
        assert channels,name
        out.append(dict(name=name+'.'+('fatigue' if reaction else move),channels=channels))
        print(name,action.name,len(channels))
(folder/'Poses.json').write_text(json.dumps(dict(clips=out),separators=(',',':')))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Poses.blend'),compress=True)
