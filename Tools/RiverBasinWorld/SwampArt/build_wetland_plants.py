"""갈대물 늪 부들 군락과 고사목. Blender MCP 5.2."""
from pathlib import Path
import math
import random
import runpy
import bpy
from mathutils import Vector

OUT = Path(__file__).resolve().parent
LIB = runpy.run_path(str(OUT.parents[2]/".claude/skills/organic-modeling-quality/templates/organic_lib.py"))
R = random.Random(17624)
TAU = math.tau
V = Vector

PALETTE = {
    "Willow_Bark": (.165,.122,.078),
    "Reed_Rush": (.116,.205,.083), "Reed_Sage": (.248,.336,.129),
    "Reed_Straw": (.466,.385,.142), "Reed_Seed": (.226,.106,.044),
    "Reed_Plumage": (.492,.339,.166),
}


def direction(angle):
    return V((math.cos(angle),math.sin(angle),0))


def mat(name):
    material = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    material.diffuse_color = (*PALETTE[name],1)
    material.use_nodes = True
    bsdf = next(n for n in material.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = material.diffuse_color
    bsdf.inputs["Roughness"].default_value = .87
    return material


class Growth:
    def __init__(self):
        self.verts,self.faces,self.slots,self.indices=[],[],[],[]

    def add(self,verts,faces,color):
        if color not in self.slots: self.slots.append(color)
        offset=len(self.verts)
        self.verts.extend(verts)
        for face in faces:
            self.faces.append(tuple(offset+i for i in face))
            self.indices.append(self.slots.index(color))

    def tube(self,points,radii,color,sides=5):
        verts,faces=[],[]
        for i,p in enumerate(points):
            axis=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
            guide=V((0,1,0)) if abs(axis.y)<.85 else V((1,0,0))
            right=axis.cross(guide).normalized()
            up=axis.cross(right)
            for j in range(sides):
                angle=TAU*j/sides
                verts.append(p+radii[i]*(right*math.cos(angle)+up*math.sin(angle)))
                if i:
                    k=i*sides+j
                    l=i*sides+(j+1)%sides
                    faces.append((k-sides,l-sides,l,k))
        faces.extend([tuple(reversed(range(sides))),tuple(range(len(verts)-sides,len(verts)))])
        self.add(verts,faces,color)

    def blade(self,points,width,color):
        axis=(points[-1]-points[0]).normalized()
        side=axis.cross(V((0,0,1))).normalized()
        if side.length<.01: side=V((1,0,0))
        ridge=axis.cross(side).normalized()
        verts=[points[0]]
        faces=[]
        for i in range(1,len(points)-1):
            t=i/(len(points)-1)
            w=width*(math.sin(math.pi*t)**.76)*(1.24-.4*t)
            p=points[i]
            verts.extend([p-side*w,p+ridge*w*.37,p+side*w,p-ridge*w*.14])
            k=len(verts)-4
            for j in range(4):
                l=(j+1)%4
                faces.append((0,k+l,k+j) if i==1 else (k-4+j,k-4+l,k+l,k+j))
        end=len(verts)
        verts.append(points[-1])
        for j in range(4): faces.append((end-4+j,end-4+(j+1)%4,end))
        self.add(verts,faces,color)

    def mesh(self,name):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts,[],self.faces)
        mesh.update()
        obj=LIB["link"](bpy.data.objects.new(name,mesh))
        for color in self.slots: mesh.materials.append(mat(color))
        for face,idx in zip(mesh.polygons,self.indices):
            face.material_index=idx
            face.use_smooth=True
        return obj




def reeds():
    # 기존 배치에서 사용하는 군락의 난수 시작점을 보존한다.
    R.seed(17624)
    for _ in range(24996):
        R.getrandbits(32)
    g=Growth()
    for i in range(28):
        az=R.uniform(0,TAU)
        base=direction(az)*R.uniform(0,.87)+V((0,0,.008))
        h=R.uniform(.83,1.52)
        for j in range(R.randint(5,8)):
            d=direction(az+j*2.41+R.uniform(-.5,.5))
            length=h*R.uniform(.61,1.08)
            reach=R.uniform(.29,.76)
            droop=R.uniform(.21,.58)
            pts=[base+d*(reach*t**1.58)+V((0,0,length*(t-droop*t**3))) for t in [0,.15,.33,.51,.67,.84,1]]
            g.blade(pts,R.uniform(.014,.035),R.choice(["Reed_Rush","Reed_Sage","Reed_Sage","Reed_Straw"]))
        if i%3==0: continue
        top=base+direction(az)*R.uniform(.08,.31)+V((0,0,h))
        axis=(top-base).normalized()
        g.tube([base,base.lerp(top,.51),top],[.013,.010,.007],"Reed_Rush",7)
        if i%3==1:
            g.tube([top+axis*z for z in [-.02,.012,.07,.191,.222,.237]],[.009,.024,.030,.03,.024,.009],"Reed_Seed",10)
            g.tube([top+axis*.232,top+axis*.295],[.005,.002],"Reed_Straw",5)
        else:
            for k in range(15):
                t=k/15
                p=top+axis*(.20*t)
                d=direction(k*2.4)*(.112*(1-t)+.015)
                g.blade([p,p+d*.36+axis*.026,p+d*.71+axis*.063,p+d+axis*.093],.014,"Reed_Plumage")
    return g.mesh("ReedBed")


def deadfall():
    cu=bpy.data.curves.new("DeadfallSkeleton","CURVE")
    cu.dimensions="3D"
    cu.resolution_u=6
    cu.bevel_resolution=3
    cu.bevel_depth=1
    cu.use_fill_caps=True
    obj=LIB["link"](bpy.data.objects.new("Deadfall",cu))
    spline=lambda pts,rs: LIB["bezier_spline"](cu,pts,rs)
    spline([(-2.55,.22,.36),(-1.67,.10,.48),(-.78,-.19,.41),(.51,-.21,.56),(1.56,.03,.64),(2.66,.42,.47)],[.46,.42,.37,.34,.23,.14])
    for angle,reach in [(0,1.08),(.95,.78),(2.27,1.31),(3.20,.84),(4.3,.49),(5.4,.76)]:
        outward=V((-.69,math.cos(angle),math.sin(angle)))
        p=V((-2.24,.19,.41))
        spline([p,p+outward*.46,p+outward*(reach*.82),p+outward*reach+V((-.21,.04,.04))],[.22,.17,.081,.015])
    spline([(-.83,-.19,.43),(-.58,-.38,.89),(-.51,-.44,1.19),(-.78,-.49,1.45)],[.20,.154,.10,.036])
    spline([(.47,-.19,.53),(.94,-.69,.68),(1.39,-1.04,.56),(1.81,-1.32,.38)],[.17,.111,.069,.026])
    for j in range(7):
        angle=j*TAU/7
        p=V((2.48,.35+.12*math.cos(angle),.48+.12*math.sin(angle)))
        spline([p,p+V((.22,.08,-.02)),p+V((.32+.18*math.sin(angle*2),.12,-.05))],[.075,.041,.009])
    obj=LIB["apply_all"](obj)
    obj=LIB["unify"](obj,.034,4)
    LIB["displace"](obj,LIB["tex"]("DeadfallGrain","CLOUDS",.13),.071)
    obj=LIB["apply_all"](obj)
    LIB["cut_plane"](obj,(0,0,0),(0,0,-1))
    obj=LIB["decimate_to"](obj,3100)
    LIB["cleanup"](obj)
    obj=LIB["finish_normals"](obj,60)
    obj.data.materials.append(mat("Willow_Bark"))
    return obj


def export(models=None):
    results={}
    w=bpy.context.window
    old=w.scene
    for name,maker in models or [("SM_SwampReedBed",reeds),("SM_SwampDeadfall",deadfall)]:
        scene=bpy.data.scenes.new(name)
        w.scene=scene
        try:
            obj=maker()
            obj.name=name
            mesh=obj.data
            uv=mesh.uv_layers.new(name="UVMap")
            for poly in mesh.polygons:
                axes=sorted(range(3),key=lambda i:abs(poly.normal[i]))[:2]
                for idx in poly.loop_indices:
                    p=mesh.vertices[mesh.loops[idx].vertex_index].co
                    uv.data[idx].uv=(.5+p[axes[0]]/21,.5+p[axes[1]]/21)
            bpy.context.view_layer.objects.active=obj
            obj.select_set(True)
            bpy.context.view_layer.update()
            mesh.calc_loop_triangles()
            results[name]={"dimensions":list(obj.dimensions),"triangles":len(mesh.loop_triangles),"slots":[m.name for m in mesh.materials]}
            bpy.data.libraries.write(str(OUT/(name+".blend")),{scene})
            bpy.ops.export_scene.fbx(filepath=str(OUT/(name+".fbx")),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,mesh_smooth_type='FACE')
            camdata=bpy.data.cameras.new(name+"_Review")
            cam=LIB["link"](bpy.data.objects.new(camdata.name,camdata))
            scene.camera=cam
            scene.render.engine="BLENDER_WORKBENCH"
            shading=scene.display.shading
            shading.color_type="MATERIAL"
            shading.light="STUDIO"
            scene.render.resolution_x=640
            scene.render.resolution_y=540
            scene.render.resolution_percentage=100
            height=obj.dimensions.z
            for label,offset,focus,scale in [("front",(1,-2,.48),.48,1.37),("side",(2,.34,.18),.48,1.37),("above",(.8,-.7,1.56),.48,1.37),("detail",(-.6,-1,.32),.32,.67)]:
                target=V((0,0,focus*height))
                cam.location=target+V(offset)*height
                cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
                camdata.type="ORTHO"
                camdata.ortho_scale=max(obj.dimensions)*scale
                scene.render.filepath=str(OUT/(name+"_"+label+".png"))
                bpy.ops.render.render(write_still=True)
        finally:
            w.scene=old
            for obj in list(scene.objects): bpy.data.objects.remove(obj,do_unlink=True)
            bpy.data.scenes.remove(scene)
    return results


def export_lods():
    # 같은 시드의 잎 중심선과 윤곽을 사용해 거리 전환에서 수관 위치를 유지한다.
    full_blade=Growth.blade
    full_mesh=Growth.mesh
    def far_blade(self,points,width,color):
        count=getattr(self,"blade_count",0)
        self.blade_count=count+1
        if count%3==1: return
        start,end=points[0],points[-1]
        axis=(end-start).normalized()
        side=axis.cross(V((0,0,1))).normalized()*width*1.48
        mid=points[len(points)//2]
        self.add([start,mid-side,end,mid+side],[(0,1,2,3)],color)
    def far_mesh(self,name):
        obj=full_mesh(self,name)
        return LIB["decimate_to"](obj,1950)
    Growth.blade=far_blade
    Growth.mesh=far_mesh
    R.seed(17624)
    try:
        return export([("SM_SwampReedBed_LOD1",reeds)])
    finally:
        Growth.blade=full_blade
        Growth.mesh=full_mesh
