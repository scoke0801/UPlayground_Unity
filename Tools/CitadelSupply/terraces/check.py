# 재반입 후 돌단의 치수, 상판 높이, 재질 분리, UV를 검사한다.
import bpy,sys,json
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
src=Path(__file__).resolve().parent
data={}
for name in ('JarShelfA','JarShelfB','JarShelfC'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(src/(name+'.fbx')),use_image_search=False)
    s=bpy.context.scene
    report=data[name]={'lod':[0,0,0]}
    assert len(s.objects)==7
    for obj in s.objects:
        m=obj.data
        m.calc_loop_triangles()
        tris=len(m.loop_triangles)
        pts=[obj.matrix_world@p.co for p in m.vertices]
        span=V([max(p[k] for p in pts)-min(p[k] for p in pts) for k in range(3)])
        item=report[obj.name]=dict(triangles=tris,size=list(span))
        if obj.name.startswith('COL_'):
            assert obj.name=='COL_'+name
        else:
            assert len(m.materials)==1
            expected='Supply' if obj.name.startswith('VIS_') else 'Guild_Stone'
            assert m.materials[0].name==expected
            item['material']=expected
            coords=m.uv_layers.active.data
            count=0
            for tri in m.loop_triangles:
                p,q,r=[V(coords[k].uv) for k in tri.loops]
                count+=abs((q-p).cross(r-p))<1e-10
            item['flatUV']=count
            report['lod'][int(obj.name[-1])]+=tris
        if not obj.name.startswith('VIS_'):
            assert abs(max(p.z for p in pts)-.18)<.0001
            assert abs(min(p.z for p in pts)+1)<.0001
            assert (span-V((2.65,1.8,1.18))).length<.0001
            tree=BVHTree.FromPolygons(pts,[p.vertices[:] for p in m.polygons])
            samples=[]
            for i in range(51):
                for j in range(33):
                    hit=tree.ray_cast(((i-25)*.05,(j-16)*.05,1),(0,0,-1),2)
                    assert hit[0] and hit[1].z>0
                    samples.append(hit[0].z)
            item.update(topRays=len(samples),topHits=sum(abs(z-.18)<.0001 for z in samples))
    print(name,report['lod'],sum(r['flatUV'] for r in report.values() if 'flatUV' in r))
(src/'metrics.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
