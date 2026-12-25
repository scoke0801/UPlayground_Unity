import bpy, bmesh, math, random
from math import sin, cos, pi, exp
from pathlib import Path
from mathutils import Vector

# 기존 작업 씬을 보호하기 위해 빈 백그라운드 세션에서만 실행한다.
assert bpy.app.background and not bpy.data.filepath
ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
CHARACTERS = ROOT / "Assets/08.Models/Characters"
IMAGE = CHARACTERS / "Runtime/Monster/Sandworm/Textures"
SOURCE = CHARACTERS / "Production/Monster/Sandworm/Textures"
sc = bpy.data.scenes.new("Sandworm")
sc.unit_settings.system = "METRIC"
group = sc.collection
materials = {}
for name, color in {"Shell":(.63,.32,.105),"Neck":(.32,.108,.052),"Belly":(.12,.075,.045),"Ivory":(.86,.66,.39),"Shovel":(.115,.09,.08),"Throat":(.105,.034,.029)}.items():
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color,1)
    m.use_nodes = True
    bs = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bs.inputs["Base Color"].default_value = (*color,1)
    bs.inputs["Roughness"].default_value = .81
    p = (SOURCE if name == 'Throat' else IMAGE) / ("T_Sandworm_"+name+".png")
    if p.exists():
        im = bpy.data.images.load(str(p))
        if name == 'Throat':
            # 펼친 구강 벽의 깊이에 맞춰 안쪽 주름에 닿는 간접광을 줄인다.
            import numpy as np
            width, height = im.size
            pixels = np.empty(width*height*4, dtype=np.float32)
            im.pixels.foreach_get(pixels)
            pixels = pixels.reshape(height,width,4)
            depth = np.linspace(0,1,height)[:,None,None]
            pixels[:,:,:3] *= .022+.978*(1-depth)**2.3
            shaded = bpy.data.images.new("Throat_Depth",width,height,alpha=False)
            shaded.pixels.foreach_set(pixels.ravel())
            shaded.filepath_raw = str(IMAGE / 'T_Sandworm_ThroatDepth.png')
            shaded.file_format = 'PNG'
            shaded.save()
            im = shaded
        im.pack()
        node = m.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = im
        m.node_tree.links.new(node.outputs["Color"], bs.inputs["Base Color"])
    materials[name] = m

def mesh(name, rings, slot, pivot=(0,0,0), smooth=False, classify=None, unwrap=None):
    # 단면을 잇고 양 끝을 막는다. 등판과 턱은 각 부품의 단차를 유지한다.
    n = len(rings[0])
    verts = [Vector(v)-Vector(pivot) for ring in rings for v in ring]
    faces = []
    for i in range(len(rings)-1):
        for j in range(n):
            k = (j+1)%n
            faces.append((i*n+j,i*n+k,(i+1)*n+k,(i+1)*n+j))
    faces.extend([tuple(reversed(range(n))),tuple(range(len(verts)-n,len(verts)))])
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts,[],faces)
    me.update()
    ob = bpy.data.objects.new(name,me)
    group.objects.link(ob)
    ob.location = pivot
    slots = list(dict.fromkeys([slot]+(['Neck','Belly','Throat','Shovel'] if classify else [])))
    for s in slots: me.materials.append(materials[s])
    uv = me.uv_layers.new(name="SurfaceUV")
    for f in me.polygons:
        i,j = divmod(f.index,n)
        side = f.index < len(faces)-2
        f.use_smooth = smooth and side
        if classify: f.material_index = slots.index(classify(i,j) if side else ('Throat' if f.index==len(faces)-1 else slot))
        for corner,idx in enumerate(f.loop_indices):
            v = verts[me.loops[idx].vertex_index]
            if side and unwrap:
                u,w = unwrap(i,j,corner)
            elif side:
                u = (j+(corner in (1,2)))/n
                w = (i+(corner in (2,3)))/(len(rings)-1)
            else:
                # 단면 경계 순서대로 작은 원판 섬에 배치한다.
                angle = 2*pi*corner/len(f.loop_indices)
                u,w = .5+.45*cos(angle),.5+.45*sin(angle)
            uv.data[idx].uv=(u,w)
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    # 깊게 함몰된 폐곡면도 Unity의 단면 렌더링에서 바깥쪽을 향하게 한다.
    if bm.calc_volume(signed=True)<0:
        bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    return ob

def profile(y):
    t=max(0,min(1,(y+6)/10.55))
    r=.023+1.43*(sin(t*pi*.64)**1.23)*(.74+.26*t)
    cx=1.24*sin(2.2*pi*t)*(1-t)
    return cx,r

def sample(keys,t):
    for (a,x),(b,y) in zip(keys,keys[1:]):
        if t<=b:
            f=(t-a)/(b-a)
            return x*(1-f)+y*f
    return keys[-1][1]

def soften(ob):
    mod=ob.modifiers.new("마모된 모서리","SUBSURF")
    mod.levels=1
    mod.render_levels=1
    for face in ob.data.polygons:
        face.use_smooth=True
    return ob

# 입술의 세 근육 마디가 서로 다른 높이에서 모래를 밀어낸다.
def lip_height(angle, depth):
    blend = max(0, min(1, (depth-4.55)/1.17))
    return blend**1.5 * (.30*math.cos(3*angle+.4) + .12*math.sin(2*angle-.7))

ys=[-6+10.55*i/192 for i in range(193)]
rings=[]
n=48
for y in ys:
    cx,r=profile(y)
    ring=[]
    for j in range(n):
        a=2*pi*j/n-pi/2
        fold=.055*sin(2*pi*y/(.43 if y>3.35 else .66)+1.8*sin(a)+.7*cos(a*2))
        belly=max(0,-sin(a))
        pleat=(.078*cos(10*a+2*y)+.052*sin(14*y+3*cos(a)))*belly
        radius=r*(1+fold+pleat+.012*cos(5*a+y))
        ring.append((cx+radius*cos(a),y,.86*r+.07+radius*.80*sin(a)))
    rings.append(ring)
# 외피가 안쪽으로 접혀 치열 세 줄과 인두를 연속된 표면으로 받친다.
for y,rx,rz in [(4.75,1.68,1.11),(5.14,1.72,1.18),(5.48,1.64,1.21),(5.72,1.50,1.26)]:
    rings.append([(rx*cos(a),y+lip_height(a,y),1.42+rz*sin(a)) for a in (2*pi*j/n-pi/2 for j in range(n))])
for k in range(1,73):
    t=k/72
    y=5.72-2.15*t
    rx=sample([(0,1.50),(.23,1.00),(.41,.68),(.66,.42),(1,.032)],t)
    rz=sample([(0,1.26),(.23,.83),(.41,.57),(.66,.35),(1,.030)],t)
    ring=[]
    for j in range(n):
        a=2*pi*j/n-pi/2
        flute=(.11+.05*sin(31*t))*cos(11*a+6*t+.27*sin(24*t+2*a))
        rib=1+min(1,t*3)*(flute+.085*sin(46*t+.8*cos(5*a)))
        ring.append((rx*rib*cos(a),y+lip_height(a,y),1.42+rz*rib*sin(a)))
    rings.append(ring)
def body_slot(i,j):
    if i>=196:return 'Throat'
    if i>=192:return 'Shovel'
    if ys[i]>3.12:return 'Neck'
    a=2*pi*(j+.5)/n-pi/2
    if sin(a)<-.35:
        return 'Shovel' if cos(9.5*ys[i]+2.1*cos(a))>.15 else 'Belly'
    return 'Shell'
def body_uv(i,j,k):
    u=(j+(k in (1,2)))/n*2
    edge=int(k in (2,3))
    if i>=196:
        return u,.002+.996*(i-196+edge)/72
    return u,(i+edge)/192*5 if i<192 else (i-192+edge)/28

mesh("Sandworm_Body",rings,'Shell',smooth=True,classify=body_slot,unwrap=body_uv)
rng=random.Random(725)
# 세 줄의 판이 꼬리 방향으로 비껴 포개지고, 가장자리에 깨진 층이 드러난다.
for row in (-1,0,1):
    y=3.32 if row==0 else 3.12
    idx=0
    while y>-5.67:
        cx,r=profile(y)
        length=(.30+1.58*(r/1.4))*rng.uniform(.89,1.14)
        phi=pi/2+row*(.79+.06*sin(idx))+.065*sin(idx*2.3+row)
        span=.50 if row else .56
        rings=[]
        flaw=rng.uniform(.25,.78)
        for cut in range(13):
            t=cut/12
            w=sample([(0,.48),(.18,.91),(.43,1),(.70,.81),(.91,.36),(1,.035)],t)
            h=.26*t+.12*t*t
            yy=y-length*t
            xx,rr=profile(yy)
            ring=[]
            for q,rad in [(-1,0),(-.98,.035),(-.81,.073),(-.65,.085),(-.60,.065),(-.48,.106),(-.26,.151),(-.20,.137),(.08,.177),(.31,.138),(.38,.107),(.68,.095),(.91,.060),(1,.014),(.95,-.025),(.67,-.065),(0,-.08),(-.80,-.056)]:
                chip=.19*exp(-((t-flaw)/.075)**2)*max(q,0)**3
                a=phi+(q-chip)*span*w+.12*t*sin(idx+row)+.025*sin(8*t+idx)
                rad+=.012*sin(10*t+q*7+idx)*w
                radius=rr*(1+h+rad)+.032
                ring.append((xx+radius*cos(a),yy+.029*sin(10*q+idx+t*5)*r,.86*rr+.07+radius*.80*sin(a)))
            rings.append(ring)
        soften(mesh(f"Scute_{row+1}_{idx:02}",rings,'Shell'))
        y-=length*(.57+.07*rng.random())
        idx+=1

# 입 둘레는 폭이 넓은 광물질 판들이 깊은 깔때기 안쪽으로 말려 들어간다.
def head_point(a,y,rx,rz):
    return (rx*cos(a),y,1.42+rz*sin(a))

for j in range(15):
    a=2*pi*j/15
    side=abs(cos(a))
    width=(pi/15)*(1.11+.06*sin(3*j))
    length=2.76+.18*sin(2*j)
    sections=[]
    for k in range(15):
        t=k/14
        w=sample([(0,.08),(.19,.69),(.42,.99),(.85,1),(.96,.93),(1,.78)],t)
        rx=sample([(0,1.28),(.44,1.65),(.76,1.90),(1,1.49)],t)+.15*side
        rz=sample([(0,1.04),(.44,1.13),(.72,1.28),(1,1.21)],t)
        section=[]
        for q,h in [(-1,0),(-.94,.06),(-.71,.11),(-.58,.088),(-.36,.15),(-.12,.19),(.17,.13),(.43,.094),(.59,.117),(.88,.061),(1,.014),(.91,-.053),(.30,-.12),(-.63,-.09)]:
            ang=a+width*w*q+.065*(1-t)*sin(j)
            ridge=h*(.65+.35*sin(pi*t))
            if j%3==1 and h>0:
                ridge-=.115*exp(-((q-.37-.18*sin(4*t))/.15)**2)*sin(pi*t)**2
            chip=.11*exp(-((t-.8)/.11)**2)*max(0,q)**3
            yy=5.77-length*(1-t)+.12*sin(3*a+.7)+.08*cos(6*a)-.12*q*q*t+.06*q*sin(j)
            section.append(head_point(ang,yy,rx+ridge-chip,rz+ridge*.64))
        sections.append(section)
    soften(mesh(f"Head_Scute_{j:02}",sections,'Shovel' if j in (7,8,14,0) else 'Shell'))

# 치근은 구강 벽의 실제 교차점 안쪽에 묻고, 치조 융기는 같은 지점에서 솟는다.
def combine(objects,name):
    bpy.context.window.scene=sc
    with bpy.context.temp_override(active_object=objects[0],selected_editable_objects=objects):
        bpy.ops.object.join()
    objects[0].name=name

def tooth(name,root,axis,tan,size,lean,sweep,broken,slender):
    sections=[]
    for k in range(11):
        t=k/10*(.84 if broken else 1)
        center=root+size*(tan*lean*(.12*t+.39*t*t)-axis*(.12*t+.70*t*t)+forward*(1.55*sweep*t+.36*sin(pi*t)))
        norm=(tan*lean*(.12+.78*t)-axis*(.12+1.40*t)+forward*(1.55*sweep+.36*pi*cos(pi*t))).normalized()
        u=(tan-norm*tan.dot(norm)).normalized()
        v=norm.cross(u)
        r=size*slender*((1-t)**.75+.008)
        ring=[]
        for h in range(12):
            a=2*pi*h/12
            flute=1-.18*exp(-((h-3)/.66)**2)*sin(pi*t)
            chip=.032*size*sin(2.1*h) if broken and k==10 else 0
            ring.append(tuple(center+r*flute*(u*cos(a)+.91*v*sin(a))+norm*chip))
        sections.append(ring)
    return mesh(name,sections,'Ivory',smooth=True)

forward=Vector((0,1,0))
bpy.context.window.scene=sc
bpy.context.view_layer.update()
oral_wall=sc.objects["Sandworm_Body"]
rng=random.Random(1749)
minimum_seat=1
for row,(count,depth,length) in enumerate([(21,5.55,.53),(20,5.18,.36),(17,4.84,.28)]):
    crowns=[]
    sockets=[]
    for j in range(count):
        a=2*pi*(j+.48*(row%2)+rng.uniform(-.18,.18))/count
        axis=Vector((cos(a),0,sin(a)))
        tan=Vector((-sin(a),0,cos(a)))
        ray=Vector((0,depth+lip_height(a,depth)+rng.uniform(-.066,.066),1.42))
        hit,wall,normal,_=oral_wall.ray_cast(ray,axis)
        assert hit and normal.dot(axis)<0,(row,j)
        size=length*rng.uniform(.78,1.25)
        root=wall+axis*(.14*size)
        minimum_seat=min(minimum_seat,(root-wall).dot(axis))
        lean=(.55 if row!=1 else -.67)+rng.uniform(-.36,.35)
        sweep=(.72,.99,.50)[row]*rng.uniform(.81,1.23)
        slender=(.255,.27,.23)[row]*rng.uniform(.84,1.15)
        crowns.append(tooth(f"Tooth_{row}_{j:02}",root,axis,tan,size,lean,sweep,(j+row*3)%8==4,slender))
        if (j+2*row)%6==1:
            branch=root+size*(-axis*.14+forward*.35+tan*.08)
            crowns.append(tooth(f"Barb_{row}_{j:02}",branch,axis,tan,size*.55,-lean*.9,.67,False,.23))
        lobes=[]
        for u,scale in [(-1,.10),(-.86,.48),(-.52,.89),(0,1),(.50,.82),(.84,.46),(1,.09)]:
            center=wall+tan*(size*.49*u)+axis*(size*.045)+forward*(size*.038*(1-u*u))
            lobes.append([tuple(center+scale*size*(forward*.19*cos(2*pi*h/12)+axis*.22*sin(2*pi*h/12))) for h in range(12)])
        sockets.append(mesh(f"Alveolus_{row}_{j:02}",lobes,'Neck',smooth=True))
    combine(crowns,f"Dentition_Row_{row+1}")
    combine(sockets,f"Alveolar_Ridge_{row+1}")
print("치근의 최소 벽 관입 깊이(m)",minimum_seat)

# 별도 백그라운드 프로세스의 기본 씬만 교체한다.
bpy.context.window.scene = sc
bpy.context.preferences.filepaths.save_version=0
for other in list(bpy.data.scenes):
    if other != sc:
        bpy.data.scenes.remove(other)
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"Sandworm.blend"),compress=True)

