"""두 봉인전 원본을 읽고, 원본과 별개의 파일로 곡면 외피와 밀폐 회랑을 내보낸다."""
from pathlib import Path
import os
from math import *
from mathutils import Vector
import bpy,bmesh,math,collections,json
ROOT=Path(__file__).parent
DEST=ROOT
vault_export=os.getenv('UPLAY_SEAL_VAULT_EXPORT')
src=(ROOT.parent/'build.py').read_text(encoding='utf-8')
corr=(ROOT.parent/'Passages/passages.py').read_text(encoding='utf-8')
main=src[src.index('# 평면 좌표'):src.index('# 장치 세 종류')]
walk=corr[corr.index('paths={'):corr.index("exec(source[source.index('def make_object")]

# 원래 슬롯은 보존한다. 추가 면은 필요한 재질만 뒤에 붙인다.
exec(main)
exec(walk)
slots={k:list(dict.fromkeys(data[2])) for k,data in parts.items()}
material_names=['SH_'+s for s in ('Stone','Floor','Trim','Slate','Gold','Iron','Glass','Banner')]
if not all(bpy.data.materials.get(n) for n in material_names):
    with bpy.data.libraries.load(str(ROOT.parent/'SealHalls.blend')) as (src0,dst):
        dst.materials=[n for n in material_names if not bpy.data.materials.get(n)]
mats={n[3:]:bpy.data.materials[n] for n in material_names}
for mat in mats.values():
    for node in mat.node_tree.nodes:
        if node.type=='TEX_IMAGE':
            assert Path(bpy.path.abspath(node.image.filepath)).exists(),node.image.filepath

cloth=bpy.data.materials.new('SH_BannerCloth')
cloth.use_nodes=True
cloth.diffuse_color=(.02,.05,.13,1)
cloth.roughness=.89
shader=cloth.node_tree.nodes.get('Principled BSDF')
shader.inputs['Roughness'].default_value=.89
cloth_color=cloth.node_tree.nodes.new('ShaderNodeTexImage')
cloth_color.image=bpy.data.images.load(str(ROOT.parents[3]/'Assets/WorldBuilder/SealHallsArt/SH_BannerCloth_Color.png'),check_existing=True)
cloth.node_tree.links.new(cloth_color.outputs['Color'],shader.inputs['Base Color'])
mats['BannerCloth']=cloth
cloth_uv=collections.defaultdict(dict)
inlay_height=.006

def hanging_cloth(x,y,angle,half_width,top,shoulder,tip):
    # 윗단은 봉에 고정하고, 아래로 내려갈수록 세로 주름과 몸판의 굽힘을 키운다.
    vertices,faces,materials=batch
    texcoords=cloth_uv[id(batch)]
    start=len(vertices)
    before=len(faces)
    columns,rows=12,6
    for side in (-1,1):
        for j in range(rows+1):
            t=j/rows
            for i in range(columns+1):
                u=i/columns
                a=(2*u-1)*half_width*(1-.025*t)
                bottom=tip+(shoulder-tip)*abs(2*u-1)
                z=top+(bottom-top)*t
                fold=(.056*sin(tau*(2.5*u+.16*t))+.021*sin(tau*(4*u-.25*t)))*sin(pi*t*.65)
                depth=.023+.079*t*t+fold+side*.009
                inset=.002 if side==1 else 0
                # 끝단 UV를 바닥 윤곽에 맞춰 접은 천과 바느질이 끊기지 않게 한다.
                v=(z-tip)/(top-tip)
                v=v*sin(min(1,6*(1-t))*pi/2)
                texcoords[len(vertices)]=(.004+.992*u+inset,.004+.992*v+inset)
                vertices.append(pt(*uv(x,y,angle,a,depth),z))
    stride=columns+1
    back=start+stride*(rows+1)
    for j in range(rows):
        for i in range(columns):
            a=start+j*stride+i
            b=back+j*stride+i
            faces.extend(((a,a+1,a+stride+1,a+stride),(b,b+stride,b+stride+1,b+1)))
        for i in (0,columns):
            a=start+j*stride+i
            b=back+j*stride+i
            faces.append((a,a+stride,b+stride,b))
    for j in (0,rows):
        for i in range(columns):
            a=start+j*stride+i
            b=back+j*stride+i
            faces.append((a,a+1,b+1,b))
    materials.extend(['BannerCloth']*(len(faces)-before))

def replace_banner(source,begin,end,cloth_line,rod_line):
    start=source.index(begin)
    finish=source.index(end,start)
    return source[:start]+cloth_line+rod_line+source[finish:]

def replace_floor_decor(source,begin,end,new):
    start=source.index(begin)
    return source[:start]+new+source[source.index(end,start):]

def inlay_face(points,material):
    # 판석 바로 위의 단면만 그려 무늬의 옆면이나 그림자가 생기지 않게 한다.
    vertices,faces,materials=batch
    start=len(vertices)
    vertices.extend(pt(x,y,inlay_height) for x,y in points)
    faces.append(tuple(range(start,len(vertices))))
    materials.append(material)

def inlay_band(x,y,radius,width,sides,angle=0,material='Slate'):
    outer=roundpoly(x,y,radius,sides,angle)
    inner=roundpoly(x,y,radius-width,sides,angle)
    for i in range(sides):
        j=(i+1)%sides
        inlay_face((outer[i],outer[j],inner[j],inner[i]),material)

def compass(x,y,radius,angle,points=4):
    # 한 장의 나침반을 좌우 석재 조각으로 나눈다.
    tips=roundpoly(x,y,radius,points,angle)
    shoulders=roundpoly(x,y,.29*radius,points,angle+pi/points)
    for i,tip in enumerate(tips):
        inlay_face(((x,y),shoulders[i-1],tip),'Slate')
        inlay_face(((x,y),tip,shoulders[i]),'Trim')

def inlay_strip(x,y,angle,length,width,material='Slate'):
    inlay_face([uv(x,y,angle,i*length/2,j*width/2)
                for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))],material)

# 본체 FBX의 깃발 슬롯은 유지하고 Unity용 직조 깃발은 별도 장식 FBX에 굽는다.
if not vault_export:
    main=replace_banner(main,"                strip(*p,ang,[(-.92",'def wall(',
        '                hanging_cloth(*p,ang,.92,h-1,3.25,2.48)\n',
        "                box(*p,ang,2.5,.18,h-1,h-.86,'Gold')\n")
    walk=replace_banner(walk,"                strip(*on(k,d),ang+pi/2,[(-.94",'        for e in (0,-1):',
        '                hanging_cloth(*on(k,d),ang+pi/2,.94,h-1,2.34,1.73)\n',
        "                box(*on(k,d),ang,.23,2.32,h-1,h-.84,'Gold')\n")
main=replace_floor_decor(main,'for r,w,z,m in [(19.2','group(\'Roof\')',"""# 대홀은 외곽 띠와 중앙 문양 사이를 비워 전투 중 바닥 예고가 읽히게 한다.
inlay_band(0,0,18.8,.38,96)
inlay_band(0,0,6.85,.27,64)
inlay_band(0,0,6.34,.105,64,material='Trim')
compass(0,0,5.25,0,8)
""")
main=replace_floor_decor(main,"    for side in [-1,1]:\n        for span,offset,m","    group('Roof')","""    for side in (-1,1):
        spans=((-23,-10.4),(-5.6,23)) if hall=='Crypt' else ((-w+cut+1,w-cut-1),)
        for left,right in spans:
            x,y=P((left+right)/2,36+8.2*side)
            inlay_strip(x,y,ang,right-left,.22)
    # 외곽 홀마다 중앙 표식 하나. 석관실의 물길 경계(-6)와도 떨어진다.
    x,y=P(0,36)
    inlay_band(x,y,3.75,.26,8,ang+pi/8)
    compass(x,y,2.65,ang)
""")
exec(main[:main.index('def column(')])
# 기둥의 수직 돌 이음이 면마다 끊기지 않도록 원주 전체에 연속 UV를 매긴다.
sides=collections.defaultdict(dict)
def lathe(x,y,profile,mat,n=12,ang=0):
    start=len(batch[0])
    faceblock([[pt(a,b,z) for a,b in roundpoly(x,y,r,n,ang)] for r,z in profile],mat)
    r=max(v[0] for v in profile)
    if n>=12 and mat in ('Stone','Trim','Slate'):
        repeat=max(1,round(tau*r/3.5))
        for i in range(len(profile)*n):
            sides[id(batch)][start+i]=(i%n/n,repeat)
def wall_lantern(x,y,base,radius):
    # 문과 회랑의 등은 높이가 같고 지름과 벽 고정대 위치만 다르다.
    # 두꺼운 단조 받침과 갓 안으로 유리 가장자리를 숨긴다.
    scale=radius/.4
    # 안쪽에 중복된 막이 남지 않도록 한 번에 회전시켜 층별로 재질만 바꾼다.
    n=12
    profile=[(.057,0)]
    bands=[]
    for material,section in (
        ('Iron',[(.099,.11),(.156,.239),(.310,.335)]),
        ('Gold',[(.326,.363),(.326,.387)]),
        ('Iron',[(.248,.425),(.251,.466)]),
        ('Gold',[(.281,.489),(.281,.523),(.215,.540)]),
        ('Glass',[(.246,.685),(.246,.758)]),
        ('Iron',[(.264,.766),(.264,.798),(.246,.806)]),
        ('Glass',[(.246,.881),(.215,1.023)]),
        ('Gold',[(.282,1.045),(.282,1.080)]),
        ('Iron',[(.290,1.113),(.400,1.135)]),
        ('Gold',[(.400,1.160)]),
        ('Iron',[(.312,1.202),(.221,1.247),(.161,1.312),(.121,1.395)]),
        ('Gold',[(.149,1.406),(.066,1.467),(.094,1.502),(.019,1.61)])):
        profile.extend(section)
        bands.extend([material]*(n*len(section)))
    lathe(x,y,[(r*scale,base+z) for r,z in profile],'Iron',n)
    batch[2][-len(bands)-1:]=['Gold']+bands
    # 세로살은 유리의 볼록한 단면을 따른다. 네 방향의 금속 마름모가 띠를 고정한다.
    for i in range(8):
        angle=(i+.5)*tau/8
        profile=[(.198,.505),(.236,.685),(.236,.881),(.198,1.06)]
        strip(x,y,angle,[(r*scale,base+h) for r,h in profile]+
              [((r+.035)*scale,base+h) for r,h in reversed(profile)],-.019,.019,'Iron')
    for i in range(4):
        angle=i*pi/2
        for w,h,depth,metal in ((.081,.135,.283,'Gold'),(.051,.088,.292,'Iron')):
            strip(x,y,angle,[(0,base+.782-h),(w,base+.782),(0,base+.782+h),(-w,base+.782)],
                  .240*scale,depth*scale,metal)

# 원본의 재질 순서를 수집한 뒤에만 등 몸체를 교체하고 벽 고정대는 유지한다.
def replace_lantern(source,begin,end,call):
    start=source.index(begin)
    return source[:start]+call+'\n'+source[source.index(end,start):]
main=replace_lantern(main,'            lathe(a,b,[(.1,2.23)','            box(*uv(x,y,ang,s*4.85',
                     '            wall_lantern(a,b,2.23,.38)')
walk=replace_lantern(walk,'                loft(k,d,[(.1,2.15)','                box(*on(x-.25*side,d)',
                     '                wall_lantern(*on(k,d),2.15,.40)')

def column(x,y,h,r=.74):
    # 원주를 잘게 나누고 주초와 주두를 완만하게 좁힌다.
    lathe(x,y,[(r*.96,0),(r,.055),(r,.29),(.88*r,.46),(.85*r,.72),(.70*r,.94),(.62*r,h-1.34),(.75*r,h-1.15),(.86*r,h-.98),(.86*r,h-.54),(.985*r,h-.33),(r,h)],'Trim',16)
    for w,z in ((.91,.60),(.74,.99),(.69,h-1.32),(.9,h-.8)):
        lathe(x,y,[(w*r,z-.082),(w*r,z+.082)],'Gold',16)
def beacon(x,y,h,r,tip):
    lathe(x,y,[(r,h),(1.07*r,h+.19),(1.07*r,h+.34),(.92*r,h+.52),(.79*r,h+.78),(.53*r,h+.78+tip*.22),(.29*r,h+.78+tip*.54),(.095*r,h+.78+tip)],'Slate',24)
    lathe(x,y,[(1.08*r,h+.12),(1.08*r,h+.23)],'Gold',24)
    lathe(x,y,[(.16*r,h+.78+tip),(.21*r,h+1+tip),(.07*r,h+1.21+tip),(.014*r,h+1.78+tip)],'Gold',16)
def turret(x,y,h,r=1.2):
    lathe(x,y,[(r,-13),(r,h-1.46),(1.03*r,h-.98),(1.16*r,h-.70),(1.2*r,h-.39),(1.2*r,h)],'Stone',24)
    lathe(x,y,[(r*1.22,h-.25),(r*1.22,h-.12)],'Gold',24)
    beacon(x,y,h,1.22*r,2.55)
# 모서리를 여러 곡면으로 잇고 네 건물마다 다른 회전면을 겹친다.
def sgnpow(x,k):return copysign(abs(x)**k,x)
def oval(x,y,angle,a,b,z,expo=.64,n=88):
    return [pt(*uv(x,y,angle,a*sgnpow(cos(tau*i/n),expo),b*sgnpow(sin(tau*i/n),expo)),z) for i in range(n)]
def spindle(x,y,base,a,b,rise,nrib,glass=0,eno=1):
    # 높이 방향 14분할 지붕, 철과 금 처마 및 유리 랜턴
    def point(t,theta):
        return pt(*uv(x,y,ang,sgnpow(cos(theta),eno)*a*cos(t),sgnpow(sin(theta),eno)*b*cos(t)),base+rise*sin(t))
    def shell(lo,hi,tag,n):
        faceblock([[point(lo+(hi-lo)*j/n,tau*i/72) for i in range(72)] for j in range(n+1)],tag)
    cut=1.23 if glass else 1.51
    shell(0,cut,'Slate',12)
    if glass:shell(cut,1.515,'Glass',5)
    for i in range(nrib):
        theta=tau*i/nrib
        rib=[]
        for j in range(16):
            t=(1.47*j/15)
            p=Vector(point(t,theta))
            side=(Vector(point(t,theta+.003))-Vector(point(t,theta-.003))).normalized()
            normal=side.cross(Vector(point(t+.003,theta))-p).normalized()
            rib.append([p+side*k+normal*l for k,l in [(-.083,-.10),(.083,-.1),(.083,.09),(-.083,.09)]])
        faceblock(rib,'Gold')
    for f in ([.15,.95,1.21] if glass else [.13,.52]):
        rx,ry=a*cos(f),b*cos(f)
        z=base+rise*sin(f)
        faceblock([oval(x,y,ang,rx+.085,ry+.085,z-.083,eno,72),oval(x,y,ang,rx+.085,ry+.085,z+.083,eno,72)],'Gold')
    lathe(x,y,[(a*.071,base+rise-.06),(a*.078,base+rise+.047),(a*.059,base+rise+.25),(.055,base+rise+.95)],'Gold',24)
def outer_wing():
    group('Wall')
    # 4분원 외벽은 기존 모서리 뒤로 물리지 않도록 외측으로 덧댄다.
    for s in (-1,1):
        for zside in (-1,1):
            center=(s*(w-cut),36+zside*(12-cut))
            curve=[P(center[0]+s*(cut+.26)*cos(pi*i/32),center[1]+zside*(cut+.26)*sin(pi*i/32)) for i in range(17)]
            slab(curve,-13,high,'Stone')
            for span,lo,hi,m in [(.32,.06,.59,'Trim'),(.29,high-1.01,high-.88,'Gold'),(.46,high-.87,high,'Slate')]:
                slab([P(center[0]+s*(cut+span)*cos(pi*i/32),center[1]+zside*(cut+span)*sin(pi*i/32)) for i in range(17)],lo,hi,m)
    # 원형 측실 모양의 외부 버트레스로 긴 벽을 나눈다.
    for s in (-1,1):
        count=2 if w==30 else 1
        for j in range(count):
            for side in [-1,1]:
                x0=s*(w-cut-2.14-8.8*j)
                cx,cy=P(x0,36+side*12.72)
                r=2.16 if w==30 else 1.83
                hh=high+(.91 if j==0 else -.27)
                # 반원 보강벽 하단은 출입구와 멀리 둔다.
                def arc(rad,z):
                    return [pt(*uv(cx,cy,ang,rad*cos(pi*i/20),side*(rad*sin(pi*i/20)-1.05)),z) for i in range(21)]
                faceblock([arc(r,-13),arc(r,hh-1.38),arc(r+.11,hh-.83),arc(r+.26,hh-.42),arc(r+.3,hh)],'Stone')
                for z,rr,m in [(.27,r+.22,'Trim'),(.52,r+.1,'Gold'),(hh-1.12,r+.18,'Gold'),(hh-.33,r+.39,'Slate')]:
                    faceblock([arc(rr,z-.089),arc(rr,z+.089)],m)
                for k in (-.61,0,.61):
                    px,py=uv(cx,cy,ang,(r+.04)*sin(k),side*((r+.04)*cos(k)-1.05))
                    strip(px,py,ang-side*k,[(-.2,2.43),(-.2,hh-2.73),(0,hh-2.24),(.2,hh-2.73),(.2,2.43)],-.07,.07,'Iron')
                    strip(px,py,ang-side*k,[(-.105,2.75),(-.105,hh-2.73),(0,hh-2.47),(.105,hh-2.73),(.105,2.75)],-.09,.09,'Glass')
                group('Roof')
                beacon(*P(x0,36+side*11.59),hh,r+.35,2.22+1.14*j)
                group('Wall')
    group('Roof')
    x,y=P(0,36)
    # 초타원 처마와 두꺼운 덮개. 모서리에서 시각 및 충돌은 벽 외경을 넘는다.
    expo={'Library':.34,'Gallery':.32,'Crypt':.46,'Vestibule':.49}[hall]
    def cap(profile,mat):
        faceblock([oval(x,y,ang,w+size,12+size,high+dz,expo,96) for size,dz in profile],mat)
    cap([(.42,-.15),(.67,.17),(.92,.42)],'Slate')
    cap([(.93,.42),(.94,.61),(.86,.7)],'Gold')
    cap([(.86,.70),(.68,.88),(.14,1.23),(-.38,1.44),(-1,1.63),(-1.95,1.85),(-3.2,1.96)],'Slate')
    if hall=='Library':
        spindle(x,y,high+1.47,27.83,9.58,7.73,18,1,.62)
        for s in (-1,1):beacon(*P(s*21.5,36),high+7.28,1.57,3.22)
    elif hall=='Crypt':
        for n in [-1,1]:spindle(*P(n*18.45,36),high+1.71,9.29,8.12,3.73,8)
        spindle(x,y,high+1.64,11.85,10.17,5.36,12,1,.76)
    elif hall=='Vestibule':
        spindle(x,y,high+1.68,17.71,9.59,5.93,12,0,.81)
        for s in [-1,1]:
            xx,yy=P(s*6.3,46.42)
            lathe(xx,yy,[(1.35,high+1.14),(1.22,high+4.28)],'Stone',24)
            beacon(xx,yy,high+4.24,1.55,3.85)
    else:
        spindle(x,y,high+1.8,17.96,9.4,4.82,16,1,.66)
    # 실내 천장에 보이는 천문 도상
    group('Roof')
    for t0 in (-1,0,1):
        r=4.51 if t0 else 6.86
        cx,cy=P(t0*(w-cut-2),36)
        for rad,th,tag,dz in [(r,.22,'Gold',.34),(r*.91,.15,'Glass',.36),(r*.75,.12,'Gold',.32)]:
            ring(cx,cy,rad,th,high-dz,tag,56)
        lathe(cx,cy,[(.08,high-1.33),(.84,high-.87),(1.08,high-.37),(1.03,high-.14)],'Glass',28)
        for j in range(8):
            k=j*pi/4
            box(*uv(cx,cy,k,r*.57,0),k,r*.84,.11,high-.34,high-.08,'Gold')

# 중앙 돔을 128각, 수직 36등분으로 바꾸고 등탑과 금선의 윤곽을 다듬는다.
body=main[main.index('# 문 상부'):main.index('    def hip(')]
body=body.replace('i*pi/20','i*pi/80').replace('range(1,10)','range(1,37)').replace("'Slate',64","'Slate',128").replace("'Gold',64","'Gold',128").replace("'Glass',16","'Glass',32")
body=body.replace("(.4,z+4.49)],'Slate',16","(3.01,z+2.66),(1.94,z+3.16),(.91,z+3.83),(.4,z+4.49)],'Slate',40")
body=body.replace("points[0]=uv(0,0,ang,21.88,3.39)","points[0]=uv(0,0,ang,21.88,3.39)")
# 중앙 벽 안쪽 기둥 및 바닥은 유지하고 바깥면을 높은 분할수의 곡면으로 잇는다.
body=body.replace('    for a,b in zip(points,points[1:]):wall(a,b,h)',"""    for a,b in zip(points,points[1:]):wall(a,b,h)
    group('Wall')
    start=asin(3.36/22.65)
    def mantle(r,z):
        return [pt(*uv(0,0,ang,r*cos(t),r*sin(t)),z) for t in (start+(pi/2-2*start)*j/36 for j in range(37))]
    def wrap(r,lo,hi,tag):
        faceblock([mantle(r,z)+mantle(22.16,z)[::-1] for z in (lo,hi)],tag)
    wrap(22.63,-13,h,'Stone')
    wrap(22.82,.06,.55,'Trim')
    wrap(22.76,.55,.77,'Gold')
    wrap(22.82,h-1.15,h-.65,'Trim')
    wrap(22.89,h-.65,h-.39,'Gold')
    # 네 개 이음부의 머리 위 단차를 채운다.
    for s in (-1,1):
        box(*uv(0,0,ang,22.91,3.54*s),ang,2.18,1.04,9.97,13,'Stone')
    box(*uv(0,0,ang,23.15,0),ang,2.63,8.38,12.98,13.47,'Slate')""")
exec(body+'    outer_wing()\n')

# 마당 외곽을 놓치지 않는 연속된 두께의 배럴 볼트. 벽 단면과 동일한 지점을 공유한다.
def passage_roof():
    group('Roof')
    dmax=points[-1][0]
    curve=[(23.56,-3,3)]+points+[(dmax+.54,-3,3)]
    height0=h-.084
    rise={'North':5.2,'South':2.97,'East':3.82,'West':4.24}[hall]
    n=30
    half={'North':3,'West':2,'East':5,'South':1}[hall]
    glass_from,glass_to=3,len(curve)-4
    glass_edge=sin(pi*half/n)
    glass_rows=curve[glass_from:glass_to+1]
    glass_width=glass_edge*sum((r-l)*.5+1.27 for _,l,r in glass_rows)/len(glass_rows)
    straight_glass=hall in ('North','West')

    def coord(row,k,off):
        d,l,r=row
        a=pi*k/n
        span=(r-l)*.5
        f=max(0,min(1,(d-25)/8,(dmax-1-d)/8))
        arc=1.42+rise*sin(pi*.5*f)
        crown=sin(a)
        if hall=='North':
            crown=.69*crown+.31*crown**2.7
        elif hall=='West':
            crown=crown*(1-.14*f*cos(4*a))
        elif hall=='South':
            crown=crown**.71
        across=-cos(a)
        transverse=(r+l)/2+(span+1.27)*across
        if straight_glass:
            # 출입축을 따라 유리 폭을 유지하고 양쪽 곡면은 기존 처마까지 잇는다.
            width=glass_width
            if d<glass_rows[0][0] or d>glass_rows[-1][0]:
                width=min(width,(min(-l,r)+1.27)*glass_edge)
            edge=l-1.27 if across<0 else r+1.27
            t=abs(across)
            if t<=glass_edge:
                transverse=copysign(width*t/glass_edge,across)
            else:
                inner=copysign(width,across)
                transverse=inner+(edge-inner)*(t-glass_edge)/(1-glass_edge)
        return pt(*on(transverse,d),height0+off+arc*crown)
    # 타일간 접합부를 공유하는 1개 폐곡면, 내부 아치에도 후면 삼각형 별도 구성
    rows=[]
    for p in curve:
        row=[coord(p,j,.52) for j in range(n+1)]+[coord(p,j,0) for j in reversed(range(n+1))]
        rows.append(row)
    faceblock(rows,'Slate')
    v,f,m=batch
    start=len(m)-len(rows[0])*(len(rows)-1)
    for i in range(len(rows)-1):
        for j in range(n):
            idx=start+i*len(rows[0])
            tag='Slate'
            if abs(j+.5-n/2)<half and glass_from<=i<glass_to:tag='Glass'
            if j in [0,n-1]:tag='Gold'
            m[idx+j]=m[idx+2*n-j]=tag
    # 유리 단판을 내외부 공용 새시와 세로 살로 나누고, 넓은 쪽은 중간 가로살을 더한다.
    def rail(draw,mat):
        faceblock([[tuple(p+side*w+Vector((0,0,dz))) for w,dz in ((-r,-.109),(r,-.109),(r,.68),(-r,.68))] for p,side,r in draw],mat)
    for j in range(-half,half+1):
        k=n//2+j
        if j%2!=0 and abs(j)!=half:continue
        draw=[]
        for i in range(glass_from,glass_to+1):
            p=Vector(coord(curve[i],k,0))
            draw.append((p,Vector(pt(*on(1,0),0)),.126 if j==0 else .092))
        rail(draw,'Iron')
    for i in range(glass_from,glass_to):
        pitch=curve[i+1][0]-curve[i][0]
        steps=max(1,round(pitch/2.37))
        for sub in range(steps+int(i==glass_to-1)):
            draw=[]
            for k in range(n//2-half,n//2+half+1):
                p=Vector(coord(curve[i],k,0)).lerp(Vector(coord(curve[i+1],k,0)),sub/steps)
                draw.append((p,Vector(pt(*on(0,1),0)),.112 if sub==0 else .074))
            rail(draw,'Iron')
    row=min(range(glass_from,glass_to+1),key=lambda i:abs(curve[i][0]-mid))
    # 중앙 장식은 처마곡의 정점에 둔다.
    px,py,z=coord(curve[row],n//2,0)
    x,y=-px,-py
    size=.93 if hall=='South' else 1.45
    for r,offset,tag in [(size,.75,'Gold'),(.81*size,.82,'Iron'),(.45*size,.885,'Gold'),(.27*size,.93,'Glass')]:
        slab([uv(x,y,ang,u,v) for u,v in [(r,0),(0,r*1.4),(-r,0),(0,-r*1.4)]],z-offset+.46,z+offset,tag)
    # 종단 아치 아래가 벽과 뜨지 않게 좌우 좁은 입구를 막는다.
    for edge,side in ((curve[0],1),(curve[-1],-1)):
        cap=[]
        for dd in (0,.29*side):
            c=(edge[0]+dd,-3,3)
            cap.append([coord(c,j,.15) for j in range(n+1)]+[pt(*on(x,c[0]),6.024) for x in (4.27,-4.27)])
        faceblock(cap,'Stone')
    # 사선으로 넓어질 때에도 처마를 통해 하늘이 보이지 않도록 장식 보와 별도로 벽 위를 봉합한다.
    for s in (-1,1):
        def contour(u):
            return [on((l if s<0 else r)+s*u,d) for d,l,r in curve]
        slab(contour(.02)+contour(1.29)[::-1],h-.105,h+.88,'Slate')
        slab(contour(.21)+contour(1.37)[::-1],h+.72,h+.87,'Gold')
        for p,a in enumerate(curve):
            if p<3 or p>len(curve)-4:continue
            d,l,r=a
            x=(l if s<0 else r)+s*.47
            if hall=='North' and d in (39,45):
                beacon(*on(x,d),h+.86,1.18,3.6)
            if hall=='West' and d in (40,47):
                loft(x,d,[(.93,h+.81),(.72,h+2.49)],'Stone',20)
                beacon(*on(x,d),h+2.36,.96,1.68)
        for j in (n*.5+s*half,n*.5+s*9):
            rr=[]
            for p in curve:
                rr.append([coord(p,j+u,dz) for u,dz in ((-.077,-.07),(.077,-.07),(.077,.59),(-.077,.59))])
            faceblock(rr,'Gold')
    for j in range(2,len(curve)-2):
        p=curve[j]
        if j%2==0 and j not in (2,len(curve)-3):continue
        rows=[]
        for k in range(n+1):
            rows.append([tuple(Vector(coord(p,k,dz))+Vector(pt(*on(0,off),0))) for off,dz in ((-.105,-.095),(.105,-.095),(.105,.66),(-.105,.66))])
        faceblock(rows,'Gold')
    # 마당의 천장 중앙에서 보이는 저광량 채광등
    for dp in [-4,4]:
        pos=min(curve,key=lambda p:abs(p[0]-mid-dp))
        px,py,base=coord(pos,n*.5,0)
        x,y=-px,-py
        lathe(x,y,[(.12,base-1.28),(1.14,base-.66),(1.19,base-.22)],'Glass',24)
        lathe(x,y,[(1.25,base-.26),(1.25,base-.095),(.23,base+.113)],'Gold',24)
        ring(x,y,1.92,.082,base-.12,'Gold',48)

walk=walk[:walk.index("            if hall=='North':")]+walk[walk.index('            # 실내 방향'):]
walk=walk[:walk.index('        for s in (-1,1):\n            for d in [31')]+walk[walk.index('    else:\n        x,y=on(0,mid)'):]
walk=walk[:walk.index('        for e in (0,-1):')]+"""        for end in (0,-1):
            direction=1 if end==0 else -1
            x,y=on(side*1.93,points[end][0]+2.25*direction)
            inlay_strip(x,y,ang+pi/2,3.1,.19)
    group('Decor')
    if hall=='North':
        x,y=on(3,mid)
        inlay_band(x,y,6.1,.33,64)
        inlay_band(x,y,5.57,.11,64,material='Trim')
        compass(x,y,4.35,ang)
    elif hall=='West':
        for offset in (-9,2):
            x,y=on(offset,mid)
            inlay_band(x,y,3.85,.28,8,ang+pi/8)
            compass(x,y,2.8,ang)
    elif hall=='East':
        x,y=on(0,mid)
        inlay_band(x,y,4.65,.28,48)
        compass(x,y,3.6,ang)
    else:
        # 연결로는 한가운데를 비우고 양쪽 판석에만 짧은 띠를 둔다.
        for side in (-1,1):
            for distance in (mid-2.1,mid+2.1):
                x,y=on(side*4.25,distance)
                inlay_strip(x,y,ang+pi/2,3.6,.31)
    passage_roof()
"""
exec(walk)
# 기존 형상의 재질 인덱스와 피벗을 유지해 프리팹에서 교체하기 쉽게 한다.
scene=bpy.data.scenes.new('SealVaults_Assembly')
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
make=src[src.index('def make_object('):src.index('result={}\nfor k in')]
make=make.replace("ids=list(dict.fromkeys(slots))","ids=list(dict.fromkeys(globals()['slots'].get(name,[])+slots))")
make=make.replace("    count=sum(not e.is_manifold for e in bm.edges)", """    # 바닥 상감의 외곽만 열린 면으로 허용한다.
    count=sum(not e.is_manifold and not (name.startswith('Decor_') and e.is_boundary
              and all(abs(v.co.z-inlay_height)<1e-6 for v in e.verts)) for e in bm.edges)
    if name.startswith('Decor_'):
        for face in bm.faces:
            if face.normal.z<0 and all(abs(v.co.z-inlay_height)<1e-6 for v in face.verts):
                face.normal_flip()""")
make=make.replace('    bm.to_mesh(mesh)',"""    # 재질 경계와 큰 꺾임은 남기고 돔, 원주와 보강벽의 음영을 연속화한다.
    for face in bm.faces:face.smooth=True
    for e in bm.edges:
        e.smooth=e.is_manifold and e.calc_face_angle(0.0)<.582 and e.link_faces[0].material_index==e.link_faces[1].material_index
    bm.to_mesh(mesh)""")
make=make.replace("    bmesh.ops.triangulate(bm", """    cylinder=sides[id(data)]
    for f in bm.faces:
        if ids[f.material_index]=='BannerCloth':
            for lp in f.loops:
                lp[uvs].uv=cloth_uv[id(data)][lp.vert.index]
            continue
        if abs(f.normal.z)>.97:continue
        wrap=[cylinder.get(l.vert.index) for l in f.loops]
        if None in wrap:continue
        seam=max(a for a,r in wrap)-min(a for a,r in wrap)>.5
        for lp,(a,r) in zip(f.loops,wrap):
            lp[uvs].uv=((a+int(seam and a<.5))*r,lp.vert.co.z/3.5)
    bmesh.ops.triangulate(bm""")
# 같은 이름의 기존 작업본을 일시 구분하고 FBX 필드가 정해진 뒤 복원한다.
reserved=[]
for container in (bpy.data.objects,bpy.data.meshes):
    for key in parts:
        target=container.get(key)
        if target:
            reserved.append((target,key))
            target.name='Previous_'+key
try:
    exec(make)
    for key,o in objs.items():
        assert o.name==key and o.data.name==key,(key,o.name,o.data.name)
    cloth_export=os.getenv('UPLAY_SEAL_BANNER_EXPORT')
    banners=[o for o in objs.values() if cloth.name in o.data.materials]
    if cloth_export:
        DEST=Path(cloth_export)
        print(export('SealVaultBannerDecor',banners))
    else:
        if vault_export:
            DEST=Path(vault_export)
        result={}
        for ispass,name in ((False,'SealVaultHalls'),(True,'SealVaultPassages')):
            chosen=[o for k,o in objs.items() if (k.split('_')[-1] in paths)==ispass]
            result[name]=export(name,chosen)
        if not vault_export:
            bpy.data.libraries.write(str(ROOT/'SealVaults.blend'),{scene},path_remap='RELATIVE_ALL',compress=True)
            report={**result,'objects':{k:dict(triangles=len(o.data.polygons),materials=[m.name for m in o.data.materials],uv=len(o.data.uv_layers.active.data),original_slots=slots.get(k,[])) for k,o in objs.items()}}
            (ROOT/'Meshes.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
            print(export('SealVaultBannerDecor',banners))
finally:
    for o in scene.objects:
        o.name='Vault_'+o.name
        o.data.name='Vault_'+o.data.name
    for o,key in reserved:o.name=key

