"""호수 마을 수공예 생활 소품. Blender 5.2 MCP에서 runpy로 실행한다."""
import bpy,bmesh,json
from pathlib import Path
from mathutils import Vector as V
from math import sin,cos,pi,tau,sqrt
base=Path(__file__).parent
old=bpy.context.window.scene
sc=bpy.data.scenes.new('Workshop review')
owned=[]
models={}
audit={}
wood,iron,clay,cloth=range(4)
def face(indices,coords,m,smooth=True):
    faces.append(indices)
    smooths.append(smooth)
    for u,v in coords:
        uv.append((.5*(m%2)+.014+.472*u,.5*(m<2)+.014+.472*v))
# 단면의 진행 방향은 오른손 기준. 긴 측면을 나뭇결에 맞춘다.
def loft(rings,m,smooth=True,spin=False,closed=False):
    first=len(verts)
    n=len(rings[0])
    offset=(first*17%83)/100
    for row in rings:verts.extend(row)
    h=len(rings)
    for j in range(h if closed else h-1):
        p=first+j*n
        q=first+((j+1)%h)*n
        for i in range(n):
            k=(i+1)%n
            def tex(a,b):
                if spin:return a/n,b/(h if closed else h-1)
                return b/(h-1),offset+.16*a/n
            face([p+i,p+k,q+k,q+i],[tex(i,j),tex(i+1,j),tex(i+1,j+1),tex(i,j+1)],m,smooth)
    if closed:return
    for idx,seq in [(first,list(reversed(range(n)))),(first+(h-1)*n,list(range(n)))]:
        face([idx+i for i in seq],[(.5+.33*cos(tau*i/n),.5+.33*sin(tau*i/n)) for i in seq],m,False)
def axis(a,b):
    t=(V(b)-V(a)).normalized()
    u=t.orthogonal().normalized()
    return u,t.cross(u)
def tube(pts,r,m=iron,n=None):
    pts=list(map(V,pts))
    n=n or [8,6,4][lod]
    u,_=axis(*pts[:2])
    rings=[]
    for j,p in enumerate(pts):
        t=(pts[min(j+1,len(pts)-1)]-pts[max(j-1,0)]).normalized()
        u=(u-u.dot(t)*t).normalized()
        v=t.cross(u)
        rad=r[j] if isinstance(r,list) else r
        rings.append([p+rad*(u*cos(tau*i/n)+v*sin(tau*i/n)) for i in range(n)])
    loft(rings,m)
def lathe(prof,m,n=None,closed=False,flute=False):
    n=n or [32,20,12][lod]
    rings=[]
    for r,z in prof:
        row=[]
        for i in range(n):
            a=tau*i/n
            k=max(0,(.412-z)/.064) if flute else 0
            rad=r+k*(.012*sin(a*9+z*5)+.004*cos(a*17))
            row.append((rad*cos(a),rad*sin(a),z+k*.014*sin(5*a)))
        rings.append(row)
    loft(rings,m,True,True,closed)
def band(r,z,h,m=iron,d=.009):
    if lod: prof=[(r-d,z-h),(r,z-h),(r,z+h),(r-d,z+h)]
    else:prof=[(r-d,z-h),(r-.003,z-h),(r,z-h+.003),(r,z+h-.003),(r-.003,z+h),(r-d,z+h)]
    lathe(prof,m,closed=True)
def board(pos,size,m=wood,angle=0,dir='y',bevel=.006):
    # 가장 긴 축을 기준으로 단면을 만들고 양끝까지 모따기한다.
    k=max(range(3),key=lambda i:size[i])
    l,w,h=[size[(i+k)%3]*.5 for i in range(3)]
    b=min(bevel,w*.38,h*.38)
    rings=[]
    for x,e in ([(-l,b*.72),(-l+b,0),(l-b,0),(l,b*.72)] if lod==0 else [(-l,0),(l,0)]):
        a,c=w-e,h-e
        corners=[(-a,-c),(a,-c),(a,c),(-a,c)]
        if not lod:corners=[(-a+b,-c),(a-b,-c),(a,-c+b),(a,c-b),(a-b,c),(-a+b,c),(-a,c-b),(-a,-c+b)]
        ring=[]
        for p,q in corners:
            vals=[x,p,q]
            v=V([vals[(i-k)%3] for i in range(3)])
            if angle:
                from mathutils import Matrix
                v=Matrix.Rotation(angle,3,dir.upper())@v
            ring.append(v+V(pos))
        rings.append(ring)
    loft(rings,m,False)
def keg(bucket):
    H=.378 if bucket else .82
    N=(14 if bucket else 18) if lod<2 else 12
    def radius(t):return .154+.047*t if bucket else .268+.047*sin(pi*t)
    ts=[0,.03,.5,.97,1] if bucket else [0,.035,.22,.5,.78,.965,1]
    if lod:ts=[0,1] if bucket else [0,.23,.5,.77,1]
    if lod==2:
        loft([[(radius(t)*cos(i*tau/12),radius(t)*sin(i*tau/12),t*H) for i in range(12)] for t in ts]+([[(r*cos(i*tau/12),r*sin(i*tau/12),z) for i in range(12)] for r,z in [(radius(1)-.02,H),(.131,.022)]] if bucket else []),wood)
    else:
        for i in range(N):
            rings=[]
            for t in ts:
                r=radius(t)
                ang=pi/N-.00155/r
                dims=[(-ang,r),(ang,r),(ang,r-.022),(-ang,r-.022)]
                if not lod:
                    dims=[(-ang+.003/r,r),(ang-.003/r,r),(ang,r-.003),(ang,r-.022),(-ang,r-.022),(-ang,r-.003)]
                row=[]
                for a,rho in dims:
                    a+=tau*i/N
                    row.append((rho*cos(a),rho*sin(a),t*H+.0025*t*sin(3.47*i)))
                rings.append(row)
            loft(rings,wood,False)
        if not bucket:lathe([(.236,.01),(.289,.41),(.236,H-.023)],wood,18)
        else:lathe([(.144,.005),(.144,.027)],wood,16)
    for t in ([.13,.86] if bucket else [.068,.297,.703,.932]):
        r=radius(t)+.007
        band(r,H*t,.014 if bucket else .021,d=.016)
        if not lod:
            for i in range(6):
                a=tau*i/6+.31
                tube([(f*cos(a),f*sin(a),H*t) for f in (r-.003,r+.005)],.006,iron,6)
    if bucket:
        for s in (-1,1):
            tube([(s*.19,0,.325),(s*.222,0,.325)],.019,iron)
            if not lod:
                tube([(s*.217,.02*cos(a),.34+.021*sin(a)) for a in [i*tau/12 for i in range(13)]],.005)
        n=[18,12,8][lod]
        tube([(.217*cos(pi*i/n),.054*sin(pi*i/n),.337+.213*sin(pi*i/n)) for i in range(n+1)],.008)
        tube([(-.068,.051,.54),(-.056,.052,.545),(0,.054,.55),(.056,.052,.545),(.068,.051,.54)],[.014,.019,.019,.019,.014],wood)
    elif lod<2:
        # 통 뚜껑의 판마다 양 끝을 원호에 맞춘다.
        for i in range(7):
            ys=[-.247+(i+(j/4)*.956+.022)*.494/7 for j in range(5)]
            rings=[]
            for y in ys:
                x=sqrt(.249**2-y*y)
                rings.append([(x,y,H-.029),(-x,y,H-.029),(-x,y,H-.012),(x,y,H-.012)])
            loft(rings,wood,False,True)
        if not lod:lathe([(.027,.805),(.027,.812),(.024,.817)],clay,12)

def pottery(small):
    if small:
        profile=[(.101,0),(.119,.004),(.125,.018),(.121,.031),(.155,.069),(.184,.12),(.198,.18),(.195,.229),(.176,.283),(.128,.349),(.125,.405)]
        lathe(profile if not lod else profile[::2],clay)
        cover=[(.169,.351),(.161,.369),(.139,.396),(.14,.408),(.15,.424),(.147,.439),(.137,.447),(.077,.451),(.03,.452)]
        lathe(cover if lod<2 else cover[::2],cloth,[48,26,16][lod],False,True)
        band(.147,.4,.007,wood)
        if not lod:
            band(.149,.41,.005,wood)
            for s in [-1,1]:
                tube([(0,-.145,.405),(.019*s,-.173,.384),(.047*s,-.18,.326),(.037*s,-.176,.294+.024*s)],.006,wood,6)
            tube([(-.016,-.151,.401),(.016,-.151,.401)],.015,wood)
    else:
        body=[(.132,0),(.168,0),(.175,.009),(.174,.026),(.166,.037),(.186,.047),(.224,.097),(.265,.18),(.293,.279),(.30,.359),(.297,.405),(.286,.462),(.257,.51),(.219,.554),(.181,.585),(.173,.601),(.176,.625),(.192,.633),(.195,.644),(.191,.654),(.169,.659)]
        lid=[(.195,.647),(.212,.645),(.22,.651),(.222,.664),(.216,.678),(.194,.691),(.153,.705),(.097,.714),(.054,.715),(.052,.731),(.063,.737),(.062,.748),(.053,.752),(.035,.751)]
        lathe(body if not lod else [body[i] for i in ([1,3,5,7,9,11,13,15,17,19] if lod==1 else [1,5,7,9,11,13,15,19])],clay)
        lathe(lid if not lod else [lid[i] for i in [0,2,4,6,8,9,11,13]],clay)
        if not lod:
            for z,r in [(.476,.281),(.493,.271)]:
                band(r,z,.004,clay)
        for s in [-1,1]:
            tube([(s*.249,-.07,.495),(s*.293,-.07,.512),(s*.314,-.045,.512),(s*.314,.045,.512),(s*.293,.07,.512),(s*.249,.07,.495)],.016,clay)
def chest(box):
    w,h,d=(.62,.38,.46) if box else (.85,.52,.61)
    x=w/2;y=d/2
    # 작은 궤짝은 철물로 모서리를 감싼다. 큰 운송 상자는 세로 고정목과 사선 버팀목을 쓴다.
    edge=.021 if box else .038
    inner=w-2*edge
    if lod==2:
        board((0,0,h/2),(inner,d-2*edge,h-.016))
    else:
        n=3 if box else 4
        for s in [-1,1]:
            for i in range(n):
                z=.02+(i+.5)*(h-.056)/n
                board((0,s*(y-edge-.014),z),(inner,.028,(h-.056)/n-.004))
                board((s*(x-edge-.014),0,z),(.028,d-2*edge-.058,(h-.056)/n-.004))
        board((0,0,h-.055),(inner-.016,d-2*edge-.018,.023),wood)
        board((0,0,.023),(inner,d-2*edge,.038))
        for i in range(5):
            step=(d-2*edge)/5
            board((0,(i-2)*step,h-.021),(inner,step-.003,.034))
    for s in (-1,1):
        if box:
            for t in (-1,1):
                board((s*(x-.029),t*(y-.012),h/2),(.058,.023,h),iron)
                board((s*(x-.011),t*(y-.042),h/2),(.022,.07,h),iron)
            board((0,s*(y-.016),h-.055),(w-.09,.032,.063))
            board((0,s*(y-.016),.035),(w-.09,.032,.057))
            board((s*.177,0,h-.01),(.04,d-.04,.02),iron)
            if lod<2:
                for z in (.28,.345):
                    board((s*.177,-y+.009,z),(.04,.017,.088 if z<.3 else .067),iron)
        else:
            for t in (-1,1):
                board((s*(x-.047),t*(y-.02),h/2),(.092,.04,h))
                board((s*(x-.019),t*(y-.084),h/2),(.038,.088,h))
            for z in [.039,h-.039]:
                board((0,s*(y-.019),z),(w-.184,.038,.078))
                board((s*(x-.019),0,z),(.038,d-.256,.078))
            board((0,s*(y-.021),h/2),(.684,.036,.069),wood,.467*s)
            board((s*.337,0,h-.016),(.088,d-.08,.032))
        if not lod:
            for t in (-1,1):
                for z in [.045,h-.044]:
                    tube([(t*(x-.043),s*(y-.008),z),(t*(x-.043),s*(y+.003),z)],.009,iron,7)
    if box:
        board((0,-y+.005,h-.109),(.071,.015,.142),iron)
        tube([(0,-y,.258),(0,-y-.024,.258)],.014)
        if lod<2:
            tube([(.034*cos(a),-y-.022,.224+.036*sin(a)) for a in [i*tau/14 for i in range(15)]],.006)
    elif lod<2:
        for s in (-1,1):
            tube([(s*(x-.039),-.094,.313),(s*(x-.009),-.098,.277),(s*(x-.004),-.062,.231),(s*(x-.004),.062,.231),(s*(x-.009),.098,.277),(s*(x-.039),.094,.313)],.012,cloth)
def stool():
    for s in (-1,1):
        for t in (-1,1):
            a=V((s*.176,t*.121,0))
            b=V((s*.141,t*.092,.394))
            tube([a.lerp(b,f) for f in [0,.023,.25,.29,.85,1]],[.026,.031,.027,.031,.035,.029],wood,[9,6,5][lod])
            if not lod:
                tube([(s*.141,t*.092,.411),(s*.141,t*.092,.421)],.015,clay)
        board((0,s*.098,.341),(.31,.04,.067))
        board((s*.144,0,.342),(.038,.20,.065))
        if lod<2:
            tube([(-.167,s*.113,.128),(.167,s*.113,.128)],.017,wood)
            tube([(s*.163,-.113,.155),(s*.163,.113,.155)],.015,wood)
    for i in range(3):
        board((0,(i-1)*.114,.396),(.44,.112,.048),bevel=.011)

def run(group,texture,specs,levels):
    global lod,verts,faces,smooths,uv
    mat=bpy.data.materials.new(texture)
    mat.use_nodes=True
    tx=mat.node_tree.nodes.new('ShaderNodeTexImage')
    tx.image=bpy.data.images.load(str(base/('Workshop.png' if texture=='Workshop' else '../Wharf.png')))
    owned.extend([tx.image,mat])
    bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    mat.node_tree.links.new(tx.outputs[0],bs.inputs['Base Color'])
    bs.inputs['Roughness'].default_value=.59
    for key,fn in specs.items():
        for lod in range(levels):
            verts,faces,smooths,uv=[],[],[],[]
            fn()
            if key=='Crate':
                mx=max(abs(p[0]) for p in verts)
                my=max(abs(p[1]) for p in verts)
                verts=[(x*.425/mx,y*.305/my,z) for x,y,z in verts]
            low=min(p[2] for p in verts)
            verts=[(x,y,z-low) for x,y,z in verts]
            name=f'{key}_LOD{lod}'
            me=bpy.data.meshes.new(name)
            owned.append(me)
            me.from_pydata(verts,[],faces)
            assert not me.validate(),name
            for p,s in zip(me.polygons,smooths):p.use_smooth=s
            assert len(me.loops)==len(uv)
            for lp,coord in zip(me.uv_layers.new().data,uv):lp.uv=coord
            bm=bmesh.new()
            bm.from_mesh(me)
            assert all(e.is_contiguous and e.is_manifold for e in bm.edges),name
            assert bm.calc_volume(signed=True)>0,name
            bm.free()
            me.materials.append(mat)
            ob=bpy.data.objects.new(name,me)
            models[key,lod]=ob
            sc.collection.objects.link(ob)
            bpy.context.view_layer.update()
            ob.select_set(True)
            audit[name]=dict(tris=len(me.loop_triangles),size=[round(v,4) for v in ob.dimensions])
    assert bpy.ops.export_scene.fbx(filepath=str(base/(group+'.fbx')),use_selection=True,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='RELATIVE',use_tspace=False)=={'FINISHED'}
    (base/(group+'.json')).write_text(json.dumps(audit,indent=2))
    sc.render.engine='CYCLES'
    sc.cycles.samples=3
    sc.cycles.use_denoising=True
    sc.render.resolution_x=1120
    sc.render.resolution_y=660
    sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('Workshop Sky')
    owned.append(sc.world)
    sc.world.color=(.5,.55,.61)
    def link(data,pos):
        ob=bpy.data.objects.new(data.name,data)
        sc.collection.objects.link(ob)
        owned.append(data)
        ob.location=pos
        return ob
    cam=link(bpy.data.cameras.new('Review Camera'),(.05,-6,3.7))
    cam.rotation_euler=(V((0,0,.32))-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=3.8 if levels==3 else 2.16
    sc.camera=cam
    light=link(bpy.data.lights.new('Review Key','AREA'),(-2,-3,4))
    light.rotation_euler=(V((0,0,.4))-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=490
    light.data.size=3
    for level in range(levels):
        for (key,i),ob in models.items():
            idx=list(specs).index(key)
            ob.hide_render=i!=level
            ob.rotation_euler.z=-.42
            ob.location=([(-1.27,.74,0),(-.49,.74,0),(.38,.74,0),(1.19,.74,0),(-1.04,-.72,0),(.09,-.72,0),(1.13,-.72,0)] if levels==3 else [(-.49,0,0),(.46,0,0)])[idx]
        sc.render.filepath=str(base/f'{group}{level}.png')
        bpy.ops.render.render(write_still=True,scene=sc.name)
def execute(*args):
    try:
        bpy.context.window.scene=sc
        run(*args)
    finally:
        bpy.context.window.scene=old
        bpy.data.batch_remove(ids=[*list(sc.objects),sc,*owned])
if __name__!='stone':
    execute('Workshop','Workshop',dict(Barrel=lambda:keg(False),Bucket=lambda:keg(True),Jar=lambda:pottery(False),SmallJar=lambda:pottery(True),Crate=lambda:chest(False),Box=lambda:chest(True),Stool=stool),3)
