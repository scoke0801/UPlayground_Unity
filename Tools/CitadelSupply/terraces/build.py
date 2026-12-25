# 중성의 장독대. 장독이 들어갈 평면은 지면에서 18cm, 석축은 아래로 1m 연장한다.
import bpy, math, ast, sys
from pathlib import Path
from mathutils import Vector as V
from math import cos,sin,tau
src=Path(__file__).resolve().parent
root=src.parents[2]
s=bpy.context.scene
assert not s.objects
for path in (src.parent/'build.py',src.parent/'granary/build.py'):
    code=ast.parse(path.read_text(encoding='utf-8'))
    exec(compile(ast.Module(body=[n for n in code.body if isinstance(n,ast.FunctionDef)],type_ignores=[]),str(path),'exec'))
supply=material('Supply',src.parent/'export/Supply.png')
stone=material('Guild_Stone',root/'Assets/08.Models/Environment/CitadelGuildHall/GuildGranite.png')
# 줄눈과 모서리 면에도 실제 길이에 맞춰 매핑한다.
def patch(points):
    a,b,c=points[:3]
    tangent=(b-a).normalized()
    normal=tangent.cross(c-a).normalized()
    across=normal.cross(tangent)
    i=len(v)
    v.extend(points)
    f.append(list(range(i,i+len(points))))
    uv.append([(.31*seed+p.dot(tangent)/1.33,.17*seed+p.dot(across)/1.33) for p in points])
    shading.append(False)
def slab(x,y,w,d,low,high,edge,top=True):
    global seed
    seed+=1
    # 4모서리 절단 깊이를 조금씩 다르게 해 수공으로 다듬은 판석을 만든다.
    def ring(z,inset):
        pts=[]
        for j,(dx,dy) in enumerate([(-1,-1),(1,-1),(1,1),(-1,1)]):
            xx=x+dx*(w/2-inset)
            yy=y+dy*(d/2-inset)
            if not level:
                trim=edge*(1.32+.6*(.5+.5*sin(seed*1.53+j*2.9)))-inset*.54
                p,q=V((xx,yy-dy*trim,z)),V((xx-dx*trim,yy,z))
                pts.extend([p,q] if j%2==0 else [q,p])
            else:pts.append(V((xx,yy,z)))
        return pts
    profile=[(low,edge*.6),(low+edge*.69,0),(high-edge,0),(high,edge)] if not level else [(low,0),(high,0)]
    rows=[ring(z,delta) for z,delta in profile]
    for bot,cap in zip(rows,rows[1:]):
        for j in range(len(bot)):patch([bot[j-1],bot[j],cap[j],cap[j-1]])
    if top:patch(rows[-1])
    if low>-.99:patch(rows[0][::-1])
def blocks(low,high,n,m,shift):
    w,d=2.49,1.644
    for side in (-1,1):
        # 앞뒤 긴 돌 사이에 옆돌을 끼워 엇갈리게 줄눈을 잡는다.
        count=n if side==1 else m
        spans=[0]+[(i+(.27 if shift else -.155)*sin(1.3*i+side))/count for i in range(1,count)]+[1]
        for a,b in zip(spans,spans[1:]):
            slab(w*((a+b)/2-.5),side*(d-.227)/2,w*(b-a)-.004,.226,low,high,.017)
        for i in range(2):
            slab(side*(w-.198)/2,(i-.5)*(d-.456)/2,.196,(d-.456)/2-.004,low,high,.016)
def tiles(variant):
    # 청기와 단면과 내민 막새를 석재 갓돌 아래에 받친다.
    count=(14,11,17)[variant]
    for side in (-1,1):
        y=.811*side
        if level==2:
            beam((-1.253,y,.005),(1.253,y,.005),.106,.097,1)
            continue
        step=2.512/count
        for j in range(count):
            x=(j+.5)*step-1.256
            n=8 if not level else 4
            # 기와는 안팎 곡률을 따로 만들고 단면에 두께를 준다.
            section=[]
            for r,ids in [(1,range(n+1)),(.745,range(n,-1,-1))]:
                for i in ids:
                    a=i*tau/(2*n)
                    section.append((x+.5*step*r*cos(a),-.034+.088*r*sin(a)))
            sweep([[V((a,b,z)) for a,z in section[::-1]] for b in (y-.067,y+.067)],1,True)
            if not level and (j+variant)%(2 if variant!=2 else 3)==0:
                beam((x,y+side*.055,-.007),(x,y+side*.076,-.007),.069,None,1,16)
                beam((x,y+side*.075,-.007),(x,y+side*.08,-.007),.032,None,2,12)
        beam((-1.263,y,-.056),(1.263,y,-.056),.119,.042,1)
        beam((side*1.217,-.801,.002),(side*1.217,.801,.002),.097,.104,1)
def cap(variant):
    # 덮개 판석 틈은 외곽까지 이어지며 줄눈 아래 돌을 한 단 낮춰 배수로로 쓴다.
    if level==2:
        slab(0,0,2.65,1.8,.058,.18,.012)
        return
    slab(0,0,2.598,1.763,.054,.081,.006)
    cuts=[[-.9,-.31,.31,.9],[-.9,-.45,.19,.9],[-.9,-.67,.66,.9]][variant]
    breaks=[[[0],[-.74,.589],[0]],[[-.67,.14,.692],[-.249,.592],[-.92,.08,.712]],[[-.699,.658],[-.937,.905],[-.874,0,.897]]][variant]
    for j,(y0,y1) in enumerate(zip(cuts,cuts[1:])):
        split=[-1.325]+breaks[j]+[1.325]
        for i,(a,b) in enumerate(zip(split,split[1:])):
            low=a+(.004 if i>0 else 0)
            high=b-(.004 if i<len(split)-2 else 0)
            bottom=y0+(.003 if j>0 else 0)
            upper=y1-(.003 if j<len(cuts)-2 else 0)
            slab((low+high)/2,(bottom+upper)/2,high-low,upper-bottom,.0815,.18,.007)
def base(variant):
    if level==2:
        slab(0,0,2.49,1.64,-1,.05,.016)
        return
    cuts=[[-1,-.69,-.367,-.084],[-1,-.791,-.548,-.321,-.084],[-1,-.571,-.284,-.084]][variant]
    slab(0,0,2.431,1.591,-1,.049,.008)
    for i,(a,b) in enumerate(zip(cuts,cuts[1:])):
        blocks(a,b-.004,3+(i+variant)%2,3+(i+1+variant)%3,i%2)
    slab(0,0,2.547,1.693,-.123,-.078,.009)
for variant in range(3):
    name='JarShelf'+'ABC'[variant]
    cv,cf=[],[]
    col(0,0,-.41,2.65,1.8,1.18)
    save('COL_'+name,cv,cf,False)
    for level in range(3):
        seed=variant*53
        v,f,uv,shading=[],[],[],[]
        tiles(variant)
        plaster=set()
        save('VIS_'+name+'_LOD'+str(level),v,f,only_lime=False)
        v,f,uv,shading=[],[],[],[]
        base(variant)
        cap(variant)
        lime=stone
        plaster=set(range(len(f)))
        save('Stone_'+name+'_LOD'+str(level),v,f,only_lime=True)
    bpy.ops.export_scene.fbx(filepath=str(src/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    bpy.ops.object.delete()
