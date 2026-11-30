"""물길지기 유적. Blender MCP에서 run(프로젝트 경로)로 저작한다."""
import math
import random
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector


class Stonework:
    def __init__(self, seed):
        self.rng = random.Random(seed)
        self.vertices = []
        self.faces = []
        self.slots = []

    def face(self, indices, slot):
        self.faces.append(tuple(indices))
        self.slots.append(slot)

    def block(self, x, y, z, w, d, h, cut=.16, wear=.055, taper=1,
              angle=0, lean=(0, 0), broken=0, slot=0):
        """독립 석재 한 장. 모서리마다 떨어져 나간 면과 침식 높이가 다르다."""
        rng = self.rng
        cs = [cut * rng.uniform(.66, 1.32) for _ in range(4)]
        a,b,c,e = cs
        points = [(-1+a,-1),(1-b,-1),(1,-1+b),(1,1-c),
                  (1-c,1),(-1+e,1),(-1,1-e),(-1,-1+a)]
        start = len(self.vertices)
        damage = [rng.uniform(0, broken) for _ in points]
        co, si = math.cos(angle), math.sin(angle)
        for layer in range(4):
            t = [0, .09, .90, 1][layer]
            for i,(u,v) in enumerate(points):
                radius = (1 + (taper - 1)*t)
                edge = wear*rng.uniform(.35,1.3) if layer in (0,3) else 0
                xx = u*(w*.5*radius-edge)
                yy = v*(d*.5*radius-edge)
                zz = z + t*(h-damage[i])
                if layer in (1,2):
                    zz += rng.uniform(-.035,.035)*h
                self.vertices.append((x+co*xx-si*yy+lean[0]*t,
                                      y+si*xx+co*yy+lean[1]*t, zz))
        self.face([start+i for i in reversed(range(8))],slot)
        for j in range(3):
            for i in range(8):
                a = start+j*8+i
                b = start+j*8+(i+1)%8
                self.face([a,b,b+8,a+8],slot)
        self.face([start+24+i for i in range(8)],slot)

    def hoop(self,radius,cut,height):
        """속이 빈 수위 띠. 돌출된 위·아래 테두리가 측광을 받는다."""
        cross = [(radius-.045,-height*.47),(radius+.018,-height*.5),
                 (radius+.032,-height*.32),(radius+.018,-height*.20),
                 (radius+.018,height*.20),(radius+.032,height*.32),
                 (radius+.018,height*.5),(radius-.045,height*.47)]
        for r,z in cross:
            for x,y in [(-1+cut,-1),(1-cut,-1),(1,-1+cut),(1,1-cut),
                        (1-cut,1),(-1+cut,1),(-1,1-cut),(-1,-1+cut)]:
                self.vertices.append((x*r,y*r,z))
        for j in range(8):
            for i in range(8):
                self.face([j*8+i,j*8+(i+1)%8,((j+1)%8)*8+(i+1)%8,((j+1)%8)*8+i],0)

    def fracture(self,z,w,d,h,offset=0,tilt=0):
        """갈라진 두 면을 따로 세워 단층 틈 안에서도 실제 측면이 보이게 한다."""
        heights=[0,.07,.25,.39,.47,.62,.68,.92,1]
        levels=[(t,self.rng.uniform(-.065,.065)+t*.14) for t in heights]
        scars=[self.rng.uniform(0,.045)*w for _ in heights]
        for side in [-1,1]:
            start=len(self.vertices)
            for row,(t,line) in enumerate(levels):
                scale=1-.06*t
                shrink=.028 if t in (0,1) else 0
                rx=w*.5*scale-shrink
                ry=d*.5*scale-shrink
                crack=(offset+line*.85)*w
                gap=.006*w+(.012*w if t in (.39,.62) else 0)
                edge=crack+side*gap
                profile=[(edge,-ry),(side*(rx*.79-scars[row]),-ry),(side*rx,-ry*.76+scars[row]),
                         (side*rx,ry*.76),(side*rx*.78,ry),
                         (edge-.08*w,ry),(edge+.02*w,ry*.32),(edge-.045*w,-ry*.44)]
                for x,y in profile:
                    self.vertices.append((x+tilt*t,y,z+t*h))
            for j in range(len(levels)-1):
                for i in range(8):
                    a=start+j*8+i
                    b=start+j*8+(i+1)%8
                    self.face([a,b,b+8,a+8],0)
            self.face([start+i for i in range(8)],0)
            self.face([start+8*(len(levels)-1)+i for i in range(8)],0)

    def fragment(self,x,y,z,w,d,h):
        start=len(self.vertices)
        count=self.rng.choice((7,8,9))
        points=[]
        for j in range(count):
            theta=(j+self.rng.uniform(-.22,.22))*math.tau/count
            points.append((math.cos(theta),math.sin(theta),self.rng.uniform(.56,1)))
        for height,extent in [(0,.78),(.20,1),(.64,.97),(1,.70)]:
            for u,v,peak in points:
                self.vertices.append((x+w*.5*(u*extent+.15*height),
                                      y+d*.5*(v*extent-.08*height),z+h*height*peak))
        self.face([start+i for i in range(count)],0)
        for layer in range(3):
            for i in range(count):
                a=start+layer*count+i
                b=start+layer*count+(i+1)%count
                self.face((a,b,b+count,a+count),0)
        self.face([start+3*count+i for i in range(count)],0)

    def wave(self):
        # 빗물이 흐른 네 측면의 얕은 물결 문양. 윗돌 아래에 보호된 옛 조각이다.
        for side in range(4):
            start=len(self.vertices)
            for i in range(49):
                u=-.88+i*1.76/48
                z=9.765+.043*math.cos(i*math.pi/6)
                for v,y in [(z-.019,-1.132),(z,-1.150),(z+.019,-1.132),(z,-1.115)]:
                    if side%2:
                        y-=.045
                    co,si=math.cos(side*math.pi/2),math.sin(side*math.pi/2)
                    self.vertices.append((u*co-y*si,u*si+y*co+.015,v))
            for i in range(48):
                for j in range(4):
                    a=start+4*i+j
                    b=start+4*i+(j+1)%4
                    self.face((a,b,b+4,a+4),0)
            self.face([start+i for i in range(4)],0)
            self.face([start+192+i for i in range(4)],0)

    def mesh(self,name,scene,mat):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices,[],self.faces)
        mesh.materials.append(mat)
        mesh.update()
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.triangulate(bm,faces=list(bm.faces))
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        uv=mesh.uv_layers.new(name="StoneUV")
        for poly in mesh.polygons:
            n=poly.normal
            axis=max(range(3),key=lambda k:abs(n[k]))
            for idx in poly.loop_indices:
                x,y,z=mesh.vertices[mesh.loops[idx].vertex_index].co
                u,v=[(y,z),(x,z),(x,y)][axis]
                uv.data[idx].uv=(u/1.6+.17,v/1.6+.29)
        obj=bpy.data.objects.new(name,mesh)
        scene.collection.objects.link(obj)
        return obj


def monument(s):
    # 넓은 바닥돌은 네 조각으로 갈라지고 하단의 새김 받침은 앞으로 돌출된다.
    for i in range(2):
        for j in range(2):
            s.block((i-.5)*2.20,(j-.5)*2.13,-.44,2.20,2.13,.46,
                    cut=.15,wear=.052)
            s.block((i-.5)*2.27,(j-.5)*2.20,0,2.255,2.185,.53,
                    cut=.20,wear=.085,broken=.055)
    s.block(0,0,.46,3.62,3.56,.29,cut=.34,wear=.065)
    s.block(0,0,.71,2.50,2.46,.49,cut=.26,wear=.035)
    s.block(0,0,1.16,2.20,2.20,2.83,cut=.22,wear=.039)
    s.fracture(3.97,2.19,2.17,3.18,-.31,.035)
    s.block(-.015,.025,7.12,2.02,2.01,2.32,cut=.25,wear=.047,taper=.95)
    s.block(0,.015,9.41,2.14,2.12,.25,cut=.25,wear=.035)
    s.block(0,.015,9.64,2.36,2.27,.31,cut=.25,wear=.055)
    s.wave()
    # 무너진 관측창. 한 쪽 기둥과 실제로 갈라진 상인방을 남긴다.
    for side in (-1,1):
        s.block(side*.72,.05,9.92,.66,1.50,1.34,cut=.25,wear=.06,
                broken=.06 if side==-1 else .12)
    s.block(-.08,.07,11.17,2.14,1.76,.37,cut=.22,wear=.07,broken=.08)
    s.block(-.22,.10,11.44,1.83,1.57,.56,cut=.29,wear=.09,taper=.91,broken=.15)
    top=max(pt[2] for pt in s.vertices)
    s.vertices=[(x,y,12 if z==top else z) for x,y,z in s.vertices]
    # 수위 눈금은 정면 오른편에서만 읽힌다. 긴 눈금은 매 네 번째에 둔다.
    for i in range(24):
        z=1.9+i*.30
        depth=1.10 if z<4 else (1.088-.028*(z-4) if z<7.15 else 1.0-.019*(z-7.15))
        width=.28 if i%4==0 else .145
        s.block(.52-width/2,-depth,z,width,.042,.044,cut=.1,wear=.003)


def kit(name,s):
    if name=="Pillar":
        monument(s)
    elif name=="WaterBand":
        s.hoop(1.125,.20,.18)
    elif name.startswith("Stele"):
        k="ABC".index(name[-1])
        s.block(0,0,0,1.10,.84,.22,wear=.034)
        s.block(0,.02,.17,.88,.58,.24,wear=.03)
        s.fracture(.35,.79,.48,1.0,[-.36,.18,-.24][k],(k-1)*.018)
        if k==0:
            s.block(-.035,.016,1.29,.78,.49,.29,cut=.18,
                    wear=.043,taper=.81,lean=(-.068,0),broken=.10)
        elif k==1:
            s.block(.01,.01,1.29,.81,.53,.14,cut=.22,wear=.025)
            s.block(-.015,.01,1.415,.70,.46,.19,cut=.31,wear=.04,taper=.76,broken=.09)
        else:
            s.block(.04,.016,1.29,.78,.49,.33,cut=.34,wear=.044,taper=.59,
                    lean=(.06,.025),broken=.095)
    elif name=="Record":
        s.block(0,0,0,1.94,.60,.22,cut=.20,wear=.04)
        s.block(0,.016,.16,1.87,.43,1.07,cut=.12,wear=.036,broken=.09)
    elif name=="Cover":
        for z, pieces in [(0,[(-.62,.63),(.03,.68),(.64,.54)]),
                          (.36,[(-.47,.91),(.44,.88)]),
                          (.70,[(-.64,.49),(-.08,.63),(.48,.52)]),
                          (.95,[(-.23,.67),(.38,.53)])]:
            for x,w in pieces:
                s.fragment(x,-.36+s.rng.uniform(-.035,.035),z,w*1.13,.89,s.rng.uniform(.44,.51))
    elif name=="Rubble":
        for x,y,w,d,h in [(-.46,0,.52,.37,.26),(-.12,-.19,.29,.24,.19),
                           (.20,.03,.49,.46,.34),(.57,.12,.25,.21,.12)]:
            s.fragment(x,y,0,w,d,h)
    elif name=="LowTablet":
        s.block(0,0,0,1.92,1.34,.20,cut=.26,wear=.045)
        s.block(-.012,.02,.15,1.85,1.25,.245,cut=.18,wear=.035)
    elif name=="Refuge":
        s.block(0,0,0,1.28,.97,.24,cut=.27,wear=.05)
        s.block(0,0,.18,.82,.70,.83,cut=.23,wear=.04,taper=.91)
        s.block(0,0,.97,.86,.76,.16,cut=.26,wear=.03)
        s.block(-.02,0,1.09,.74,.62,.38,cut=.22,wear=.05,taper=.73,broken=.05)


def run(project):
    root=Path(project)/"Tools/RiverBasinWorld/WaterkeeperPuzzle"
    output=root/"Export"
    output.mkdir(parents=True,exist_ok=True)
    scene=bpy.data.scenes.new("Waterkeeper stonework")
    win=bpy.context.window
    prior=win.scene
    win.scene=scene
    try:
        stone=bpy.data.materials.new("WK_Limestone")
        stone.use_nodes=True
        bs=next(n for n in stone.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
        bs.inputs["Base Color"].default_value=(.42,.38,.30,1)
        bs.inputs["Roughness"].default_value=.85
        for suffix,socket in [("Albedo","Base Color"),("Roughness","Roughness"),("Normal","Normal")]:
            path=output/("WK_Stone_"+suffix+".png")
            if not path.exists():
                continue
            tex=stone.node_tree.nodes.new("ShaderNodeTexImage")
            tex.image=bpy.data.images.load(str(path),check_existing=True)
            if suffix!="Albedo":
                tex.image.colorspace_settings.name="Non-Color"
            source=tex.outputs["Color"]
            if suffix=="Normal":
                normal=stone.node_tree.nodes.new("ShaderNodeNormalMap")
                normal.inputs["Strength"].default_value=.45
                stone.node_tree.links.new(source,normal.inputs["Color"])
                source=normal.outputs["Normal"]
            stone.node_tree.links.new(source,bs.inputs[socket])
        metal=bpy.data.materials.new("WK_Patina")
        metal.diffuse_color=(.065,.32,.28,1)
        metal.use_nodes=True
        m=next(n for n in metal.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
        m.inputs["Base Color"].default_value=metal.diffuse_color
        m.inputs["Roughness"].default_value=.68
        report={}
        for i,name in enumerate(["Pillar","WaterBand","SteleA","SteleB","SteleC","Record","Cover","Rubble","LowTablet","Refuge"]):
            s=Stonework(401+i)
            kit(name,s)
            obj=s.mesh("WK_"+name,scene,metal if name=="WaterBand" else stone)
            bpy.context.view_layer.update()
            obj.select_set(True)
            bpy.context.view_layer.objects.active=obj
            result=bpy.ops.export_scene.fbx(filepath=str(output/(obj.name+".fbx")),use_selection=True,
                  axis_forward="-Z",axis_up="Y",apply_scale_options="FBX_SCALE_UNITS",
                  bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode="RELATIVE")
            assert result=={"FINISHED"}
            report[name]=(list(obj.dimensions),len(obj.data.polygons))
            obj.select_set(False)
        return report
    finally:
        win.scene=prior
