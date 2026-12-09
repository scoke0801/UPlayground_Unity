"""엘프 마을 건물 다섯 채. 독립 Blender 배경 프로세스에서 실행한다."""
import math
from pathlib import Path
import bpy
import bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
palette = {
    'Timber': (.33,.16,.064), 'Honeywood': (.56,.32,.14), 'Bark': (.27,.16,.09),
    'Plaster': (.67,.56,.34), 'Slate': (.12,.16,.17), 'Verdigris': (.09,.31,.28),
    'Jade': (.16,.40,.32), 'Patina': (.13,.34,.33), 'Brass': (.64,.39,.11),
    'Parchment': (.84,.69,.40), 'Berry': (.40,.10,.13), 'Iron': (.084,.095,.11),
    'Ember': (1,.29,.035), 'Linen': (.55,.60,.38)}
materials = {}
for name, color in palette.items():
    mat = bpy.data.materials.new('MAT_Elf'+name)
    materials[name] = mat
    mat.diffuse_color = (*color,1)
    mat.use_nodes=True
    shader=mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=(*color,1)
    if name in ('Iron','Brass'):
        shader.inputs['Metallic'].default_value=.55
    if name=='Bark':
        image=bpy.data.images.load(str(ROOT.parent/'WorldTreeCrossing'/'WorldTreeBark.png'))
        image.pack()
        tex=mat.node_tree.nodes.new('ShaderNodeTexImage')
        tex.image=image
        mat.node_tree.links.new(tex.outputs['Color'],shader.inputs['Base Color'])

def solid(rings,mat):
    verts,faces,mats=groups.setdefault(group,([],[],[]))
    offset=len(verts)
    n=len(rings[0])
    verts.extend(tuple(v) for ring in rings for v in ring)
    sides=[tuple(reversed(range(n)))]
    for j in range(len(rings)-1):
        sides.extend((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for i in range(n))
    sides.append(tuple((len(rings)-1)*n+i for i in range(n)))
    faces.extend(tuple(offset+i for i in face) for face in sides)
    mats.extend([mat]*len(sides))

def box(x,y,z,w,d,h,mat):
    solid([[(x+a*w/2,y+b*d/2,zz) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]] for zz in (z,z+h)],mat)

def tube(points,radii,mat,n=8):
    pts=list(map(Vector,points))
    rings=[]
    for i,(p,r) in enumerate(zip(pts,radii)):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        ref=Vector((0,1,0)) if abs(t.y)<.9 else Vector((1,0,0))
        u=t.cross(ref).normalized()
        v=t.cross(u)
        rings.append([p+r*(u*math.cos(2*math.pi*j/n)+v*math.sin(2*math.pi*j/n)) for j in range(n)])
    solid(rings,mat)

def post(x,y,z,levels,mat,n=12):
    solid([[(x+r*math.cos(i*math.tau/n),y+r*math.sin(i*math.tau/n),z+dz) for i in range(n)] for dz,r in levels],mat)

def table(x,y,w,d,h):
    for a in [-1,1]:
        for b in [-1,1]:
            box(x+a*(w/2-.12),y+b*(d/2-.09),0,.13,.13,h-.065,'Timber')
    box(x,y,h-.10,w,d,.1,'Honeywood')

def bottle(x,y,z,mat):
    post(x,y,z,[(0,.10),(.05,.14),(.19,.13),(.26,.06),(.32,.05)],mat)
    post(x,y,z+.32,[(0,.052),(.047,.05)],'Timber')

def chest(x,y,z,w=.82,d=.58,h=.64):
    box(x,y,z,w,d,h,'Timber')
    box(x,y,z+h,w+.04,d+.04,.07,'Honeywood')
    for s in [-1,1]:
        box(x+s*w*.30,y,z+.025,.06,d+.012,h+.055,'Brass')

def props(kind,a,b):
    if kind=='ChiefHall':
        table(0,b*.54,3.25,1.02,.89)
        for side in [-1,1]:
            table(side*2.17,-.18,.62,2.56,.48)
        table(0,b*.85,.94,.58,.51)
        box(0,b*.85+.24,.47,.93,.12,1.01,'Timber')
        for s in [-1,1]:
            tube([(s*.41,b*.85+.23,1.18),(s*.43,b*.85+.23,1.56),(s*.28,b*.85+.23,1.89),(0,b*.85+.23,2.06)],[.065,.06,.055,.03],'Brass')
        box(-.7,b*.54,.89,.66,.42,.035,'Parchment')
    if kind=='CommissionHall':
        table(-.55,b*.34,2.55,.8,.98)
        box(-.55,b*.34-.31,.12,2.25,.09,.72,'Verdigris')
        for x in [1.56,3.16]:
            box(x,-b+.04,0,.13,.14,2.40,'Timber')
        box(2.36,-b,1.03,1.8,.16,1.17,'Timber')
        for j in range(6):
            box(1.85+(j%3)*.46,-b-.10,1.16+(j//3)*.44,.28+.035*(j%2),.024,.34,'Parchment')
        for i in range(3):
            box(-1.33+i*.39,b*.34,.98,.30,.38,.06,'Parchment')
    if kind=='ItemShop':
        table(-.45,.38,2.36,.75,.92)
        box(-.45,.05,.11,2.04,.10,.67,'Verdigris')
        for x in [-1.95,1.95]:
            box(x,b-.43,0,.13,.45,2.2,'Timber')
        for row in range(3):
            z=.45+row*.69
            box(0,b-.43,z,4.04,.52,.10,'Honeywood')
            for i in range(8):
                bottle(-1.6+i*.43,b-.44,z+.10,('Berry','Verdigris','Brass')[i%3])
        chest(-a+.63,-.84,0)
        chest(-a+.66,-.83,.71,.58,.48,.43)
        for i in range(3):
            bottle(-1.22+i*.32,.38,.92,['Jade','Berry','Brass'][i])
    if kind=='Smithy':
        x,y=-a+.97,b-.96
        box(x,y,0,1.72,1.54,.71,'Slate')
        for s in [-1,1]:
            box(x+s*.70,y,.68,.27,1.52,.62,'Slate')
        box(x,y+.63,.7,1.65,.24,.68,'Slate')
        box(x,y,1.34,1.81,1.61,.27,'Iron')
        post(x,y,1.61,[(0,.9),(.74,.45),(4.07,.37),(4.12,.49),(4.32,.48)],'Slate',8)
        for i in range(8):
            post(x-.48+(i%4)*.29,y-.31+(i//4)*.28,.71,[(0,.17),(.12,.13),(.18,.06)],'Ember',6)
        x,y=1.44,-.34
        post(x,y,0,[(0,.53),(.58,.46)],'Bark')
        box(x,y,.58,.76,.47,.13,'Iron')
        box(x,y,.71,.44,.33,.27,'Iron')
        box(x,y,.98,.91,.45,.18,'Iron')
        tube([(x+.36,y,1.07),(x+.63,y,1.08),(x+.92,y,1.11)],[.17,.13,.017],'Iron')
        table(1.5,b-.6,2.14,.7,.86)
    if kind=='Residence':
        x,y=-a+.98,b-1.35
        table(x,y,1.40,2.2,.37)
        box(x,y,.37,1.34,2.07,.16,'Linen')
        box(x,y-.37,.53,1.37,1.23,.08,'Verdigris')
        box(x,y+.66,.53,.86,.42,.15,'Parchment')
        box(x,y+1.06,.30,1.43,.10,.55,'Timber')
        table(a-1.02,.0,1.24,.84,.79)
        table(a-1.02,-.82,.52,.48,.43)
        chest(a-.85,b-.60,0,1.26,.67,.70)

def make(kind,w,d,rise):
    global groups,group
    groups={}
    a,b=w/2-.62,d/2-.64
    group='Floor'
    n=round(2*a/.26)
    for j in range(n):
        box(-a+(j+.5)*2*a/n,0,-.16,2*a/n-.006,b*2+.17,.16,'Honeywood' if j%5 else 'Timber')
    group='Shell'
    h=2.90
    box(0,b,0,2*a,.15,h,'Plaster')
    for s in [-1,1]:
        if kind!='Smithy' or s==-1:
            box(s*a,0,0,.15,b*2,.91,'Plaster')
            for j in [-1,1]:
                box(s*a,j*b*.76,.91,.15,b*.48,h-.91,'Plaster')
            box(s*a,0,2.40,.15,b*2,.50,'Plaster')
            for j in [-1,0,1]:
                box(s*a,j*b*.36,.91,.13,.085,1.49,'Honeywood')
        if kind!='Smithy':
            width=a-1.42
            box(s*(1.42+width/2),-b,0,width,.16,1.0,'Plaster')
            box(s*(a-.23),-b,1.0,.46,.16,1.90,'Plaster')
        for y in [-b,b]:
            for t in [0,.22,2.56]:
                post(s*a,y,t,[(0,.24 if t==0 else .18),(.17,.18)],'Slate' if not t else 'Brass')
            tube([(s*a,y,.13),(s*(a-.08),y,1.23),(s*a,y,2.45),(s*(a+.26),y,3.02)],[.20,.145,.16,.105],'Bark')
            tube([(s*a,y,1.76),(s*(a-.28),y,2.30),(s*(a-.69),y,2.67),(s*(a-1.22),y,2.89)],[.125,.105,.083,.045],'Honeywood')
        tube([(s*1.45,-b,0),(s*1.41,-b,1.83),(s*1.32,-b,2.37),(s*.97,-b,2.85),(s*.50,-b,3.13),(0,-b,3.37)],[.13,.11,.10,.093,.08,.055],'Honeywood')
        box(s*a,0,2.75,.21,2*b,.20,'Timber')
    # 뒤 박공은 각 판 윗면을 지붕 곡선에 맞추고 앞 박공은 개방형 목골로 잇는다.
    shift={'Smithy':-.22,'Residence':.18,'ItemShop':-.09}.get(kind,0)
    def under_roof(x):
        ridge=shift*w/2
        u=max(0,1-abs(x-ridge)/(w/2-(ridge if x>ridge else -ridge)))
        return 2.91+rise*u**1.67+(.21+.32*u)*(b/(d/2))**3-.09
    for j in range(25):
        l,r=-a+2*a*j/25,-a+2*a*(j+1)/25
        x=(l+r)/2
        z=min(under_roof(l),under_roof(r))
        if z>2.90:
            solid([[(l,y,2.895),(r,y,2.895),(r,y,under_roof(r)),(l,y,under_roof(l))] for y in (b-.07,b+.07)],'Timber' if j%5==0 else 'Honeywood')
    for s in [-1,1]:
        tube([(0,-b,3.32),(s*.50,-b,3.49),(s*1.08,-b,3.37),(s*1.62,-b,3.10),(s*2.12,-b,2.91),(s*a,-b,2.86)],[.082,.080,.075,.066,.078,.11],'Honeywood')
        tube([(s*a,-b,2.84),(s*(a-.56),-b,2.99),(s*(a-1.03),-b,3.15)],[.12,.091,.06],'Timber')
    cap=under_roof(0)
    tube([(0,-b,3.33),(0,-b,cap+.02)],[.075,.092],'Timber')
    if kind in ('ChiefHall','CommissionHall'):
        z=3.60 if kind=='ChiefHall' else 3.54
        for sign in [-1,1]:
            tube([(0,-b-.13,z),(sign*.22,-b-.13,z+.20),(sign*.20,-b-.13,z+.40),(0,-b-.13,z+.65)],[.045,.042,.037,.018],'Brass')
    if kind=='ItemShop':
        for j in range(7):
            l=-a+.20+j*.24
            r=l+.24
            front=-b-.53
            outline=[(l,-b,2.63),(r,-b,2.63),(r,front,2.37),(l,front,2.37)]
            solid([[(x,y,z-.035) for x,y,z in outline],outline],'Parchment' if j%2 else 'Verdigris')
            box((l+r)/2,front,2.23,r-l,.04,.14,'Parchment' if j%2 else 'Verdigris')
        for x in [-a+.21,-a+1.86]:
            tube([(x,-b,1.99),(x,-b-.50,2.34)],[.045,.04],'Timber')
    if kind=='Residence':
        for s in [-1,1]:
            for j in range(4):
                box(s*(a-.65),-b-.10,1.15+j*.21,.61,.1,.14,'Jade')
            box(s*(a-.65),-b-.23,.96,.82,.32,.16,'Timber')
    group='Roof'
    # 처마에서 용마루까지 오목하게 솟는 지붕. 널마다 아랫단을 겹쳐 처마 단면을 드러낸다.
    def roofpoint(s,u,v,offset=0):
        ridge_shift={'Smithy':-.22,'Residence':.18,'ItemShop':-.09}.get(kind,0)
        return (w*.5*(s*(1-u)+ridge_shift*u),v*d*.5,2.91+rise*(u**1.67)+(.21+.32*u)*abs(v)**3+offset)
    for s in [-1,1]:
        rows,cols=8,12
        for j in range(rows):
            u0,u1=j/rows,(j+1)/rows
            split=[0]+[(k+(j%2)*.5)/cols for k in range(1 if j%2==0 else 0,cols) if 0<(k+(j%2)*.5)/cols<1]+[1]
            for k,(l,r) in enumerate(zip(split,split[1:])):
                vv=[2*l-1,(l+r)-1,2*r-1]
                low=max(0,u0-.018)
                ring=[roofpoint(s,low,v,.038+(.012 if i==1 else 0)) for i,v in enumerate(vv)]
                ring+= [roofpoint(s,u1,v,0) for v in reversed(vv)]
                solid([[(x,y,z-.085) for x,y,z in ring],ring],['Verdigris','Jade','Patina'][(j*19+k*7+j*k)%3])
        for ysign in [-1,1]:
            pp=[roofpoint(s,i/12,ysign,.05) for i in range(13)]
            tube(pp,[.095]*13,'Honeywood')
        pp=[roofpoint(s,0,t/8,.032) for t in range(-8,9)]
        tube(pp,[.10]*17,'Honeywood')
    pp=[roofpoint(1,1,t/10,.09) for t in range(-10,11)]
    tube(pp,[.13]*len(pp),'Brass')
    if kind=='ChiefHall':
        for v in [-1,1]:
            x,y,z=roofpoint(1,1,v)
            post(x,y,z,[(0,.18),(.32,.10),(.53,.16),(.96,.015)],'Brass',8)
    group='Furnishings'
    props(kind,a,b)
    collection=bpy.data.collections.new('SM_Elf'+kind)
    scene.collection.children.link(collection)
    for label,(verts,faces,mats) in groups.items():
        name=kind+'_'+label
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces)
        slots=list(dict.fromkeys(mats))
        for m in slots: mesh.materials.append(materials[m])
        for p,m in zip(mesh.polygons,mats): p.material_index=slots.index(m)
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        uv=mesh.uv_layers.new(name='UVMap')
        for p in mesh.polygons:
            axis=max(range(3),key=lambda i:abs(p.normal[i]))
            i,j=((1,2),(0,2),(0,1))[axis]
            for li in p.loop_indices:
                co=mesh.vertices[mesh.loops[li].vertex_index].co
                uv.data[li].uv=(co[i]*.55,co[j]*.55)
        obj=bpy.data.objects.new(name,mesh)
        collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    for o in collection.objects:o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ROOT/(collection.name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,path_mode='STRIP',add_leaf_bones=False,bake_anim=False)
    return collection

specs=[('ChiefHall',9.6,8.5,2.55),('CommissionHall',8.5,7.,1.86),('ItemShop',7.5,6.7,1.62),('Smithy',8.2,7.,1.36),('Residence',7.4,6.4,2.07)]
collections=[make(*spec) for spec in specs]
for i,c in enumerate(collections):
    for o in c.objects:o.location.x=(i-2)*11
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'ElfCivicBuildings.blend'))
