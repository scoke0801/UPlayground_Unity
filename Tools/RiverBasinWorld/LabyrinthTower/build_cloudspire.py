"""구름층 증축. 기본 실행은 기존 64층 탑, BUILD_UPPER_WORKS=True는 추가 모델만 제작한다.

추가 모델 재생성은 Blender에서 runpy.run_path(이 파일 경로, init_globals={"BUILD_UPPER_WORKS": True})로 실행한다.
옥상·기존 봉인 에셋과 분리해 스크립트 옆에 CloudspireUpperWorks.fbx와 .blend를 출력한다.
"""
from pathlib import Path
from math import cos, sin, pi, tau, ceil, radians
import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[3]
folder = Path(__file__).resolve().parent
assets = next(root.glob("Assets/WorldBuilder/Worlds/*/Authoring/LabyrinthTower"))
upper_works = globals().get("BUILD_UPPER_WORKS", False)
scene = bpy.data.scenes.new("CloudspireUpperWorks" if upper_works else "Labyrinth_Cloudspire")
materials = []
for name, color in [("TowerLimestone", (.53,.46,.34)), ("TowerBasalt", (.15,.17,.17)), ("TowerCoping", (.65,.59,.45)), ("TowerBronze", (.45,.26,.11)), ("TowerPaving", (.42,.38,.30))]:
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    materials.append(m)
materials[0].use_nodes=True
nodes=materials[0].node_tree.nodes
tex=nodes.new("ShaderNodeTexImage")
tex.image=bpy.data.images.load(str(assets/"Limestone_Albedo.png"),check_existing=True)
materials[0].node_tree.links.new(tex.outputs["Color"],next(n for n in nodes if n.type=="BSDF_PRINCIPLED").inputs["Base Color"])

def polar(r,a,z):
    return (r*cos(a),r*sin(a),z)

def face(vertices, material):
    start=len(verts)
    verts.extend(vertices)
    faces.append(tuple(range(start,start+len(vertices))))
    indices.append(material)

def band(ri,ro,a,b,low,high,mat,steps=None,*,samples=None):
    n=steps or max(1,ceil(abs(b-a)*10))
    def section(t):
        l=low(t) if callable(low) else low
        h=high(t) if callable(high) else high
        angle=a+(b-a)*t
        return [polar(ri(t) if callable(ri) else ri,angle,l),polar(ro(t) if callable(ro) else ro,angle,l),polar(ro(t) if callable(ro) else ro,angle,h),polar(ri(t) if callable(ri) else ri,angle,h)]
    if samples is None:
        samples=[j/n for j in range(n+1)]
    prev=section(samples[0])
    if b-a<tau-.001: face(prev,mat)
    for t in samples[1:]:
        nxt=section(t)
        for k in range(4):
            face([prev[k],nxt[k],nxt[(k+1)%4],prev[(k+1)%4]],mat)
        prev=nxt
    if b-a<tau-.001: face(prev[::-1],mat)

def guarded_ramp(ri,ro,a,b,level,depth,rails,height):
    # 바닥과 난간이 같은 각도에서 같은 단면을 쓴다. 출입구는 난간의 범위만 자른다.
    n=ceil((b-a)*10)
    samples={j/n for j in range(n+1)}
    for _,_,lo,hi in rails:
        assert 0 <= lo < hi <= 1
        samples.update((lo,hi))
    samples=sorted(samples)
    band(ri,ro,a,b,lambda t:level(t)-depth,level,4,samples=samples)
    for inner,outer,lo,hi in rails:
        # 곡면 석판의 삼각 분할에 따른 단면 사이 오차를 난간 기초가 덮는다.
        band(inner,outer,a,b,lambda t:level(t)-.04,lambda t:level(t)+height,2,
             samples=[t for t in samples if lo <= t <= hi])

def disc(r,z,depth,mat):
    pts=[polar(r,tau*j/64,z) for j in range(64)]
    face(pts,mat)
    face([(x,y,h-depth) for x,y,h in reversed(pts)],mat)
    for j,p in enumerate(pts):
        q=pts[(j+1)%len(pts)]
        face([(p[0],p[1],z-depth),(q[0],q[1],z-depth),q,p],mat)

def finish(name, pivot=(0,0,0)):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    for m in materials: mesh.materials.append(m)
    uv=mesh.uv_layers.new()
    for p,idx in zip(mesh.polygons,indices):
        p.material_index=idx
        normal=p.normal
        for k in p.loop_indices:
            x,y,z=mesh.vertices[mesh.loops[k].vertex_index].co
            coord=(x,y) if abs(normal.z)>.65 else ((y,z) if abs(normal.x)>abs(normal.y) else (x,z))
            uv.data[k].uv=(coord[0]/5,coord[1]/5)
    obj=bpy.data.objects.new(name,mesh)
    if pivot != (0,0,0):
        for vertex in mesh.vertices: vertex.co-=Vector(pivot)
        obj.location=pivot
    scene.collection.objects.link(obj)
    verts.clear();faces.clear();indices.clear()
    return obj

verts,faces,indices=[],[],[]
# +183m 외곽 회랑 분기에서 첫 석실까지 오르는 길. 기존 전망대 끝 난간은 유지한다.
a0=radians(290)
a1=a0+tau*.90
def leadheight(t): return 183+29*max(0,min(1,(t-.06)/.88))
H=24
count=63
def radius(i):
    fraction=i/count
    return 72-29*fraction+2*fraction*(fraction-1)

def lead_radius(t):
    # 상부 바닥 바로 밑에서 머리를 부딪히지 않도록 먼저 외곽으로 벌어진다.
    return 22+(radius(0)-3.55-22)*min(1,t/.76)

if not upper_works:
    hi=(a1-.012-a0)/(a1+.08-a0)
    guarded_ramp(lambda t:lead_radius(t)-3.45,lambda t:lead_radius(t)+3.45,
                 a0,a1+.08,leadheight,.65,
                 [(lambda t:lead_radius(t)-3.42,lambda t:lead_radius(t)-3.14,0,hi),
                  (lambda t:lead_radius(t)+3.14,lambda t:lead_radius(t)+3.42,.035,hi)],1.12)
    finish("Lookout_Ascent")

def facade(r,z,height,bays,base_gate=False):
    # 정면 아치 중앙이 기존 남향 문축과 일치한다.
    step=tau/bays
    origin=-pi/2-step*.59
    for j in range(bays):
        a=origin+step*j
        start=a+.18*step
        band(r-.95,r+.15,a,start,z-.1,z+height,0)
        band(r-.95,r+.15,start,a+step,lambda t:z+height*(.56+.29*max(0,1-(2*t-1)**2)**.5),z+height,0,12)
        band(r-1.10,r+.64,a-.007,start+.007,z+height*.53,z+height*.59,2)
        if base_gate:
            # 깊게 들여놓은 벽과 실제 창. 정문 베이는 수직 보행 단면 전체를 연다.
            if base_gate=="entry" and j==0: continue
            back=r-1.45
            band(back-.55,back,a,a+step,z,z+height*.35,0)
            band(back-.55,back,a,a+step,z+height*.70,z+height,0)
            band(back-.55,back,a+step*.42,a+step*.76,lambda t:z+height*(.58+.12*max(0,1-(2*t-1)**2)**.5),z+height*.70,0,9)
            for aa,bb in ((a,a+step*.42),(a+step*.76,a+step)):
                band(back-.55,back,aa,bb,z+height*.35,z+height*.70,0)

def ribbon(r,z,height,i,outer=None):
    if i==-9:
        band(r-.95,r+.60,-pi/2+.145,-pi/2+tau-.145,z-.55,z+.16,2)
    else:
        band(r-.95 if outer is None else outer,r+.60,0,tau,z-.55,z+.16,2)
    if i%7==0: band(r-.95,r+1.35,0,tau,z-1.0,z-.55,1)
    a=i*1.65
    intervals=[(0,1)]
    if i==-9:
        # 정면 아치 전체를 비우고 띠와 테두리 단면을 양쪽 벽체에서 끝낸다.
        axis=-pi/2-2*tau
        intervals=[(0,(axis-.19-a)/1.65),((axis+.19-a)/1.65,1)]
    for begin,end in intervals:
        low_angle=a+1.65*begin
        high_angle=a+1.65*end
        def rise(t): return z+height*(begin+(end-begin)*t)
        band(r-.36,r+.64,low_angle,high_angle,lambda t:rise(t)-2.15,lambda t:rise(t)+2.15,0)
        for lip in (-2.25,1.92):
            band(r+.59,r+.88,low_angle,high_angle,lambda t,lip=lip:rise(t)+lip,lambda t,lip=lip:rise(t)+lip+.33,3)

# 원래 중앙 모험로를 둘러싸는 외곽 전투 회랑. 각 층의 전투 베이는 평탄하게 뚫는다.
lower_levels=(0,23,46,69,92,115,138,161,183,212)
for i,(z,top) in enumerate(() if upper_works else zip(lower_levels,lower_levels[1:])):
    r=97-25*i/9
    next_r=97-25*(i+1)/9
    inner=r-34.0
    outer=r-9.5
    height=top-z
    facade(r,z,height,18,"entry" if i==0 else "wall")
    # 정문 하부 외벽과 기초는 길 양측에서 지면으로 내려간다.
    if i==0: band(r-2.2,r+.25,-pi/2+.14,-pi/2+tau-.14,-21,z,1,96)
    band(inner,outer,0,tau,z-.82,z,4,128)
    if 0<i<8:
        band(inner-.23,inner+.17,0,tau,z,z+1.20,2,128)
    if i==8:
        band(inner-.23,inner+.17,a0+.145,a0+tau+.025,z,z+1.20,2,128)
    # 벽체에만 붙인 이중 기둥은 전투 원형 공간에 침범하지 않는다.
    for j in range(18):
        a=-pi/2+j*tau/18+.13
        band(r-3.15,r-1.9,a-.016,a+.016,z,z+height*.72,0)
    if i==0:
        # 외문–기존 정문 개구부 사이의 바닥. 이전 문턱에서 원래 바닥으로 이어진다.
        # 접근로 세 줄을 Unity 지형에서 실측. 넓은 판석이 완만하게 흙길로 들어간다.
        rows=[]
        ground=[
            [-0.23,-0.16,-0.14,-0.14,-0.14,-0.14,-0.14,-0.4,-0.52],
            [-0.31,-0.22,-0.19,-0.17,-0.15,-0.14,-0.14,-0.27,-0.59],
            [-0.42,-0.34,-0.3,-0.25,-0.2,-0.19,-0.2,-0.27,-0.62],
            [-0.56,-0.49,-0.47,-0.4,-0.33,-0.3,-0.31,-0.38,-0.6],
            [-0.72,-0.66,-0.64,-0.61,-0.52,-0.52,-0.53,-0.55,-0.72],
            [-0.9,-0.85,-0.83,-0.78,-0.74,-0.74,-0.75,-0.75,-0.84],
            [-1.07,-1.04,-1.02,-0.96,-0.93,-0.95,-0.94,-0.92,-0.93],
            [-1.3,-1.26,-1.22,-1.17,-1.13,-1.14,-1.12,-1.12,-1.1],
            [-1.52,-1.49,-1.45,-1.38,-1.35,-1.34,-1.33,-1.3,-1.28],
            [-1.77,-1.72,-1.67,-1.61,-1.57,-1.57,-1.54,-1.52,-1.5],
            [-2.03,-1.98,-1.92,-1.84,-1.83,-1.79,-1.76,-1.74,-1.71]
        ]
        for k,row_heights in enumerate(ground):
            t=k/10
            reach=97.4+k
            row=[]
            for j in range(9):
                lateral=(j-4)/4
                angle=-pi/2+lateral*7/reach
                target=min(0,row_heights[j]+(.075 if k==10 else .26)) if k else 0
                row.append(polar(reach,angle,target))
            if rows:
                prev=rows[-1]
                for j in range(8):
                    face([prev[j],row[j],row[j+1],prev[j+1]],4)
                for j in (0,8):
                    p,q=prev[j],row[j]
                    face([p,q,(q[0],q[1],q[2]-.45),(p[0],p[1],p[2]-.45)],2)
            rows.append(row)
        band(62.45,inner+.01,-pi/2-.10,-pi/2+.10,z-.75,z,4)
        band(outer-.01,r+.4,-pi/2-.135,-pi/2+.135,z-.75,z,4)
    arrival=-pi/2-.47
    start=-pi/2+.47
    end=arrival+tau
    # 실내 외곽 상승로는 각층 정면 좌우의 평평한 참에서 넓은 회랑과 만난다.
    if i<8:
        def level(t): return z+height*max(0,min(1,(t-.055)/.89))
        inset=.30/(end-start+.28)
        guarded_ramp(outer+.01,r-2.5,start-.14,end+.14,level,.75,
                     [(rr,rr+.26,inset,1-inset) for rr in (outer+.08,r-2.83)],1.16)
        band(next_r-9.56,outer+.06,end-.15,end+.14,top-.75,top,4)
    else:
        # 램프 시작점 바깥 난간을 열어 둔 구간과 전망층 외곽 회랑을 잇는다.
        join=a0+.085
        band(lead_radius(.015)-.25,inner+.22,join-.045,join+.045,z-.63,z,4)
        # 이 각도만 내측 난간을 열어 기존 +183m 동선에 합류한다.
    finish("LowerGallery_%02d"%(i+1))
    ribbon(r,z,height,i-9)
    # 층 사이 작은 반경 차이를 돌출 코니스의 경사받침으로 메운다.
    band(next_r-.82,r+.55,0,tau,top-.85,top+.015,2)
    finish("LowerTrim_%02d"%(i+1))
for i in (range(64,66) if upper_works else range(count+1)):
    z=207+24*i+(5 if i==0 else 0)
    H=19 if i==0 else 24
    r=radius(min(i,count))
    core=r-6.3
    # 층 한쪽에서 들어와 석실을 지나 반대편 문틀로 진입한다.
    # 회피 거리를 가늠할 수 있는 바닥 동심선. 같은 높이로 맞물려 단차가 없다.
    if upper_works and i==65:
        band(18,core+.12,0,tau,z-.8,z,4,128)
        disc(5.6,z,.84,2)
        band(17.8,18.22,.16,pi-.16,z,z+1.12,2,64)
        band(17.8,18.22,pi+.16,tau+.16,z,z+1.12,2,64)
    else:
        arena_edge=core*.69
        radii=(arena_edge-.28,arena_edge,arena_edge+.17,core+.12)
        loops=[[polar(rad,tau*j/64,z) for j in range(64)] for rad in radii]
        face(loops[0],4)
        for inn,out,material in zip(loops,loops[1:],(2,1,4)):
            for j in range(64):
                k=(j+1)%64
                face([inn[j],out[j],out[k],inn[k]],material)
        rim=loops[-1]
        bottom=[(x,y,z-.8) for x,y,_ in rim]
        face(bottom[::-1],4)
        for j in range(64):
            k=(j+1)%64
            face([bottom[j],bottom[k],rim[k],rim[j]],4)

    wall=core-.35
    half=.14
    rot=a1+.45
    arrival=rot-.45
    depart=rot+.45
    for a,b in [(arrival+half,depart-half),(depart+half,arrival+tau-half)]:
        band(wall,core,a,b,z,z+H-.8,0)
    for a in (arrival,depart):
        band(wall,core,a-half,a+half,z+5.6,z+H-.8,0)
        for j in (-1,1):
            edge=a+j*half
            band(wall-.45,core+.26,edge-.014,edge+.014,z,z+5.9,3)
        band(wall-.45,core+.26,a-half-.02,a+half+.02,z+5.55,z+6.12,3)
    # 도착문과 출구 사이에 돌벽을 뻗어 반드시 안쪽 회랑을 돌아 나오게 한다.
    band(core*.76,wall+.02,rot-.024,rot+.024,z,z+8,0)
    band(wall-.02,r+2.6,rot-.019,rot+.019,z-1,z+H,1)
    band(core*.76,wall+.02,rot-.032,rot+.032,z+8,z+8.28,2)
    pattern=i%3
    if pattern==0:
        for offset in (-1.64,1.64):
            band(core*.80,core*.85,rot+offset-.65,rot+offset+.65,z,z+6.8,0)
    elif pattern==1:
        for offset in (-1.62,1.62,pi):
            band(core*.81,core*.91,rot+offset-.052,rot+offset+.052,z,z+7.5,1)
    else:
        band(core*.82,core*.87,rot+1.30,rot+4.6,z,z+6.15,0)
    for j in range(6):
        a=rot+.81+j*tau/6
        band(core*.86,core*.91,a-.055,a+.055,z,z+9,0)
        band(core*.85,core*.93,a-.071,a+.071,z+8.7,z+9.2,2)
    facade(r,z,H,18 if i<34 else 15)
    start=depart-.12
    end=arrival+tau+.12
    def ramp(t): return z+H*max(0,min(1,(t-.055)/.89))
    inset=.30/(end-start)
    guarded_ramp(core+.025,r-.87,start,end,ramp,.64,
                 [(rr,rr+.23,inset,1-inset) for rr in (core+.04,r-1.12)],1.15)
    # 상부 도착참이 좁아지는 다음 층의 문턱까지 겹치도록 둔다.
    if i<count:
        band(radius(i+1)-6.5,core+.08,end-.24,end,z+H-.65,z+H,4)
    finish("Chamber_%02d"%(i+1))
    ribbon(r,z,H,i)
    finish("FacadeTrim_%02d"%(i+1))
    band(wall-.05,core+.08,depart-half,depart+half,z,z+5.5,3,5)
    finish("ClearGate_%02d"%(i+1),polar(core,depart,z))
    # 안쪽 계측석과 양각 청동 계기. 상호작용 원점은 석대 중앙이다.
    station=Vector(polar(core*.72,rot+pi-.48,z))
    if upper_works:
        station=Vector((0,5 if i==64 else 0,z))
    disc(1.18,.22,.22,1)
    band(.56,.73,0,tau,.20,1.12,0,12)
    disc(.90,1.24,.18,2)
    band(.48,.65,0,tau,1.24,1.43,3,24)
    for j in range(8):
        a=tau*j/8
        band(.30,.59,a-.045,a+.045,1.24,1.41,3,1)
    disc(.25,1.56,.33,3)
    seal=finish("Seal_%02d"%(i+1))
    seal.location=station
if not upper_works:
    # 최상부 열린 왕관과 종석.
    z=207+H*(count+1)
    r=radius(count)
    for j in range(15):
        a=-pi/2+tau*(j-.59)/15
        band(r-.92,r+.22,a,a+.11,z,z+5,2)
        band(r-.77,r+.06,a+.012,a+.098,z+5,z+8.8,1)
    band(r-.95,r+.68,0,tau,z-.35,z+.48,2)
    finish("Crown_Finials")
    # 개방된 옥상. 계단실 폭만 바닥에서 빼고 나머지 면은 같은 높이로 맞물린다.
    roof=1743.0
    deck=core+.10
    segments=96
    def circle(rad):
        return [polar(rad,arrival+tau*k/segments,roof) for k in range(segments)]
    def pavement(inner,outer,material):
        p=circle(inner);q=circle(outer)
        for k in range(segments):
            n=(k+1)%segments
            face([p[k],q[k],q[n],p[n]],material)
    def paving_star():
        # 수위 관측소의 방위 장미. 중앙과 동서남북 여덟 꼭짓점 모두 평평한 판석이다.
        center=(0,0,roof)
        rim=circle(8.4)
        for k in range(segments):
            n=(k+1)%segments
            tip=k%12
            tip_next=(tip+1)%12
            def star_point(index,phase):
                radius=2.0+5.5*abs(phase-6)/6
                return polar(radius,arrival+tau*index/segments,roof)
            p=star_point(k,tip);q=star_point(k+1,tip_next)
            face([center,p,q],2 if tip<6 else 3)
            face([p,rim[k],rim[n],q],1 if k//12%2==0 else 4)
    paving_star()
    for lo,hi,mat in ((8.4,8.68,3),(8.68,9.14,2),(9.14,21.7,4),(21.7,22.0,2),(22.0,22.18,3),(22.18,29.8,4),(29.8,30.24,2),(30.24,30.40,1),(30.4,deck,4)):
        pavement(lo,hi,mat)
    top_loop=circle(deck)
    bottom=[(x,y,roof-.84) for x,y,_ in top_loop]
    face(bottom[::-1],1)
    for k in range(segments):
        n=(k+1)%segments
        face([bottom[k],bottom[n],top_loop[n],top_loop[k]],2)
    finish("RoofArena_Pavement")

    # 끝 경사로의 마지막 구간이 하늘로 열리도록 계단실 양쪽에 두꺼운 석제 난간을 세운다.
    cut_start=arrival-1.13
    cut_end=arrival+.17
    band(deck,42.55,cut_end,cut_start+tau,roof-.84,roof,4,96)
    band(42.18,43.05,0,tau,roof-.62,roof+2.55,0,128)
    band(42.09,43.17,0,tau,roof+2.55,roof+2.81,2,128)
    band(deck-.36,deck-.03,cut_start,arrival-.12,roof,roof+1.6,0)
    band(deck-.42,deck+.04,cut_start,arrival-.12,roof+1.6,roof+1.78,2)
    for a in (cut_start,cut_end):
        band(deck-.3,42.22,a-.006,a+.006,roof,roof+1.68,0)
        band(deck-.38,42.23,a-.008,a+.008,roof+1.68,roof+1.85,2)
    # 입구에서 보스를 향해 열린 먼 쪽 석문. 전투 중앙에서 35m 이상 떨어져 있다.
    axis=arrival+pi
    for side in (-1,1):
        a=axis+side*.165
        band(36.0,39.2,a-.038,a+.038,roof,roof+1.1,1)
        band(36.42,38.75,a-.029,a+.029,roof+1.1,roof+7.1,0)
        band(36.12,39.0,a-.036,a+.036,roof+7.1,roof+7.7,2)
    band(36.42,38.75,axis-.192,axis+.192,
         lambda t:roof+7.65+4.5*max(0,1-(2*t-1)**2)**.5,
         lambda t:roof+9.05+4.5*max(0,1-(2*t-1)**2)**.5,0,26)
    band(36.22,38.97,axis-.019,axis+.019,roof+11.78,roof+14.15,3,3)
    for side in (-1,1):
        a=arrival+side*.158
        band(34.95,36.05,a-.014,a+.014,roof,roof+3.15,0)
        band(34.75,36.25,a-.018,a+.018,roof+3.15,roof+3.55,3)
    finish("RoofArena_Ramparts")

if upper_works:
    import runpy
    runpy.run_path(str(folder / "upper_works_mechanisms.py"), init_globals=globals())

with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
    bpy.ops.export_scene.fbx(filepath=str(folder/"CloudspireUpperWorks.fbx" if upper_works else assets/"LabyrinthTower_Cloudspire.fbx"),use_selection=False,object_types={'MESH'},use_mesh_modifiers=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',bake_anim=False)
if upper_works:
    bpy.data.libraries.write(str(folder/"CloudspireUpperWorks.blend"),{scene},fake_user=True,compress=True)
print(len(scene.objects))

