"""구름층 증축 모델에 수위계·도개교를 더한다. build_cloudspire.py에서 실행한다."""

from math import cos, sin, tau
from mathutils import Vector


def slab(x1, x2, y1, y2, bottom, top, mat, far_top=None):
    """상단과 하단에 같은 경사를 주어 판석 두께를 일정하게 둔다."""
    dz = 0 if far_top is None else far_top - top
    rows = [[(x, y1, bottom+d), (x, y2, bottom+d),
             (x, y2, top+d), (x, y1, top+d)] for x,d in ((x1,0), (x2,dz))]
    face(rows[0][::-1], mat)
    face(rows[1], mat)
    for k in range(4):
        n = (k+1)%4
        face([rows[0][k], rows[0][n], rows[1][n], rows[1][k]], mat)


def spindle(start, end, radius, mat, sides=12):
    a, b = Vector(start), Vector(end)
    direction = (b-a).normalized()
    u = direction.orthogonal().normalized()*radius
    v = direction.cross(u)
    ring = [u*cos(tau*j/sides)+v*sin(tau*j/sides) for j in range(sides)]
    face([a+t for t in reversed(ring)], mat)
    face([b+t for t in ring], mat)
    for j in range(sides):
        k=(j+1)%sides
        face([a+ring[j], a+ring[k], b+ring[k], b+ring[j]],mat)


def wheel(center, radius, tube):
    x,y,z=center
    ring=[(x+radius*cos(tau*j/32),y,z+radius*sin(tau*j/32)) for j in range(32)]
    for j,p in enumerate(ring):
        spindle(p,ring[(j+1)%32],tube,3,8)
        if j%8==0:
            spindle(center,p,tube*.70,3,8)
    spindle((x,y-.12,z),(x,y+.12,z),.15,3)
    spindle((x+radius,y-.25,z),(x+radius,y+.08,z),.08,3)


def shifted_mesh(name, anchor):
    ob=finish(name)
    ob.location=anchor
    return ob


def basin(floor,x,y,z):
    # 수조 한쪽을 낮춰 조작 중에도 부표 수면과 세 개 눈금이 모두 보인다.
    band(2.30,2.78,0,tau,0,.26,1,48)
    band(2.39,2.62,0,tau,.26,.70,0,48)
    band(2.39,2.62,.15,3.00,.70,2.25,0,48)
    band(2.32,2.71,.15,3.00,2.22,2.42,2,48)
    # 앞쪽 개방부에는 금속 프레임이 수면을 받친다.
    for j in range(13):
        a=3.00+(tau+.15-3.00)*j/12
        ax,ay=2.53*cos(a),2.53*sin(a)
        spindle((ax,ay,.5),(ax,ay,2.33),.055,3,8)
    band(2.45,2.61,3.00,tau+.15,2.24,2.34,3,48)
    disc(2.40,.30,.10,1)
    # 눈금은 작동 높이 세 곳에 두어 색상 없이 높이로 비교할 수 있다.
    slab(-.42,.42,1.99,2.12,.30,2.92,1)
    for mark in (.64,1.32,2.00):
        slab(-.38,.38,1.90,2.00,mark-.035,mark+.035,2)
    for ax in (-1.0,1.0):
        spindle((ax,.40,.30),(ax,.40,3.5),.08,3)
    spindle((-1.20,.40,3.46),(1.20,.40,3.46),.14,3)
    slab(-.49,.49,-3.13,-2.59,.00,1.22,1)
    spindle((0,-3.04,1.28),(0,-3.43,1.28),.13,3)
    shifted_mesh(f"WaterTank_{floor}",(x,y,z))
    disc(2.36,0,.10,5)
    shifted_mesh(f"WaterSurface_{floor}",(x,y,z+.64))
    disc(.73,.12,.19,3)
    band(.51,.65,0,tau,.12,.35,2,32)
    disc(.40,.32,.13,3)
    spindle((0,0,.31),(0,0,.85),.07,3)
    shifted_mesh(f"CounterFloat_{floor}",(x,y,z+.64))
    wheel((0,0,0),.48,.058)
    shifted_mesh(f"Valve_{floor}",(x,y-3.43,z+1.28))


def lifting_arm(floor,hinge,far,z):
    # 팔의 로컬 원점은 실제 가로축 중심이다. 판석·난간·청동 트러스가 함께 돈다.
    length=far-hinge
    slab(0,length,-2.20,2.20,-.54,0,4)
    for side in (-1,1):
        y=2.15*side
        slab(.16,length-.16,y-.07,y+.07,.89,1.03,3)
        for j in range(5):
            x=.27+(length-.54)*j/4
            spindle((x,y,-.44),(x,y,.93),.085,3,8)
            if j<4:
                spindle((x,y,-.42),(x+(length-.54)/4,y,.86),.044,3,8)
    spindle((.10,-2.52,-.18),(.10,2.52,-.18),.26,3,20)
    shifted_mesh(f"BalanceArm_{floor}",(hinge,0,z))
    for label,x in (("Near",hinge-.48),("Far",far+.48)):
        slab(-.08,.08,-2.26,2.26,.38,.54,3)
        slab(-.08,.08,-2.26,2.26,.78,.94,3)
        for y in (-2.13,0,2.13):
            spindle((0,y,0),(0,y,.96),.075,3)
        shifted_mesh(f"BridgeStop{label}_{floor}",(x,0,z))


water=bpy.data.materials.new("TowerPatina")
water.diffuse_color=(.09,.27,.25,1)
materials.append(water)

# 64층 원본 석실 위에 수조와 별개의 부두 두 곳을 얹는다.
z64=1719.0
landing=z64+4.5
slab(-25,-10,-2.6,2.6,z64-.30,z64,2,landing)
slab(-10,-7.48,-2.65,2.65,landing-.76,landing,2)
slab(6.34,12.0,-3.5,3.5,z64,landing,0)
for x,y in ((-9.75,-2.2),(-9.75,2.2)):
    spindle((x,y,z64),(x,y,landing-.65),.35,1)
for side in (-1,1):
    y=side*2.49
    spindle((-25,y,z64+1.12),(-10,y,landing+1.12),.11,2)
    for j in range(6):
        x=-25+3*j
        spindle((x,y,z64+.90*j),(x,y,z64+.90*j+1.12),.085,3)
slab(11.65,12.0,-3.5,3.5,landing,landing+1.15,2)
for y in (-3.5,3.25):
    slab(6.4,12.0,y,y+.25,landing,landing+1.15,2)
finish("SealLanding_64",(9,0,landing))
lifting_arm(64,-7.5,6.4,landing)
basin(64,-20,6.5,z64)

# 65층의 마른 바닥이 윗층의 추락 회복 공간이 된다.
basin(65,-9,3.2,1743.0)
lifting_arm(66,-18.1,-4.95,1767.0)
# 상층을 올려다보면 수조에서 도개교 축으로 올라가는 사슬을 따라갈 수 있다.
for ax in (-.40,.40):
    spindle((-9+ax,3.6,1746.46),(-9+ax,3.6,1764.8),.075,3)
    spindle((-9+ax,3.6,1764.8),(-18.1+ax,0,1766.2),.075,3)
spindle((-17.72,-2.48,1766.22),(-17.72,2.48,1766.22),.29,3)
finish("UpperWorkRigging")
