"""돌을 깎아 만든 천구지기. 길이 단위는 미터이며 정면은 Blender +Y다."""
from pathlib import Path
from math import sin, cos, pi, exp, sqrt
from mathutils import Vector
import bpy
import bmesh


def build(project):
    root = Path(project)
    asset = root / "Assets/08.Models/Environment/PilgrimVaultHQ"
    window = bpy.context.window
    prior = window.scene
    scene = bpy.data.scenes.new("순례단 천구지기 저작")
    window.scene = scene
    verts, faces, slots, smoothing = [], [], [], []
    stone, bronze, star, recess = range(4)
    tau = 2*pi

    def rings(rows, slot, smooth=True, caps=True):
        n, start = len(rows[0]), len(verts)
        for row in rows:
            verts.extend(row)
        polys=[]
        for j in range(len(rows)-1):
            i=start+j*n
            for k in range(n):
                a,b=i+k,i+(k+1)%n
                polys.append((a,b,b+n,a+n))
        if caps:
            polys.extend((tuple(start+k for k in reversed(range(n))),
                          tuple(start+n*(len(rows)-1)+k for k in range(n))))
        faces.extend(polys)
        slots.extend([slot]*len(polys))
        smoothing.extend([smooth]*(len(polys)-(2 if caps else 0))+([False,False] if caps else []))

    def tube(points, radii, slot=stone, sides=10):
        p=[Vector(v) for v in points]
        rows=[]
        axis=min((Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))),
                 key=lambda v:abs(v.dot((p[1]-p[0]).normalized())))
        for i,c in enumerate(p):
            tangent=(p[min(i+1,len(p)-1)]-p[max(0,i-1)]).normalized()
            axis=(axis-tangent*axis.dot(tangent)).normalized()
            second=tangent.cross(axis)
            radius=radii[i] if isinstance(radii,list) else radii
            r,s=radius if isinstance(radius,tuple) else (radius,radius)
            rows.append([tuple(c+axis*(r*cos(tau*k/sides))+second*(s*sin(tau*k/sides))) for k in range(sides)])
        rings(rows,slot)

    def ovoid(c,scale,slot,sides=24,levels=14):
        rows=[]
        for j in range(levels+1):
            a=-pi/2+.025+(pi-.05)*j/levels
            rows.append([(c[0]+scale[0]*cos(a)*cos(tau*k/sides),c[1]+scale[1]*cos(a)*sin(tau*k/sides),
                          c[2]+scale[2]*sin(a)) for k in range(sides)])
        rings(rows,slot)

    def collar(z0,z1,w,d,bevel,slot):
        def rect(x,y,z):
            b=min(x,y)*.22
            return [(a,c,z) for a,c in [(x-b,y),(-x+b,y),(-x,y-b),(-x,-y+b),(-x+b,-y),(x-b,-y),(x,-y+b),(x,y-b)]]
        rings([rect(w-bevel,d-bevel,z0),rect(w,d,z0+bevel),rect(w,d,z1-bevel),
               rect(w-bevel,d-bevel,z1)],slot,False)

    # 다단 주춧돌과 돌을 물고 있는 금동 띠.
    for vals in [(0,.12,.85,.75,.022,stone),(.10,.19,.80,.70,.018,stone),
                 (.17,.245,.75,.655,.018,bronze),(.23,.47,.70,.605,.018,stone),
                 (.452,.53,.762,.667,.019,stone),(.515,.555,.78,.683,.008,bronze),
                 (.54,.62,.79,.69,.02,stone)]:
        collar(*vals)
    for side in (-1,1):
        for x in [-.48,-.24,0,.24,.48]:
            tube([(x-.076,side*.608,.30),(x,side*.619,.397),(x+.076,side*.608,.30)],.012,bronze,7)
    # 소맷자락·치마 밑단의 주름은 높이에 따라 골의 깊이와 방향이 달라진다.
    levels=[(.61,.56,.37,.013),(.64,.61,.39,.049),(.69,.605,.385,.057),(.94,.565,.36,.064),
            (1.25,.52,.32,.06),(1.60,.48,.31,.048),(1.91,.424,.29,.035),(2.05,.395,.285,.02),
            (2.19,.41,.284,.033),(2.49,.49,.30,.028),(2.68,.525,.31,.025),(2.81,.50,.30,.022),
            (2.91,.37,.26,.012),(2.97,.21,.20,.01)]
    def robe_radius(a,z,rx,ry,depth):
        shift=.48*sin(z*1.7)+.30*sin(2*a+z)
        fold=.68*cos(13*a+shift)+.32*cos(7*a-z*.85)
        return ((rx+depth*fold)*cos(a),(ry+depth*fold)*sin(a)-.025)
    rows=[]
    for z,rx,ry,amp in levels:
        row=[]
        for k in range(112):
            a=tau*k/112
            x,y=robe_radius(a,z,rx,ry,amp)
            row.append((x,y,z))
        rows.append(row)
    rings(rows,stone)
    # 허리의 띠와 보석 버클.
    for z,width,slot in [(2.06,.048,stone),(2.035,.008,bronze),(2.095,.009,bronze)]:
        rings([[(.417*cos(tau*i/48),.303*sin(tau*i/48)-.025,z+h) for i in range(48)]
               for h in (-width,width)],slot)
    ovoid((0,.300,2.068),(.088,.024,.067),bronze)
    ovoid((0,.322,2.068),(.050,.011,.039),recess)
    # 세로로 내려오는 띠자락을 몸판의 접선에 맞추고 양 가장자리에 자수를 넣는다.
    for side in (-1,1):
        path=[(.28,.139,2.93),(.295,.22,2.78),(.25,.27,2.56),(.21,.278,2.30),
              (.19,.257,2.08),(.21,.276,1.87),(.24,.281,1.63),(.273,.293,1.36),
              (.311,.309,1.11),(.337,.322,.91)]
        for delta in (-.058,.058):
            tube([(side*x+delta,y+.014,z) for x,y,z in path],.009,bronze,8)
        rows=[]
        for x,y,z in path:
            c=side*x
            rows.append([(c-.067,y-.012,z),(c+.067,y-.012,z),(c+.067,y+.008,z),(c-.067,y+.008,z)])
        rings(rows,stone)
    # 목, 어깨에서 흘러내린 망토와 굵은 팔꿈치 주름.
    ovoid((0,-.015,3.00),(.208,.18,.246),stone)
    for side in (-1,1):
        shoulder=[(side*.32,-.008,2.82),(side*.50,.005,2.79),(side*.535,.035,2.64),
                  (side*.55,.10,2.43),(side*.54,.145,2.30),(side*.50,.19,2.25)]
        tube(shoulder,[(.20,.19),(.21,.225),(.218,.218),(.184,.18),(.16,.155),(.115,.13)],stone,24)
        sleeve=[(side*.525,.12,2.30),(side*.53,.18,2.27),(side*.49,.26,2.29),
                (side*.42,.35,2.33),(side*.345,.416,2.37),(side*.30,.45,2.39)]
        tube(sleeve,[.145,.162,.16,.143,.129,.112],stone,24)
        tube(sleeve[-3:], [.142,.14,.128],bronze,24)
        for j in range(3):
            tube([(side*(.55-.012*j),.16+.019*j,2.38+.078*j),(side*(.62-.009*j),.12,2.42+.078*j),
                  (side*.65,.02,2.44+.078*j)], [.012,.030,.010],stone,9)
        # 손바닥에서 천구 아래로 들어가는 네 손가락과 위로 감싸는 엄지를 따로 깎는다.
        ovoid((side*.226,.474,2.398),(.13,.087,.082),stone)
        for j in range(4):
            yy=.432+j*.040
            tube([(side*.213,yy,2.387),(side*.157,yy+.015,2.365),(side*.093,yy+.024,2.376),
                  (side*.064,yy+.022,2.40)], [.030,.032,.026,.015],stone,10)
        tube([(side*.26,.51,2.413),(side*.247,.55,2.466),(side*.203,.566,2.511),
              (side*.176,.57,2.519)], [.044,.043,.032,.015],stone,12)
    # 얼굴 타원 단면에 뺨·관자·턱의 볼륨을 넣고 안와와 입술을 얕게 판다.
    head=[(3.035,.084,.10),(3.07,.143,.16),(3.14,.198,.175),(3.24,.232,.185),
          (3.33,.246,.197),(3.41,.25,.194),(3.49,.238,.181),(3.59,.215,.172),(3.65,.154,.12)]
    rows=[]
    for z,rx,ry in head:
        row=[]
        for i in range(48):
            a=tau*i/48;x=rx*cos(a);front=max(0,sin(a));y=.105+ry*sin(a)
            y+=front*(.021*exp(-((abs(x)-.14)/.075)**2-((z-3.32)/.064)**2)
                      -.027*exp(-((abs(x)-.107)/.065)**2-((z-3.419)/.037)**2))
            row.append((x,y,z))
        rows.append(row)
    rings(rows,stone)
    for side in (-1,1):
        eye=[(.044,.282,3.405),(.080,.296,3.416),(.121,.294,3.418),(.157,.273,3.412),(.18,.258,3.404)]
        tube([(side*x,y,z) for x,y,z in eye],[.005,.010,.012,.008,.003],recess,10)
        tube([(side*x,y+.004,z+.010) for x,y,z in eye],[.006,.014,.016,.012,.003],stone)
        tube([(side*x,y,z-.011) for x,y,z in eye],[.003,.007,.009,.007,.003],stone)
        tube([(side*.026,.28,3.446),(side*.07,.30,3.465),(side*.119,.295,3.47),
              (side*.164,.267,3.46),(side*.19,.241,3.447)],[.012,.026,.023,.018,.007],stone,12)
    tube([(0,.274,3.47),(0,.296,3.43),(0,.320,3.38),(0,.348,3.328),(0,.351,3.313)],
         [(.027,.024),(.026,.030),(.032,.031),(.045,.038),(.045,.021)],stone,16)
    for side in (-1,1):
        ovoid((side*.036,.321,3.31),(.027,.029,.019),stone,18,10)
        ovoid((side*.034,.344,3.303),(.012,.004,.005),recess,14,6)
    for slot,dz,r in [(stone,.011,.011),(recess,0,.004),(stone,-.012,.012)]:
        tube([(-.083,.278,3.235+dz),(-.041,.292,3.24+dz),(0,.30,3.236+dz),
              (.041,.292,3.24+dz),(.083,.278,3.235+dz)],[.002,r,r,r,.002],slot)
    # 두건은 얼굴 앞이 열린 타원형 껍질이며, 개구부 안쪽에 깊은 그림자 면을 둔다.
    def hood(a,rx,rz,y,zc):
        return (rx*cos(a)*(1-.12*sin(a)),y+.047*sin(a),zc+rz*sin(a)+.040*max(0,sin(a))**6)
    profiles=[(.055,.08,-.32,3.51),(.30,.39,-.26,3.49),(.385,.485,-.14,3.47),
              (.405,.505,.02,3.455),(.381,.494,.165,3.45),(.345,.438,.237,3.46),
              (.30,.390,.27,3.46),(.286,.37,.234,3.46),(.25,.333,.15,3.46)]
    rings([[hood(tau*i/64,*s) for i in range(64)] for s in profiles],stone)
    for side in (-1,1):
        scarf=[(side*.28,.15,3.32),(side*.31,.17,3.14),(side*.34,.15,2.99),
               (side*.36,.105,2.88),(side*.41,.105,2.80),(side*.46,.10,2.74)]
        tube(scarf,[(.07,.092),(.09,.11),(.09,.115),(.102,.11),(.10,.087),(.04,.05)],stone,20)
    # 짧은 어깨망토는 옆으로 솟고 앞뒤로 내려오는 연속된 석조 주름이다.
    mantle=[]
    for rx,ry,center,fall in [(.245,.216,2.996,.025),(.396,.29,2.94,.053),
                              (.505,.327,2.856,.085),(.608,.359,2.74,.13),
                              (.647,.368,2.649,.172),(.651,.37,2.628,.174)]:
        row=[]
        for i in range(96):
            a=tau*i/96
            wave=.014*cos(12*a+.45)*max(0,(rx-.245)/.4)
            x=(rx+wave)*cos(a);y=(ry+wave)*sin(a)
            z=center+fall*abs(cos(a))-.025*sin(a)
            row.append((x,y,z))
        mantle.append(row)
    rings(mantle,stone)
    tube(mantle[-2]+[mantle[-2][0]],.010,bronze,8)
    for rx,rz,yy,zc in [(.313,.404,.265,3.46)]:
        rim=[hood(tau*i/96,rx,rz,yy,zc) for i in range(97)]
        tube(rim,.007,bronze,8)
    # 천문반 모양의 망토 여밈쇠와 여덟 방향의 작고 도드라진 별살.
    ovoid((0,.349,2.785),(.088,.021,.084),bronze,24,12)
    ovoid((0,.368,2.785),(.062,.009,.060),recess,24,10)
    for i in range(8):
        a=tau*i/8
        tube([(0,.381,2.785),(.046*cos(a),.381,2.785+.046*sin(a))],
             [.006,.002],bronze,7)
    ovoid((0,.382,2.785),(.014,.008,.014),bronze,12,8)
    # 천구를 감싸는 세 개의 금동 궤도와 작은 극축.
    centre=Vector((0,.526,2.603))
    ovoid(centre,(.195,.195,.195),star,40,24)
    for angle,tilt in [(0,.22),(1.047,1.33),(-.87,1.44)]:
        u=Vector((cos(angle),sin(angle),0))
        v=Vector((-sin(angle)*cos(tilt),cos(angle)*cos(tilt),sin(tilt)))
        pts=[tuple(centre+.213*(u*cos(tau*i/64)+v*sin(tau*i/64))) for i in range(65)]
        tube(pts,.010,bronze,8)
    ovoid((0,.526,2.831),(.022,.022,.034),bronze,18,10)
    mesh=bpy.data.meshes.new("PilgrimCelestialGuardian")
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    for poly,slot,s in zip(mesh.polygons,slots,smoothing):
        poly.material_index=slot;poly.use_smooth=s
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    bm.to_mesh(mesh);bm.free()
    for n,color,metal,rough in [("GuardianLimestone",(.44,.40,.30,1),0,.82),
                                 ("GuardianBronze",(.34,.155,.046,1),.72,.37),
                                 ("GuardianAether",(.055,.29,.32,1),.18,.24),
                                 ("GuardianRecess",(.055,.044,.034,1),0,.87)]:
        mat=bpy.data.materials.new(n);mat.use_nodes=True
        bsdf=next(k for k in mat.node_tree.nodes if k.type=="BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value=color
        bsdf.inputs["Metallic"].default_value=metal;bsdf.inputs["Roughness"].default_value=rough
        if n=="GuardianLimestone":
            for suf in ["Albedo","Normal"]:
                tex=mat.node_tree.nodes.new("ShaderNodeTexImage")
                tex.image=bpy.data.images.load(str(asset/("PilgrimLimestone_"+suf+".png")),check_existing=True)
                if suf=="Albedo":mat.node_tree.links.new(tex.outputs["Color"],bsdf.inputs["Base Color"])
                else:
                    tex.image.colorspace_settings.name="Non-Color"
                    normal=mat.node_tree.nodes.new("ShaderNodeNormalMap");normal.inputs["Strength"].default_value=.42
                    mat.node_tree.links.new(tex.outputs["Color"],normal.inputs["Color"])
                    mat.node_tree.links.new(normal.outputs["Normal"],bsdf.inputs["Normal"])
        if n=="GuardianAether":
            bsdf.inputs["Emission Color"].default_value=(.22,.87,.91,1)
            bsdf.inputs["Emission Strength"].default_value=1.7
        mesh.materials.append(mat)
    uv=mesh.uv_layers.new(name="CarvedStone")
    for poly in mesh.polygons:
        a=max(range(3),key=lambda k:abs(poly.normal[k]))
        for i in poly.loop_indices:
            x,y,z=mesh.vertices[mesh.loops[i].vertex_index].co
            u,v=((y,z),(x,z),(x,y))[a];uv.data[i].uv=(u/.91,v/.91)
    obj=bpy.data.objects.new("PilgrimCelestialGuardian",mesh)
    scene.collection.objects.link(obj);obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(asset/"Guardian/PilgrimCelestialGuardian.fbx"),use_selection=True,
                  object_types={"MESH"},axis_forward="-Z",axis_up="Y",bake_space_transform=True,
                  apply_scale_options="FBX_SCALE_ALL",use_tspace=True,use_triangles=True,mesh_smooth_type="FACE",
                  bake_anim=False,add_leaf_bones=False,path_mode="STRIP")
    print(obj.name,len(mesh.polygons),obj.dimensions[:])
    window.scene=prior
    return scene,obj
