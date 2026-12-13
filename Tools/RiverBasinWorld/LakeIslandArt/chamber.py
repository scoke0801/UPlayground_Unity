"""암릉 뒤 동굴. 원점은 입구 바닥, Blender +Y는 굴 안쪽이다."""
from pathlib import Path
from math import pi, sin, cos
import json
import random
import runpy
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT=Path(__file__).resolve().parent
common=runpy.run_path(str(ROOT/"author.py"))
Surface=common["Surface"]
organic=common["organic_lib"]
# 입구로부터 거리, 중심 X, 반폭, 천장 높이.
STATIONS=[(0,0,2.34,4.14),(2,.15,2.40,4.08),(3.5,1.18,2.37,3.76),
          (5,2.97,2.38,3.69),(6.6,4.52,2.24,3.78),(8.1,4.83,2.25,3.91),
          (9.5,4.13,2.32,3.71),(11.1,2.67,2.44,4.02),(12.45,1.27,2.76,4.5),
          (13.7,.58,3.03,4.78),(15,.35,2.93,4.32),(16.15,.33,2.51,3.64)]


def profile(y):
    for left,right in zip(STATIONS,STATIONS[1:]):
        if y<=right[0]:
            t=max(0,(y-left[0])/(right[0]-left[0]))
            return tuple(a+(b-a)*t for a,b in zip(left[1:],right[1:]))
    return STATIONS[-1][1:]


def stone_skin(y,a,outer=False):
    xcenter,w,h=profile(y)
    if outer:
        w+=.82+.25*cos(y*.67+a*3)
        h+=.89+.27*sin(y*.87+a*2)
        collar=max(0,1-max(0,y)/3.8)
        w+=1.23*collar
        h+=1.23*collar
    # 안쪽 면의 층단은 서로 다른 두께로 이어진다. 입구 테두리의 치수는 고정한다.
    fade=min(1,y*.8)
    ripple=(.17*sin(6*a+.36*y)+.08*sin(15*a-.46*y)+.12*cos(a*4-y*.89))*fade
    x=xcenter+(w+ripple)*cos(a)
    z=-.58+(h+.58+ripple)*sin(a)**.77
    py=y+fade*.12*sin(7*a+y*.4)
    if outer: py+=.11*cos(a*3+y)
    return (x,py,z)


def build():
    s=Surface()
    rng=random.Random(579)
    depths=sorted(set([-1.8,-1.3,-.8,-.4]+[p[0] for p in STATIONS]+[i*.45 for i in range(1,36)]))
    steps=30
    coords=[]
    for outer in (False,True):
        for y in depths:
            for k in range(steps+1):
                coords.append(stone_skin(y,k*pi/steps,outer))
    def ix(outer,j,k): return (int(outer)*len(depths)+j)*(steps+1)+k
    # 면마다 정점을 새로 만들지 않고 두 껍질 전체를 동일한 메시로 연결한다.
    faces=[]; wet=[]; uvs=[]
    for outside in (False,True):
        for j in range(len(depths)-1):
            for k in range(steps):
                faces.append((ix(outside,j,k),ix(outside,j+1,k),ix(outside,j+1,k+1),ix(outside,j,k+1)))
                wet.append(int(not outside and (k<5 or k>=steps-5) and sin(depths[j]*.37+k*.11)>.03))
                uvs.append([(depths[n]*.38,m*.155) for n,m in [(j,k),(j+1,k),(j+1,k+1),(j,k+1)]])
    for j in range(len(depths)-1):
        for k in (0,steps):
            faces.append((ix(False,j,k),ix(False,j+1,k),ix(True,j+1,k),ix(True,j,k)))
    for k in range(steps):
        faces.append((ix(False,0,k),ix(False,0,k+1),ix(True,0,k+1),ix(True,0,k)))
    # 보상실의 암반 끝면. 두꺼운 뒤벽과 기초를 연결해 뒤쪽 빛샘을 막는다.
    back=len(depths)-1
    for outside in (False,True):
        rim=[ix(outside,back,k) for k in range(steps+1)]
        inner_ring=[]
        for k in range(steps+1):
            p=Vector(coords[rim[k]])
            anchor=Vector((.36,16.10,1.48))
            p=anchor+(p-anchor)*.53
            p.y+=.25*sin(k*.38)+(.81 if outside else .03)
            inner_ring.append(len(coords));coords.append(tuple(p))
        hub=len(coords);coords.append((.20,17.09 if outside else 16.25,1.42))
        for k in range(steps+1):
            q=(k+1)%(steps+1)
            faces.append((rim[k],rim[q],inner_ring[q],inner_ring[k]))
            faces.append((inner_ring[k],inner_ring[q],hub))
    faces.append((ix(False,back,0),ix(False,back,steps),ix(True,back,steps),ix(True,back,0)))
    s.part(coords,faces,0)
    s.indices[:len(wet)]=wet
    s.uv[:len(uvs)]=uvs
    # 보상실 뒤벽의 광물결은 삼각형 부채꼴을 따라 늘어나지 않도록 한 평면에 투영한다.
    for index, face in enumerate(faces):
        if all(coords[v][1] > 15.85 for v in face):
            s.uv[index]=[(coords[v][0]*.19+coords[v][2]*.04+.23,coords[v][2]*.19+.11) for v in face]
    # 벽에서 자라난 층리와 바닥에 반쯤 묻힌 낙석을 크기가 다른 덩어리로 구성한다.
    masters=[organic.make_rock("LakeChamberStoneStudy",seed=125+i,target_tris=220) for i in range(3)]
    for n in range(54):
        y=rng.uniform(.68,15.85)
        cx,w,h=profile(y)
        side=1 if n%2 else -1
        ledge=n%5==0
        x=cx+side*(w+(.18 if ledge else rng.uniform(-.48,-.10)))
        ww=rng.uniform(1.1,1.5) if ledge else rng.uniform(.22,.94)
        dd=rng.uniform(1.65,3.2) if ledge else rng.uniform(.37,.89)
        hh=rng.uniform(1.3,2.55) if ledge else rng.uniform(.18,.73)
        z=-.21 if ledge else -.095
        me=masters[n%3].data
        pts=[v.co for v in me.vertices]
        lo=[min(v[k] for v in pts) for k in range(3)]
        hi=[max(v[k] for v in pts) for k in range(3)]
        verts=[]
        for p in pts:
            a,b,c=[(p[k]-lo[k])/(hi[k]-lo[k]) for k in range(3)]
            py=y+(b-.5)*dd
            # 굴이 꺾이는 곳에서도 낙석은 통행 폭 밖에 머문다.
            px=profile(py)[0]+side*max(1.36,side*(x+(a-.5)*ww-cx))
            verts.append((px,py,z+c*hh))
        s.part(verts,[tuple(f.vertices) for f in me.polygons],int(n%4==0))
    for ob in masters: bpy.data.objects.remove(ob,do_unlink=True)
    return s


def run():
    old=bpy.context.window.scene
    scene=bpy.data.scenes.new("LakeCaveChamber")
    bpy.context.window.scene=scene
    try:
        base=bpy.data.materials.get("LakeLimestone")
        if base is None:
            base=bpy.data.materials.new("LakeLimestone")
            base.use_nodes=True
            tree=base.node_tree
            bsdf=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
            for channel in ("Albedo","Normal"):
                tex=tree.nodes.new('ShaderNodeTexImage')
                tex.image=bpy.data.images.load(str(ROOT/"Export"/("LakeLimestone_"+channel+".png")))
                if channel=="Albedo": tree.links.new(tex.outputs[0],bsdf.inputs["Base Color"])
                else:
                    tex.image.colorspace_settings.name="Non-Color"
                    normal=tree.nodes.new("ShaderNodeNormalMap")
                    tree.links.new(tex.outputs[0],normal.inputs["Color"])
                    tree.links.new(normal.outputs[0],bsdf.inputs["Normal"])
        wet=base.copy();wet.name="LakeLimestoneWet"
        shader=next(n for n in wet.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
        shader.inputs["Roughness"].default_value=.27
        ob=build().finish("CaveChamber",[base,wet],Vector((0,0,0)))
        bpy.ops.object.select_all(action='DESELECT')
        bpy.context.view_layer.objects.active=ob; ob.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(ROOT/"Export"/"CaveChamber.fbx"),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=True,path_mode='RELATIVE',bake_anim=False)
        mesh=ob.data; mesh.calc_loop_triangles(); mesh.calc_tangents()
        tree=BVHTree.FromPolygons([v.co for v in mesh.vertices],[list(f.vertices) for f in mesh.polygons])
        def hits(a,b):
            v=Vector(b)-Vector(a)
            return tree.ray_cast(Vector(a),v.normalized(),v.length)[0] is not None
        paths=[]
        for lateral in (-.70,0,.70):
            for z in (.12,1,2.16):
                prev=None; contacts=0
                for i in range(60):
                    y=.25*i
                    pt=(profile(y)[0]+lateral,y,z)
                    if prev: contacts+=int(hits(prev,pt))
                    prev=pt
                paths.append(contacts)
        sight=[hits((x,-.1,1.65),(.33,14.7,h)) for x in (-1.8,-.9,0,.9,1.8) for h in (.6,1.2,1.7)]
        report=dict(dimensions=list(ob.dimensions),tris=len(mesh.loop_triangles),zero_area=sum(p.area<1.e-10 for p in mesh.polygons),uv=mesh.uv_layers.active.name,route_contacts=paths,entry_to_reward_occluded=sight,stations=STATIONS,back_wall=hits((.35,14.7,1.5),(.35,18.2,1.5)))
        (ROOT/"Review"/"CaveChamberAudit.json").write_text(json.dumps(report,indent=2),encoding='utf8')
        return report
    finally:
        bpy.context.window.scene=old
