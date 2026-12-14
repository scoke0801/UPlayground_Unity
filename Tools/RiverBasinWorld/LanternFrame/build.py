"""Blender 5.2에서 각등 철물 한 점만 FBX로 내보낸다. 현재 파일은 저장하지 않는다."""
from pathlib import Path
import bpy, bmesh
from math import cos, sin, pi
from mathutils import Vector


def build(folder):
    name = 'RB_LanternFrame'
    assert name not in bpy.data.objects and name not in bpy.data.meshes
    assert bpy.context.mode == 'OBJECT' and bpy.context.scene.unit_settings.scale_length == 1
    vertices, faces = [], []

    def shell(rings):
        n = len(rings[0])
        first = len(vertices)
        faces.append(tuple(reversed(range(first, first + n))))
        for i, ring in enumerate(rings):
            base = len(vertices)
            vertices.extend(ring)
            if i:
                for j in range(n):
                    a, b = base+j, base+(j+1)%n
                    faces.append((a-n, b-n, b, a))
        faces.append(tuple(range(base, base+n)))

    def course(rows, x=0, y=0, divisions=1):
        def ring(z, w, d, rise=0):
            points = []
            for side in range(4):
                for j in range(divisions):
                    t = 2*j/divisions-1
                    u,v = ((t,-1),(1,t),(-t,1),(-1,-t))[side]
                    points.append((x+u*w,y+v*d,z+rise*t**2))
            return points
        shell([ring(*row) for row in rows])

    def bar(a,b,r,depth):
        a,b=Vector(a),Vector(b)
        c=(b-a).normalized()
        v=Vector((1,0,0)) if axis else Vector((0,1,0))
        u=v.cross(c).normalized()
        shell([[p+u*r*s+v*depth*t for s,t in ((-1,-1),(1,-1),(1,1),(-1,1))] for p in (a,b)])

    # 아래 받침과 얕은 물끊기 턱
    course([(-.2625,.108,.085),(-.254,.132,.109),(-.250,.132,.109),
            (-.236,.166,.143),(-.235,.182,.159),(-.223,.182,.159),
            (-.218,.174,.151),(-.212,.174,.151),(-.205,.163,.140)])
    for i in (-1,1):
        for j in (-1,1):
            course([(-.212,.019,.019),(-.186,.019,.019),(-.177,.013,.013),
                    (.117,.013,.013),(.132,.019,.019),(.166,.019,.019)],i*.156,j*.133)
    # 양옆과 앞뒤에 겹마름모를 단순화한 창살
    for axis in range(2):
        for sign in (-1,1):
            end = (.155,.132)[axis]
            def point(u,z):
                return (u,sign*.130,z) if not axis else (sign*.153,u,z)
            for z in (-.158,.104):
                bar(point(-end,z),point(end,z),.006,.0065)
            for s in (-1,1):
                bar(point(s*end,-.027),point(s*.083,-.027),.005,.005)
                for v in (-1,1):
                    bar(point(s*.084,-.027),point(0,-.027+v*.103),.005,.004)
            bar(point(0,-.205),point(0,-.126),.005,.005)
            bar(point(0,.072),point(0,.169),.005,.005)
    # 네 귀가 살짝 올라간 지붕. 처마 끝에 작은 접힘을 넣는다.
    course([(.141,.17,.147),(.150,.181,.158),(.164,.181,.158),(.171,.192,.169)])
    course([(.162,.174,.151,.003),(.157,.212,.187,.028),
            (.161,.22,.195,.032),(.173,.22,.195,.032),
            (.174,.193,.168,.022),(.191,.132,.107,.011),
            (.217,.081,.056,.005),(.251,.049,.030,0)],divisions=6)
    course([(.247,.055,.036),(.254,.059,.04),(.261,.054,.035)])
    shell([[(r*cos(i*pi/6),r*sin(i*pi/6),z) for i in range(12)]
           for z,r in [(.259,.024),(.27,.019),(.28,.026),(.291,.025),(.303,.016),(.321,.002)]])

    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    mat=bpy.data.materials.new("ForgedMetal")
    mat.diffuse_color=(.16,.087,.045,1)
    mesh.materials.append(mat)
    bevel=obj.modifiers.new("모서리","BEVEL")
    bevel.width=.0014
    bevel.segments=1
    bevel.limit_method='ANGLE'
    bevel.angle_limit=.59
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=1.12,island_margin=.002,scale_to_bounds=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.context.view_layer.update()
    bm=bmesh.new()
    bm.from_mesh(mesh)
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges)
    bm.free()
    mesh.calc_loop_triangles()
    uv=mesh.uv_layers.active.data
    def area(t):
        a,b,c=[uv[i].uv for i in t.loops]
        return abs((b-a).cross(c-a))
    assert min(area(t) for t in mesh.loop_triangles)>1e-12
    import json
    def unity(v):
        return [-v.x,v.z,-v.y]
    rows=[]
    for triangle in mesh.loop_triangles:
        for index in reversed(triangle.loops):
            rows.append(unity(mesh.vertices[mesh.loops[index].vertex_index].co)+
                        unity(mesh.corner_normals[index].vector)+list(uv[index].uv))
    (folder/(name+'.json')).write_text(json.dumps(rows,separators=(',',':')))
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,
        object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_space_transform=True,
        apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,add_leaf_bones=False)
    return dict(triangles=len(mesh.loop_triangles),dimensions=list(obj.dimensions),uv=len(uv))


if __name__ == '__main__':
    result=build(Path(__file__).parent)
