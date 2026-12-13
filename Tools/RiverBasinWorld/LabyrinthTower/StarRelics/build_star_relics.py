"""미궁탑 46층 도약석과 61층 관측의. Blender MCP에서 runpy.run_path로 실행한다."""
from pathlib import Path
from math import sin, cos, pi, tau
from mathutils import Vector
import json
import bpy
import bmesh

folder = Path(__file__).resolve().parent
albedo = folder.parents[3] / 'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/StarRelics/AstrolabeBronze.png'
names = ('bronze', 'gold', 'light', 'crystal')
B,G,L,C = range(4)
colors = [(.33,.12,.031,1),(.85,.468,.132,1),(.52,.99,1,1),(.008,.51,.54,1)]
scene = bpy.data.scenes.new('CloudspireStarRelics')
objects, materials, vertices, faces, ids = [], [], [], [], []
stats = {}


def polar(a,r,z,t=0):
    return (r*cos(a)-t*sin(a),r*sin(a)+t*cos(a),z)


def face(points,mat):
    faces.append(points)
    ids.append(mat)


def sweep(rows,materials,loop=False):
    width = len(rows[0])
    start = len(vertices)
    for row in rows:
        vertices.extend(row)
    for i in range(len(rows) if loop else len(rows)-1):
        left = start+i*width
        right = start+(i+1)%len(rows)*width
        for j in range(width):
            k = (j+1)%width
            face([left+j,left+k,right+k,right+j],materials[j%len(materials)])
    if not loop:
        face(list(range(start,start+width))[::-1],materials[0])
        face(list(range(len(vertices)-width,len(vertices))),materials[0])


def ring(r,z,w,d,inks,n=48):
    # 외곽의 두 줄을 모따기해 입사각에 따라 얇은 빛이 돈다.
    profile = [(-w,-d*.62),(-w*.65,-d),(w*.65,-d),(w,-d*.62),
               (w,d*.62),(w*.65,d),(-w*.65,d),(-w,d*.62)]
    sweep([[polar(i*tau/n,r+dr,z+dz) for dr,dz in profile] for i in range(n)],inks,True)


def jewel(rows,count=8):
    # 보석의 층마다 약간 비틀어 삼각면과 긴 능선의 반사 방향을 바꾼다.
    grid = []
    for z,r,phase in rows:
        grid.append(list(range(len(vertices),len(vertices)+count)))
        vertices.extend(polar(i*tau/count+phase,r,z) for i in range(count))
    for k,(bottom,top) in enumerate(zip(grid,grid[1:])):
        for j in range(count):
            nxt=(j+1)%count
            face([bottom[j],bottom[nxt],top[j]],L if k==1 and j%3==0 else C)
            face([bottom[nxt],top[nxt],top[j]],L if k==len(rows)-2 and j%4==0 else C)
    face(grid[0][::-1],L)
    face(grid[-1],L)


def blade(a,shape,inks):
    # 6각 단면의 등뼈와 양쪽 가장자리가 있는 깃날이다.
    rows = []
    for r,z,w,d in shape:
        rows.append([polar(a,r,z+dz,t) for dz,t in
                     [(-d,0),(-.38*d,w),(.42*d,w),(d,0),(.42*d,-w),(-.38*d,-w)]])
    sweep(rows,inks)


def leap():
    jewel([(-.388,.006,0),(-.151,.126,.08),(.012,.157,.10),(.353,.101,.18),(.716,.004,0)])
    ring(.145,-.118,.031,.043,[G,B,G,B,G,B,G,B],32)
    ring(.167,.016,.022,.036,[G,B,G,G,B,G,B,G],32)
    ring(.159,.064,.014,.012,[G],32)
    ring(.255,-.074,.014,.012,[G,B,G,G,G,B,G,G],40)
    for i in range(8):
        a=i*pi/4
        # 긴 깃과 짧은 깃을 번갈아 놓아 대각선에서도 상승 방향이 유지된다.
        if i%2==0:
            blade(a,[(.118,-.124,.033,.051),(.251,-.046,.068,.078),
                     (.376,.102,.051,.095),(.477,.298,.036,.088),
                     (.554,.547,.004,.013)], [G,B,G,G,B,G])
            blade(a,[(.224,-.051,.069,.018),(.372,.09,.055,.022),
                     (.468,.281,.039,.016),(.529,.462,.015,.004)], [G,C,G,G,C,G])
        else:
            blade(a,[(.142,.002,.024,.035),(.248,.056,.044,.058),
                     (.340,.196,.034,.076),(.409,.375,.004,.011)], [B,G,B,G,G,B])
        # 하단의 끝마개와 작은 지지대가 바깥 궤도를 붙든다.
        blade(a,[(.088,-.232,.012,.014),(.155,-.132,.032,.025),
                 (.249,-.075,.018,.023),(.298,-.071,.003,.006)], [B,G,G,G,G,B])
        blade(a,[(.166,.014,.033,.018),(.188,.014,.015,.031),
                 (.207,.014,.002,.008)], [G,L,G,G,L,G])


def sight():
    # 원형 계기 양쪽에 동일한 눈금이 드러난다.
    ring(.539,0,.035,.038,[G,B,G,B,G,B,G,G],64)
    ring(.458,0,.011,.017,[G],56)
    ring(.202,0,.017,.027,[B,G,G,B,G,G,B,G],40)
    ring(.125,0,.023,.052,[G,B,G,B,G,B,G,G],32)
    jewel([(-.149,.008,0),(-.056,.099,.1),(0,.121,.21),(.056,.099,.1),(.149,.008,0)])
    for i in range(8):
        a=i*pi/4
        long = i%2==0
        # 고리 안을 가로지르는 별의 긴 촉과 빈틈을 남기는 짧은 촉.
        blade(a,[(.112,0,.038,.039),(.184,0,.058,.054),
                 (.25,0,.031,.044),(.525 if long else .366,0,.006,.016)],
              [G,B,G,G,B,G])
        blade(a,[(.442,0,.007,.024),(.541,0,.078,.058),
                 (.714 if long else .637,0,.002,.012)],[G,B,G,G,B,G])
        blade(a,[(.49,0,.003,.048),(.539,0,.036,.069),
                 (.609 if long else .586,0,.003,.043)],[L,C,L,L,C,L])
    for i in range(64):
        if i%8==0:
            continue
        a=i*tau/64
        w=.015 if i%4==0 else .007
        reach=.595 if i%4==0 else .57
        inner=.47 if i%2==0 else .53
        sweep([[polar(a,r,z,t) for z,t in [(-.041,-w),(-.041,w),(.041,w),(.041,-w)]]
               for r in (inner,reach)],[L if i%4==0 else G])


def finish(name):
    mesh=bpy.data.meshes.new(name)
    obj=bpy.data.objects.new(name,mesh)
    objects.append(obj)
    scene.collection.objects.link(obj)
    for mat in materials:
        mesh.materials.append(mat)
    mesh.from_pydata(vertices if name=='Leap' else [(x,-z,y) for x,y,z in vertices],[],faces)
    for poly,slot in zip(mesh.polygons,ids):
        poly.material_index=slot
    assert not mesh.validate()
    bm=bmesh.new()
    bm.from_mesh(mesh)
    assert all(e.is_manifold for e in bm.edges)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    uv=mesh.uv_layers.new(name='UVMap')
    # 단위 0.45m의 산화 금속 질감을 면의 주축에 투영한다.
    for p in mesh.polygons:
        pts=[mesh.vertices[k].co for k in p.vertices]
        u=(pts[1]-pts[0]).normalized()
        v=p.normal.cross(u)
        for idx,pt in zip(p.loop_indices,pts):
            uv.data[idx].uv=(pt.dot(u)/.45+.5,pt.dot(v)/.45+.5)
    mesh.calc_loop_triangles()
    data=dict(vertices=[],normals=[],uv=[],bronze=[],gold=[],light=[],crystal=[])
    for loop in mesh.loops:
        x,y,z=mesh.vertices[loop.vertex_index].co
        a,b,c=mesh.corner_normals[loop.index].vector
        data['vertices'].extend((-x,z,-y))
        data['normals'].extend((-a,c,-b))
        data['uv'].extend(uv.data[loop.index].uv)
    for tri in mesh.loop_triangles:
        i,j,k=tri.loops
        assert tri.area>1e-10
        a,b,c=[uv.data[t].uv for t in (i,j,k)]
        assert abs((b-a).cross(c-a))>1e-12
        data[names[tri.material_index]].extend((i,k,j))
    for key in ('vertices','normals','uv'):
        data[key]=[round(f,7) for f in data[key]]
    (folder/(name+'.json')).write_text(json.dumps(data,separators=(',',':')),encoding='utf-8')
    stats[name]=dict(tris=[len(data[n])//3 for n in names],
                     bounds=[(min(data['vertices'][i::3]),max(data['vertices'][i::3])) for i in range(3)])
    vertices.clear()
    faces.clear()
    ids.clear()


def preview():
    # 독립 장면에서 재질과 반사광을 함께 검수한다. 사용자의 활성 카메라와 월드는 유지한다.
    resources=[]
    world=bpy.data.worlds.new('StarRelicStudio')
    scene.world=world
    world.use_nodes=True
    background=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
    background.inputs['Color'].default_value=(.043,.064,.095,1)
    background.inputs['Strength'].default_value=.65
    def aim(data,position,target):
        obj=bpy.data.objects.new('RelicStudio',data)
        resources.append(obj)
        scene.collection.objects.link(obj)
        obj.location=position
        obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
        return obj
    try:
        objects[0].location=(-.84,0,-.126)
        objects[0].rotation_euler.z=.20
        objects[1].location=(.72,0,0)
        objects[1].rotation_euler.z=.29
        for pos,power,size,color in [((-2,-3,3),480,2.3,(1,.86,.65)),((2,-3,.5),300,1.8,(.68,.88,1)),
                                     ((.4,1.4,1.2),390,1.9,(.34,.9,1)),((0,-1,-3),160,1.5,(1,.6,.4))]:
            source=bpy.data.lights.new('RelicLight','AREA')
            source.energy=power
            source.size=size
            source.color=color
            aim(source,pos,(0,0,0))
        camera=bpy.data.cameras.new('RelicPreview')
        camera.lens=58
        scene.camera=aim(camera,(0,-5.5,.81),(0,0,0))
        scene.render.engine='CYCLES'
        scene.cycles.samples=8
        scene.cycles.use_denoising=True
        scene.render.resolution_x=1200
        scene.render.resolution_y=660
        scene.render.resolution_percentage=100
        scene.render.image_settings.file_format='PNG'
        scene.render.filepath=str(folder/'StarRelicsPreview.png')
        with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
            bpy.ops.render.render(write_still=True,scene=scene.name)
    finally:
        for obj in resources:
            src=obj.data
            group=bpy.data.cameras if obj.type=='CAMERA' else bpy.data.lights
            bpy.data.objects.remove(obj,do_unlink=True)
            group.remove(src)
        bpy.data.worlds.remove(world)


try:
    for i,name in enumerate(names):
        mat=bpy.data.materials.new('StarRelic_'+name)
        materials.append(mat)
        mat.diffuse_color=colors[i]
        mat.use_nodes=True
        tree=mat.node_tree
        shader=next(n for n in tree.nodes if n.type=='BSDF_PRINCIPLED')
        shader.inputs['Base Color'].default_value=colors[i]
        shader.inputs['Metallic'].default_value=.76 if i in (B,G) else .18
        shader.inputs['Roughness'].default_value=.4 if i==B else .23
        if i==B:
            tex=tree.nodes.new('ShaderNodeTexImage')
            tex.image=bpy.data.images.load(str(albedo),check_existing=True)
            tex.extension='REPEAT'
            coords=tree.nodes.new('ShaderNodeUVMap')
            coords.uv_map='UVMap'
            tree.links.new(coords.outputs['UV'],tex.inputs['Vector'])
            tree.links.new(tex.outputs['Color'],shader.inputs['Base Color'])
            stats['texture']=list(tex.image.size)
            assert shader.inputs['Base Color'].is_linked and tex.image.has_data
        if i in (L,C):
            shader.inputs['Emission Color'].default_value=colors[i]
            shader.inputs['Emission Strength'].default_value=2.7 if i==L else .34
    leap()
    finish('Leap')
    sight()
    finish('Sight')
    if globals().get('RENDER_PREVIEW',False):
        preview()
finally:
    for ob in objects:
        mesh=ob.data
        bpy.data.objects.remove(ob,do_unlink=True)
        bpy.data.meshes.remove(mesh)
    bpy.data.scenes.remove(scene)
    for mat in materials:
        bpy.data.materials.remove(mat)
