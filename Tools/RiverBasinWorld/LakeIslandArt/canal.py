"""월류구의 호안, 돌계단, 전석을 제작한다. 기존 세 FBX는 재출력하지 않는다."""
from pathlib import Path
import math
import random
import runpy
import bpy
from mathutils import Vector

ROOT=Path(__file__).resolve().parent
author=runpy.run_path(str(ROOT/"author.py"))
Surface=author["Surface"]
organic=author["organic_lib"]


def block(surface,transform,length,width,bottom,top,rng,wear):
    # 어긋난 귀와 어깨, 닳은 상단 가장자리를 각 높이에서 따로 잡는다.
    a,b=length/2,width/2
    cuts=[rng.uniform(.07,.21)*min(width,length) for i in range(4)]
    xy=[(-a+cuts[0],-b),(0,-b+ rng.uniform(-.027,.027)),(a-cuts[1],-b),(a,-b+cuts[1]),(a,b-cuts[2]),(a-cuts[2],b),(0,b+rng.uniform(-.027,.027)),(-a+cuts[3],b),(-a,b-cuts[3]),(-a,-b+cuts[0])]
    verts=[]
    for z,inset in [(bottom,.05),(bottom+wear,.012),(top-wear,.0),(top,.05)]:
        for x,y in xy:
            verts.append(transform(x*(1-inset/a),y*(1-inset/b),z))
    n=len(xy)
    faces=[tuple(reversed(range(n))),tuple(range(3*n,4*n))]
    for row in range(3):
        for i in range(n):
            j=(i+1)%n
            faces.append((row*n+i,row*n+j,(row+1)*n+j,(row+1)*n+i))
    surface.part(verts,faces,0)


def revetment():
    s=Surface()
    rng=random.Random(616)
    # 완만한 원호의 중심선. 바닥돌에서 두겁돌까지 물 쪽으로 조금씩 물린다.
    for row,(z,h,n) in enumerate([(0,.39,6),(.38,.37,8),(.73,.43,6),(1.14,.23,9),(1.36,.24,7)]):
        widths=[rng.uniform(.67,1.38) for i in range(n)]
        left=-3.5
        for i,w in enumerate(widths):
            length=7*w/sum(widths)
            center=left+length/2
            left+=length
            def transform(x,y,v):
                station=(x+center)/8.4
                radius=8.4+y
                return (radius*math.sin(station),radius*math.cos(station)-8.4,v)
            block(s,transform,length-.008,1.30-.065*row+(.15 if row==4 else 0),z,h+z+rng.uniform(-.031,.028),rng,.055)
    return s


def steps():
    s=Surface()
    rng=random.Random(128)
    for step in range(5):
        center=-1.60+.80*step
        seam=rng.uniform(-.55,.55)
        for left,right in [(-1.45,seam-.004),(seam+.004,1.45)]:
            def transform(x,y,z):
                return ((left+right)/2+x,center+y,z)
            block(s,transform,right-left,.814,0,.18*(step+1),rng,.026)
    return s


def shoal():
    s=Surface()
    # 강물의 흐름을 따라 장축이 눕고 큰 전석 주위로 작은 자갈이 모인다.
    layout=[(-1.41,.22,1.08,.78,.42,.22),(-.42,.38,1.15,.88,.58,-.24),(.65,.57,.74,.61,.32,.33),(1.38,.22,.97,.66,.42,.14),(.36,-.47,.71,.55,.29,-.48),(-.65,-.51,.60,.45,.28,.56),(-1.42,-.49,.39,.30,.19,.15),(1.14,-.55,.39,.28,.14,-.33),(-.07,-.92,.32,.23,.12,.58)]
    for i,(x,y,w,d,h,angle) in enumerate(layout):
        ob=organic.make_rock("LakeShoalStudy",cut_count=4,cut_depth=(.74,.91),seed=780+i,big=.017,mid=.004,target_tris=420,sharp_deg=46)
        vertices=[v.co for v in ob.data.vertices]
        lo=[min(v[k] for v in vertices) for k in range(3)]
        hi=[max(v[k] for v in vertices) for k in range(3)]
        stone=[]
        for p in vertices:
            u,v,t=[(p[k]-lo[k])/(hi[k]-lo[k]) for k in range(3)]
            u=(u-.5)*w
            v=(v-.5)*d
            stone.append((x+u*math.cos(angle)-v*math.sin(angle),y+u*math.sin(angle)+v*math.cos(angle),t*h))
        s.part(stone,[tuple(poly.vertices) for poly in ob.data.polygons],0)
        bpy.data.objects.remove(ob,do_unlink=True)
    return s


def run():
    scene=bpy.data.scenes.new("LakeCanalArt")
    old=bpy.context.window.scene
    bpy.context.window.scene=scene
    try:
        stone=bpy.data.materials.get("LakeLimestone")
        if stone is None:
            stone=bpy.data.materials.new("LakeLimestone")
            stone.use_nodes=True
            tree=stone.node_tree
            bsdf=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
            for channel in ("Albedo","Normal"):
                tex=tree.nodes.new("ShaderNodeTexImage")
                tex.image=bpy.data.images.load(str(ROOT/"Export"/("LakeLimestone_"+channel+".png")))
                if channel=="Normal":
                    tex.image.colorspace_settings.name="Non-Color"
                    bump=tree.nodes.new("ShaderNodeNormalMap")
                    tree.links.new(tex.outputs["Color"],bump.inputs["Color"])
                    tree.links.new(bump.outputs["Normal"],bsdf.inputs["Normal"])
                else:
                    tree.links.new(tex.outputs["Color"],bsdf.inputs["Base Color"])
        report={}
        for name,build in [("CanalRevetment",revetment),("CanalSteps",steps),("ShoalStones",shoal)]:
            ob=build().finish(name,[stone])
            bpy.ops.object.select_all(action='DESELECT')
            ob.select_set(True)
            bpy.context.view_layer.objects.active=ob
            bpy.ops.export_scene.fbx(filepath=str(ROOT/"Export"/(name+".fbx")),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=True,path_mode='RELATIVE',bake_anim=False)
            mesh=ob.data
            mesh.calc_tangents()
            mesh.calc_loop_triangles()
            report[name]=dict(size=list(ob.dimensions),tris=len(mesh.loop_triangles),zero_area=sum(p.area<1.e-10 for p in mesh.polygons),uv=mesh.uv_layers.active.name)
        return scene,report
    finally:
        bpy.context.window.scene=old
