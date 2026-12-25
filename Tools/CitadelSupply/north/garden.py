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
markers={'Entry':(0,-2.86,.02)}
military=name=='WatchGarden'
def cap():
    # 네 면의 지붕을 모서리 내림마루로 결속하고 네 귀를 들어 올린다.
    n=(7,5,3)[level]
    def pt(side,t,u,h=0):
        radius=3.055*t
        z=3.132+(1-t)**1.58*(1.771 if military else 1.334)+.381*t**3*u**6
        a=side*pi/2
        return V((radius*(u*cos(a)+sin(a)),radius*(u*sin(a)-cos(a)),z+h))
    for side in range(4):
        sample=[.035+.965*j/n for j in range(n+1)]
        sample[-1]=1.0
        # 너비가 좁아지는 위쪽과 넓은 추녀를 같은 줄의 부재로 잇는다.
        bands=(16,12,6)[level]
        for i in range(bands):
            u0=-1+2*i/bands
            u1=-1+2*(i+1)/bands
            sweep([[pt(side,t,u,h) for u,h in [(u0,-.142),(u1,-.142),(u1,0),(u0,0)]] for t in sample],1)
            beam(pt(side,1,u0,-.155),pt(side,1,u1,-.155),.153,.129)
            if level<2 and i%2==0:
                for a,b in zip(sample,sample[1:]):
                    beam(pt(side,a,u0,-.159),pt(side,b,u0,-.159),.112,.131)
        for j in range(1,(22 if level==0 else 14)) if level<2 else ():
            u=-1+2*j/(22 if level==0 else 14)
            vec=pt(side,1,u)-pt(side,.999,u)
            across=V((0,0,1)).cross(vec).normalized()
            k=8 if not level else 6
            sweep([[pt(side,t,u)+(.022+.064*t)*(across*cos(a*tau/k)+V((0,0,1))*sin(a*tau/k)) for a in range(k)] for t in sample],1,True)
            if not level:
                p=pt(side,1,u)
                d=V((sin(side*pi/2),-cos(side*pi/2),0))
                beam(p,p+d*.034,.187,None,1,12)
                beam(p+d*.034,p+d*.038,.057,None,2,8)
        for a,b in zip(sample,sample[1:]):
            beam(pt(side,a,1,.064),pt(side,b,1,.064),.215,None,1,10)
        beam(pt(side,1,1,.067),pt(side,1,1,.224),.163,None,2,8)
    peak=4.738 if military else 4.313
    turn(0,0,[(peak-.146,.239),(peak+.037,.217),(peak+.101,.307),(peak+.228,.16)],1,16)
    turn(0,0,[(peak+.222,.173),(peak+.36,.091),(peak+.464,.143),(peak+.612,.027)],2,16)
    if not level:col(0,0,3.075,6.123,6.123,.261)
def structure():
    floor(0,0,5.48,5.48)
    plank(0,0,-1.047,5.74,5.74,1.006,1)
    if not level:col(0,0,-1.055,5.74,5.74,.99)
    for side in (-1,1):
        if level<2:
            for j in range(7):
                for row in range(2):
                    center=(j-3)*.812
                    plank(center,2.864*side,-.807-.503*row,.807,.101,.492,1)
                    plank(2.864*side,center,-.807-.503*row,.101,.807,.492,1)
        for y in (-2.31,2.31):
            x=side*2.31
            post(x,y,3.121)
            beam((x,y,2.078),(x-.684*side,y,2.818),.134,.159)
            beam((x,y,2.078),(x,y*.69,2.814),.134,.159)
            if level<2:
                for i in range(2):
                    plank(x,y,2.81+.113*i,.458+i*.164,.454+i*.134,.101)
                    plank(x,y,2.742+.113*i,.45+i*.159,.45+i*.133,.024,2)
        plank(2.31*side,0,2.87,.219,5.226,.231)
        plank(0,2.31*side,2.87,5.226,.219,.231)
        for j in (-1,1):
            beam((j*2.31,side*2.31,2.886),(0,0,4.242 if military else 3.878),.21,.188)
        for h in (.269,.909):
            plank(2.314*side,0,h,.109,4.621,.105)
        for j in range(-8,9,2 if level else 1):
            beam((side*2.314,j*.251,.272),(side*2.314,j*.251,.917),.056,.074)
        if not level:col(side*2.314,0,.524,.137,4.618,.888)
    #  후면 풍막은 회벽 하부와 비워 둔 격자창으로 나눈다.
    plank(0,2.309,.597,4.651,.124,1.045,4)
    for z in (.188,1.118,2.572):plank(0,2.309,z,4.677,.192,.137)
    for j in range(-2,3):
        beam((j*.77,2.308,.092),(j*.77,2.308,2.812),.097,.182)
    if level<2:
        for i in range(-17,18):beam((i*.1283,2.32,1.163),(i*.1283,2.32,2.532),.035,.064)
        for h in (1.438,2.246):plank(0,2.293,h,4.621,.046,.044)
    if not level:col(0,2.31,1.43,4.621,.184,2.742)
    cap()
def books():
    table(-1.354,-.331,1.245,.809,.791,False)
    for y in (-1.249,.552):table(-1.363,y,.825,.427,.484,False)
    table(1.463,.158,1.21,.743,.825,True)
    table(1.472,1.106,1.041,.427,.48,False)
    if level==0:
        # 찻주전자와 굽이 있는 두 잔, 다관의 대나무 손잡이.
        x,y=-1.496,-.312
        turn(x,y,[(.792,.098),(.831,.107),(.902,.151),(.989,.126),(1.042,.071),(1.072,.084),(1.09,.036)],1,24)
        turn(x,y,[(1.087,.015),(1.112,.025),(1.124,.019)],2,12)
        beam((x+.1,y,.902),(x+.199,y,.94),.061,None,1,14)
        beam((x+.199,y,.94),(x+.249,y,1.031),.049,None,1,14)
        for k in range(14):
            def handle(j):return (x,y+.125*cos(pi*j/14),.987+.23*sin(pi*j/14))
            beam(handle(k),handle(k+1),.018,None,0,7)
        for j in (-1,1):
            turn(-1.173,y+j*.241,[(.793,.047),(.809,.041),(.851,.073),(.885,.076),(.887,.068),(.822,.037)],1,22)
    for x in (-1.43,1.43):
        for z in (.256,.702,1.149):plank(x,1.913,z,1.269,.447,.07)
        for dx in (-.577,.577):beam((x+dx,1.913,.08),(x+dx,1.913,1.149),.104,.401)
        if not level:
            col(x,1.913,.631,1.269,.447,1.102)
            for j in (-1,1):
                for i in range(4 if j<0 else 3):
                    z=.324+i*.066
                    plank(x+j*.235,1.903,z,.413,.311,.064,3)
                    plank(x+j*.235,1.903,z+.032,.419,.322,.008,1)
def campaign():
    # 야전도 위에 능선과 강의 굴곡을 따라 채색 목패를 둔다.
    table(-1.436,-.267,1.467,1.105,1.055,False)
    plank(-1.436,-.267,1.065,1.12,.861,.019,3)
    for x in (-2.023,-.849):beam((x,-.756,1.092),(x,.222,1.092),.064,None,0,10)
    if not level:
        for k in range(13):
            def river(i):return (-1.946+i*.078,-.267+.138*sin(i*.632),1.079)
            beam(river(k),river(k+1),.014,None,1,5)
        for j in range(7):
            x=-1.86+j*.129
            y=-.15+.124*cos(j*2)
            if j%2:y-=.339
            turn(x,y,[(1.074,.041),(1.101,.044),(1.115,.017),(1.174,.029),(1.201,.012)],1 if j%2 else 2,10)
    table(1.433,-.491,1.218,.684,.499,False)
    chest(1.418,1.061,.08)
    for side in (-1,1):
        x=side*1.475
        y=1.964
        beam((x-.521,y,2.594),(x+.521,y,2.594),.064,None,2,8)
        # 여러 단면을 이어 군기의 아래 가장자리에 완만한 처짐을 만든다.
        def banner(u,z):return (x+u,y+.055*cos(u*9+z*.34),z)
        sweep([[V(banner(u,z))+V((0,d,0)) for d,z in [(-.013,1.336+.392*abs(u)),(.013,1.336+.392*abs(u)),(.013,2.599),(-.013,2.599)]] for u in [i*.08 for i in range(-5,6)]],1)
        for d in (-1,1):
            beam((x+d*.233,y-.079,2.057),(x,y-.079,2.362),.052,None,2,7)
            beam((x+d*.233,y-.079,2.057),(x,y-.079,1.752),.052,None,2,7)
        if not level:
            beam((x,y-.072,1.913),(x,y-.101,1.913),.126,None,2,12)
for level in range(3):
    v,f,uv,shading,plaster=[],[],[],[],set()
    structure()
    if level<2:(campaign if military else books)()
    for is_lime,prefix in [(False,'VIS'),(True,'Lime')]:
        save(f'{prefix}_{name}_LOD{level}',v,f,only_lime=is_lime)
save('COL_'+name,cv,cf,False)
for label,pos in markers.items():
    marker=bpy.data.objects.new(label,None)
    s.collection.objects.link(marker)
    marker.location=pos
    marker.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
