"""석회암 회랑 모듈을 임시 Blender 씬에서 제작하고 개별 FBX로 출력한다."""
from pathlib import Path
from math import cos, sin, pi
import random
import bmesh
import bpy


def build(project):
    target = Path(project) / "Assets/08.Models/Environment/PilgrimVaultHQ"
    window = bpy.context.window
    previous = window.scene
    scene = bpy.data.scenes.new("순례 미궁 모듈 저작")
    window.scene = scene
    scene.unit_settings.system = "METRIC"
    material = bpy.data.materials.new("PilgrimLimestone")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    link = material.node_tree.links.new
    surface = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    surface.inputs["Roughness"].default_value = .81
    for suffix, socket in [("Albedo", "Base Color"), ("Normal", "Normal")]:
        img = nodes.new("ShaderNodeTexImage")
        img.image = bpy.data.images.load(str(target / f"PilgrimLimestone_{suffix}.png"), check_existing=True)
        if socket == "Normal":
            img.image.colorspace_settings.name = "Non-Color"
            norm = nodes.new("ShaderNodeNormalMap")
            norm.inputs["Strength"].default_value = .65
            link(img.outputs["Color"], norm.inputs["Color"])
            link(norm.outputs["Normal"], surface.inputs[socket])
        else:
            link(img.outputs["Color"], surface.inputs[socket])

    # 돌 한 장씩 모서리를 깎은 뒤 단일 메시로 묶어 동일 재질을 공유한다.
    parts = []
    rng = random.Random(3101)
    def prism(loop, axis, a, b, bevel):
        def point(p, t):
            return (p[0],t,p[1]) if axis == "y" else (t,p[0],p[1])
        mesh = bmesh.new()
        n = len(loop)
        rings = [[mesh.verts.new(point(p,t)) for p in loop] for t in (a,b)]
        mesh.faces.new(rings[0])
        mesh.faces.new(rings[1][::-1])
        for i in range(n):
            j = (i+1)%n
            mesh.faces.new((rings[0][j],rings[0][i],rings[1][i],rings[1][j]))
        bmesh.ops.recalc_face_normals(mesh,faces=list(mesh.faces))
        if bevel:
            bmesh.ops.bevel(mesh,geom=list(mesh.edges),offset=bevel,segments=2,affect="EDGES",
                            clamp_overlap=True, profile=.60)
        mesh.verts.index_update()
        verts = [tuple(v.co) for v in mesh.verts]
        faces = [tuple(v.index for v in f.verts) for f in mesh.faces]
        parts.append((verts,faces))
        mesh.free()

    def block(x0,x1,y0,y1,z0,z1,bevel=.018):
        prism([(x0,z0),(x1,z0),(x1,z1),(x0,z1)],"y",y0,y1,bevel)

    def finish(name):
        verts, faces = [], []
        for points, polys in parts:
            offset=len(verts)
            verts.extend(points)
            faces.extend(tuple(offset+i for i in f) for f in polys)
        parts.clear()
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces)
        mesh.update()
        obj=bpy.data.objects.new(name,mesh)
        scene.collection.objects.link(obj)
        mesh.materials.append(material)
        uv=mesh.uv_layers.new(name="StoneMetres")
        for poly in mesh.polygons:
            axis=max(range(3),key=lambda i:abs(poly.normal[i]))
            for li in poly.loop_indices:
                x,y,z=mesh.vertices[mesh.loops[li].vertex_index].co
                coords=((y,z),(x,z),(x,y))[axis]
                uv.data[li].uv=(coords[0]/1.2,coords[1]/1.2)
        for other in scene.objects:
            other.select_set(False)
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        bpy.context.view_layer.update()
        mesh.calc_loop_triangles()
        assert min(t.area for t in mesh.loop_triangles)>1e-10
        result=bpy.ops.export_scene.fbx(filepath=str(target/(name+".fbx")),use_selection=True,
                object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
                apply_scale_options="FBX_SCALE_ALL",mesh_smooth_type="FACE",use_tspace=True,
                use_triangles=True,add_leaf_bones=False,bake_anim=False,path_mode="STRIP")
        assert result=={"FINISHED"}
        print(name,len(mesh.loop_triangles),tuple(round(v,3) for v in obj.dimensions))
        return obj

    # 두 면의 줄눈 뒤까지 막는 심벽과 서로 엇갈린 정다듬 돌켜.
    block(-2.5,2.5,-.19,.19,.015,4.48,.009)
    levels=[.22,.63,1.05,1.50,1.90,2.35,2.76,3.19,3.58,3.98,4.31]
    for row,(lo,hi) in enumerate(zip(levels,levels[1:])):
        points=[-2.5]+[a+.47*(row%2)+rng.uniform(-.11,.11) for a in [-1.95,-.96,.02,1.1]]+[2.5]
        for a,b in zip(points,points[1:]):
            depth=rng.uniform(.215,.247)
            block(a+.006,b-.006,-depth,depth,lo+.006,hi-.006,rng.uniform(.012,.027))
    for z0,z1,depth in [(0,.14,.34),(.14,.23,.30),(.94,1.03,.267),(4.27,4.34,.29),(4.34,4.39,.31),(4.39,4.50,.355)]:
        block(-2.5,2.5,-depth,depth,z0,z1,.012)
    # 양면에 붙는 두 개의 얕은 맹아치. 쐐기돌의 깊이와 종석 돌출을 별도로 준다.
    for side in (-1,1):
        def relief(loop,inside,outside,bevel):
            front,back=sorted((side*inside,side*outside))
            prism(loop,"y",front,back,bevel)
        for centre in (-1.17,1.17):
            for i in range(13):
                a=(i+.02)*pi/13
                b=(i+.98)*pi/13
                ry=.91 if i==6 else .86
                form=[(centre+radius*cos(t),2.83+height*sin(t))
                      for t,radius,height in [(a,.94,.68),(a,1.10,ry),(b,1.10,ry),(b,.94,.68)]]
                relief(form,.231,.36 if i==6 else .335,.009)
            for x in (centre-1.02,centre+1.02):
                for z0,z1,w,d in [(.22,.40,.28,.345),(.40,.49,.24,.32),(.49,2.66,.17,.301),
                                  (2.66,2.73,.22,.325),(2.73,2.83,.28,.355)]:
                    relief([(x-w/2,z0),(x+w/2,z0),(x+w/2,z1),(x-w/2,z1)],.217,d,.01)
    wall=finish("PilgrimAshlarWall")

    # 아치 내피와 외피를 연속 단면으로 닫고, 내부 쐐기돌과 횡리브를 단마다 얹는다.
    def arch_piece(a,b,y0,y1,inner,outer,steps,bev):
        # 곡면 돌림턱의 단면을 직접 지어 얇은 접선 삼각형을 방지한다.
        if bev:
            profile=[(y0,inner+bev),(y0+bev,inner),(y1-bev,inner),(y1,inner+bev),
                     (y1,outer-bev),(y1-bev,outer),(y0+bev,outer),(y0,outer-bev)]
        else:
            profile=[(y0,inner),(y1,inner),(y1,outer),(y0,outer)]
        verts=[]
        n=len(profile)
        faces=[]
        steps=max(steps,4)
        for i in range(steps+1):
            t=a+(b-a)*i/steps
            for y,off in profile:
                verts.append((2.5*cos(t),y,1.5*sin(t)+off))
            if i:
                for j in range(n):
                    k=(j+1)%n
                    faces.append(((i-1)*n+j,(i-1)*n+k,i*n+k,i*n+j))
        faces.extend((tuple(reversed(range(n))),tuple(steps*n+j for j in range(n))))
        # 단면의 첫 번째 면은 볼트 내부를 향해야 한다.
        parts.append((verts,[tuple(reversed(face)) for face in faces]))
    arch_piece(0,pi,-2.5,2.5,.082,.27,32,0)
    for row in range(5):
        angles=[0]+[(i+.5*(row%2))*pi/13 for i in range(1,13)]+[pi]
        for a,b in zip(angles,angles[1:]):
            arch_piece(a+.0015,b-.0015,-2.5+row+.008,-1.5+row-.008,
                       .035+rng.uniform(-.008,.008),.10,2,.005)
    for low,high in [(-2.5,-2.39),(2.39,2.5)]:
        for i in range(17):
            arch_piece(i*pi/17+.001,(i+1)*pi/17-.001,low,high,0,.113,2,.004)
    # 양 끝을 연속시킬 수 있는 외부 덮개. 세로 돌림턱은 모듈 폭 안쪽에 둔다.
    for low,high in [(-2.5,-2.43),(2.43,2.5)]:
        arch_piece(0,pi,low,high,.257,.32,32,.004)
    vault=finish("PilgrimRibVault")
    block(-2.5,2.5,-.244,.244,.12,4.37,0)
    block(-2.5,2.5,-.34,.34,0,.22,.01)
    block(-2.5,2.5,-.355,.355,4.3,4.5,.01)
    for side in (-1,1):
        for centre in (-1.17,1.17):
            arc=[i*pi/12 for i in range(13)]
            loop=[(centre+.94*cos(t),2.83+.68*sin(t)) for t in arc]
            loop.extend((centre+1.10*cos(t),2.83+.86*sin(t)) for t in reversed(arc))
            relief(loop,.23,.335,0)
            for x in (centre-1.02,centre+1.02):
                relief([(x-.10,.22),(x+.10,.22),(x+.10,2.83),(x-.10,2.83)],.22,.31,0)
    finish("PilgrimAshlarWall_LOD1")
    arch_piece(0,pi,-2.5,2.5,.035,.27,16,0)
    for low,high in [(-2.5,-2.39),(2.39,2.5)]:
        arch_piece(0,pi,low,high,0,.32,16,0)
    finish("PilgrimRibVault_LOD1")
    window.scene=previous
    # 기존 Blender 작업 공간과 선택을 보존한다. 붙박이 청크들은 보관용 새 씬에 있다.
    return scene,wall,vault
