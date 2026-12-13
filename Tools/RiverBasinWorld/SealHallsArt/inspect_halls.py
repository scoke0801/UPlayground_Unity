"""작업 장면의 접점, 유효 통로, 석관실 다리 단면을 단위 미터로 검사한다."""
import bpy,json
from mathutils import Vector
from pathlib import Path
scene=bpy.data.scenes['SealHalls_Workshop']
from mathutils.bvhtree import BVHTree
objects=list(scene.objects)
trees={o: BVHTree.FromPolygons([v.co[:] for v in o.data.vertices],[p.vertices[:] for p in o.data.polygons],all_triangles=True) for o in objects}
ground=[o for o in objects if o.name.startswith('Floor_')]
walls=[o for o in objects if o.name.startswith(('Wall_','Roof_','Decor_'))]
def test(items,p,dir,distance):
    hits=[]
    for o in items:
        pos,n,idx,dist=trees[o].ray_cast(p,dir,distance)
        if pos is not None:hits.append((o.name,round(dist,3)))
    return hits
def y_surface(x,z):
    return round(2-min([d for o,d in test(ground,(-x,-z,2),(0,0,-1),4)],default=999),3)

result={}
for x,z in [(1,0),(0,1),(-1,0),(0,-1)]:
    hits=[]
    for t in (-2.94,0,2.94):
        for h in (.15,1.8,4,5.98):
            hits.extend(test(walls,(-x*49+z*t,-z*49-x*t,h),(x,z,0),36))
    heights=[y_surface(x*d,z*d) for d in (47.99,24.01,23.99,23,22.01,21.99,19,5)]
    result[str((x,z))]={'hits':hits,'floor':heights}
result['Crypt']={str(x):y_surface(x,-36) for x in (5.99,6.01,8,9.99,10.01)}
result['UV']={o.name:len(o.data.uv_layers[0].data) for o in objects}
result['extents']={o.name:[list(o.bound_box[0]),list(o.bound_box[6])] for o in objects}
result['materials']={slot.name:[node.image.name for node in slot.node_tree.nodes if node.type=='TEX_IMAGE'] for o in objects for slot in o.data.materials}
(Path(__file__).parent/'Inspection.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
result.pop('extents')
result.pop('UV')
