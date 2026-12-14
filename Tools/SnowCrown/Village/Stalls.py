"""설산 장터 여덟 가판. Blender MCP에서 runpy.run_path(...,run_name='__main__') 실행."""
from math import pi, sin, cos, sqrt
from pathlib import Path
import runpy
import bpy

root=Path(__file__).resolve().parent
lib=runpy.run_path(str(root/'build.py'))
g=lib['bake'].__globals__
for key in ('foundation','box','rod','turn','line','loft','rib','lantern'):
    globals()[key]=lib[key]
g['colors'].update(Berry='a5273d',Sage='326b53',Honey='da843b',Crumb='e8b067',Crust='bb6122',
                   KnitRed='a62a37',KnitBlue='21477c',KnitCream='f8e3bc',
                   BoltRed='a22b45',BoltGreen='247869',BoltBlue='20528e',BoltGold='cc8639',
                   ElixirRed='cb2848',ElixirGreen='279668',ElixirBlue='277cbc',Seal='9a2030',
                   Label='ebce9f',Cork='ac6b39')
signs=(-1,1)
colors=['Honey','Roof','Sage','Berry','Roof','Honey','Berry','Sage']


def plank(m,x,y,z,w,d,h,b=.02):
    a,c=w*.5,d*.5
    loft(m,[[(x+u,y+v,t) for u,v in [(-a+b,-c),(a-b,-c),(a,-c+b),(a,c-b),(a-b,c),(-a+b,c),(-a,c-b),(-a,-c+b)]] for t in (z-h*.5,z+h*.5)])


def roof(i):
    # 박공·아치·쌍봉·처마 높이와 모양을 상품 종류에 맞춰 변주한다.
    def point(u,v):
        a=abs(u)
        profile=[1-a,1-u*u,1-a**1.65,(1-a)**1.6,sin(pi*a)*.65+.53*(1-a),
                 cos(u*pi*.5)**.76,1-a**3.4,(1-a)*(.9+.36*u)][i]
        swell=[1.42,1.11,1.16,1.482,1.31,1.16,.94,1.42][i]
        return 2*u,v*1.322,2.91+swell*profile+.083
    def fascia(t):
        return [point(-1+k/16,t) for k in range(33)]
    for j in range(8):
        a=j*.25-1
        mat=colors[i] if i in (2,3,6) and j%2 else 'Roof'
        loft(mat,[[(x,y,h+t) for v,t in [(-1,0),(1,0),(1,-.125),(-1,-.125)] for x,y,h in [point(a+k/16,v)]] for k in range(5)])
        line('Gold' if j%2==0 else 'Tile',[point(a,-1+k*.25) for k in range(9)],.037)
    for s in signs:
        rib('Ivory',fascia(s),.143,.148)
        rib('Gold',[(x,y+s*.079,z-.013) for x,y,z in fascia(s)],.046,.04)
        box('Ivory',s*1.996,0,2.989,.122,2.738,.13)
        # 측면 서까래는 상인 머리 위로만 지나가게 한다.
        rod('Wood',(s*1.744,-1.19,2.72),(s*1.744,1.19,2.72),.102,4)
        for v in signs:
            rod('Wood',(s*1.739,v*1.02,2.33),(s*1.91,v*1.02,3.013),.105,4)
            x,y,h=point(s*.5,v*.78)
            rod('Wood',(s*1.72,v*1.02,2.7),(x,y,h-.122),.079,4)
    # 가운데 줄에 세로 각재를 더해 지붕과 차양을 연결한다.
    for u in [-.76,0,.76]:
        x,y,h=point(u,-.77)
        box('Wood',x,y,(h+2.54)/2,.126,.147,h-2.78)
    for k in range(7):
        x=(k-3)*.49
        mat=colors[i] if k%2==0 else 'Ivory'
        def panel(a,t):
            return x+a,-.995-.44*t,2.823-.305*t-.105*sin(t*pi)-.05*(1-(x+a)**2/3)
        loft(mat,[[panel(a,j/8)[:2]+(panel(a,j/8)[2]+h,) for a,h in [(-.245,0),(.245,0),(.245,-.05),(-.245,-.05)]] for j in range(9)])
        path=[]
        for j in range(13):
            a=j*.49/12-.245
            u,y,h=panel(a,1)
            cut=[.096*cos(a*pi/.49),.12*(1-abs(a)/.245),.066*cos(2*a*pi/.49)][i%3]
            path.append((u,y,h-.17-cut))
        loft(mat,[[(u,y+d,z) for d,z in [(0,p),(.042,p),(.042,panel(u-x,1)[2]),(0,panel(u-x,1)[2])]] for u,y,p in path])
        line('Gold',path,.014)
        line('Gold',[panel(a,1) for a in (-.245,0,.245)],.023)
    # 종목 간판은 파인 목판과 금속 외곽선, 실제 상품 모양의 부조로 구성한다.
    z=3.19 if i!=4 else 3.1
    w=[.52,.61,.42,.39,.46,.4,.59,.56][i]
    h=[.29,.24,.37,.45,.31,.41,.27,.32][i]
    for s in signs:
        rod('Gold',(s*w*.6,-1.035,2.71),(s*w*.6,-1.19,z),.039,8)
    outline=[(w*cos(a*pi/18),h*sin(a*pi/18)) for a in range(36)]
    loft('Wood',[[(x,y,z+t) for x,t in outline] for y in (-1.28,-1.17)])
    line('Gold',[(x,-1.289,z+t) for x,t in outline+[outline[0]]],.029,8)
    start=len(g["vs"])
    emblem(i,z)
    # 부조가 목판에 붙도록 정면 방향만 얕게 압축한다.
    for k in range(start,len(g["vs"])):
        x,y,h=g["vs"][k]
        g["vs"][k]=(x,-1.298+.42*(y+1.33),h)


def emblem(i,z):
    y=-1.33
    if i==1:
        fish(0,y,z,.93)
    elif i==0:
        loaf(0,y,z,.38)
    elif i==6:
        for j,m in enumerate(('BoltBlue','BoltGold','BoltRed')):
            rolls((j-1)*.253,y,z+.03*(j%2),m,True)
    elif i==2:
        apple(0,y,z-.21,'Berry',1.76)
    elif i in (3,4):
        bottle(0,y,z-.245,'Ice' if i==4 else 'ElixirBlue',i==4,1.14)
    elif i==5:
        hat(0,y,z-.263,'KnitRed','KnitCream',1.18)
    else:
        cheese(0,y,z-.156,1.28)


def frame(i):
    foundation(0,0,3.59,2.43,.16)
    for s in signs:
        for f in signs:
            x,y=s*1.74,f*1.02
            plank('Wood',x,y,1.435,.172,.192,2.67)
            plank('Slate',x,y,.38,.229,.251,.44)
            for z in [.61,2.43]:
                plank('Gold',x,y,z,.234,.259,.086)
            rod('Wood',(x,y,2.04),(s*1.12,y,2.68),.091,4)
        box('Wood',0,s*1.02,2.697,3.92,.24,.22)
        box('Gold',0,s*1.13,2.686,3.945,.058,.052)
        lantern(s*1.411,-1.025,2.601)
    # 앞판에 각재와 금속 못을 고정한다.
    box('Wood',0,-.76,.56,3.35,.85,.84)
    for j in range(15):
        x=(j-7)*.22
        plank('Wood',x,-1.19,.58,.21,.076,.81,.012)
        rod('Gold',(x,-1.222,.882),(x,-1.247,.882),.02,8)
    for z in [.244,.942]:
        plank('Slate',0,-1.231,z,3.36,.071,.093)
        plank('Gold',0,-1.27,z,.95,.03,.026,.009)
    for s in signs:
        rod('Wood',(s*.36,-1.247,.29),(s*1.332,-1.247,.903),.065,4)
    plank('Slate',0,-.75,.987,3.51,.97,.11)
    plank('Wood',0,-.75,1.046,3.45,.952,.05)
    for j in [-1,0,1]:
        x=j*1.037
        plank('Wood',x,-.78,1.102,.993,.812,.078)
        for s in signs:
            box('Wood',x+s*.48,-.78,1.17,.041,.808,.093)
            box('Gold',x,-.78+s*.39,1.156,.964,.031,.068)
    for x in (-1.3,1.3):
        turn('Wood',x,.709,.16,[(0,.31),(.13,.34),(.39,.37),(.65,.34),(.75,.31)],24)
        for h in (.31,.76):
            turn('Slate',x,.709,h,[(0,.36),(.063,.357)],24)
    roof(i)

# 단면 사이의 UV를 공유해 반죽과 뜨개질의 결이 도중에 돌아가지 않게 한다.
unwrap={}
caps={}

def mapped(m,rings,uvs,paint):
    start=len(g['vs'])
    base=len(g['slots'])+1
    n=len(rings[0])
    loft(m,rings)
    for j,row in enumerate(uvs):
        for k,uv in enumerate(row):
            unwrap[start+j*n+k]=uv
            if j+1<len(rings):
                g['slots'][base+j*n+k]=paint(j,k)


def surface(mesh):
    data=mesh.uv_layers.active.data
    for f in mesh.polygons:
        if f.vertices[0] not in unwrap:
            continue
        coords=[unwrap[i] for i in f.vertices]
        if len({u for u,v in coords})==1:
            for li in f.loop_indices:
                p=mesh.vertices[mesh.loops[li].vertex_index].co
                if mesh.loops[li].vertex_index in caps:
                    data[li].uv=caps[mesh.loops[li].vertex_index]
                elif mesh.materials[f.material_index].name.startswith('Village_Crust'):
                    data[li].uv=(.1+.5*p.y,.5+.4*(p.z-2))
                else:
                    data[li].uv=(p.x,p.y)
            continue
        if max(v for u,v in coords)-min(v for u,v in coords)>.5:
            coords=[(u,v+1 if v<.5 else v) for u,v in coords]
        for li,(u,v) in zip(f.loop_indices,coords):
            data[li].uv=(u,v) if mesh.materials[f.material_index].name.startswith(('Village_Crust','Village_Crumb')) else (v,u)


def loaf(x,y,z,width,bun=False):
    # 칼집을 낸 긴 반죽과 둥근 시골빵. 발효된 단면은 밑을 평평하게 다듬는다.
    n=24
    cuts=[-.28,.28] if bun else [-.45,0,.45]
    sections=[(-1,0),(-.97,0),(-.88,0),(-.74,0)]
    for c in cuts:
        sections.extend((c+t*(1.22 if bun else 1),h) for t,h in
                        [(-.137,0),(-.087,.06),(-.05,-.089),(.018,-.172),(.084,.028),(.141,0)])
    sections.extend([(.74,0),(.88,0),(.97,0),(1,0)])
    rings=[]
    uvs=[]
    for t,h in sections:
        row=[]
        uv=[]
        for k in range(n):
            a=k*2*pi/n
            accent=max(0,cos(a-2.32))**2
            u=t+.17*sin(a-2.32)*(1-t*t)
            r=sqrt(1-.992*abs(u)**(2.03 if bun else 3.55))
            r*=1+h*accent+.028*sin(a*3+t*4+x)+.023*sin(7*t+y*5)
            row.append((x+u*width,y-r*(.172 if bun else .119)*sin(a)+.009*t,
                        z+max(-.104,-r*(.175 if bun else .144)*cos(a))))
            uv.append(((u+1)*.5,k/n))
        rings.append(row)
        uvs.append(uv)
    def paint(j,k):
        if 5<=j<4+6*len(cuts) and (j-4)%6 in (2,3) and 5<=k<=12:
            return 'Crumb'
        return 'Crust'
    mapped('Crust',rings,uvs,paint)


def apple(x,y,z,m,s=1):
    turn(m,x,y,z,[(s*a,s*b) for a,b in [(0,.045),(.03,.082),(.112,.118),(.167,.118),(.205,.096),(.221,.058),(.197,.019)]],16)
    rod('Wood',(x,y,z+.192*s),(x+s*.031,y,z+s*.281),.011*s,6)
    loft('Sage',[[(x+u*s,y+v*s,z+s*t) for v,t in [(-d,h),(0,h+.017),(d,h),(0,h-.008)]] for u,d,h in [(.013,.009,.244),(.088,.056,.29),(.144,.006,.282)]])


runpy.run_path(str(root/'Trout.py'))['install'](globals())


def elixir(x,y,z,m,s):
    # 유리 바닥과 어깨, 좁은 목을 잇고 종이 라벨에 금박 테두리를 둘렀다.
    def spun(mat,profile,n=24,trim=()):
        rings=[]
        uvs=[]
        start=len(g['vs'])
        length=[0]
        for (h0,r0),(h,r) in zip(profile,profile[1:]):
            length.append(length[-1]+sqrt((h-h0)**2+(r-r0)**2))
        for j,(h,r) in enumerate(profile):
            row=[]
            for k in range(n):
                # 이음선은 유리병 뒷면에 둔다.
                a=2*pi*k/n
                u,v=r*sin(a),r*cos(a)
                row.append((x+u*s,y+v*s,z+h*s))
                if j in (0,len(profile)-1):
                    caps[start+j*n+k]=(.5+u*3.4,.5+v*3.4)
            rings.append(row)
            uvs.append([(length[j]/length[-1],k/n) for k in range(n)])
        mapped(mat,rings,uvs,lambda j,k:'Gold' if j in trim else mat)
    shoulder={'ElixirRed':.217,'ElixirGreen':.236,'ElixirBlue':.197}[m]
    spun(m,[(0,.077),(.005,.095),(.018,.105),(.045,.115),(.076,.119),
            (.172,.119),(shoulder,.114),(shoulder+.026,.102),(.271,.083),
            (.29,.059),(.307,.047),(.33,.046),(.348,.05),(.351,.061),
            (.36,.066),(.379,.066),(.389,.059),(.391,.044)],24,(10,13))
    spun('Label',[(.079,.12),(.082,.122),(.088,.122),(.156,.122),(.162,.122),(.165,.12)],24,(1,3))
    spun('Cork',[(.386,.04),(.414,.043),(.432,.046),(.438,.04)],16)
    # 봉인 위의 작은 별은 눌린 밀랍과 겹쳐 앉게 한다.
    rod('Seal',(x,y-.117*s,z+.123*s),(x,y-.132*s,z+.123*s),.036*s,16)
    loft('Gold',[[(x+u*s,y-d*s,z+(.123+h)*s) for u,h in
                  [(-.021,0),(-.006,.006),(0,.028),(.006,.006),(.021,0),
                   (.006,-.006),(0,-.028),(-.006,-.006)]] for d in (.131,.136)])


def bottle(x,y,z,m,pot=False,s=1):
    if not pot:
        elixir(x,y,z,m,s)
        return
    profile=[(0,.092),(.028,.108),(.089,.155),(.19,.167),(.26,.152),(.33,.108),(.354,.124)]
    turn(m,x,y,z,[(s*t,s*r) for t,r in profile],20)
    h=.354
    r=.123
    turn('Gold',x,y,z+s*h,[(0,s*r),(.029*s,s*r)],20)
    turn('Slate',x,y,z+s*h+.023*s,[(0,s*r*.8),(.011*s,s*r*.81)],16)
    for f in signs:
        line('Gold',[(x+f*s*(.114+.104*sin(k*pi/12)),y,z+s*(.214+.091*cos(k*pi/12))) for k in range(13)],.017*s,8)


def knit(x,y,z,m,rows,colors,depth=1,tilt=0,n=24):
    # 롤업 챙, 배색과 폼폼을 포함한 회전 단면. 폭은 한 바퀴에 한 타일이다.
    rings=[]
    uvs=[]
    length=0
    for j,(h,r) in enumerate(rows):
        if j:
            length+=sqrt((h-rows[j-1][0])**2+(r-rows[j-1][1])**2)
        rings.append([(x+r*sin(k*2*pi/n)+tilt*h,y+r*cos(k*2*pi/n)*depth,z+h) for k in range(n)])
        uvs.append([(length,k/n) for k in range(n)])
    def paint(j,k):
        return colors.get(j,m)
    mapped(m,rings,uvs,paint)


def hat(x,y,z,m,trim,s=1):
    profile=[(0,.184),(.008,.209),(.028,.219),(.076,.219),(.089,.219),
             (.111,.215),(.121,.198),(.115,.186),(.135,.185),(.153,.184),
             (.177,.181),(.214,.176),(.245,.165),(.277,.147),(.301,.128),
             (.323,.097),(.338,.062),(.349,.015)]
    knit(x,y,z,m,[(h*s,r*s) for h,r in profile],
         {0:trim,1:trim,2:trim,4:trim,5:trim,6:trim,9:trim,13:trim},tilt=.092)
    knit(x+.036*s,y,z+.401*s,trim,[(s*.073*sin(k*pi/11),s*.073*cos(k*pi/11)) for k in range(-5,6)],{},n=18)


def mitten(x,y,z,m,side):
    trim='KnitCream'
    rows=[(0,.076),(.008,.09),(.061,.09),(.072,.08),(.074,.07),(.108,.074),
          (.142,.089),(.165,.095),(.192,.095),(.23,.093),(.257,.082),
          (.279,.06),(.292,.035),(.296,.01)]
    knit(x,y,z,m,rows,{0:trim,1:trim,2:trim,7:trim},.61,side*.11,16)
    knit(x-.037*side,y-.033,z+.097,m,[(0,.026),(.033,.04),(.089,.036),
         (.11,.03),(.122,.014),(.124,.006)],{},.82,-side*.47,14)


def cheese(x,y,z,s):
    turn('Honey',x,y,z,[(s*a,s*b) for a,b in [(0,.181),(.031,.199),(.151,.199),(.171,.184)]],24)
    turn('Ivory',x,y,z+.02*s,[(0,.202*s),(.121*s,.202*s)],24)
    for a,b,r in [(-.057,.079,.033),(.067,.052,.02),(.031,.112,.018)]:
        rod('Honey',(x+s*a,y-.183*s,z+s*b),(x+s*a,y-.199*s,z+s*b),s*r,12)


def rolls(x,y,z,m,sign=False):
    # 한 겹의 원단을 감아 끝단에 말린 단면과 층 사이의 그늘이 생긴다.
    rings=[]
    uvs=[]
    start=len(g['vs'])
    steps=60
    length=.102 if sign else .299
    coords=[(-length+.004,-.013),(-length,-.008),(-length,.008),(-length+.004,.013),
            (length-.004,.013),(length,.008),(length,-.008),(length-.004,-.013)]
    seam=[0,.01,.035,.045,.5,.51,.535,.545]
    for j in range(steps+1):
        t=j/steps
        a=t*5*pi+1.68+x*.05
        radius=.021+.079*t
        row=[]
        for k,(u,v) in enumerate(coords):
            r=radius+v+.0017*sin(2*a+x+u*6)
            row.append((x+r*cos(a),y+u+.004*cos(a*2+u*4),z+r*sin(a)))
            if j in (0,steps):
                caps[start+j*8+k]=(.5+u,.5+v)
        rings.append(row)
        uvs.append([(t*(.36+.64*t),v) for v in seam])
    mapped(m,rings,uvs,lambda j,k:m)
    # 2개의 금실 끈은 원단의 외곽을 따라가도록 감는다.
    if not sign:
        for d in (-.176,.176):
            rod('Gold',(x,y+d-.014,z),(x,y+d+.014,z),.115,24)


def display(i):
    frame(i)
    for j in [-1,0,1]:
        x=1.037*j
        if i==0:
            if j==0:
                for k in signs:
                    for t in signs:
                        loaf(x+.209*k,-.78+.179*t,1.244,.193+.011*k*t,True)
                loaf(x+.014,-.77,1.426,.218,True)
            else:
                for k in range(3):
                    loaf(x,-1.018+k*.239,1.244,.417-.031*((k+j)%3))
                if j<0:loaf(x+.02,-.898,1.46,.387)
        elif i==1:
            plank('Ice',x,-.78,1.158,.914,.722,.056)
            for k in range(3):
                fish(x,-1.014+k*.229,1.311,.958-.073*((j+k)%3))
        elif i==2:
            for k in range(3):
                for l in range(3):
                    apple(x+.271*(k-1),-.78+.236*(l-1),1.142,['Berry','Honey','Sage'][j+1],.98+.043*((k+l)%2))
        elif i==3:
            for k in range(3):
                for t in signs:
                    bottle(x+.291*(k-1),-.78+t*.176,1.14,['ElixirRed','ElixirBlue','ElixirGreen'][(j+k)%3],False,.894 if t<0 else 1.182)
        elif i==4:
            for t in signs:
                bottle(x+t*.228,-.947,1.14,['Roof','Tile','Sage'][j+1],True,.97)
            bottle(x,-.57,1.14,'Ivory',True,1.12)
        elif i==5:
            if j:
                m='KnitRed' if j<0 else 'KnitBlue'
                hat(x+.192*j,-.897,1.141,m,'KnitCream',1.075)
                hat(x-.225*j,-.643,1.141,'KnitCream',m,.97)
            else:
                for t in signs:
                    m='KnitRed' if t>0 else 'KnitBlue'
                    for k in signs:
                        mitten(.228*t+.117*k,-.956+.038*k,1.141,m,k)
                hat(0,-.611,1.141,'KnitBlue','KnitRed',1.18)
        elif i==6:
            for k in range(3):
                rolls(x+.255*(k-1),-.78,1.253,['BoltRed','BoltGreen','BoltBlue'][(k+j)%3])
            for f in signs:
                rolls(x+f*.126,-.78,1.452,'BoltGold' if j==0 or f==j else 'BoltRed')
        else:
            for f in signs:
                cheese(x+f*.224,-.933,1.141,1.033)
            for k in range(2+j):
                cheese(x,-.563,1.141+k*.157,.918)


plans={'Market'+chr(65+i):(lambda i=i: display(i)) for i in range(8)}

def run(names=None):
    win=bpy.context.window
    old=win.scene
    scene=bpy.data.scenes.new('SnowStalls')
    before=set(bpy.data.materials)
    images=set(bpy.data.images)
    class Views(dict):
        def __missing__(self,key):
            return self['MarketA']
    try:
        win.scene=scene
        g['plans']=plans
        g['objects']=Views()
        g['mats']={k:bpy.data.materials.get('Village_'+k) or lib['material'](k) for k in lib['colors']}
        report={}
        for name in names or plans:
            unwrap.clear()
            caps.clear()
            ob=lib['bake'](name,scene)
            surface(ob.data)
            g['objects'][name]=ob
            bpy.context.view_layer.update()
            lib['export'](name,ob)
            report[name]=[len(ob.data.polygons),list(ob.dimensions),len(ob.data.materials)]
        def capture(sc,obj,name,close=False,back=False):
            if name in plans:
                lib['photo'](sc,obj,name)
        g['photo']=capture
        if names is None:lib['reviews'](scene)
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
