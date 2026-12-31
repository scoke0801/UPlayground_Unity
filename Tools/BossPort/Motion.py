"""Unity의 원본 리그를 유지하면서 동작별 시간 곡선과 무게 중심, 손끝의 지연을 베이크한다."""
import bpy, math, json
from pathlib import Path
from bpy_extras import anim_utils
from mathutils import Vector
root = Path(__file__).resolve().parents[2]
scene = bpy.context.scene
scene.render.fps = 60
scene.frame_end = 120
# 접촉 프레임 앞에서 버티고 팔을 가속한다. 충돌 직후에는 짧게 가라앉혔다가 푼다.
profiles = [
 ('Crush',[(0,0,0),(18,.18,.38),(43,.31,1),(52,.335,.96),(64,.53,-.58),(70,.56,-.83),(88,.76,-.19),(120,1,0)]),
 ('Sweep',[(0,0,0),(21,.23,.72),(42,.33,1),(58,.51,-.47),(78,.66,-.56),(101,.89,.08),(120,1,0)]),
 ('Gather',[(0,0,0),(13,.11,-.37),(31,.25,.68),(55,.36,1),(73,.385,.85),(84,.53,-.68),(98,.73,-.1),(120,1,0)]),
 ('Lunge',[(0,0,0),(26,.20,.76),(36,.23,1),(48,.52,-.35),(62,.69,-.68),(97,.86,.06),(120,1,0)])]
out = []
for name,poses in profiles:
    control = bpy.data.objects.new(name,None)
    scene.collection.objects.link(control)
    control.empty_display_type = 'ARROWS'
    for f,t,w in poses:
        control['phase'] = float(t)
        control['load'] = float(w)
        for key in ['phase','load']:
            control.keyframe_insert(data_path='["'+key+'"]',frame=f)
    act = control.animation_data.action
    act.name = name
    cb = anim_utils.action_ensure_channelbag_for_slot(act,control.animation_data.action_slot)
    phase, load = cb.fcurves
    for fc in [phase,load]:
        for k in fc.keyframe_points:
            k.handle_left_type = k.handle_right_type = 'AUTO_CLAMPED'
        fc.update()
    samples = [round(phase.evaluate(i),6) for i in range(121)]
    assert all(a<=b for a,b in zip(samples,samples[1:]))
    out.append(dict(name=name,time=samples,weight=[round(load.evaluate(i),6) for i in range(121)],
                    contact=next(i for i,v in enumerate(samples) if v>=.5)/120))
# 각진 현무암 단면을 세 층으로 쌓아 면별로 빛을 다르게 받는다.
import random
rng=random.Random(417)
vertices=[]
for y,r,turn in [(-1,.65,-.12),(-.33,1,0),(.63,.92,.19),(1,.46,.32)]:
    for i in range(8):
        a=i*math.pi/4+turn
        d=r*rng.uniform(.74,1.14)
        vertices.append([math.cos(a)*d,y+rng.uniform(-.12,.12),math.sin(a)*d])
tri=[]
for i in range(24):
    j=i-i%8+(i+1)%8
    tri += [i,i+8,j,j,i+8,j+8]
for i in range(1,7):
    tri += [0,i,i+1,24,25+i,24+i]
mesh=bpy.data.meshes.new('Basalt')
mesh.from_pydata([(x,-z,y) for x,y,z in vertices],[],[tri[i:i+3] for i in range(0,len(tri),3)])
mesh.update()
scene.collection.objects.link(bpy.data.objects.new('Basalt',mesh))
scene.frame_set(1)
file=root/'Tools/BossPort/Impact.blend'
bpy.ops.wm.save_as_mainfile(filepath=str(file))
(root/'Tools/BossPort/Curves.json').write_text(json.dumps(dict(profiles=out,vertices=[dict(x=x,y=y,z=z) for x,y,z in vertices],triangles=tri),separators=(',',':')))
result={'profiles':[p['contact'] for p in out],'mesh':len(mesh.polygons),'version':bpy.app.version_string}
