"""보상실의 육각 석등. 돌·철물·한지창을 한 메시의 세 재질 슬롯으로 출력한다."""
from pathlib import Path
from math import pi, sin, cos, hypot
import json
import runpy
import bpy
import bmesh
from mathutils import Vector

ROOT=Path(__file__).resolve().parent
Surface=runpy.run_path(str(ROOT/"author.py"))["Surface"]


def turned(s, rings, sides=48, corners=0, wear=.0015, lifted=False):
    verts=[]
    faces=[]
    for r,z in rings:
        for i in range(sides):
            a=2*pi*i/sides
            if corners:
                delta=(a+pi/corners)%(2*pi/corners)-pi/corners
                radius=r*cos(pi/corners)/cos(delta)
            else: radius=r
            radius+=wear*(.43*cos(a*11+z*7)+.32*sin(a*19-z*4)+.21*sin(a*7))*min(1,r/.04)
            rise=.048*(r/.389)**2.5*(.5-.5*cos(6*a))**2 if lifted else 0
            verts.append((radius*cos(a),radius*sin(a),z+rise))
    faces.append(tuple(reversed(range(sides))))
    for j in range(len(rings)-1):
        for i in range(sides):
            a=j*sides+i
            b=j*sides+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.append(tuple(range(len(verts)-sides,len(verts))))
    start=len(s.faces)
    s.part(verts,faces,0)
    # 돌림띠의 세로 결은 한 번만 이어 붙인다. 육각 돌의 면마다 같은 무늬가 반복되지 않게 한다.
    travelled=0
    for j in range(len(rings)-1):
        distance=hypot(rings[j+1][0]-rings[j][0],rings[j+1][1]-rings[j][1])
        for i in range(sides):
            idx=start+1+j*sides+i
            low,high=travelled*1.7,(travelled+distance)*1.7
            s.uv[idx]=[(i/sides,low),((i+1)/sides,low),((i+1)/sides,high),(i/sides,high)]
        travelled+=distance


def lotus(s,n,radius,z,height,width,relief,tilt=0.0,phase=0.0):
    # 잎마다 중앙 잎맥이 돌출하고 양쪽 가장자리가 몸통으로 들어가는 부조.
    for i in range(n):
        a=2*pi*i/n+phase
        radial=Vector((cos(a),sin(a),0))
        tangent=Vector((-sin(a),cos(a),0))
        verts=[]
        for k in range(8):
            t=k/7
            breadth=.05+.95*sin(pi*t)**.82
            for u in (-1,-.56,0,.56,1):
                rr=radius+tilt*t+relief*(1-abs(u))**.7*breadth
                point=radial*rr+tangent*(width*u*breadth)
                verts.append((point.x,point.y,z+t*height))
        faces=[]
        for k in range(7):
            for j in range(4):
                ix=k*5+j
                faces.append((ix,ix+1,ix+6,ix+5))
        # 하나의 닫힌 잎몸으로 만들어 측면과 뒷면에서도 법선을 유지한다.
        border=[0,1,2,3,4]+[5*k+4 for k in range(1,8)]+[38,37,36,35]+[5*k for k in range(6,0,-1)]
        back=len(verts)
        verts.append(tuple(radial*(radius-.018)+Vector((0,0,z+height*.5))))
        for j,idx in enumerate(border):
            faces.append((idx,border[(j+1)%len(border)],back))
        s.part(verts,faces,0)


def build():
    s=Surface()
    # 세 겹의 내민 기단, 가늘어진 간주, 보상화 대좌와 화사석 하단 턱.
    turned(s,[(.249,0),(.269,.012),(.272,.042),(.263,.058),(.241,.065),(.238,.082),
              (.248,.092),(.247,.110),(.230,.123),(.210,.126)],48,8)
    turned(s,[(.205,.118),(.210,.135),(.197,.157),(.159,.181),(.132,.203),(.117,.236),
              (.118,.268),(.127,.281),(.128,.299),(.115,.308),(.114,.342),(.133,.361),
              (.153,.375),(.160,.386)],48,8)
    lotus(s,12,.192,.136,.080,.043,.014,-.062)
    turned(s,[(.151,.363),(.174,.378),(.182,.395),(.202,.410),(.235,.427),(.265,.44),
              (.273,.450),(.272,.464),(.254,.477),(.251,.489),(.267,.497),(.268,.512),(.249,.524)],48,6)
    lotus(s,12,.159,.370,.080,.039,.019,.076,pi/12)
    # 각 면의 창호는 중앙 마름모와 양 끝의 꺾쇠를 실제 철제 살로 연결한다.
    for i in range(6):
        a=i*pi/3
        radial=Vector((cos(a),sin(a),0))
        tangent=Vector((-sin(a),cos(a),0))
        def p(u,dist,z):
            return radial*dist+tangent*u+Vector((0,0,z))
        rr=.206
        u=.102
        verts=[p(sign*u,r,z) for r in (rr-.005,rr+.005) for z in (.528,.756) for sign in (-1,1)]
        s.part(verts,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],2)
        def rail(points,r=.006):
            s.strand([p(x,rr+.012,z) for x,z in points],r,1,7)
        for x in (-.103,.103):rail([(x,.521),(x,.766)],.009)
        for z in (.531,.548,.739,.756):rail([(-.103,z),(.103,z)],.005)
        rail([(0,.548),(0,.577)])
        rail([(0,.577),(.065,.646),(0,.719),(-.065,.646),(0,.577)],.007)
        rail([(0,.719),(0,.739)])
        for sign in (-1,1):
            rail([(sign*.102,.563),(sign*.080,.563),(sign*.080,.594),(sign*.048,.594)])
            rail([(sign*.102,.729),(sign*.080,.729),(sign*.080,.698),(sign*.048,.698)])
            rail([(sign*.065,.646),(sign*.102,.646)])
        # 뒷면 육각 기둥. 발·머리에 별도로 단차를 주어 처마를 실제로 받친다.
        corner=radial*.246*cos(pi/6)+tangent*.246*sin(pi/6)
        def end(z):return corner+Vector((0,0,z))
        s.strand([end(.510),end(.548)],.032,0,8)
        s.strand([end(.544),end(.745)],.025,0,8)
        s.strand([end(.740),end(.785)],.032,0,8)
    turned(s,[(.245,.747),(.258,.756),(.259,.779),(.245,.793),(.270,.802)],48,6)
    # 아래 전각은 두껍고 끝이 들린다. 처마 윗면은 가운데에서 완만히 솟는다.
    turned(s,[(.254,.780),(.307,.786),(.362,.786),(.386,.795),(.390,.812),(.379,.830),
              (.355,.833),(.322,.839),(.276,.849),(.231,.864),(.189,.882),(.151,.903),
              (.124,.919),(.107,.931),(.100,.941)],72,6,lifted=True)
    turned(s,[(.083,.922),(.094,.937),(.092,.949),(.075,.960),(.056,.963)],48)
    turned(s,[(.051,.952),(.066,.969),(.073,.990),(.068,1.008),(.050,1.035),
              (.027,1.061),(.017,1.079),(.005,1.100),(.002,1.102)],48,wear=.0005)
    lotus(s,8,.048,.955,.093,.024,.021,-.021)
    return s


def material(name,texture):
    existing=bpy.data.materials.get(name)
    if existing: return existing
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    tree=m.node_tree
    bsdf=next(n for n in tree.nodes if n.type=="BSDF_PRINCIPLED")
    for channel in ("Albedo","Normal"):
        node=tree.nodes.new("ShaderNodeTexImage")
        node.image=bpy.data.images.load(str(ROOT/"Export"/(texture+"_"+channel+".png")),check_existing=True)
        if channel=="Albedo": tree.links.new(node.outputs[0],bsdf.inputs["Base Color"])
        else:
            node.image.colorspace_settings.name="Non-Color"
            bump=tree.nodes.new("ShaderNodeNormalMap")
            bump.inputs["Strength"].default_value=.16 if name=="LakePaper" else .65
            tree.links.new(node.outputs[0],bump.inputs["Color"])
            tree.links.new(bump.outputs["Normal"],bsdf.inputs["Normal"])
    if name=="LakePaper":
        bsdf.inputs["Emission Color"].default_value=(1,.23,.038,1)
        bsdf.inputs["Emission Strength"].default_value=1.65
        bsdf.inputs["Roughness"].default_value=.91
    return m


def run():
    old=bpy.context.window.scene
    sc=bpy.data.scenes.new("LakeCaveLantern")
    bpy.context.window.scene=sc
    try:
        mats=[material(n,t) for n,t in [("LakeLimestone","LakeLimestone"),("LakeIron","LakeIron"),("LakePaper","LakeFlax")]]
        s=build()
        ob=s.finish("CaveLantern",mats,Vector((0,0,0)))
        bpy.context.view_layer.objects.active=ob
        ob.select_set(True)
        me=ob.data
        me.calc_loop_triangles()
        me.calc_tangents()
        bm=bmesh.new();bm.from_mesh(me)
        report=dict(triangles=len(me.loop_triangles),size=list(ob.dimensions),materials=[m.name for m in me.materials],min_z=min(v.co.z for v in me.vertices),open_edges=sum(not e.is_manifold for e in bm.edges),zero_area=sum(f.area<1.e-12 for f in me.polygons),uv=me.uv_layers.active.name)
        bm.free()
        if report["open_edges"] or report["zero_area"]: raise ValueError(report)
        bpy.ops.export_scene.fbx(filepath=str(ROOT/"Export/CaveLantern.fbx"),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=True,path_mode='RELATIVE',bake_anim=False)
        (ROOT/"Review/CaveLanternAudit.json").write_text(json.dumps(report,indent=2),encoding="utf8")
        return sc,ob,report
    finally:
        bpy.context.window.scene=old
