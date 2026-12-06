"""내보낸 FBX의 각 벽면에서 천장~처마 사이로 정면·상향 광선을 보내 단면 가림을 검사한다."""
import ast,json,sys
from pathlib import Path
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

base=Path(__file__).resolve().parent
out=base/'Export'
tree=ast.parse((base/'build.py').read_text(encoding='utf8'))
def specs():
    result={}
    for fn in tree.body:
        if not isinstance(fn,ast.FunctionDef):continue
        for expr in ast.walk(fn):
            if not isinstance(expr,ast.Call) or not isinstance(expr.func,ast.Name):continue
            if expr.func.id!='pavilion':continue
            name,x,y,w,d,h=[ast.literal_eval(v) for v in expr.args[:6]]
            result[name]=(x,y,w,d,h)
    return result
def bvh(o):
    return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[p.vertices[:] for p in o.data.polygons])
results=[]
for f in sorted(out.glob('RB_*.fbx')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(f),use_image_search=False)
    objs=bpy.context.selected_objects
    for name,(x,y,w,d,h) in specs().items():
        found=[o for o in objs if o.name.startswith('VIS_'+name+'Roof_Linen')]
        if not found: continue
        roof=bvh(found[0])
        wall=bvh(next(o for o in objs if o.name.startswith('VIS_'+name+'Shell_Timber')))
        side_results=[]
        for nx,ny,side in [(1,0,'east'),(-1,0,'west'),(0,1,'north'),(0,-1,'south')]:
            failures=[]
            count=0
            for i in range(45):
                t=(i+.5)/45-.5
                px=x+(w*nx/2 if nx else w*t)
                py=y+(d*ny/2 if ny else d*t)
                top=roof.ray_cast((px,py,h+10),(0,0,-1))[0].z
                if top<h+.025:continue
                for j in range(9):
                    zz=h+.016+(top-h-.020)*(j+.5)/9
                    for slope in (-.12,0,.25):
                        direction=Vector((-nx,-ny,slope)).normalized()
                        target=Vector((px,py,zz))
                        start=target-direction*.76
                        p,n,idx,dist=wall.ray_cast(start,direction,.86)
                        count+=1
                        if p is None or n.dot(direction)>=0: failures.append((round(px,3),round(py,3),round(zz,3),slope))
            side_results.append(dict(side=side,rays=count,failures=len(failures),examples=failures[:2]))
        results.append(dict(fbx=f.name,roof=name,sides=side_results))
(out/'roof-closure-audit.json').write_text(json.dumps(results,indent=2),encoding='utf8')
print('ROOF_CHECK',len(results),sum(v['rays'] for r in results for v in r['sides']),sum(v['failures'] for r in results for v in r['sides']))

