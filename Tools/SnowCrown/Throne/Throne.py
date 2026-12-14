"""설산 왕좌 제작. Blender MCP에서 runpy.run_path(..., run_name='__main__') 실행."""
from pathlib import Path
from math import pi,sin,cos,sqrt,exp,radians,hypot
from mathutils import Vector
import bpy,bmesh
ROOT=Path(__file__).resolve().parent
palette=dict(Gold='e7aa48',Ivory='edf4ff',Ice='5cd6ff',Slate='273551',Velvet='8b1337',Wood='44232c')
V,F,M,S,U=[],[],[],[],[]
TAU=2*pi

def face(m,ids,smooth=True,uv=None):
    F.append(ids)
    M.append(list(palette).index(m))
    S.append(smooth)
    U.append(uv)

def loft(m,rows,smooth=True):
    n=len(rows[0])
    a=len(V)
    for row in rows:
        assert len(row)==n
        V.extend(row)
    face(m,list(range(a,a+n))[::-1],False)
    # 저마다 부재의 길이와 둘레를 따라 텍스처를 펼친다.
    ref=max(rows,key=lambda row:sum((Vector(p)-Vector(row[i-1])).length for i,p in enumerate(row)))
    u=[0.]
    for i,p in enumerate(ref):
        u.append(u[-1]+(Vector(ref[(i+1)%n])-Vector(p)).length)
    v=0
    for j in range(len(rows)-1):
        v1=v+sum((Vector(q)-Vector(p)).length for p,q in zip(rows[j],rows[j+1]))/n
        for i in range(n):
            b=a+j*n+i
            c=a+j*n+(i+1)%n
            face(m,[b,c,c+n,b+n],smooth,[(u[i],v),(u[i+1],v),(u[i+1],v1),(u[i],v1)])
        v=v1
    face(m,list(range(len(V)-n,len(V))),False)

def ring(w,d,r,n=5):
    r=min(w*.48,d*.48,r)
    return [(i*(w*.5-r)+r*cos(t),j*(d*.5-r)+r*sin(t))
            for k,(i,j) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)])
            for t in [(k+q/n)*pi/2 for q in range(n+1)]]

def slab(m,x,y,w,d,profile,r=.07,n=5):
    loft(m,[[(x+a,y+b,h) for a,b in ring(w-offset*2,d-offset*2,r-offset*.45,n)] for h,offset in profile])

def lathe(m,x,y,profile,n=16,smooth=True):
    loft(m,[[(x+r*cos(i*TAU/n),y+r*sin(i*TAU/n),h) for i in range(n)] for h,r in profile],smooth)

def path(m,points,r,n=8,plane='xz',radii=None):
    rows=[]
    for i,p in enumerate(points):
        t=(Vector(points[min(len(points)-1,i+1)])-Vector(points[max(0,i-1)])).normalized()
        b=Vector((0,1,0) if plane=='xz' else (1,0,0))
        u=t.cross(b).normalized()
        v=u.cross(t).normalized()
        radius=radii[i] if radii else r
        rows.append([Vector(p)+(u*cos(j*TAU/n)+v*sin(j*TAU/n))*radius for j in range(n)])
    loft(m,rows)

def jewel(m,x,y,z,w,h,t,n=10,faceted=False):
    loft(m,[[(x+w*r*cos(i*TAU/n),y+q*t,z+h*r*sin(i*TAU/n)) for i in range(n)]
         for q,r in [(-.64,.68),(-.33,.98),(.07,1),(.74,.7),(.98,.31)]],not faceted)

def bezier(p0,p1,p2,p3,n=14):
    return [tuple((1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t*t*c+t**3*d for a,b,c,d in zip(p0,p1,p2,p3)) for t in [i/n for i in range(n+1)]]

def star(x,y,z,r):
    for i in range(8):
        a=i*pi/4
        d=r*(1 if not i%2 else .68)
        p=[(x+cos(a)*q-sin(a)*b,y+t,z+sin(a)*q+cos(a)*b)
           for q,b,t in [(r*.1,0,0),(r*.3,r*.129,0),(d,0,0),(r*.3,-r*.129,0)]]
        loft('Gold',[p,[(x+(a-x)*.86,b+r*.052,z+(c-z)*.86) for a,b,c in p],
                     [(x+(a-x)*.53,b+r*.2,z+(c-z)*.53) for a,b,c in p]],False)
    jewel('Gold',x,y+r*.102,z,r*.267,r*.294,r*.107)
    jewel('Ice',x,y+r*.186,z,r*.19,r*.254,r*.17,8,True)

def base():
    slab('Slate',0,0,1.024,.852,[(0,.01),(.012,0),(.059,0),(.08,.015),(.094,.033)])
    slab('Gold',0,0,1.016,.844,[(.063,.009),(.07,0),(.083,0),(.101,.021)])
    slab('Wood',0,0,.948,.784,[(.094,.017),(.112,0),(.143,.016),(.18,.035),(.322,.035),(.36,.007),(.382,0)])
    for z,w,d in [(.144,.92,.765),(.315,.904,.74)]:
        slab('Gold',0,0,w,d,[(z-.007,.007),(z,0),(z+.008,.007)])
    slab('Slate',0,0,1.018,.848,[(.352,.045),(.381,.006),(.407,0),(.444,.021)])
    slab('Gold',0,0,1.044,.872,[(.399,.013),(.411,0),(.436,0),(.452,.018)])
    slab('Velvet',0,.042,.839,.733,[(.436,.045),(.45,.009),(.483,0),(.535,0),(.576,.012),(.601,.045),(.615,.096),(.618,.154)],.106,8)
    slab('Gold',0,.042,.846,.74,[(.497,.006),(.502,0),(.511,.006)],.106,7)
    for s in (-1,1):
        for f in (-1,1):
            x,y=s*.409,f*.334
            lathe('Gold',x,y,[(.092,.068),(.112,.072),(.128,.069),(.142,.052),(.314,.051),(.34,.073),(.37,.074)])
            lathe('Ivory',x,y,[(.148,.049),(.172,.056),(.274,.056),(.311,.049)])
        for j in range(3):
            x=s*(.127+j*.091)
            jewel('Gold',x,.358,.232,.036,.045,.012,4,True)
            jewel('Ice',x,.366,.232,.026,.034,.011,4,True)
    jewel('Slate',0,.357,.231,.089,.084,.015,12)
    star(0,.368,.231,.101)


def back():
    # 좌석과 닿는 허리는 조금 앞으로, 머리 쪽은 뒤로 기댄다.
    def shape(u,v):
        h=1.09+.256*(1-abs(u)**1.65)**1.35
        z=.564+h*v
        x=u*(.338+.019*cos(v*TAU))
        y=-.22-.043*v-.021*(1-u*u)
        return x,y,z
    def pad(u,v):
        x,y,z=shape(u,v)
        a=(u*2+v*4)
        b=(u*2-v*4)
        loftiness=abs(sin(pi*a)*sin(pi*b))
        rise=.047*(loftiness+.002)**.47*min(1.,(1-abs(u))*8,(1-v)*17)
        return x,y+.013+rise,z
    # 패딩을 닫힌 곡면으로 만든다
    n,m=64,80
    start=len(V)
    for j in range(m+1):
        for i in range(n+1):V.append(pad(2*i/n-1,j/m))
    for j in range(m):
        for i in range(n):
            a=start+j*(n+1)+i
            f=[a,a+1,a+n+2,a+n+1]
            face('Velvet',f,True,[(V[k][0],V[k][2]) for k in f])
    rim=[start+i for i in range(n)]+[start+j*(n+1)+n for j in range(m)]+[start+m*(n+1)+n-i for i in range(n)]+[start+(m-j)*(n+1) for j in range(m)]
    a=len(V)
    for k in rim:
        x,y,z=V[k]
        V.append((x,-.34,z))
    for i,k in enumerate(rim):
        q=(i+1)%len(rim)
        face('Velvet',[k,rim[q],a+q,a+i],False)
    V.append((0,-.34,1.1))
    for i in range(len(rim)):
        face('Velvet',[a+i,a+(i+1)%len(rim),len(V)-1],False)
    for j in range(1,8):
        for i in range(-3,4):
            if (i+j)%2:continue
            x,y,z=pad(i/4,j/8)
            jewel('Gold',x,y+.002,z,.015,.015,.015,10)
    # 등판과 테두리를 통일된 곡선으로 연결한다.
    for mtl,off,depth,thick,base in [('Wood',.094,.136,.115,-.362),('Slate',.068,.105,.066,-.321),('Gold',.049,.042,.024,-.295)]:
        rows=[]
        for i in range(39):
            u=i/19-1
            x,y,z=shape(u,1)
            rows.append([(x+u*off,base+b,.43+q*(z+depth-.43)) for b,q in [(-thick/2,0),(thick/2,0),(thick/2,1),(-thick/2,1)]])
        loft(mtl,rows,False)
    for s in (-1,1):
        e=[shape(s,j/28) for j in range(29)]
        for off,t,mtl in [(0,.015,'Gold'),(.033,.009,'Ivory')]:
            path(mtl,[(a+s*off,b+.032,c) for a,b,c in e],t,10)
        jewel('Gold',s*.369,-.226,1.666,.039,.042,.023,12)
        jewel('Ice',s*.369,-.205,1.666,.022,.025,.016,8,True)
        path('Wood',[(a+s*.02,b+.007,c) for a,b,c in e],.027,8)
        for j in range(1,20):
            x,y,z=shape(s,j/20)
            jewel('Gold',x+s*.018,y+.037,z,.006,.007,.006,7)
    for off,t,mtl in [(0,.018,'Gold'),(.032,.009,'Ivory'),(.113,.024,'Gold'),(.145,.009,'Ivory')]:
        e=[shape(i/24,1) for i in range(-24,25)]
        path(mtl,[(x*(1+off),y+.031,z+off) for x,y,z in e],t,10)
    jewel('Slate',0,-.268,1.969,.091,.09,.068,16)
    star(0,-.206,1.971,.102)
    # 프레임 앞 은하 문장
    jewel('Wood',0,-.226,1.46,.155,.189,.083,4,True)
    jewel('Slate',0,-.173,1.46,.146,.178,.019,4,True)
    y=-.148
    z=1.46
    for a in (.132,.154):
        path('Gold',[(a*sin(i*pi/2),y,z+a*1.24*cos(i*pi/2)) for i in range(5)],.005,7)
    star(0,y+.008,z,.137)
    for j in range(6):
        a=j*pi/3
        jewel('Gold',.066*cos(a),-.428,1.28+.066*sin(a),.019,.019,.009)
    for s in (-1,1):
        for gap in (.116,.132):
            p=[(.0,-.43,1.55),(s*gap,-.43,1.28),(.0,-.43,1.01)]
            path('Gold',p,.006)
        # 하얀 부벽과 얼음 봉우리
        x=.446*s
        lathe('Slate',x,-.307,[(.41,.064),(.472,.072),(.99,.06),(1.41,.056),(1.735,.074),(1.802,.06)],16)
        for z in (.527,.978,1.753):
            lathe('Gold',x,-.307,[(z-.028,.068),(z-.015,.081),(z+.012,.081),(z+.024,.065)])
        buttress=bezier((x,-.23,.786),(.374*s,-.19,1.414),(.546*s,-.245,1.574),(.437*s,-.252,1.857),25)
        path('Ivory',buttress,0,12,radii=[.024+.028*sin(pi*t/25) for t in range(26)])
        path('Gold',[(a,b-.007+.024+.028*sin(pi*t/25),c) for t,(a,b,c) in enumerate(buttress)],.011,9)
        lathe('Gold',x,-.307,[(1.8,.058),(1.842,.046),(1.868,.061),(1.882,.065)])
        lathe('Ice',x,-.307,[(1.866,.045),(1.917,.058),(2.048,.006)],8,False)
        for d in (-1,1):
            path('Gold',bezier((x+d*.042,-.307,1.861),(x+d*.098,-.307,1.905),(x+d*.042,-.307,1.924),(x+d*.031,-.307,1.981),8),.009)
        # 왕관 윗선
        edge=bezier((x,-.275,1.725),(.218*s,-.214,1.871),(.241*s,-.226,1.982),(0,-.26,2.07),20)
        path('Ivory',edge,.025,12)
        path('Gold',[(a,b+.021,c+.013) for a,b,c in edge],.008)
    jewel('Gold',0,-.263,2.073,.044,.057,.031,12)
    jewel('Ice',0,-.239,2.073,.033,.048,.029,8,True)

def arms():
    for s in (-1,1):
        x=.449*s
        y=.328
        lathe('Slate',x,y,[(.43,.061),(.484,.068),(.545,.054),(.718,.037),(.799,.052),(.847,.064)],20)
        for z in (.518,.794):
            lathe('Gold',x,y,[(z-.025,.055),(z-.013,.065),(z+.009,.065),(z+.021,.053)],20)
        for i in range(8):
            a=i*pi/4
            path('Gold',[(x+d*sin(a),y+d*cos(a),z) for d,z in [(.052,.535),(.039,.681),(.036,.722),(.051,.792)]],.004,6)
        # 안쪽 받침을 타고 흐르는 곡선
        spring=bezier((x,.318,.556),(x,.219,.697),(x,-.046,.519),(x,-.295,.887),19)
        path('Ivory',spring,.021,10,'yz')
        path('Gold',[(a+s*.016,b,c) for a,b,c in spring],.008,8,'yz')
        curve=bezier((x,.369,.874),(x,.149,.947),(x,-.199,.818),(x,-.304,1.048),25)
        path('Gold',curve,.067,16,'yz')
        path('Velvet',[(a,b,c+.034) for a,b,c in curve],.057,16,'yz')
        for side in (-1,1):
            path('Ivory',[(a+side*.057,b,c-.026) for a,b,c in curve],.009,8,'yz')
        jewel('Gold',x,.369,.879,.076,.087,.055,20)
        jewel('Slate',x,.398,.879,.058,.068,.036,20)
        star(x,.433,.879,.051)
        jewel('Gold',x,.364,.894,.075,.082,.033,24)



def material(key):
    m=bpy.data.materials.new('Throne_'+key)
    tree=m.node_tree
    if not tree:
        m.use_nodes=True
        tree=m.node_tree
    nodes=tree.nodes
    bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    texroot=ROOT.parent/'Textures'
    prefix='Stone' if key in ('Slate','Ivory') else key
    def texture(p,x,y,raw=True):
        node=nodes.new('ShaderNodeTexImage')
        node.image=bpy.data.images.load(str(p),check_existing=False)
        if raw:node.image.colorspace_settings.name='Non-Color'
        node.location=(x,y)
        return node.outputs[0]
    m.diffuse_color=tuple((int(palette[key][i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Metallic'].default_value=.64 if key=='Gold' else .035
    bs.inputs['Roughness'].default_value={'Gold':.28,'Velvet':.71,'Ice':.19}.get(key,.41)
    if key=='Velvet':bs.inputs['Sheen Weight'].default_value=.22
    if key in ('Ivory','Ice'):
        tree.links.new(texture(texroot/(key+'.png'),-650,350,False),bs.inputs['Base Color'])
    normal=nodes.new('ShaderNodeNormalMap')
    normal.location=(-690,0)
    normal.inputs['Strength'].default_value=.51
    bump=nodes.new('ShaderNodeBump')
    bump.location=(-380,-200)
    bump.inputs['Strength'].default_value=.29
    bump.inputs['Distance'].default_value=.002
    tree.links.new(texture(texroot/'Relief'/(prefix+'Normal.png'),-1070,0),normal.inputs['Color'])
    tree.links.new(texture(texroot/'Relief'/(prefix+'Height.png'),-1070,-320),bump.inputs['Height'])
    tree.links.new(normal.outputs[0],bump.inputs['Normal'])
    tree.links.new(bump.outputs[0],bs.inputs['Normal'])
    return m

def build(scene):
    base()
    back()
    arms()
    mesh=bpy.data.meshes.new('Throne')
    mesh.from_pydata([(-x,10.625-y,6.302+z) for x,y,z in V],[],F)
    mesh.update()
    for key in palette:mesh.materials.append(material(key))
    layer=mesh.uv_layers.new(name='RoyalSurface')
    for f in mesh.polygons:
        f.material_index=M[f.index]
        f.use_smooth=S[f.index]
        unit=[1,2,4,2,1,2][f.material_index]
        a=max(range(3),key=lambda i:abs(f.normal[i]))
        axes=[(1,2),(0,2),(0,1)][a]
        for j,li in enumerate(f.loop_indices):
            uv=U[f.index]
            p=V[mesh.loops[li].vertex_index]
            u,v=uv[j] if uv else (p[axes[0]],p[axes[1]])
            layer.data[li].uv=(u/unit,v/unit)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    assert all(f.calc_area()>1e-11 for f in bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    ob=bpy.data.objects.new('Throne',mesh)
    scene.collection.objects.link(ob)
    bpy.context.view_layer.update()
    return ob

def review(scene):
    scene.world=bpy.data.worlds.new('ThroneReviewSky')
    scene.world.color=(.16,.205,.281)
    for pos,power,color,size in [((1.33,-2.25,2.68),132,(1,.86,.71),2.3),((-1.8,-.9,1.37),65,(.69,.84,1),1.65),((.8,1.13,2.83),178,(.81,.93,1),1.57)]:
        light=bpy.data.lights.new('RoyalSoftbox','AREA')
        light.energy=power
        light.color=color
        light.size=size
        ob=bpy.data.objects.new('RoyalSoftbox',light)
        scene.collection.objects.link(ob)
        ob.location=Vector((0,10.625,6.302))+Vector(pos)
        ob.rotation_euler=(ob.location-Vector((0,10.625,7.42))).to_track_quat('Z','Y').to_euler()
    cam=bpy.data.objects.new('ThroneCam',bpy.data.cameras.new('ThroneCam'))
    scene.collection.objects.link(cam)
    scene.camera=cam
    scene.render.engine='CYCLES'
    scene.cycles.samples=6
    scene.cycles.max_bounces=2
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    cam.data.lens=55
    for name,eye,target,w,h in [
        ('Throne',(1.51,-3.55,1.79),(0,0,1.07),760,1024),
        ('Stitch',(-.54,-1.59,1.67),(0,.193,1.438),960,866),
        ('Seat',(.74,-1.66,1.25),(0,0,.634),920,768),
        ('Front',(0,-3.85,1.23),(0,0,1.063),731,940)]:
        cam.location=Vector((0,10.625,6.302))+Vector(eye)
        cam.rotation_euler=(Vector(target)-Vector(eye)).to_track_quat('-Z','Y').to_euler()
        scene.render.resolution_x=w
        scene.render.resolution_y=h
        scene.render.filepath=str(ROOT/(name+'.png'))
        bpy.ops.render.render(write_still=True,scene=scene.name)

def run():
    old=bpy.context.window.scene
    scene=bpy.data.scenes.new('SnowCrownThrone')
    before=set(bpy.data.materials)
    images=set(bpy.data.images)
    try:
        bpy.context.window.scene=scene
        ob=build(scene)
        import runpy
        export=runpy.run_path(str(ROOT.parent/'Village'/'build.py'))['export']
        export.__globals__['ROOT']=ROOT
        export('Throne',ob)
        review(scene)
        return dict(tris=len(ob.data.polygons),dims=list(ob.dimensions),slots=[m.name for m in ob.data.materials])
    finally:
        bpy.context.window.scene=old
        sky=scene.world
        for ob in list(scene.objects):
            data=ob.data
            bpy.data.objects.remove(ob,do_unlink=True)
            if not data.users:bpy.data.batch_remove(ids=[data])
        bpy.data.scenes.remove(scene)
        if sky and not sky.users:bpy.data.worlds.remove(sky)
        for m in set(bpy.data.materials)-before:
            if not m.users:bpy.data.materials.remove(m)
        for im in set(bpy.data.images)-images:
            if not im.users and im.source=='FILE':bpy.data.images.remove(im)
if __name__=='__main__':report=run()



