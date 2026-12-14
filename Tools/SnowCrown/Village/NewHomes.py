"""설산 마을의 생활 건물. Blender MCP에서 runpy.run_path(...,run_name='__main__')로 실행."""
from pathlib import Path
from math import sin, cos, pi
import runpy
import bpy

root = Path(__file__).resolve().parent
lib = runpy.run_path(str(root/'build.py'))
g = lib['bake'].__globals__
for fn in ('foundation','box','rod','turn','line','loft','door','window','rib','lantern','star'):
    globals()[fn] = lib[fn]
signs = (-1,1)


def base(mat,h,width=5.72):
    foundation(0,0,width+.13,4.14,.52)
    box(mat,0,0,h/2+.22,width,4.04,h-.44)
    box('Slate',0,0,h-.16,width+.11,4.14,.25)
    for s in signs:
        for f in signs:
            x,y=s*width*.5,f*2
            box('Slate',x,y,h*.5,.19,.2,h)
            for z in (.64,h-.47):
                box('Gold',x,y,z,.23,.26,.078)
    door(0,-2.04)


def eased(profile,fraction=.22):
    # 용마루와 처마 끝의 위치를 두고 지붕이 꺾이는 어깨만 곡선으로 잇는다.
    points=[profile[0]]
    for i in range(1,len(profile)-1):
        p,q,r=profile[i-1:i+2]
        if q[1]==max(v[1] for v in profile):
            points.append(q)
            continue
        for j in range(5):
            t=j/4
            points.append(tuple(b+fraction*((a-b)*(1-t)**2+(c-b)*t*t) for a,b,c in zip(p,q,r)))
    return points+[profile[-1]]


def roof(profile,wall='Wood',cover='Roof',eave=2.46):
    # 박공 단면에 맞춘 벽과 적설, 용마루와 돌출 도리
    for (x,z),(u,v) in zip(profile,profile[1:]):
        loft(wall,[[(a,y,h) for y,h in [(-2.015,b),(2.015,b),(2.015,profile[0][1]-.43),(-2.015,profile[0][1]-.43)]] for a,b in [(x,z-.12),(u,v-.12)]])
    loft(cover,[[(x,y,z+t) for y,t in ((-eave,0),(eave,0),(eave,-.21),(-eave,-.21))] for x,z in profile])
    for s in signs:
        rib('Ivory',[(x,s*eave,z-.06) for x,z in profile],.19,.22)
        rib('Gold',[(x,s*(eave+.119),z-.041) for x,z in profile],.065,.056)
    for y in [-1.65,-.85,0,.85,1.65]:
        rib('Tile',[(x,y,z) for x,z in profile],.079,.086)
    for x,z in (profile[0],profile[-1]):
        box('Ivory',x,0,z,.185,eave*2+.11,.13)
        for i in range(-5,6):
            rod('Ice',(x,i*.43,z),(x,i*.43,z-.25-.06*(i*7%5)),.072,6,.011)


def circle(x,z,r,y=-2.08):
    out=1 if y>0 else -1
    n=64
    rod('Slate',(x,y-out*.19,z),(x,y+out*.01,z),r,n)
    rod('Light',(x,y,z),(x,y+out*.04,z),r*.83,n)
    for a in range(8):
        t=a*pi/4
        rod('Wood',(x,y+out*.05,z),(x+r*.84*sin(t),y+out*.05,z+r*.84*cos(t)),.038)
    # 원형 창의 띠는 양 끝을 연결한 환형 메시로 만들어 금테의 이음매를 없앤다.
    offset=len(g['vs'])
    for i in range(n):
        a=2*pi*i/n
        for j in range(8):
            b=pi*j/4
            radius=r*.855+.045*cos(b)
            g['vs'].append((x+radius*sin(a),y+out*(.052+.046*sin(b)),z+radius*cos(a)))
            g['fs'].append([offset+((i+u)%n)*8+(j+v)%8 for u,v in ((0,0),(1,0),(1,1),(0,1))])
            g['slots'].append('Gold')
    star(x,y+out*.12,z,r*.6)


def dye():
    base('Tile',3.73)
    roof(eased([(-3,3.73),(-2.36,4.02),(-.93,5.32),(-.71,6.49),(.68,5.20),(2.52,3.93),(3,3.73)]),'Slate')
    window(-.51,-2.04,4.21,1.47,.71)
    for s in signs:
        window(1.85*s,-2.05,1.87,1.16,1.47)
        window(1.21*s,2.05,1.95,1.65,1.75,'back')
        window(2.88*s,0,1.95,2.4,1.69,s)
        rod('Wood',(s*2.61,-2,3.55),(s*2.61,-2.99,3.55),.084)
        rod('Wood',(s*2.61,-2,2.78),(s*2.61,-2.92,3.55),.071)
        lantern(2.61*s,-2.94,3.52)
    rod('Gold',(-2.73,-2.71,3.56),(2.73,-2.71,3.56),.066,12)
    for i in range(9):
        x=(i-4)*.54
        dz=[1.54,1.24,.79,.47,.36,.53,.98,1.45,1.71][i]
        def cloth(t,u):
            return x+u,-2.73-.12*sin(pi*t)-.05*sin(u*11),3.59-dz*t+.33*abs(u)*t
        for j in range(6):
            u0,u1=j/12-.25,(j+1)/12-.25
            loft(('Ice','Roof','Ivory')[i%3],[[(a,b+d,c) for u,d in [(u0,0),(u1,0),(u1,.04),(u0,.04)] for a,b,c in [cloth(k/9,u)]] for k in range(10)])
        line('Gold',[cloth(1,j/12-.25) for j in range(7)],.024)
    # 천장 위 통풍구
    turn('Slate',1.46,.65,4.32,[(0,.44),(1.42,.42),(1.5,.52)],32)
    turn('Light',1.46,.65,5.8,[(0,.39),(.56,.39)],32)
    turn('Roof',1.46,.65,6.34,[(0,.68),(.05,.67),(.18,.42),(.38,.19),(.52,.085)],36)
    turn('Gold',1.46,.65,6.84,[(0,.093),(.44,.025)],10)


def lodge():
    base('Wood',5.69)
    roof(eased([(-3,5.69),(-2.39,7.54),(-2.08,7.87),(0,8.21),(2.08,7.87),(2.39,7.54),(3,5.69)],.32),'Tile')
    box('Tile',0,0,3.43,5.98,4.27,.2)
    box('Gold',0,0,3.29,6,4.29,.053)
    for s in signs:
        for z in [1.86,4.56]:
            window(s*1.8,-2.035,z,1.19,1.46)
            window(s*1.47,2.035,z,1.71,1.43,'back')
            window(s*2.873,0,z,2.05,1.51,s)
            for f in signs:
                rod('Wood',(s*2.91,f*1.28,z-.97),(s*2.91,f*1.92,z+.92),.098,4)
        window(s*.95,-2.04,6.68,1.16,1.27)
        window(s*.95,2.04,6.68,1.16,1.27,'back')
        rod('Wood',(s*1.34,-2.03,2.54),(s*1.34,-2.98,3.41),.12,4)
        lantern(s*1.34,-2.87,3.19)
        rod('Wood',(s*1.34,-2.03,3.41),(s*1.34,-2.96,3.41),.12,4)
    # 이층 돌출창과 격자
    bay=[(-1.42,-2.04),(-.94,-2.92),(.94,-2.92),(1.42,-2.04)]
    for m,z,h in [('Wood',3.4,.29),('Light',3.63,1.47),('Slate',5.1,.17)]:
        loft(m,[[(x,y,a) for x,y in bay] for a in [z,z+h]])
    for x,y in bay:
        rod('Wood',(x,y,3.44),(x,y,5.3),.106,8)
    for x in [-.52,0,.52]:
        box('Wood',x,-2.96,4.35,.073,.086,1.55)
    for z in [3.73,4.72,5.04]:
        line('Gold',[(x,y-.04,z) for x,y in bay],.041)
    loft('Roof',[[(x*t,y*t-2*(1-t),z) for x,y in bay] for z,t in [(5.21,1.13),(5.76,.57)]])
    box('Ivory',0,-2.29,5.76,1.19,.58,.083)
    for x in [-1.97,1.97]:
        turn('Slate',x,.85,6.32,[(0,.39),(2.17,.33),(2.36,.42)],32)
        turn('Ivory',x,.85,8.64,[(0,.43),(.08,.45),(.13,.44),(.16,.41)],32)
        turn('Wood',x,.85,8.79,[(0,.29),(.043,.27)],32)

def bakery():
    base('Ivory',3.15)
    roof([(-2.99*cos(i*pi/64),3.15+1.92*sin(i*pi/64)) for i in range(65)],'Wood')
    circle(0,4.03,.63)
    for s in signs:
        window(s*1.9,-2.05,1.86,1.41,1.51)
        window(s*1.26,2.035,1.61,1.59,1.38,'back')
        window(s*2.88,0,1.82,2.21,1.35,s)
        # 벽걸이 빵 선반
        for x in [s*1.42,s*2.36]:
            rod('Wood',(x,-2.05,.56),(x,-2.55,.98),.075,4)
        box('Wood',s*1.89,-2.3,1,1.58,.68,.14)
        box('Gold',s*1.89,-2.65,1.09,1.6,.05,.083)
        for j in range(3):
            x=s*(1.41+j*.47)
            # 구운 빵의 반구 위에 칼집을 곡면에 맞춰 얹는다.
            r=.184+j*.004
            h=.133+j*.006
            turn('Gold',x,-2.4,1.17,[(-.114,.123),(-.091,.155),(-.057,.178)]+[(h*sin(k*pi/14),r*cos(k*pi/14)) for k in range(7)],24)
            for b in [-.052,.052]:
                pts=[]
                for k in range(-3,4):
                    u=k*.036
                    v=.28*u+b
                    pts.append((x+u,-2.4+v,1.17+h*(1-(u*u+v*v)/(r*r))**.5))
                rib('Ivory',pts,.014,.028)
    for x,y,h in [(-1.98,.52,6.41),(-1.24,.64,5.98),(-1.52,1.32,6.2)]:
        turn('Wood',x,y,3.48,[(0,.4),(.78,.41),(h-3.72,.285),(h-3.48,.364)],32)
        for z in [h-.54,h-.21]:
            turn('Tile',x,y,z,[(0,.345),(.021,.38),(.09,.38),(.117,.351)],32)
        turn('Ivory',x,y,h,[(0,.37),(.036,.369),(.069,.345),(.08,.313)],32)
        turn('Slate',x,y,h+.07,[(0,.23),(.04,.23)],32)
    for x in [-1.13,1.13]:
        rod('Wood',(x,-2,2.86),(x,-2.64,2.86),.06)
        lantern(x,-2.59,2.86)


def garden():
    base('Ice',3.37)
    profile=[(-3,3.37),(-1.59,4.29),(-1.56,5.04),(0,6.41),(1.56,5.04),(1.59,4.29),(3,3.37)]
    roof(eased(profile,.12),'Ice','Ice',2.24)
    for s in signs:
        for i in range(7):
            y=i*.63-1.89
            box('Ivory',s*2.87,y,1.91,.117,.096,2.88)
        for z in [1.08,2.78]:
            box('Gold',s*2.91,0,z,.084,4.14,.078)
            box('Gold',0,s*2.06,z,5.77,.073,.08)
        for x,h in [(1.19,5.19),(1.57,4.81),(2.19,3.78),(2.68,3.48)]:
            for f in signs:
                box('Ivory',s*x,f*2.038,h/2+.23,.098,.12,h-.46)
        for y in [-1.5,-.5,.5,1.5]:
            box('Light',s*2.886,y,.793,.062,.71,.36)
        box('Tile',s*2.86,0,.54,.27,4.18,.18)
        for f in signs:
            rod('Slate',(s*2.91,-1.87,1.93+f*.86),(s*2.91,-.64,1.93-f*.86),.041,6)
            rod('Slate',(s*2.91,.64,1.93+f*.86),(s*2.91,1.87,1.93-f*.86),.041,6)
        rod('Gold',(s*1.195,-2.04,2.84),(s*1.195,-2.33,2.84),.042)
        lantern(s*1.195,-2.29,2.84)
        circle(0,4.32,.79,s*2.14)
    window(0,2.04,1.97,1.85,1.61,'back')
    for y in [-2,0,2]:
        turn('Gold',0,y,6.21,[(0,.15),(.42,.168),(.94,.022)],8)
    rod('Gold',(0,-2.3,6.39),(0,2.3,6.39),.101,10)


def chapel():
    base('Slate',4.58,4.12)
    roof(eased([(-2.41,4.58),(-1.91,4.88),(-1.2,5.7),(0,8.08),(1.2,5.7),(1.91,4.88),(2.41,4.58)]),'Slate')
    for s in signs:
        for y in [-1.91,-.63,.63,1.91]:
            x=s*2.13
            box('Tile',x,y,2.25,.39,.29,4.5)
            box('Ivory',x,y,1.42,.48,.35,2.84)
            for h in [.54,2.74,4.16]:
                box('Gold',x,y,h,.51,.38,.089)
        for y in [-1.28,0,1.28]:
            x=s*2.095
            loft('Light',[[(a,b+y,c) for b,c in [(-.39,1),(.39,1),(.39,3.2),(0,3.89),(-.39,3.2)]] for a in [x-.044,x+.044]])
            line('Gold',[(x*1.034,b+y,c) for b,c in [(-.39,1),(-.39,3.2),(0,3.89),(.39,3.2),(.39,1)]],.054)
            box('Wood',x*1.034,y,2.36,.06,.065,2.86)
        box('Tile',s*1.62,-2.01,2.15,.44,.32,4.3)
        turn('Ivory',s*1.62,-2.01,4.28,[(0,.37),(.24,.24),(.89,.036)],8)
        rod('Gold',(s*1.62,-2.04,2.42),(s*1.62,-2.36,2.42),.046)
        lantern(s*1.62,-2.35,2.42)
        window(s*.87,2.055,2.35,.97,2.43,'back')
    circle(0,4.7,1.07)
    circle(0,4.67,.87,2.14)
    # 측랑에 붙은 작은 종탑
    x,y=-2.27,.94
    turn('Tile',x,y,0,[(0,.8),(.36,.81),(.6,.66),(6.43,.63),(6.61,.79)],40)
    for z in [.69,3.96,6.51,7.89]:
        turn('Gold',x,y,z,[(0,.73),(.034,.77),(.091,.77),(.114,.735)],40)
    for i in range(6):
        u,v=x+.61*cos(i*pi/3),y+.61*sin(i*pi/3)
        turn('Ivory',u,v,6.51,[(0,.119),(1.53,.098)],8)
    turn('Gold',x,y,6.92,[(0,.42),(.13,.43),(.31,.31),(.82,.21),(.95,.062),(1.17,.06)],32)
    turn('Ice',x,y,7.97,[(0,.86),(.31,.66),(.8,.55),(2.33,.072)],40)
    turn('Gold',x,y,10.15,[(0,.14),(.44,.047)],10)
    star(x,y,10.65,.34)


plans=dict(HouseK=dye,HouseL=lodge,HouseM=bakery,HouseN=garden,HouseO=chapel)

def run():
    win=bpy.context.window
    old=win.scene
    scene=bpy.data.scenes.new('SnowTradeReview')
    before=set(bpy.data.materials)
    images=set(bpy.data.images)
    class Views(dict):
        def __missing__(self,key):
            return self['HouseK']
    try:
        win.scene=scene
        g['plans']=plans
        g['objects']=Views()
        g['mats']={k:bpy.data.materials.get('Village_'+k) or lib['material'](k) for k in lib['colors']}
        report={}
        for name in plans:
            ob=lib['bake'](name,scene)
            g['objects'][name]=ob
            bpy.context.view_layer.update()
            lib['export'](name,ob)
            report[name]=[len(ob.data.polygons),list(ob.dimensions),len(ob.data.materials)]
        def capture(sc,obj,name,close=False,back=False):
            if name in plans:
                lib['photo'](sc,obj,name)
        g['photo']=capture
        lib['reviews'](scene)
        return report
    finally:
        win.scene=old
        sky=scene.world
        for ob in list(scene.objects):
            data=ob.data
            bpy.data.objects.remove(ob,do_unlink=True)
            if not data.users:bpy.data.batch_remove(ids=[data])
        bpy.data.scenes.remove(scene)
        if sky and not sky.users:bpy.data.worlds.remove(sky)
        for m in set(bpy.data.materials)-before:
            if not m.users:bpy.data.materials.remove(m)
        for im in set(bpy.data.images)-images:
            if not im.users:bpy.data.images.remove(im)

if __name__=='__main__':
    report=run()

