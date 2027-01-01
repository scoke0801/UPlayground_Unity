"""흑기사의 공중검. Blender에서 실행하면 가드 중심을 원점, 검끝을 +Z로 내보낸다."""
import json
import math
from pathlib import Path

import bmesh
import bpy

IRON, SILVER, GOLD, LIGHT, STEEL, LEATHER, GEM, SHADOW = range(8)
palette = [
    ('흑철', (.022, .018, .052)), ('은날', (.69, .76, .98)),
    ('금테', (.72, .38, .12)), ('발광 홈', (.58, .16, 1)),
    ('청강', (.105, .107, .205)), ('가죽', (.034, .018, .045)),
    ('자수정', (.29, .025, .62)), ('음각', (.006, .003, .019)),
]
points, faces, materials = [], [], []


def face(ids, material):
    faces.append(tuple(ids))
    materials.append(material)


def sweep(rings, bands, cap=IRON):
    """각 단면의 같은 모서리를 잇는다. 종점 하나로 수렴하는 날은 별도로 막는다."""
    previous = None
    for j, ring in enumerate(rings):
        ids = list(range(len(points), len(points) + len(ring)))
        points.extend(ring)
        if previous is None:
            face(ids[::-1], cap)
        else:
            for i, a in enumerate(previous):
                k = (i + 1) % len(previous)
                material = bands(j - 1, i) if callable(bands) else bands[i]
                if len(ids) == 1:
                    face((a, previous[k], ids[0]), material)
                else:
                    face((a, previous[k], ids[k], ids[i]), material)
        previous = ids
    if len(ids) > 1:
        face(ids, cap)


def ridged(rows, profile, bands, axis='z', side=1):
    # 단면을 따라 홈의 폭과 어깨 높이를 함께 줄인다.
    rings = []
    for t, center, width, depth in rows:
        if not width:
            section = [(0, 0)]
        else:
            section = profile
        if axis == 'z':
            rings.append([(side * (center + w*width), h*depth, t) for w, h in section])
        else:
            rings.append([(side * t, h*depth, center + w*width) for w, h in section])
    sweep(rings, bands)


def symmetric(profile, bands):
    half = profile + [(x, -y) for x, y in reversed(profile[1:-1])]
    ring = half + [(-x, -y) for x, y in half]
    sides = bands + bands[::-1]
    return ring, sides + sides


# 광맥이 마름모꼴로 벌어지는 곳은 홈의 양 벽에도 금을 입힌다.
sections = []
for z, width, depth, light, groove, ridge in [
    (0, .067, .03, .1, .18, .34), (.28, .106, .046, .1, .18, .34),
    (.365, .092, .045, .115, .18, .34), (.44, .108, .044, .021, .075, .115),
    (.523, .098, .042, .163, .327, .397), (.58, .091, .041, .095, .23, .29),
    (.68, .088, .039, .021, .067, .112), (.75, .086, .038, .115, .18, .34),
    (1.33, .069, .029, .09, .17, .33), (1.565, .051, .021, .015, .14, .30)
]:
    profile, edges = symmetric([(0, .57), (light, .57), (groove, .82), (ridge, 1),
                                (.72, .61), (1, 0)], [LIGHT, SHADOW, STEEL, IRON, SILVER])
    sections.append([(x*width, y*depth, z) for x, y in profile])
sections.append([(0, 0, 1.82)])
sweep(sections, lambda j, i: GOLD if edges[i] == STEEL and .44 <= sections[j][0][2] < .68 else edges[i])

# 가드 외곽은 손잡이 쪽으로 치켜올린다. 안쪽 갈고리와의 사이가 관통해 보인다.
wing = [(-1, 0), (-.73, .56), (-.48, .71), (-.14, 1), (.69, .52), (1, 0)]
wing += [(x, -y) for x, y in reversed(wing[1:-1])]
trim = [STEEL, GOLD, STEEL, IRON, SILVER]
hook, bevels = symmetric([(0, 1), (.64, .65), (1, 0)], [IRON, GOLD])
for sign in (-1, 1):
    ridged([(.025, .043, .082, .059), (.086, .043, .069, .056),
            (.112, .045, .06, .052), (.139, .041, .052, .047),
            (.161, .035, .047, .044), (.182, .025, .044, .041),
            (.222, .001, .042, .034), (.241, -.015, .043, .031),
            (.259, -.033, .045, .027), (.275, -.055, .045, .023),
            (.29, -.080, .041, .019), (.313, -.135, .032, .012),
            (.333, -.221, 0, 0)], wing, trim + trim[::-1], 'x', sign)
    ridged([(.055, .034, .053, .053), (.105, .064, .042, .043),
            (.152, .100, .029, .03), (.184, .14, .019, .02),
            (.216, .213, 0, 0)], hook, bevels, 'x', sign)
    ridged([(.111, .082, .024, .036), (.178, .12, .033, .037),
            (.215, .135, .029, .03), (.251, .142, .022, .025),
            (.309, .139, .012, .016), (.386, .114, 0, 0)], hook, bevels, 'z', sign)


def turned(rows, count=16):
    rings = []
    for z, radius, tilt, _ in rows:
        ring = []
        for i in range(count):
            a = math.tau*i/count
            ring.append((radius*math.cos(a), radius*math.sin(a), z + tilt*math.cos(a)))
        rings.append(ring)
    sweep(rings, lambda j, i: rows[j][3])


# 비스듬히 겹친 가죽과 자루 양끝의 금속 고리.
grip = [(-.389, .031, 0, IRON), (-.364, .035, 0, LEATHER)]
for j in range(6):
    z = -.344 + j*.043
    r = .028 + .003*(j/5)**2
    grip.extend([(z, r, .012, LEATHER), (z+.006, r+.004, .012, LEATHER),
                 (z+.037, r+.002, .012, SHADOW)])
grip.append((-.064, .034, 0, IRON))
turned(grip)
for z, s in [(-.36, -1), (-.108, 1)]:
    turned([(z+s*t, r, 0, m) for t, r, m in [
        (0, .034, GOLD), (.006, .039, GOLD), (.014, .039, IRON),
        (.02, .035, STEEL), (.047, .051, GOLD), (.056, .052, IRON)]])
pommel, settings = symmetric([(0, 1), (.68, .58), (1, 0)], [IRON, STEEL])
ridged([(-.52, 0, .004, .004), (-.455, 0, .057, .042),
        (-.429, 0, .054, .042), (-.394, 0, .033, .033)], pommel, settings)


def jewel(z, width, top, bottom, base, height):
    # 앞뒤에 동일하게 박은 보석. 금테와 안쪽 벽은 자수정과 경계를 공유한다.
    shape = [(0, -1), (.74, -.40), (1, 0), (.72, .34), (0, 1),
             (-.72, .34), (-1, 0), (-.74, -.40)]
    steps = [(1, 0, STEEL), (.84, .28, IRON), (.69, .35, GOLD),
             (.61, .55, GOLD), (.52, .52, SHADOW), (.45, .43, GEM),
             (.30, .83, LIGHT), (0, 1, LIGHT)]
    for sign in (-1, 1):
        rings = []
        for k, h, _ in steps:
            rings.append([(x*width*k, sign*(base*(1-abs(y)*k) + h*height), z+y*k*(top if y < 0 else bottom))
                          for x, y in (shape if k else [(0, 0)])])
        sweep(rings, lambda j, i: steps[j][2])


# 검신과 가드가 맞물리는 중앙부와 자루 끝의 장식.
ridged([(-.078, 0, .032, .04), (-.015, 0, .089, .055), (.081, 0, .105, .066),
        (.18, 0, .081, .053), (.352, 0, 0, 0)], pommel, settings)
jewel(.069, .111, .16, .291, .027, .091)
jewel(-.446, .052, .068, .062, .021, .044)


def export(mesh):
    # 재료별 UV 띠 안에서 넓은 면을 따라 투영한다. 한 재질에서 여덟 표면을 구분한다.
    uv = mesh.uv_layers.new(name='Trim')
    values = []
    indices, vertices = [], {}
    mesh.calc_loop_triangles()
    for poly in mesh.polygons:
        axis = max(range(3), key=lambda i: abs(poly.normal[i]))
        for i in poly.loop_indices:
            x, y, z = mesh.vertices[mesh.loops[i].vertex_index].co
            u, v = ((y, z), (x, z), (x, y))[axis]
            uv.data[i].uv = ((poly.material_index + .5 + u)/8, (v + .55)/2.4)
    for tri in mesh.loop_triangles:
        for i in tri.loops:
            vertex = mesh.vertices[mesh.loops[i].vertex_index]
            normal = mesh.corner_normals[i].vector
            key = (vertex.index, tuple(normal), tuple(uv.data[i].uv))
            if key not in vertices:
                vertices[key] = len(values)
                values.append((vertex.co[:], normal[:], uv.data[i].uv[:]))
            indices.append(vertices[key])
    def channel(i):
        return [dict(zip('xyz', (round(v, 7) for v in item[i]))) for item in values]
    return dict(points=channel(0), normals=channel(1), uv=channel(2), indices=indices)


def build(mesh):
    mesh.from_pydata(points, [], faces)
    for name, rgb in palette:
        mat = bpy.data.materials.new(name)
        mat.diffuse_color = (*rgb, 1)
        mesh.materials.append(mat)
    for poly, material in zip(mesh.polygons, materials):
        poly.material_index = material
        poly.use_smooth = material == LEATHER
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
    assert all(f.calc_area() > 1e-9 for f in bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    assert not mesh.validate()


def generate(path):
    mesh = bpy.data.meshes.new('EclipseEdge')
    try:
        build(mesh)
        source = export(mesh)
        path.write_text(json.dumps(source, separators=(',', ':')), encoding='utf-8')
        return dict(triangles=len(source['indices'])//3, vertices=len(source['points']),
                    extent=[(min(v.co[i] for v in mesh.vertices), max(v.co[i] for v in mesh.vertices))
                            for i in range(3)], bytes=path.stat().st_size)
    finally:
        created = list(mesh.materials)
        bpy.data.meshes.remove(mesh)
        for mat in created:
            bpy.data.materials.remove(mat)


result = generate(Path(__file__).with_suffix('.json'))
