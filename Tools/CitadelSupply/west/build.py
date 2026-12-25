# 서쪽 안마당과 마구간. 별도 빈 Blender 배경 프로세스에서 건물 이름을 인자로 실행한다.
import bpy,ast,math,sys
from math import tau,sin,cos
from mathutils import Vector as V
from pathlib import Path
src=Path(__file__).resolve().parent
root=src.parents[2]
s=bpy.context.scene
assert not s.objects
for path in (src.parent/'build.py',src.parent/'granary/build.py',src.parent/'renew/build.py'):
    code=ast.parse(path.read_text(encoding='utf-8'))
    exec(compile(ast.Module(body=[node for node in code.body if isinstance(node,ast.FunctionDef)],type_ignores=[]),str(path),'exec'))
supply=material('Supply',src.parent/'export/Supply.png')
lime=material('Guild_Plaster',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png')
name=sys.argv[-1]
cv,cf=[],[]

def bowl(x,y,z,r):
    turn(x,y,[(z+r*t,r*d) for t,d in [(0,.4),(.13,.42),(.28,.72),(.61,.98),(.7,1),(.73,.94),(.56,.84),(.3,.52),(.24,.18)]],3,24 if not level else 12)

def jar(x,y,z,r):
    n=(32,16,10)[level]
    turn(x,y,[(z+r*h,r*d) for h,d in [(0,.56),(.09,.64),(.5,.89),(.92,.99),(1.14,1),(1.48,.92),(1.75,.64),(1.87,.53),(1.9,.61),(2,.62)]],1,n)
    turn(x,y,[(z+r*h,r*d) for h,d in [(2,.66),(2.08,.67),(2.19,.53),(2.22,.2),(2.29,.13)]],0,n)
    if not level:
        for h in (1.32,1.4):turn(x,y,[(z+r*h,.984*r),(z+r*(h+.028),.975*r)],2,n)
        col(x,y,z+r*1.1,r*1.74,r*1.74,r*2.2)

def front(cx,y,w,h):
    # 좌우로 밀어 둔 살문과 창 아래의 회벽.
    for side in (-1,1):
        span=w/2-1.11
        mid=cx+side*(1.11+span/2)
        post(cx+side*1.11,y,h+.1)
        if not level:col(mid,y,h/2,span,.24,h)
        for z0,z1 in [(.08,1.07),(2.36,h)]:
            plank(mid,y,(z0+z1)/2,span,.16,z1-z0,4)
        for z in (.29,1.07,2.36):
            plank(mid,y,z,span,.271,.126)
        n=round(span/.174)
        for j in range(1,n):
            if level==2 and j%2:continue
            x=mid+span*(j/n-.5)
            beam((x,y,1.11),(x,y,2.32),.043,.076)
        for z in (1.36,2.07):
            plank(mid,y-.036,z,span,.082,.043)
        # 1.07m 폭의 문짝은 개구부 양쪽 벽면을 따라 놓는다.
        x=cx+side*1.66
        for k in (-1,1):
            beam((x+.485*k,y-.202,.1),(x+.485*k,y-.202,2.54),.093,.087)
        for z in (.16,.88,2.46):
            plank(x,y-.202,z,1.06,.094,.107)
        if level<2:
            for j in range(-3,4):
                beam((x+j*.117,y-.2,.905),(x+j*.117,y-.2,2.427),.031,.045)
            for z in (1.1,1.32,2.02,2.24):
                plank(x,y-.23,z,.914,.035,.034)
        for j in range(-2,3):
            beam((x+j*.17,y-.211,.21),(x+j*.17,y-.211,.837),.164,.057)
        if not level:
            beam((x-.48*side,y-.26,1.12),(x-.48*side,y-.26,1.37),.048,.056,2)
    plank(cx,y,(h+2.56)/2,2.22,.16,h-2.56,4)
    plank(cx,y,2.587,4.52,.52,.153)
    if not level:col(cx,y,(h+2.52)/2,2.22,.18,h-2.52)
    if h>4:
        # 높은 집에만 다락 환기살과 짧은 덧처마를 둔다.
        for pos in (-2.18,0,2.18):
            x=cx+pos
            plank(x,y-.096,3.98,1.72,.072,.874,1)
            for z in (3.55,4.41):plank(x,y-.16,z,1.91,.192,.079)
            for j in range(-5,6):
                beam((x+j*.16,y-.148,3.59),(x+j*.16,y-.148,4.37),.05,.06)
        plank(cx,y-.285,3.049,w+.16,.57,.12)
        for j in range(-4,5):
            x=cx+j*.74
            beam((x,y-.09,2.79),(x,y-.53,3.03),.098,.08)

def sleeping(x,y,fold):
    # 둥근 단면의 요, 접어 놓은 이불과 베개.
    for base,h,w,d,mat,cy in [(.08,.141,1.19,2.14,3,y),(.22,.204,1.16,fold,1,y-1.045+fold/2),(.218,.208,.77,.375,3,y+.781)]:
        sweep([[V((x+w*.5*rx*(1 if cos(a)>0 else -1)*abs(cos(a))**.42,cy+d*.5*rx*(1 if sin(a)>0 else -1)*abs(sin(a))**.42,base+h*dz)) for a in [j*tau/20 for j in range(20)]] for dz,rx in [(0,.935),(.41,1),(.78,.973),(1,.87)]],mat,True)
    if not level:
        col(x,y,.23,1.18,2.12,.3)
        for side in (-1,1):plank(x,y-1.045+fold/2+side*(fold*.41-.047),.427,1.014,.036,.01,3)
def meal(x,y):
    table(x,y,1.36,.792,.54,False)
    for i in (-1,1):
        bowl(x+.398*i,y,.54,.151)
        for j in (-1,1):plank(x+.332*i,y-.239+j*.018,.548,.295,.014,.016)
    turn(x,y+.093,[(.54,.082),(.64,.131),(.75,.103),(.78,.072),(.818,.082)],1,20)
def homes():
    house(-3.53,1.1,6.8,6.1,4.67,3.79,3.56,1.34,True)
    front(-3.53,-1.95,6.8,4.67)
    house(3.75,1.82,5.85,4.72,3.29,3.248,2.82,.941,True)
    front(3.75,-.54,5.85,3.29)
    if level<2:
        sleeping(-6.164,2.62,1.04)
        sleeping(-4.904,2.62,.63)
        sleeping(5.594,2.656,1.478)
        meal(-1.66,.1)
        meal(2.017,1.231)
        for x in [-1.77,-.916]:
            table(x,3.357,.837,.787,.93,False)
            jar(x,3.34,.93,.236)
        table(2.108,3.542,1.793,.615,.874,True)
        for x,y,r in [(-5.42,-2.75,.373),(-6.31,-2.67,.445),(-6.24,-3.467,.3),(1.45,-1.29,.301),(2.11,-1.33,.247)]:
            jar(x,y,0,r)
        # 나무를 말리는 선반과 교차 버팀대.
        for x in (5.14,6.31):
            for y in (-1.29,-1.798):beam((x,y,0),(x,y,.953),.089,.089)
        for z in (.146,.902):plank(5.725,-1.54,z,1.302,.665,.082)
        for j in range(4):
            for i in range(6-j%2):
                x=5.257+i*.182+j%2*.091
                z=.271+j*.17
                beam((x,-1.84-.045*cos(i+j),z),(x,-1.24,z),.169,None,0,10)
        if not level:col(5.725,-1.54,.488,1.31,.68,.976)

def rope(x,y,z,r):
    # 매듭을 걸어 놓은 길쭉한 고삐와 황동 고리.
    for j in range(2 if not level else 1):
        sweep([[V((x+(r+.015*j+.017*cos(b))*cos(a),y+.017*sin(b),z+(.378+.035*j+.017*cos(b))*sin(a))) for b in [k*tau/6 for k in range(6)]] for a in [i*tau/24 for i in range(25)]],3,True)
    beam((x,y-.068,z+.38),(x,y+.083,z+.38),.06,None,2,10)

def trough(x,y):
    # 여물통의 손때 묻은 테두리와 아랫받침.
    for side in (-1,1):
        plank(x+side*.81,y,.302,.152,.808,.445)
        plank(x+side*.958,y,.655,.084,.701,.459)
        plank(x,y+side*.316,.662,1.949,.091,.442)
        plank(x,y+side*.316,.9,2.084,.126,.092,1)
    plank(x,y,.482,1.929,.624,.073)
    if not level:col(x,y,.496,1.99,.744,.842)
def stable():
    # 중앙 한 칸은 말을 들이는 통로, 양옆은 급이 및 손질 구역이다.
    house(-2.06,2.2,10.59,4.38,3.04,5.51,2.643,1.048,True)
    house(5.74,.5,3.7,6.92,3.54,2.057,3.75,1.091,True)
    plank(-1.5,-1.91,-.272,9.6,3.82,.567,1)
    if not level:col(-1.5,-1.91,-.24,9.6,3.82,.64)
    for j in range(4):
        for i in range(8):
            plank(-5.7+i*1.2,-3.3425+j*.955,.046,1.193,.948,.068,1)
    for x in (-4.66,-2.064,.297,2.39):
        post(x,.012,3.154)
        for direction in (-1,1):
            beam((x,.012,2.301),(x+direction*.614,.012,2.863),.102,.136)
        for j in range(6):plank(x,2.37,.208+.18*j,.098,3.888,.176)
        for j in (0,1):
            plank(x,2.37,1.211+j*.437,.138,3.98,.118)
        beam((x,.45,.08),(x,.45,1.805),.165,.165)
        if not level:col(x,2.29,.897,.136,3.965,1.642)
    for x,w in [(-5.957,2.55),(-3.362,2.533),(1.338,2.015)]:
        for z in (.54,1.18):plank(x,.008,z,w,.143,.151)
        beam((x-w*.42,.021,.527),(x+w*.42,.021,1.169),.088,.096)
        if not level:col(x,.008,.863,w,.165,.83)
    for a,b in [(-3.925,-2.18),(.361,2.948)]:
        for x in (a,b):
            beam((x,-3.037,.08),(x,-3.037,1.422),.174,.174)
            turn(x,-3.037,[(1.413,.122),(1.48,.122),(1.558,.068)],1,12)
            if not level:col(x,-3.037,.749,.176,.176,1.343)
        plank((a+b)/2,-3.037,1.189,b-a+.216,.149,.182)
        if level<2:rope(a+.584,-3.144,.818,.164)
        if not level:col((a+b)/2,-3.037,1.19,b-a+.201,.16,.179)
    trough(-5.09,-1.65)
    if level<2:
        table(4.664,1.718,.84,1.945,.965,False)
        #  작업대 위 망치와 접힌 안장 덮개.
        beam((4.512,1.139,1.003),(4.795,1.756,1.003),.064,None,0,10)
        beam((4.65,1.829,1.073),(4.94,1.689,1.073),.129,.147,1)
        for k in range(3):plank(4.692,2.255,1.018+.101*k,.501,.622,.092,3)
        plank(5.74,3.779,1.713,3.244,.168,.149)
        for x in (4.632,5.243,5.904,6.68):rope(x,3.636,1.349,.198)
        pallet(6.804,-1.184,.842,2.074,3,1)
        for x in (-5.918,-3.364,1.351):trough(x,3.726)
entry={'CourtHomes':(-3.53,-2.2,.02),'Stable':(-.95,-.16,.02)}[name]
for level in range(3):
    v,f,uv,shading,plaster=[],[],[],[],set()
    (homes if name=='CourtHomes' else stable)()
    save('VIS_'+name+'_LOD'+str(level),v,f,only_lime=False)
    save('Lime_'+name+'_LOD'+str(level),v,f,only_lime=True)
save('COL_'+name,cv,cf,False)
marker=bpy.data.objects.new('Entry',None)
s.collection.objects.link(marker)
marker.location=entry
marker.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
