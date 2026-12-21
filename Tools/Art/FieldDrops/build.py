"""Blender 5용 필드 드롭 제작. 4×4 공용 표면, 단일 메시, 최대 지름 30cm."""
import bpy, random
from pathlib import Path
from math import sin,cos,pi,tau
from mathutils import Vector, Euler
root=Path(__file__).resolve().parents[3]
dest=root/'Assets/05.Models/FieldDrops'
dest.mkdir(parents=True,exist_ok=True)
V,F,U,S=[],[],[],[]
stats={}
O=(0,0,0)
def face(ids,uv,k,s=False):
    F.append(ids)
    S.append(s)
    U.extend([((k%4+.10+.80*u)/4,(3-k//4+.10+.80*v)/4) for u,v in uv])

# 단면의 길이와 둘레를 기준으로 UV를 나눠 표면 결을 연속 배치한다.
def loft(k,rows,n=12,p=O,r=O,scale=(1,1,1),noise=0,wave=0,smooth=True,phase=0):
    start=len(V)
    rot=Euler(r).to_matrix()
    for i,row in enumerate(rows):
        z,a,*off=row
        dx,dy=(off+[0,0])[:2]
        for j in range(n):
            t=tau*j/n+phase
            w=a*(1+wave*cos(7*t)+random.uniform(-noise,noise))
            co=Vector((dx+w*cos(t),dy+w*sin(t),z+random.uniform(-noise,noise)*a*.35))
            V.append(rot@(co*Vector(scale))+Vector(p))
    for i in range(len(rows)-1):
        for j in range(n):
            x,y=start+i*n+j,start+i*n+(j+1)%n
            u,v=j/n,i/(len(rows)-1)
            b,d=(j+1)/n,(i+1)/(len(rows)-1)
            face([x,y,y+n,x+n],[(u,v),(b,v),(b,d),(u,d)],k,smooth)
    for i in [0,len(rows)-1]:
        seq=list(range(n)) if i else list(reversed(range(n)))
        face([start+i*n+j for j in seq],[(.5+.49*cos(tau*j/n),.5+.49*sin(tau*j/n)) for j in seq],k)
def orb(k,p,d,r=O,n=12,l=7,**kw):
    loft(k,[(sin(t),cos(t)) for t in [-1.44+2.88*j/l for j in range(l+1)]],n,p,r,d,**kw)
def line(k,a,b,w,end=None,n=7):
    A=Vector(a)
    D=Vector(b)-A
    loft(k,[(0,w),(D.length,w if end is None else end)],n,A,D.to_track_quat('Z','Y').to_euler())
def cord(k,pts,w,n=6):
    for a,b in zip(pts,pts[1:]):
        line(k,a,b,w,n=n)
    for p in pts[1:-1]:orb(k,p,(w,w,w),n=6,l=3)
def loop(k,p,radius,w,rot=O,aspect=1,n=20):
    start=len(V)
    R=Euler(rot).to_matrix()
    for j in range(n):
        t=tau*j/n
        for i in range(7):
            a=tau*i/7
            D=radius+w*cos(a)
            V.append(R@Vector((D*cos(t),aspect*D*sin(t),w*sin(a)))+Vector(p))
    for j in range(n):
        for i in range(7):
            idx=[(j,i),(j+1,i),(j+1,i+1),(j,i+1)]
            face([start+(x%n)*7+y%7 for x,y in idx],[(x/n,y/7) for x,y in idx],k,True)
def save(name,rot=O):
    if (targets is None and (name in detailed or name in crafted)) or (targets is not None and name not in targets):
        V.clear();F.clear();U.clear();S.clear()
        return
    me=bpy.data.meshes.new(name)
    vs=[Euler(rot).to_matrix()@v for v in V]
    lo,hi=[Vector([fn(a) for a in zip(*vs)]) for fn in (min,max)]
    me.from_pydata([(v-(hi+lo)/2)*(.30/max(hi-lo)) for v in vs],[],F)
    me.materials.append(mat)
    uv=me.uv_layers.new(name='UVMap')
    assert len(U)==len(me.loops)
    for a,b in zip(uv.data,U):a.uv=b
    for f,s in zip(me.polygons,S):f.use_smooth=s
    me.update()
    assert not me.validate(),name
    obj=bpy.data.objects.new(name,me)
    bpy.context.scene.collection.objects.link(obj)
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.context.view_layer.update()
    try:
        assert abs(max(obj.dimensions)-.30)<.0001
        stat=bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,add_leaf_bones=False,path_mode='STRIP',use_triangles=True)
        assert 'FINISHED' in stat
        stats[name]=len(me.loop_triangles)
    finally:
        bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.meshes.remove(me)
        V.clear();F.clear();U.clear();S.clear()

def make():
    random.seed(147)
    # 병 몸통, 목테, 마개 및 등급별 장식
    for i,name in enumerate(['common_hp_potion','uncommon_hp_potion','rare_hp_potion','unique_hp_potion','legendary_hp_potion','companion_exp_potion']):
        n=[16,18,4,8,16,18][i]
        w=[.36,.73,.8,.70,.72,.57][i]
        metal=1 if i==5 else 0
        shape=[(-.95,w*.78),(-.89,w),(.3,w),(.44,.285)] if i in (0,2) else [(-.95,w*.53),(-.84,w*.79),(-.58,w*.97),(-.3,w),(-.04,w*.95),(.18,w*.73),(.39,.24)]
        loft(5 if i==5 else 4,shape+[(.55,.22),(.69,.22),(.71,.31),(.83,.31),(.86,.24)],n,phase=pi/n,smooth=n>8)
        loft(3 if i<3 else metal,[(.81,.18),(.95,.23),(.98,.19)])
        loop(2 if i==1 else metal,(0,0,.58),.24,.053)
        if i>=2:
            loop(metal,(0,0,.73),.31,.038)
            loft(metal,[(-1,w*.53),(-.95,w*.81),(-.86,w*.9)],n,phase=pi/n)
        if i==1:
            cord(2,[(0,-.26,.57),(.28,-.42,.3),(.37,-.61,-.22)],.035)
        if i in (3,4):
            for j in range(8):
                t=tau*(j+.5)/8
                pts=[(cos(t)*a,sin(t)*a,z) for z,a in shape]
                for a,b in zip(pts,pts[1:]):line(0,a,b,.036)
            loop(0,(0,0,.99),.10,.044,(pi/2,0,0))
        if i==4:
            for s in (-1,1):
                for j in range(4):
                    loft(0,[(-.32,.035),(-.14,.122),(.15,.085),(.4,.008)],7,(s*(.72+j*.071),-.04,.18-j*.15),(0,s*(.45+j*.13),0),(.85,.62,1))
                orb(8,(0,s*.74,-.26),(.16,.085,.22))
        if i==5:
            cord(1,[(-.23,0,.58),(0,-.54,-.14),(.23,0,.58)],.024)
            for j in range(8):
                a=j*pi/4
                line(1,(0,-.61,-.23),(.25*cos(a),-.6,-.23+.25*sin(a)),.076,.006)
        save(name)
    # 수정을 각각 다른 축과 높이로 성장시킨다.
    for name,k in [('Crystal',7),('Item_Gem',4),('MonsterEnergy',6),('Item_Stone',10)]:
        if k!=6:
            for j in range(4):
                t=j*2.4
                orb(10,(.38*cos(t),.39*sin(t),-.26),(.61,.50,.43),(0,t,.25*j),7,4,noise=.23,smooth=False)
        if k==6:
            loft(6,[(-1,.02),(-.45,.42),(.4,.48),(.99,.012)],6,smooth=False)
            for j in range(3):
                pts=[]
                for m in range(15):
                    a=j*tau/3+m*.21
                    rr=.26+.46*sin(pi*m/14)
                    pts.append((rr*cos(a),rr*sin(a),-.76+1.55*m/14))
                for m,(a,b) in enumerate(zip(pts,pts[1:])):
                    line(6,a,b,.016+.062*sin(pi*m/14),.016+.062*sin(pi*(m+1)/14))
                orb(6,pts[-1],(.085,)*3,n=6,l=4)
        if k in (4,7):
            for j in range(6):
                a=j*2.4
                d=0 if not j else .37
                h=(1.49 if not j else random.uniform(.65,1.12))*(1 if k==7 else .68)
                loft(k,[(-.3,.27),(.59,.26),(.93,.022,.04)],6,(d*cos(a),d*sin(a),0),(0,d*1.5,a),(.96,1,h),smooth=False,noise=.1)
        save(name)

    for parcel in [False,True]:
        k=15 if parcel else 11
        loft(k,[(-.7,.52),(-.61,.74),(-.37,.82),(-.03,.76),(.32,.52),(.55,.22),(.64,.18),(.83,.39),(.9,.37)],32,scale=(1.23 if parcel else 1,.93,.84 if parcel else 1),wave=.068,noise=.033)
        z=.51 if parcel else .61
        loop(2,(0,0,z),.237,.052)
        for s in [-1,1]:
            if parcel:
                orb(15,(s*.32,-.06,.76),(.43,.20,.17),(0,-s*.54,0))
            else:
                loop(2,(s*.19,-.26,z),.175,.03,(pi/2,s*.44,0),.6)
            line(2,(0,-.24,z),(s*.35,-.67,-.03),.03)
        if parcel:orb(8,(.34,-.69,-.03),(.1,.08,.17))
        else:
            for i in range(17):
                orb(9,(random.uniform(-.35,.35),random.uniform(-1,-.69),-.61),(.094,.084,.079),n=5,l=3)
        save('VillageParcel' if parcel else 'SaltSack')
    # 그물추를 감싼 대각 끈과 윗고리
    orb(10,O,(.79,.55,.83),noise=.075)
    for a in [-.57,.57]:
        loop(11,O,.58,.054,(0,a,pi/2),1.43)
    loop(11,(0,0,1.07),.25,.074,(pi/2,0,0))
    for z in [.74,.84]:loop(2,(0,0,z),.18,.06)
    save('FisherWaterStone')
    loft(10,[(-1,.13),(-.39,.69),(.24,.77),(.88,.48,.13),(.93,.33,.16)],7,scale=(1,.36,1),noise=.14,smooth=False)
    for s in [-1,1]:
        pts=[((.05+.017*j)*cos(.45*j),s*.26,(.05+.017*j)*sin(.45*j)) for j in range(22)]
        for a,b in zip(pts,pts[1:]):line(1,a,b,.044)
    save('TrialFragment')
    # 물고기는 앞뒤에 눈, 아가미와 지느러미를 붙인다.
    for cooked in [0,1]:
        k=13 if cooked else 14
        loft(k,[(-1.17,.06),(-.96,.25),(-.64,.34),(-.29,.39),(.11,.35),(.58,.2),(.83,.095),(1.23,.37)],14,scale=(1,.53,1))
        for s in [-1,1]:
            orb(10,(.108,.137*s,-.91),(.066,.038,.067))
            orb(1,(.13,.17*s,-.92),(.018,)*3,n=6,l=4)
            orb(k,(-.13,s*.21,-.34),(.074,.036,.25),(0,-.48,0),n=7,l=4)
            if cooked:
                for z in [-.43,-.17,.08]:
                    line(3,(-.21,s*.135,z-.15),(.21,s*.17,z+.11),.034)
                    orb(8,(0,s*.19,z),(.082,.035,.21),(0,-.72,0),n=7,l=4)
        orb(k,(.35,0,-.03),(.14,.035,.31),(0,-.14,0),n=9,l=4)
        save('HerbGrilledFish' if cooked else 'Item_Monster_Common_Fish',(0,.94,0))
    orb(12,O,(1,.69,.32),noise=.124)
    loop(11,O,.96,.047,aspect=.71)
    for a in [-.37,.27]:
        cord(11,[(a-.15,-.44,.205),(a,-.14,.307),(a+.05,.24,.288),(a+.28,.47,.176)],.025)
    save('AnimalMeat',(.78,0,.24))
    line(3,(0,0,-1.3),(0,0,1.21),.052,.032)
    for j in range(5):
        loft(13,[(-.21,.22),(-.155,.30),(.097,.32),(.21,.225)],7,(0,0,-.76+.40*j),(.14,.15,j*.63),noise=.17,smooth=False)
    save('GrilledMeat',(0,.68,0))
    for leather in [True,False]:
        if leather:
            for a in [0,.24,.48]:
                loft(2,[(-.96+a*.27,.37-a*.53),(.97+a*.3,.37-a*.53)],16,noise=.044)
            for s in [-1,1]:
                for j in range(3):loop(3,(0,0,s*(.29+.077*j)),.385,.041)
        else:
            for i in range(3):
                x,y=.26*cos(tau*i/3),.26*sin(tau*i/3)
                loft(3,[(-.94-.04*i,.24),(.87+.065*i,.232)],8,(x,y,0),noise=.103,smooth=False)
                for z in [-.94-.04*i,.87+.065*i]:
                    loop(2,(x,y,z),.15,.012,n=10)
            for z in [-.39,-.31,.31,.39]:loop(11,O if not z else (0,0,z),.474,.044)
        save('Leather' if leather else 'Firewood',(0,1.03,.4))
    for name in ['LakeHerb','Item_Monster_Leaft','Feather']:
        herb=name=='LakeHerb'
        feather=name=='Feather'
        for j in range(9 if herb else 1):
            angle=j*2.4
            R=Euler((0,(.38+.092*j) if herb else 0,angle))
            base=Vector((0,0,-.4))
            w=.215 if herb else .27 if feather else .55
            rows=[(0,.008),(.26,w*.82),(.56,w),(.88,w*.85,.05),(1.23,w*.49,.12),(1.51,.012,.24)]
            loft(9 if feather else 8,rows,10,base,R,(1,.2,1),noise=.09)
            pts=[base+R.to_matrix()@Vector((x,-.15*a,z)) for z,a,x in [(0,.01,0),(.56,w,0),(.88,w,.05),(1.23,w*.49,.12),(1.5,.01,.24)]]
            cord(3 if feather else 8,pts,.022)
            if not herb:
                for s in (-1,1):
                    for q in range(6):
                        z=.21+.14*q
                        line(11 if feather else 8,(.1*q/6,-.132*w,z-.4),(s*w*.76+.1*q/6,0,z-.16),.013,.006)
            if herb and j%2==0:orb(9,pts[-1],(.067,)*3,n=6,l=4)
        line(3 if feather else 8,(0,0,-1),(0,0,-.35),.035 if not herb else .10)
        if herb:
            for q in range(3):loop(11,(0,0,-.48-.067*q),.117,.046)
        save(name,(.24,.32,0))
    orb(1,O,(.9,.88,.9),n=18,l=11)
    for s in [-1,1]:
        orb(5,(0,s*.74,0),(.53,.18,.54))
        orb(10,(0,s*.9,0),(.105,.042,.485))
        orb(9,(-.13,s*.919,.18),(.08,.025,.08))
    save('Item_Monster_Common_Eye')
    line(0,(0,0,-1.22),(0,0,.59),.106)
    for z in [-1.02,-.79,-.71]:line(0,(0,0,z),(.32,0,z),.085,n=4)
    for z in [-.47,.2,.34,.45]:loop(0,(0,0,z),.129,.048)
    for s in [-1,1]:
        loop(0,(s*.211,0,.761),.254,.068,(pi/2,0,0))
    loop(0,(0,0,.993),.30,.072,(pi/2,0,0))
    orb(8,(0,0,.807),(.14,.132,.18))
    cord(0,[(.42,0,.62),(.62,0,.46),(.62,0,.21)],.028)
    orb(8,(.62,0,.17),(.112,.112,.119))
    loft(8,[(-.48,.128),(-.12,.109),(.08,.055)],14,(.62,0,0),wave=.14)
    save('StartingVillageBasementKey',(0,.48,0))

assert bpy.context.mode=='OBJECT' and bpy.context.scene.unit_settings.scale_length==1
selected=list(bpy.context.selected_objects)
active=bpy.context.view_layer.objects.active
exec(compile(Path(__file__).with_name("detail.py").read_text(encoding='utf8'),'detail.py','exec'),globals())
exec(compile(Path(__file__).with_name("craft.py").read_text(encoding='utf8'),'craft.py','exec'),globals())
mat=bpy.data.materials.new('FieldSurfaces')
mat.use_nodes=True
tree=mat.node_tree
node=tree.nodes.new('ShaderNodeTexImage')
node.image=bpy.data.images.load(str(dest/'FieldSurfaces.png'),check_existing=True)
tree.links.new(node.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
try:
    bpy.ops.object.select_all(action='DESELECT')
    detail_mode=globals().get('detail_only',False)
    craft_mode=globals().get('craft_only',False)
    assert not (detail_mode and craft_mode)
    if not (detail_mode or craft_mode):
        targets=None
        make()
    for mode,names,texture,generate in [(detail_mode,detailed,'Detail',make_detail),(craft_mode,crafted,'Craft',make_craft)]:
        if (detail_mode or craft_mode) and not mode:
            continue
        targets=set(globals().get(texture.lower()+'_targets',names))
        assert targets and targets<=names and (mode or targets==names)
        mat.name=texture
        node.image=bpy.data.images.load(str(dest/(texture+'.png')),check_existing=True)
        generate()
        assert set(stats).issuperset(targets)
    assert len(stats)==(len(targets) if detail_mode or craft_mode else 25)
finally:
    bpy.data.materials.remove(mat)
    for obj in selected:obj.select_set(True)
    bpy.context.view_layer.objects.active=active
