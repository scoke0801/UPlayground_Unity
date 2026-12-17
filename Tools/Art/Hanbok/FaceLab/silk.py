"""저장소 루트에서 Blender 5.2 백그라운드로 실행한다."""
import bpy, bmesh, sys, json, shutil
import numpy as np
from mathutils import Vector
from math import sin,cos,radians,exp,pi
from pathlib import Path
if not bpy.app.background:
    raise RuntimeError('백그라운드 전용')
base=Path('ArtSource/Hanbok').resolve()
out=base/'FaceLab/Silk'
out.mkdir(exist_ok=True)
quick='--' in sys.argv
bpy.ops.wm.open_mainfile(filepath=str(base/'FaceLab/Arc/WithHair.blend'))
bpy.context.preferences.filepaths.save_version=0
sc=bpy.context.scene
sc.name='Maehwa Silk'
haircol=next(c for c in sc.collection.children if c.name.startswith('Original Hair'))
heads=[]
locks=[]
for o in list(sc.objects):
    if o.type!='MESH':
        continue
    if o.hide_render:
        bpy.data.objects.remove(o,do_unlink=True)
        continue
    (locks if o.name in haircol.objects else heads).append(o)
with bpy.data.libraries.load(str(base/'Maehwa.blend'),link=False) as (src,dst):
    dst.collections=[s for s in src.collections if s.startswith(('body.','costume.'))]
    dst.objects=[s for s in src.objects if s.startswith('Hanbok.')]
rig=next(o for o in dst.objects if o.type=='ARMATURE')
sc.collection.objects.link(rig)
rig.name='Hanbok'
body=[]
wear=[]
for col in dst.collections:
    sc.collection.children.link(col)
    (body if col.name.startswith('body') else wear).extend(col.objects)
ink=body[0].active_material
ink.name='Silk_Garment'
bpy.context.view_layer.update()
def sat(t):
    return max(0,min(1,t))
def pix(p):
    return p.x*500,p.y*500,860-p.z*500
def world(x,d,y):
    return Vector((x/500,d/500,(860-y)/500))
def rgb(code):
    return np.array([int(code[i:i+2],16) for i in (0,2,4)],dtype=float)
def mix(c,b,w):
    return c+(b-c)*np.clip(w,0,1)[...,None]
def read(name):
    img=bpy.data.images['매화 • '+name]
    a=np.empty(img.size[0]*img.size[1]*4,'f')
    img.pixels.foreach_get(a)
    return np.clip(a.reshape(img.size[1],img.size[0],4)[:,:,:3],0,1)*255
atlas=np.empty((2048,2048,4),'f')
atlas[:]=1
def tile(x,y,img,pad=8):
    h,w=img.shape[:2]
    atlas[y-pad:y+h+pad,x-pad:x+w+pad,:3]=np.pad(np.clip(img/255,0,1),((pad,pad),(pad,pad),(0,0)),mode='edge')
#  피부에 눈가와 앞머리 아래의 부드러운 명암을 남긴다.
skin=read('분홍')
x,y=np.meshgrid(np.linspace(0,42,1024),np.linspace(136,32,2048))
def g(u,h,w,r):
    return np.exp(-((x-u)/w)**2-((y-h)/r)**2)
skin=mix(skin,rgb('d68e86'),.24*g(21,84,10,2.6)+.18*g(31,90,5,6))
skin=mix(skin,rgb('dc9898'),.32*g(35,88,6,20)+.19*g(6,78,9,6))
skin=mix(skin,rgb('fff1ec'),.25*g(21,102,9,4))
skin=mix(skin,rgb('ee7e80'),.39*g(0,117.3,4.2,1.0))
skin=mix(skin,rgb('fffbf0'),.92*g(0,118.1,1.25,.18))
skin=mix(skin,rgb('e9958e'),.34*g(0,104.7,.54,1.2))
skin=mix(skin,rgb('fffdf3'),.94*g(0,103.5,.33,.32))
tile(8,8,skin[np.linspace(0,2047,2032).astype(int)][:,np.linspace(0,1023,1008).astype(int)])
iris=read('석류')
x,y=np.meshgrid(np.linspace(-1,1,512),np.linspace(1,-1,512))
r=np.hypot(x,y)
a=np.arctan2(y,x)
iris=mix(iris,rgb('281935'),.55*g(0,-.69,1.35,.42))
iris=mix(iris,rgb('ffd2a2'),.54*np.exp(-((r-.78)/.055)**2)*np.clip(y*1.6,0,1))
iris=mix(iris,rgb('fff3c5'),.92*g(-.29,.53,.055,.071)+.63*g(.34,.45,.036,.042))
iris=mix(iris,rgb('afa6d7'),.37*g(.37,-.32,.32,.094))
iris+=(np.sin(31*a+r*4)*6*g(0,.6,.9,.22))[:,:,None]
tile(1040,8,iris)
#  머리카락의 단면 좌표와 높이로 광택 띠와 결을 배치한다.
x,y=np.meshgrid(np.linspace(0,1,992),np.linspace(151,27,1360))
u=x+.012*np.sin(.11*y+4*x)
t=63+3*np.cos(7*u)+1.1*np.sin(49*u)+.75*np.sin(88*u)
dark=rgb('221c30')
c=mix(dark,rgb('654058'),.55+.25*np.cos(6.283*(x-.5))+.12*np.cos(15*u))
c=mix(c,rgb('35263e'),.53*np.exp(-((y-81)/13)**2))
c=mix(c,rgb('926583'),.34*np.exp(-((y-58)/13)**2))
c=mix(c,rgb('cb92a4'),(.22+.08*np.cos(22*u))*np.exp(-((y-t)/2.25)**2))
c=mix(c,rgb('ae7694'),.18*np.exp(-((y-t-4.6)/1.2)**2))
c=mix(c,rgb('84516a'),.35*np.exp(-((y-112)/17)**2))
c+=(2.7*np.sin(43*u)+1.8*np.cos(77*u)+5.2*np.maximum(0,np.cos(62*u))**8)[:,:,None]
tile(1040,680,c)
# 메시 부품별로 독립된 색상 칸을 확보한다.
mat=bpy.data.materials.new('Silk_Portrait')
mat.use_nodes=True
nt=mat.node_tree
nt.nodes.clear()
tex=nt.nodes.new('ShaderNodeTexImage')
em=nt.nodes.new('ShaderNodeEmission')
end=nt.nodes.new('ShaderNodeOutputMaterial')
tex.location=(-520,0)
em.location=(-180,0)
nt.links.new(tex.outputs[0],em.inputs[0])
nt.links.new(em.outputs[0],end.inputs[0])
palette={}
def swatch(o):
    part=o.get('part')
    key=part or o.active_material.name
    if key not in palette:
        i=len(palette)
        u=1576+(i%5)*91
        v=16+(i//5)*108
        assert v+100<670
        palette[key]=(u,v)
        cols={'Lid':('23152c','653347'),'Outer':('2b1931','563046'),'Wing':('271629','6e3947'),
              'Waterline':('ffe5dd','924d4e'),'Crease':('d39b96','a85d63'),
              'Brow':('a36a70','382334'),'Oral fissure':('4d2038','e47b80'),
              'Gloss':('fff9ec','ffd9cd'),'Glint':('fffdf8','ffefe3'),
              'Sclera':('bfa2b0','fff9f5'),'Pinna':('c07773','ffdace'),
              'Antihelix':('cb8076','ffdfd0'),'Tragus':('db9d91','ffded1'),
              'Lower lash':('ad6f6b','824451'),'Outer lid':('d79690','823d49')}
        a,b=cols.get(key,('6d4556','6d4556'))
        if not part and ' • ' in key:
            a=b=key.split(' • ')[-1]
        tile(u,v,np.broadcast_to(np.linspace(rgb(a),rgb(b),80)[:,None,:],(80,64,3)))
    return palette[key]

def remap(o):
    mesh=o.data
    part=o.get('part')
    uv=mesh.uv_layers
    layer=next((l for l in uv if l.active_render),None)
    old=[tuple(l.uv) for l in layer.data] if layer else None
    for l in list(uv):
        uv.remove(l)
    dst=uv.new(name='UVMap')
    hair=o in locks
    if hair and o.active_material.name!='매화 • 비단':
        o.active_material=ink
        for i,t in enumerate(old):
            dst.data[i].uv=t
        return
    if not hair and part not in ('Face','Limbus'):
        u,w=swatch(o)
    for l in mesh.loops:
        v=mesh.vertices[l.vertex_index]
        x,d,y=pix(v.co)
        if part=='Face':
            a,b=old[l.index]
            p,q=8+a*1008,8+b*2032
        elif part=='Limbus':
            a,b=old[l.index]
            p,q=1040+a*512,8+b*512
        elif hair:
            a,b=old[l.index]
            p=1040+992*(a if o.name.startswith('옆머리') else .5+.49*cos(2*pi*a))
            q=680+1360*sat((151-y)/124)
        else:
            f=sat((abs(x)-10)/20)
            if part=='Oral fissure':
                f=.5+.47*[.03,.51,1,.92,.14][v.index//44]*sin(2*pi*(v.index%44)/44)
            if part=='Sclera':f=sat((y-85)/7)
            if part=='Brow':f=sat((abs(x)-8)/9)
            if part in ('Pinna','Tragus','Antihelix'):
                f=sat(.99-.85*exp(-((abs(x)-41)/3)**2-((y-94)/5)**2))
            p,q=u+32,w+2+76*f
        dst.data[l.index].uv=(p/2048,q/2048)
    mesh.materials.clear()
    mesh.materials.append(mat)
    for poly in mesh.polygons:poly.material_index=0
def rig_part(o):
    part=o.get('part')
    mesh=o.data
    center=sum((v.co for v in mesh.vertices),Vector())/len(mesh.vertices)
    side='Left' if center.x>0 else 'Right'
    if not o.vertex_groups:
        group=o.vertex_groups.new(name=side+'Eye' if part in ('Limbus','Glint') else 'Head')
        ids=list(range(len(mesh.vertices)))
        if group.name.endswith('Eye'):
            group.add(ids,.48,'REPLACE')
            o.vertex_groups.new(name='Head').add(ids,.52,'REPLACE')
        else:group.add(ids,1,'REPLACE')
    o.parent=rig
    if not any(m.type=='ARMATURE' for m in o.modifiers):
        o.modifiers.new('Deform','ARMATURE').object=rig
    if o in locks:return
    o.shape_key_add(name='Basis')
    def morph(key):
        k=o.shape_key_add(name=key,from_mix=False)
        k.value=0
        return k
    if part=='Brow':
        for key,amount,tilt in [('BrowUp',-2.2,0),('BrowDown',1.8,0),('Angry',1.15,-2.5),('Sad',-.45,2),('Surprise',-3.2,0),('Smile',-.6,.58)]:
            for v in morph(key).data:
                x,d,y=pix(v.co)
                dy=amount+tilt*(abs(x)-20)/12
                v.co=world(x,d+min(0,dy*.38),y+dy)
    if part not in ('Brow','Pinna','Tragus','Antihelix','Oral fissure','Gloss'):
        for lr in (['Left','Right'] if part=='Face' else [side]):
            for v in morph('Blink_'+lr).data:
                x,d,y=pix(v.co)
                if d>-14 or (x>0)!=(lr=='Left'):continue
                u=abs(x)
                f=sat((u-3)/6)*sat((39-u)/7)*sat((y-73)/10)*sat((108-y)/9)
                line=94.7-.034*(u-20)**2-.12*(u-20)
                front=-34.4+.245*(u-10)
                if part=='Face':
                    v.co=world(x,d+f*(front+.32*(d-front)-d),y+f*(line-y)*.989)
                elif part in ('Sclera','Limbus','Glint'):
                    v.co=world(x,front+3+.16*(d-front),line+.012*(y-line))
                elif part=='Crease':
                    v.co=world(x,front-.5,line-1.2+.07*(y-85))
                else:
                    h=.43 if part in ('Outer','Wing') else .64
                    v.co=world(x,front-1.43+.16*(d-front),line+h*(y-86.6)*exp(-((u-24)/9)**2) if y<90 else line+.03*(y-95))
    if part in ('Face','Oral fissure','Gloss'):
        for name,width,height,bend in [('Smile',1.32,0,-1.28),('Sad',.93,0,1.22),('Angry',1.09,.2,.87),
          ('Surprise',.62,2.0,0),('Open',1,1.6,0),('A',1.04,2.1,0),('I',1.33,.58,-.4),
          ('U',.53,.82,0),('E',1.18,1.24,-.3),('O',.69,1.96,0)]:
            for j,v in enumerate(morph(name).data):
                x,d,y=pix(v.co)
                if d>-20 or y<107 or abs(x)>17:continue
                if part=='Face':
                    w=exp(-(x/9)**4-((y-117)/4.8)**2)
                    v.co=world(x*(1+(width-1)*w),d,y+bend*min(1,(x/5.7)**2)*w+height*(.63*w+.7*sat((y-117)/9)*exp(-(x/13)**2)))
                elif part=='Gloss':
                    v.co=world(x*width,d,y+height*1.78)
                else:
                    r=[.03,.51,1,.92,.14][j//44]
                    ny=y+bend*(x/5.7)**2+height*(.61+r*sin(2*pi*(j%44)/44))
                    v.co=world(x*width,d-.26+.019*x*x*(width**2-1)-height*.26,ny)

# 정면 앞머리의 뿌리와 끝을 다른 비율로 움직여 가르마를 연다.
for o in locks:
    if not o.name.startswith(('Tress','옆머리')):continue
    for v in o.data.vertices:
        x,d,y=pix(v.co)
        w=sat((-d-38)/8)*sat((y-35)/22)*exp(-(x/20)**2)
        v.co=world(x+w*(5.6*cos((y-44)/17)-1.45),d,y+w*(2.25+1.9*sin(.24*x)))
def fringe():
    # 겹친 중앙 덩어리를 걷어내고 긴 주 가닥 사이로 가는 가닥이 흐르도록 배치한다.
    for o in locks[:]:
        if not o.name.startswith(('Tress','옆머리')):continue
        if max(abs(v.co.x)*500 for v in o.data.vertices)<16 and min(v.co.y for v in o.data.vertices)<-.09:
            locks.remove(o)
            bpy.data.objects.remove(o,do_unlink=True)
    surface=next(o.active_material for o in locks if o.active_material.name=='매화 • 비단')
    def lock(ps):
        data=np.array(ps,float)
        path=[]
        for j in range(len(ps)-1):
            a,b,c,d=[data[min(len(ps)-1,max(0,j+k))] for k in (-1,0,1,2)]
            for t in np.arange(0,1,.2):
                path.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-a-3*c+d))))
        path.append(data[-1])
        vs=[];fs=[];n=10
        for j,(x,d,y,w,h) in enumerate(path):
            dx,dd,dy,*_=path[min(j+1,len(path)-1)]-path[max(j-1,0)]
            tangent=Vector((dx,dd,dy)).normalized()
            across=Vector((dy,0,-dx)).normalized()
            normal=tangent.cross(across)
            for k in range(n):
                a=2*pi*k/n
                point=Vector((x,d,y))+across*(max(.018,w)*cos(a))+normal*(max(.012,h)*sin(a)+w*.12*cos(a))
                vs.append(world(*point))
                if j:
                    p=(j-1)*n+k
                    q=(j-1)*n+(k+1)%n
                    fs.append((p,p+n,q+n,q))
        fs.extend([tuple(range(n)),tuple(reversed(range(len(vs)-n,len(vs))))])
        mesh=bpy.data.meshes.new('Fringe')
        mesh.from_pydata(vs,[],fs)
        bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
        bm.to_mesh(mesh);bm.free()
        mesh.materials.append(surface)
        uv=mesh.uv_layers.new()
        for p in mesh.polygons:
            p.use_smooth=True
            for i in p.loop_indices:
                j=mesh.loops[i].vertex_index
                uv.data[i].uv=(j%n/n,j//n/(len(path)-1))
        o=bpy.data.objects.new('Fringe',mesh)
        haircol.objects.link(o)
        locks.append(o)
    lock([(3,-10,31,1,.4),(1,-31,38,8,3),(-5,-44,52,10,4),(-9,-46,68,7,2.6),(-5,-45,80,4,1.3),(3,-43,88,0,0)])
    lock([(4,-8,31,1,.4),(7,-32,40,6,2),(9,-44,56,8.7,3.2),(12,-45,70,5,2.1),(19,-42,78,2,.8),(28,-38,80,0,0)])
    lock([(2,-24,34,1,.3),(1,-42,47,6,2.3),(-1,-49,61,6.1,2.6),(1,-49,74,4,1.8),(7,-46,84,0,0)])
    lock([(5,-29,38,.4,.3),(9,-46,53,3,1.3),(8,-49,68,2,1),(11,-47,76,1,.4),(16,-45,81,0,0)])
    lock([(3,-29,36,1,.2),(-9,-45,52,4,2),(-16,-46,67,3,1),(-23,-42,75,1.2,.6),(-31,-39,77,0,0)])
    lock([(0,-36,42,.4,.1),(-7,-50,58,1.45,.65),(-6,-51,73,.93,.45),(0,-47,84,.4,.2),(8,-45,88,0,0)])
    lock([(-7,-37,42,.2,.1),(-14,-49,56,1.2,.45),(-14,-49,71,.8,.32),(-9,-47,81,0,0)])
    lock([(3,-33,40,.5,.2),(5,-48,54,1.35,.6),(8,-50,66,.82,.38),(16,-46,75,.52,.2),(26,-40,77,0,0)])
fringe()
# 턱 아래에서 목으로 이어지는 그늘을 의상 아틀라스의 목 칸에 기록한다.
neck=next(o for o in body if o.name.startswith('Neck_Trunk'))
albedo=next(i for i in bpy.data.images if i.name.startswith('Albedo') and any(n.type=='TEX_IMAGE' and n.image==i for n in ink.node_tree.nodes))
pixels=np.empty(albedo.size[0]*albedo.size[1]*4,'f')
albedo.pixels.foreach_get(pixels)
pixels=pixels.reshape(albedo.size[1],albedo.size[0],4)
uv=neck.data.uv_layers.active.data
cx,cy=[int(t*26)*96 for t in uv[0].uv]
for l in neck.data.loops:
    y=pix(neck.data.vertices[l.vertex_index].co)[2]
    uv[l.index].uv.y=(cy+5+85*sat((y-115)/35))/2496
pixels[cy:cy+96,cx:cx+96,:3]*=np.linspace([.74,.53,.62],[1.,1.,1.],96,dtype='f')[:,None,:]
albedo.pixels.foreach_set(pixels.ravel())
albedo.update()
albedo.filepath_raw=str(out/'Silk_Garment.png')
albedo.file_format='PNG'
albedo.save()
albedo.pack()

# 안구의 실제 중심에 맞춰 회전축을 옮기고 기존 본 이름과 부모를 보존한다.
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for side,s in [('Left',1),('Right',-1)]:
    b=rig.data.edit_bones[side+'Eye']
    b.head=world(s*16.6,-19,91.4)
    b.tail=world(s*16.6,-32,91.4)
bpy.ops.object.mode_set(mode='OBJECT')
for o in heads:
    if o.get('part') in ('Glint','Limbus'):
        for v in o.data.vertices:
            v.co.y-=.00123-.00145*sat((pix(v.co)[2]-94.6)/2.8)

for o in heads+locks:
    remap(o)
    rig_part(o)
img=bpy.data.images.new('Silk_Portrait',width=2048,height=2048,alpha=True)
img.pixels.foreach_set(atlas.ravel())
img.update()
img.filepath_raw=str(out/'Silk_Portrait.png')
img.file_format='PNG'
img.save()
img.pack()
tex.image=img
for o in heads:
    if o.get('part')=='Face':
        for m in list(o.modifiers):
            if m.type=='SUBSURF':o.modifiers.remove(m)
bpy.context.view_layer.update()
sc.render.resolution_x=sc.render.resolution_y=720 if quick else 1200
sc.cycles.samples=5 if quick else 18
cam=sc.camera
def plate(name,deg=0,scale=.272,z=1.53,tilt=0):
    target=Vector((0,0,z))
    a=radians(deg)
    cam.data.ortho_scale=scale
    cam.location=target+Vector((sin(a),-cos(a),tilt))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True,scene=sc.name)
def expression(**weights):
    for o in heads+wear:
        if o.data.shape_keys:
            for k in list(o.data.shape_keys.key_blocks)[1:]:k.value=weights.get(k.name,0)
    bpy.context.view_layer.update()
expression()
plate('Front')
plate('Right',45)
plate('Bust',-22,.61,1.445,.06)
expression(Blink_Left=1,Blink_Right=1,Smile=.85)
plate('Blink')
expression(Blink_Left=.5,Blink_Right=.5)
plate('Half',-32)
expression(Smile=.75,Blink_Left=1)
plate('Wink')
expression(A=.93,BrowUp=.5)
plate('Speech',21)
expression()
from mathutils import Matrix
def pose(rotations):
    for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
    for name,axis,angle in rotations:
        p=rig.pose.bones[name]
        q=p.bone.matrix_local.to_3x3()
        p.matrix_basis=(q.inverted()@Matrix.Rotation(radians(angle),3,axis)@q).to_4x4()
    bpy.context.view_layer.update()

from mathutils.bvhtree import BVHTree
def collision(label):
    deps=bpy.context.evaluated_depsgraph_get()
    def tree(o):
        obj=o.evaluated_get(deps)
        return BVHTree.FromPolygons([obj.matrix_world@v.co for v in obj.data.vertices],[list(p.vertices) for p in obj.data.polygons])
    legs=[tree(o) for o in body if o.name.startswith('Leg.')]
    hits={}
    for o in wear:
        if o.get('part') not in ('Chima','Facing','Apron'):continue
        t=tree(o)
        n=sum(len(a.overlap(t)) for a in legs)
        if n:
            hits[o.name]=n
            if o.name.startswith('Chima.'):
                for it,a in enumerate(legs):
                    points=[pix(o.data.polygons[j].center) for i,j in a.overlap(t)]
                    if points:print('HIT',it,o.name,np.round(np.min(points,axis=0)),np.round(np.max(points,axis=0)))
    print('CLOTH',label,len(legs),hits,flush=True)
    return sum(hits.values())
# 양다리의 회전이 반대일 때 중앙 주름이 무릎 사이로 빨려 들어가지 않게 한다.
for o in wear:
    if not o.data.shape_keys:continue
    for lr,sign in [('Left',1),('Right',-1)]:
        key=o.data.shape_keys.key_blocks.get('SkirtLift_'+lr)
        if not key:continue
        for v,k in zip(o.data.vertices,key.data):
            x,d,y=pix(v.co)
            side=sat((sign*x+34)/55)
            front=sat((20-d)/58)
            t=sat((y-296)/95)
            t=t*t*(3-2*t)
            envelope=exp(-(x/26)**2)*sat(abs(d)/49)*t
            k.co=world(x+sign*side*front*t*3,
                d-17*side*front*t+(-70 if d<0 else 40)*envelope,
                y-11*front*t*side-29*envelope)

cloth={}
cloth['neutral']=collision('neutral')
for side,other in [('Left','Right'),('Right','Left')]:
    for angle in (15,30,45,55,63,70,78):
        pose([(side+'UpperLeg','X',-angle),(other+'UpperLeg','X',angle*.36)])
        expression(**{'SkirtLift_'+side:sat((angle-20)/54)})
        cloth[side+str(angle)]=collision(side+str(angle))
        if angle==63:plate('Lift_'+side,8,1.34,.99)
expression()
pose([])

for axis,deg in [('Z',9),('X',-7),('X',7),('Z',-9)]:
    pose([('LeftEye',axis,deg),('RightEye',axis,deg)])
    plate('Gaze_'+axis+str(deg))
pose([('Head','Z',23),('Neck','Z',8),('LeftEye','Z',4),('RightEye','Z',4)])
plate('Turn',-7,.48,1.47)
pose([])
plate('Full',12,1.9,.87)
pose([('LeftUpperLeg','X',-63),('RightUpperLeg','X',23),('LeftLowerLeg','X',49),
      ('RightLowerLeg','X',70),('Chest','X',23),('RightUpperArm','X',-31),
      ('LeftUpperArm','X',34),('LeftLowerArm','X',-64),('RightLowerArm','X',-50)])
expression(SkirtLift_Left=1)
cloth['run']=collision('run')
plate('Run',48,1.92,.86)
plate('Back',162,1.8,.88,.14)
pose([])
expression()
if not quick:
    plate('Left',-45)
    plate('Profile',90)
    plate('Low',27,.33,1.53,-.21)
    plate('High',-27,.33,1.53,.22)
    for key in ('Smile','Angry','Sad','Surprise','Open','A','I','U','E','O'):
        expression(**{key:1})
        plate('Key_'+key)
    expression()
    for key,ang in [('front',0),('right',45),('left',-45),('side',90)]:
        plate('WithHair_'+key,ang,.237,1.54925)
    plate('Cover',-15,.49,1.48,.025)
def select(items):
    bpy.ops.object.select_all(action='DESELECT')
    for o in items:o.select_set(True)
def merge(name,objs):
    select(objs)
    bpy.context.view_layer.objects.active=max(objs,key=lambda o:len(o.data.vertices))
    bpy.ops.object.join()
    ob=bpy.context.object
    ob.name='MH_'+name
    ob.data.name=ob.name
    return ob
#  아머처와 표정 키를 유지한 상태로 부위별로 메시를 합친다.
packed=[merge(k,items) for k,items in [('Head',heads),('Hair',locks),('Body',body),('Wear',wear)]]
def report(ob):
    mesh=ob.data
    return dict(vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),
        uv=len(mesh.uv_layers),materials=[m.name for m in mesh.materials],
        weights=sum(abs(sum(g.weight for g in v.groups)-1)>.001 for v in mesh.vertices),
        keys=[k.name for k in mesh.shape_keys.key_blocks] if mesh.shape_keys else [])
stats={o.name:report(o) for o in packed}
print('검사',stats,flush=True)
assert all(r['uv']==1 and not r['weights'] for r in stats.values())
select(packed+[rig])
bpy.context.view_layer.objects.active=rig
if not quick:
    plate('Merged',0)
    sc.render.filepath='//Merged.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Maehwa.blend'),compress=True)
    for m,image in [(mat,img),(ink,albedo)]:
        nt=m.node_tree
        nt.nodes.clear()
        tx=nt.nodes.new('ShaderNodeTexImage');tx.image=image
        bs=nt.nodes.new('ShaderNodeBsdfPrincipled')
        bs.inputs['Roughness'].default_value=.78
        nt.links.new(tx.outputs[0],bs.inputs['Base Color'])
        nt.links.new(bs.outputs[0],nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    bpy.ops.export_scene.fbx(filepath=str(out/'Maehwa.fbx'),use_selection=True,
        axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,
        use_mesh_modifiers=False,path_mode='RELATIVE',apply_scale_options='FBX_SCALE_UNITS')
    (out/'audit.json').write_text(json.dumps(dict(bones=len(rig.data.bones),meshes=stats,cloth=cloth),indent=2))
