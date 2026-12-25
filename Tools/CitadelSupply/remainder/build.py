# 남은 독립 시설 원본의 로컬 배율과 기단을 유지한다.
import bpy,ast,math,sys
from math import sin,cos,tau,pi
from pathlib import Path
from mathutils import Vector as V
src=Path(__file__).resolve().parent
root=src.parents[2]
s=bpy.context.scene
assert not s.objects
for path in (src.parent/'build.py',src.parent/'granary/build.py',src.parent/'renew/build.py',src.parent/'north/garden.py'):
    code=ast.parse(path.read_text(encoding='utf-8'))
    exec(compile(ast.Module(body=[node for node in code.body if isinstance(node,ast.FunctionDef)],type_ignores=[]),str(path),'exec'))
supply=material('Supply',src.parent/'export/Supply.png')
bed=ast.parse((src/'furniture.py').read_text(encoding='utf-8'))
exec(compile(ast.Module(body=[node for node in bed.body if isinstance(node,ast.FunctionDef) and node.name=='pad'],type_ignores=[]),'furniture.py','exec'))
lime=material('Guild_Plaster',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png')
name=sys.argv[sys.argv.index('--')+1]
cv,cf=[],[]
def ringstone(z0,z1,r,hole,count,phase):
    for j in range(count):
        a=tau*(j+phase)/count
        step=tau/count-.006
        sweep([[V((k*cos(a+u),k*sin(a+u),z)) for u,k in [(0,hole),(0,r),(.5*step,r),(step,r),(step,hole),(.5*step,hole)]] for z in (z0,z1)],1)
def well():
    # 우물 틈을 피하려고 물을 긷는 동작에 필요한 높이만 안쪽을 비운다.
    turn(0,0,[(-1.2,1.26),(-.04,1.26),(.071,1.32)],1,24)
    for i in range(4):ringstone(.071+i*.263,.332+i*.263,1.208,.923,14 if not level else 9,(i%2)*.5)
    ringstone(1.123,1.313,1.293,.905,14,.25)
    turn(0,0,[(.072,.931),(.397,.931)],1,32)
    if not level:col(0,0,.056,2.16,2.16,2.512)
    for side in (-1,1):
        x=side*1.344
        post(x,0,3.432)
        turn(x,0,[(-1.2,.2),(.27,.208)],1,8)
        beam((x,0,2.821),(x-side*.537,0,3.342),.124,.152)
        beam((x,-1.26,3.44),(x,1.26,3.44),.15,.181)
        beam((x,0,3.471),(x,0,4.17),.159,.164)
        for j in (-1,1):beam((x,0,2.671),(x,j*.796,3.39),.134,.119)
    for y in (-1.043,1.043):plank(0,y,3.544,3.198,.159,.172)
    plank(0,0,4.198,3.427,.183,.161)
    roof(0,0,1.798,1.46,3.67,.7)
    beam((-1.61,0,2.618),(1.616,0,2.618),.22,None,0,16)
    beam((1.569,0,2.618),(1.569,-.179,2.132),.107,None,1,8)
    beam((1.531,-.179,2.132),(1.891,-.179,2.132),.095,None,0,12)
    for x in (-.377,.377):beam((x-.034,0,2.618),(x+.034,0,2.618),.46,None,1,16)
    if level<2:
        for i in range(14 if not level else 1):
            a=-.341+i*.048
            beam((a,0,2.618),(a+(.047 if not level else .682),0,2.618),.323,None,3,14)
        beam((-.263,-.153,2.618),(-.263,-.153,2.013),.036,None,3,8)
        x,y=-.263,-.153
        turn(x,y,[(1.218,.227),(1.711,.304),(1.72,.278),(1.249,.203)],0,24)
        for z,r in [(1.259,.247),(1.62,.296),(1.695,.304)]:turn(x,y,[(z,r),(z+.029,r+.005)],1,24)
        for i in range(12):
            def p(j):return (x+.307*cos(j*pi/12),y,1.677+.347*sin(j*pi/12))
            beam(p(i),p(i+1),.026,None,1,7)
    # 마모된 회반죽이 남은 주춧돌.
    for x in (-1.344,1.344):plank(x,0,.278,.414,.429,.144,4)
def home():
    # 3단 돌계단과 앞뒤 열린 문, 서쪽 누마루의 원래 이동축을 맞춘다.
    floor(0,0,9.7,6.5)
    for j in range(len(v)):v[j].z+=.8
    if not level:
        for j,(x,y,z) in enumerate(cv):cv[j]=(x,y,z+.8)
    plank(0,0,.099,9.858,6.62,.44,1)
    if not level:col(0,0,.119,9.7,6.5,.26)
    for sign in (-1,1):
        for j,z in enumerate((.88,.58,.29)):
            plank(-.971,sign*(3.47+j*.5),z-.12,2.876,.501,.24,1)
            plank(-.971,sign*(3.47+j*.5),(z-.543)/2,2.834,.487,z+.059,1)
            if not level:col(-.971,sign*(3.47+j*.5),(z-.3)/2,2.876,.5,z+.3)
        for a,b in ((-4.72,-2.452),(.51,4.72)):
            x=(a+b)/2
            y=sign*3.119
            for z0,z1 in ((.88,2.228),(4.046,5.815)):plank(x,y,(z0+z1)/2,b-a,.23,z1-z0,4)
            for end in (-1,1):
                span=(b-a)/2-.837
                plank(x+end*(.837+span/2),y,3.137,span,.23,1.818,4)
                beam((x+end*.845,y,2.168),(x+end*.845,y,4.141),.117,.361)
            for z in (2.228,4.046):plank(x,y,z,1.976,.497,.128)
            for k in range(-4,5):beam((x+k*.177,y,2.257),(x+k*.177,y,4.011),.063,.092)
            for z in (2.691,3.592):plank(x,y,z,1.671,.134,.064)
            for z in (1.12,1.88,5.118):plank(x,y,z,b-a,.325,.172)
            if not level:col(x,y,3.347,b-a,.279,4.934)
        for x in (-4.71,-2.46,.519,4.71):post(x,sign*3.119,5.885)
        plank(-.97,sign*3.119,5.417,2.983,.233,.794,4)
        plank(-.97,sign*3.119,5.011,3.444,.45,.192)
        plank(0,sign*3.119,5.696,9.899,.362,.268)
        if not level:col(-.97,sign*3.119,5.371,2.985,.34,.875)
        for x in (-4.718,4.718):
            if x<0:
                plank(x,sign*2.234,3.314,.231,1.874,4.972,4)
                if not level:col(x,sign*2.234,3.314,.231,1.874,4.972)
            else:
                plank(x,sign*1.589,3.314,.231,3.178,4.972,4)
                if not level:col(x,sign*1.589,3.314,.231,3.178,4.972)
        for k in range(-12,13):
            y=k*.251
            top=5.967+3.587*(1-abs(y)/4.61)**1.65
            beam((4.718*sign,y,5.564),(4.718*sign,y,top),.261,.251)
        plank(sign*4.718,0,5.68,.34,6.787,.318)
    plank(0,0,9.447,10.268,.26,.34)
    for x in (-4.718,0,4.718):
        plank(x,0,5.775,.251,6.696,.254)
        beam((x,0,5.772),(x,0,9.442),.22,.252)
        for sign in (-1,1):beam((x,sign*2.719,5.78),(x,0,8.62),.142,.178)
    roof(0,0,6.238,4.61,6.079,3.588)
    # 누마루
    plank(-7.4,0,1.089,4,4,.222)
    plank(-5.13,0,1.029,.599,2.04,.342)
    if not level:
        col(-7.4,0,1.089,4,4,.222)
        col(-5.13,0,1.029,.599,2.04,.342)
    for sign in (-1,1):
        post(-9.203,sign*1.805,5.217)
        plank(-7.426,sign*1.805,5.1,4.573,.223,.25)
        plank(-7.426,sign*1.805,2.444,3.784,.143,.142)
        for j in range(12):beam((-9.041+j*.315,sign*1.805,1.14),(-9.041+j*.315,sign*1.805,2.428),.092,.093)
        if not level:col(-7.426,sign*1.805,1.848,3.75,.128,1.296)
    plank(-9.2,0,2.444,.15,3.6,.142)
    for j in range(11):beam((-9.2,-1.557+j*.313,1.14),(-9.2,-1.557+j*.313,2.428),.092,.093)
    if not level:col(-9.2,0,1.848,.119,3.6,1.296)
    roof(-7.6,0,2.714,2.484,5.388,.981)
    if level<2:
        # 바닥과 침상 사이의 받침, 장부로 물린 장변과 널판, 솜을 채운 요와 접은 이불.
        for a in (-1,1):
            x=3.886+a*.604
            plank(x,.123,1.29,.15,2.808,.287)
            for b in (-1,1):
                y=.123+b*1.295
                turn(x,y,[(.875,.096),(.925,.096),(.96,.076),(1.116,.069),(1.153,.096),(1.386,.096)],0,12)
                plank(x,y,1.309,.168,.184,.181,0)
                if not level:beam((x+a*.078,y,1.318),(x+a*.096,y,1.318),.048,.048,2,10)
            plank(3.886,.123+a*1.295,1.296,1.161,.118,.238)
        for j in range(10):plank(3.886,-1.168+j*.287,1.483,1.432,.285,.102)
        pad(3.886,.123,1.646,1.428,2.868,.224,3)
        pad(3.886,-.156,1.853,1.394,2.108,.19,1)
        pad(3.886,.537,2.001,1.337,.432,.106,3)
        pad(3.886,1.128,1.986,1.167,.404,.456,3)
        for z in (1.159,1.872,2.613,3.394):plank(2.11,-2.563,z,2.557,.777,.099)
        for x in (.921,3.26):beam((x,-2.563,.87),(x,-2.563,3.669),.167,.748)
        for i in range(8):
            x=1.264+i%4*.53
            z=1.209 if i<4 else 1.921
            turn(x,-2.485,[(z,.127),(z+.129,.185),(z+.26,.164),(z+.349,.095),(z+.38,.107),(z+.39,.081),(z+.294,.079)],1,16)
        for x,y,w,d,z in [(2.57,2.339,2.122,.947,1.768),(-7.73,1.308,1.632,.709,1.92)]:
            plank(x,y,z,w,d,.142)
            for dx in (-1,1):plank(x+dx*w*.376,y,z-.383,.13,d*.871,.753)
            turn(x,y,[(z+.071,.178),(z+.187,.276),(z+.209,.239),(z+.092,.154)],3,18)
            if not level:col(x,y,z-.344,w,d,.816)
        if not level:
            col(3.886,.123,1.546,1.434,2.869,1.332)
            col(2.11,-2.563,2.221,2.558,.777,2.682)
def tower():
    # 기존 성곽 벽체에 결속하는 폐쇄식 모서리 망루. 전달된 벽체 쪽에는 문을 내지 않는다.
    global military
    military=True
    # 상부 목구조는 유지하고 아래의 독립 석축 위에 올린다.
    plank(0,0,9.76,6.407,6.407,.331,1)
    plank(0,0,10.021,6.86,6.86,.203)
    if not level:col(0,0,9.939,6.817,6.817,.369)
    for side in (-1,1):
        for j in (-1,1):
            x,y=j*2.645,side*2.645
            turn(x,y,[(10.101,.258),(10.287,.258),(10.473,.221),(14.646,.183)],0,12)
            for z in (10.309,13.802,14.35):turn(x,y,[(z,.239),(z+.089,.239)],2,12)
            beam((x,y,13.38),(x-j*.947,y,14.26),.22,.219)
            beam((x,y,13.38),(x,y-side*.947,14.26),.22,.219)
            beam((x,y,14.311),(0,0,16.521),.263,.226)
            if not level:col(x,y,12.317,.448,.448,4.41)
        for z in (14.249,14.516):
            plank(0,side*2.645,z,6.634,.352,.247)
            plank(side*2.645,0,z,.352,6.634,.247)
        for z in (10.394,11.981):
            plank(0,side*3.103,z,6.497,.231,.215)
            plank(side*3.103,0,z,.231,6.497,.215)
        for j in range(-6,7):
            h=3.104*j/6
            beam((h,side*3.103,10.074),(h,side*3.103,12.117),.117,.123)
            if abs(j)<6:beam((side*3.103,h,10.074),(side*3.103,h,12.117),.123,.117)
        for j in (-1,0,1):
            plank(1.953*j,side*3.103,10.976,1.722,.12,1.107,4)
            plank(side*3.103,1.953*j,10.976,.12,1.722,1.107,4)
        if not level:
            col(0,side*3.103,11.068,6.412,.17,1.977)
            col(side*3.103,0,11.068,.17,6.412,1.977)
    begin=len(v)
    collision=len(cv)
    cap()
    for p in v[begin:]:
        p.x*=1.272
        p.y*=1.272
        p.z=14.891+(p.z-3.132)*1.445
    for i in range(collision,len(cv)):
        x,y,z=cv[i]
        cv[i]=(x*1.272,y*1.272,14.891+(z-3.132)*1.445)
    for p in v:p.z+=2.06
    if not level:
        for i,(x,y,z) in enumerate(cv):cv[i]=(x,y,z+2.06)

def bastion():
    # 실제 배율 0.5. 양쪽 성벽의 가장 높은 여장과 뒤쪽 돌출 폭을 감싼다.
    # 같은 석재 아틀라스에서 넓은 면은 가로 두 번, 얇은 띠는 일부만 사용한다.
    profile=[(-2.30,2.53,2.90,.23),(5.14,2.03,2.38,.20),
             (5.20,2.11,2.46,.21),(5.32,2.11,2.46,.21),(5.35,2.02,2.37,.19),
             (5.38,2.02,2.37,.19),(5.38,1.68,1.69,.13),(5.62,1.67,1.68,.13),
             (5.69,1.76,1.77,.16),(5.79,1.76,1.77,.16),(5.84,1.62,1.63,.12)]
    if level==1:profile=[profile[i] for i in (0,1,2,3,5,6,7,9,10)]
    if level==2:profile=[profile[i] for i in (0,1,5,6,10)]
    def ring(spec):
        z,x,y,c=spec
        return [V((a,b,z))*2 for a,b in ((-x+c,-y),(x-c,-y),(x,-y+c),(x,y-c),(x-c,y),(-x+c,y),(-x,y-c),(-x,-y+c))]
    rings=[ring(p) for p in profile]
    for j,(low,high) in enumerate(zip(rings,rings[1:])):
        for k in range(8):
            a,b,c,d=low[k-1],low[k],high[k],high[k-1]
            nx=2 if (b-a).length>6 else 1
            ny=6 if not j else 1
            for ix in range(nx):
                for iy in range(ny):
                    quad=[a.lerp(b,(ix+x)/nx).lerp(d.lerp(c,(ix+x)/nx),(iy+y)/ny) for x,y in ((0,0),(1,0),(1,1),(0,1))]
                    span=min(.242,(quad[1]-quad[0]).length*.053)
                    tall=min(.492,(quad[3]-quad[0]).length*.198)
                    base=.004+(.242-span)*((ix+j)%2)
                    f.append(tuple(range(len(v),len(v)+4)))
                    v.extend(quad)
                    uv.append([(base,.504),(base+span,.504),(base+span,.504+tall),(base,.504+tall)])
                    shading.append(False)
    if not level:
        for loop in (rings[0],rings[1],rings[5],rings[6],rings[-1]):
            n=len(cv)
            if loop is not rings[0]:
                for k in range(8):
                    h=(k+1)%8
                    cf.append((n-8+k,n-8+h,n+h,n+k))
            cv.extend(loop)
        cf.append(tuple(range(len(cv)-8,len(cv))))

entry={'CourtyardWell':(0,-1.77,.02),'OuterHome':(-.97,-4.92,.02),'CornerTower':(0,-5.42,.02)}[name]
if name=='CornerTower':stone=material('StonegateEast',root/'Assets/04.Images/Environment/WorldCities/Stonegate/StonegateAtlas.png')
for level in range(3):
    v,f,uv,shading,plaster=[],[],[],[],set()
    {'CourtyardWell':well,'OuterHome':home,'CornerTower':tower}[name]()
    for is_lime,prefix in [(False,'VIS'),(True,'Lime')]:
        save(f'{prefix}_{name}_LOD{level}',v,f,only_lime=is_lime)
    if name=='CornerTower':
        v,f,uv,shading,plaster=[],[],[],[],set()
        bastion()
        part=f'Stone_CornerTower_LOD{level}'
        save(part,v,f,only_lime=False)
        bpy.data.meshes[part].materials[0]=stone
save('COL_'+name,cv,cf,False)
marker=bpy.data.objects.new('Entry',None)
s.collection.objects.link(marker)
marker.location=entry
marker.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
