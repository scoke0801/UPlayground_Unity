# Blender 5.2 MCP. 원본 폴더에서 실행. 1단위 = 1m.
import bpy, bmesh, math, zlib, struct, json
from pathlib import Path
from math import sin, cos, pi
from mathutils import Vector
root=Path(__file__).parent
# ImageGen 원본의 위에서 아래로 은, 철, 흑철 / 동, 금, 청칠 / 나무, 가죽, 수정
def surface():
    mat=bpy.data.materials.new('P09_Spear')
    mat.use_nodes=True
    nt=mat.node_tree
    bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    for i,s in enumerate(['Albedo','Metallic']):
        tex=nt.nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(root.parent/'P09Spears'/('P09_Spear_'+s+'.png')))
        tex.location=(-740,370-340*i)
        if i:
            tex.image.colorspace_settings.name='Non-Color'
            inv=nt.nodes.new('ShaderNodeMath')
            inv.location=(-320,-160)
            inv.operation='SUBTRACT'
            inv.inputs[0].default_value=1
            nt.links.new(tex.outputs[1],inv.inputs[1])
            nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
        nt.links.new(tex.outputs[0],bs.inputs['Metallic' if i else 'Base Color'])
    return mat
def weapon(k,mat):
    vs=[]; fs=[]; uv=[]
    def face(ids,c,coords):
        fs.append(ids)
        uv.extend([((c%3+.095+.81*u)/3,(2-c//3+.095+.81*v)/3) for u,v in coords])
    def loft(rings,cols):
        n=len(rings[0]); m=len(rings)
        o=len(vs)
        for row in rings: vs.extend([(x*.001,y*.001,z*.001) for x,y,z in row])
        for j in range(m-1):
            for i in range(n):
                a=o+j*n+i; b=o+j*n+(i+1)%n
                u=i/n; w=(i+1)/n
                if len(cols)>1:u,w=.25,.75
                v=j/(m-1); t=(j+1)/(m-1)
                face([a,b,b+n,a+n],cols[i%len(cols)],[(u,v),(w,v),(w,t),(u,t)])
        for j in (0,m-1):
            ix=list(range(n)) if j else list(reversed(range(n)))
            face([o+j*n+i for i in ix],cols[0],[(.5+.45*cos(i*2*pi/n),.5+.45*sin(i*2*pi/n)) for i in ix])
    def pole(c,profile,n=12):
        loft([[(r*cos(i*2*pi/n),r*sin(i*2*pi/n),z) for i in range(n)] for z,r in profile],[c])
    def rim(z,r,c,h=8):
        pole(c,[(z-h,r-3),(z-h*.6,r),(z+h*.6,r),(z+h,r-3)])
    def blade(profile,edge,body,spine,y=0):
        cross=[(1,0),(.68,.52),(.18,.78),(0,1),(-.18,.78),(-.68,.52),(-1,0),(-.68,-.52),(-.18,-.78),(0,-1),(.18,-.78),(.68,-.52)]
        loft([[(x+u*w,y+v*d,z) for u,v in cross] for z,x,w,d in profile],[edge,body,spine,spine,body,edge])
    name=['Bow_05','GreatSword_02','GreatSword_04','GreatSword_05','DualAxe_02','DualAxe_03','DualAxe_05'][k]
    trim=[4,3,0,4,3,0,4][k]
    core=[8,2,5,8,2,5,8][k]
    def jewel(x,z,w,h,depth):
        for side in (-1,1):
            blade([(z-h,x,1,1),(z,x,w,16),(z+h,x,1,1)],trim,2,trim,side*depth)
            blade([(z-h*.57,x,1,1),(z,x,w*.59,10),(z+h*.64,x,1,1)],trim,core,8 if trim!=3 else 3,side*(depth+13))
    if not k:
        pole(2,[(-108,17),(108,17)])
        loft([[(-150+2.4*cos(i*pi/4),2.4*sin(i*pi/4),z) for i in range(8)] for z in [-600,-30,600]],[0])
        for s in [-1,1]:
            rim(97*s,23,4,7)
            def limb(rows,e,b,c):
                blade(sorted((z*s,x,w,d) for z,x,w,d in rows),e,b,c)
            limb([(91,0,15,15),(146,21,31,23),(206,35,29,24),(278,28,21,20),(362,-19,18,16),(430,-84,16,14),(492,-134,13,12),(543,-158,12,11),(601,-150,10,10),(651,-120,3,3)],4,2,5)
            limb([(535,-155,13,13),(581,-156,18,15),(612,-145,16,14),(675,-99,1,1)],4,4,2)
            limb([(114,15,9,7),(166,60,24,15),(210,76,17,12),(295,89,1,1)],4,2,4)
            limb([(175,49,13,9),(220,65,17,11),(315,52,1,1)],4,4,0)
            limb([(145,6,9,8),(216,-5,14,9),(320,-20,1,1)],4,2,4)
            jewel(31,s*185,25,75,21)
    elif k<4:
        lo,guard,hi=[None,(-271,310,2139),(-700,145,1660),(-700,145,1660)][k]
        pole(7 if k==1 else 2,[(lo+68,33),(guard-80,35),(guard,46)])
        pole(trim,[(lo,3),(lo+57,52),(lo+101,40),(lo+119,35)])
        for z in [lo+104,guard-65,guard-33]:rim(z,44,trim,10)
        for z in range(lo+170,guard-100,83):rim(z,36,1 if k==1 else 2,6)
        def sword(rows,e,b,c):
            blade([(guard+z,x,w,d) for z,x,w,d in rows],e,b,c)
        prof=[None,[(0,95),(170,149),(300,105),(1240,121),(1510,96)],[(0,73),(153,95),(278,70),(345,87),(1195,62)],[(0,95),(225,125),(289,83),(384,105),(977,79),(1160,92)]][k]
        blade([(guard+z,0,w,38-z*.014) for z,w in prof]+[(hi,0,2,2)],0,[0,3,1,0][k],core if k!=3 else 4)
        for s in [-1,1]:
            if k==1:
                sword([(-55,233*s,17,18),(12,126*s,124,37),(82,96*s,76,40),(235,157*s,3,3)],3,2,3)
            else:
                a=208 if k==2 else 238
                sword([(-40,33*s,26,25),(26,87*s,83,39),(85,(a-44)*s,44,28),(229,a*s,1,1)],trim,2,trim)
                sword([(12,39*s,22,20),(104,108*s,37,24),(310,147*s,1,1)],0,trim,core)
                if k==3:sword([(-93,188*s,1,1),(-19,133*s,48,31),(37,102*s,49,33),(80,70*s,5,5)],4,4,2)
        jewel(0,guard+67,75,142,36)
    else:
        big=k==6
        lo,mid,hi=(-393,644,859) if big else (-170,423,558)
        pole(6 if k==4 else 2,[(lo+33,18),(mid-143,18),(mid,24)])
        pole(7 if k!=6 else 2,[(lo+52,19),(146,19)])
        pole(trim,[(lo,2),(lo+32,29),(lo+59,19)])
        for z in [lo+60,141,mid-125,mid-98]:rim(z,24,trim,6)
        pole(2,[(mid-121,20),(mid-60,35),(mid+57,34),(mid+81,21)])
        for s in [-1,1]:
            def axe(rows,e,b,c):
                blade([(mid+z,s*(a+b1)/2,(b1-a)/2,d) for z,a,b1,d in rows],e,b,c)
            if k==4:
                axe([(-121,121,124,2),(-56,65,166,15),(-30,7,178,24),(31,9,185,24),(83,74,176,15),(111,149,151,2)],0,3,2)
            elif k==5:
                axe([(-160,106,109,2),(-92,102,159,12),(-42,59,178,19),(-24,7,182,25),(16,6,185,24),(65,93,174,16),(134,130,133,2)],0,1,5)
            else:
                axe([(-218,124,127,2),(-163,138,185,11),(-97,126,228,18),(-57,74,247,24),(-33,4,251,30),(16,5,255,29),(64,90,249,25),(137,159,219,19),(201,167,170,2)],0,4,2)
                axe([(-132,86,89,2),(-29,25,122,29),(27,13,149,30),(149,99,102,2)],4,2,4)
        blade([(mid+38,0,24,18),(mid+75,0,37,21),(hi,0,2,2)],trim,2,trim)
        jewel(0,mid,44 if big else 33,103 if big else 77,31)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vs,[],fs)
    layer=mesh.uv_layers.new(name='UVMap')
    for l,xy in zip(layer.data,uv): l.uv=xy
    assert not mesh.validate()
    bm=bmesh.new();bm.from_mesh(mesh)
    assert all(e.is_contiguous for e in bm.edges)
    assert all(f.calc_area()>1e-9 for f in bm.faces)
    bm.free()
    mesh.materials.append(mat)
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    return obj

def render(objs):
    scene.render.engine='CYCLES'
    scene.cycles.samples=4
    scene.cycles.use_denoising=True
    scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new('Studio')
    scene.world.color=(.21,.24,.3)
    for x,y,z,p in [(-2,-3,3,280),(2,-2,1,130),(.5,2,1,190)]:
        data=bpy.data.lights.new('Softbox','AREA')
        data.energy=p;data.size=2
        ob=bpy.data.objects.new('Softbox',data)
        scene.collection.objects.link(ob)
        ob.location=(x,y,z)
        ob.rotation_euler=(-ob.location).to_track_quat('-Z','Y').to_euler()
    cam=bpy.data.objects.new('Preview',bpy.data.cameras.new('Preview'))
    scene.collection.objects.link(cam);scene.camera=cam
    cam.data.type='ORTHO'
    cam.rotation_euler=(pi/2,0,0)
    for i,o in enumerate(objs):
        o.location.x=[-1.57,-1.04,-.46,.11,.64,1.12,1.67][i]
        o.location.z=[0,-.934,-.48,-.48,-.194,-.194,-.233][i]
    for label,deg in [('Front',0),('Oblique',55),('Back',180)]:
        cam.location=(.09,-4,0)
        cam.data.ortho_scale=4.04
        scene.render.resolution_x,scene.render.resolution_y=(1550,1024)
        for o in objs:o.rotation_euler.z=math.radians(deg)
        scene.render.filepath=str(root/(label+'.png'))
        bpy.ops.render.render(write_still=True,scene=scene.name)
def run():
    mat=surface()
    objs=[weapon(k,mat) for k in range(7)]
    stats=[]
    bpy.context.view_layer.update()
    for ob in objs:
        bpy.context.view_layer.objects.active=ob
        ob.select_set(True)
        mesh=ob.data
        mesh.calc_loop_triangles()
        uvs=mesh.uv_layers.active.data
        for t in mesh.loop_triangles:
            a,b,c=[uvs[l].uv for l in t.loops]
            assert abs((b-a).cross(c-a))>1e-9
        stats.append((ob.name,list(ob.dimensions),len(mesh.loop_triangles)))
        assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(root/(ob.name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,path_mode='STRIP')
        ob.select_set(False)
    (root/'metrics.json').write_text(json.dumps(stats,indent=2))
    render(objs)
    return stats
old=bpy.context.window.scene
scene=bpy.data.scenes.new('P09_Arsenal_Studio')
try:
    bpy.context.window.scene=scene
    stats=run()
finally:
    bpy.context.window.scene=old

