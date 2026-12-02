"""성채 길드와 골조·기와·재질을 공유하는 점포 제작. Blender MCP에서 실행한다."""
import ast
import math
from math import sin, cos, pi
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
GUILD = ROOT / 'Tools/RiverBasinWorld/Source/CitadelGuildHall'
cube = [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]

# 원본 스크립트가 실행하면서 만드는 길드 씬·파일을 건드리지 않고 제작 함수만 가져온다.
source = ast.parse((GUILD / 'build_guild.py').read_text(encoding='utf-8-sig'))
helpers = {'add','box','rod','roof','turned','carved','beam'}
definitions = [n for n in source.body if isinstance(n,ast.FunctionDef) and n.name in helpers]
exec(compile(ast.Module(body=definitions,type_ignores=[]), str(GUILD / 'build_guild.py'), 'exec'))


def ring(material,x,y,z,radius,thickness,segments=32):
    for i in range(segments):
        a,b = 2*pi*i/segments,2*pi*(i+1)/segments
        rod(material,(x+radius*cos(a),y+radius*sin(a),z),
            (x+radius*cos(b),y+radius*sin(b),z),thickness,N=6)


def basket(x,y,z,r):
    turned('Timber',x,y,z,[(0,r*.68),(.05,r*.72),(.38,r),(.4,r),(.38,r*.89),(.07,r*.60)])
    for i in range(25):
        a=2*pi*i/25
        rod('Oak',(x+r*.70*cos(a),y+r*.70*sin(a),z+.02),
            (x+r*cos(a+.08),y+r*sin(a+.08),z+.4),.012,N=5)
    for i in range(6):
        ring('Linen',x,y,z+.05+.068*i,r*(.73+.053*i),.014)


def sack(x,y,z,r):
    turned('Linen',x,y,z,[(0,r*.73),(.08,r),(.27,r*1.04),(.49,r*.81),(.60,r*.30),(.65,r*.28),(.72,r*.52)])
    ring('Oak',x,y,z+.62,r*.30,.024)


def bottle(x,y,z,r,h,mat):
    turned(mat,x,y,z,[(0,r*.7),(.06*h,r),(.56*h,r),(.78*h,r*.43),
                       (.86*h,r*.36),(.88*h,r*.45),(.95*h,r*.45)],24)
    turned('Oak',x,y,z+.95*h,[(0,r*.32),(.07*h,r*.36)])


def lantern(x,y,z,r):
    turned('Light',x,y,z,[(0,r*.53),(.14*r,r*.82),(.54*r,r),(1.54*r,r),
                          (1.96*r,r*.75),(2.07*r,r*.50)])
    for i in range(8):
        a=pi*i/4
        rod('Brass',(x+r*cos(a),y+r*sin(a),z+.45*r),
            (x+r*cos(a),y+r*sin(a),z+1.61*r),.015,N=8)
    for h,k in [(0,.57),(.45,1),(1.61,1),(2.06,.56)]:
        ring('Brass',x,y,z+h*r,k*r,.018)
    rod('Timber',(x,y,z+2.07*r),(x,y,z+2.07*r+.35),.018)


def display_sword(x,y,z,s=1):
    # 고정된 장식용 검의 양면 능선과 끝 실루엣.
    coords=[(-.073,0),(.073,0),(.061,.84),(0,1),(-.061,.84)]
    verts=[(x+a*s,y+b*s,z+c*s) for b in [-.018,.018] for a,c in coords]
    verts.extend([(x,y-.047*s,z+.40*s),(x,y+.047*s,z+.40*s)])
    faces=[(i,(i+1)%5,10) for i in range(5)]
    faces += [(5+(i+1)%5,5+i,11) for i in range(5)]
    faces += [(i,5+i,5+(i+1)%5,(i+1)%5) for i in range(5)]
    add('Steel',verts,faces)
    rod('Brass',(x-.18*s,y,z),(x+.18*s,y,z),.041*s,N=12)
    rod('Leather',(x,y,z-.28*s),(x,y,z),.048*s,N=14)
    for i in range(7):
        h=z-.26*s+i*.036*s
        ring('Cinnabar',x,y,h,.048*s,.008*s,12)
    turned('Brass',x,y,z-.33*s,[(0,.031*s),(.034*s,.067*s),(.065*s,.046*s)])


def counter(x,y,width):
    box('Timber',x,y,.69,width,.82,.94,True)
    box('Oak',x,y,1.19,width+.12,.93,.115)
    panels=max(2,round(width/.82))
    for i in range(panels):
        a=x-width/2+(i+.5)*width/panels
        box('Oak',a,y-.42,.67,width/panels-.08,.046,.67)
        box('Timber',a,y-.451,.67,width/panels-.19,.02,.52)
    for end in [-1,1]:
        box('Brass',x+end*(width/2-.14),y-.48,1.15,.19,.035,.09)


def shelf(x,y,w,heights):
    for dx in [-w/2,w/2]:
        for dy in [-.30,.30]:
            box('Timber',x+dx,y+dy,(heights[-1]+.18)/2,.10,.10,heights[-1]-.12)
    for z in heights:
        box('Oak',x,y,z,w+.11,.75,.09)
    box('COL',x,y,(heights[-1]+.19)/2,w+.11,.75,heights[-1]-.1)


def load_materials():
    with bpy.data.libraries.load(str(GUILD/'CitadelGuildHall.blend')) as (src,dst):
        dst.materials=[n for n in src.materials if n.startswith('Guild_')]
    mats={m.name.split('Guild_')[-1].split('.')[0]:m for m in dst.materials}
    for name,color,metal,rough in [
        ('Steel',(.42,.53,.58),.85,.27),('Leather',(.10,.041,.023),.04,.75),
        ('Soot',(.045,.033,.026),.08,.95),('Water',(.061,.25,.23),.45,.18)]:
        mat=bpy.data.materials.new('Shop_'+name)
        mat.use_nodes=True
        bs=mat.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=(*color,1)
        bs.inputs['Metallic'].default_value=metal
        bs.inputs['Roughness'].default_value=rough
        mat.diffuse_color=(*color,1)
        mats[name]=mat
    return mats


def build_meshes(scene,geo,mats):
    obs=[]
    for (part,mat),(verts,faces) in geo.items():
        coll=mat=='COL'
        name=('COL_'+part if coll else 'VIS_'+part+'_'+mat)
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces)
        mesh.validate()
        mesh.update()
        obj=bpy.data.objects.new(name,mesh)
        scene.collection.objects.link(obj)
        obs.append(obj)
        if coll:
            obj.display_type='WIRE'
            obj.hide_render=True
            continue
        if mat in {'Oak','Timber','Stone','Steel','Soot'} and part not in {'Roof','Floor'}:
            bm=bmesh.new()
            bm.from_mesh(mesh)
            bm.normal_update()
            edges=[e for e in bm.edges if e.is_manifold and e.calc_length()>.08 and e.calc_face_angle(0)>.7]
            if edges:
                bmesh.ops.bevel(bm,geom=edges,offset=.013,segments=2,affect='EDGES',clamp_overlap=True)
            bm.to_mesh(mesh)
            bm.free()
        mesh.materials.append(mats[mat])
        uv=mesh.uv_layers.new(name='SurfaceUV')
        for p in mesh.polygons:
            axis=max(range(3),key=lambda j:abs(p.normal[j]))
            axes=[i for i in range(3) if i!=axis]
            coords=[mesh.vertices[i].co for i in p.vertices]
            if mat in {'Timber','Oak'}:
                axes.sort(key=lambda i:max(v[i] for v in coords)-min(v[i] for v in coords))
            for li in p.loop_indices:
                v=mesh.vertices[mesh.loops[li].vertex_index].co
                uv.data[li].uv=(v[axes[0]]/2.1,v[axes[1]]/2.1)
    return obs


def add_sign(scene,mats,text,y,z):
    font=bpy.data.fonts.load('C:/Windows/Fonts/NotoSerifKR-VF.ttf',check_existing=True)
    letters=bpy.data.curves.new('Inscription','FONT')
    letters.body=text
    letters.font=font
    letters.align_x='CENTER'
    letters.align_y='CENTER'
    letters.size=.62
    letters.extrude=.006
    letters.bevel_depth=.001
    obj=bpy.data.objects.new('VIS_Inscription',letters)
    scene.collection.objects.link(obj)
    obj.location=(0,y,z)
    obj.rotation_euler.x=pi/2
    letters.materials.append(mats['Paper'])
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.convert(target='MESH')
    obj=bpy.context.active_object
    uv=obj.data.uv_layers.new(name='SurfaceUV')
    for loop in obj.data.loops:
        p=obj.data.vertices[loop.vertex_index].co
        uv.data[loop.index].uv=(p.x,p.y)
    return obj


def camera(scene,label,eye,aim,lens):
    data=bpy.data.cameras.new(label)
    obj=bpy.data.objects.new(label,data)
    scene.collection.objects.link(obj)
    obj.location=eye
    obj.rotation_euler=(Vector(aim)-obj.location).to_track_quat('-Z','Y').to_euler()
    data.lens=lens
    return obj


def lighting(scene):
    scene.world=bpy.data.worlds.new('ShopDaylight')
    scene.world.use_nodes=True
    bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND')
    bg.inputs['Color'].default_value=(.55,.65,.75,1)
    bg.inputs['Strength'].default_value=.70
    for name,eye,power,size,color in [('Sun',(-7,-12,14),11000,7,(1,.84,.68)),
        ('Courtyard',(6,-6,5),2300,5,(.78,.87,1)),('Bounce',(0,-1,3.1),380,3,(1,.9,.76))]:
        data=bpy.data.lights.new(name,'AREA')
        data.energy=power
        data.size=size
        data.color=color
        obj=bpy.data.objects.new(name,data)
        scene.collection.objects.link(obj)
        obj.location=eye
        obj.rotation_euler=(Vector((0,.5,1.1))-obj.location).to_track_quat('-Z','Y').to_euler()
    scene.render.engine='CYCLES'
    scene.cycles.samples=5
    scene.cycles.use_denoising=True
    scene.render.resolution_x=960
    scene.render.resolution_y=600
    scene.render.resolution_percentage=100


def forge(x,y):
    # 화구 개구부에는 내화재 테두리와 숯의 잔불을 남긴다.
    box('Stone',x,y,.57,2.5,1.68,.84,True)
    box('Soot',x,y,1.03,2.32,1.51,.15)
    for side in [-1,1]:
        box('Stone',x+side*.96,y,1.43,.37,1.51,.82,True)
    box('Soot',x,y+.56,1.46,1.69,.38,.78)
    for i in range(9):
        a=pi*i/8
        ux=x+.81*cos(a)
        uz=1.63+.53*sin(a)
        rod('Stone',(ux,y-.73,uz),(ux,y+.65,uz),.205,N=8)
    for i in range(12):
        dx=(i%4-1.5)*.28
        dy=(i//4-1)*.21
        turned('Cinnabar' if i%3 else 'Light',x+dx,y+dy,1.11,[(0,.13),(.08,.18),(.15,.07)],8)
    box('Soot',x,y+.24,2.33,1.42,1.08,.45)
    for i in range(10):
        box('Soot' if i in (0,8,9) else 'Stone',x,y+.24,2.69+i*.36,.91,.83,.352)
        box('Ink',x,y+.24,2.49+i*.36,.94,.85,.045)
    for dx,dy,w,d in [(-.53,0,.21,1.18),(.53,0,.21,1.18),(0,-.49,.85,.20),(0,.49,.85,.20)]:
        box('Soot',x+dx,y+.24+dy,6.20,w,d,.21)
    box('COL',x,y+.24,4.11,1.01,.93,4.1)


def anvil(x,y):
    turned('Timber',x,y,.20,[(0,.58),(.12,.63),(.58,.57),(.64,.53)])
    for h in [.31,.70]:
        ring('Ink',x,y,h,.59,.025)
    profile=[(-.49,0),(.5,0),(.49,.09),(.22,.16),(.15,.34),(.36,.46),
             (.59,.46),(.59,.56),(-.43,.56),(-.48,.43),(-.23,.31),(-.25,.15),(-.47,.09)]
    n=len(profile)
    verts=[(x+i,y+dy,.84+h) for dy in [-.19,.19] for i,h in profile]
    add('Ink',verts,[tuple(range(n)),tuple(reversed(range(n,2*n)))]+
        [(i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n)])
    box('Steel',x+.07,y,1.41,1.02,.39,.045)
    rod('Steel',(x-.44,y,1.30),(x-.93,y,1.34),.12,.025,N=16)
    box('COL',x-.13,y,.79,1.47,.96,1.22)


def tub(x,y):
    turned('Oak',x,y,.2,[(0,.52),(.11,.58),(.81,.68),(.85,.68),(.85,.60),(.13,.48)])
    for z,r in [(.35,.58),(.83,.66),(1.04,.68)]:
        ring('Ink',x,y,z,r,.031)
    turned('Water',x,y,.90,[(0,.602),(.012,.607)])
    box('COL',x,y,.64,1.31,1.31,.87)


def deliver(scene,name,objects,exterior,detail):
    lighting(scene)
    cameras=[camera(scene,'Exterior',*exterior),camera(scene,'Counter',*detail)]
    scene.camera=cameras[0]
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,
        object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False)
    for obj in objects:
        if obj.name.startswith('COL_'):
            obj.hide_set(True)
    bpy.data.libraries.write(str(OUT/(name+'.blend')),{scene},fake_user=True,compress=True)
    return cameras


def render_review(scene,name,cameras):
    for label,cam in zip(['Exterior','Counter'],cameras):
        scene.camera=cam
        scene.render.filepath=str(OUT/(name+'_'+label+'.jpg'))
        scene.render.image_settings.file_format='JPEG'
        bpy.ops.render.render(write_still=True,scene=scene.name)


def awning(x,y,w,depth=1):
    for i in range(15):
        left=x+w*(i/15-.5)
        right=left+w/15
        def point(px,t):
            wave=.054*cos((px-x)*2*pi/(w/6))
            return (px,y-depth*t,3.08-.37*t-.14*sin(pi*t)+wave*t)
        material='Linen' if i%5 in [0,1] else 'Cinnabar'
        for k in range(7):
            t,u=k/7,(k+1)/7
            add(material,[point(left,t),point(left,u),point(right,u),point(right,t)],[(0,1,2,3)])
        a,b=point(left,1),point(right,1)
        add(material,[a,b,(b[0],b[1],b[2]-.13),((a[0]+b[0])/2,b[1],(a[2]+b[2])/2-.20),(a[0],a[1],a[2]-.13)],[(4,3,2,1,0)])
    rod('Oak',(x-w/2-.09,y-depth,2.7),(x+w/2+.09,y-depth,2.7),.045)
    for side in [-1,1]:
        a=x+side*(w/2-.06)
        rod('Oak',(a,y,2.03),(a,y-depth,2.70),.045)
        rod('Timber',(a,y,3.15),(a,y-depth,2.70),.022)


def rope_coil(x,y,z):
    for k in range(3):
        ring('Linen',x,y,z+.031+k*.043,.21+.012*(k%2),.028)
    rod('Linen',(x+.20,y,z+.027),(x+.39,y-.15,z+.027),.027)


def parcel(x,y,z,s):
    box('Linen',x,y,z+.14*s,.64*s,.44*s,.28*s)
    for dx in [-.18,.18]:
        box('Timber',x+dx*s,y,z+.14*s,.035*s,.45*s,.289*s)
    box('Cinnabar',x,y,z+.14*s,.646*s,.04*s,.288*s)


def post(x,y,eave):
    turned('Stone',x,y,.18,[(0,.32),(.08,.34),(.24,.28),(.30,.24)],12)
    rod('Timber',(x,y,.46),(x,y,eave-.29),.19,.17,N=16)
    ring('Brass',x,y,.52,.19,.021)
    box('Oak',x,y,eave-.29,.53,.53,.20)
    carved(x,y,eave-.18,.50,0,'Celadon')
    carved(x,y,eave-.18,.55,1,'Cinnabar')
    box('COL',x,y,eave/2,.39,.39,eave)


def shop_floor(x,y):
    global group
    group='Floor'
    box('Stone',0,0,.075,2*x,2*y,.15,True)
    count=math.ceil(2*y/.39)
    for i in range(count):
        fy=-y+(i+.5)*2*y/count
        seams=[-x]+[q for q in [-x+(i%3)*.75+j*2.75 for j in range(8)] if -x+.26<q<x-.26]+[x]
        for a,b in zip(seams,seams[1:]):
            box('Oak',(a+b)/2,fy,.165,b-a-.009,2*y/count-.008,.03)
    box('COL',0,0,.163,2*x,2*y,.035)


def lattice(x,y,w,z,h):
    box('Paper',x,y,z,w,.055,h)
    for dx in [-w/2,w/2]:
        box('Oak',x+dx,y-.047,z,.065,.082,h+.10)
    for dz in [-h/2,h/2]:
        box('Oak',x,y-.047,z+dz,w+.14,.082,.07)
    count=max(2,round(w/.24))
    for i in range(1,count):
        box('Timber',x-w/2+w*i/count,y-.06,z,.031,.044,h)
    for dz in [-.34,.27,.36]:
        box('Timber',x,y-.067,z+dz*h,w,.044,.037)


def shell(kind):
    global group
    smith=kind=='Smithy'
    shop_floor(5.2,4)
    group='Frame'
    for x in [-4.94,4.94]:
        for y in [-3.66,0,3.61]:
            post(x,y,3.68)
        box('Timber',x,0,3.60,.28,7.75,.26)
        if not smith or x>0:
            for y in [-1.8,1.8]:
                box('Plaster',x,y,1.85,.17,3.55,3.32,True)
                for z in [.57,2.80]:
                    box('Oak',x,y,z,.23,3.55,.09)
    for y in [-3.66,3.61]:
        box('Timber',0,y,3.61,10.17,.32,.29)
        box('Celadon',0,y,3.79,10.28,.35,.087)
    for x in [-2.45,0,2.45]:
        post(x,3.61,3.68)
    box('Plaster',0,3.62,1.97,9.81,.18,3.56,True)
    for side in [-1,1]:
        if smith and side<0:
            continue
        x=side*3.90
        post(side*2.82,-3.66,3.68)
        if kind=='WeaponShop':
            if side<0:
                box('Plaster',x,-3.27,1.96,2.06,.15,3.53,True)
            continue
        box('Plaster',x,-3.66,1.93,2.04,.17,3.48,True)
        lattice(x,-3.79,1.65,2.02,1.25)
    for x in [-4.7+i*.39 for i in range(25)]:
        for s in [-1,1]:
            rod('Oak',(x,s*3.33,3.90),(x,s*4.87,3.74),.068,N=10)
    roof('Roof',0,0,6.08,5.02 if not smith else 5.17,3.92,1.73 if not smith else 1.55)
    if kind=='WeaponShop':
        roof('PorchRoof',0,-4.20,2.75,.95,3.59,.75)
        for x in [-2.20,2.20]:
            rod('Oak',(x,-3.68,3.00),(x,-4.83,3.52),.088,N=10)
            carved(x,-4.46,3.45,.46,1,'Cinnabar')
    group='Entry'
    box('Indigo',0,-3.86,3.23,2.50,.18,.58)
    for z in [2.97,3.50]:
        box('Brass',0,-3.97,z,2.40,.035,.029)
    for x in [-1.02,1.02]:
        rod('Brass',(x,-3.85,3.49),(x,-3.85,3.69),.022)
    lantern(2.45,-3.88,2.39,.30)


def general_store():
    global group
    group='Sales'
    counter(0,1.0,3.4)
    parcel(-.85,.95,1.255,.84)
    bottle(1.28,.92,1.25,.13,.35,'Celadon')
    group='Stores'
    shelf(-3.60,3.09,2.12,[.48,1.23,2.01])
    for i in range(5):
        bottle(-4.34+i*.38,3.09,1.28,.12+(i%2)*.035,.37+(i%3)*.08,'Celadon' if i%2 else 'JadeTile')
    for i in range(3):
        parcel(-4.26+i*.67,3.09,.53,.94)
    for i in range(3):
        rope_coil(-4.19+i*.62,3.09,2.06)
    shelf(3.55,3.09,2.00,[.57,1.45])
    for i in range(3):
        sack(2.90+i*.65,3.09,.62,.27)
        lantern(2.92+i*.63,3.09,1.50,.16)
    group='StreetGroceries'
    awning(-3.65,-3.81,2.68,.95)
    box('Oak',-3.63,-4.35,.38,2.43,.72,.42,True)
    for i in range(3):
        a=-4.43+i*.81
        basket(a,-4.32,.59,.33)
        for j in range(6):
            t=j*2*pi/6
            turned('Cinnabar' if i!=1 else 'Celadon',a+.16*cos(t),-4.32+.16*sin(t),.88,
                   [(0,.079),(.08,.102),(.146,.052)],10)
    for i in range(2):
        sack(3.75+i*.72,-4.26,.18,.32)
    box('COL',4.1,-4.25,.52,1.38,.69,.68)


def weapon_shop():
    global group
    group='Sales'
    counter(0,1.65,3.15)
    parcel(-.89,1.63,1.25,.75)
    group='Display'
    for x in [-3.65,2.96]:
        box('Oak',x,3.43,2.02,2.25,.11,2.32)
        box('Indigo',x,3.35,2.02,2.05,.05,2.11)
        for i in range(3):
            dx=x+(i-1)*.54
            display_sword(dx,3.20,1.72,1.04+i*.09)
            box('Brass',dx,3.26,1.52,.21,.17,.046)
    group='HeroWindow'
    x=-3.89
    box('Timber',x,-3.79,.62,2.08,.96,.88,True)
    box('Oak',x,-3.84,1.10,2.21,1.04,.12)
    box('Indigo',x,-3.41,2.08,1.96,.13,1.92)
    for side in [-1,1]:
        a=x+side*.96
        box('Timber',a,-3.78,2.12,.15,.76,2.00)
        box('Oak',a,-4.18,2.12,.20,.09,2.04)
        for z in [1.28,2.85]:
            box('Brass',a,-4.24,z,.23,.045,.11)
    box('Oak',x,-3.82,3.12,2.17,.96,.15)
    for z in [1.42,2.22]:
        box('Timber',x,-3.63,z,.50,.32,.10)
        box('Brass',x,-3.82,z,.20,.09,.075)
    display_sword(x,-3.84,1.66,1.31)
    # 앞으로 내려 열어 놓은 진열창 잠금쇠와 걸쇠 받침.
    for side in [-1,1]:
        a=x+side*.71
        box('Brass',a,-4.37,1.08,.12,.045,.22)
        rod('Ink',(a-.075,-4.405,1.075),(a+.075,-4.405,1.075),.031,N=12)
        box('Brass',a,-4.40,.97,.072,.055,.15)
    group='SideRack'
    shelf(3.62,-.2,1.82,[.6,1.42])
    for i in range(3):
        parcel(3.03+i*.60,-.20,.65,.75)
        box('Leather',3.05+i*.56,-.19,1.55,.32,.54,.13)
        box('Brass',3.05+i*.56,-.49,1.54,.075,.05,.07)


def smithy():
    global group
    group='Hearth'
    forge(-3.50,2.0)
    for i in range(5):
        a=-4.6+i*.49
        turned('Soot',a,2.89,.185,[(0,.30),(.012,.34)],9)
    group='Metalwork'
    anvil(-3.19,-.70)
    tub(-4.0,-2.77)
    group='Repair'
    counter(2.35,1.0,2.79)
    box('Leather',2.31,.99,1.26,.92,.52,.035)
    rod('Oak',(2.16,.90,1.31),(2.77,1.0,1.31),.04)
    box('Steel',2.72,.99,1.36,.17,.34,.18)
    shelf(-.90,3.06,1.70,[.52,1.45])
    for i in range(3):
        box('Steel',-1.46+i*.56,3.06,.63,.49,.29,.13)
        parcel(-1.46+i*.56,3.06,1.50,.68)
    group='Fuel'
    for i in range(3):
        for j in range(3-i):
            x=-4.21+j*.29+i*.14
            z=.34+i*.24
            rod('Timber',(x,-.12,z),(x,.93,z),.145,N=11)


def create(name,kind,mats):
    global group,geo
    geo={}
    previous=bpy.context.window.scene
    scene=bpy.data.scenes.new(name)
    bpy.context.window.scene=scene
    try:
        scene.unit_settings.system='METRIC'
        shell(kind)
        {'GeneralStore':general_store,'WeaponShop':weapon_shop,'Smithy':smithy}[kind]()
        obs=build_meshes(scene,geo,mats)
        for obj in obs:
            for v in obj.data.vertices:
                v.co.z-=.18
        sign=add_sign(scene,mats,{'GeneralStore':'잡화점','WeaponShop':'무기점','Smithy':'대장간'}[kind],-3.981,3.05)
        obs.append(sign)
        view={'GeneralStore':((-4.8,-7.5,2.05),(-3.45,-4.15,1.13),27),
              'WeaponShop':((-4.71,-7.64,1.80),(-3.72,-3.74,1.94),33),
              'Smithy':((.25,-4.83,1.87),(-3.45,1.02,1.32),24)}[kind]
        cams=deliver(scene,name,obs,((-10.7,-17.7,7.0),(0,-.3,2.30),40),view)
        tris=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in obs if o.name.startswith('VIS_'))
        return scene,cams,{'name':name,'tris':tris,'meshes':len(obs),'collision':[o.name for o in obs if o.name.startswith('COL_')]}
    finally:
        bpy.context.window.scene=previous


if __name__ == '__main__':
    materials=load_materials()
    for shop_kind in ['GeneralStore','WeaponShop','Smithy']:
        shop_scene,shop_cameras,metrics=create('Citadel'+shop_kind,shop_kind,materials)
        render_review(shop_scene,'Citadel'+shop_kind,shop_cameras)
        print(metrics)
