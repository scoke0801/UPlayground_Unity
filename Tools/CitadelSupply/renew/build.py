# 경비초소와 보급창고. 기존 곡물창고 부재와 재질을 사용하고 각 건물의 원점은 보존한다.
import bpy,ast,math,sys
from math import sin,cos,tau
from pathlib import Path
from mathutils import Vector as V
src=Path(__file__).resolve().parent
root=src.parents[2]
proof=root/'docs/work-status/evidence/citadel/renew'
proof.mkdir(parents=True,exist_ok=True)
s=bpy.context.scene
assert not s.objects
for path in (src.parent/'build.py',src.parent/'granary/build.py'):
    code=ast.parse(path.read_text(encoding='utf-8'))
    exec(compile(ast.Module(body=[node for node in code.body if isinstance(node,ast.FunctionDef)],type_ignores=[]),str(path),'exec'))
supply=material('Supply',src.parent/'export/Supply.png')
lime=material('Guild_Plaster',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildLime.png')
args=sys.argv[sys.argv.index('--')+1:]
name=args[0]
cv,cf=[],[]
def table(x,y,w,d,h,documents):
    for side in (-1,1):
        for j in (-1,1):
            xx=x+side*(w/2-.105)
            yy=y+j*(d/2-.103)
            beam((xx,yy,.08),(xx,yy,h-.061),.095,.095)
            if not level:turn(xx,yy,[(.08,.069),(.16,.069)],1,8)
        plank(x,y+side*(d/2-.101),h-.162,w-.093,.106,.166)
        plank(x+side*(w/2-.11),y,h-.144,.081,d-.092,.129)
    plank(x,y,.254,w-.159,.073,.087)
    for j in range(3):plank(x,y+(j-1)*d/3,h-.04,w,d/3-.002,.08)
    if not level:col(x,y,(h+.08)/2,w,d,h-.08)
    if not level and documents:
        for j in range(3):
            z=h+.063*j
            plank(x-.455,y,z+.028,.299,.264,.056,3)
            plank(x-.455,y,z+.059,.311,.274,.008,1)
        for i in (-1,1):
            beam((x+.008*i,y,h+.034),(x+.202*i,y,h+.013),.296,.024,3)
            for j in range(5):
                plank(x+i*(.041+j*.029),y,h+.043-j*.003,.005,.216-.009*j,.004,1)
        turn(x+.45,y,[(h,.059),(h+.16,.071),(h+.165,.055),(h+.03,.044)],0,16)
        for j in range(4):
            beam((x+.44+j*.006,y,h+.056),(x+.431+j*.018,y+.022*sin(j*3),h+.244+.028*sin(j)),.012,None,0,7)
def scrollboard():
    x,y=2.02,1.278
    for j in range(7):
        plank(x,y,.892+j*.18,1.51,.115,.178)
    for off in (-.792,.792):
        beam((x+off,y,0),(x+off,y,2.239),.117,.162)
        turn(x+off,y,[(0,.112),(.19,.11),(.24,.085)],1,8)
        if not level:col(x+off,y,1.12,.124,.18,2.24)
    for z in (.787,2.071):plank(x,y,z,1.74,.171,.106,1)
    if not level:
        col(x,y,1.431,1.54,.146,1.364)
        for j in (-1,0,1):
            cx=x+.458*j
            z=1.42+.051*j
            plank(cx,y-.078,z,.4,.019,.752,3)
            for h in (-.361,.361):beam((cx-.216,y-.101,z+h),(cx+.216,y-.101,z+h),.035,None,0,10)
            for k in range(5):plank(cx+.113-k*.055,y-.092,z+.037*k%0.061,.011,.01,.527-.043*((k+j)%3),1)
            beam((cx-.112,y-.086,z-.221),(cx-.112,y-.101,z-.221),.062,None,2,8)
def guard():
    cx,cy=-.72,.2
    floor(cx,cy,3.84,3.5)
    for side in (-1,1):
        y=cy+1.75*side
        for x in [-2.64,1.2,2.73]:
            post(x,y,3.016)
            if level<2:
                j=-1 if x>1.7 else 1
                beam((x,y,2.17),(x+.515*j,y,2.79),.102,.128)
        plank(0,y,2.91,5.926,.267,.223)
        plank(0,y,2.69,5.554,.242,.141)
        x=cx+1.92*side
        plank(x,cy,.597,.18,3.5,1.034,4)
        plank(x,cy,2.608,.18,3.5,.642,4)
        for z in (.247,1.115,2.29):plank(x,cy,z,.242,3.56,.133)
        for end in (-1,1):
            plank(x,cy+end*1.227,1.694,.18,1.046,1.217,4)
            beam((x,cy+end*.707,1.131),(x,cy+end*.707,2.31),.192,.092)
        for j in range(-4,5):beam((x,cy+j*.15,1.13),(x,cy+j*.15,2.29),.061,.037)
        if not level:col(x,cy,1.48,.2,3.5,2.96)
    for x in (-2.64,1.2,2.73):
        plank(x,cy,2.927,.211,3.955,.207)
        beam((x,cy,2.963),(x,cy,4.049),.148,.145)
        for side in (-1,1):beam((x,cy+side*1.34,2.921),(x,cy,3.948),.125,.139)
    for x in (-2.64,1.2):
        for i in range(-10,11):
            delta=i/6
            beam((x,cy+delta,2.941),(x,cy+delta,3.017+1.04*(1-abs(delta)/2.22)**1.65+.285*((x+.018)/3.214)**6),.143,.167)
    plank(0,cy,4.021,5.845,.164,.213)
    plank(cx,1.95,1.469,3.84,.17,2.938,4)
    for z in (.249,1.046,2.348):plank(cx,1.95,z,3.84,.231,.129)
    if not level:col(cx,1.95,1.48,3.84,.21,2.96)
    roof(-.018,cy,3.214,2.22,3.115,1.04)
    scrollboard()
    if level<2:
        table(-1.702,-.38,1.286,.798,1.019,True)
        table(-1.46,1.538,1.57,.41,.515,False)
        #  대기 중인 창대 세 자루와 창끝을 받치는 거치대.
        plank(.636,1.508,.178,.728,.357,.196)
        for side in (-1,1):beam((.636+side*.324,1.508,.223),(.636+side*.324,1.508,1.517),.073,.093)
        for y in (1.438,1.585):plank(.636,y,1.42,.728,.046,.093)
        if not level:col(.636,1.508,1.169,.736,.365,2.196)
        for j in range(3):
            x=.437+.201*j
            turn(x,1.513,[(.271,.031),(1.931,.026)],0,10)
            turn(x,1.513,[(1.81,.032),(1.925,.042)],2,10)
            turn(x,1.513,[(1.924,.032),(2.017,.073),(2.24,.006)],1,6)
def chest(x,y,z):
    for j in range(5):
        plank(x,y,z+.117+j*.211,1.298,1.006,.21)
    for j in range(5):plank(x,y+(j-2)*.212,z+1.108,1.366,.208,.084)
    for side in (-1,1):
        for yy in (-.489,.489):beam((x+.628*side,y+yy,z),(x+.628*side,y+yy,z+1.152),.101,.097)
        for height in ([.097,1.026] if side<0 else []):plank(x,y,z+height,1.417,1.12,.101)
        for yy in (-.522,.522):
            beam((x+.432*side,y+yy,z+.11),(x+.432*side,y+yy,z+1.141),.066,.051,1)
        plank(x+.432*side,y,z+1.149,.068,1.077,.018,1)
        if not level:
            for height in (.152,.87,1.1):
                beam((x+.432*side,y-.545,z+height),(x+.432*side,y-.557,z+height),.034,None,2,8)
    plank(x,y-.534,z+.859,.138,.065,.215,1)
    if not level:
        beam((x,y-.566,z+.844),(x,y-.594,z+.844),.062,None,2,10)
        col(x,y,z+.58,1.413,1.121,1.16)
def warehouse():
    house(-2.45,1.28,9.6,5.9,3.92,5.176,3.458,1.379,True)
    house(5.15,1.37,3.6,4.94,5.13,2.167,2.937,1.064,True)
    # 부기실 상부의 통풍살과 목장.
    plank(5.15,-1.1,3.518,3.6,.232,.196)
    plank(5.15,-1.1,4.778,3.6,.22,.156)
    for i in range(-10,11):
        beam((5.15+i*.157,-1.1,3.58),(5.15+i*.157,-1.1,4.776),.048,.094)
    if not level:col(5.15,-1.1,4.18,3.6,.244,1.51)
    if level<2:
        # 입고 물자와 봉인한 상자는 검사대를 거쳐 안쪽으로 옮긴다.
        for x,y,z in [(-5,2.6,.08),(-3.4,2.6,.08),(-5,2.6,1.24),(2.8,-2.55,0),(-6.17,-.531,.08)]:
            chest(x,y,z)
        pallet(-.231,2.741,2.172,1.585,2,3)
        table(4.409,.684,1.417,.812,1.013,True)
        table(4.442,1.52,1.217,.465,.514,False)
        for k in range(4):
            plank(5.15,3.375,.241+k*.549,2.997,.608,.071)
        for x in (3.694,5.123,6.605):
            beam((x,3.401,.08),(x,3.401,2.23),.109,.553)
        if not level:
            col(5.15,3.375,1.154,3.021,.621,2.148)
            for j in range(3):
                for k in range(6-j):
                    x=4.027+.455*k
                    z=.28+.549*j
                    for i in range(2+(k+j)%3):
                        plank(x,3.388,z+.063*i+.026,.367,.392,.051,3)
                        plank(x,3.388,z+.063*i+.057,.389,.406,.012,1)
        # 수레를 드나들게 두고 바깥 기둥 사이 보를 받친다.
    for x in (-4.824,-.076):
        post(x,-1.67,4.041)
        for side in (-1,1):
            beam((x,-1.67,2.98),(x+.777*side,-1.67,3.739),.147,.155)
entry={'GuardPost':(-.5,-1.82,.02),'Warehouse':(-2.45,-1.9,.02)}[name]
for level in range(3):
    v,f,uv,shading,plaster=[],[],[],[],set()
    (guard if name=='GuardPost' else warehouse)()
    save('VIS_'+name+'_LOD'+str(level),v,f)
save('COL_'+name,cv,cf,False)
marker=bpy.data.objects.new('Entry',None)
s.collection.objects.link(marker)
marker.location=entry
marker.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
