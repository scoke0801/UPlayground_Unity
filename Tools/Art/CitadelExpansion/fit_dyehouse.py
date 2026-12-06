"""중성·외성 염색집의 실제 시각 메시에서 차양 받침과 열린 염색 견본 걸이를 제작한다."""
from pathlib import Path
from math import pi,sin,cos
import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT=Path(__file__).resolve().parents[3]
AUTH=ROOT/'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring'
OUT=Path(__file__).resolve().parent/'Export'
CUBE=((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3))
def load(path):
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    return list(bpy.context.selected_objects)

class Details:
    def __init__(self,obj):
        self.obj=obj
        self.bm=bmesh.new()
        self.bm.from_mesh(obj.data)
        self.uv=self.bm.loops.layers.uv.active
        # 원본 목재 받침 또는 기존 직물에서 저작된 아틀라스 영역을 가져온다.
        wood=[f for f in self.bm.faces if 4.10<f.calc_center_median().x<4.41 and 2.41<f.calc_center_median().y<2.67]
        choices=wood if wood else list(self.bm.faces)
        def area(f):
            uv=[loop[self.uv].uv for loop in f.loops]
            return (max(p.x for p in uv)-min(p.x for p in uv))*(max(p.y for p in uv)-min(p.y for p in uv))
        f=max(choices,key=area)
        coords=[l[self.uv].uv for l in f.loops]
        self.uv_range=(min(v.x for v in coords),min(v.y for v in coords),max(v.x for v in coords),max(v.y for v in coords))
        self.mat=f.material_index
    def shape(self,points,faces):
        verts=[self.bm.verts.new(p) for p in points]
        u,v,U,V=self.uv_range
        made=[]
        for indices in faces:
            face=self.bm.faces.new([verts[i] for i in indices])
            made.append(face)
            face.material_index=self.mat
            for loop,tex in zip(face.loops,[(u,v),(U,v),(U,V),(u,V)]):
                loop[self.uv].uv=tex
        if all(e.is_manifold for p in verts for e in p.link_edges):
            bmesh.ops.recalc_face_normals(self.bm,faces=made)
    def box(self,x,y,z,w,h,d):
        self.shape([(x+dx*w/2,y+dy*h/2,z+dz*d/2) for dz in (-1,1) for dy in (-1,1) for dx in (-1,1)],CUBE)
    def save(self):
        self.bm.normal_update()
        self.bm.to_mesh(self.obj.data)
        self.obj.data.update()
        self.bm.free()

def improve(prefix):
    objects=load(AUTH/('CentralDistricts/CentralDistricts'+prefix+'.fbx'))
    detail=next(o for o in objects if o.name==prefix+'DyeHouseDetail')
    canopy=next(o for o in objects if o.name==prefix+'DyeHouseRoof')
    tree=BVHTree.FromPolygons([v.co for v in canopy.data.vertices],[p.vertices[:] for p in canopy.data.polygons])
    g=Details(detail)
    if prefix=='Outer':
        # 전면의 판 4개와 양쪽 고정띠만 선택한다. 기존 낮은 난간은 앞쪽에 남는다.
        selected=[v for v in g.bm.verts if 4.348<=v.co.x<=4.495 and 1.079<=v.co.y<=2.122 and -.395<=v.co.z<=.976]
        assert selected
        bmesh.ops.delete(g.bm,geom=selected,context='VERTS')
    def ceiling(x,z):
        co=tree.ray_cast((x,2.38,z),(0,1,0),1.15)[0]
        if co is None: raise ValueError((prefix,x,z))
        return co.y
    # 지붕 아래 수평 천장판 높이 2.69m에서 기존 곡면까지 잇는 뒷면 있는 도리.
    def strip(p,q,width,base):
        x,z=p; X,Z=q
        length=((X-x)**2+(Z-z)**2)**.5
        nx,nz=-(Z-z)/length*width/2,(X-x)/length*width/2
        prev=None
        for i in range(13):
            t=i/12
            xx,zz=x+(X-x)*t,z+(Z-z)*t
            section=[]
            for side in (-1,1):
                a,b=xx+nx*side,zz+nz*side
                top=ceiling(a,b)+.009
                bottom=min(base,top-.07) if base is not None else top-.14
                section.extend([(a,bottom,b),(a,top,b)])
            if prev is not None:
                # 각 구간은 도리 단면 두 개로 닫는다.
                g.shape(prev+section,[(0,1,3,2),(6,7,5,4),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)])
            prev=section
    for x in (2.59,4.26):
        strip((x,-1.53),(x,1.53),.17,2.61)
    for z in (-1.50,1.50):
        strip((2.51,z),(4.37,z),.15,2.61)
    for z in (-1.81,-1.2,-.60,0,.60,1.2,1.81):
        strip((2.56,z),(4.89,z),.12,None)
    # 개방 선반의 다리는 원래 마루 위에, 봉은 두 기둥 안에 걸친다.
    for z in (-.40,.90):
        g.box(4.19,1.15,z,.12,1.72,.09)
    for y in (.88,1.42):
        g.box(4.19,y,.25,.37,.065,1.39)
    g.box(4.19,1.96,.25,.09,.085,1.42)
    g.save()
    return detail

def cloth():
    objects=load(AUTH/'StonegateTown/SpacePass/DyeHouse.fbx')
    linen=next(o for o in objects if o.name.startswith('DyeHouse_Linen'))
    g=Details(linen)
    # 접어 건 작은 색 견본 두 장. 원본의 세로 천과 선반 개구부를 모두 볼 수 있다.
    for center,drop in [(-.13,.28),(.54,.37)]:
        width=.20
        points=[]
        profile=[(4.13,1.96-drop),(4.13,1.99),(4.19,2.015),(4.246,1.99),(4.25,1.96-drop*.72)]
        for j in range(7):
            z=center+(j/6-.5)*width
            wave=sin(j*pi/2)*.009
            for x,y in profile:
                points.append((x+wave,y+wave*.18,z))
        faces=[]
        for j in range(6):
            for k in range(4):
                a=j*5+k
                faces.append((a+5,a+6,a+1,a))
        g.shape(points,faces)
    g.save()
    return linen

def main():
    outer=improve('Outer')
    middle=improve('Middle')
    linen=cloth()
    bpy.ops.object.select_all(action='DESELECT')
    for obj in (outer,middle,linen):
        obj.select_set(True)
    bpy.context.view_layer.objects.active=outer
    bpy.ops.export_scene.fbx(filepath=str(OUT/'DyeHouseFit.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=False,add_leaf_bones=False)
    return [(o.name,len(o.data.vertices),len(o.data.polygons),len(o.data.uv_layers)) for o in (outer,middle,linen)]

if __name__=='__main__':
    print(main())

