"""중앙 성채 생활 시설. 기존 길드의 기와와 ImageGen 재질, 상점의 UV·충돌 저작을 재사용한다."""
from pathlib import Path
import runpy
import json
import math
import bpy
from mathutils.bvhtree import BVHTree

BASE = Path(__file__).resolve().parent
EXPORT = BASE / 'Export'
EXPORT.mkdir(exist_ok=True)
s = runpy.run_path(str(BASE.parent / 'CitadelShops/build_shops.py'))
ctx = s['box'].__globals__
ctx['OUT'] = EXPORT
box, rod, roof, turned = (s[n] for n in ('box','rod','roof','turned'))
mats = s['load_materials']()
roof_checks={}

def group(name):
    ctx['group'] = name

def tiled(name,x,y,w,d,h,color):
    roof(name,x,y,w/2,d/2,h,min(w,d)*.21)
    geo = ctx['geo']
    if color != 'JadeTile':
        for old in ('JadeTile','Celadon','Indigo'):
            verts,faces=geo.pop((name,old),([],[]))
            if verts:
                ctx['add'](color if old!='Indigo' else 'Timber',verts,faces)

def seat_roof(roof_name,frame_group,x,y,w,d,h,roof_x,roof_y,roof_w,roof_d):
    # 실제 기와 안쪽 면을 써야 추녀가 올라가는 모서리에서도 보 위에 빛이 새지 않는다.
    previous=ctx['group']
    vertices,faces=ctx['geo'][(roof_name,'Linen')]
    skin=BVHTree.FromPolygons(vertices,faces)
    def underside(px,py):
        point=skin.ray_cast((px,py,h+16),(0,0,-1))[0]
        if point is None:
            raise ValueError((roof_name,px,py))
        return point.z
    group(frame_group)
    corners=[(-1,-1),(1,-1),(1,1),(-1,1)]
    strips=[]
    for edge,(a,b) in enumerate(zip(corners,corners[1:]+corners[:1])):
        length=w if a[1]==b[1] else d
        count=max(2,math.ceil(length/.28))
        for i in range(count):
            u=i/count
            dx=a[0]+(b[0]-a[0])*u
            dy=a[1]+(b[1]-a[1])*u
            ox,oy=x+dx*w*.5,y+dy*d*.5
            ix,iy=x+dx*(w*.5-.12),y+dy*(d*.5-.12)
            strips.append([(ox,oy,h-.06),(ox,oy,underside(ox,oy)+.012),
                           (ix,iy,underside(ix,iy)+.012),(ix,iy,h-.06)])
        # 바깥쪽 서까래 꼬리를 벽머리 보에서 처마 끝의 밑면까지 내민다.
        count=max(2,math.ceil(length/.70))
        for i in range(count):
            t=(i+.5)/count
            dx=a[0]+(b[0]-a[0])*t
            dy=a[1]+(b[1]-a[1])*t
            ox,oy=x+dx*w*.5,y+dy*d*.5
            nx,ny=((0,a[1]) if edge%2==0 else (a[0],0))
            overhang=(roof_w/2+nx*(roof_x-ox) if nx else roof_d/2+ny*(roof_y-oy))-.11
            ex,ey=ox+nx*overhang,oy+ny*overhang
            tx,ty=-ny*.072,nx*.072
            cross=[]
            for px,py in [(ox-nx*.07,oy-ny*.07),(ex,ey)]:
                z=underside(px,py)
                cross.extend([(px-tx,py-ty,z-.14),(px+tx,py+ty,z-.14),
                              (px+tx,py+ty,z+.008),(px-tx,py-ty,z+.008)])
            ctx['add']('Timber',cross,[(3,2,1,0),(4,5,6,7),(1,5,4,0),(2,6,5,1),(3,7,6,2),(0,4,7,3)])
    pts=[p for section in strips for p in section]
    original=[section[1][2]-.012-(h+.04) for section in strips]
    roof_checks[roof_name]={'samples':len(strips),'old_gap_min':min(original),'old_gap_max':max(original),'seat_skin_overlap':.012}
    polygons=[]
    for i in range(len(strips)):
        a=4*i
        b=4*((i+1)%len(strips))
        polygons.extend([(a,b,b+1,a+1),(a+1,b+1,b+2,a+2),(a+2,b+2,b+3,a+3),(a+3,b+3,b,a)])
    ctx['add']('Timber',pts,polygons)
    group(previous)

def pavilion(name,x,y,w,d,h,color='JadeTile',open_front=False,stone=False):
    group(name+'Shell')
    wall='Stone' if stone else 'Plaster'
    box('Stone',x,y,-.28,w+.28,d+.28,.56,True)
    box('Oak',x,y,.04,w,d,.08,True)
    for side in (-1,1):
        box(wall,x+side*(w/2-.11),y,h/2,.22,d,h,True)
    box(wall,x,y+d/2-.10,h/2,w,.20,h,True)
    if not open_front:
        wing=(w-2.25)/2
        for side in (-1,1):
            box(wall,x+side*(w/2-wing/2),y-d/2+.09,h/2,wing,.18,h,True)
        box(wall,x,y-d/2+.09,(h+2.8)/2,2.25,.18,h-2.8,True)
    for yy in (y-d/2,y+d/2):
        for xx in (x-w/2,x+w/2):
            box('Timber',xx,yy,h/2,.24,.28,h,True)
            box('Stone',xx,yy,.23,.38,.40,.46)
        for z in (.30,h-.23,h-.02):
            if yy>y or z>1:
                box('Timber',x,yy,z,w+.34,.27,.18)
    if not open_front:
        for side in (-1,1):
            xx=x+side*w*.32
            yy=y-d/2-.05
            box('Ink',xx,yy,h*.6,w*.17,.1,1.14)
            for j in range(5):
                box('Ink' if stone else 'Oak',xx+w*.17*(j/4-.5),yy-.10,h*.60,.055,.085,1.2)
            for z in (-.62,.62):
                box('Oak',xx,yy-.10,h*.60+z,w*.17+.17,.17,.11)
    box('Timber',x,y,h-.025,w,d,.13,True)
    tiled(name+'Roof',x,y,w+1.08,d+1.05,h+.38,color)
    seat_roof(name+'Roof',name+'Shell',x,y,w,d,h,x,y,w+1.08,d+1.05)

def bench(x,y,length):
    for xx in (x-length*.36,x+length*.36):
        box('Timber',xx,y,.26,.18,.52,.52)
    box('Oak',x,y,.57,length,.62,.12,True)

def entry_post(x,y):
    box('Stone',x,y,.29,.68,.68,.58,True)
    box('Timber',x,y,1.55,.35,.37,2.6,True)

def wall(x,y,w,d,h):
    box('Stone',x,y,h/2,w,d,h,True)
    box('Stone',x,y,h+.06,w+.12,d+.12,.12)
    span=max(w,d)
    if span>2:
        for row in range(int(h/.43)):
            for i in range(int(span/1.22)):
                step=(i+.5*(row%2)+.5)*1.22-span/2
                if abs(step)>span/2-.50: continue
                box('Stone',x+(step if w>d else 0),y+(step if d>=w else 0),row*.43+.20,
                    1.14 if w>d else w+.07,d+.07 if w>d else 1.14,.37)

def jail():
    pavilion('CellHall',0,2.8,13.8,6.6,3.95,'Ink',stone=True)
    group('Cells')
    for x in (-6.7,-2.2,2.2,6.7):
        box('Stone',x,4.09,1.58,.21,3.6,3.16,True)
    for x in (-4.45,0,4.45):
        for j in range(15):
            xx=x-2+j*.28
            box('Ink',xx,2.26,1.53,.074,.10,3.06)
        for z in (.20,1.02,2.72,3.02):
            box('Ink',x,2.26,z,4.25,.13,.09)
        box('COL',x,2.26,1.53,4.25,.13,3.06)
        for dx in (-.56,.56):
            box('Ink',x+dx,2.15,1.36,.095,.12,2.68)
        box('Brass',x+.44,2.10,1.15,.18,.12,.26)
        bench(x-.65,5.24,2.25)
    group('Courtyard')
    for x in (-6.85,6.85):
        wall(x,-3.37,.38,5.8,2.34)
    for sign in (-1,1):
        wall(sign*4.14,-6.23,5.37,.38,2.35)
        entry_post(sign*1.48,-6.23)
    tiled('GateRoof',0,-6.18,4.4,2.5,3.12,'Ink')
    seat_roof('GateRoof','Courtyard',0,-6.23,3.12,.48,2.83,0,-6.18,4.4,2.5)
    s['lantern'](-1.03,-6.29,2.30,.23)

def barracks():
    pavilion('GuardHall',0,1.45,13.4,5.7,3.48,open_front=True)
    group('Bunks')
    for x in (-5,-2.5,0,2.5,5):
        bench(x,3.23,2.11)
        box('Linen',x,3.23,.69,1.95,.63,.12)
    group('Training')
    for x in (-4.8,-2.6):
        for dx in (-.7,.7):
            box('Timber',x+dx,-3.40,1.0,.12,.16,2.,True)
        box('Oak',x,-3.40,1.85,1.8,.15,.20)
        for dx in (-.45,0,.45):
            rod('Timber',(x+dx,-3.58,.10),(x+dx+.12,-3.36,2.22),.052)
    s['lantern'](4.55,-1.44,2.54,.25)

def bakehouse():
    pavilion('Bakery',-1.63,1.20,8.0,5.9,3.30,'JadeTile',True)
    group('Ovens')
    s['forge'](4.10,1.44)
    for x in (-4.,-1.3):
        s['shelf'](x,3.11,2.1,[.65,1.42])
        for j in range(3):
            turned('Oak',x-.67+.64*j,3.10,1.49,[(0,.24),(.06,.30),(.2,.18),(.21,.02)],12)
    group('DryingRack')
    for x in (-4.8,-1.9):
        entry_post(x,-3.35)
    for z in (.95,1.65,2.27):
        box('Oak',-3.35,-3.35,z,3.25,.12,.12)
    for i in range(4):
        s['sack'](2.7+i*.68,-2.4,.02,.34)

def homes():
    pavilion('TallHome',-3.53,1.1,6.8,6.1,5.05,'Ink')
    group('UpperLattice')
    for dx in (-2.24,0,2.24):
        box('Oak',-3.53+dx,-2.02,4.24,1.44,.13,.86)
        for k in range(5):
            box('Plaster',-3.53+dx+(k-2)*.24,-2.11,4.24,.13,.06,.66)
    pavilion('LowHome',3.75,1.82,5.85,4.72,3.32,'Cinnabar')
    group('Garden')
    for xx in (-5.27,-2.14,1.04):
        box('Stone',xx,-4.13,.21,2.68,1.60,.42,True)
        box('Timber',xx,-4.13,.43,2.40,1.31,.08)
        for j in range(8):
            x=xx-.90+(j%4)*.60
            y=-4.43+j//4*.58
            turned('Celadon',x,y,.47,[(0,.07),(.15,.17),(.25,.055)],7)
    s['tub'](4.68,-3.03)

def stable():
    pavilion('StableRow',-1.52,2.20,11.7,4.38,3.02,'Cinnabar',True)
    # 마구간 바닥에서 물통·매어두는 난간까지 이어지는 판석 앞마당.
    group('StableRowShell')
    box('Stone',-1.50,-1.91,-.275,9.60,3.82,.57)
    box('COL',-1.50,-1.91,-.24,9.60,3.82,.64)
    for row in range(4):
        for col in range(8):
            x=-6.30+(col+.5)*1.2
            y=-3.82+(row+.5)*.955
            box('Stone',x,y,.044,1.19,.945,.072)
    turned('Stone',-5.2,-2.88,.075,[(0,.56),(.125,.56)],24)
    box('COL',-5.2,-2.88,.140,.96,.96,.13)
    group('Stalls')
    for x in (-5.65,-3.06,-.47,2.12):
        box('Oak',x,2.25,.81,.13,3.66,1.62,True)
        box('Oak',x+1.40,.46,.82,.15,.17,1.48,True)
        for z in (.62,1.19):
            box('Oak',x+.72,.46,z,1.46,.16,.17)
    pavilion('Saddlery',5.74,.5,3.7,6.92,3.48,'Ink')
    group('Watering')
    s['tub'](-5.2,-2.88)
    for x in (-2.4,.1,2.6):
        box('Timber',x,-3.2,.78,.16,.18,1.55,True)
    box('Oak',.1,-3.2,1.26,5.25,.15,.16)

def warehouse():
    pavilion('Warehouse',-2.45,1.28,9.6,5.9,3.92,'Ink',True)
    pavilion('Register',5.15,1.37,3.6,4.94,5.13,'JadeTile')
    group('Loading')
    for x,y,z in [(-5,2.6,0),(-3.4,2.6,0),(-5,2.6,1.24),(2.8,-2.55,0),(4.3,-2.55,0)]:
        box('Oak',x,y,z+.62,1.43,1.07,1.24,True)
        for z1 in (.14,1.10):
            box('Timber',x,y,z+z1,1.52,1.15,.11)
    for j in range(6):
        s['sack'](-1.+j%3*.68,2.65+j//3*.70,.09,.33)

def folded_linen(x,y,z,width,front_drop,back_drop,phase):
    # 봉 반지름보다 큰 안쪽 반경으로 감고, 양쪽 자락과 가장자리에 실제 두께를 준다.
    nx=18
    arc=[(.061*math.sin(i*math.pi/8),.061*math.cos(i*math.pi/8)) for i in range(-4,5)]
    front_rows=max(3,math.ceil(front_drop/.10))
    back_rows=max(3,math.ceil(back_drop/.10))
    profile=[(-.061-.049*i/front_rows,-front_drop*i/front_rows) for i in range(front_rows,0,-1)]
    profile+=arc
    profile+=[(.061+.054*i/back_rows,-back_drop*i/back_rows) for i in range(1,back_rows+1)]
    stride=len(profile)
    vertices=[]
    for side in (-1,1):
        for i in range(nx+1):
            u=i/nx
            crease=math.sin((u*3.1+phase)*math.tau)+.32*math.sin((u*5.6+.13)*math.tau)
            for j,(py,pz) in enumerate(profile):
                weight=min(1,max(0,-pz)/max(front_drop,back_drop))
                on_bend=front_rows<=j<front_rows+len(arc)
                nz=max(0,pz)/.061 if on_bend else 0
                ny=py/.061 if on_bend else (-1 if py<0 else 1)
                yy=y+py+crease*.058*weight+side*.006*ny
                zz=z+pz+(.026*math.cos((2.15*u+phase)*math.tau)+.07*(u-.5))*weight+side*.006*nz
                xx=x+(u-.5)*width+weight*.035*math.sin((u+.2)*math.pi)
                vertices.append((xx,yy,zz))
    count=(nx+1)*stride
    faces=[]
    for i in range(nx):
        for j in range(stride-1):
            a=i*stride+j
            # 전·후면에 같은 대각선을 사용해 얇은 비평면 천에서 반대 면이 비치지 않게 한다.
            for triangle in [(a,a+1,a+stride+1),(a,a+stride+1,a+stride)]:
                faces.extend((triangle,tuple(v+count for v in reversed(triangle))))
    rim=[i*stride for i in range(nx+1)]+[nx*stride+j for j in range(1,stride)]+[i*stride+stride-1 for i in range(nx-1,-1,-1)]+list(range(stride-2,0,-1))
    for a,b in zip(rim,rim[1:]+rim[:1]):
        faces.append((a,b,b+count,a+count))
    ctx['add']('Linen',vertices,faces)
    # 봉 양끝에 건 작은 목재 집게가 미끄러짐을 잡는다.
    for dx in (-width*.34,width*.34):
        box('Oak',x+dx,y-.012,z+.081,.032,.12,.054)

def wash():
    pavilion('WashShelter',-2.60,1.55,5.10,4.8,3.03,'Cinnabar',True)
    group('Bath')
    x,y=3.75,-.34
    w,d=3.04,4.26
    box('Stone',x,y,-.22,w,d,.62,True)
    # 바닥부터 쌓은 둘레 벽과 모서리가 겹치지 않는 판석 갓돌.
    for side in (-1,1):
        box('Stone',x+side*(w/2-.13),y,.43,.26,d,.71,True)
        box('Stone',x,y+side*(d/2-.13),.43,w-.52,.26,.71,True)
        box('COL',x+side*(w/2-.13),y,.835,.34,d,.12)
        box('COL',x,y+side*(d/2-.13),.835,w-.60,.34,.12)
        for slab in range(6):
            yy=y-d/2+(slab+.5)*d/6
            box('Stone',x+side*(w/2-.13),yy,.835,.34,d/6-.014,.12)
        for slab in range(4):
            xx=x-(w-.6)/2+(slab+.5)*(w-.6)/4
            box('Stone',xx,y+side*(d/2-.13),.835,(w-.6)/4-.014,.34,.12)
    box('Water',x,y,.673,w-.49,d-.49,.045)
    # 빨래판은 물 위에 떠 있지 않게 갓돌 위로 걸친다.
    for dx in (-.39,.39):
        box('Oak',x+dx,y-d/2+.17,.92,.085,.77,.07)
    for i in range(8):
        box('Timber',x,y-d/2-.13+i*.085,.961,.86,.057,.038)
    for xx in (-4.42,-.60):
        entry_post(xx,-3.58)
    rod('Oak',(-4.42,-3.58,2.51),(-.60,-3.58,2.51),.052)
    for cx,width,front,back,phase in [(-3.80,.79,1.02,.64,.12),(-2.55,1.05,.80,.55,.51),(-1.29,.68,.57,.41,.83)]:
        folded_linen(cx,-3.58,2.51,width,front,back,phase)
    bench(-2.07,2.45,3.1)

def granary():
    pavilion('Granary',-2.81,1.15,7.6,6.0,4.83,'Cinnabar')
    pavilion('LoadBay',3.65,1.10,4.18,5.0,2.85,'Cinnabar',True)
    group('Grain')
    for i in range(9):
        s['sack'](2.42+i%3*.70,1.1+i//3*.7,.09,.34)
    for x in (-4.7,-2.6):
        box('Timber',x,-3.45,.12,1.86,1.27,.24,True)
        box('Linen',x,-3.45,.30,1.70,1.12,.15)
    s['basket'](.41,-2.85,.02,.44)

def guard_post():
    pavilion('WatchHouse',-.72,.2,3.84,3.5,2.92,'Ink',True)
    group('DutyDesk')
    bench(-1.46,1.34,1.57)
    s['counter'](-1.70,-.38,1.27)
    s['lantern'](-2.06,-1.58,2.04,.24)
    group('NoticePorch')
    for y in (-1.32,1.69):
        entry_post(2.73,y)
    tiled('NoticeEaves',2,.18,2.27,3.95,2.87,'Ink')
    seat_roof('NoticeEaves','NoticePorch',1.98,.18,1.48,2.98,2.79,2,.18,2.27,3.95)
    box('Timber',2.02,1.47,1.43,1.50,.20,1.29,True)
    for x,z in [(1.66,1.52),(2.23,1.45)]:
        box('Paper',x,1.35,z,.40,.025,.70)
        for i in range(4):
            box('Ink',x-.035,1.33,z+.18-i*.10,.23-.028*i,.018,.022)

def market_arcade():
    pavilion('MarketStalls',0,.48,6.72,3.30,2.73,'JadeTile',True)
    group('Merchants')
    for x in (-2.08,1.86):
        s['counter'](x,.15,2.05)
        s['shelf'](x,1.56,2.26,[.57,1.31])
    for i in range(4):
        s['bottle'](-2.83+i*.50,.16,1.25,.14,.36+i%2*.14,'Celadon')
        s['sack'](1.28+i*.39,1.55,1.37,.19)
    s['basket'](2.08,.18,1.25,.26)
    group('MarketAwning')
    s['awning'](-1.81,-1.30,2.98,.78)
    s['awning'](1.74,-1.30,2.94,.78)
    for x in (-3.20,3.15):
        box('Timber',x,-1.80,1.32,.15,.15,2.64,True)

def work_shed():
    pavilion('ServiceShed',0,.64,5.96,3.51,2.78,'Ink',True)
    group('RepairBench')
    bench(-1.63,1.24,2.11)
    box('Timber',-1.70,1.24,.88,2.02,.60,.45,True)
    for i in range(4):
        x=-2.52+i*.42
        box('Oak',x,2.20,1.52,.08,.13,.81)
        box('Ink',x+.055,2.16,1.94,.22,.14,.16)
    s['tub'](2.29,-1.55)
    group('Lumber')
    for j in range(3):
        for i in range(3-j):
            y=-1.53+i*.33+j*.16
            rod('Timber',(-2.94,y,.18+j*.28),(-.85,y,.18+j*.28),.16,N=10)
    for x in (1.08,2.37):
        box('Oak',x,1.67,.65,.15,.79,1.30,True)
    for i in range(3):
        box('Oak',1.72,1.67,.32+i*.35,1.65,.64,.11)

def build(name,fn):
    scene=bpy.data.scenes.new('RB_'+name)
    previous=bpy.context.window.scene
    bpy.context.window.scene=scene
    try:
        ctx['geo']={}
        roof_checks.clear()
        fn()
        objs=s['build_meshes'](scene,ctx['geo'],mats)
        entry={'Jail':(0,-6.48),'Barracks':(0,-1.58),'Bakehouse':(-1.63,-1.94),'CourtHomes':(-3.53,-2.20),'Stable':(-.95,-.16),'Warehouse':(-2.45,-1.90),'WashCourt':(-2.15,-1.02),'Granary':(-2.81,-2.10)}
        entry.update(GuardPost=(-.50,-1.82),MarketArcade=(0,-1.63),WorkShed=(.26,-1.45))
        points={'Entry':(*entry[name],.02)}
        if name=='Jail':
            points.update({f'Prisoner_{i:02}':(x,3.95,.08) for i,x in enumerate((-4.45,0,4.45),1)})
            points.update(GuardPoint=(2.26,-3.6,.0),YardPoint=(-2.1,-3.3,.0))
        markers=[]
        for label,position in points.items():
            marker=bpy.data.objects.new(label,None)
            scene.collection.objects.link(marker)
            marker.location=position
            markers.append(marker)
        s['lighting'](scene)
        close=name in ('GuardPost','MarketArcade','WorkShed')
        scene.camera=s['camera'](scene,'Review',(-7,-12,6.5) if close else (-13,-22,13),(0,0,1.6),36)
        bpy.ops.object.select_all(action='DESELECT')
        for obj in objs+markers:
            obj.select_set(True)
        bpy.context.view_layer.objects.active=objs[0]
        bpy.ops.export_scene.fbx(filepath=str(EXPORT/('RB_'+name+'.fbx')),use_selection=True,object_types={'MESH','EMPTY'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False)
        for obj in objs:
            if obj.name.startswith('COL_'):
                obj.hide_set(True)
        bpy.data.libraries.write(str(EXPORT/('RB_'+name+'.blend')),{scene},fake_user=True,compress=True)
        for marker in markers:
            bpy.data.objects.remove(marker,do_unlink=True)
        scene.render.resolution_percentage=60
        scene.cycles.samples=2
        scene.render.filepath=str(EXPORT/('RB_'+name+'.jpg'))
        scene.render.image_settings.file_format='JPEG'
        bpy.ops.render.render(write_still=True,scene=scene.name)
        vertices=[v.co for o in objs for v in o.data.vertices]
        return {'name':name,'min':[min(v[i] for v in vertices) for i in range(3)],'max':[max(v[i] for v in vertices) for i in range(3)],'meshes':len(objs),'colliders':sum(o.name.startswith('COL_') for o in objs),'roof_checks':dict(roof_checks)}
    finally:
        bpy.context.window.scene=previous

BUILDERS={'Jail':jail,'Barracks':barracks,'Bakehouse':bakehouse,'CourtHomes':homes,'Stable':stable,'Warehouse':warehouse,'WashCourt':wash,'Granary':granary}
BUILDERS.update(GuardPost=guard_post,MarketArcade=market_arcade,WorkShed=work_shed)
if __name__=='__main__':
    metrics=[build(name,fn) for name,fn in BUILDERS.items()]
    (EXPORT/'metrics.json').write_text(json.dumps(metrics,indent=2),encoding='utf-8')

