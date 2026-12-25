# 재반입 후 원점, 재질 분리, 주요 동선의 몸통 및 머리 공간을 검사한다.
import bpy,sys,json
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
src=Path(__file__).resolve().parent
data={}
for name,(x0,y0,a,b) in {'WashCourt':(-2.15,-1.02,-4.1,2.3),'WorkShed':(.26,-1.45,-2.3,1.6),'MarketArcade':(0,-1.63,-2.5,1.36)}.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(src/(name+'.fbx')),use_image_search=False)
    s=bpy.context.scene
    report=data[name]={'lod':[0,0,0]}
    assert len(s.objects)==8
    for obj in s.objects:
        if obj.type=='EMPTY':
            p=obj.matrix_world.translation
            assert obj.name=='Entry' and (p-V((x0,y0,.02))).length<.001
            report['Entry']=list(p)
            continue
        m=obj.data
        m.calc_loop_triangles()
        tris=len(m.loop_triangles)
        item=report[obj.name]=dict(triangles=tris,size=list(obj.dimensions))
        if obj.name.startswith('COL_'):
            assert obj.name=='COL_'+name
        else:
            assert len(m.materials)==1
            expected='Supply' if obj.name.startswith('VIS_') else 'Guild_Plaster'
            assert m.materials[0].name==expected
            item['material']=expected
            coords=m.uv_layers.active.data
            count=0
            for tri in m.loop_triangles:
                p,q,r=[V(coords[k].uv) for k in tri.loops]
                count+=abs((q-p).cross(r-p))<1e-10
            item['flatUV']=count
            report['lod'][int(obj.name[-1])]+=tris
        tree=BVHTree.FromPolygons([obj.matrix_world@p.co for p in m.vertices],[p.vertices[:] for p in m.polygons])
        blocked=[]
        for i in range(29):
            for j in range(101):
                x=x0+(i-14)*.05
                y=a+(b-a)*j/100
                if tree.ray_cast((x,y,.151),(0,0,1),1.81)[0] is not None:blocked.append((x,y))
        item['blocked']=len(blocked)
        item['rays']=2929
        if blocked:print(name,obj.name,blocked[:2])
    print(name,report['lod'],sum(r['flatUV'] for r in report.values() if 'flatUV' in r))
(src/'metrics.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
