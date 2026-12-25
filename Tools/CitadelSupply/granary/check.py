"""원본과 교체 파일의 앵커, UV, 중앙 반입 통로의 충돌면을 비교한다."""
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
import bpy,json

src=Path(__file__).resolve().parent
root=src.parents[2]
out={}
def inspect_lane(ob):
    # 양 가장자리를 포함해 폭 1.95m를 5cm 간격으로 검사한다.
    mesh=ob.data
    bvh=BVHTree.FromPolygons([ob.matrix_world@vert.co for vert in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
    checks=0
    for i in range(40):
        x=3.65-.975+.05*i
        for j in range(111):
            y=-2.47+.05*j
            pos,_,_,_=bvh.ray_cast(V((x,y,.145)),V((0,0,1)),1.95)
            assert pos is None,(ob.name,x,y,pos)
            checks+=1
    return checks
assert not bpy.context.scene.objects
for path in [src/'Granary.fbx',root/'Assets/08.Models/Environment/CitadelExpansion/RB_Granary.fbx']:
    scene=bpy.data.scenes.new(path.stem)
    bpy.context.window.scene=scene
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    obs=list(scene.objects)
    command=next(o for o in obs if o.name.startswith('Entry'))
    stats=out[path.stem]={'entry':list(command.matrix_world.translation),'lod':{},'collision':0}
    for ob in obs:
        if ob.type!='MESH':continue
        mesh=ob.data
        if ob.name.startswith('COL_'):
            stats['collision']+=len(mesh.loop_triangles)
            if path.stem!='Granary':continue
            # FBX의 Y 회전을 원래 제작 좌표로 되돌리기 위해 월드 행렬을 적용한다.
            bvh=BVHTree.FromPolygons([ob.matrix_world@vert.co for vert in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
            checks=0
            for x0,y0,y1 in [(-2.81,-3.42,1.96),(3.65,-2.47,2.94)]:
                for i in range(51):
                    for side in (-.35,0,.35):
                        x=x0+side
                        y=y0+(y1-y0)*i/50
                        pos,_,_,_=bvh.ray_cast(V((x,y,.145)),V((0,0,1)),1.95)
                        assert pos is None,(x,y,pos)
                        checks+=1
            stats['clearVerticalRays']=checks
            stats['loadingLane']={'width_m':1.95,'collisionRays':inspect_lane(ob)}
        elif ob.name.startswith(('VIS_','Lime_')):
            item={'triangles':len(mesh.loop_triangles)}
            stats['lod'][ob.name]=item
            if path.stem=='Granary':
                uv=mesh.uv_layers.active.data
                flat=0
                for tri in mesh.loop_triangles:
                    a,b,c=[V(uv[i].uv) for i in tri.loops]
                    flat+=abs((b-a).cross(c-a))<1e-10
                item.update(flatUV=flat,materials=[m.name for m in mesh.materials],scale=list(ob.scale))
                expect='Guild_Plaster' if ob.name.startswith('Lime_') else 'Supply'
                assert item['materials']==[expect],(ob.name,item['materials'])
                assert all(p.material_index==0 for p in mesh.polygons)
                item['loadingLaneRays']=inspect_lane(ob)
    print(path.name,stats['entry'],stats['collision'])
print(out['Granary'])
assert (V(out['Granary']['entry'])-V(out['RB_Granary']['entry'])).length<.001
assert all(item['flatUV']==0 for item in out['Granary']['lod'].values())
group=out['Granary']['lod']
assert len(group)==6 and out['Granary']['collision']==468
for i,expected in enumerate((97072,32804,9380)):
    assert sum(group[f'{prefix}_Granary_LOD{i}']['triangles'] for prefix in ('VIS','Lime'))==expected
(src/'metrics.json').write_text(json.dumps(out,indent=2))
