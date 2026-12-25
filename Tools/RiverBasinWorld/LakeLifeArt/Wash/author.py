"""호수 마을 빨랫줄. 원본 장면을 건드리지 않고 별도 장면에서 내보낸다."""
import bpy,bmesh
from pathlib import Path
from math import sin,cos,pi,tau
from mathutils import Vector as V
base=Path(__file__).parent
root=base.parents[3]
old=bpy.context.window.scene
sc=bpy.data.scenes.new('Wash Review')
slots=['LakeOak','StonegateTown_FlaxLinen','StonegateTown_IndigoLinen']
mats=[]
owned=[]
objects=[]
audit=[]
def face(idx,uv,m):
    faces.append(idx)
    mapping.extend(uv)
    ids.append(m)
def tube(pts,r,n,m):
    u=V((0,1,0))
    pts=list(map(V,pts))
    start=len(verts)
    d=0
    for j,p in enumerate(pts):
        t=(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        u=(u-u.dot(t)*t).normalized()
        v=t.cross(u)
        prev=d
        if j:d+=(p-pts[j-1]).length
        k=len(verts)
        for i in range(n):
            a=tau*i/n
            verts.append(p+(u*cos(a)+v*sin(a))*(r[j] if isinstance(r,list) else r))
            if j:
                h=(i+1)%n
                face([k+i-n,k+h-n,k+h,k+i],[(i/n,prev),(1/n+i/n,prev),(1/n+i/n,d),(i/n,d)],m)
    for k,order in [(start,list(reversed(range(n)))),(len(verts)-n,list(range(n)))]:
        face([k+i for i in order],[(.5+.15*cos(tau*i/n),.5+.15*sin(tau*i/n)) for i in order],m)
def height(x):
    return 1.438+.155*(x/1.23)**2-.014*x
def build(lod):
    for side in (-1,1):
        x=side*1.23
        h=height(x)
        tube([(x,0,0),(x,0,.09),(x,0,h+.083),(x,0,h+.098)],[.059,.06,.05,.044],9 if not lod else 6,0)
        for offset in ([-.037,-.011,.015] if not lod else [-.025]):
            tube([(x,0,h+offset),(x,0,h+offset+(.025 if not lod else .058))],.069,9 if not lod else 6,1)
        if not lod:tube([(x,0,h),(x+side*.061,-.029,h-.037),(x+side*.061,-.068,h-.145)],.009,5,1)
    steps=26 if not lod else 12
    tube([(x,0,height(x)) for x in [(i/steps*2-1)*1.23 for i in range(steps+1)]],.011,6 if not lod else 4,1)
    # 양 면에 서로 다른 주름과 바람을 주고 어깨와 밑단을 잇는다.
    for cx,w,length,kind in [(-.818,.51,.82,0),(.1,1.18,.565,1),(.925,.346,.395,2)]:
        def point(s,t,sign):
            x=cx+w*.5*s
            if kind==1:
                if abs(s)<=.4:
                    depth=length*t
                    x+=s*.049*t*t
                else:
                    depth=length*min(t,.51)*(1-.22*((abs(s)-.4)/.6)**2)
                wave=sin(s*15+t*.91)*.021+sin(7*s-t)*.018
            else:
                depth=length*t
                wave=.024*sin(8*s+3*t)+.011*cos(14*s-2*t)
                x+=.025*t*sin(2*t+kind)
            wave*=.1+t
            z=height(x)+.017-depth+.028*t*sin(4*s+kind)+.02*s*s*t
            y=wave+.078*depth**2+sign*(.017-.008*t+.011*t*sin(6*s)**2)
            return V((x,y,z))
        nx=20 if kind==1 else 12
        if lod:nx=10 if kind==1 else 6
        rows=[0,.08,.24,.38,.51,.67,.81,.94,1] if not lod else [0,.26,.51,.82,1]
        if kind==0 and not lod: rows=[0,.1,.26,.45,.62,.8,.861,.882,.9,.919,1]
        pair={}
        edges={}
        for j,t in enumerate(rows):
            for i in range(nx+1):
                s=i*2/nx-1
                if kind==1 and abs(s)>.401 and t>.51:continue
                k=len(verts)
                pair[i,j]=k
                for sign in (-1,1):verts.append(point(s,t,sign))
                if i and j and (i-1,j) in pair:
                    q=[pair[i-1,j-1],pair[i,j-1],k,pair[i-1,j]]
                    m=2 if kind==1 or (kind==0 and not lod and t in (.882,.919)) else 1
                    for side in [0,1]:
                        a=[v+side for v in (q if side else q[::-1])]
                        face(a,[(verts[v].x,verts[v].z) for v in a],m)
                    for a,b in zip(q,q[1:]+q[:1]):
                        if (b,a) in edges: del edges[b,a]
                        else: edges[a,b]=m
        for (a,b),m in edges.items():
            d=(verts[a]-verts[b]).length
            face([a,b,b+1,a+1],[(0,0),(d,0),(d,.05),(0,.05)],m)
        if kind==1:
            # 동정과 옷고름
            for start,end,t0,t1,r in [(-.168,.02,0,.276,.022),(.16,-.197,0,.475,.024),(-.197,-.29,.475,1.09,.014),(-.197,-.145,.475,.92,.012)]:
                steps=7 if not lod else 3
                pts=[]
                for i in range(steps+1):
                    f=i/steps
                    p=point(start+(end-start)*f,t0+f*(t1-t0),-1)
                    p.y-=r*.75
                    pts.append(p)
                tube(pts,r,5 if not lod else 3,1)

try:
    bpy.context.window.scene=sc
    for name,color in zip(slots,[(.29,.133,.042,1),(.85,.74,.52,1),(.097,.19,.31,1)]):
        m=bpy.data.materials.new(name)
        m.diffuse_color=color
        m.use_nodes=True
        bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        bs.inputs['Base Color'].default_value=color
        bs.inputs['Roughness'].default_value=.86
        mats.append(m)
    for lod in [0,1]:
        faces,verts,mapping,ids=[],[],[],[]
        build(lod)
        mesh=bpy.data.meshes.new(f'WashLine_LOD{lod}')
        owned.append(mesh)
        mesh.from_pydata(verts,[],faces)
        assert not mesh.validate()
        for m in mats:mesh.materials.append(m)
        for p,i in zip(mesh.polygons,ids):
            p.material_index=i
            p.use_smooth=i!=0 and len(p.vertices)==4
        for loop,uv in zip(mesh.uv_layers.new().data,mapping):loop.uv=uv
        bm=bmesh.new()
        bm.from_mesh(mesh)
        assert all(e.is_contiguous and e.is_manifold for e in bm.edges)
        bm.free()
        ob=bpy.data.objects.new(mesh.name,mesh)
        sc.collection.objects.link(ob)
        objects.append(ob)
        bpy.context.view_layer.update()
        audit.append(dict(name=ob.name,tris=len(mesh.loop_triangles),bounds=[list(map(min,zip(*verts))),list(map(max,zip(*verts)))]))
        ob.select_set(True)
    assert bpy.ops.export_scene.fbx(filepath=str(base/'WashLine.fbx'),use_selection=True,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim=False)=={'FINISHED'}
    sc.render.engine='CYCLES'
    sc.cycles.samples=3
    sc.cycles.use_denoising=True
    sc.render.resolution_x=700
    sc.render.resolution_y=480
    sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('Wash Sky')
    owned.append(sc.world)
    sc.world.color=(.66,.69,.74)
    def link(data,pos):
        ob=bpy.data.objects.new(data.name,data)
        sc.collection.objects.link(ob)
        owned.append(data)
        ob.location=pos
        return ob
    cam=link(bpy.data.cameras.new('Wash Camera'),(0,-4,.9))
    sc.camera=cam
    light=link(bpy.data.lights.new('Wash Key','AREA'),(-3,-3,4))
    light.rotation_euler=(V((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=530
    light.data.size=2.4
    for label,p,lod in [('front',(.65,-4.25,1.6),0),('rear',(-2.65,3.7,1.85),0),('far',(.65,-4.25,1.6),1)]:
        for i,o in enumerate(objects):o.hide_render=i!=lod
        cam.location=p
        light.location=(-3,-3 if p[1]<0 else 3,4)
        light.rotation_euler=(V((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
        cam.rotation_euler=(V((0,0,.88))-cam.location).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(base/(label+'.png'))
        bpy.ops.render.render(write_still=True,scene=sc.name)
finally:
    bpy.context.window.scene=old
    bpy.data.batch_remove(ids=[*list(sc.objects),sc,*owned,*mats])
