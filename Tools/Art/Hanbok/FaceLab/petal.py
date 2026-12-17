"""저장소 루트에서 Blender 백그라운드로 실행한다."""
import bpy,bmesh,json,subprocess,sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import exp,sin,cos,radians
from pathlib import Path
if not bpy.app.background:
    raise RuntimeError('백그라운드 전용')
root=Path.cwd()
out=root/'ArtSource/Hanbok/FaceLab/Petal'
out.mkdir(exist_ok=True)
preview='--' in sys.argv
label=sys.argv[-1] if preview else ''
bpy.context.preferences.filepaths.save_version=0

def rgb(code):
    return Vector([(int(code[i:i+2],16)/255)**2.2 for i in (0,2,4)])

def flat(name):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    nt=m.node_tree
    nt.nodes.clear()
    e=nt.nodes.new('ShaderNodeEmission')
    e.location=(240,0)
    end=nt.nodes.new('ShaderNodeOutputMaterial')
    end.location=(450,0)
    nt.links.new(e.outputs[0],end.inputs[0])
    return m,nt,e

def paint(o,v):
    part=o['part']
    x,d,y=abs(v.co.x)*500,v.co.y*500,860-v.co.z*500
    def g(u,h,w,r):
        return exp(-((x-u)/w)**2-((y-h)/r)**2)
    attr=o.data.color_attributes['Blush'].data[v.index]
    c=Vector(attr.color[:3])
    if part=='Face':
        c=rgb('ffede6').lerp(rgb('e6aca9'),.67*min(1,(x/36)**4+max(0,(84-y)/26)))
        if d<-10:
            c=c.lerp(rgb('f68c90'),.49*g(22,100,9,5.9))
            c=c.lerp(rgb('c26e78'),.56*g(21,85,11,4.3))
            c=c.lerp(rgb('c87772'),.56*g(27,92,6,5))
            c=c.lerp(rgb('ffab9b'),.42*g(0,104,1.2,1.7))
            c=c.lerp(rgb('e47272'),.36*g(0,117,4,1))
    elif part=='Brow':
        c=rgb('503343').lerp(rgb('b17a77'),.54*g(8,79,6,5))
    elif part in ('Lid','Outer','Wing','Tip'):
        c=rgb('271927').lerp(rgb('593039'),.54*g(30,87,6,6))
    elif part=='Waterline':
        c=rgb('994e52').lerp(rgb('ffece2'),.95*g(13,96,9,5))
    elif part=='Oral fissure':
        c=rgb('975052')
    attr.color=(*c,1.)

def sculpt(sc):
    objs=[o for o in sc.objects if o.get('part')]
    verts=[(o,v) for o in objs for v in o.data.vertices]
    raw=''.join('%s %s %s\n'%tuple(v.co) for o,v in verts)
    proc=subprocess.run([str(root/'output/petal.exe')],input=raw,text=True,capture_output=True,check=True)
    for (o,v),line in zip(verts,proc.stdout.splitlines(),strict=True):
        v.co=tuple(map(float,line.split()))
        paint(o,v)
    m,nt,e=flat('매화 • 연지')
    vc=nt.nodes.new('ShaderNodeVertexColor')
    vc.layer_name='Blush'
    nt.links.new(vc.outputs[0],e.inputs[0])
    for o in objs:
        o.data.materials[0]=m
        o.data.update()
    return objs

def texture(name,pixels):
    h,w=pixels.shape[:2]
    img=bpy.data.images.new(name,w,h,alpha=True)
    rgba=np.ones((h,w,4),dtype=np.float32)
    rgba[:,:,:3]=np.clip(pixels/255,0,1)
    img.pixels.foreach_set(rgba.ravel())
    img.update()
    img.pack()
    m,nt,e=flat(name)
    tex=nt.nodes.new('ShaderNodeTexImage')
    tex.image=img
    tex.extension='EXTEND'
    nt.links.new(tex.outputs[0],e.inputs[0])
    return m

def apply_map(o,m,uv):
    mesh=o.data
    mesh.materials[0]=m
    layer=mesh.uv_layers.new(name='Petal')
    layer.active_render=True
    for l in mesh.loops:
        v=mesh.vertices[l.vertex_index].co
        u,t=uv(abs(v.x)*500,860-v.z*500)
        if o['part']=='Face':
            u=max(u,min(1,(v.y+.045)/.051))
        layer.data[l.index].uv=(u,t)

def detail(objs):
    # 양쪽 홍채에 같은 반사 방향이 보이도록 광점은 별도 형상을 유지한다.
    t=np.linspace(-1,1,512)
    x,y=np.meshgrid(t,-t)
    r=np.hypot(x,y)
    a=np.arctan2(y,x)
    def blend(c,col,w):
        return c+(np.asarray(col)-c)*np.clip(w,0,1)[...,None]
    def spot(u,h,w,b):
        return np.exp(-((x-u)/w)**2-((y-h)/b)**2)
    c=blend(np.array([42.,24,55]),[204,83,117],(y+.46)*.96)
    c=blend(c,[255,179,163],(y-.21)*1.38)
    c=blend(c,[255,207,174],np.exp(-((r-.715)/.085)**2)*.33)
    c+=(np.sin(23*a+3*r)+.6*np.cos(47*a)+.5*np.sin(15*a))[:,:,None]*11*spot(0,.5,1,.52)[:,:,None]
    c=blend(c,[82,32,52],(r-.81)*5)
    c=blend(c,[43,24,44],(r-.929)*13)
    c=blend(c,[126,111,165],.58*spot(0,-.29,.85,.18))
    pr=np.hypot(x/.195,(y+.015)/.277)
    c=blend(c,[38,19,40],(1.1-pr)*12)
    c=blend(c,[103,48,73],.83*spot(0,.10,.17,.23))
    c=blend(c,[255,207,194],.82*spot(.46,.47,.06,.035))
    c=blend(c,[255,200,185],.63*spot(-.36,.59,.035,.028))
    iris=texture('매화 • 석류',c)
    # 정사영 얼굴 좌표로 화장을 매핑한다.
    x,y=np.meshgrid(np.linspace(0,42,1024),np.linspace(136,32,2048))
    c=blend(np.array([255.,239,233]),[226,164,159],.61*((x/40)**4+np.maximum(0,(85-y)/29)))
    for col,u,h,w,b,f in [
        ([255,140,144],22,101,9,5,.48),([193,97,94],22,84,11,3,.47),
        ([225,133,128],28,91,6,5,.53),([251,161,151],21,97,9,1.3,.31),
        ([233,128,125],0,104,1.2,1.6,.13),([251,129,121],0,104.6,.23,.68,.55),
        ([255,255,255],0,103.45,.21,.32,1),([228,116,117],0,117,5,1.06,.47),
        ([255,156,147],0,118.2,3,1,.44),([255,255,255],0,118.1,1.6,.21,.96),
        ([255,252,237],27,99,.48,.24,.93)]:
        c=blend(c,col,f*spot(u,h,w,b))
    c=blend(c,[238,118,123],.16*spot(23,101,6,3)*np.maximum(0,np.cos(5.6*x-y))**4)
    skin=texture('매화 • 분홍',c)
    for o in objs:
        p=o['part']
        if p=='Face':
            apply_map(o,skin,lambda x,y:(x/42,(136-y)/104))
        if p in ('Pool','Iris','Pupil','Tip','Cupid'):
            o.hide_render=o.hide_viewport=True
        if p=='Limbus':
            apply_map(o,iris,lambda x,y:(.5+(x-19.5)/13.1,.5-(y-91.3)/14.45))
        if p=='Glint':
            mid=sum((v.co for v in o.data.vertices),Vector())/len(o.data.vertices)
            for v in o.data.vertices:
                v.co=mid+(v.co-mid)*.66
        if p=='Brow':
            for v in o.data.vertices:
                v.co.y-=.0011
                v.co.z+=.0024*sin((abs(v.co.x)*500-9)/22*2.5)
        if p=='Oral fissure':
            for v in o.data.vertices:
                v.co.z=1.486+(v.co.z-1.486)*.88
                v.co.x*=1.1
                v.co.y-=.00065
        if p=='Pinna':
            for v in o.data.vertices:
                v.co.x*=1.08
                v.co.z+=.008
        if p in ('Antihelix','Tragus'):
            for v in o.data.vertices:
                v.co.x*=1.08
                v.co.z+=.008
        if p in ('Outer','Wing'):
            for v in o.data.vertices:
                f=max(0,(abs(v.co.x)*500-24)/9)
                v.co.y-=.0045*f*f
                v.co.x*=1+(.031 if p=='Outer' else .075)*f*f
                v.co.z+=(.0035 if p=='Outer' else .0011)*f*f
        o.data.update()

def accents(objs):
    # 눈꺼풀 단면을 기준으로 아래 속눈썹과 윗선 반사를 테이퍼 처리한다.
    inks={}
    def ribbon(o,pts,col):
        if col not in inks:
            mat,nt,e=flat('매화 • '+col)
            e.inputs[0].default_value=(*rgb(col),1)
            inks[col]=mat
        vs=[]
        for pt,w in pts:
            for s in (-1,1):
                vs.append(pt+Vector((0,0,s*w*.002)))
        mesh=bpy.data.meshes.new('눈매')
        mesh.from_pydata(vs,[],[(j,j+1,j+3,j+2) for j in range(0,len(vs)-2,2)])
        mesh.materials.append(inks[col])
        ob=bpy.data.objects.new('눈매',mesh)
        o.users_collection[0].objects.link(ob)
    for o in objs:
        p=o['part']
        if p not in ('Lid','Waterline'):
            continue
        def center(j):
            return sum((o.data.vertices[9*j+k].co for k in range(9)),Vector())/9
        s=1 if center(0).x>0 else -1
        if p=='Lid':
            ribbon(o,[(center(j)+Vector((0,-.0018,.00065)),.14*sin((j-6)*3.14159/24)+.008)
                      for j in range(6,31)],'674054')
            ribbon(o,[(center(j)+Vector((0,-.00193,.00056)),.115*sin((j-12)*3.14159/7)+.006)
                      for j in range(12,20)],'b792a1')
        else:
            for j,w in [(19,.5),(21,.69),(23,1.03),(25,1.1),(27,.81)]:
                a=center(j)+Vector((0,-.00082,.00016))
                ribbon(o,[(a,.162),(a+Vector((s*w*.0012,0,-.0013)),.095),
                          (a+Vector((s*w*.0023,.0001,-.0016)),.008)],'8d5151')

def silk(sc):
    # 스플라인의 단면 순서로 UV를 펴서 가닥을 따라 흐르는 결을 만든다.
    x,y=np.meshgrid(np.linspace(0,1,1024),np.linspace(0,1,512))
    u=x+.012*np.sin(9*y+5*x)
    tone=1.025+.035*np.cos(112*u)+.025*np.cos(178*u)+.035*np.sin(299*u)
    tone+=.13*np.maximum(0,np.sin(81*u))**8
    t=.55+.023*np.sin(76*u)+.012*np.cos(173*u)
    tone+=.34*np.exp(-((y-t)/.034)**2)+.19*np.exp(-((y-t-.073)/.019)**2)
    tone-=.24*np.exp(-((y-.8)/.14)**2)
    imgmat=texture('매화 • 비단',tone[:,:,None]*[66,51,67])
    nt=imgmat.node_tree
    emit=next(n for n in nt.nodes if n.type=='EMISSION')
    tex=next(n for n in nt.nodes if n.type=='TEX_IMAGE')
    tex.location=(-420,180)
    mix=nt.nodes.new('ShaderNodeMixRGB')
    mix.blend_type='MULTIPLY'
    mix.inputs[0].default_value=.84
    geo=nt.nodes.new('ShaderNodeNewGeometry')
    geo.location=(-920,-210)
    dot=nt.nodes.new('ShaderNodeVectorMath')
    dot.operation='DOT_PRODUCT'
    dot.location=(-720,-210)
    dot.inputs[1].default_value=(-.43,-.54,.71)
    ramp=nt.nodes.new('ShaderNodeValToRGB')
    ramp.location=(-460,-180)
    r=ramp.color_ramp
    r.elements[0].color=(.39,.38,.45,1)
    r.elements[1].color=(1.66,1.56,1.54,1)
    nt.links.new(geo.outputs[1],dot.inputs[0])
    nt.links.new(dot.outputs[1],ramp.inputs[0])
    nt.links.new(ramp.outputs[0],mix.inputs[2])
    nt.links.new(tex.outputs[0],mix.inputs[1])
    nt.links.new(mix.outputs[0],emit.inputs[0])
    for o in sc.objects:
        if o.name.startswith('Crown'):
            for v in o.data.vertices:
                h=860-v.co.z*500
                v.co.x*=1+.035*exp(-((h-78)/22)**2)+.16*exp(-((h-105)/11)**2-((v.co.y*500-13)/11)**2)
            o.data.update()
        if not o.name.startswith('Tress'):
            continue
        mesh=o.data
        if min(v.co.z for v in mesh.vertices)<1.48 and max(v.co.z for v in mesh.vertices)<1.6:
            continue
        if min(abs(v.co.x) for v in mesh.vertices)>.069:
            continue
        n=len(mesh.polygons[-1].vertices)
        if n<5 or len(mesh.vertices)%n:
            continue
        uv=mesh.uv_layers.new(name='Silk')
        uv.active_render=True
        for f in mesh.polygons:
            for i in f.loop_indices:
                j=mesh.loops[i].vertex_index
                u=(j%n)/n
                if f.index%n==n-1 and j%n==0:
                    u=1
                uv.data[i].uv=(u,(j//n)/(len(mesh.vertices)//n-1))
        mesh.materials[0]=imgmat
        end=min(mesh.vertices,key=lambda v:v.co.z).co.copy()
        if 110<860-end.z*500<140 and abs(end.x)*500>38 and end.y<-.035:
            o.hide_render=o.hide_viewport=True
        for v in mesh.vertices:
            x,d,y=v.co.x*500,v.co.y*500,860-v.co.z*500
            if -29<d<-8 and 30<abs(x)<41 and y>50:
                v.co.x+=.004*(1 if x>0 else -1)*min(1,(y-50)/17)*min(1,(abs(x)-30)/4)*min(1,(d+29)/5)
            if d<-11 and y>55 and abs(x)>21:
                f=min(1,(y-55)/24)*min(1,(-d-11)/9)*min(1,(abs(x)-21)/8)
                v.co.y-=.009*f
                v.co.x+=.004*f*(1 if x>0 else -1)
            if d<-37 and y>60 and abs(x)<12:
                v.co.x+=.0028*exp(-((y-81)/15)**2)*(1-abs(x)/12)
            if d<-20 and y>55:
                f=min(1,(y-55)/29)*min(1,(-d-20)/14)
                v.co.y-=.005*f
                if 18<abs(end.x)*500<27 and 82<860-end.z*500<96:
                    v.co.z+=.012*f
                if abs(x)<32:
                    v.co.z+=.010*f*exp(-((abs(x)-16)/7)**2)
                v.co.x+=.006*f*sin(x/11)*exp(-((x-13)/15)**2)
        mesh.update()

def audit(head, evaluated):
    bm = bmesh.new()
    if evaluated:
        bm.from_object(head, bpy.context.evaluated_depsgraph_get())
    else:
        bm.from_mesh(head.data)
    bm.faces.ensure_lookup_table()
    tree = BVHTree.FromBMesh(bm)
    errors = dict(nonmanifold=sum(not e.is_manifold for e in bm.edges),
                  winding=sum(not e.is_contiguous for e in bm.edges),
                  degenerate=sum(f.calc_area()<1e-13 for f in bm.faces),
                  intersections=sum(i<j and set(bm.faces[i].verts).isdisjoint(bm.faces[j].verts)
                                    for i,j in tree.overlap(tree)))
    stats = dict(vertices=len(bm.verts), triangles=sum(len(f.verts)-2 for f in bm.faces), **errors)
    bm.free()
    if any(errors.values()):
        raise ValueError(stats)
    return stats

def wisps(sc):
    hair=next(c for c in sc.collection.children if c.name.startswith('Original Hair'))
    mat=bpy.data.materials['매화 • 비단']
    def strand(points):
        # 중심선을 따라 단면을 회전시키고 양 끝에서 폭을 줄인다.
        pts=[np.array(p,dtype=float) for p in points]
        path=[]
        for i in range(len(pts)-1):
            a,b,c,d=[pts[min(len(pts)-1,max(0,i+k))] for k in (-1,0,1,2)]
            for t in np.arange(0,1,.125):
                path.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-a-3*c+d))))
        path.append(pts[-1])
        vs=[]
        fs=[]
        n=10
        for j,(x,d,y,w) in enumerate(path):
            t=path[min(len(path)-1,j+1)]-path[max(0,j-1)]
            h=np.hypot(t[2],t[0])
            for k in range(n):
                a=k*6.2831853/n
                u=cos(a)*max(.018,w)/h
                vs.append(((x+t[2]*u)*.002,(d+.26*w*sin(a))*.002,(860-y+t[0]*u)*.002))
                if j:
                    b=(j-1)*n
                    p,q=b+k,b+(k+1)%n
                    fs.append((p,p+n,q+n,q))
        fs.extend([tuple(range(n)),tuple(reversed(range(len(vs)-n,len(vs))))])
        mesh=bpy.data.meshes.new('옆머리')
        mesh.from_pydata(vs,[],fs)
        mesh.materials.append(mat)
        uv=mesh.uv_layers.new()
        for f in mesh.polygons:
            f.use_smooth=True
            for i in f.loop_indices:
                j=mesh.loops[i].vertex_index
                uv.data[i].uv=(.5+.45*cos(j%n*6.2831853/n),j//n/(len(path)-1))
        ob=bpy.data.objects.new('옆머리',mesh)
        hair.objects.link(ob)
    for s in (-1,1):
        def lock(ps):
            strand([(s*x,d,y,w) for x,d,y,w in ps])
        lock([(15,-20,42,.3),(34,-19,54,6),(40,-9,66,7),(40,-3,78,6),(37,0,88,.05)])
        lock([(21,-23,46,.2),(37,-21,58,4),(42,-14,69,5),(42,-11,82,3),(41,-13,93,.02)])
        lock([(24,-23,52,.2),(38,-15,62,5),(40,-13,70,5),(42,-10,83,2),(39,-14,94,.02)])
        lock([(31,5,61,.1),(39,9,76,4),(38,10,95,4.5),(33,10,112,4),(32,14,139,.01)])
        lock([(16,-32,44,.15),(32,-34,57,4),(38,-27,73,6),(39,-20,91,6),(40,-17,109,2.5),(35,-24,125,.02)])
        lock([(22,-32,50,.4),(35,-34,68,2.5),(37,-34,89,2.3),(32,-36,103,1.3),(22,-39,109+s,.015)])
        lock([(19,-29,48,.2),(34,-26,62,4),(40,-16,74,5),(41,-12,88,3.5),(39,-17,101,.01)])
        lock([(30,-26,56,.1),(39,-23,76,.9),(41,-24,94,1),(39,-26,107,.6),(29,-31,116,.01)])
        lock([(12,-44,52,.2),(19,-48,66,1.25),(25,-45,77,1.0),(32,-39,83+s,.015)])
        lock([(2,-42,50,.2),(11,-51,65,1),(10,-51,78,.75),(6,-51,86+s,.015)])
    strand([(-6,-44,48,.1),(-2,-52,70,1.6),(2,-51,85,1.3),(8,-48,91,.02)])
    strand([(-4,-43,48,.1),(-10,-51,66,1.2),(-9,-50,79,.9),(-9,-47,86,.02)])

def render(name):
    bpy.ops.wm.open_mainfile(filepath=str(out.parent/'BloomCpp'/(name+'.blend')))
    sc=bpy.context.scene
    sc.name='Maehwa • Petal'
    if label!='BloomCpp_':
        objs=sculpt(sc)
        detail(objs)
        accents(objs)
        silk(sc)
        wisps(sc)
    else:
        objs=list(sc.objects)
    head=next(o for o in objs if o.get('part')=='Face')
    cam=sc.camera
    cam.data.ortho_scale=.237
    sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.05,.05,.05,1)
    sc.render.resolution_x=sc.render.resolution_y=800 if preview else 1200
    sc.cycles.samples=6 if preview else 24
    target=Vector((0,-.00395,1.54925))
    bpy.context.view_layer.update()
    print('검사',audit(head,False),audit(head,True),flush=True)
    for key,deg in [('front',0),('right',45),('side',90),('left',-45)]:
        if preview and label!='BloomCpp_' and (key=='left' or (name=='WithHair' and key=='side')):
            continue
        a=radians(deg)
        cam.location=target+Vector((sin(a),-cos(a),0))*4
        cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
        if not preview and deg==0:
            sc.render.filepath='//'+name+'_front.png'
            bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
        sc.render.filepath=str(out/(label+name+'_'+key+'.png'))
        bpy.ops.render.render(write_still=True,scene=sc.name)
results={}
for name in ['FaceOnly','WithHair']:
    render(name)
    if not preview:
        bpy.ops.wm.open_mainfile(filepath=str(out/(name+'.blend')))
        sc=bpy.context.scene
        head=next(o for o in sc.objects if o.get('part')=='Face')
        hair=next(c for c in sc.collection.children if c.name.startswith('Original Hair'))
        assert hair.hide_render==hair.hide_viewport==(name=='FaceOnly')
        results[name]=dict(cage=audit(head,False),surface=audit(head,True),size_m=list(head.dimensions),
                           objects=len(sc.objects),materials=len(bpy.data.materials),
                           packed=sum(bool(i.packed_file) for i in bpy.data.images))
if not preview:
    (out/'audit.json').write_text(json.dumps(results,indent=2))
