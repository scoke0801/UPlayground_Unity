"""표정 영상에 사용한 본과 키의 동시 변형을 Blender에서 프레임별로 다시 평가한다."""
from pathlib import Path
import sys,bpy,json,hashlib
import numpy as np
from mathutils.bvhtree import BVHTree
assert bpy.app.background
sys.path.insert(0,str(Path(__file__).resolve().parent))
if '--' not in sys.argv:sys.argv.append('--')
assert sys.argv[-1]=='--'
import dew_motion as motion
import dew_audit as audit
out=motion.out
sc=motion.sc
def triangulate(mesh):
    tri=np.empty(3*len(mesh.loop_triangles),dtype=np.int32)
    mesh.loop_triangles.foreach_get('vertices',tri)
    return tri.reshape(-1,3)
def points(obj,graph):
    ob=obj.evaluated_get(graph)
    v=np.empty(len(ob.data.vertices)*3,'f')
    ob.data.vertices.foreach_get('co',v)
    matrix=np.array(ob.matrix_world,dtype=float)
    return v.reshape(-1,3)@matrix[:3,:3].T+matrix[:3,3]
objects={k:sc.objects['MH_'+k] for k in ['Head','Hair','Wear','Body']}
tri={k:triangulate(o.data) for k,o in objects.items()}
head=tri['Head']
idx=head.min(1)
skin=head[(idx<8009)|(idx>=14245)].tolist()
parts=[p for p in audit.components(objects['Head'].data) if p[0]!=0]
# 두피 안쪽과 목의 겹침은 중립 자세에서 의도된 것이므로 나머지를 따로 검사한다.
outer=tri['Hair'][tri['Hair'].min(1)>=792].tolist()
all_hair=tri['Hair'].tolist()
def tree(v,t):return BVHTree.FromPolygons(v,t,all_triangles=True)
report=dict(blend_sha256=hashlib.sha256((out/'Maehwa.blend').read_bytes()).hexdigest(),
    motion_sha256=hashlib.sha256(Path(motion.__file__).read_bytes()).hexdigest(),frames=240,
    skin_self={},component_self={},hair_wear={},hair_body_excluding_scalp={})
for i in range(240):
    motion.frame('Expression',i,240)
    bpy.context.view_layer.update()
    graph=bpy.context.evaluated_depsgraph_get()
    v={k:points(o,graph) for k,o in objects.items()}
    hits=audit.intersections(v['Head'],skin)
    if hits:report['skin_self'][i]=len(hits)
    extra=audit.check_components(v['Head'],parts)
    if extra:report['component_self'][i]=extra
    for k,t,label in [('Wear',all_hair,'hair_wear'),('Body',outer,'hair_body_excluding_scalp')]:
        crossings=tree(v['Hair'],t).overlap(tree(v[k],tri[k].tolist()))
        if crossings:report[label][i]=len(crossings)
    if i%30==29:print(i+1,{k:len(x) for k,x in report.items() if isinstance(x,dict)},flush=True)
(out/'timeline.json').write_text(json.dumps(report,indent=2))
