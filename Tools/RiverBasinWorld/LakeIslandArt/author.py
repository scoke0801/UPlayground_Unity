"""호수섬 지표물. Blender에서 run()을 호출하면 별도의 제작 씬에서 FBX를 출력한다."""
from pathlib import Path
from math import pi, sin, cos, sqrt
import random
import sys
import bpy
import bmesh
from mathutils import Vector

HERE = Path(__file__).resolve().parent
EXPORT = HERE / "Export"
sys.path.insert(0, str(HERE.parents[2] / ".claude/skills/organic-modeling-quality/templates"))
import organic_lib

NAMES = ["LakeLimestone", "LakeOak", "LakeFlax", "LakeIron"]


class Surface:
    def __init__(self):
        self.vertices, self.faces, self.indices, self.uv = [], [], [], []

    def part(self, verts, faces, material, direction=None):
        offset = len(self.vertices)
        verts = [Vector(v) for v in verts]
        self.vertices.extend(verts)
        for face in faces:
            poly = [verts[i] for i in face]
            normal = (poly[1]-poly[0]).cross(poly[2]-poly[0]).normalized()
            up = Vector(direction or (0, 0, 1))
            if abs(normal.dot(up)) > .9:
                up = Vector((1, 0, 0)) if abs(normal.x) < .8 else Vector((0, 1, 0))
            across = normal.cross(up).normalized()
            along = across.cross(normal).normalized()
            density = [.46, .94, 2.3, 1.2][material]
            self.uv.append([(p.dot(across)*density, p.dot(along)*density) for p in poly])
            self.faces.append(tuple(offset+i for i in face))
            self.indices.append(material)

    def beam(self, a, b, width, depth, material=1, twist=0):
        a, b = Vector(a), Vector(b)
        axis = (b-a).normalized()
        across = axis.cross(Vector((0, 1, 0)) if abs(axis.y)<.9 else Vector((0,0,1))).normalized()
        other = axis.cross(across)
        u = across*cos(twist) + other*sin(twist)
        v = axis.cross(u)
        w,h=width/2,depth/2
        c=min(w,h)*.18
        profile=[(-w+c,-h),(w-c,-h),(w,-h+c),(w,h-c),(w-c,h),(-w+c,h),(-w,h-c),(-w,-h+c)]
        self.sweep([a,b], [(u*x+v*y) for x,y in profile], material, axis)

    def sweep(self, centers, profile, material, direction):
        count=len(profile)
        verts=[p+delta for p in centers for delta in profile]
        faces=[tuple(reversed(range(count))),tuple(range(len(verts)-count,len(verts)))]
        for j in range(len(centers)-1):
            for i in range(count):
                n=(i+1)%count
                faces.append((j*count+i,j*count+n,(j+1)*count+n,(j+1)*count+i))
        self.part(verts,faces,material,direction)

    def strand(self, points, radius, material=2, sides=6):
        points=[Vector(p) for p in points]
        axis=(points[1]-points[0]).normalized()
        ref=Vector((0,1,0)) if abs(axis.y)<.85 else Vector((0,0,1))
        verts=[]
        for i,p in enumerate(points):
            tangent=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
            u=tangent.cross(ref).normalized()
            if u.length<.5:
                u=tangent.orthogonal().normalized()
            v=tangent.cross(u)
            verts.extend(p+radius*(u*cos(k*2*pi/sides)+v*sin(k*2*pi/sides)) for k in range(sides))
        faces=[tuple(reversed(range(sides))),tuple(range(len(verts)-sides,len(verts)))]
        for i in range(len(points)-1):
            for k in range(sides):
                n=(k+1)%sides
                faces.append((i*sides+k,i*sides+n,(i+1)*sides+n,(i+1)*sides+k))
        self.part(verts,faces,material,axis)

    def finish(self, name, materials, pivot=None):
        lo=[min(v[i] for v in self.vertices) for i in range(3)]
        hi=[max(v[i] for v in self.vertices) for i in range(3)]
        if pivot is None:
            pivot=Vector(((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]))
        self.pivot=pivot
        me=bpy.data.meshes.new(name)
        me.from_pydata([v-pivot for v in self.vertices],[],self.faces)
        mat_ids=sorted(set(self.indices))
        for i in mat_ids: me.materials.append(materials[i])
        uv=me.uv_layers.new(name="SurfaceUV")
        for face,coords,idx in zip(me.polygons,self.uv,self.indices):
            face.material_index=mat_ids.index(idx)
            for loop,coord in zip(face.loop_indices,coords): uv.data[loop].uv=coord
        bm=bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
        bm.to_mesh(me)
        bm.free()
        ob=bpy.data.objects.new(name,me)
        bpy.context.scene.collection.objects.link(ob)
        return organic_lib.finish_normals(ob,32)


def cave():
    s=Surface()
    rand=random.Random(463)
    # 층리의 돌출 방향이 이어지는 비대칭 암반과 굴 안쪽의 거친 벽.
    slices,steps=8,20
    verts=[]
    for skin in range(2):
        for j in range(slices):
            y=-2.1+j*.62
            for k in range(steps+1):
                a=k*pi/steps
                rough=rand.uniform(-.11,.11)
                if skin:
                    x=(1.79+.11*sin(j*.7)+rough)*cos(a)-.11
                    z=(3.27+.18*cos(j)+rough)*sin(a)**.74
                else:
                    x=(5.98+.22*sin(j)+rough)*cos(a)+.28*sin(2*a)
                    z=max(0,(4.35-1.32*cos(a)+.38*sin(4*a+.17*j)+rough)*sin(a)**.87)
                verts.append((x,y+rand.uniform(-.16,.16),z))
    def ix(skin,j,k):return (skin*slices+j)*(steps+1)+k
    faces=[]
    for skin in range(2):
        for j in range(slices-1):
            for k in range(steps):
                faces.append((ix(skin,j,k),ix(skin,j+1,k),ix(skin,j+1,k+1),ix(skin,j,k+1)))
    for j in (0,slices-1):
        for k in range(steps):
            faces.append((ix(0,j,k),ix(0,j,k+1),ix(1,j,k+1),ix(1,j,k)))
    for k in (0,steps):
        for j in range(slices-1):
            faces.append((ix(0,j,k),ix(1,j,k),ix(1,j+1,k),ix(0,j+1,k)))
    s.part(verts,faces,0,(.38,.05,.95))
    # 외부 층판은 양측에서 서로 다른 높이로 솟고, 떨어진 돌은 발치에 모인다.
    masters=[organic_lib.make_rock("Lake_RockStudy",target_tris=280,seed=i+30) for i in range(4)]
    def slab(x,y,z,w,d,h,lean,n):
        master=masters[n%4].data
        points=[v.co for v in master.vertices]
        lo=[min(v[i] for v in points) for i in range(3)]
        hi=[max(v[i] for v in points) for i in range(3)]
        transformed=[]
        for v in points:
            u,t,r=[(v[i]-lo[i])/(hi[i]-lo[i]) for i in range(3)]
            transformed.append((x+(u-.5)*w+lean*r,y+(t-.5)*d+.22*r,z+r*h))
        s.part(transformed,[tuple(p.vertices) for p in master.polygons],0,(.38,.05,.95))
    for side in (-1,1):
        for i in range(7):
            x=side*(2.26+.49*i)
            h=(4.7 if side<0 else 3.65)*(1-.113*i)
            slab(x,-1.93+rand.uniform(-.3,.2),0,1+rand.random()*.48,1.6,h,side*(.47+rand.random()*.32),i)
        for i in range(8):
            x=side*rand.uniform(2.2,5.4)
            slab(x,rand.uniform(-2.8,-2.22),0,rand.uniform(.45,.94),rand.uniform(.45,.92),rand.uniform(.25,.8),-.18,i+1)
    for i in range(6):
        x=-2.2+i*.81
        slab(x,-1.7+rand.uniform(-.15,.15),3.5+.55*cos(i*.65),1.25,1.2,1.8-.14*i,-.42,i)
    # 물가에 비스듬히 드러난 날카로운 층판. 앞쪽의 높은 파단면에서 우측으로 낮아진다.
    for i in range(10):
        x=-3.9+.77*i
        z=max(.45,3.8-.21*abs(x)-.17*x)
        slab(x,-.83+.14*sin(i*.85),z,1.34+.19*cos(i),2.45+.25*sin(i),3.27-.20*i,-1.26+.06*i,i+2)
    for ob in masters: bpy.data.objects.remove(ob,do_unlink=True)
    return s


def wheel():
    s=Surface()
    # 수차 양측의 분할 목테, 장부살, 날개와 축받이.
    cx,cz=-.62,1.68
    def spoke(r,a,y):return (cx+r*cos(a),y,cz+r*sin(a))
    for y in (-.63,.16):
        for k in range(16):
            a=k*pi/8
            s.beam(spoke(1.43,a,y),spoke(1.43,a+pi/8,y),.17,.16)
            if k%2==0:
                s.beam(spoke(.1,a,y),spoke(1.44,a,y),.13,.14)
            p=spoke(1.41,a,y-.1)
            s.strand([p,(p[0],p[1]+.22,p[2])],.046,3,10)
    for k in range(16):
        a=k*pi/8
        s.beam(spoke(1.47,a,-.81),spoke(1.47,a,.33),.38,.095,twist=-a)
    s.strand([(cx,-1.14,cz),(cx,.78,cz)],.17,1,16)
    for y in (-.97,.62):
        for side in (-1,1):
            s.beam((cx+side*.86,y,.02),(cx+side*.06,y,cz),.17,.19)
        s.beam((cx-.94,y,.16),(cx+.94,y,.16),.23,.23)
        s.strand([(cx,y-.1,cz),(cx,y+.1,cz)],.24,3,16)
    # 수차와 나란한 수문, 축받이 기초와 월류턱.
    for x in (-2.19,.88,2.71):
        for level in range(2):
            for j in range(3):
                y=-1.15+.78*j
                s.beam((x,y,.12+.24*level),(x+.02*sin(j),y+.75,.12+.24*level),.38,.237,0)
    for y in (-.97,.62):
        s.beam((cx-1.03,y,.10),(cx+1.03,y,.10),.24,.42,0)
    s.beam((1.04,.13,.17),(2.66,.13,.17),.34,.56,0)
    for x in (1.16,2.65):
        s.beam((x,0,0),(x+.035,.06,2.62),.20,.23)
        s.beam((x,-.67,0),(x,.02,1.46),.15,.13)
    panel=Surface()
    for i in range(6):
        panel.beam((1.2,.09,.48+i*.206),(2.61,.09,.48+i*.206),.198,.145)
    s.beam((1.02,0,2.53),(2.8,0,2.53),.23,.23)
    panel.beam((1.91,-.07,.51),(1.91,-.07,2.81),.12,.12,3)
    s.beam((1.6,-.07,2.78),(2.21,-.07,2.78),.09,.09)
    s.panel=panel
    return s


def rack():
    s=Surface()
    # A형 지주에 매단 그물. 마름모 코가 아래로 처지고 가장자리에 뜨개·추가 달린다.
    for x in (-1.70,1.70):
        for y in (-.51,.56):
            s.strand([(x*1.05,y,0),(x+.03,y*.55,1.14),(x,0,2.53)],.081,1,9)
        s.beam((x,-.48,.22),(x,.48,.22),.10,.09)
        for i in range(3):
            s.strand([(x+.11*cos(k*pi/8),.105*sin(k*pi/8),2.27+i*.044) for k in range(17)],.018)
    s.strand([(-2.02,.02,2.35),(-1,.01,2.38),(.1,-.018,2.31),(1,.01,2.38),(2.04,0,2.4)],.083,1,11)
    def knot(u,v):
        return ((u-.5)*(3.22-.19*v),-.18-.21*sin(pi*u)*sin(pi*v),2.31-1.51*v-(.28+.23*v)*sin(pi*u)+.065*sin(u*9+v*3)*v)
    for slope in (-1,1):
        for j in range(-11,23):
            start=max(0,-j if slope>0 else j-9)
            end=min(12,9-j if slope>0 else j)
            if end<=start: continue
            points=[knot(k/12,(j+slope*k)/9) for k in range(start,end+1)]
            s.strand(points,.012,2,5)
    for v in (0,1):
        points=[knot(i/24,v) for i in range(25)]
        s.strand(points,.028)
    for i in range(7):
        x,y,z=knot(i/6,0)
        s.strand([(x-.063,y,z),(x+.063,y,z)],.064,1,10)
        x,y,z=knot(i/6,1)
        s.strand([(x,y,z),(x,y,z-.09)],.038,3,8)
    # 그물을 수선하는 낮은 의자, 통발의 세로살과 감긴 밧줄.
    for x in (-1.54,-.84):
        for y in (-.91,-.60):
            s.beam((x,y,0),(x,y,.43),.074,.075)
    for y in (-.91,-.73,-.55): s.beam((-1.68,y,.44),(-.71,y,.44),.09,.165)
    def basket(t,a):
        r=.25+.14*sin(pi*t)-.10*t
        return (1.05+r*cos(a),-.75+r*sin(a),.035+.74*t)
    for k in range(20):s.strand([basket(i/8,k*pi/10) for i in range(9)],.018,1,5)
    for k in range(10):s.strand([basket(k/9,i*pi/18) for i in range(37)],.018,2,5)
    s.strand([(.02+(.16+.010*k/6)*cos(k*pi/10),-.72+(.16+.010*k/6)*sin(k*pi/10),.039+.009*sin(k*.4)) for k in range(80)],.027)
    # 물가에 끌어올린 배. 선체는 양면 두께가 있고 가로 걸상 아래가 비어 있다.
    def hull(t,side,level):
        f=sin(pi*t)**.78
        return Vector(((t-.5)*3.8,-3.22+side*(.018+f*(.15+.43*level)),.09+level*.45+.24*(1-f)**2))
    for side in (-1,1):
        for j in range(5):
            for i in range(12):
                a,b=i/12,(i+1)/12
                quad=[hull(a,side,j/5),hull(b,side,j/5),hull(b,side,(j+1)/5),hull(a,side,(j+1)/5)]
                inside=[p+Vector((0,-side*.028,.004)) for p in quad]
                s.part(quad+inside,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],1,(1,0,0))
        s.strand([hull(i/16,side,1) for i in range(17)],.039,1)
    for i in range(12):
        a,b=i/12,(i+1)/12
        quad=[hull(a,-1,0),hull(b,-1,0),hull(b,1,0),hull(a,1,0)]
        lower=[p-Vector((0,0,.03)) for p in quad]
        s.part(quad+lower,[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],1,(1,0,0))
    for t in (.29,.59,.8):
        s.beam(hull(t,-1,.76),hull(t,1,.76),.21,.08)
    s.strand([(-1.28,-3.44,.52),(.87,-2.99,.55)],.029,1,9)
    s.beam((.87,-2.99,.55),(1.39,-2.88,.56),.065,.16)
    return s


def materials():
    import numpy as np
    import importlib.util
    spec=importlib.util.spec_from_file_location("lake_png",HERE.parent/"WaterkeeperPuzzle/texture.py")
    imageio=importlib.util.module_from_spec(spec)
    spec.loader.exec_module(imageio)
    source=bpy.data.images.load(str(HERE/"ImageGen_Source.png"))
    source.colorspace_settings.name="Non-Color"
    source.scale(1024,1024)
    data=np.empty(1024*1024*4,dtype=np.float32)
    source.pixels.foreach_get(data)
    bpy.data.images.remove(source)
    atlas=data.reshape(1024,1024,4)[:,:,:3]
    mats=[]
    for name,(x,y) in zip(NAMES,[(0,512),(512,512),(0,0),(512,0)]):
        tile=atlas[y+4:y+508,x+4:x+508].copy()
        # 반대쪽 끝이 이어지는 1008px 거울 타일. 노멀은 동일 알베도의 주기 미분에서 구한다.
        half=np.concatenate([tile,tile[:,::-1]],axis=1)
        rgb=np.concatenate([half,half[::-1]],axis=0)
        gray=rgb@np.array([.299,.587,.114])
        gx=(np.roll(gray,-1,axis=1)-np.roll(gray,1,axis=1))*1.65
        gy=(np.roll(gray,-1,axis=0)-np.roll(gray,1,axis=0))*1.65
        normal=np.stack([-gx,-gy,np.ones_like(gray)],axis=-1)
        normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
        mat=bpy.data.materials.new(name)
        mat.use_nodes=True
        tree=mat.node_tree
        bsdf=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
        bsdf.inputs["Roughness"].default_value=.62 if name=="LakeIron" else .84
        for channel,values in [("Albedo",rgb),("Normal",normal*.5+.5)]:
            path=EXPORT/(name+"_"+channel+".png")
            imageio.png(path,values)
            node=tree.nodes.new("ShaderNodeTexImage")
            node.image=bpy.data.images.load(str(path))
            if channel=="Normal":
                node.image.colorspace_settings.name="Non-Color"
                bump=tree.nodes.new("ShaderNodeNormalMap")
                tree.links.new(node.outputs["Color"],bump.inputs["Color"])
                tree.links.new(bump.outputs["Normal"],bsdf.inputs["Normal"])
            else:
                tree.links.new(node.outputs["Color"],bsdf.inputs["Base Color"])
                tree.nodes.active=node
        mats.append(mat)
    return mats


def run():
    EXPORT.mkdir(exist_ok=True)
    original=bpy.context.window.scene
    scene=bpy.data.scenes.new("LakeIslandArt")
    bpy.context.window.scene=scene
    try:
        mats=materials()
        objects=[]
        for name,builder in [("CaveRidge",cave),("SluiceWheel",wheel),("NetRack",rack)]:
            surface=builder()
            ob=surface.finish(name,mats)
            bpy.ops.object.select_all(action='DESELECT')
            bpy.context.view_layer.objects.active=ob
            ob.select_set(True)
            if hasattr(surface,"panel"):
                panel=surface.panel.finish("GatePanel",mats,surface.pivot)
                panel.parent=ob
                panel.select_set(True)
            bpy.ops.export_scene.fbx(filepath=str(EXPORT/(name+".fbx")),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=True,add_leaf_bones=False,path_mode='RELATIVE',bake_anim=False)
            objects.append(ob)
        return scene,objects
    finally:
        bpy.context.window.scene=original
