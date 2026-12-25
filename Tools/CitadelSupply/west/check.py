# 배경 Blender에서 제작 파일을 다시 읽어 양쪽 입구의 보행 폭과 슬롯, UV를 확인한다.
from pathlib import Path
import bpy,json
from mathutils.bvhtree import BVHTree
from mathutils import Vector as V
src=Path(__file__).resolve().parent
assert not bpy.context.scene.objects
out={}
for name,lanes in [('CourtHomes',[(-3.53,-4.55,2.2),(3.75,-3.1,2.2)]),('Stable',[(-.95,-3.6,3.),(5.74,-3.35,2.)])]:
    scene=bpy.data.scenes.new(name)
    bpy.context.window.scene=scene
    bpy.ops.import_scene.fbx(filepath=str(src/(name+'.fbx')),use_image_search=False)
    report=out[name]={}
    assert len(scene.objects)==8
    for ob in scene.objects:
        if ob.type!='MESH':
            assert ob.name.startswith('Entry')
            report['Entry']=list(ob.matrix_world.translation)
            continue
        mesh=ob.data
        data=report[ob.name]={'triangles':len(mesh.loop_triangles),'size':list(ob.dimensions)}
        if not ob.name.startswith('COL_'):
            expected='Supply' if ob.name.startswith('VIS_') else 'Guild_Plaster'
            data['material']=mesh.materials[0].name.split('.')[0]
            assert data['material']==expected and len(mesh.materials)==1
            assert all(abs(f-1)<.00001 for f in ob.scale)
            uv=mesh.uv_layers.active.data
            n=0
            for tri in mesh.loop_triangles:
                a,b,c=(V(uv[k].uv) for k in tri.loops)
                n+=abs((b-a).cross(c-a))<1e-10
            data['flatUV']=n
        bvh=BVHTree.FromPolygons([ob.matrix_world@v.co for v in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
        hits=[]
        for center,start,end in lanes:
            for i in range(23):
                x=center+(i-11)*.05
                for j in range(121):
                    y=start+j*(end-start)/120
                    p=bvh.ray_cast(V((x,y,.14)),V((0,0,1)),1.96)[0]
                    if p is not None:hits.append(list(p))
        data['blocked']=len(hits)
        data['rays']=23*2*121
        print(ob.name,data.get('flatUV'),len(hits),hits[:1])
    scene=bpy.data.scenes.new('원본'+name)
    bpy.context.window.scene=scene
    bpy.ops.import_scene.fbx(filepath=str(src.parents[2]/('Assets/08.Models/Environment/CitadelExpansion/RB_'+name+'.fbx')),use_image_search=False)
    orig=next(o.matrix_world.translation for o in scene.objects if o.name.startswith('Entry'))
    assert (orig-V(report['Entry'])).length<.001
    report['lanes']=lanes
(src/'metrics.json').write_text(json.dumps(out,indent=2),encoding='utf8')
assert all(not d['blocked'] and not d.get('flatUV',0) for report in out.values() for d in report.values() if isinstance(d,dict))
