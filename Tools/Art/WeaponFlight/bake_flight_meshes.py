"""무기 비행 효과의 손질 가능한 곡선 원본. 외부 패키지 없이 Unity 메시를 굽는다."""
from math import cos, pi, sin
from pathlib import Path
from struct import pack


DEST = Path(__file__).resolve().parents[3] / "Assets/03.Prefabs/FX/WeaponFlight"


class Mesh:
    def __init__(self):
        self.vertices = []
        self.indices = []

    def vertex(self, point, along, across, layer, tint=1, alpha=1):
        self.vertices.append((*point, round(255*tint), 255, 255, round(255*alpha),
                              layer + 0.002 + 0.996*along, across))
        return len(self.vertices) - 1

    def strip(self, path, width, normal, layer=0, steps=44, opacity=1):
        start = len(self.vertices)
        for i in range(steps + 1):
            t = i / steps
            p, n = path(t), normal(t)
            for side in (0, 1):
                amount = (side - 0.5) * width(t)
                self.vertex(tuple(x + amount*d for x, d in zip(p, n)), t, side, layer,
                            alpha=opacity * min(1, (1-t)*24, t*24))
            if i:
                a = start + i*2 - 2
                self.indices.extend((a, a+1, a+2, a+1, a+3, a+2))

    def crystal(self, rings, sides=5):
        # 면마다 정점을 분리해 시점이 바뀌어도 결정의 능선이 뭉개지지 않게 한다.
        for j in range(len(rings)-1):
            for i in range(sides):
                pts = []
                for ring, side in ((j,i),(j,i+1),(j+1,i),(j+1,i+1)):
                    x,y,z,rx,ry = rings[ring]
                    angle = side*2*pi/sides
                    pts.append(self.vertex((x+rx*cos(angle),y+ry*sin(angle),z),
                                           ring/(len(rings)-1), (i*0.37)%1, 2,
                                           tint=0.55+0.45*(i%3)/2))
                a,b,c,d = pts
                self.indices.extend((a,b,c,b,d,c))

    def save(self, name):
        p = DEST / (name + ".asset")
        source = (p if p.exists() else DEST / "PrismLance.asset").read_text(encoding="utf-8")
        import re
        source = re.sub(r"(?m)^  m_Name: .+$", "  m_Name: " + name, source)
        vb = b"".join(pack("<3f4B2f", *v) for v in self.vertices)
        ib = b"".join(pack("<H", i) for i in self.indices)
        assert max(self.indices) < len(self.vertices) < 65536
        for field, value in (("indexCount", len(self.indices)), ("vertexCount", len(self.vertices)),
                             ("m_VertexCount", len(self.vertices)), ("m_DataSize", len(vb)),
                             ("m_IndexBuffer", ib.hex()), ("_typelessdata", vb.hex())):
            source = re.sub(r"(?m)^(\s*" + field + r": )\S+", lambda m: m[1]+str(value), source)
        channels = [(0,0,3),(0,0,0),(0,0,0),(12,2,4),(16,0,2)] + [(0,0,0)]*9
        layout = "".join(f"    - stream: 0\n      offset: {o}\n      format: {f}\n      dimension: {d}\n"
                         for o,f,d in channels)
        source = re.sub(r"(?s)(    m_Channels:\n).*?(    m_DataSize:)", lambda m: m[1]+layout+m[2], source)
        low = [min(v[k] for v in self.vertices) for k in range(3)]
        high = [max(v[k] for v in self.vertices) for k in range(3)]
        for field, values in (("m_Center", [(a+b)/2 for a,b in zip(low,high)]),
                              ("m_Extent", [(b-a)/2+.02 for a,b in zip(low,high)])):
            bounds = ", ".join(f"{axis}: {v:.5f}" for axis,v in zip("xyz",values))
            source = re.sub(field+r": \{[^}]+\}", field+": {"+bounds+"}", source)
        p.write_text(source, encoding="utf-8")


def taper(t):
    return max(0, sin(pi*t))**0.72


def pressure_front(surface):
    # 절단면을 폭 방향으로도 휘게 해 후방·측면 시점에서 한쪽이 납작해지지 않게 한다.
    mesh = Mesh()
    length_steps, width_steps = 64, 8
    for i in range(length_steps + 1):
        t = i / length_steps
        for j in range(width_steps + 1):
            v = j / width_steps
            index = mesh.vertex(surface(t, v), t, v, 0)
            if i and j:
                back = index - width_steps - 1
                mesh.indices.extend((back-1, back, index, back-1, index, index-1))
    return mesh


def crescent():
    def surface(t, v):
        a = (t-.43)*2.86
        width = taper(t)*(1.15 + .65*t)
        wake = width*(1-v)
        return (1.48*sin(a) - .78*wake, 1.35*sin(a) + .65*t + .57*wake,
                1.53*cos(a) - .60 - 1.22*wake + .27*sin(pi*v)*taper(t))
    return pressure_front(surface)


def lash():
    def surface(t, v):
        # 꼬리는 아래로 한 번 접히고 장력이 모인 끝에서 위로 치솟는다.
        arch = sin(pi*t)
        width = taper(t)*(.42 + 1.05*t)
        wake = width*(1-v)
        return (.58*sin(4.5*t) + .50*wake + .18*arch*sin(pi*v),
                .30 - .51*sin(1.38*pi*t) + .35*t*t - .95*wake,
                -1.31 + 2.81*t - .62*wake)
    return pressure_front(surface)


def cleave():
    mesh=Mesh()
    # 날은 땅을 따라 비스듬히 솟고, 뒤에는 크기가 다른 불씨가 부채꼴로 흩어진다.
    for i in range(4):
        def path(t):
            return ((i-1.5)*.10*(1-t)+.13*sin(pi*t),.08+i*.04+(.47-i*.07)*sin(pi*t)**2,
                    -.98+1.98*t-i*.13)
        mesh.strip(path,lambda t:(.38-i*.065)*taper(t)*(.45+.95*t),lambda t:(.4,1,-.24),0)
        mesh.strip(path,lambda t:.029*taper(t),lambda t:(1,.5,0),1)
    for i in range(13):
        x=.51*sin(i*2.4); y=.10+.49*((i*7)%13)/13; z=-.40-.82*((i*5)%13)/13
        mesh.strip(lambda t:(x*(1-.38*t),y+.18*t-.19*t*t,z+t*(.12+.28*(i%4)/3)),
                   lambda t:(.022+.016*(i%3))*taper(t), lambda t:(.65,1,0),1,8)
    return mesh


def axe_sweep():
    mesh = Mesh()
    for radius, width, layer in ((1.18,.24,0),(1.24,.034,1),(.99,.105,0),(.89,.028,1)):
        def path(t):
            a = -.96 + 2.36*t
            return (radius*sin(a), .28 - .48*t + .12*sin(pi*t), radius*cos(a)-.28)
        mesh.strip(path, lambda t: width*taper(t)*(.4+.6*t), lambda t:(0,.88,.32), layer)
    return mesh


def needle(is_arrow):
    mesh=Mesh()
    if is_arrow:
        mesh.crystal([(0,0,.39,0,0),(0,0,.49,.13,.078),(0,0,.89,0,0)],4)
        mesh.crystal([(0,0,-.70,.013,.013),(0,0,.51,.021,.021)],5)
        for i in range(3):
            a=i*2*pi/3
            mesh.strip(lambda t:(cos(a)*.105*(1-t),sin(a)*.105*(1-t),-.83+.46*t),
                       lambda t:.074*taper(t),lambda t:(cos(a),sin(a),.25),0,16)
    else:
        mesh.crystal([(0,0,-.44,0,0),(0,0,.04,.115,.105),(0,0,.43,.148,.145),
                      (0,0,1.06,0,0)],6)
        for i in range(3):
            a=2*pi*i/3
            x,y=.145*cos(a),.145*sin(a)
            mesh.crystal([(x,y,-.42,0,0),(x,y,-.23,.052,.05),(x*.55,y*.55,.11,0,0)],4)
    for i in range(5):
        a=i*2.40
        length=(1.41 if is_arrow else 1.73)-.12*i
        radius=(.11 if is_arrow else .20)*(.55+.10*i)
        def path(t):
            r=radius*(.28+.72*taper(t))*(1-.59*t)
            return (r*cos(a+4.6*t),r*sin(a+4.6*t),.37-length*(1-t))
        mesh.strip(path,lambda t:(.055 if i%2 else .030)*taper(t),
                   lambda t:(cos(a+4.6*t),sin(a+4.6*t),.08), 0 if i%2 else 1,32)
    if is_arrow:
        # 당긴 시위를 지나 등 뒤까지 고정 잔광이 튀어나오지 않도록 깃을 화살촉 쪽으로 모은다.
        # 발사 뒤 길어지는 부분은 실제 이동 이력으로 그리는 TrailRenderer가 담당한다.
        mesh.vertices = [(x, y, .89 + (z - .89)*.47, *rest)
                         for x, y, z, *rest in mesh.vertices]
    return mesh


if __name__ == "__main__":
    mote = Mesh()
    mote.crystal([(0,0,-.49,0,0),(0,0,.16,.054,.04),(0,0,.29,0,0)],4)
    for name, mesh in (("JadeCrescent",crescent()),("JadeLash",lash()),("EmberCleave",cleave()),
                       ("JadeArrow",needle(True)),("PrismLance",needle(False)),("FlightMote",mote),
                       ("EmberAxeEdge",axe_sweep())):
        mesh.save(name)
