# 동쪽 우물가, 수레방, 장터의 원점·진입선은 기존 성채 시설 부지를 따른다.
import bpy,ast,math,sys,json
from math import sin,cos,tau
from pathlib import Path
from mathutils import Vector as V
src=Path(__file__).resolve().parent
root=src.parents[2]
s=bpy.context.scene
assert not s.objects
for path in (src.parent/'build.py',src.parent/'granary/build.py',src.parent/'renew/build.py'):
    code=ast.parse(path.read_text(encoding='utf-8'))
    exec(compile(ast.Module(body=[n for n in code.body if isinstance(n,ast.FunctionDef)],type_ignores=[]),str(path),'exec'))
supply=material('Supply',src.parent/'export/Supply.png')
lime=material('Guild_Plaster',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png')
entries={'WashCourt':(-2.15,-1.02),'MarketArcade':(0,-1.63),'WorkShed':(.26,-1.45)}
# 천 단면을 접어 양면에 실제 두께를 준다.
def linen(x,y,z,w,drop,mat,phase):
    count=(32,16,8)[level]
    rings=[]
    for j in range(count+1):
        u=j/count
        t=tau*(3.75*u+phase)
        a=x+w*(u-.5)
        b=y+.025*sin(t)+.018*sin(1.7*t)
        low=z-drop+.028*sin(t+.46)
        rings.append([V((a,b+dy,h)) for dy,h in [(-.042,low),(-.076,z-.3*drop),(-.071,z+.026),(-.032,z+.068),(.032,z+.068),(.066,z+.023),(.058,z-drop*.72),(.029,z-drop*.72),(.042,z+.006),(-.038,z+.006),(-.052,z-.3*drop),(-.014,low)]][::-1])
    sweep(rings,mat,True)
def wheel(x,y,z,r):
    def at(a,q,t=0):return V((x+q*sin(a),y+t,z+q*cos(a)))
    for j in range(12):
        a=j*tau/12
        beam(at(a,.04),at(a,r-.05),.062,.066)
        sweep([[at(a+(.005+k*.127),q,t) for q,t in [(r-.093,-.057),(r-.093,.057),(r,.057),(r,-.057)]] for k in range(5)],0)
        if not level:beam(at(a,r-.046,-.061),at(a,r-.046,.061),.032,None,2,8)
    beam((x,y-.123,z),(x,y+.123,z),.254,None,0,24)
    beam((x,y-.126,z),(x,y+.126,z),.149,None,1,20)
    beam((x,y-.13,z),(x,y+.13,z),.071,None,2,14)
    sweep([[at(tau*j/48,q,t) for q,t in [(r-.002,-.048),(r-.002,.048),(r+.016,.048),(r+.016,-.048)]] for j in range(49)],1,True)
    if not level:col(x,y,z,r*2,.17,r*2)
def jar(x,y,z,r,h,tone):
    turn(x,y,[(z+h*t,r*q) for t,q in [(0,.52),(.056,.61),(.11,.59),(.28,.81),(.51,1),(.66,.98),(.76,.82),(.86,.49),(.91,.433),(.93,.54),(.986,.55),(1,.49),(1,.39),(.959,.36),(.82,.36),(.77,.42)]],tone,(32,16,8)[level])
    for t,q in [(.83,.615),(.904,.46)]:
        turn(x,y,[(z+h*t,r*q),(z+h*(t+.023),r*(q-.017))],2,(24,12,8)[level])
def rack(x,y,w,d,h):
    for u in (-1,1):
        for t in (-1,1):
            a=x+u*(w/2-.079)
            b=y+t*(d/2-.063)
            beam((a,b,.08),(a,b,h),.087,.096)
        plank(a,y,h-.11,.112,d,.115)
    for z in (.24,h*.5,h-.14):
        plank(x,y,z,w,d,.072)
        plank(x,y-d/2,z+.008,w,.036,.098)
    if not level:col(x,y,.5*(h+.08),w,d,h-.08)
def awning(x,w,tone):
    for dx in (-1,1):
        a=x+dx*(w/2-.034)
        beam((a,-1.14,2.68),(a,-2.006,2.34),.059,.092)
    beam((x-w/2,-1.97,2.33),(x+w/2,-1.97,2.33),.076,None,0,10)
    strips=5
    for j in range(strips):
        rings=[]
        for k in range((12,6,3)[level]+1):
            t=k/(12,6,3)[level]
            a=x+w*((j+t)/strips-.5)+.003*(.5-t)
            d=.057*sin(t*tau/2)
            rings.append([V((a,b,h-d*o)) for b,h,o in [(-2.052,2.138,1.55),(-2.052,2.375,0),(-1.59,2.484,1),(-1.122,2.731,0),(-1.122,2.704,0),(-1.59,2.449,1),(-2.027,2.352,0),(-2.027,2.138,1.55)]][::-1])
        sweep(rings,tone if j%2==0 else 3,True)
def bazaar():
    house(0,.48,6.72,3.3,2.94,3.853,2.149,.959,True)
    for side in (-1,1):
        x=2.072*side
        awning(x,2.493,1 if side<0 else 2)
        if level==2:continue
        table(x,-.448,2.14,.755,1.042,False)
        for j in range(12):
            plank(x+(j-5.5)*.162,-.779,.535,.158,.064,.737)
        for z in (.184,.869):plank(x,-.81,z,2.113,.055,.076)
        rack(x,1.662,2.224,.546,2.115)
        if side<0:
            for i in range(5):
                jar(x+(i-2)*.394,-.48,1.042,.122+.023*(i%2),(.41,.508,.611,.476,.382)[i],1)
            for j in range(2):
                for i in range(5):
                    jar(x+(i-2)*.408,1.659,(.276,1.0935)[j],.175,.456+.13*((i+j)%2),j)
        else:
            for j in range(3):
                for i in range(4-j):
                    a=x+(i-1.5+.5*j)*.444
                    z=1.244+j*.357
                    beam((a,-.754,z),(a,-.165,z),.404,None,3 if i%2 else 1,(28,14)[level])
                    beam((a,-.773,z),(a,-.155,z),.086,None,0,12)
                    beam((a,-.517,z),(a,-.454,z),.416,None,2,20)
            for z in (.276,1.0935):
                for i in range(3):
                    for j in range(3+i%2):
                        plank(x+(i-1)*.661,1.66,z+.063+j*.126,.595,.518,.125,(3,1,3,2)[(i+j)%4])
        if not level:col(x,-.448,1.36,2.066,.72,.64 if side<0 else 1.21)
def workshop():
    house(0,.64,5.96,3.51,3.15,3.529,2.259,1.314,True)
    # 보강된 처마 아래 수레방 표식
    if level==2:return
    table(-1.76,1.32,1.916,.825,1.001,False)
    plank(-1.72,2.229,1.721,2.189,.118,.211)
    for j in range(4):
        x=-2.52+.476*j
        beam((x,2.112,1.236),(x,2.112,1.934),.059,None,0,12)
        beam((x,2.195,1.742),(x,2.058,1.742),.102,None,2,10)
        beam((x-.128,2.112,1.942),(x+.128,2.112,1.942),.128,.144,1 if j%2 else 0)
    for i in range(3):
        plank(-2.346,1.261,1.046+i*.09,.595,.316,.089)
    beam((-1.554,.998,1.049),(-1.242,1.541,1.049),.08,None,0,12)
    beam((-1.674,1.077,1.101),(-1.44,.939,1.101),.186,.196,1)
    rack(1.952,1.676,1.384,.819,2.208)
    for j in range(3):
        for i in range(j+2):
            z=(.276,1.14,2.104)[j]+.057+i*.111
            plank(1.952,1.676,z,1.16+i*.054,.661,.11)
    for x,y,r in [(1.935,-.73,.746),(-1.822,-.45,.622)]:wheel(x,y,.096+r,r)
    for j in range(3):
        for k in range(3-j):
            y=-1.91+k*.278+j*.139
            z=.137+j*.241
            beam((-2.862,y,z),(-.879,y,z),.274,None,0,(20,12)[level])
            beam((-.881,y,z),(-.858,y,z),.203,None,2,12)
    if not level:col(-1.882,-1.636,.381,2.013,.817,.762)
def wash():
    house(-2.60,1.55,5.1,4.8,3.03,3.082,2.966,1.473,True)
    # 대로에서 세척조와 건조막대를 한눈에 볼 수 있게 정면을 열고 오른쪽에 건조대 배치.
    x,y=3.75,-.34
    plank(x,y,-.221,3.04,4.26,.622,1)
    for side in (-1,1):
        for layer in range(3):
            z=.211+layer*.234
            for j in range(5):
                plank(x+side*1.39,y+(j-2)*.852,z,.26,.846,.232,1)
            for j in range(3):
                plank(x+(j-1)*.84,y+side*2,z,.835,.26,.232,1)
        for j in range(6):plank(x+side*1.39,y+(j-2.5)*.71,.84,.334,.705,.116,1)
        for j in range(4):plank(x+(j-1.5)*.61,y+side*2,.84,.606,.339,.116,1)
        for dy in (-2.276,2.342):
            if not level and side==-1:col(x,y+dy*.858,.473,2.51,.268,.876)
        if not level:col(x+side*1.39,y,.473,.326,4.26,.876)
    if not level:col(x,y,-.221,3.04,4.26,.622)
    for j in range(6):plank(x,y+(j-2.5)*.618,.098,2.503,.613,.021,1)
    for j in [-1,1]:
        post(.896,-.34+j*1.967,2.618)
    beam((.896,-2.412,2.512),(.896,1.721,2.512),.104,None,0,12)
    # 빨랫감은 앞에서 보이도록 울타리 앞 추가 독립 건조대에 걸고 출입 축은 비워 둔다.
    for xx in (-4.897,-3.469):post(xx,-3.26,2.521)
    beam((-5.108,-3.26,2.395),(-3.244,-3.26,2.395),.106,None,0,12)
    linen(-4.489,-3.26,2.395,.554,1.223,3,.28)
    linen(-3.873,-3.26,2.395,.517,.785,1,.11)
    if not level:col(-4.173,-3.26,1.932,1.13,.15,1.357)
    for i in range(3):
        start=len(v)
        linen(-1.29+i*1.06,0,2.512,.842,.869+i*.197,3 if i!=1 else 1,i*.16)
        for k in range(start,len(v)):
            a,b,c=v[k];v[k]=V((.896-b,a,c))
    if not level:col(.896,-.23,1.884,.158,2.982,1.362)
    if level==2:return
    for side in (-1,1):plank(x+side*.37,-2.297,.932,.076,.847,.068)
    for i in range(10):plank(x,-2.675+i*.081,.99,.817,.065,.048)
    table(-2.607,3.272,3.589,.754,.832,False)
    for j in range(4):
        for k in range((2,4,3,4)[j]):
            plank(-3.824+j*.782,3.276,.888+k*.112,.688,.575,.111,1 if (k+j)%3==0 else 3)
    for xx in (-4.356,-.82):
        for j in range(3):
            yy=.11+j*.791
            turn(xx,yy,[(.08,.185),(.114,.208),(.518,.319),(.549,.329),(.561,.286),(.143,.172)],0,(36,16)[level])
            for h,r in [(.19,.233),(.475,.312)]:turn(xx,yy,[(h,r),(h+.036,r+.009)],1,24)
            if not level:col(xx,yy,.321,.543,.545,.482)
for name,entry in entries.items():
    bpy.ops.object.select_all(action='DESELECT')
    cv,cf=[],[]
    for level in range(3):
        v,f,uv,shading,plaster=[],[],[],[],set()
        {'MarketArcade':bazaar,'WorkShed':workshop,'WashCourt':wash}[name]()
        save('VIS_'+name+'_LOD'+str(level),v,f,only_lime=False)
        save('Lime_'+name+'_LOD'+str(level),v,f,only_lime=True)
    save('COL_'+name,cv,cf,False)
    marker=bpy.data.objects.new('Entry',None)
    s.collection.objects.link(marker)
    marker.location=(*entry,.02)
    marker.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    bpy.ops.object.delete()
