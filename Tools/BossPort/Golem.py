"""원본 휴머노이드 채널을 액션으로 읽고, 팔과 가슴에 순차적 하중을 주고 다시 샘플링한다."""
import bpy, re, json
from pathlib import Path
from bpy_extras import anim_utils
folder=Path(__file__).resolve().parent
src=folder.parents[1]/'Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Ent'
profiles=json.loads((folder/'Curves.json').read_text())['profiles']
clips=[]
for limb,style in [('Hand_Attack_R',2),('Hand_Attack_L',1),('Leg_Attack_L',0),('Leg_Attack_R',3)]:
    name='Golem_'+limb
    text=(src/(name+'.anim')).read_text(encoding='utf-8-sig')
    duration=float(re.search(r'm_StopTime: ([\d.]+)',text)[1])
    control=bpy.data.objects.new(name,None)
    bpy.context.scene.collection.objects.link(control)
    action=bpy.data.actions.new(name)
    control.animation_data_create()
    control.animation_data.action=action
    slot=action.slots.new(id_type='OBJECT',name=name)
    control.animation_data.action_slot=slot
    bag=anim_utils.action_ensure_channelbag_for_slot(action,slot)
    channels=[]
    for block in text.partition('  m_PPtrCurves:')[0].split('  - serializedVersion: 2\n    curve:\n')[1:]:
        channel=re.search(r'attribute: (.*)',block)[1]
        if channel not in ['Chest Front-Back','Spine Front-Back','Chest Twist Left-Right','Right Arm Down-Up','Left Arm Down-Up','RootT.y','Head Nod Down-Up']: continue
        data=[(float(t),float(v)) for t,v in re.findall(r'time: ([-.\deE+]+)\n        value: ([-.\deE+]+)',block)]
        control[channel]=0.
        path='["'+channel+'"]'
        curve=bag.fcurves.ensure(path,index=0)
        is_arm='Arm' in channel
        profile=profiles[style]
        sign=1 if limb.endswith('R') else -1
        amount={'Spine Front-Back':.065,'Chest Front-Back':.093,'Chest Twist Left-Right':.075*sign,
                'RootT.y':-.031,'Head Nod Down-Up':.058}.get(channel,.084 if channel.startswith('Right')==(sign>0) else -.047)
        def sample(t):
            for (a,v),(b,w) in zip(data,data[1:]):
                if a<=t<=b: return v+(w-v)*(t-a)/(b-a)
            return data[-1][1]
        for f,t in enumerate(profile['time']):
            lag=4 if is_arm else 2 if 'Chest' in channel else 0
            load=profile['weight'][max(0,f-lag)] if f<117 else profile['weight'][f]
            value=sample(t*duration)+load*amount
            curve.keyframe_points.insert(f,value,options={'FAST'})
        curve.update()
        channels.append(dict(key=channel,values=[round(curve.evaluate(i),6) for i in range(121)]))
    assert len(channels)>=6
    clips.append(dict(name=name,profile=style,channels=channels))
(folder/'Golem.json').write_text(json.dumps(dict(clips=clips),separators=(',',':')))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Impact.blend'))
result={c['name']:len(c['channels']) for c in clips}
