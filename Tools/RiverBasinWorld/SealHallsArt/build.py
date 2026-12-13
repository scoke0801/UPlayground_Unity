"""Blender MCP용 네 수호전과 원형 봉인의 홀. 한 단위는 1m다."""
import bpy, bmesh, math, json
from math import sin,cos,pi,hypot,atan2,tau
from mathutils import Vector
from pathlib import Path
import collections
ROOT=Path(__file__).parent
DEST=ROOT/'Export'
COLORS=dict(Stone='d4cbb9',Floor='e9ddca',Trim='ecdec4',Slate='4b6176',Gold='c29546',Iron='303749',Glass='66d4de',Banner='163363')
mats={}
textures={}
scene=bpy.data.scenes.new('SealHalls_Workshop')
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
for kind in ['Color','Normal','Height','Roughness']:
    tex=bpy.data.images.load(str(DEST/('Ashlar_'+kind+'.png')),check_existing=False)
    if kind!='Color':
        tex.colorspace_settings.name='Non-Color'
    textures[kind]=tex
for key,rgb in COLORS.items():
    mat=bpy.data.materials.new('SH_'+key)
    col=[(x/255)**2.2 for x in bytes.fromhex(rgb)]+[1]
    mat.diffuse_color=col
    mat.metallic={'Gold':.72,'Iron':.6}.get(key,0)
    mat.roughness=.32 if mat.metallic else .69
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    link=mat.node_tree.links.new
    bs=nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=col
    bs.inputs['Metallic'].default_value=mat.metallic
    bs.inputs['Roughness'].default_value=mat.roughness
    if key=='Glass':
        bs.inputs['Emission Color'].default_value=col
        bs.inputs['Emission Strength'].default_value=1.6
    if key in ('Stone','Floor','Trim','Slate'):
        def node(t,x,y):
            n=nodes.new('ShaderNode'+t)
            n.location=(x,y)
            return n
        imgs={}
        for i,(tag,img) in enumerate(textures.items()):
            n=node('TexImage',-1300,580-320*i)
            n.image=img
            imgs[tag]=n.outputs[0]
        mix=node('MixRGB',-700,470)
        mix.blend_type='MULTIPLY'
        mix.inputs[0].default_value=1
        mix.inputs[2].default_value=col
        link(imgs['Color'],mix.inputs[1])
        link(mix.outputs[0],bs.inputs['Base Color'])
        link(imgs['Roughness'],bs.inputs['Roughness'])
        norm=node('NormalMap',-900,180)
        link(imgs['Normal'],norm.inputs['Color'])
        bump=node('Bump',-550,120)
        bump.inputs['Distance'].default_value=.011
        bump.inputs['Strength'].default_value=.37
        link(norm.outputs[0],bump.inputs['Normal'])
        link(imgs['Height'],bump.inputs['Height'])
        link(bump.outputs[0],bs.inputs['Normal'])
    mats[key]=mat

# 평면 좌표는 동, 북 순. FBX의 -Z 전방, Y 위쪽과 Unity의 좌우 반전을 반영한다.
def pt(x,y,z): return (-x,-y,z)
parts=collections.defaultdict(lambda:[[],[],[]])
def group(prefix):
    global batch
    batch=parts[prefix+'_'+hall]
def faceblock(rows,mat,cap=True):
    v,f,m=batch
    start=len(v)
    n=len(rows[0])
    before=len(f)
    for row in rows: v.extend(row)
    if cap:
        f.append(tuple(reversed(range(start,start+n))))
        end=len(v)-n
        f.append(tuple(range(end,end+n)))
    for j in range(len(rows)-1):
        for i in range(n):
            a=start+n*j+i
            b=start+n*j+(i+1)%n
            f.append((a,b,b+n,a+n))
    m.extend([mat]*(len(f)-before))
def slab(poly,b,t,m):
    faceblock([[pt(x,y,z) for x,y in poly] for z in (b,t)],m)
def uv(x,y,angle,a,b):
    return (x+cos(angle)*a-sin(angle)*b,y+sin(angle)*a+cos(angle)*b)
def box(x,y,ang,l,w,b,t,m):
    slab([uv(x,y,ang,i*l/2,j*w/2) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],b,t,m)
def roundpoly(x,y,r,n,ang=0):
    return [(x+r*cos(i*tau/n+ang),y+r*sin(i*tau/n+ang)) for i in range(n)]
def lathe(x,y,profile,mat,n=12,ang=0):
    faceblock([[pt(a,b,z) for a,b in roundpoly(x,y,r,n,ang)] for r,z in profile],mat)
def strip(x,y,ang,profile,start,end,m):
    faceblock([[pt(*uv(x,y,ang,a,off),z) for a,z in profile] for off in (end,start)],m)
def ring(x,y,r,w,z,m,n=64):
    rows=[]
    for i in range(n):
        a=tau*i/n
        rows.append([pt(x+cos(a)*d,y+sin(a)*d,h) for d,h in ((r-w,z-.03),(r,z-.03),(r,z),(r-w,z))])
    v,f,ms=batch
    start=len(v)
    for row in rows:v.extend(row)
    for i in range(n):
        for j in range(4):
            a=start+4*i
            b=start+4*((i+1)%n)
            f.append((a+j,b+j,b+(j+1)%4,a+(j+1)%4))
            ms.append(m)
def rose(x,y,r,n,z):
    for i in range(n):
        ang=tau*i/n
        length=r if i%2==0 else .72*r
        slab([uv(x,y,ang,a*r,b*r) for a,b in [(.11,0),(.3,-.085),(length/r,0),(.3,.085)]],z-.031,z,'Gold')
    lathe(x,y,[(.16*r,z-.03),(.16*r,z+.003)],'Glass',n)
def column(x,y,h,r=.74):
    lathe(x,y,[(r,0),(r,.32),(.87*r,.48),(.87*r,.73),(.69*r,.93),(.6*r,h-1.33),(.82*r,h-1.06),(.83*r,h-.56),(r,h-.36),(r,h)],'Trim',10)
    for w,z in ((.91,.60),(.72,.99),(.68,h-1.32),(.89,h-.8)):
        lathe(x,y,[(w*r,z-.08),(w*r,z+.08)],'Gold',10)
def turret(x,y,h,r=1.2):
    lathe(x,y,[(r,-13),(r,h-.8),(r*1.12,h-.45),(r*1.12,h)],'Stone',8)
    lathe(x,y,[(r*1.22,h),(r*1.22,h+.18),(r*.8,h+.68),(r*.13,h+3.1)],'Slate',8)
    lathe(x,y,[(r*1.14,h-.25),(r*1.14,h-.12)],'Gold',8)
    lathe(x,y,[(.19,h+3.1),(.29,h+3.34),(.03,h+4.2)],'Gold',8)
# 문 상부 쐐기돌 장식, 좌우의 등불과 바깥쪽에 보이는 문장
def portal(x,y,ang,h,exterior):
    group('Wall')
    box(x,y,ang,6,1.0,6,h,'Stone')
    for side in [-1,1]:
        group('Decor')
        for s in [-1,1]:
            p=uv(x,y,ang,s*3.56,.54*side)
            column(*p,6.18,.55)
            a,b=uv(x,y,ang,s*4.85,.77*side)
            lathe(a,b,[(.1,2.23),(.38,2.6),(.33,2.74)],'Iron',8)
            lathe(a,b,[(.3,2.74),(.3,3.29),(.125,3.55)],'Glass',8)
            lathe(a,b,[(.37,3.29),(.03,3.84)],'Gold',8)
            box(*uv(x,y,ang,s*4.85,.54*side),ang,.21,.29,2.05,3.54,'Iron')
        for j in range(15):
            outer=3.72 if j!=7 else 4.07
            start=pi*j/15+.003
            end=pi*(j+1)/15-.003
            seg=[(r*cos(t),6+.60*r*sin(t)) for t,r in [(start,3.01),(start,outer),(end,outer),(end,3.01)]]
            strip(x,y,ang,seg,*sorted((.5*side,(1.11 if j==7 else .89)*side)),'Gold' if j==7 else 'Trim')
        strip(x,y,ang,[(-3,6),(3,6)]+[(3*cos(j*pi/15),6+1.79*sin(j*pi/15)) for j in range(1,15)],*sorted((.5*side,.54*side)),'Banner')
        for j in range(-3,4):
            strip(x,y,ang,[(j*.7-.05,6),(j*.7+.05,6),(.04,7.69),(-.04,7.69)],*sorted((.54*side,.56*side)),'Gold')
        if exterior:
            for sx in [-7,7]:
                p=uv(x,y,ang,sx,.63*side)
                strip(*p,ang,[(-.92,h-1),(-.92,3.25),(0,2.48),(.92,3.25),(.92,h-1)],-.048,.048,'Banner')
                strip(*p,ang,[(0,3.43),(.59,5.32),(0,6.75),(-.59,5.32)],-.075,.075,'Gold')
                strip(*p,ang,[(0,4.24),(.31,5.32),(0,6.1),(-.31,5.32)],-.095,.095,'Glass')
                box(*p,ang,2.5,.18,h-1,h-.86,'Gold')
def wall(a,b,height):
    dx,dy=b[0]-a[0],b[1]-a[1]
    ang=atan2(dy,dx)
    x,y=(a[0]+b[0])/2,(a[1]+b[1])/2
    length=hypot(dx,dy)
    group('Wall')
    box(x,y,ang,length,1,0,height,'Stone')
    group('Decor')
    for width,base,top,m in [(1.35,.035,.54,'Trim'),(1.2,.54,.75,'Slate'),(1.18,.75,.84,'Gold'),(1.13,height-1.05,height-.91,'Gold'),(1.29,height-.9,height-.45,'Trim'),(1.46,height-.45,height,'Slate')]:
        box(x,y,ang,length,width,base,top,m)
    for i in range(int(length/6)):
        center=(i-(int(length/6)-1)/2)*6
        for sign in (-1,1):column(*uv(x,y,ang,center,.52*sign),height-1.08,.69)

# 중앙 대홀. 평면과 통로가 맞닿도록 네 축단만 6m로 자른다.
hall='Sanctum'
rad=22
h=13
arc=[]
for q in range(4):
    ang=q*pi/2
    points=[uv(0,0,ang,22,3)]+[uv(0,0,ang,22*cos(a*pi/16),22*sin(a*pi/16)) for a in range(1,8)]+[uv(0,0,ang,3,22)]
    arc.extend(points)
    # 연결 벽의 끝 단면을 안쪽으로 물려 장식 띠가 문 너비를 잠식하지 않게 한다.
    points[0]=uv(0,0,ang,21.88,3.39)
    points[-1]=uv(0,0,ang,3.39,21.88)
    for a,b in zip(points,points[1:]):wall(a,b,h)
    for a,b in points[1:-1:2]:
        group('Wall')
        column(a*.935,b*.935,h,1.06)
        group('Decor')
        # 봉인 기둥 내측 청록 보석
        t=atan2(b,a)-pi/2
        pos=uv(0,0,t,0,19.94)
        strip(*pos,t,[(0,3.1),(-.42,4.5),(0,6.7),(.42,4.5)],-.13,.12,'Gold')
        strip(*pos,t,[(0,3.57),(-.21,4.59),(0,6.07),(.21,4.59)],-.19,.08,'Glass')
    group('Floor')
    box(*uv(0,0,ang,23,0),ang,2,7,-13,0,'Floor')
    group('Wall')
    for s in (-1,1):
        box(*uv(0,0,ang,22.975,s*3.5),ang,2.05,1,0,10,'Stone')
    box(*uv(0,0,ang,22.985,0),ang,2.03,6,6,h,'Stone')
    group('Decor')
    # 중문 빗장 자리에서 보이는 테두리
    for s in (-1,1):
        column(*uv(0,0,ang,21.37,s*3.7),6.32,.67)
    for base,top,l,m in [(6,6.28,7.85,'Gold'),(6.28,6.71,8.35,'Trim'),(6.71,6.84,8.62,'Gold')]:
        box(*uv(0,0,ang,21.63,0),ang,1.4,l,base,top,m)
    for j in range(-2,3):
        x,y=uv(0,0,ang,21.66,j*1.52)
        strip(x,y,ang+pi/2,[(0,6.81),(.6,8.5),(0,10.3),(-.6,8.5)],-.42,.54,'Gold' if j==0 else 'Banner')
group('Floor')
slab(arc,-13,0,'Floor')
group('Decor')
for r,w,z,m in [(19.2,1.2,.005,'Slate'),(19,.12,.008,'Gold'),(18.29,.095,.008,'Gold'),(16.9,.08,.005,'Gold'),(7,.3,.005,'Slate'),(6.82,.08,.008,'Gold'),(5.81,.09,.006,'Gold'),(2.94,.035,.005,'Gold')]:
    ring(0,0,r,w,z,m,96)
rose(0,0,5.1,16,.011)
for i in range(24):
    a=i*tau/24
    slab([uv(0,0,a,u,v) for u,v in [(16,0),(17.33,.3),(18,0),(17.33,-.3)]],-.025,.012,'Gold')
for i in range(3):
    a=i*tau/3
    box(*uv(0,0,a,12.38,0),a,10,.32,-.025,.005,'Slate')
    box(*uv(0,0,a,12.38,0),a,10,.105,-.02,.009,'Gold')
    ring(*uv(0,0,a,12.38,0),1.34,.14,.01,'Gold',40)
group('Roof')
# 두꺼운 곡면 천장과 방사 리브, 중앙 채광 랜턴
def canopy(x,y,path,m,n=48):
    v,f,ms=batch
    base=len(v)
    for r,z in path:v.extend([pt(a,b,z) for a,b in roundpoly(x,y,r,n)])
    for i in range(len(path)):
        for j in range(n):
            a=base+i*n
            b=base+((i+1)%len(path))*n
            f.append((a+j,a+(j+1)%n,b+(j+1)%n,b+j))
            ms.append(m)
path=[(22.79,h),(22.79,h+.55),(21.42,h+1.28)]+[(21.42*cos(i*pi/20),h+1.28+11*sin(i*pi/20)) for i in range(1,10)]
canopy(0,0,path+[(r-.44,z-.44) for r,z in reversed(path[2:])]+[(21.07,h)],'Slate',64)
for i in range(16):
    strip(0,0,i*tau/16,[(r+.12,z+.12) for r,z in path[2:]]+[(r-.52,z-.52) for r,z in reversed(path[2:])],-.14,.14,'Gold')
for r,z in (path[1],path[3],path[-1]):
    canopy(0,0,[(r+.08,z-.16),(r+.08,z+.16),(r-.81,z+.16),(r-.81,z-.16)],'Gold',64)
z=path[-1][1]
lathe(0,0,[(3.25,z-.22),(3.25,z+1.75)],'Glass',16)
for i in range(16):
    lathe(*uv(0,0,i*pi/8,3.24,0),[(.17,z),(.17,z+1.84)],'Gold',8)
lathe(0,0,[(3.8,z+1.75),(3.8,z+2.05),(.4,z+4.49)],'Slate',16)
lathe(0,0,[(.4,z+4.49),(.65,z+4.96),(.07,z+7.58)],'Gold',12)
# 북쪽 서고, 남쪽 요새, 서쪽 전실, 동쪽 전망 회랑
for hall,ang,w,high,cut in [('Library',0,30,12,4),('Crypt',pi,30,9.6,6),('Vestibule',pi/2,20,10,6),('Gallery',-pi/2,20,9,3)]:
    def P(a,b): return uv(0,0,ang,a,b)
    group('Floor')
    poly=[(-w+cut,24),(w-cut,24),(w,24+cut),(w,48-cut),(w-cut,48),(-w+cut,48),(-w,48-cut),(-w,24+cut)]
    if hall=='Crypt':
        slab([P(*p) for p in poly],-13,-1.4,'Floor')
        slab([P(*p) for p in [(-10,24),(-10,48)]+poly[5:]+poly[:1]],-1.4,0,'Floor')
        slab([P(*p) for p in [(-6,24)]+poly[1:5]+[(-6,48)]],-1.4,0,'Floor')
        for end in [24.5,47.5]:
            box(*P(-8,end),ang,4,1,-1.4,0,'Stone')
    else:
        slab([P(*p) for p in poly],-13,0,'Floor')
    for r in (24.5,47.5):
        portal(*P(0,r),ang,high,r>46)
        for sign in [-1,1]:
            wall(P(3*sign,r),P((w-cut)*sign,r),high)
    for s in [-1,1]:
        wall(P(s*(w-cut),24.5),P(s*(w-.5),24+cut),high)
        wall(P(s*(w-.5),24+cut),P(s*(w-.5),48-cut),high)
        wall(P(s*(w-.5),48-cut),P(s*(w-cut),47.5),high)
        for i in (24+cut,48-cut):
            group('Wall')
            turret(*P(s*(w-1.32),i),high+.95,1.04)
    group('Decor')
    for side in [-1,1]:
        for span,offset,m in [(.91,8.2,'Slate'),(.085,8.49,'Gold'),(.085,7.94,'Gold')]:
            for left,right in ([(-23,-10),(-6,23)] if hall=='Crypt' else [(-w+cut+1,w-cut-1)]):
                box(*P((left+right)/2,36+offset*side),ang,right-left,span,-.03,.005 if m=='Slate' else .009,m)
    for r in (24.66,47.25):
        box(*P(0,r),ang,5.92,.21,-.028,.006,'Gold')
    for i in range(-1,2):
        x,y=P(i*(w-cut-2),36)
        ring(x,y,4.8,.26,.006,'Slate')
        ring(x,y,4.69,.063,.009,'Gold')
        ring(x,y,3.94,.072,.007,'Gold')
        rose(x,y,3.6,{'Library':12,'Crypt':8,'Vestibule':16,'Gallery':6}[hall],.011)
    group('Roof')
    def hip(spec,m):
        faceblock([[pt(*P(x*sx,36+(y-36)*sy),high+dz) for x,y in poly] for sx,sy,dz in spec],m)
    hip([(1,1,0),(1,1,.29)],'Slate')
    hip([(1,1,.29),(1,1,.42)],'Gold')
    if hall=='Library':
        hip([(1,1,.42),(.88,.32,6.68)],'Slate')
        hip([(.88,.32,6.68),(.88,.32,7.03)],'Gold')
        hip([(.87,.31,7.03),(.87,.31,8.59)],'Glass')
        hip([(.93,.37,8.59),(.79,.038,11.6)],'Slate')
        box(*P(0,36),ang,41,.98,high+11.6,high+11.86,'Gold')
        for i in range(-5,6):
            for s in [-1,1]:
                box(*P(4.27*i,36+s*3.7),ang,.27,.54,high+6.91,high+8.59,'Trim')
    elif hall=='Crypt':
        hip([(1,1,.42),(.92,.82,1.67)],'Slate')
        hip([(.92,.82,1.67),(.91,.81,2.24)],'Trim')
        for s in [-1,1]:
            for i in range(-5,6):
                box(*P(i*3.85,36+s*8.89),ang,2.46,1.05,high+2.24,high+3.63,'Stone')
        for n in range(3):
            lathe(*P((n-1)*15,36),[(5,high+2.24),(5,high+2.84),(4.35,high+3.21),(.79,high+4.9)],'Slate',8)
            lathe(*P((n-1)*15,36),[(.79,high+4.9),(.04,high+5.8)],'Gold',8)
    elif hall=='Vestibule':
        hip([(1,1,.42),(.62,.19,5.13)],'Slate')
        hip([(.62,.19,5.13),(.62,.19,5.52)],'Gold')
        hip([(.62,.19,5.52),(.55,.02,6.38)],'Slate')
        for s in [-1,1]:
            x,y=P(s*6.3,46.59)
            lathe(x,y,[(1.1,high),(.93,high+3.15)],'Stone',8)
            lathe(x,y,[(1.33,high+3.15),(.09,high+6.34)],'Slate',8)
            lathe(x,y,[(.19,high+6.34),(.04,high+7.35)],'Gold',8)
    else:
        # 170도 반원 리브로 동쪽 회랑의 채광창을 감싼다.
        for i in range(12):
            a,b=i*pi/12,(i+1)*pi/12
            corners=[(r*cos(t),high+.42+4.6*r*sin(t)/14) for t,r in [(a,13.5),(a,14),(b,14),(b,13.5)]]
            strip(*P(0,36),ang,corners,-8.65,8.65,'Glass' if 2<=i<=9 else 'Slate')
            for d in [-8.65,-4.36,0,4.36,8.65]:
                strip(*P(0,36),ang,[(u*1.01,v+.025) for u,v in corners],d-.13,d+.13,'Gold')
        for d in [-8.65,8.65]:
            strip(*P(0,36),ang,[(13.5*cos(i*pi/12),high+.42+4.45*sin(i*pi/12)) for i in range(13)],d-.07,d+.07,'Banner')

# 장치 세 종류는 중심 바닥을 피벗으로 별도 내보낸다.
hall='Gate'
group('Seal')
for i in range(-6,7):
    a=i*.46
    box(a,0,0,.128,.14,.04,6,'Iron')
    for z in [.54,2.31,4.87]:
        box(a,0,0,.18,.23,z-.123,z+.123,'Gold')
        box(a,0,0,.072,.28,z-.035,z+.035,'Iron')
    strip(a,0,0,[(-.195,.51),(0,.025),(.195,.51)],-.09,.09,'Gold')
for z in [.54,2.31,4.87,5.8]:
    box(0,0,0,6,.19,z-.083,z+.083,'Iron')
for i in range(-6,6):
    x=(i+.5)*.46
    for s in [-1,1]:
        a=5.77 if s==1 else 4.91
        b=4.91 if s==1 else 5.77
        strip(x,0,0,[(-.24,a),(-.16,a),(.24,b),(.16,b)],-.07,.07,'Gold')
for off in [-.1,.1]:
    for size,m,t in [(1,'Gold',.065),(.84,'Iron',.085),(.51,'Gold',.105),(.39,'Glass',.126)]:
        strip(0,off,0,[(0,3.15+1.12*size),(-.79*size,3.15),(0,3.15-1.12*size),(.79*size,3.15)],-t,t,m)
for hall,r in [('Portal',1.5),('Button',.7)]:
    group('Seal')
    lathe(0,0,[(r,0),(r*.96,.065),(r*.88,.079)],'Iron',48)
    ring(0,0,r*.93,r*.03,.081,'Gold',48)
    ring(0,0,r*.85,r*.17,.087,'Glass',48)
    ring(0,0,r*.695,r*.044,.091,'Gold',48)
    for j in range(12):
        a=tau*j/12
        box(*uv(0,0,a,r*.766,0),a,r*.141,r*.053,.047,.099,'Gold')
    rose(0,0,r*.6,8,.09)
    ring(0,0,r*.415,r*.026,.095,'Glass',48)

# 부채꼴 이음매가 있는 조준륜과 문장. XY 평면에 표시하도록 중심 피벗을 유지한다.
def badge(poly,thick,mat):
    strip(0,0,0,poly,-thick,thick,mat)
def cutring(r1,r2,deep,m,n=64):
    v,f,ms=batch
    start=len(v)
    for i in range(n):
        t=tau*i/n
        for r,y in ((r1,-deep),(r2,-deep),(r2,deep),(r1,deep)):
            v.append(pt(r*cos(t),y,r*sin(t)))
    for i in range(n):
        for j in range(4):
            a=start+i*4
            b=start+((i+1)%n)*4
            f.append((a+j,a+(j+1)%4,b+(j+1)%4,b+j))
            ms.append(m)
def star(rx,ry,inside,n,z,mat):
    badge([(rx*cos(k*pi/n)*(1 if k%2==0 else inside),ry*sin(k*pi/n)*(1 if k%2==0 else inside)) for k in range(2*n)],z,mat)
hall='Bridge'
group('Seal')
box(0,0,0,4,5,-.46,-.015,'Stone')
for i in range(8):
    box(-1.75+i*.5,0,0,.488,4.57,-.10,0,'Trim')
for sign in [-1,1]:
    box(0,sign*2.4,0,4,.20,-.24,0,'Gold')
    box(0,sign*2.34,0,4,.038,-.015,.002,'Iron')
hall='Moon'
group('Seal')
profile=[(.45*cos(i*pi/24),.45*sin(i*pi/24)) for i in range(12,37)]
profile+=[(.27*cos(i*pi/24),.45*sin(i*pi/24)) for i in range(35,12,-1)]
badge(profile,.053,'Gold')
badge([(x*.92-.02,z*.89) for x,z in profile],.059,'Glass')
badge([(.10,0),(.26,.057),(.30,.22),(.34,.057),(.45,0),(.34,-.057),(.30,-.22),(.26,-.057)],.063,'Gold')
hall='Star'
group('Seal')
star(.45,.45,.32,8,.054,'Gold')
star(.38,.38,.31,8,.067,'Glass')
badge(roundpoly(0,0,.085,12),.082,'Gold')
hall='Sun'
group('Seal')
star(.45,.45,.54,16,.054,'Gold')
badge(roundpoly(0,0,.23,32),.061,'Iron')
badge(roundpoly(0,0,.20,32),.068,'Glass')
hall='Ring'
group('Seal')
cutring(.66,.75,.042,'Gold')
cutring(.684,.721,.055,'Glass')
for i in range(4):
    a=i*pi/2
    badge([uv(0,0,a,u,v) for u,v in [(.75,0),(.678,.046),(.53,0),(.678,-.046)]],.072,'Gold')
hall='Shield'
group('Seal')
profile=[(0,.80),(-.7,.56),(-.68,-.13),(-.57,-.38),(-.41,-.56),(0,-.80),(.41,-.56),(.57,-.38),(.68,-.13),(.7,.56)]
for s,d,m in [(1,.092,'Iron'),(.977,.106,'Gold'),(.878,.124,'Banner'),(.784,.129,'Iron'),(.763,.134,'Banner')]:
    badge([(s*x,s*z) for x,z in profile],d,m)
for x,z in profile:
    badge(roundpoly(.925*x,.925*z,.025,8),.131,'Iron')
badge([(0,.59),(.067,.24),(.52,.21),(.29,.066),(.091,.08),(0,-.59),(-.091,.08),(-.29,.066),(-.52,.21),(-.067,.24)],.157,'Gold')
badge([(0,.286),(.102,.14),(0,-.045),(-.102,.14)],.169,'Glass')

def make_object(name,data):
    vertices,faces,slots=data
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    ids=list(dict.fromkeys(slots))
    for key in ids:mesh.materials.append(mats[key])
    mesh.polygons.foreach_set('material_index',[ids.index(k) for k in slots])
    assert not mesh.validate(verbose=True),name
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    count=sum(not e.is_manifold for e in bm.edges)
    assert count==0,(name,count)
    # 벽체는 수직 줄눈을 보존하고 곡면은 각 면의 현 길이를 기준으로 펼친다.
    bm.normal_update()
    uvs=bm.loops.layers.uv.new('StoneUV')
    for face in bm.faces:
        n=face.normal
        if abs(n.z)>.999:
            axis=Vector((1,0,0))
        else:
            axis=Vector((-n.y,n.x,0)).normalized()
        vertical=n.cross(axis).normalized()
        key=ids[face.material_index]
        scale={'Stone':3.6,'Floor':4.5,'Slate':3.2,'Trim':2.8}.get(key,2)
        for loop in face.loops:
            p=loop.vert.co
            loop[uvs].uv=(p.dot(axis)/scale,p.dot(vertical)/scale)
    bmesh.ops.triangulate(bm,faces=list(bm.faces),ngon_method='BEAUTY',quad_method='BEAUTY')
    bm.normal_update()
    bad=sum(f.calc_area()<1e-9 for f in bm.faces)
    assert not bad,(name,bad)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    return obj

objs={name:make_object(name,data) for name,data in parts.items()}
layer=scene.view_layers[0]
layer.update()
def export(name,selection):
    window=bpy.context.window
    old=window.scene
    try:
        window.scene=scene
        for ob in objs.values():
            ob.select_set(ob in selection,view_layer=layer)
        layer.objects.active=selection[0]
        ret=bpy.ops.export_scene.fbx(filepath=str(DEST/(name+'.fbx')),object_types={'MESH'},use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP',use_tspace=True)
        assert 'FINISHED' in ret,name
    finally:
        window.scene=old
    return dict(objects=len(selection),triangles=sum(len(ob.data.polygons) for ob in selection),size=(DEST/(name+'.fbx')).stat().st_size)
result={}
for k in ('Gate','Portal','Button','Moon','Star','Sun','Shield','Ring','Bridge'):
    result[k]=export('Seal'+k,[objs['Seal_'+k]])
    objs['Seal_'+k].hide_render=True
building=[o for key,o in objs.items() if not key.startswith('Seal_')]
result['Building']=export('SealHalls',building)
result['Meshes']={key:dict(dimensions=[round(v,3) for v in obj.dimensions],triangles=len(obj.data.polygons)) for key,obj in objs.items()}
(ROOT/'Audit.json').write_text(json.dumps(result,indent=2),encoding='utf8')
bpy.data.libraries.write(str(ROOT/'SealHalls.blend'),{scene},path_remap='RELATIVE_ALL',compress=True)

