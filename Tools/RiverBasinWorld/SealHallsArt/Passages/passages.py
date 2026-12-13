"""기존 봉인전의 석재 표현과 내보내기 설정을 공유한다."""
from pathlib import Path
import bpy,json,math,collections,bmesh
from math import sin,cos,pi,hypot,atan2,tau
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).parent
DEST=ROOT
source=(ROOT.parent/'build.py').read_text(encoding='utf-8')
scene=bpy.data.scenes.new('SealPassages_Workshop')
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
material_names=['SH_'+s for s in ('Stone','Floor','Trim','Slate','Gold','Iron','Glass','Banner')]
if not all(bpy.data.materials.get(n) for n in material_names):
    with bpy.data.libraries.load(str(ROOT.parent/'SealHalls.blend')) as (src,dst):
        dst.materials=[n for n in material_names if not bpy.data.materials.get(n)]
mats={n[3:]:bpy.data.materials[n] for n in material_names}
for mat in mats.values():
    for node in mat.node_tree.nodes:
        if node.type=='TEX_IMAGE':
            assert Path(bpy.path.abspath(node.image.filepath)).exists(), node.image.filepath
exec(source[source.index('# 평면 좌표'):source.index('def turret(')],globals())
# 회랑 깊이, 좌우 경계. 들쑥날쑥한 입구, 별도의 격납 공간, 서로 다른 마당 폭과 시야를 잡는다.
paths={
    'North':(0,7.8,[(24,-3,3),(27,-3,3),(29,-5,3),(32,-8.6,14.6),(37,-8.6,14.6),(39,-10.7,16.7),(45,-10.7,16.7),(47,-8.6,14.6),(52,-8.6,14.6),(55,-3,6),(57,-3,3),(60,-3,3)]),
    'West':(pi/2,6.8,[(24,-3,3),(27,-3,3),(29,-6.4,3),(32,-15.7,8.7),(38,-15.7,8.7),(40,-18.6,8.7),(47,-18.6,8.7),(49,-15.7,11.6),(54,-15.7,11.6),(56,-15.7,8.7),(59,-3,6),(61,-3,3),(64,-3,3)]),
    'East':(-pi/2,6.2,[(24,-3,3),(27,-3,3),(31,-8.4,8.4),(34,-8.4,8.4),(37,-10.2,10.2),(40,-10.9,10.9),(43,-10.2,10.2),(46,-8.4,8.4),(49,-8.4,8.4),(53,-3,3),(56,-3,3)]),
    'South':(pi,6.5,[(24,-3,3),(27,-3,3),(30,-7.9,7.9),(34,-7.9,7.9),(35,-10.8,10.8),(41,-10.8,10.8),(42,-7.9,7.9),(46,-7.9,7.9),(49,-3,3),(52,-3,3)])}
def on(t,d):return uv(0,0,ang,t,d)
def loft(x,y,path,mat,n=8):lathe(*on(x,y),path,mat,n)
def bands(points,mat,base,top):
    slab([on(*v) for v in points],base,top,mat)
def line(a,b,r,z,m):
    x,y=on(*a)
    i,j=on(*b)
    box((x+i)/2,(y+j)/2,atan2(j-y,i-x),hypot(j-y,i-x),r,-.03,z,m)
for hall,(ang,h,points) in paths.items():
    group('Floor')
    # 맨 바깥으로 꺾인 모서리도 줄눈을 공유한다.
    left=[(l-1,d) for d,l,r in points]
    right=[(r+1,d) for d,l,r in points]
    bands(right+left[::-1],'Floor',-22,0)
    length=points[-1][0]
    mid=(24+length)*.5
    for side in (-1,1):
        raw=[(l if side<0 else r,d) for d,l,r in points]
        def profile(inner,outer):
            # 끝단의 6m 유효 폭을 줄이지 않게 출입구에서는 코니스를 접는다.
            def path(offset):
                return [(x+side*(offset if abs(x)>3.01 else max(0,min(1,offset))),d) for x,d in raw]
            return path(inner)+path(outer)[::-1]
        group('Wall')
        bands(profile(0,1),'Stone',0,h)
        group('Decor')
        for inn,out,b,t,m in [(-.21,1.14,.02,.48,'Trim'),(-.14,1.08,.48,.7,'Slate'),(-.15,1.09,.70,.77,'Gold'),(-.13,1.11,h-.86,h-.62,'Iron'),(-.18,1.11,h-.62,h-.52,'Gold'),(-.23,1.22,h-.52,h-.09,'Trim'),(-.29,1.27,h-.09,h+.2,'Slate')]:
            bands(profile(inn,out),m,b,t)
        for i,(x,d) in enumerate(raw):
            if i in [0,len(raw)-1]:continue
            if abs(x)==3:
                # 좁은 목의 등잔은 벽 위에서 떨어지는 빛으로 길을 표시한다.
                loft(x+.5*side,d,[(.48,h+.2),(.45,h+.43),(.33,h+.57)],'Trim')
                loft(x+.5*side,d,[(.23,h+.57),(.23,h+1.27),(.02,h+1.45)],'Glass')
                continue
            center=x+.45*side
            group('Wall')
            column(*on(center,d),h+.34,.81)
            group('Decor')
            if hall=='North':
                tall=3.4 if d in (39,45) else 1.9
                loft(center,d,[(.76,h+.34),(.77,h+.57),(.25,h+tall)],'Slate')
                loft(center,d,[(.23,h+tall),(.30,h+tall+.24),(.02,h+tall+1.05)],'Gold')
            elif hall=='West':
                loft(center,d,[(.79,h+.34),(.82,h+.54),(.28,h+1.1)],'Gold',6)
                loft(center,d,[(.28,h+1.1),(.34,h+1.65),(.05,h+2.6)],'Glass',6)
            elif hall=='South':
                box(*on(center,d),ang,1.16,1.21,h+.34,h+1.62,'Stone')
                box(*on(center,d),ang,1.3,1.32,h+1.62,h+1.82,'Slate')
            else:
                loft(center,d,[(.69,h+.34),(.71,h+.52),(.08,h+1.08)],'Gold')
            # 실내 방향 돌출 등잔
            if d in (32,52,34,46,39,45,38,49,37,43):
                k=x-.51*side
                loft(k,d,[(.1,2.15),(.37,2.49),(.33,2.58)],'Gold')
                loft(k,d,[(.29,2.58),(.29,3.22),(.11,3.39)],'Glass')
                loft(k,d,[(.40,3.22),(.03,3.76)],'Iron')
                box(*on(x-.25*side,d),ang,.59,.21,2.04,3.34,'Iron')
        # 청색 깃발은 입구 반대편에서 보이는 전투 마당의 외벽에 드리운다.
        for a,b in zip(raw,raw[1:]):
            if b[1]-a[1]<4.9 or a[0]!=b[0]:continue
            x=a[0]
            d=(a[1]+b[1])/2
            for k in (x-.19*side,x+1.18*side):
                strip(*on(k,d),ang+pi/2,[(-.94,h-1),(-.94,2.34),(0,1.73),(.94,2.34),(.94,h-1)],-.055,.055,'Banner')
                box(*on(k,d),ang,.23,2.32,h-1,h-.84,'Gold')
                strip(*on(k,d),ang+pi/2,[(0,2.4),(.57,3.58),(0,h-1.19),(-.57,3.58)],-.072,.072,'Gold')
                strip(*on(k,d),ang+pi/2,[(0,2.95),(.28,3.58),(0,h-1.84),(-.28,3.58)],-.097,.097,'Glass')
        for e in (0,-1):
            stop=points[e][0]
            direction=1 if e==0 else -1
            for m,w,z in [('Slate',.49,.005),('Gold',.08,.008)]:
                line((side*1.93,stop),(side*1.93,stop+5.75*direction),w,z,m)
    # 방마다 다른 포석과 봉인 문양
    group('Decor')
    if hall=='North':
        x,y=on(3,mid)
        for r,t,m in [(7.9,.24,'Slate'),(7.37,.07,'Gold'),(5.2,.16,'Gold')]:ring(x,y,r,t,.006,m)
        rose(x,y,4.4,12,.009)
        for i in range(12):
            a=tau*i/12
            lathe(*uv(x,y,a,6.34,0),[(.28,-.03),(.28,.008)],'Gold',6)
    elif hall=='West':
        for offset in (-9,2):
            x,y=on(offset,mid)
            ring(x,y,4.65,.26,.006,'Slate',8, ) 
            ring(x,y,4.18,.095,.008,'Gold',8)
            rose(x,y,3.53,8,.009)
        for s in (-1,1):
            for dx in (0,1.35):
                line((-11,mid+s*(7+dx)),(-3.5,mid+s*(5+dx)),.17,.007,'Gold' if dx else 'Slate')
                line((-3.5,mid+s*(5+dx)),(4,mid+s*(7+dx)),.17,.007,'Gold' if dx else 'Slate')
    elif hall=='South':
        for s in (-1,1):
            for d in (34,38,42):
                line((s*5,d-1),(0,d+1),.47,.006,'Slate')
                line((s*5,d-.66),(0,d+1.34),.09,.008,'Gold')
        for s in (-1,1):
            for d in [31,32.7,43.4,45.1]:
                box(*on(8.4*s,d),ang,1.03,1,h+.2,h+1.4,'Stone')
                box(*on(8.4*s,d),ang,1.11,1.06,h+1.4,h+1.53,'Trim')
    else:
        x,y=on(0,mid)
        for i in range(5):
            ring(x,y,1.4+i*1.47,.071 if i%2 else .22,.006,'Gold' if i%2 else 'Slate')
        for i in range(4):
            a=pi*i*.5
            slab([uv(x,y,a,u,v) for u,v in [(4.6,0),(6.25,-.46),(5.87,0),(6.25,.46)]],-.011,.009,'Gold')
exec(source[source.index('def make_object('):source.index('result={}\nfor k in')],globals())
result=export('SealPassages',list(objs.values()))
bpy.data.libraries.write(str(ROOT/'SealPassages.blend'),{scene},path_remap='RELATIVE_ALL',compress=True)

