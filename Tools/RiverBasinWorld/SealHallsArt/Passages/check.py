"""기존 건물과 이음 양쪽, 개구부 경계, 마당 좌석 및 측면의 막힘 검사."""
import bpy, json
from pathlib import Path
from mathutils.bvhtree import BVHTree
root=Path(__file__).parent
scene=bpy.data.scenes['SealPassages_Workshop']
with bpy.data.libraries.load(str(root.parent/'SealHalls.blend')) as (src,dst):
    dst.objects=[n for n in src.objects if n.startswith(('Floor_','Wall_','Roof_','Decor_'))]
all_objects=dst.objects
def bv(obj):
    return BVHTree.FromPolygons([v.co[:] for v in obj.data.vertices],[p.vertices[:] for p in obj.data.polygons],all_triangles=True)
trees={ob.name:bv(ob) for ob in list(scene.objects)+all_objects}
jobs={'North':((0,1),'Library',60,-7,13,33,51),'West':((-1,0),'Vestibule',64,-14,7,33,55),'East':((1,0),'Gallery',56,-7,7,32,48),'South':((0,-1),'Crypt',52,-6.5,6.5,31,45)}
checks={}
for corridor,((ex,ez),sat,end,low,high,start,finish) in jobs.items():
    def cast(obj,x,d,h,dx,dd,dh,limit):
        def p(a,b,c):
            return (-a*abs(ez)-b*ex,-a*abs(ex)-b*ez,c)
        names=[]
        for name,tree in trees.items():
            suffix=name.split('_')[-1]
            if suffix not in (corridor,'Sanctum',sat): continue
            if not name.startswith(obj):continue
            offset=end-24 if suffix==sat else 0
            pos,normal,index,dist=tree.ray_cast(p(x,d-offset,h),p(dx,dd,dh),limit)
            if index is not None:names.append([name,round(dist,4)])
        return names
    clearance=[]
    floor=[]
    breaches=[]
    inward=[]
    blocked=[]
    for x in [-2.95,-2,0,2,2.95]:
        for h in [.1,1.8,5.97]:
            hits=cast(('Wall','Decor','Roof'),x,20,h,0,1,0,end-17)
            if hits:clearance.append((x,h,hits))
        for d in [23.99,24.01,end-.01,end+.01]:
            hits=cast('Floor',x,d,1,0,0,-1,2)
            if not hits or hits[0][1]!=1:floor.append((x,d,hits))
    for i in range(1,(end-24)*10):
        d=24+i/10
        for s in (-1,1):
            hits=cast('Wall',0,d,5.49,s,0,0,26)
            if not hits:breaches.append((d,s))
    for i in range(start*2,finish*2+1):
        d=i/2
        for h in [.15,1.7,3.3]:
            hits=cast(('Wall','Decor'),low,d,h,1,0,0,high-low)
            if hits:blocked.append((d,h,hits))
    checks[corridor]=dict(floor_misses=floor,clearance_hits=clearance,side_wall_misses=breaches,rect_hits=blocked)
for obj in all_objects:
    mesh=obj.data
    if obj.users==0:
        bpy.data.objects.remove(obj)
        if not mesh.users:bpy.data.meshes.remove(mesh)
checks['mesh_summary']={o.name:dict(triangles=len(o.data.polygons),uv=len(o.data.uv_layers.active.data),materials=[m.name for m in o.data.materials]) for o in scene.objects}
(root/'Audit.json').write_text(json.dumps(checks,indent=2),encoding='utf-8')
checks.pop('mesh_summary')
result={k:{s:len(v) for s,v in vals.items()} for k,vals in checks.items()}
