"""기존 엘프 건축 모듈의 피벗과 LOD 계약을 유지하는 근접 제작본."""
from pathlib import Path
import math
import json
import runpy
import bpy

DEST = Path(__file__).resolve().parent
kit = runpy.run_path(str(DEST.parent / "build-elven-kit.py"))


def rod(m, a, b, radius, mat="Bronze"):
    m.tube([a, b], [(radius, radius)] * 2, mat, 8)


def leaf(m, x, y, z, width, height, segments):
    for side in (-1, 1):
        points = [(x + side * width * math.sin(math.pi * i / segments),
                   y, z + height * i / segments) for i in range(segments+1)]
        m.tube(points, [(.023, .023)] * len(points), "Bronze", 6)


def embellish(m, kind, lod):
    if kind=="Market":
        timber={i for face,tag in zip(m.f,m.tags) if tag in ("Ash","PaleAsh") for i in face}
        for i in timber:
            x,y,z=m.v[i]
            if abs(x)<2.1 and .85<abs(y)<1.90 and z>2.1:
                cap=3.04-.67*abs(x/2.25)**1.45-.15*(y/2.17)**2
                m.v[i]=(x,y,min(z,cap-.04))
    if kind=="Dwelling":
        panel_count=[13,8,5][lod]
        for idx in range(2*panel_count):
            start=16*idx
            points=m.v[start:start+16]
            center=sum(p[1] for p in points)/16
            if abs(center+.29)<1.32:
                m.v[start:start+16]=[(x-math.copysign(.22,x),y,z) for x,y,z in points]
        for i in range(14 if lod==0 else 7):
            n=14 if lod==0 else 7
            m.board(-2.38+(i+.5)*4.76/n,-.24,.023,4.76/n-.004,4.05,.044,"Ash")
        for i in range(26 if lod==0 else 14):
            n=26 if lod==0 else 14
            x=-2.41+(i+.5)*4.82/n
            top=min(5.54,5.60-1.03*abs(x)**.8)
            lower=3.33-.45*min(1,abs(x)/.82)**2 if abs(x)<.94 else .11
            m.board(x,1.795,(top+lower)/2,4.82/n+.005,.075,top-lower,"Ash")
            m.board(x,-2.337,(top+.11)/2,4.82/n+.005,.057,top-.11,"Ash")
        for side in (-1,1):
            m.board(side*2.204,-.26,1.53,.041,4.16,2.98,"Ash")
    if lod == 2:
        return
    if kind == "Hall":
        for side in (-1,1):
            for j in range(11 if lod==0 else 7):
                k=11 if lod==0 else 7
                y=-.92+1.84*j/(k-1)
                points=[]
                for step in range(11):
                    t=.055+.92*step/10
                    points.append((side*(4.82+.57*y*y)*t,5.8*y*(1-.19*t*t),
                                   7.25+1.03*y**4-4.04*t**.70-.15))
                m.tube(points,[(.077,.104)]*11,"Ash",8)
        for end in (-1,1):
            y=end*4.55
            rod(m,(-2.27,y,4.66),(2.27,y,4.66),.106,"EndGrain")
            for side in (-1,1):
                rod(m,(side*2.20,y,4.68),(0,y,6.98),.103,"PaleAsh")
                rod(m,(side*1.73,y,4.68),(side*.78,y,5.74),.066,"Ash")
                rod(m,(side*.78,y,4.69),(side*.78,y,5.98),.075,"Ash")
                for x,z in ((2.1,4.72),(.78,4.68),(.78,5.74)):
                    rod(m,(side*x,y+end*.055,z),(side*x,y+end*.14,z),.065,"Bronze")
            rod(m,(0,y,4.65),(0,y,6.99),.095,"EndGrain")
        # 처마 끝 녹청 판재의 접힌 단면과 암갈색 물끊기.
        for side in (-1,1):
            for i in range(24 if lod==0 else 12):
                count=24 if lod==0 else 12
                def lip(u,v):
                    s=2*(i+.5)/count-1+(u-.5)*1.92/count
                    return (side*(4.82+.57*s*s),5.8*s*.81,3.33+1.03*s**4-.13*v)
                m.grid(lip,2,1,"VerdigrisDark",flip=side>0)
        for y in (-4.35, 4.35):
            for side in (-1, 1):
                x = side * 3.2
                for z, radius in ((.22,.29), (.28,.27), (.50,.24)):
                    m.tube([(x,y,z), (x,y,z+.045)], [(radius,radius)]*2, "Bronze", 12)
                for j in range(3 if lod == 0 else 1):
                    leaf(m, x-side*(.14+j*.29), y+.27, 2.95+j*.35, .12, .72, 7)
    elif kind == "Dwelling":
        for side in (-1,1):
            x=side*2.30
            m.board(x+side*.062,-.29,1.90,.072,1.51,1.36,"EndGrain")
            m.board(x+side*.10,-.29,1.90,.042,1.28,1.12,"Glass")
            for j in (-1,0,1):
                m.board(x+side*.139,-.29+j*.52,1.90,.075,.071,1.22,"Bronze")
            for z in (1.36,1.92,2.44):
                m.board(x+side*.142,-.29,z,.069,1.28,.073,"PaleAsh")
            for wing in (-1,1):
                for j in range(5):
                    m.board(x+side*.123,-.29+wing*.91,1.46+j*.21,.087,.36,.175,"Ash")
                m.board(x+side*.178,-.29+wing*.91,1.52,.045,.44,.065,"Bronze")
            m.board(x+side*.10,-.29,1.26,.26,1.77,.12,"PaleAsh")
        # 양쪽 입면의 판재 사이 틈을 메우고 실내에서 보이는 창틀과 벽 하부를 구성한다.
        for side in (-1,1):
            x = side*1.66
            m.board(x,1.81,1.82,1.51,.07,3.60,"Ash")
            for y in (1.745, -2.30):
                m.board(x,y,1.92,.90,.06,1.28,"EndGrain")
                m.board(x,y+(-.05 if y>0 else .05),1.94,.69,.045,1.05,"Glass")
                for dx in (-.34,0,.34):
                    m.board(x+dx,y+(-.08 if y>0 else .08),1.94,.045,.05,1.1,"PaleAsh")
            for y in (2.17,-2.69):
                leaf(m,x,y,1.55,.21,.86,8)
            for z in (.23,.95,2.82):
                m.board(side*2.37,-.26,z,.10,4.10,.11,"PaleAsh")
            for y in (-1.75,-.25,1.16):
                m.board(side*2.37,y,1.65,.14,.15,2.87,"EndGrain")
            if lod == 0:
                for y in (-1.75,-.25,1.16):
                    rod(m,(side*2.28,y,.95),(side*2.26,y,.95),.04)
    elif kind == "Market":
        for side in (-1,1):
            for j in range(12):
                def hem(u,v):
                    t=(j+u)/12
                    return (side*2.25,4.34*(t-.5),2.37-.15*(2*t-1)**2+
                            .036*math.cos(t*9*math.pi)-v*(.14+.07*math.sin(math.pi*u)))
                m.grid(hem,4,1,"Canvas",flip=side>0)
                m.grid(lambda u,v:(hem(u,v)[0]-.015*side,*hem(u,v)[1:]),4,1,"Canvas",flip=side<0)
        for x in (-1.42,1.42):
            for y in (-1.26,-.42):
                rod(m,(x,y,.13),(x*.76,y,.80),.045,"Ash")
        for x in (-.98, .92):
            for i in range(5):
                m.board(x+(i-2)*.12,-.85,.961,.11,.53,.055,"Ash")
            for y in (-1.12,-.58):
                m.board(x,y,1.01,.64,.045,.11,"PaleAsh")
            for side in (-1,1):
                m.board(x+side*.31,-.85,1.01,.045,.54,.11,"PaleAsh")
        for x in (-1.93,1.93):
            for j in range(3):
                leaf(m,x,-1.64,1.70+j*.20,.052,.19,6)
    elif kind == "Dye":
        for side in (-1,1):
            for j in range(12 if lod == 0 else 6):
                a = math.tau*j/(12 if lod == 0 else 6)
                rod(m,(1.23*side+.394*math.cos(a),-.72+.394*math.sin(a),.14),
                    (1.23*side+.446*math.cos(a),-.72+.446*math.sin(a),.70),.018,"EndGrain")
        for j in range(5):
            x = -1.8+j*.74
            for dx in (.065,.40):
                rod(m,(x+dx,.015,2.78),(x+dx,0,2.98),.025,"PaleAsh")


def run():
    # 이 스크립트는 원본 .blend를 연 별도 백그라운드 Blender에서만 실행한다.
    for key in kit["PALETTE"]:
        kit["MATS"][key]=bpy.data.materials["RBElf_"+key]
    mapping={"Ash":"AshGrain","PaleAsh":"AshGrain","EndGrain":"AshGrain",
             "Verdigris":"Copper","VerdigrisDark":"Copper","VerdigrisLight":"Copper",
             "Canvas":"OchreLinen","CanvasRed":"RedLinen","GreenLinen":"GreenLinen"}
    green=bpy.data.materials.new("RBElf_GreenLinen")
    kit["MATS"]["GreenLinen"]=green
    tints={"Ash":(.91,.77,.61),"PaleAsh":(1,.96,.83),"EndGrain":(.56,.43,.32),
           "Verdigris":(.85,.92,.88),"VerdigrisLight":(1,1,.94),"VerdigrisDark":(.58,.70,.68)}
    manifest={}
    for key,filename in mapping.items():
        material=kit["MATS"][key]
        material.use_nodes=True
        nodes=material.node_tree.nodes
        surface=next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
        tex=nodes.new("ShaderNodeTexImage")
        tex.image=bpy.data.images.load(str(DEST/(filename+".png")),check_existing=True)
        tint=tints.get(key,(1.,1.,1.))
        mix=nodes.new("ShaderNodeMixRGB")
        mix.blend_type="MULTIPLY"
        mix.inputs[0].default_value=1
        mix.inputs[2].default_value=(*tint,1)
        material.node_tree.links.new(tex.outputs["Color"],mix.inputs[1])
        material.node_tree.links.new(mix.outputs[0],surface.inputs["Base Color"])
        surface.inputs["Roughness"].default_value=.60 if filename=="Copper" else .82
        manifest[material.name]={"texture":filename+".png","tintLinear":[*tint,1],
                                 "roughness":surface.inputs["Roughness"].default_value}
    for key,rgb in kit["PALETTE"].items():
        manifest.setdefault("RBElf_"+key,{"texture":None,"tintLinear":[*rgb,1],"roughness":.65})
        if key not in mapping:
            mat=kit["MATS"][key]
            mat.use_nodes=True
            bsdf=next(n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
            bsdf.inputs["Base Color"].default_value=(*rgb,1)
    counts={}
    for kind in ("Hall","Dwelling","Market","Dye"):
        col=bpy.data.collections["RBElf_"+kind]
        bpy.ops.object.select_all(action="DESELECT")
        for lod in range(3):
            obj=col.objects["SM_RBElf_"+kind+"_LOD"+str(lod)]
            mesh=kit[kind.lower()](lod)
            if kind=="Dye":
                mesh.tags=["GreenLinen" if t in ("Verdigris","VerdigrisDark") else t for t in mesh.tags]
            embellish(mesh,kind,lod)
            new=mesh.object("Working",col)
            old=obj.data
            obj.data=new.data
            bpy.data.objects.remove(new,do_unlink=True)
            oldname=old.name
            if old.users==0:
                bpy.data.meshes.remove(old)
            obj.data.name=oldname
            # 넓은 판의 목리는 부재의 장축으로 투영한다.
            uv=obj.data.uv_layers.active
            for p in obj.data.polygons:
                if obj.data.materials[p.material_index].name not in ("RBElf_Ash","RBElf_PaleAsh","RBElf_EndGrain"):
                    continue
                if len(p.vertices)!=4:
                    continue
                vs=[obj.data.vertices[v].co for v in p.vertices]
                u=(vs[1]-vs[0]).normalized()
                v=p.normal.cross(u).normalized()
                if (vs[1]-vs[0]).length>(vs[-1]-vs[0]).length:
                    u,v=v,u
                for li,co in zip(p.loop_indices,vs):
                    uv.data[li].uv=(co.dot(u)/.72,co.dot(v)/2.6)
            obj.hide_set(False)
            obj.select_set(True)
            obj.location.x=0
            obj.data.calc_loop_triangles()
            counts[obj.name]=len(obj.data.loop_triangles)
        bpy.ops.export_scene.fbx(filepath=str(DEST/("SM_RBElf_"+kind+".fbx")),use_selection=True,
            axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,apply_unit_scale=True,path_mode="RELATIVE")
        for obj in col.objects:
            obj.select_set(False)
            obj.hide_set(not obj.name.endswith("LOD0"))
            obj.location.x={"Hall":0,"Market":20,"Dwelling":35,"Dye":55}[kind]
    for filename in set(mapping.values()):
        bpy.data.images[filename+".png"].pack()
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(DEST/"ElvenVillage_CloseRange.blend"))
    (DEST/"materials.json").write_text(json.dumps(manifest,indent=2),encoding="utf8")
    return counts
