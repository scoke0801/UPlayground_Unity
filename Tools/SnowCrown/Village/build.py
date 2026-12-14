"""설산 마을 외관. Blender에서 runpy.run_path(...,run_name='__main__') 실행."""
from pathlib import Path
from math import pi,sin,cos,sqrt,radians
from mathutils import Vector as V
import bpy,bmesh
ROOT=Path(__file__).resolve().parent
colors=dict(Ice='70d9f4', Ivory='f7eee0', Gold='cb9043', Slate='41455b', Light='ffcc71', Wood='633e30', Roof='274564', Tile='979ab0')
def rgba(h):
    return tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)

def material(name):
    m=bpy.data.materials.new('Village_'+name)
    m.diffuse_color=rgba(colors[name])
    m.use_nodes=True
    tree=m.node_tree
    bs=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs[0].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=.25 if name in ('Gold','Ice') else .65
    if name=='Gold':bs.inputs['Metallic'].default_value=.55
    if name=='Light':
        bs.inputs['Emission Color'].default_value=m.diffuse_color
        bs.inputs['Emission Strength'].default_value=1.35
    if name in ('Ivory','Ice'):
        tex=tree.nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(ROOT.parent/'Textures'/(name+'.png')),check_existing=True)
        tree.links.new(tex.outputs[0],bs.inputs[0])
    return m

# 각 단면은 닫힌 다각형이다. 끝단을 덮은 뒤 접합점의 노멀을 정렬한다.
def loft(m,rings):
    start=len(vs)
    n=len(rings[0])
    for row in rings:vs.extend(row)
    def face(ids):
        fs.append(ids)
        slots.append(m)
    face(list(range(start,start+n))[::-1])
    for j in range(len(rings)-1):
        a=start+j*n
        for k in range(n):
            u=a+k
            v=a+(k+1)%n
            face([u,v,v+n,u+n])
    face(list(range(len(vs)-n,len(vs))))

def box(m,x,y,z,w,d,h):
    loft(m,[[(x+i*w/2,y+j*d/2,z+k*h/2) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))] for k in (-1,1)])

def rod(m,a,b,r,n=6,r2=None):
    # 사각 골조·별살·고드름의 단면은 고정한다.
    if 6<=n<20 and r>=.061:
        n=max(n,8 if r<.075 else 12 if r<.19 else 16 if r<.39 else 24)
    d=(V(b)-V(a)).normalized()
    u=d.cross(V((0,1,0)) if abs(d.y)<.95 else V((1,0,0))).normalized()
    v=d.cross(u)
    loft(m,[[V(p)+R*(u*cos(2*pi*i/n)+v*sin(2*pi*i/n)) for i in range(n)] for p,R in [(a,r),(b,r if r2 is None else r2)]])

def turn(m,x,y,z,profile,n=16):
    # 단면 수가 늘어도 동서남북 접선은 기존 치수를 유지한다.
    if 8<=n<24:
        r=max(a for h,a in profile)
        count=max(n,12 if r<.085 else 16 if r<.23 else 20 if r<.5 else 24 if r<1.3 else 32)
        k=cos(pi/n)/cos(pi/count)
        profile=[(h,a*k) for h,a in profile]
        n=count
    loft(m,[[(x+r*sin(2*pi*(j+.5)/n),y-r*cos(2*pi*(j+.5)/n),z+h) for j in range(n)] for h,r in profile])

def line(m,pts,r,n=6):
    # 연속 몰딩을 하나의 튜브로 만들어 이음새와 중복 마개를 줄인다.
    path=list(map(V,pts))
    if len(path)<3:
        for a,b in zip(path,path[1:]):rod(m,a,b,r,n)
        return
    closed=(path[0]-path[-1]).length<1e-5
    if closed:path.pop()
    if n>=6:n=max(n,8 if r>=.07 else 6)
    if closed and len(path)<=16 and r<=.024:
        # 문고리의 작은 타원은 중간 표본을 추가한다.
        path=[p for i,a in enumerate(path) for p in (a,(a+path[(i+1)%len(path)])*.5625-(path[i-1]+path[(i+2)%len(path)])*.0625)]
    rows=[]
    t=(path[1]-path[0]).normalized()
    u=t.cross(V((0,1,0)) if abs(t.y)<.95 else V((1,0,0))).normalized()
    for i,p in enumerate(path):
        a=path[i-1] if closed or i else p
        b=path[(i+1)%len(path)] if closed or i+1<len(path) else p
        t=((p-a).normalized()+(b-p).normalized()).normalized()
        u=(u-t*u.dot(t)).normalized()
        v=t.cross(u)
        rows.append([p+r*(u*cos(2*pi*j/n)+v*sin(2*pi*j/n)) for j in range(n)])
    if closed:
        start=len(vs)
        for row in rows:vs.extend(row)
        for i in range(len(rows)):
            a=start+i*n;b=start+(i+1)%len(rows)*n
            for j in range(n):
                k=(j+1)%n
                fs.append((a+j,a+k,b+k,b+j));slots.append(m)
    else:loft(m,rows)

def rib(m,path,w,d):
    rows=[]
    if len(path)==6 and w>=.25:
        # 부벽 꼭짓점의 앞뒤를 베지어로 이어 급격한 꺾임을 줄인다.
        src=list(map(V,path));path=[src[0]]
        for i,p in enumerate(src[1:-1],1):
            a=p.lerp(src[i-1],.4)
            b=p.lerp(src[i+1],.4)
            path.extend([a*(1-q)**2+2*q*(1-q)*p+b*q*q for q in (0,.2,.4,.6,.8,1)])
        path.append(src[-1])
    for i,p in enumerate(path):
        t=(V(path[min(i+1,len(path)-1)])-V(path[max(0,i-1)])).normalized()
        u=V((-t.z,0,t.x))
        a,b=w/2,d/2;k=min(a,b)*.19
        border=[(-a,-b),(a,-b),(a,b),(-a,b)]
        if w>=.25:
            border=[(-a+k,-b),(a-k,-b),(a,-b+k),(a,b-k),(a-k,b),(-a+k,b),(-a,b-k),(-a,-b+k)]
        rows.append([V(p)+u*i+V((0,j,0)) for i,j in border])
    loft(m,rows)

def lantern(x,y,z):
    turn('Light',x,y,z,[(-.51,.12),(-.46,.13),(-.29,.155),(-.2,.16)],16)
    turn('Gold',x,y,z,[(-.23,.192),(-.211,.2),(-.186,.164),(-.12,.082),(-.073,.047),(0,.04)],16)
    turn('Slate',x,y,z,[(-.63,.035),(-.555,.113),(-.522,.167),(-.5,.17)],16)
    for s in (-1,1):rod('Wood',(x+s*.115,y,z-.51),(x+s*.153,y,z-.2),.02)

def star(x,y,z,r):
    for i in range(8):
        a=pi*i/4
        rod('Gold',(x,y,z),(x+r*cos(a),y,z+r*sin(a)),r*.16,4,.008)
    rod('Light',(x,y-.05,z),(x,y+.05,z),r*.19,8)

def window(x,y,z,w,h,side=False):
    def panel(m,u,v,t,a,b,c):
        if side=='back':box(m,x+u,y-v,z+t,a,b,c)
        elif side:box(m,x-side*v,y+u,z+t,b,a,c)
        else:box(m,x+u,y+v,z+t,a,b,c)
    panel('Wood',0,0,0,w+.17,.14,h+.15)
    panel('Light',0,-.073,0,w,.04,h)
    for i in (-1,0,1):
        panel('Wood',i*w*.32,-.11,0,.047,.055,h)
    for i in (-1,1):
        panel('Wood',0,-.12,i*h*.23,w,.065,.055)
        panel('Gold',0,-.08,i*h*.5,w+.1,.11,.045)
    panel('Tile',0,-.085,-h*.5-.085,w+.32,.31,.11)
    panel('Ivory',0,-.13,h*.5+.09,w+.25,.26,.07)

def door(x,y,z=.39,step_in=0):
    box('Slate',x,y,z+1.12,1.84,.23,2.29)
    for i in range(8):box('Wood',x+(i-3.5)*.19,y-.127,z+.99,.182,.105,1.98)
    for s in (-1,1):
        box('Gold',x+s*.78,y-.19,z+.974,.062,.085,1.96)
        for h in (.35,1.43):box('Slate',x+s*.55,y-.202,z+h,.47,.08,.094)
        hx=x+s*.136
        rod('Gold',(hx,y-.16,z+.89),(hx,y-.305,z+.89),.052,14)
        rod('Gold',(hx,y-.288,z+.89),(hx,y-.314,z+.89),.079,16,.068)
        rod('Gold',(hx,y-.314,z+.89),(hx,y-.331,z+.89),.068,16,.033)
    for i in range(-4,5):
        h=.58-abs(i)*.098
        box('Light',x+i*.164,y-.14,z+1.99+h/2,.134,.057,h)
    # 두 어깨를 3차 베지어로 이어 중앙의 뾰족아치는 살린다.
    shoulder=[(.91,0),(.91,1.92)]
    for i in range(1,13):
        t=i/12;u=1-t
        shoulder.append((.91*u**3+2.73*u*u*t+1.86*u*t*t,1.92*u**3+6.99*u*u*t+7.47*u*t*t+2.88*t**3))
    rib('Ivory',[(x-a,y-.16,z+b) for a,b in shoulder]+[(x+a,y-.16,z+b) for a,b in shoulder[-2::-1]],.15,.21)
    star(x,y-.287,z+2.65,.22)
    for i in range(3):box('Tile',x,y-.26-i*.26+step_in,z*(3-i)/6,2.06,.6+i*.51,z*(3-i)/3)

def foundation(x,y,w,d,h):
    box('Slate',x,y,h/2,w,d,h)
    box('Tile',x,y,max(.075,h-.1),w+.12,d+.12,.15)
    for s in (-1,1):
        for j in range(int(w)):
            box('Tile' if j%3==1 else 'Slate',x+(j-(int(w)-1)/2)*w/int(w),y+s*d/2,h*.36,w/int(w)-.024,.17,h*.68)

def gable(x,y,z,w,d,rise,mat='Roof',ornate=True):
    # 오목한 지붕과 들린 용마루
    for s in (-1,1):
        def point(u,v):
            return x+s*w*.5*u,y+v*d*.5,z+rise*(1-u)**1.48+.33*v**4*(1-u)
        # 처마부터 용마루까지 연결된 단면으로 만들어 경사면의 법선을 공유한다.
        count=12
        spans=12 if d>3 else 8
        for start,end,key in [(0,count//6,'Ice'),(count//6,count,mat)]:
            rows=[]
            for j in range(spans+1):
                top=[point(k/count,2*j/spans-1) for k in range(start,end+1)]
                bottom=[(a,b,c-.215-.078*abs((a-x)/(w*.5))) for a,b,c in reversed(top)]
                rows.append(top+bottom)
            loft(key,rows)
        line('Gold',[point((count//6)/count,2*j/spans-1) for j in range(spans+1)],.036)
        for k in (3,5):
            line('Tile',[point(k/6,2*j/spans-1) for j in range(spans+1)],.036)
        for f in (-1,1):
            path=[point(k/count,f) for k in range(count+1)]
            rib('Ivory' if ornate else 'Wood',path,.24,.18)
            line('Gold',[(a,b+f*.095,c) for a,b,c in path],.031)
        for j in (-.65,-.31,0,.31,.65):
            line('Tile',[point(k/count,j) for k in range(count+1)],.039,4)
        box('Ivory',x+s*(w/2-.09),y,z+.028,.24,d,.15)
        for j in range(-5,6):
            a=x+s*(w/2-.078)
            b=y+j*d/11.5
            rod('Ice',(a,b,z),(a,b,z-.3-(j*3%5)*.067),.072,5,.01)
    line('Gold',[(x,y+j*d/16,z+rise+.33*(j/8)**4) for j in range(-8,9)],.089)
    
def infill(x,y,z,w,d,h):
    for s in (-1,1):
        loft('Wood',[[(x+s*(.01+u*w*.47),y+b,z+c) for b,c in [(-d/2,-.24),(d/2,-.24),(d/2,h*(1-u*.94)**1.48-.09),(-d/2,h*(1-u*.94)**1.48-.09)]] for u in [i/6 for i in range(7)]])

def shell(x,y,z,w,d,rise):
    foundation(x,y,w+.13,d+.13,.62)
    box('Wood',x,y,z/2+.295,w,d,z-.59)
    for f in (-1,1):
        box('Slate',x,y+f*d/2,z+.045,w,.15,.25)
        box('Gold',x,y+f*d/2,z-.063,w,.18,.052)
    # 박공 벽을 지붕 경사에 맞춘다
    for i in range(6):
        a=w*.5*(1-i/6)
        b=max(.018,w*.5*(1-(i+1)/6))
        loft('Wood',[[(x+sx*t,y+sy*d/2,z-.023+rise*(1-t/(w*.5+.44))**1.48) for sx,sy in ((-1,-1),(1,-1),(1,1),(-1,1))] for t in (a,b)])
    for s in (-1,1):
        for t in (-1,1):
            box('Slate',x+s*w/2,y+t*d/2,z/2,.27,.28,z)
            box('Gold',x+s*w/2,y+t*d/2,.75,.33,.34,.13)
        box('Tile',x+s*w/2,y,z-.42,.25,d+.27,.19)
    gable(x,y,z,w+.88,d+.92,rise)


def porch(x,y,h=3.53):
    gable(x,y-.61,h,2.85,1.62,.8,'Roof',False)
    box('Wood',x,y-1.13,h-.31,2.46,.25,.21)
    for s in (-1,1):
        a=x+s*1.15
        box('Wood',a,y-1.13,(h-.36)/2,.19,.21,h-.36)
        box('Slate',a,y-1.13,.33,.39,.43,.66)
        box('Gold',a,y-1.13,.65,.41,.45,.082)
        rod('Wood',(a,y-1.14,h-1.09),(a,y-.39,h-.28),.107,4)
        lantern(a-s*.23,y-1.22,h-.41)

def chimney(x,y,z):
    box('Slate',x,y,z-1.6,.71,.78,3.2)
    for i in (0,.31):
        box('Tile',x,y,z-i,.89,.96,.17)
    box('Ivory',x,y,z+.118,.94,1.01,.11)
    for s in (-1,1):turn('Wood',x+s*.17,y,z+.15,[(0,.14),(.23,.14),(.26,.19),(.36,.19)],8)

def house(k):
    d=[-.79,.74,0][k]
    z=[3.8,4.13,4.55][k]
    r=[3.34,3.45,2.78][k]
    shell(0,0,z,5.91,4.06,r)
    door(d,-2.04)
    porch(d,-2.04)
    window(0,-2.04,z+.84,1.14,1.43)
    for f in (-1,1):
        for s in (-1,1):
            rod('Slate',(s*1.95,f*2.08,z+.13),(s*.73,f*2.08,z+1.56),.089,4)
            box('Slate',s*.718,f*2.08,z+.91,.13,.18,1.65)
    star(0,-2.16,z+1.968,.211)
    for s in (-1,1):
        if abs(1.98*s-d)>1.5:window(1.98*s,-2.04,1.86,1.12,1.63)
        for j in (-1,1):
            window(s*2.96,j*.91,1.97,1.29,1.75,s)
            window(j*1.49,2.03,2,1.68,1.6,'back') if s==1 else None
        for f in (-1,1):
            path=[(s*a,f*2.26,b) for a,b in [(3.36,.5),(3.37,z-.57),(3.22,z),(2.13,z+r*.26),(1.01,z+r*.63),(.07,z+r+.22)]]
            rib('Ivory',path,.32,.28)
            box('Slate',s*3.35,f*2.26,.13,.57,.64,1.62)
            box('Gold',s*3.35,f*2.26,.94,.58,.65,.13)
    side=-1 if k!=1 else 1
    box('Slate',side*3.26,.17*k,-.279,.63,1.68,.602)
    chimney(-side*1.83,.93,z+r*.71)
    for j in range(4):
        for i in range(5-j):
            a=side*3.21
            b=(i-2+j*.5)*.31+.17*k
            c=.16+j*.276
            rod('Wood',(side*2.96,b,c),(side*3.57,b,c),.152,18)
            rod('Gold',(side*3.565,b,c),(side*3.59,b,c),.121,18)
    if k==2:
        for s in (-1,1):
            box('Slate',s*1.77,-2.17,3.27,1.47,.3,.57)
            star(s*1.77,-2.36,3.26,.26)

def inn():
    foundation(0,0,10.12,5.3,.61)
    box('Wood',0,.41,3.92,9.94,4.43,6.8)
    infill(0,.41,7.47,10.67,4.43,2.67)
    gable(0,.4,7.47,10.67,5.57,2.67)
    for z in (3.34,5.35,7.13):
        box('Slate',0,.41,z,10.21,4.71,.22)
        box('Gold',0,.41,z+.11,10.26,4.73,.05)
    for j in range(-2,3):
        for z in (4.36,6.31,1.96):
            window(j*1.87,2.64,z,1.29,1.37,'back')
    for j in (-1,0,1):
        x=j*1.61
        for z in (4.36,6.31):
            window(x,-1.83,z,1.25,1.43)
        if j:window(x,-1.83,1.86,1,1.6)
    door(0,-1.82)
    porch(0,-1.82)
    chimney(-3.6,1.74,10.44)
    for s in (-1,1):
        x=s*3.67
        for h in (4.36,6.31,1.96):
            for j in (0,1):window(4.98*s,.04+1.74*j,h,1.19,1.37,s)
        box('Slate',x,-1.82,3.77,2.64,1.44,7.02)
        window(x,-2.57,1.98,1.57,1.73)
        infill(x,-1.39,7.36,3.27,3.72,2.95)
        window(x,-3.26,7.99,.74,1.07)
        gable(x,-1.39,7.36,3.27,4.22,2.95)
        turn('Wood',x,-2.46,3.25,[(0,.36),(.72,1.16),(3.34,1.16)],12)
        turn('Light',x,-2.46,3.93,[(0,1.18),(2.69,1.18)],12)
        for k in range(-3,3):
            a=(k+.5)*pi/6
            box('Wood',x+1.148*sin(a),-2.46-1.148*cos(a),5.29,.112,.126,2.82)
        for z in (3.92,4.49,5.28,6.05,6.61):
            turn('Gold',x,-2.46,z,[(-.068,1.215),(.068,1.215)],12)
        turn('Roof',x,-2.46,6.65,[(0,1.29),(.42,.72),(.65,.26)],12)
        turn('Ivory',x,-2.46,6.68,[(0,1.31),(.08,1.265)],12)
        for j in (-1,1):
            rib('Ivory',[(x+j*a,-3.06,b) for a,b in [(1.44,.5),(1.33,3.1),(1.46,5.6),(1.32,7.54),(.57,8.87),(.02,10.52)]],.25,.27)
            box('Slate',x+j*1.44,-3.06,.52,.51,.55,1.04)
            box('Gold',x+j*1.44,-3.06,1.05,.56,.59,.1)
        box('Roof',s*2.03,-2.65,3.07,.64,.09,1.76)
        star(s*2.03,-2.73,3.15,.29)
    window(0,-1.84,8.16,1.24,1.09)
    star(0,-2.07,9.14,.35)

def market():
    foundation(0,0,3.59,2.43,.16)
    for s in (-1,1):
        for f in (-1,1):
            box('Wood',s*1.74,f*1.02,1.39,.16,.19,2.78)
            box('Gold',s*1.74,f*1.02,.59,.2,.23,.13)
            rod('Wood',(s*1.74,f*1.02,1.99),(s*1.08,f*1.02,2.68),.08,4)
        box('Wood',0,s*1.02,2.72,3.92,.24,.22)
        lantern(s*1.41,-1.12,2.61)
    # 시장 지붕의 용마루는 가판과 평행하다
    n=len(vs)
    gable(0,0,2.93,2.63,3.94,1.23)
    vs[n:]=[(-b,a,c) for a,b,c in vs[n:]]
    for j in range(8):
        x=(j-3.5)*.43
        loft('Gold' if j%2 else 'Ivory',[[(a,y,z-.17*(1-(a/1.72)**2)+off) for a,off in [(x-.215,0),(x+.215,0),(x+.215,-.047),(x-.215,-.047)]] for y,z in [(-.75,2.94),(-1.44,2.61),(-1.45,2.38)]])
    box('Wood',0,-.76,.56,3.35,.85,.84)
    for j in range(15):box('Wood',(j-7)*.22,-1.19,.58,.207,.07,.81)
    box('Slate',0,-.75,.99,3.51,.97,.113)
    for j in (-1,0,1):
        x=1.1*j
        box('Tile',x,-.77,1.09,1,.75,.13)
        for k in range(5):
            a=x+(k-2)*.18
            rod('Ice' if j else 'Gold',(a,-1.03,1.15),(a,-.53,1.21),.077,7,.033)
            rod('Slate',(a,-.58,1.2),(a,-.42,1.24),.023,4,.073)
    for x in (-1.34,1.35):
        turn('Wood',x,.74,.16,[(0,.31),(.4,.38),(.75,.31)],10)
        for h in (.31,.76):turn('Slate',x,.74,h,[(0,.354),(.063,.358)],10)


def bath():
    foundation(0,0,10.11,5.29,.51)
    x,y=-1.18,.01
    turn('Wood',x,y,.46,[(0,2.64),(3.07,2.64)],20)
    for i in range(20):
        a=pi*i/10
        if i in (0,1,19):continue
        start=len(vs)
        window(0,-2.61,1.92,.62,2.06)
        vs[start:]=[(x+b*cos(a)-c*sin(a),y+c*cos(a)+b*sin(a),h) for b,c,h in vs[start:]]
    turn('Gold',x,y,3.49,[(-.12,2.95),(.13,2.95)],24)
    profile=[(0,2.95),(.51,2.87),(1.13,2.54),(1.68,1.99),(2.03,1.29),(2.18,.78)]
    turn('Ice',x,y,3.6,profile,32)
    for h,r in profile[:4]:turn('Ivory',x,y,3.6+h,[(-.055,r+.06),(.06,r+.06)],32)
    for i in range(16):
        a=pi*i/8
        line('Ivory' if i%2==0 else 'Gold',[(x+r*sin(a),y-r*cos(a),3.6+h) for h,r in profile]+[(x+.64*sin(a),y-.64*cos(a),6.12)],.118 if i%2==0 else .053)
    turn('Gold',x,y,5.75,[(0,.88),(.18,.86)],24)
    turn('Slate',x,y,5.9,[(0,.73),(.1,.68)],24)
    door(x,-2.58,.36,.19)
    porch(x,-2.42,3.37)
    for j in range(3):
        a=-4.39
        b=-1.65+j*1.24
        turn('Wood',a,b,.47,[(0,.44),(.63,.51),(.84,.51)],12)
        for t in (.12,.74):
            turn('Gold',a,b,.47+t,[(0,.524),(.079,.524)],12)
        for t in (-.16,.16):
            rod('Ivory',(a+t,b-.32,1.44),(a+t,b+.32,1.44),.136,10)
    for j in range(2):
        u=1.78+j*2
        box('Wood',u,1.31,1.18,1.9,1.66,1.68)
        window(u,.48,1.27,1.43,1.24)
        gable(u,1.31,2.28,1.86,2.23,.72,'Roof',False)
    x=2.97
    y=-1.22
    turn('Slate',x,y,.47,[(0,1.78),(.38,1.77)],20)
    turn('Ice',x,y,.81,[(0,1.64),(.07,1.64)],28)
    for j in range(19):
        a=j*2*pi/19
        h=.24+.111*sin(j*4)
        turn('Tile' if j%3 else 'Slate',x+1.65*sin(a),y+1.65*cos(a),.74,[(-.13,.31),(h*.58,.34),(h,.25)],7)

def workshop():
    foundation(0,0,10.09,5.27,.41)
    box('Wood',-.68,.3,2.05,8.67,4.61,3.48)
    for i in range(3):
        x=-3.56+2.88*i
        window(x,-2.022,2.08,2.32,2.03) if i!=2 else door(x,-2.012)
        for s in (-1,1):box('Slate',x+s*1.39,-2.07,1.99,.17,.26,3.94)
        # 톱니 지붕 한 칸. 유리 채광면은 남쪽으로 열린다
        rows=[(x-1.44,3.77),(x-.36,4.17),(x+.47,4.79),(x+1.42,5.91)]
        loft('Slate',[[(x-1.44,y,3.75),(x+1.42,y,3.75),(x+1.42,y,5.9),(x+.47,y,4.78),(x-.36,y,4.16)] for y in (-2.02,2.62)])
        for j in range(4):
            y=-2.42+j*1.32
            loft('Ice', [[(a,b,h),(a,b+1.3,h),(a,b+1.3,h-.14),(a,b,h-.14)] for a,h in rows for b in [y]])
            rib('Ivory',[(a,y,h) for a,h in rows],.137,.131)
        box('Gold',x+1.4,.22,5.92,.17,5.42,.15)
        box('Ivory',x-.06,-2.42,3.73,2.91,.23,.17)
        for j in (0,1):window(x,2.62,1.86,1.55,1.64,'back') if not j else None
    for j in (-1,1):
        window(-5.02,.31+1.06*j,1.93,1.35,1.86,-1)
        x=-3.21+1.27*j
        turn('Tile',x,1.64,3.67,[(0,.64),(1.8,.64),(2.72,.43),(3.46,.41)],12)
        turn('Gold',x,1.64,7.06,[(0,.48),(.24,.47)],12)
    box('Wood',3.73,-1.01,3.03,.39,.42,5.52)
    rod('Wood',(3.73,-.72,5.37),(4.17,-3.57,6.69),.181,8)
    rod('Slate',(3.73,-.91,3.43),(4.04,-2.98,6.37),.137,8)
    rod('Gold',(3.92,-3.56,6.7),(4.42,-3.56,6.7),.28,12)
    rod('Slate',(4.17,-3.56,6.68),(4.17,-3.56,4.7),.049)
    for s in (-1,1):
        rod('Slate',(4.17,-3.56,4.7),(4.17+s*.63,-3.56,3.52),.045)
        box('Slate',4.17+s*.63,-3.56,2.96,.066,.854,1.15)
    box('Ice',4.17,-3.56,3,1.79,.77,1.02)
    for h in (2.415,3.55):box('Wood',4.17,-3.56,h,1.65,.85,.113)
    for x in (-3.63,-1.92):
        for s in (-1,1):
            rod('Wood',(x,-2.87,.93),(x+s*.54,-2.87,.07),.11,5)
        box('Wood',x,-2.87,.95,1.64,.92,.16)
        box('Ice',x,-2.87,1.49,1.36,.78,.94)

def belfry():
    foundation(0,.42,5.42,4.52,.89)
    shell(0,.53,3.64,3.43,3.32,1.62)
    door(0,-1.14,.89)
    box('Tile',0,-1.73,.825,2.53,.48,.13)
    for s in (-1,1):
        window(s*1.72,.45,2.1,1.55,1.73,s)
        for f in (-1,1):
            path=[(s*r,.53+f*r,z) for z,r in [(.79,2.12),(3.57,1.51),(5.65,1.31),(6.97,1.42),(8.15,1.61),(9.23,1.05),(10.47,.64),(11.34,.47)]]
            rib('Ivory',path,.34,.35)
            line('Gold',[(a,b+f*.19,c) for a,b,c in path],.043)
            box('Slate',s*2.12,.53+f*2.12,.79,.59,.61,1.03)
            box('Gold',s*2.12,.53+f*2.12,1.34,.65,.65,.14)
            box('Roof',s*1.57,.53+f*2.08,3.36,.66,.082,1.81)
            box('Gold',s*1.57,.53+f*2.08,4.27,.74,.14,.08)
            rod('Wood',(s*1.57,.53+f*2.08,4.27),(s*1.57,.53+f*1.42,4.27),.074)
            star(s*1.57,.53+f*2.15,3.35,.31)
    for z,w in [(5.44,2.86),(9.21,2.34)]:
        box('Wood',0,.53,z,w,w,.23)
        box('Gold',0,.53,z+.11,w+.09,w+.09,.092)
    turn('Ice',0,.53,9.31,[(0,1.52),(.49,.91),(1.1,.38)],4)
    turn('Gold',0,.53,6.48,[(0,1.1),(.13,1.11),(.21,1.02),(.33,.91),(.74,.74),(1.3,.68),(1.52,.61),(1.67,.39),(1.77,.19),(2.72,.14)],24)
    for z,r in [(6.85,.94),(7.85,.721),(8.05,.62)]:turn('Wood',0,.53,z,[(0,r),(.053,r)],24)
    turn('Slate',0,.53,6.06,[(0,.09),(.12,.21),(.25,.11),(.52,.079)],12)
    for j in range(4):
        box('Tile',0,-2.02-j*.264,(4-j)*.0875,2.46,.315,.175*(4-j))
    for s in (-1,1):
        box('Slate',s*2.4,-1.5,1.37,.33,.33,1.19)
        lantern(s*2.4,-1.5,2.48)




plans=dict(HouseA=lambda:house(0),HouseB=lambda:house(1),HouseC=lambda:house(2),Inn=inn,Market=market,Bath=bath,Workshop=workshop,Belfry=belfry)
def bake(name,scene):
    global vs,fs,slots
    vs,fs,slots=[],[],[]
    plans[name]()
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(-x,-y,z) for x,y,z in vs],[],fs)
    order=list(dict.fromkeys(slots))
    for m in order:mesh.materials.append(mats[m])
    for f,m in zip(mesh.polygons,slots):f.material_index=order.index(m)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.normal_update()
    # 원통·완만한 곡면은 공유 노멀, 기둥 모서리와 마개에는 분리 노멀을 사용한다.
    for face in bm.faces:face.smooth=True
    for edge in bm.edges:
        edge.smooth=edge.is_manifold and edge.calc_face_angle()<radians(63)
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    assert not any(not e.is_manifold for e in bm.edges)
    assert min(f.calc_area() for f in bm.faces)>1e-9
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name='Surface')
    # 면의 지배 축으로 투영한 반복 UV, 2m마다 한 타일
    for f in mesh.polygons:
        n=f.normal
        a=max(range(3),key=lambda i:abs(n[i]))
        u,v=[(1,2),(0,2),(0,1)][a]
        flip=-1 if (n[a]<0)!=(a==1) else 1
        for li in f.loop_indices:
            p=mesh.vertices[mesh.loops[li].vertex_index].co
            uv.data[li].uv=(flip*p[u]/2,p[v]/2)
    ob=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(ob)
    return ob

def export(name,ob):
    path=ROOT/(name+'.fbx')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    result=bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',global_scale=1,
        bake_space_transform=True,bake_anim=False,path_mode='STRIP',use_custom_props=False)
    ob.select_set(False)
    assert result=={'FINISHED'} and path.stat().st_size
    before=set(bpy.data.objects)
    assert bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)=={'FINISHED'}
    imported=set(bpy.data.objects)-before
    assert len(imported)==1
    rb=next(iter(imported))
    mesh=rb.data
    assert mesh.uv_layers and mesh.has_custom_normals and len(mesh.polygons)==len(ob.data.polygons)
    assert ((rb.matrix_world.to_3x3() @ rb.dimensions).length-ob.dimensions.length)**2<.000004
    assert max((rb.matrix_world@mesh.vertices[i].co-v.co).length for i,v in enumerate(ob.data.vertices))<.002
    assert len(mesh.materials)==len(ob.data.materials)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    assert all(e.is_manifold for e in bm.edges)
    bm.free()
    bounds=[[round(min(p[i] for p in ob.bound_box),3),round(max(p[i] for p in ob.bound_box),3)] for i in range(3)]
    print(name,bounds,len(mesh.polygons),len(mesh.materials),path.stat().st_size)
    refs=list(mesh.materials)
    bpy.data.objects.remove(rb,do_unlink=True)
    bpy.data.meshes.remove(mesh)
    for m in refs:
        if not m.users:bpy.data.materials.remove(m)

def photo(scene,obj,name,close=False,back=False):
    for item in objects.values():item.hide_render=item!=obj
    cam=scene.camera
    h=obj.dimensions.z
    w=obj.dimensions.x
    if close:
        target=V((0,1.91,1.98))
        cam.data.type='PERSP'
        cam.data.lens=31
        cam.location=(1.57,6.82,1.68)
    else:
        target=V((0,0,h*.48))
        cam.data.type='ORTHO'
        cam.data.ortho_scale=max(h*1.37,w*1.58)
        cam.location=target+V((8,-17 if back else 17,6))
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(ROOT/(name+'.png'))
    bpy.ops.render.render(write_still=True,scene=scene.name)

def reviews(scene):
    scene.world=bpy.data.worlds.new('Village_Sky')
    scene.world.color=(.45,.55,.72)
    for kind,pos,power in [('SUN',(7,4,8),2.6),('SUN',(-5,-4,5),1.44)]:
        light=bpy.data.lights.new('Village_Sun',kind)
        light.energy=power
        light.angle=.22
        sun=bpy.data.objects.new('Village_Sun',light)
        scene.collection.objects.link(sun)
        sun.rotation_euler=V(pos).to_track_quat('Z','Y').to_euler()
    camera=bpy.data.objects.new('Village_View',bpy.data.cameras.new('Village_View'))
    scene.collection.objects.link(camera)
    scene.camera=camera
    scene.render.engine='CYCLES'
    scene.cycles.samples=3
    scene.cycles.max_bounces=2
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=100
    scene.render.resolution_x=736
    scene.render.resolution_y=640
    scene.render.image_settings.file_format='PNG'
    for name,obj in objects.items():
        photo(scene,obj,name)
    for name in ('HouseA','Inn','Market','Workshop','Bath'):
        photo(scene,objects[name],name+'Entry',True)
    photo(scene,objects['HouseC'],'HouseRear',back=True)

def run():
    global objects,mats
    win=bpy.context.window
    previous=win.scene
    scene=bpy.data.scenes.new('SnowCrownVillageReview')
    try:
        win.scene=scene
        mats={m:material(m) for m in colors}
        objects={}
        for name in plans:
            ob=bake(name,scene)
            objects[name]=ob
            bpy.context.view_layer.update()
            export(name,ob)
        reviews(scene)
    finally:
        win.scene=previous

if __name__=='__main__':run()
