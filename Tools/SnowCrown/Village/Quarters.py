"""설산 마을 추가 주택 7종. Blender MCP에서 runpy.run_path(...,run_name='__main__') 실행."""
from pathlib import Path
from math import pi,cos,sin
import runpy
import bpy
ROOT=Path(__file__).resolve().parent
lib=runpy.run_path(str(ROOT/'build.py'))
g=lib['bake'].__globals__
for key in ('box','rod','turn','gable','loft','foundation','infill','window','door','porch','star','chimney','lantern','line'):
    globals()[key]=lib[key]
signs=(-1,1)

def window(x,y,z,w,h,side=False):
    # 안쪽 격자, 앞쪽 물끊기 턱과 창대 아래 받침을 별도로 돌출한다.
    start=len(g['vs'])
    lib['window'](0,0,0,w,h)
    for s in signs:
        a=s*(w/2+.035)
        box('Slate',a,-.107,0,.086,.162,h+.098)
        box('Gold',a,-.191,0,.023,.013,h+.045)
        box('Wood',a,-.122,-h/2,.124,.162,.099)
        box('Wood',s*w*.372,-.052,-h/2-.245,.102,.12,.26)
        rod('Wood',(s*w*.372,-.056,-h/2-.36),(s*w*.372,-.225,-h/2-.119),.056,5)
    box('Slate',0,-.139,h/2+.042,w+.266,.29,.069)
    box('Gold',0,-.239,-h/2-.057,w+.226,.023,.033)
    if w>1.18:
        for s in signs:
            rod('Wood',(s*w*.32,-.153,h*.231),(s*w*.19,-.153,h*.48),.027,5)
        rod('Gold',(0,-.168,h*.234),(0,-.198,h*.234),.067,4)
    def local(p):
        a,b,c=p
        if side=='back':return x-a,y-b,z+c
        if side:return x-side*b,y+side*a,z+c
        return x+a,y+b,z+c
    g['vs'][start:]=[local(v) for v in g['vs'][start:]]

def corbel(x,wall,front,top):
    # 기둥을 허공에 세우지 않고 벽체에 박은 촉과 활꼴 까치발로 하중을 받는다.
    box('Slate',x,wall,top-.476,.194,.22,.953)
    box('Wood',x,(wall+front)/2,top-.075,.16,abs(wall-front)+.128,.157)
    path=[(x,wall+(front-wall)*(1-cos(a*pi/12)),top-.882+.769*sin(a*pi/12)) for a in range(7)]
    line('Wood',path,.097,8)
    box('Gold',x,wall-.042,top-.83,.215,.19,.089)
    rod('Gold',(x,wall-.087,top-.682),(x,wall-.161,top-.682),.051,8)

def door(x,y,z=.39):
    lib['door'](x,y,z)
    for s in signs:
        for h in (.35,1.43):
            for t in (.38,.69):
                rod('Gold',(x+s*t,y-.227,z+h),(x+s*t,y-.26,z+h),.031,8)
        a=x+s*.136
        rod('Slate',(a,y-.168,z+.87),(a,y-.209,z+.87),.113,8)
        # 문고리는 위쪽 두 끝을 고정쇠 안에 넣고 타원 둘레를 이어 만든다.
        ring=[]
        for i in range(33):
            t=pi/2+.08+(2*pi-.16)*i/32
            ring.append([(a+(.076+.016*cos(v))*cos(t),y-.312+.016*sin(v),z+.829+(.096+.016*cos(v))*sin(t))
                         for v in [j*pi/4 for j in range(8)]])
        loft('Gold',ring)
        box('Slate',x+s*.89,y-.152,z+.145,.26,.32,.295)
        box('Gold',x+s*.89,y-.152,z+.293,.268,.326,.045)
    for i in range(3):
        box('Slate',x,y-.536-i*.515,z*(3-i)/3-.047,2.062,.07,.042)

def block(x,y,w,d,z,h,m='Wood'):
    box(m,x,y,(z+h)/2,w,d,h-z)
    for i in signs:
        for j in signs:
            box('Slate',x+i*w/2,y+j*d/2,(z+h)/2,.17,.17,h-z)
            box('Gold',x+i*w/2,y+j*d/2,z+.19,.22,.22,.095)
            box('Wood',x+i*w/2,y+j*d/2,h-.434,.223,.223,.27)
            box('Tile',x+i*w/2,y+j*d/2,h-.512,.254,.254,.075)
        box('Wood',x+i*w/2,y,z+.089,.164,d,.163)
        box('Wood',x,y+i*d/2,z+.082,w,.152,.143)
    box('Slate',x,y,h-.17,w+.26,d+.26,.19)
    box('Gold',x,y,h-.27,w+.29,d+.29,.047)

def paired(x,y,w,d,z,r,side=False):
    if not side:
        infill(x,y,z,w+.63,d,r)
        gable(x,y,z,w+.63,d+.78,r)
    else:
        a=len(g['vs'])
        infill(0,0,z,d+.65,w,r)
        gable(0,0,z,d+.65,w+.72,r)
        g['vs'][a:]=[(x-b,y+c,t) for c,b,t in g['vs'][a:]]

def hip(x,y,w,d,z,h):
    def section(a,b,t):
        return [(x+i*a/2,y+j*b/2,t) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))]
    rows=[section(w,d,z-.18),section(w,d,z),section(w-.93,d-.81,z+.17*h),section(w*.41,.26,z+h)]
    loft('Roof',rows)
    box('Ivory',x,y,z-.028,w+.06,d+.06,.113)
    box('Ice',x,y,z+h,w*.41+.27,.41,.23)
    for s in signs:
        box('Gold',x+s*(w*.205+.071),y,z+h,.082,.448,.259)
        for j in range(9):
            a=x+w*(j-4)/10
            box('Wood',a,y+s*(d*.5-.24),z-.237,.113,.399,.168)
            box('Tile',a,y+s*(d*.5-.428),z-.346,.099,.12,.117)
        for j in range(6):
            box('Wood',x+s*(w*.5-.22),y+d*(j-2.5)/7,z-.237,.398,.114,.167)
    for a in range(4):
        line('Gold',[r[a] for r in rows[1:]],.064)
        for k in (.25,.55,.8):
            p,q=[tuple((1-k)*v+k*u for v,u in zip(rows[2][i],rows[3][i])) for i in (a,(a+1)%4)]
            rod('Roof',p,q,.031,5)
        for f in (.25,.5,.75):
            line('Tile',[tuple(v*(1-f)+u*f for v,u in zip(r[a],r[(a+1)%4])) for r in rows[1:]],.034,5)

def barrel(x,y,z=0):
    # 장작 마당과 같은 통 제작법으로 나무결·쇠테·고정못을 유지한다.
    if 'cooper' not in g:
        g['cooper']=runpy.run_path(str(ROOT.parent/'Yards'/'build.py'))
    yard=g['cooper']
    for key in ('Stave','Iron'):
        if key not in g['mats']:g['mats'][key]=yard['material'](key)
    def emit(key,rows):
        i=len(g['vs'])
        loft(key,rows)
        tags=g.setdefault('barrel_labels',{})
        for j in range(i,len(g['vs'])):tags[j]=(key,None,(x,y,z,.332,.78),None)
    yard['barrel_parts'](x,y,z,.332,.78,emit,turn,rod,True)

def brace(x,y,z,s):
    rod('Wood',(x,y,z-.83),(x+s*.74,y,z),.11,4)
    box('Gold',x,y,z-.73,.21,.23,.11)

def entry(x):
    door(x,-2.04)
    for s in signs:
        a=x+s*1.029
        box('Wood',a,-2.165,2.91,.118,.48,.12)
        lantern(a,-2.32,2.89)

def awning(x,w):
    # 벽 고정 도리에서 가판 앞 가로보로 이어지는 차양과 둥근 천 끝단
    box('Wood',x,-2.09,3.047,w+.06,.178,.177)
    box('Wood',x,-2.991,2.531,w+.032,.155,.115)
    for j in range(8):
        a=x+w*((j+.5)/8-.5)
        m='Tile' if j%2 else 'Ivory'
        loft(m,[[(a+t*w/16,-2.04-1.042*k,3.106-.48*k-.095*sin(k*pi)+u) for t,u in [(-1,0),(1,0),(1,-.047),(-1,-.047)]] for k in [q/8 for q in range(9)]])
        edge=[]
        for k in range(17):
            b=a+w*(k-8)/128
            h=2.485-.132*sin(k*pi/16)
            edge.append((b,-3.114,h))
        loft(m,[[(b,y,h),(b,y+.042,h),(b,y+.042,2.626),(b,y,2.626)] for b,y,h in edge])
        loft('Gold',[[(b,y-.008,h-.014),(b,y+.017,h-.014),(b,y+.017,h+.014),(b,y-.008,h+.014)] for b,y,h in edge])
    for s in signs:
        a=x+s*(w/2-.09)
        rod('Wood',(a,-3,.08),(a,-3,2.594),.083,10)
        turn('Slate',a,-3,0,[(0,.107),(.269,.107),(.329,.089)],10)
        turn('Gold',a,-3,.256,[(0,.109),(.074,.109)],10)
        rod('Wood',(a,-3,1.882),(a,-2.319,2.822),.056,7)
        rod('Wood',(a,-3,2.054),(a-s*.436,-3,2.534),.049,7)
        rod('Gold',(a,-3,2.27),(a,-3,2.39),.101,8)
        for b in (-2.259,-2.797):
            box('Slate',a-s*.14,b,.531,.169,.173,1.062)
            box('Tile',a-s*.14,b,.095,.22,.22,.19)
    box('Wood',x,-2.52,.614,w-.295,.68,.914)
    for j in range(14):
        a=x+w*.89*(j-6.5)/14
        box('Wood',a,-2.863,.618,.191,.049,.792)
    for h in (.227,1.01):
        box('Slate',x,-2.886,h,w-.287,.11,.103)
        for j in range(8):
            a=x+(j-3.5)*.376
            rod('Gold',(a,-2.932,h),(a,-2.957,h),.024,8)
    for j in (-1,0,1):
        a=x+j*.926
        for s in signs:
            rod('Tile',(a+s*.41,-2.919,.279),(a-s*.41,-2.919,.965),.049,4)
        rod('Gold',(a,-2.94,.627),(a,-2.995,.627),.121,4)
        rod('Ice',(a,-2.984,.627),(a,-3.003,.627),.079,4)
    box('Tile',x,-2.52,1.13,w-.13,.83,.13)
    box('Gold',x,-2.932,1.138,w-.18,.022,.035)
    for i in range(7):
        a=x+(i-3)*.365
        b=-2.564-.132*sin(i*4)
        h=.39+.095*cos(i*4)
        # 어깨와 목의 접선을 맞춰 병 크기가 달라도 하이라이트가 이어진다.
        belly=.142 if i%3!=1 else .151
        profile=[(0,.094),(.009,.111),(.023,.121)]
        for k in range(1,6):
            t=k/5
            profile.append((.023+(.42*h-.023)*t,.121+(belly-.121)*sin(t*pi/2)))
        for k in range(1,10):
            t=k/9
            profile.append((h*(.42+.47*t),.056+(belly-.056)*(.5+.5*cos(pi*t))))
        profile.append((h,.056))
        turn(('Ice','Tile','Gold')[i%3],a,b,1.195,profile,32)
        turn('Gold',a,b,1.191+h,[(0,.057),(.006,.068),(.014,.073),(.035,.073),(.043,.067),(.046,.056)],28)
        turn('Wood',a,b,1.234+h,[(0,.046),(.034,.046),(.04,.041)],24)

def shop():
    foundation(0,0,5.96,4.13,.37)
    block(0,0,5.82,4.04,.31,3.53)
    hip(0,0,6.57,4.76,3.56,1.22)
    entry(-1.63)
    window(1.16,-2.025,1.89,2.76,1.41)
    awning(1.16,3.18)
    for i in signs:
        window(i*2.92,0,1.92,2.48,1.35,i)
        window(i*1.4,2.04,1.82,1.65,1.12,'back')

    chimney(2.03,.91,4.85)

def balcony():
    foundation(0,0,5.27,4.14,.45)
    block(0,0,5.14,4.04,.41,3.53,'Tile')
    block(0,-.13,5.91,4.49,3.51,6.22)
    hip(0,-.1,6.69,5.38,6.24,2.16)
    entry(1.22)
    window(-1.24,-2.055,1.83,1.67,1.54)
    for i in signs:
        for j in signs:
            window(i*2.96,-.16+j*1,4.83,1.28,1.65,i)
            window(j*1.28,2.1 if i>0 else 2.028,4.82 if i>0 else 1.93,1.73,1.58,'back')
        window(i*2.59,0,1.87,1.34,1.75,i)
        brace(i*2.36,-2.16,3.54,-i)
    for j in (-1,0,1):window(j*1.78,-2.397,4.91,1.35,1.68)
    box('Slate',0,-2.77,3.55,5.56,1.19,.21)
    for i in range(17):
        box('Wood',(i-8)*.323,-2.798,3.673,.311,1.087,.053)
    for i in signs:
        box('Wood',i*1.51,-2.69,3.39,.145,1.28,.16)
        box('Gold',i*2.624,-3.27,4.111,.151,.152,.114)
        for t in (.334,.676):
            box('Wood',i*2.624,-3.27+t,4.131,.081,.112,1.062)
    box('Wood',0,-3.27,3.87,5.37,.076,.073)
    for j in range(12):
        x=-2.62+j*.476
        box('Wood',x,-3.27,4.12,.093,.101,1.08)
        if j in (0,11):
            rod('Wood',(x,-2.26,2.44),(x,-3.27,3.51),.123,4)
            box('Slate',x,-2.16,2.53,.27,.41,.62)
            box('Gold',x,-2.17,2.24,.31,.43,.09)
            box('Wood',x,-2.77,4.65,.14,1.07,.15)
    box('Gold',0,-3.27,4.65,5.5,.15,.13)
    box('Ivory',0,-3.27,4.75,5.51,.17,.08)
    chimney(-1.67,1.2,7.99)

def crossed():
    foundation(0,0,5.95,4.11,.43)
    block(0,.65,5.81,2.75,.39,4.03)
    paired(0,.65,5.81,2.75,4.03,2.61,True)
    block(-.95,-.72,3.06,2.61,.38,4.69,'Slate')
    paired(-.95,-.72,3.06,2.61,4.69,2.8)
    entry(-.95)
    window(-.95,-2.04,4.35,1.24,1.53)
    star(-.95,-2.12,5.69,.35)
    for i in signs:
        window(2.919*i,.67,1.96,1.48,1.72,i)
        window(2.919*i,.67,4.52,.74,.95,i)
        window(i*1.42,2.04,2.05,1.63,1.84,'back')
        brace(-.95+i*1.39,-2.14,4.03,-i)
    window(1.78,-.73,2,1.46,1.82)
    chimney(1.59,1.14,6.99)
    for i in range(2):barrel(1.16+i*.72,-1.46,.43)


def roundhouse():
    turn('Slate',0,0,0,[(0,2.13),(.036,2.17),(.45,2.17),(.48,2.16),(.56,2.064),(.58,2.045),(4.41,2.045)],72)
    for j in range(1,16):
        a=j*pi/8
        if j not in (1,15) and j%2==0:
            start=len(g['vs'])
            window(0,-2.03,2.07,.59,1.66)
            g['vs'][start:]=[(x*cos(a)-y*sin(a),x*sin(a)+y*cos(a),z) for x,y,z in g['vs'][start:]]
        x,y=2.023*sin(a),-2.023*cos(a)
        if j%2:
            turn('Tile',x,y,.44,[(0,.14),(3.7,.14)],8)
            turn('Gold',x,y,3.74,[(0,.19),(.13,.19)],8)
    door(0,-2.04)
    gable(0,-2.65,3.34,2.85,1.62,.8,'Roof',False)
    box('Wood',0,-3.17,3.03,2.46,.25,.21)
    for s in signs:
        corbel(s*1.132,-1.667,-3.17,3.084)
        lantern(s*.926,-3.26,2.946)
        turn('Tile',0,0,3.765+.105*s,[(0,2.071),(.063,2.071)],72)
    turn('Gold',0,0,4.063,[(0,2.214),(.14,2.27)],72)
    # 처마와 꼭대기 사이를 같은 곡선으로 연결해 둥근 지붕과 살대가 벌어지지 않게 한다.
    roof=[(.09+.36*t+1.32*t**1.65,2.62-2.33*t) for t in [i/16 for i in range(17)]]
    turn('Roof',0,0,4.19,roof,80)
    turn('Ivory',0,0,4.17,[(0,2.63),(.023,2.669),(.108,2.669),(.13,2.62)],80)
    for j in range(16):
        a=(j+.5)*pi/8
        loft('Tile' if j%2 else 'Gold',
             [[(r*sin(a)+u*cos(a),r*cos(a)-u*sin(a),4.19+h+v)
               for u,v in [(-.038,-.03),(.038,-.03),(.038,.024),(.027,.037),(-.027,.037),(-.038,.024)]] for h,r in roof])
    turn('Ivory',0,0,5.9,[(0,.36),(.24,.32)],36)
    turn('Slate',0,0,6.11,[(0,.33),(.25,.33),(.3,.43),(.392,.43),(.41,.412)],36)
    for i in range(3):barrel(-2.37,-.78+i*.67)

def longhouse():
    foundation(0,0,5.93,4.1,.36)
    block(0,0,5.8,4.04,.31,3.82,'Slate')
    paired(0,0,5.8,4.04,3.82,2.82,True)
    entry(.6)
    for i in signs:
        window(i*2.92,0,2,1.56,1.62,i)
        window(i*2.92,0,4.43,.82,.99,i)
        for j in signs:rod('Wood',(i*2.97,j*1.73,2.73),(i*2.97,j*1.13,3.55),.086,4)
        window(i*1.64,2.04,1.84,1.59,1.51,'back')
    window(-1.46,-2.04,1.91,1.59,1.54)
    window(2.23,-2.04,1.91,.59,1.49)
    box('Slate',-.06,-2.52,3.37,5.93,1.31,.19)
    box('Ivory',-.06,-2.52,3.49,5.99,1.35,.11)
    for x in (-2.72,2.59):
        corbel(x,-2.042,-3.09,3.301)
        lantern(x,-3.14,3.29)
    for j in range(9):box('Wood',-.06+(j-4)*.593,-2.646,3.262,.089,1.146,.118)
    box('Gold',-.06,-3.175,3.384,5.909,.046,.054)
    chimney(-2.24,.43,6.95)

def timber():
    foundation(-1.16,0,3.41,4.14,.38)
    block(-1.16,0,3.27,4.04,.33,4.21)
    paired(-1.16,0,3.27,4.04,4.21,2.54)
    window(-1.16,-2.04,4.27,1.11,1.29)
    window(-1.16,2.04,2,1.56,1.71,'back')
    window(-2.8,0,1.92,2.21,1.74,-1)
    entry(-1.22)
    chimney(-1.93,1.19,6.95)
    box('Slate',1.67,.19,.195,2.66,3.4,.39)
    box('Wood',1.72,1.81,1.71,2.42,.18,2.89)
    for j in range(8):
        box('Wood',.666+j*.304,1.913,1.782,.28,.073,2.69)
    for s in signs:
        rod('Slate',(.59,1.972,1.75+s*1.221),(2.88,1.972,1.75-s*1.221),.079,5)
        box('Wood',2.89,.169,1.229+s*.689,.173,3.12,.137)
    for y in (-1.29,1.62):
        box('Wood',2.84,y,1.45,.18,.19,2.87)
        rod('Wood',(.34,y,3.93),(3.14,y,2.64),.14,4)
        rod('Wood',(2.83,y,2.03),(2.04,y,3.16),.092,4)
    for i in range(6):
        y=-1.63+i*.64
        loft('Roof', [[(x,b,h+off) for b,off in ((y,0),(y+.64,0),(y+.64,-.16),(y,-.16))] for x,h in [(.25,4.17),(3.29,2.78)]])
        rod('Tile',(.25,y,4.17),(3.29,y,2.78),.046,6)
    box('Ivory',3.23,.29,2.79,.22,3.88,.16)
    for i in range(6):
        for j in range(7-i//2):
            x=.77+.303*j+.072*i
            z=.54+.276*i
            rod('Wood',(x,-1.44,z),(x,1.12,z),.148,20)
            rod('Gold',(x,-1.459,z),(x,-1.435,z),.109,20)
    lantern(2.76,-1.56,2.84)

def attic():
    foundation(0,0,4.29,4.14,.57)
    block(0,0,4.13,4.04,.48,3.49,'Slate')
    entry(0)
    block(0,0,3.95,3.83,3.48,5.69)
    block(0,0,3.61,3.52,5.65,7.56,'Tile')
    for h,w in [(3.41,4.81),(5.52,4.53)]:
        box('Roof',0,0,h,w,w-.08,.23)
        box('Ivory',0,0,h+.129,w+.06,w-.02,.078)
        for s in signs:
            for j in range(6):
                box('Wood',(j-2.5)*w*.159,s*(w/2-.265),h-.193,.101,.416,.16)
                box('Wood',s*(w/2-.231),(j-2.5)*w*.159,h-.193,.434,.104,.16)
            box('Gold',0,s*(w/2-.04),h-.063,w,.035,.044)
    for i in signs:
        window(i*2.074,0,1.97,1.26,1.68,i)
        window(i*1.99,0,4.58,1.74,1.38,i)
        window(i*1.82,0,6.58,1.37,1.32,i)
        for z,y in ((4.56,1.92),(6.59,1.765)):
            window(i*.799,-y,z,.9,1.26)
            window(i*.799,y,z,.9,1.26,'back')
        window(i*.93,2.044,1.94,1.06,1.51,'back')
        rod('Ivory',(i*2.04,-2.097,.51),(i*1.79,-1.89,7.48),.092,8)
    paired(0,0,3.61,3.52,7.56,3.37)
    window(0,-1.77,8.04,.86,1.13)
    star(0,-1.88,8.99,.26)

plans=dict(HouseD=shop,HouseE=balcony,HouseF=crossed,HouseG=roundhouse,HouseH=longhouse,HouseI=timber,HouseJ=attic)

def run():
    win=bpy.context.window
    old=win.scene
    scene=bpy.data.scenes.new('SnowQuarterReview')
    before=set(bpy.data.materials)
    try:
        win.scene=scene
        g['plans']=plans
        g['objects']={}
        g['mats']={k:bpy.data.materials.get('Village_'+k) or lib['material'](k) for k in lib['colors']}
        for name in plans:
            ob=lib['bake'](name,scene)
            g['objects'][name]=ob
            bpy.context.view_layer.update()
            lib['export'](name,ob)
        # 전경과 서로 다른 건물의 현관 두 곳을 확인한다.
        def capture(sc,obj,name,close=False,back=False):
            if not close and not back:
                lib['photo'](sc,obj,name)
                if name in ('HouseD','HouseJ','HouseG','HouseH'):lib['photo'](sc,obj,name+'Entry',True)
        g['photo']=capture
        # 공통 검수 루틴용 참조로만 기존 키를 빌린다.
        class Views(dict):
            def __missing__(self,key):
                return self['HouseF']
        g['objects']=Views(g['objects'])
        lib['reviews'](scene)
        return {k:len(o.data.polygons) for k,o in g['objects'].items()}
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
if __name__=='__main__':report=run()



