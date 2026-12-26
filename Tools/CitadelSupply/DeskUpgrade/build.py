# 빈 start.blend에서 재생성한다. 기존 공급품 메시 생성기의 두 소품 구간만 교체한다.
import ast, bpy, math, sys, json
from math import sin, cos, tau, pi
from pathlib import Path
from mathutils import Vector as V

src = Path(__file__).resolve().parent
root = src.parents[2]
out = root / 'Assets/Art/CitadelDeskUpgrade'
s = bpy.context.scene
assert not s.objects
for file in ('build.py', 'granary/build.py', 'renew/build.py', 'north/garden.py', 'east/build.py'):
    path = src.parent/file
    code = path.read_text(encoding='utf8')
    if file == 'north/garden.py':
        code = code[:code.index('    plank(-1.436')] + '    board()\n' + code[code.index('    table(1.433'):]
    elif file == 'east/build.py':
        code = code[:code.index('            for j in range(3):\n                for i in range(4-j)')] + '            cloth(x)\n' + code[code.index('            for z in (.276,1.0935)'):]
    tree = ast.parse(code)
    exec(compile(ast.Module([t for t in tree.body if isinstance(t,ast.FunctionDef)],[]),str(path),'exec'))

supply = material('Supply',src.parent/'export/Supply.png')
desk = material('Desk',out/'Desk.png')
bands = [(636,793),(805,924),(938,1096),(1108,1246)]

def coord(tone,u,w):
    start,end = bands[tone]
    return (.012+.976*u,1-(start+(end-start)*w)/1254)

def lathe(center,rings,tone,n):
    # 로컬 Y축 스핀들. 단면의 노멀을 원둘레를 따라 연속적으로 유지한다.
    x,y,z = center
    begin = len(f)
    sweep([[V((x+cos(tau*j/n)*r,y+t,z-sin(tau*j/n)*r)) for j in range(n)] for t,r in rings],0,True)
    if tone is None: return
    atlas.update(range(begin,len(f)))
    for face in (begin,len(f)-1):
        uv[face] = [coord(tone,.5+.115*cos(tau*j/n),.5+.39*sin(tau*j/n)) for j in range(n)]
    for row in range(len(rings)-1):
        if rings[0][0]==rings[-1][0]:
            a,b=row/(len(rings)-1),(row+1)/(len(rings)-1)
        else:
            a,b = [(t-rings[0][0])/(rings[-1][0]-rings[0][0]) for t,_ in rings[row:row+2]]
        for j in range(n):
            uv[begin+1+row*n+j] = [coord(tone,k/n,w) for k,w in ((j,a),(j+1,a),(j+1,b),(j,b))]

def board():
    x,y=-1.436,-.267
    # 목축 두 개와 비단 배접. 양 옆 끝이 말려 올라가는 종이 위에 작전 표식을 배치한다.
    plank(x,y,1.058,1.17,.82,.006,1)
    for side in (-1,1):
        p=(x+side*.588,y,1.091)
        lathe(p,[(-.497,.017),(-.492,.024),(-.451,.024),(-.449,.014),(.449,.014),(.451,.024),(.492,.024),(.497,.017)],None,16 if level else 32)
        lathe(p,[(-.426,.03),(-.414,.036),(.414,.036),(.426,.03)],2,12 if level else 32)
        for k in (-1,1):
            lathe((p[0],y+k*.443,p[2]),[(-.01,.027),(.01,.027)],3,12 if level else 24)
    fold=[(-.579,.028),(-.564,.011),(-.536,.003),(-.493,0),(.493,0),(.536,.003),(.564,.011),(.579,.028)]
    first=len(v)
    for dx,h in fold:
        for j in (-1,1):v.append(V((x+dx,y+j*.406,1.063+h)))
    for i in range(len(fold)-1):
        j=first+2*i
        atlas.add(len(f))
        f.append([j,j+2,j+3,j+1])
        uv.append([(.5+fold[k][0]*.85,w) for k,w in ((i,.506),(i+1,.506),(i+1,.997),(i,.997))])
        shading.append(True)
    for j,(u,w) in enumerate([(.23,.24),(.38,.36),(.53,.32),(.68,.63),(.82,.61),(.73,.27)]):
        a,b=x+(u-.5)*1.158,y+(.5-w)*.812
        tone=j//3
        n=12 if level else 32
        turn(a,b,[(1.063,.04),(1.069,.044),(1.08,.044),(1.087,.035),(1.09,.025),(1.103,.015),(1.122,.014)],tone,n)
        turn(a,b,[(1.078,.045),(1.081,.045),(1.084,.042)],2,n)
        turn(a,b,[(1.12,.016),(1.132,.021),(1.146,.015),(1.155,.005)],2,n)
        if j%3==0:
            beam((a,b,1.14),(a,b,1.25),.008,None,0,10)
            turn(a,b,[(1.248,.007),(1.258,.004)],2,10)
            for side in (-1,1):
                base=len(v)
                for k in range(4):
                    for h in (1.172,1.242):
                        v.append(V((a+.031*k,b+.008*sin(k*2)+side*.001,h-.013*k*(h>1.2))))
                for k in range(3):
                    m=base+2*k
                    ids=[m,m+2,m+3,m+1][::-side]
                    atlas.add(len(f))
                    f.append(ids)
                    uv.append([coord(tone,.15+(i-base)//2*.057,.12+.76*((i-base)%2)) for i in ids])
                    shading.append(True)

def cloth(x):
    # 축 끝의 나뭇결, 안으로 감긴 천의 층, 금실 띠와 매듭을 분리한다.
    for j in range(3):
        for i in range(4-j):
            a=x+(i-1.5+.5*j)*.444
            # 상판과 두 아랫단의 접선에서 무게를 받는다.
            z=1.244+j*math.sqrt(.404**2-.222**2)
            n=16 if level else 40
            tone=((0,3,2,1),(1,0,3),(2,1))[j][i]
            p=(a,-.455+.01*sin(i*3+j*4),z)
            shell=len(f)
            lathe(p,[(-.294,.19),(-.286,.201),(-.102,.202),(-.074,.196),(.074,.196),(.102,.202),(.286,.201),(.294,.19)],tone,n)
            for cap in (shell,len(f)-1):
                uv[cap]=[coord(tone,.48+.016*cos(tau*m/n),.45+.065*sin(tau*m/n)) for m in range(n)]
            lathe(p,[(-.323,.025),(-.319,.038),(-.295,.04),(.295,.04),(.316,.036)],None,12 if level else 20)
            off=.042*sin(i+j*3)
            lathe((a,p[1]+off,z),[(-.024,.196),(-.022,.199),(.022,.199),(.024,.196)],3 if tone!=3 else 0,n)
            if not level:
                for k in (-1,1):
                    # 하나의 천을 감은 단면. 안쪽 감김까지 이어지는 나선을 따라 실밥 높낮이를 바꾼다.
                    start=len(v)
                    steps=28
                    for m in range(steps*7+1):
                        t=tau*m/steps+i*1.37+j*.49
                        r=.034+.021*m/steps
                        for dr,dy in ((-.002,-.0004),(.016,.0028+.0013*sin(t*3.1))):
                            v.append(V((a+(r+dr)*cos(t),p[1]+k*(.294+dy),z-(r+dr)*sin(t))))
                        if m:
                            h=start+2*m
                            atlas.add(len(f))
                            f.append([h-2,h-1,h+1,h][::k])
                            uv.append([coord(tone,.485+.028*((m-1)%steps+q)/steps,.35+.36*b) for q,b in [(0,0),(0,1),(1,1),(1,0)][::k]])
                            shading.append(True)
                    lathe((a,p[1]+off+k*.014,z),[(-.003,.198),(0,.202),(.003,.198)],1,24)
    # 두루마리가 굴러떨어지지 않게 양쪽에 받침을 고정한다.
    for side in (-1,1):
        plank(x+side*.876,-.45,1.101,.093,.69,.118)
        plank(x+side*.876,-.45,1.161,.095,.693,.015,2)

stats={}
for name in ('WatchGarden','MarketArcade'):
    if '--' in sys.argv and name not in sys.argv[sys.argv.index('--')+1:]: continue
    military = name=='WatchGarden'
    bpy.ops.object.select_all(action='DESELECT')
    cv,cf=[],[]
    for level in (0,1):
        v,f,uv,shading,plaster,atlas=[],[],[],[],set(),set()
        if military:
            structure()
            campaign()
        else:bazaar()
        label='VIS_'+name+'_LOD'+str(level)
        save(label,v,f,only_lime=False)
        mesh=s.objects[label].data
        mesh.materials.append(desk)
        for p,source in zip(mesh.polygons,(i for i in range(len(f)) if i not in plaster)):
            p.material_index=int(source in atlas)
        assert len(mesh.uv_layers)==1 and atlas and not mesh.validate()
        stats[label]=dict(tris=len(mesh.loop_triangles),desk=len(atlas),size=list(s.objects[label].dimensions))
        s.objects[label].hide_render=level>0
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
print(stats)
