"""Blender MCP에서 남쪽 사구 우물 쉼터용 파생 시각 메시를 만든다."""
from math import cos, pi, sin
from pathlib import Path
from random import Random
import runpy

import bmesh
import bpy
from mathutils import Matrix, Vector


SOURCE = Path(__file__).resolve().parent
kit_api = runpy.run_path(str(SOURCE.parent / "DesertPorterRefinement/build_porter_kit.py"))
KitMesh = kit_api["KitMesh"]
atlas_uv = kit_api["atlas_uv"]
AUTHORING = kit_api["AUTHORING"]
DEST = AUTHORING / "DesertWellRefinement"


def material(name, texture):
    mat=bpy.data.materials.new(name)
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    shader=next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value=.9
    node=nodes.new("ShaderNodeTexImage")
    node.image=bpy.data.images.load(str(texture),check_existing=True)
    node.image.pack()
    nodes.active=node
    mat.node_tree.links.new(node.outputs["Color"],shader.inputs["Base Color"])
    return mat


def house(scene, mat, suffix, width, depth, height):
    name="RB_WellHouse"+suffix
    model=kit_api["adobe_model"](scene,mat,"RB_AdobeHouse"+suffix,name)
    kit=KitMesh()
    random=Random(8 if suffix=="A" else 16)
    # 뒤편에 마모된 기단 줄눈과 진흙 미장 보수면을 더한다.
    for row in range(2):
        count=9+row
        for i in range(count):
            stride=(width-.71)/count
            x=(i+.5-count/2)*stride + (.11 if row else -.052)
            kit.block(x,depth/2-.255,.31+row*.19,stride-.019,.12,
                      .166,.027,1,.007,random)
    for side in (-1,1):
        for index in range(7):
            y=(index-3)*(depth-.78)/7
            kit.block(side*(width/2-.204),y,.315,.115,(depth-.88)/7,
                      .21,.020,1,.009,random)
    for x in (-width*.27,width*.24):
        # 낮은 돌출 물끊기와 그 아래의 짧은 받침은 처마 외곽 안에 둔다.
        kit.block(x,depth/2-.18,height-.22,.38,.25,.125,.017,1)
        kit.block(x,depth/2-.17,height-.285,.175,.20,.075,.016,2)
    for x in (-width*.255,width*.219):
        # 흙벽의 얕은 통풍구에 목재 살과 돌 물받이를 얹는다.
        y=depth/2-.245
        z=height*.49
        kit.block(x,y,z,.61,.077,.52,.014,2)
        for dx in (-.21,-.07,.07,.21):
            kit.block(x+dx,y+.044,z+.047,.058,.027,.425,.008,2)
        kit.block(x,y+.019,z-.02,.77,.119,.087,.015,1)
        kit.block(x,y+.021,z+.474,.76,.114,.092,.018,1)
    trim=kit.object(name+"_Trim",scene,mat)
    bpy.ops.object.select_all(action="DESELECT")
    model.select_set(True)
    trim.select_set(True)
    bpy.context.view_layer.objects.active=model
    bpy.ops.object.join()
    model.data.name=name
    return model


def foundation(scene, mat):
    kit=KitMesh()
    kit.block(0,0,-.5,.952,.952,1,.012,1)
    rand=Random(217)
    for axis in range(2):
        for sign in (-1,1):
            for row,count in enumerate((10,12,9)):
                cuts=[-.498]+[-.498+i*.996/count+rand.uniform(-.023,.023) for i in range(1,count)]+[.498]
                for left,right in zip(cuts,cuts[1:]):
                    start=len(kit.vertices)
                    x=(left+right)*.5
                    y=sign*(.47+rand.uniform(-.004,.004))
                    z=-.49+row*.326
                    width=(right-left-.009)*.5
                    outline=[(-width+.009,-.029),(width-.009,-.029),(width,-.021),(width,.021),
                             (width-.009,.029),(-width+.009,.029),(-width,.021),(-width,-.021)]
                    rings=[[(x+a*factor,y+b*factor,layer+rand.uniform(-.005,.005)) for a,b in outline]
                           for layer,factor in ((z,1),(z+.306,.94))]
                    kit.solid(rings,1)
                    if axis:
                        kit.vertices[start:]=[(-y,x,z) for x,y,z in kit.vertices[start:]]
    return kit.object("RB_WellFoundation",scene,mat)


def stall(scene, mat):
    obj=kit_api["stall"](-.29).object("RB_WellStallSlope",scene,mat)
    kit_api["cleanup_normals"](obj.data)
    kit_api["stall_cloth_uv"](obj.data)
    return obj


def tube(kit, path, radii, tile, sides=10):
    points=[Vector(item) for item in path]
    rings=[]
    for index,(point,radius) in enumerate(zip(points,radii)):
        direction=(points[min(index+1,len(points)-1)]-points[max(index-1,0)]).normalized()
        u=direction.cross(Vector((0,1,0) if abs(direction.y)<.95 else (1,0,0))).normalized()
        v=direction.cross(u)
        rings.append([tuple(point+radius*(cos(i*2*pi/sides)*u+sin(i*2*pi/sides)*v)) for i in range(sides)])
    kit.solid(rings,tile)


def well(scene, mat):
    kit=KitMesh()
    rand=Random(71)
    for row,count in enumerate((14,13,15)):
        for i in range(count):
            start=i*2*pi/count+row*.132
            end=start+2*pi/count
            gap=.012+rand.random()*.012
            outer=1.115+rand.uniform(-.047,.035)
            inner=.697+rand.uniform(-.023,.023)
            low=-.02+row*.267+rand.uniform(-.012,.012)
            height=.263+rand.uniform(-.008,.012)
            rings=[]
            for z,inset in ((low,.041),(low+.039,0),(low+height-.037,0),(low+height,.045)):
                angles=[start+gap,start+(end-start)*.5,end-gap]
                outline=[(a,outer-inset) for a in angles]+[(a,inner+inset) for a in reversed(angles)]
                rings.append([(r*cos(a),r*sin(a),z+rand.uniform(-.011,.011)) for a,r in outline])
            kit.solid(rings,0)
    for x,y in [(1.53,.27),(-1.52,.27),(-1.01,1.17),(.99,1.22),(-1.46,-.82),
                (-.02,1.53),(-.47,-1.49),(.55,-1.42),(1.41,-.72)]:
        kit.block(x,y,-.066,rand.uniform(.47,.69),rand.uniform(.46,.71),.15,.1,0,.017,rand)
    for side in (-1,1):
        x=side*1.10
        tube(kit,[(x,0,-.10),(x+side*.007,.018,1.25),(x-side*.018,.004,2.32)],[.108,.091,.096],1,10)
        tube(kit,[(x,0,2.18),(x,.0,2.79),(x+side*.071,-.045,3.46)],[.081,.069,.049],1,9)
        for ys in (-1,1):
            tube(kit,[(x,0,1.91),(x,ys*.37,2.17),(x,ys*.81,2.17)],[.066,.052,.041],1,8)
    tube(kit,[(-1.26,0,2.675),(1.28,0,2.675)],[.089,.075],1,12)
    for side in (-1,1):
        tube(kit,[(-1.20,side*1.15,1.937), (1.19,side*1.15,1.937)],[.055,.052],1,9)
        for x in (-.98,-.34,.34,.98):
            tube(kit,[(x,0,2.62),(x,side*.60,2.29),(x,side*1.26,1.89)],[.059,.049,.037],1,8)
        # 겹친 갈대 매트와 불규칙한 처마 끝을 얇은 닫힌 메시로 만든다.
        for row in range(3):
            a=.43*row
            b=.43*(row+1)+.061
            for i in range(17):
                x=-1.257+2.514*(i+.5)/17
                y0,y1=side*a,side*(b+rand.uniform(-.025,.026))
                width=2.514/17*.992
                z0=2.748-.64*a+.015*(2-row)
                z1=2.748-.64*b + rand.uniform(-.018,.011)
                if y0>y1: y0,y1,z0,z1=y1,y0,z1,z0
                top=[(x-width/2,y0,z0),(x+width/2,y0,z0),(x+width/2,y1,z1),(x-width/2,y1,z1)]
                kit.solid([[(u,v,w-.052) for u,v,w in top],top],2)
    tube(kit,[(-1.25,0,1.64),(-.47,0,1.64),(.47,0,1.64),(1.31,0,1.64)],[.058,.126,.126,.055],1,14)
    tube(kit,[(1.27,0,1.64),(1.30,.17,1.62),(1.56,.17,1.62)],[.048,.044,.041],1,9)
    tube(kit,[(0,-.06,1.64),(0,-.096,1.25),(.016,-.102,.966)],[.014,.014,.015],2,9)
    bucket=[(.715,.152),(.935,.204),(.972,.201)]
    for i in range(16):
        a=(i+.03)*2*pi/16
        b=(i+.97)*2*pi/16
        rings=[[(r*cos(t)+.016,r*sin(t)-.09,z) for t,r in ((a,radius-.018),(a,radius),(b,radius),(b,radius-.018))]
               for z,radius in bucket]
        kit.solid(rings,1,2)
    tube(kit,[(.016,-.09,.711),(.016,-.09,.75)],[.143,.146],1,16)
    tube(kit,[(.178,-.09,.929),(.105,-.09,1.036),(.016,-.09,1.054),(-.078,-.09,1.037),(-.151,-.09,.929)],
         [.013]*5,1,8)
    obj=kit.object("RB_WellCanopy",scene,mat)
    kit_api["cleanup_normals"](obj.data)
    mesh=obj.data
    uv=mesh.uv_layers.active.data
    for poly in mesh.polygons:
        if poly.normal.z<.25 or not all(uv[i].uv.y<.5 and uv[i].uv.x<.5 for i in poly.loop_indices):
            continue
        if min(mesh.vertices[i].co.z for i in poly.vertices)<1.79:
            continue
        for i in poly.loop_indices:
            vertex=mesh.vertices[mesh.loops[i].vertex_index].co
            uv[i].uv=atlas_uv(vertex.x/2.55+.5,min(1,abs(vertex.y)/1.39),2)
    return obj


def palm(scene, mat, variant):
    kit=KitMesh()
    random=Random(variant*37)
    height=3.61 if variant==1 else 3.19
    bend=.38 if variant==1 else -.40
    def stem(t):
        return Vector((bend*t*t,.17*sin(t*pi),height*t))
    path=[stem(i/20) for i in range(21)]
    tube(kit,path,[.19-.071*i/20 for i in range(21)],1,13)
    tube(kit,[(0,0,-.18),(0,0,.02)],[.21,.195],1,13)
    for i in range(1,18):
        t=i*.053
        p=stem(t)
        base=.194-.067*t
        tube(kit,[p-Vector((0,0,.035)),p+Vector((0,0,.012))],[base,base+.013],1,13)
    top=stem(1)
    tube(kit,[top-Vector((0,0,.24)),top+Vector((0,0,.11))],[.142,.205],2,11)
    leaf_uv={}
    for j in range(12):
        theta=j*2.39996+random.uniform(-.17,.17)
        forward=Vector((cos(theta),sin(theta),0))
        side=Vector((-sin(theta),cos(theta),0))
        span=random.uniform(1.52,2.21)*(1.0 if variant==1 else .95)
        if j>=9: span*=.72
        crown=random.uniform(.64,1.19)+(0.28 if j>=9 else 0)
        drop=random.uniform(.39,.88)*(0.48 if j>=9 else 1)
        def axis(t):
            return top+forward*span*t+Vector((0,0,crown*sin(t*pi*.83)-drop*t*t))
        tube(kit,[axis(k/12) for k in range(13)],[.04-.033*k/12 for k in range(13)],3,6)
        for i in range(17):
            t=.125+i*.045
            for flip in (-1,1):
                u=t+random.uniform(-.014,.014)
                base=axis(u)
                length=(.09+.39*(sin(pi*u)**.82))*(1-u*.52)*random.uniform(.86,1.17)
                tip=base+side*(flip*length)+forward*(.12+.18*u)+Vector((0,0,-.12-.19*u))
                mid=base.lerp(tip,.46)+Vector((0,0,.037))
                width=.022+.029*sin(pi*u)
                start=len(kit.vertices)
                kit.vertices.extend(tuple(c) for c in (base,mid-forward*width,mid,mid+forward*width,tip))
                index=len(kit.faces)
                kit.faces.extend((tuple(start+k for k in (0,1,2)),tuple(start+k for k in (0,2,3)),
                                  tuple(start+k for k in (1,4,2)),tuple(start+k for k in (2,4,3))))
                kit.tiles.extend([3]*4);kit.grain.extend([None]*4)
                pattern=[(.45,.06),(.18,.47),(.47,.47),(.77,.47),(.52,.93)]
                for p in range(index,index+4):
                    leaf_uv[p]={start+k:atlas_uv(a,b,3) for k,(a,b) in enumerate(pattern)}
    obj=kit.object("RB_WellPalm"+str(variant),scene,mat)
    data=obj.data
    for p in data.polygons:
        if p.index not in leaf_uv:
            p.use_smooth=True
            continue
        for i in p.loop_indices:
            data.uv_layers.active.data[i].uv=leaf_uv[p.index][data.loops[i].vertex_index]
    # 기존 인스턴스의 Z 위쪽 로컬 축과 100배 배치 스케일에 맞춘다.
    data.transform(Matrix.Rotation(pi*.5,4,"X") @ Matrix.Scale(.01,4))
    data.update()
    return obj


def export(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(DEST/(obj.name+".fbx")),use_selection=True,
        object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
        apply_scale_options="FBX_SCALE_UNITS",bake_anim=False,add_leaf_bones=False)


def build():
    window=bpy.context.window
    prior=window.scene
    scene=bpy.data.scenes.new("RiverBasin Windbreak Well Art")
    scene.unit_settings.system="METRIC"
    window.scene=scene
    try:
        adobe=material("RB_Well_AdobeAtlas",AUTHORING/"DesertPorterRefinement/DesertPorterAlbedo.png")
        shelter=material("RB_Well_ShelterAtlas",DEST/"DesertWellAlbedo.png")
        models=[house(scene,adobe,"A",8,6,3.45),house(scene,adobe,"B",9.6,6.8,3.8),
                foundation(scene,adobe),well(scene,shelter),palm(scene,shelter,1),palm(scene,shelter,3),
                stall(scene,adobe)]
        report={}
        for model in models:
            data=model.data
            data.calc_loop_triangles()
            assert all(.001<u.uv.x<.999 and .001<u.uv.y<.999 for u in data.uv_layers.active.data),model.name
            assert all(p.area>1e-13 for p in data.polygons),model.name
            report[model.name]=len(data.loop_triangles)
            export(model)
        for obj, position in zip(models,[(-6,2,0),(6,2,0),(0,8,.5),(0,-4,0),(-4,-5,0),(4,-5,0),(0,-12,0)]):
            obj.location=position
            if "Palm" in obj.name:
                obj.scale=(100,100,100)
                obj.rotation_euler.x=-pi*.5
            if "Foundation" in obj.name:
                obj.scale=(7,5,.95)
        bpy.data.libraries.write(str(SOURCE/"DesertWellRefinement.blend"),{scene},compress=True)
        return report
    finally:
        window.scene=prior


result=build()
