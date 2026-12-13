"""미궁탑 삼중 천구의. Blender MCP에서 runpy.run_path로 실행한다.

Unity의 바닥 원점에 Base를 놓고 나머지 네 메시의 피벗을 위로 2.06m 옮긴다.
세 축의 기울기와 위상은 재생 시점에서만 바꾼다.
"""
from pathlib import Path
from math import cos, sin, tau, pi
import json
import bpy
import bmesh
from mathutils import Vector


FOLDER = Path(__file__).resolve().parent
BRONZE, GOLD, LIGHT = range(3)
NAMES = ('bronze', 'gold', 'light')
PALETTE = ((.18, .074, .026, 1), (.91, .50, .105, 1), (.38, .97, 1, 1))
verts, faces, slots = [], [], []
objects, materials, stats = [], [], {}


def arc(a, r, h, offset=0):
    return r*cos(a)-offset*sin(a), r*sin(a)+offset*cos(a), h


def face(indices, slot):
    faces.append(indices)
    slots.append(slot)


def collar(section, colors, n):
    # 폐단면을 한 바퀴 회전한다. 모서리만 금빛으로 잘라 중거리에서도 띠 경계를 구분한다.
    size = len(section)
    first = len(verts)
    for i in range(n):
        verts.extend(arc(i*tau/n, r, h) for r,h in section)
    for i in range(n):
        left, right = first+i*size, first+(i+1)%n*size
        for j in range(size):
            k = (j+1)%size
            face([left+j,right+j,right+k,left+k], colors[j])


def plaque(a, outline, lo, hi, mat):
    # 방사 방향으로 늘인 눈금과 나침반 촉. 앞뒤에서 동일하게 보인다.
    size = len(outline)
    first = len(verts)
    for h in (lo,hi):
        verts.extend(arc(a,r,h,t) for r,t in outline)
    face(list(range(first,first+size))[::-1],mat)
    face(list(range(first+size,first+2*size)),mat)
    for j in range(size):
        k = (j+1)%size
        face([first+j,first+k,first+k+size,first+j+size],mat)


def wheel(radius, half, count, divisions, style):
    # 반지름은 띠 중심선이다. 안쪽과 바깥쪽 극점 장식 사이에는 회전 여유를 둔다.
    w = half
    r = radius
    profile = [(r-w,-.65*w),(r-.70*w,-w),(r+.70*w,-w),(r+w,-.65*w),
               (r+w,.65*w),(r+.70*w,w),(r-.70*w,w),(r-w,.65*w)]
    color = GOLD if style==1 else BRONZE
    bevel = BRONZE if style==1 else GOLD
    collar(profile,[bevel,color,bevel,color,bevel,color,bevel,GOLD],count)
    for i in range(divisions):
        a = tau*i/divisions
        if i%(divisions//4)==0:
            # 4개 극점의 마름모 황동 돌기와 작은 광석.
            d = w*1.7
            plaque(a,[(r-d,0),(r,-d),(r+d,0),(r,d)],-1.17*w,1.17*w,GOLD)
            plaque(a,[(r-w*.81,0),(r,-w*.81),(r+w*.81,0),(r,w*.81)],-1.38*w,1.38*w,LIGHT)
        else:
            span = 1.34 if i%3==0 else .82
            tw = .45*w if i%3==0 else .27*w
            plaque(a,[(r-span*w,-tw),(r+.8*w,-tw),(r+.8*w,tw),(r-span*w,tw)],
                   -1.06*w,1.06*w,bevel)


def star():
    # 말단은 긴 네 방향과 짧은 네 방향을 교차하고 앞뒤에 빛나는 팔각정을 넣는다.
    for i in range(16):
        r = .227 if i%4==0 else .173 if i%2==0 else .075
        verts.append(arc(i*tau/16,r,0))
    for side in (-1,1):
        begin = len(verts)
        verts.extend(arc(i*tau/16,.070,side*.048) for i in range(16))
        for i in range(16):
            j = (i+1)%16
            face([i,j,begin+j,begin+i],LIGHT if i%2==0 else GOLD)
        face(list(range(begin,begin+16)),GOLD)
    collar([(.064,-.067),(.079,-.047),(.079,.047),(.064,.067)], [GOLD,BRONZE,GOLD,BRONZE],8)
    first = len(verts)
    verts.extend(arc(i*tau/8,.076,0) for i in range(8))
    for h in (-.136,.136):
        idx = len(verts)
        verts.append((0,0,h))
        for i in range(8):
            face([first+i,first+(i+1)%8,idx],LIGHT)


def socket():
    # 1.43m 받침 위에 황동 테두리를 씌우고 가운데 회전축을 올린다.
    collar([(.488,1.426),(.62,1.426),(.62,1.464),(.595,1.496),(.511,1.496),(.488,1.48)],
           [BRONZE,BRONZE,GOLD,BRONZE,GOLD,GOLD],40)
    collar([(.031,1.53),(.112,1.53),(.112,1.59),(.062,1.64),(.037,1.665),
            (.037,2.037),(.031,2.037)],[BRONZE,GOLD,BRONZE,GOLD,BRONZE,GOLD,BRONZE],12)
    for i in range(16):
        a = i*tau/16
        plaque(a,[(.514,-.015),(.593,-.022),(.593,.022),(.514,.015)],1.49,1.50,GOLD)
    # 1.18m 원형 기단 바깥으로 나침반의 긴 방향침이 뻗는다.
    collar([(1.19,.006),(1.217,.006),(1.217,.021),(1.19,.021)],
           [BRONZE,BRONZE,GOLD,BRONZE],48)
    for i in range(32):
        a = i*tau/32
        if i%4==0:
            tip = 1.44 if i%8==0 else 1.385
            plaque(a,[(1.04,0),(1.223,-.089),(tip,0),(1.223,.089)],.007,.024,BRONZE)
            plaque(a,[(1.192,0),(1.232,-.040),(tip-.037,0),(1.232,.040)],.023,.027,GOLD)
        else:
            end = 1.318 if i%2==0 else 1.268
            plaque(a,[(1.218,-.022),(end,0),(1.218,.022)],.007,.02,GOLD if i%2==0 else BRONZE)


def finish(name):
    mesh = bpy.data.meshes.new('Cloudspire_'+name)
    ob = bpy.data.objects.new(mesh.name,mesh)
    objects.append(ob)
    scene.collection.objects.link(ob)
    for mat in materials:
        mesh.materials.append(mat)
    if name!='Base':
        ob.location.z = 2.06
        # Blender XZ 수직 평면을 Unity XY로 내보낸다.
        mesh.from_pydata([(x,-z,y) for x,y,z in verts],[],faces)
    else:
        mesh.from_pydata(verts,[],faces)
    for poly,slot in zip(mesh.polygons,slots):
        poly.material_index = slot
    assert not mesh.validate()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    assert all(edge.is_manifold for edge in bm.edges)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert bm.calc_volume(signed=True)>0
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    layer = mesh.uv_layers.new(name='UVMap')
    for poly in mesh.polygons:
        assert poly.area>1e-8
        pts = [mesh.vertices[i].co for i in poly.vertices]
        u = (pts[1]-pts[0]).normalized()
        v = poly.normal.cross(u)
        for i,pt in zip(poly.loop_indices,pts):
            layer.data[i].uv = (pt.dot(u),pt.dot(v))
    mesh.calc_loop_triangles()
    data = dict(vertices=[],normals=[],uv=[],bronze=[],gold=[],light=[])
    for loop in mesh.loops:
        x,y,z = mesh.vertices[loop.vertex_index].co
        a,b,c = mesh.corner_normals[loop.index].vector
        data['vertices'].extend((-x,z,-y))
        data['normals'].extend((-a,c,-b))
        data['uv'].extend(layer.data[loop.index].uv)
    for tri in mesh.loop_triangles:
        assert tri.area>1e-9
        i,j,k = tri.loops
        data[NAMES[tri.material_index]].extend((i,k,j))
    for key in ('vertices','normals','uv'):
        data[key] = [round(x,6) for x in data[key]]
    stats[name] = [len(data[n])//3 for n in NAMES]
    (FOLDER/(name+'.json')).write_text(json.dumps(data,separators=(',',':')),encoding='utf-8')
    verts.clear()
    faces.clear()
    slots.clear()


scene = bpy.data.scenes.new('CloudspireArmillary')
try:
    for n,col in zip(NAMES,PALETTE):
        mat = bpy.data.materials.new('Armillary_'+n)
        mat.diffuse_color = col
        materials.append(mat)
    wheel(.54,.028,56,32,0)
    finish('Outer')
    wheel(.425,.024,48,24,1)
    finish('Middle')
    wheel(.31,.019,40,16,2)
    finish('Inner')
    star()
    finish('Core')
    socket()
    finish('Base')
finally:
    for obj in objects:
        m = obj.data
        bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.meshes.remove(m)
    bpy.data.scenes.remove(scene)
    for mat in materials:
        bpy.data.materials.remove(mat)
