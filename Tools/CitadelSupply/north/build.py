# 북부 경비 구역과 제빵소. 기존 시설 마커와 현장 기단 좌표를 유지한다.
import bpy,ast,math,sys
from math import sin,cos,tau,pi
from pathlib import Path
from mathutils import Vector as V
src=Path(__file__).resolve().parent
root=src.parents[2]
s=bpy.context.scene
assert not s.objects
for path in (src.parent/'build.py',src.parent/'granary/build.py',src.parent/'renew/build.py'):
    code=ast.parse(path.read_text(encoding='utf-8'))
    exec(compile(ast.Module(body=[node for node in code.body if isinstance(node,ast.FunctionDef)],type_ignores=[]),str(path),'exec'))
supply=material('Supply',src.parent/'export/Supply.png')
lime=material('Guild_Plaster',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png')
name=sys.argv[sys.argv.index('--')+1]
cv,cf=[],[]
markers={'Entry':{'Jail':(0,-6.48,.02),'Barracks':(0,-1.58,.02),'Bakehouse':(-1.63,-1.94,.02)}[name]}
def ashlar(x,y,w,d,h):
    along=w>d
    span=max(w,d)
    count=round(span/1.089)
    plank(x,y,h/2,w,d,h,1)
    plank(x,y,h+.07,w+.136,d+.136,.14,1)
    if not level:col(x,y,(h+.14)/2,w+.065,d+.065,h+.14)
    if level<2:
        for j in range(6):
            for i in range(count+j%2):
                a=max(0,i-.5*(j%2))*span/count
                b=min(count,i+1-.5*(j%2))*span/count
                delta=(a+b-span)/2
                z=h*(j+.5)/6
                if along:plank(x+delta,y,z,b-a-.012,d+.064,h/6-.014,1)
                else:plank(x,y+delta,z,w+.064,b-a-.012,h/6-.014,1)
def jail():
    house(0,2.8,13.8,6.6,3.95,7.438,3.8125,1.687,True)
    markers.update(GuardPoint=(2.26,-3.6,0),YardPoint=(-2.1,-3.3,0))
    for side in (-1,1):
        ashlar(side*6.85,-3.37,.38,5.8,2.34)
        ashlar(side*4.14,-6.23,5.37,.38,2.35)
        post(side*1.48,-6.23,3.012)
        plank(side*1.48,-6.23,2.84,.22,2.115,.205)
        beam((side*1.48,-6.23,2.13),(side*.87,-6.23,2.742),.15,.151)
        # 창살 사이로 복도를 확인할 수 있게 벽체를 비운다.
        x=4.022*side
        for z0,z1 in ((.08,1.4),(2.633,3.95)):
            plank(x,-.5,(z0+z1)/2,5.756,.199,z1-z0,4)
        for sign in (-1,1):
            plank(x+sign*1.936,-.5,2.0165,1.88,.199,1.233,4)
            beam((x+sign*.995,-.5,1.307),(x+sign*.995,-.5,2.76),.143,.281)
        for z in (1.41,2.65):plank(x,-.5,z,2.282,.329,.139)
        for z in (.24,1.102,3.394):plank(x,-.5,z,5.75,.267,.152)
        for j in range(-5,6):beam((x+j*.168,-.5,1.43),(x+j*.168,-.5,2.619),.063,None,1,8)
        post(side*1.164,-.5,4.04)
        if not level:col(x,-.5,1.975,5.756,.23,3.95)
    plank(0,-.5,3.335,2.319,.192,1.23,4)
    plank(0,-.5,2.8,2.963,.372,.208)
    if not level:col(0,-.5,3.335,2.34,.314,1.23)
    plank(0,-6.23,2.845,3.811,.325,.23)
    plank(0,-6.23,3.058,3.928,.285,.191)
    for x in (-1.48,1.48):
        beam((x,-6.23,3.103),(x,-6.23,3.462),.16,.19)
    plank(0,-6.18,3.51,4.364,.153,.162)
    roof(0,-6.18,2.173,1.25,3.12,.541)
    for x in (-6.7,-2.2,2.2,6.7):
        plank(x,4.09,1.58,.21,3.6,3.16,4)
        plank(x,4.09,3.16,.255,3.6,.108)
        beam((x,2.26,.08),(x,2.26,3.23),.211,.224)
        if not level:col(x,4.09,1.58,.21,3.6,3.16)
    for idx,x in enumerate((-4.45,0,4.45),1):
        markers[f'Prisoner_{idx:02}']=(x,3.95,.08)
        if not level:col(x,2.26,1.56,4.308,.139,3.12)
        for j in range(-7,8):
            beam((x+j*.28,2.26,.08),(x+j*.28,2.26,3.08),.066,None,1,10 if level==0 else 5)
        for z in (.199,1.017,2.694,3.022):plank(x,2.26,z,4.322,.136,.098,1)
        for sign in (-1,1):
            beam((x+sign*.56,2.173,.123),(x+sign*.56,2.173,2.723),.094,.116,1)
        if level<2:
            for z in (.52,2.292):turn(x-.573,2.128,[(z,.067),(z+.198,.067)],2,10)
            plank(x+.48,2.141,1.14,.267,.118,.28,2)
            beam((x+.493,2.08,1.163),(x+.493,2.061,1.163),.043,None,1,10)
            table(x-.65,5.24,2.25,.622,.63,False)
            if not level:turn(x+1.124,5.35,[(.08,.123),(.187,.172),(.208,.164),(.206,.15),(.109,.111)],3,24)
def bedding(x,i):
    # 둥근 사각 단면을 겹쳐 가장자리는 눌리고 가운데는 부푼 솜을 만든다.
    def pad(cx,cy,length,width,base,depth,kind,angle=0):
        pillow=kind=='pillow'
        quilt=kind=='quilt'
        n,m=((12 if pillow else 16),10) if not level else (8,6)
        phase=1.27*i+base*6
        def make(u,w,t):
            edge=max(abs(u),abs(w))
            radius=.28 if pillow else .145
            dx=max(0,abs(u)-1+radius*width/length)*length/width
            dy=max(0,abs(w)-1+radius)
            # 네 모서리를 둥글게 줄인다.
            k=1-.31*dx*dy/(radius*radius)
            a=(u-math.copysign(dx*(1-k)*width/length,u))*length*.5
            b=(w-math.copysign(dy*(1-k),w))*width*.5
            wave=sin(u*11+phase)+.48*sin(u*19+phase*2+w)
            b+=.006*wave*(.4+.6*abs(w))
            a+=.005*sin(w*9+phase+u)
            crown=(1-u**4)*(1-w**4)
            z=base+depth*(.5+t*(.082+.418*crown**.55))
            z+=.005*wave*(.35+abs(w))+.003*sin(12*w+phase)
            if quilt:
                # 이불 가장자리가 마루 쪽으로 흘러내린다.
                z-=(.112+.021*sin(phase+u*4))*max(0,-w)**7
                z+=.012*cos(7*u+phase+1.5*w)+.01*sin(7*w+u*4)
            if pillow:
                z-=.033*max(t,0)*math.exp(-5*(u*u+w*w))
                z+=.011*cos(11*w+phase)*abs(u)**3
            return V((x+cx+a*cos(angle)-b*sin(angle),3.23+cy+a*sin(angle)+b*cos(angle),z))
        def face(ids,coords):
            f.append(ids)
            uv.append([(.518+.464*a,.018+.464*b) for a,b in coords])
            shading.append(True)
        # 윗면과 아랫면의 직조 방향을 유지한다.
        rims=[]
        for t in (-1,1):
            start=len(v)
            for j in range(m+1):
                for h in range(n+1):
                    v.append(make(2*h/n-1,2*j/m-1,t))
            for j in range(m):
                for h in range(n):
                    p=start+j*(n+1)+h
                    ids=[p,p+1,p+n+2,p+n+1]
                    tex=[((h+a)/n*min(1,length/1.15),(j+b)/m*width/1.15) for a,b in [(0,0),(1,0),(1,1),(0,1)]]
                    face(ids[::t],tex[::t])
            rims.append([start+j*(n+1)+h for h,j in
                ([(a,0) for a in range(n)]+[(n,b) for b in range(m)]+
                 [(n-a,m) for a in range(n)]+[(0,m-b) for b in range(m)])])
        bottom,top=rims
        for a in range(len(bottom)):
            b=(a+1)%len(bottom)
            face([bottom[a],bottom[b],top[b],top[a]],[(0,0),(.095,0),(.095,.025),(0,.025)])
    pad(.022,0,1.97,.721,.575,.157,'mat')
    pad(-.72,.009*sin(i),.438,.587,.697,.205,'pillow',.071*sin(i*3.9))
    pad(.499,.002,.962,.912,.703,.136,'quilt',.032*cos(i))
    pad(.54,-.014,.824,.878,.791,.121,'quilt',.052*sin(i+1))

def bunks():
    house(0,1.45,13.4,5.7,3.48,7.219,3.367,1.471,True)
    for side in (-1,1):
        x=3.338*side
        post(x,-1.4,3.579)
        for j in (-1,1):beam((x,-1.4,2.532),(x+j*.739,-1.4,3.269),.131,.145)
    for x in (-4.8,-2.6):
        for dx in (-.7,.7):
            beam((x+dx,-3.4,0),(x+dx,-3.4,2.035),.131,.15)
            turn(x+dx,-3.4,[(0,.17),(.15,.16),(.204,.119)],1,8)
        for z in (.198,1.85):plank(x,-3.4,z,1.808,.151,.18)
        for j in (-1,0,1):
            xx=x+j*.458
            turn(xx,-3.537,[(.107,.032),(2.013,.038)],0,10)
            turn(xx,-3.537,[(1.958,.046),(2.064,.046)],2,8)
            turn(xx,-3.537,[(2.057,.038),(2.182,.103),(2.497,.005)],1,6)
            if not level:
                for z in (.24,1.839):turn(xx,-3.537,[(z,.059),(z+.044,.059)],2,10)
        if not level:col(x,-3.428,1.086,1.688,.327,2.173)
    if level<2:
        for i,x in enumerate((-5,-2.5,0,2.5,5)):
            table(x,3.23,2.11,.733,.59,False)
            bedding(x,i)
            plank(x-1.012,3.23,.768,.076,.766,.398)
            if not level:col(x,3.23,.676,2.078,.711,.179)
        chest(-5.826,.349,.08)
        table(5.476,.353,1.545,.74,.996,True)
def bake():
    house(-1.63,1.20,8,5.9,3.3,4.519,3.472,1.141,True)
    for x in (-4.818,-2.639):
        post(x,-3.35,2.387)
    for z in (.881,1.613,2.246):plank(-3.73,-3.35,z,2.447,.113,.125)
    if not level:col(-3.73,-3.35,1.129,2.415,.174,2.258)
    # 장작 화덕의 입구는 아치형 내화석으로 감싼다.
    x,y=4.10,1.44
    for j in range(4):plank(x,y,.127+.252*j,2.5,1.68,.251,1)
    for side in (-1,1):
        plank(x+side*1.004,y,1.399,.392,1.64,.774,4)
    plank(x,y+.649,1.434,1.825,.282,.861,1)
    for j in range(13):
        a,b=pi*j/13,pi*(j+1)/13-.005
        sweep([[V((x+r*cos(t),yy,1.749+r*sin(t))) for t,r in [(a,.813),(b,.813),(b,1.199),(a,1.199)]] for yy in (y-.831,y+.817)],1)
    plank(x,y+.25,2.74,1.665,1.169,.326,1)
    for j in range(11):
        plank(x,y+.25,3.012+.273*j,.903,.969,.274,4)
        if j%3==0:plank(x,y+.25,3.08+.273*j,.973,1.04,.077,1)
    for z in (5.931,6.238):plank(x,y+.25,z,1.16,1.208,.131,1)
    for side in (-1,1):
        for d in (-1,1):beam((x+side*.418,y+.25+d*.428,5.939),(x+side*.418,y+.25+d*.428,6.231),.165,.165,1)
    if not level:
        col(x,y,1.42,2.5,1.68,2.84)
        col(x,y+.25,4.523,1.007,1.041,3.407)
        for j in range(5):beam((x-.486+j*.239,y-.473,1.131),(x-.564+j*.275,y+.427,1.149),.192,None,0,12)
    if level<2:
        for x in (-4.,-1.3):
            for dx in (-.944,.944):
                for dy in (-.312,.312):
                    beam((x+dx,3.11+dy,.08),(x+dx,3.11+dy,1.808),.099,.103)
            for z in (.638,1.414):
                plank(x,3.11,z,2.11,.821,.095)
                for j in range(3):
                    xx=x-.668+.667*j
                    turn(xx,3.11,[(z+.048,.201),(z+.119,.273),(z+.213,.261),(z+.273,.177),(z+.288,.047)],3,18 if not level else 9,.015)
                    if not level:
                        for off in (-.091,0,.091):beam((xx+off-.061,3.022,z+.271),(xx+off+.061,3.198,z+.271),.032,None,0,7)
            if not level:col(x,3.11,.845,2.069,.802,1.531)
        table(-4.519,-.606,1.75,.859,.973,False)
        if not level:
            turn(-4.939,-.69,[(.974,.119),(1.042,.195),(1.167,.23),(1.182,.212),(1.057,.146)],0,24)
            beam((-4.507,-.796,1.033),(-3.819,-.796,1.033),.104,None,0,16)
            beam((-4.603,-.796,1.033),(-3.732,-.796,1.033),.044,None,2,12)
        for i in range(4):
            x=2.7+i*.68
            turn(x,-2.4,[(0,.193),(.125,.28),(.389,.295),(.622,.21),(.721,.064),(.778,.054),(.828,.115)],3,18 if not level else 9,.043)
            turn(x,-2.4,[(.716,.079),(.766,.071)],0,10)
        if not level:col(3.72,-2.4,.39,2.651,.568,.78)
for level in range(3):
    v,f,uv,shading,plaster=[],[],[],[],set()
    {'Jail':jail,'Barracks':bunks,'Bakehouse':bake}[name]()
    for is_lime,prefix in [(False,'VIS'),(True,'Lime')]:
        save(f'{prefix}_{name}_LOD{level}',v,f,only_lime=is_lime)
save('COL_'+name,cv,cf,False)
for label,pos in markers.items():
    marker=bpy.data.objects.new(label,None)
    s.collection.objects.link(marker)
    marker.location=pos
    marker.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
