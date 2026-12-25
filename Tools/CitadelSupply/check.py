"""Blender의 빈 세션에서 내보낸 파일을 재임포트해 치수, 재질과 UV 면적을 검증한다."""
import bpy
from pathlib import Path
from mathutils import Vector

base = Path(__file__).resolve().parent
assert not bpy.context.scene.objects
bpy.ops.import_scene.fbx(filepath=str(base / 'export/WeighHouse.fbx'))
result = {}
for ob in bpy.context.scene.objects:
    me = ob.data
    uv = me.uv_layers.active.data
    bad = 0
    for tri in me.loop_triangles:
        a, b, c = [Vector(uv[i].uv) for i in tri.loops]
        bad += abs((b-a).cross(c-a)) < 1e-10
    result[ob.name] = dict(size=list(ob.dimensions), tris=len(me.loop_triangles),
                           flat_uv=bad, material=[m.name for m in me.materials],
                           position=list(ob.location), scale=list(ob.scale))
print(result)
assert len(result) == 3
assert all(r['flat_uv'] == 0 and r['material'] == ['Supply'] for r in result.values())
if (base / 'export/Lantern.fbx').exists():
    bpy.ops.import_scene.fbx(filepath=str(base / 'export/Lantern.fbx'))
    lamps = [o for o in bpy.context.scene.objects if o.name.startswith('Lantern_LOD')]
    assert len(lamps) == 3
    for ob in lamps:
        me = ob.data
        assert [m.name.split('.')[0] for m in me.materials] == ['Supply','Paper']
        uv = me.uv_layers.active.data
        for tri in me.loop_triangles:
            a, b, c = [Vector(uv[i].uv) for i in tri.loops]
            assert abs((b-a).cross(c-a)) >= 1e-10
        print(ob.name, len(me.loop_triangles), list(ob.dimensions), list(ob.scale))
if (base / 'export/Fittings.fbx').exists():
    bpy.ops.import_scene.fbx(filepath=str(base / 'export/Fittings.fbx'))
    for name in ('PlankDeck','WeaponPeg'):
        ob=bpy.context.scene.objects[name]
        me=ob.data
        assert [m.name.split('.')[0] for m in me.materials] == ['Supply']
        assert all(abs(x-1)<1e-5 for x in ob.dimensions)
        assert (Vector(ob.bound_box[0])+Vector(ob.bound_box[6])).length<1e-5
        uv=me.uv_layers.active.data
        for tri in me.loop_triangles:
            a,b,c=[Vector(uv[i].uv) for i in tri.loops]
            assert abs((b-a).cross(c-a))>=1e-10
        print(ob.name,len(me.loop_triangles),list(ob.dimensions))
