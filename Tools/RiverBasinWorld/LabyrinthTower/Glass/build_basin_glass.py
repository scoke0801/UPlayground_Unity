"""구름탑 수조 전면 곡유리와 금속 창틀. Blender MCP에서 runpy.run_path로 실행한다."""
import bpy
from math import cos, sin, tau
from pathlib import Path
import json

folder = Path(__file__).resolve().parent
start, stop = 3.0, tau + .15
steps = 48
vertices, faces, indices = [], [], []


def arc(profile, material, a=start, b=stop, n=steps, closed=True):
    # 단면은 안쪽 아래부터 바깥쪽 위로 돈다. 유리의 법선은 수조 바깥을 향한다.
    rings = []
    for i in range(n + 1):
        angle = a + (b-a)*i/n
        rings.append(list(range(len(vertices), len(vertices)+len(profile))))
        vertices.extend((r*cos(angle), r*sin(angle), z) for r,z in profile)
    for left, right in zip(rings, rings[1:]):
        for j in range(len(profile) if closed else len(profile)-1):
            k = (j+1) % len(profile)
            faces.append([left[j],right[j],right[k],left[k]])
            indices.append(material)
    if closed:
        faces.extend((rings[0],rings[-1][::-1]))
        indices.extend((material,material))


# 수면이 겹쳐 검어지지 않게 유리만 단면이다. 아래 턱과 위 고리는 원래 기단과 프레임 안으로 물린다.
arc([(2.391,.722),(2.391,2.21)],0,closed=False)
arc([(2.374,.694),(2.544,.694),(2.544,.73),(2.511,.749),
     (2.436,.749),(2.42,.77),(2.374,.77),(2.365,.754)],1)
arc([(2.376,2.18),(2.421,2.18),(2.436,2.202),(2.504,2.202),
     (2.528,2.219),(2.528,2.255),(2.367,2.255),(2.367,2.19)],1)
# 13개 기둥 뒤의 가는 지지대가 유리의 세로 이음매를 덮는다.
for i in range(13):
    angle = start+(stop-start)*i/12
    half = .016 if i in (0,12) else .009
    arc([(2.383,.74),(2.492,.74),(2.492,2.221),(2.383,2.221)],1,
        angle-half,angle+half,1)

scene = bpy.data.scenes.new('BasinGlassPreview')
mesh = bpy.data.meshes.new('BasinGlass')
obj = bpy.data.objects.new('BasinGlass',mesh)
scene.collection.objects.link(obj)
materials = []
try:
    for name,col in [('BasinGlassPane',(.35,.73,.75,.2)),('BasinGlassTrim',(.55,.31,.09,1))]:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = col
        materials.append(mat)
        mesh.materials.append(mat)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    assert not mesh.validate()
    for p,slot in zip(mesh.polygons,indices):
        p.material_index = slot
        p.use_smooth = slot == 0
        assert p.area > 1e-7
        if slot == 0:
            assert p.normal.dot(p.center) > 2.36
    mesh.update()
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.new(name='UVMap')
    for p in mesh.polygons:
        u = mesh.vertices[p.vertices[1]].co-mesh.vertices[p.vertices[0]].co
        u.normalize()
        v = p.normal.cross(u)
        for i in p.loop_indices:
            pt = mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv = (pt.dot(u),pt.dot(v))
    # OBJ는 Blender의 Y 위쪽 내보내기와 동일하게 두고 JSON만 Unity 왼손 좌표계로 바꾼다.
    data = dict(vertices=[],normals=[],uv=[],glass=[],trim=[])
    obj_lines = ['o BasinGlass']
    for loop in mesh.loops:
        x,y,z = mesh.vertices[loop.vertex_index].co
        a,b,c = mesh.corner_normals[loop.index].vector
        u,v = uv.data[loop.index].uv
        data['vertices'].extend((-x,z,-y))
        data['normals'].extend((-a,c,-b))
        data['uv'].extend((u,v))
        obj_lines.extend((f'v {x:.7f} {z:.7f} {-y:.7f}',f'vn {a:.7f} {c:.7f} {-b:.7f}',f'vt {u:.6f} {v:.6f}'))
    for slot,key in enumerate(('glass','trim')):
        obj_lines.append('usemtl '+materials[slot].name)
        for tri in mesh.loop_triangles:
            if tri.material_index != slot:
                continue
            i,j,k = tri.loops
            data[key].extend((i,k,j))
            obj_lines.append('f '+' '.join(f'{idx}/{idx}/{idx}' for idx in (i+1,j+1,k+1)))
    for key in ('vertices','normals','uv'):
        data[key] = [round(f,7) for f in data[key]]
    (folder/'BasinGlass.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf-8')
    (folder/'BasinGlass.obj').write_text('\n'.join(obj_lines)+'\n',encoding='ascii')
    stats = {k:len(v) for k,v in data.items()}
finally:
    bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.meshes.remove(mesh)
    bpy.data.scenes.remove(scene)
    for material in materials:
        bpy.data.materials.remove(material)
