"""Blender MCP에서 runpy.run_path(..., run_name='__main__')로 실행한다."""
from pathlib import Path
import runpy
import bpy

root = Path(__file__).resolve().parent
village = runpy.run_path(str(root / 'build.py'))
g = village['bake'].__globals__


def stone(material, x, y, low, high, width, depth, bevel):
    # 세로로 늘린 뒤에도 줄눈이 과하게 넓어지지 않게 높이 방향을 얇게 깎는다.
    rings = []
    for z, inset in [(low, bevel*.48), (low+bevel*.5, 0),
                     (high-bevel*.5, 0), (high, bevel*.48)]:
        a, b, r = width*.5-inset, depth*.5-inset, bevel-inset*.55
        rings.append([(x+u, y+v, z) for u, v in [
            (-a+r,-b),(a-r,-b),(a,-b+r),(a,b-r),
            (a-r,b),(-a+r,b),(-a,b-r),(-a,-b+r)]])
    village['loft'](material, rings)


def footing():
    stone('Slate', 0, 0, -.497, .427, .934, .934, .01)
    for i in range(3):
        z = -.5 + i*.309
        # 짝수 단은 앞뒤로 긴 돌, 홀수 단은 양옆으로 긴 돌을 놓는다.
        for side in (-1, 1):
            for j in (-1, 1):
                x, y = j*.246, side*.406
                if i == 1:
                    stone('Slate', y, x, z, z+.306, .168, .488, .012)
                else:
                    stone('Slate', x, y, z, z+.306, .488, .168, .012)
            for j in (-1, 0, 1):
                x, y = j*.212, side*.406
                if i == 1:
                    stone('Slate', x, y, z, z+.306, .208, .168, .012)
                else:
                    stone('Slate', y, x, z, z+.306, .168, .208, .012)
    stone('Tile', 0, 0, .427, .5, 1, 1, .016)


def run():
    win = bpy.context.window
    old = win.scene
    scene = bpy.data.scenes.new('FootingReview')
    owned = []
    try:
        win.scene = scene
        g['plans']['Footing'] = footing
        g['mats'] = {}
        for key in ('Slate', 'Tile'):
            m = bpy.data.materials.get('Village_'+key)
            if m is None:
                m = village['material'](key)
                owned.append(m)
            g['mats'][key] = m
        ob = village['bake']('Footing', scene)
        bpy.context.view_layer.update()
        coords = {tuple(round(c, 5) for c in v.co) for v in ob.data.vertices}
        assert all((x,-y,z) in coords for x,y,z in coords)
        assert all(abs(abs(c)-.5)<.00001 for p in ob.bound_box for c in p)
        assert not ob.location.length
        village['export']('Footing', ob)
        tests = []
        for h in (.1, 1, 5):
            ob.scale = (2, 1.5, h)
            bpy.context.view_layer.update()
            assert all(abs(a-b)<1e-5 for a,b in zip(ob.dimensions, (2,1.5,h)))
            tests.append(list(ob.dimensions))
        return dict(dimensions=tests, tris=len(ob.data.polygons),
                    slots=[m.name for m in ob.data.materials])
    finally:
        win.scene = old
        for ob in list(scene.objects):
            mesh = ob.data
            bpy.data.objects.remove(ob, do_unlink=True)
            if not mesh.users:
                bpy.data.meshes.remove(mesh)
        bpy.data.scenes.remove(scene)
        for m in owned:
            if not m.users:
                bpy.data.materials.remove(m)


if __name__ == '__main__':
    report = run()
