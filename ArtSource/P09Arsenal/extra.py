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
    name=['GreatSword_03','DualAxe_04'][k]
    trim=[0,5][k]
    core=[5,8][k]
    def jewel(x,z,w,h,depth):
        for side in (-1,1):
            blade([(z-h,x,1,1),(z,x,w,16),(z+h,x,1,1)],trim,2,trim,side*depth)
            blade([(z-h*.57,x,1,1),(z,x,w*.59,10),(z+h*.64,x,1,1)],trim,core,8 if trim!=3 else 3,side*(depth+13))
    if not k:
        pole(2,[(-619,33),(55,35),(147,43)])
        pole(1,[(-700,6),(-647,51),(-612,46),(-578,34)])
        for z in [-605,68,101]:rim(z,44,0,9)
        for z in range(-530,43,84):rim(z,36,1,6)
        blade([(145,0,84,38),(280,0,135,37),(351,0,112,35),(430,0,118,34),(1230,0,102,26),(1380,0,109,24),(1660,0,2,2)],0,2,1)
        for s in (-1,1):
            blade([(54,s*208,2,2),(117,s*143,70,24),(166,s*99,116,32),(212,s*82,75,33),(328,s*99,4,4)],0,1,2)
            blade([(114,s*56,12,12),(173,s*89,38,39),(273,s*88,24,26),(391,s*65,1,1)],1,2,0)
            blade([(268,0,2,2),(372,0,19,9),(886,0,2,2)],1,5,1,s*27)
        jewel(0,204,66,129,37)
    else:
        mid=644
        pole(2,[(-360,18),(501,18),(644,24)])
        pole(7,[(-341,19),(146,19)])
        pole(1,[(-393,2),(-361,29),(-334,19)])
        for z in [-333,141,519,546]:rim(z,24,5,6)
        pole(2,[(523,20),(584,35),(701,34),(725,21)])
        for s in (-1,1):
            def axe(rows,e,b,c):
                blade([(mid+z,s*(a+b1)/2,(b1-a)/2,d) for z,a,b1,d in rows],e,b,c)
            axe([(-228,152,155,2),(-142,144,217,14),(-86,111,238,22),(-33,7,252,26),(36,4,255,26),(95,101,237,23),(161,139,205,16),(204,151,154,2)],0,1,5)
            axe([(-104,119,122,2),(-39,27,152,29),(0,7,164,32),(47,38,145,28),(104,115,118,2)],5,2,5)
        blade([(682,0,24,18),(719,0,37,21),(859,0,2,2)],0,5,1)
        jewel(0,644,44,103,31)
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
        o.location.x=[-1.39,-.85,-.34,.18,.75,1.36][i]
        o.location.z=[-.934,-.48,-.48,-.194,-.233,-.233][i]
    for label,deg in [('Compare',0),('CompareAngle',53)]:
        cam.location=(0,-4,0)
        cam.data.ortho_scale=3.46
        scene.render.resolution_x,scene.render.resolution_y=(1300,970)
        for o in objs:o.rotation_euler.z=math.radians(deg)
        scene.render.filepath=str(root/(label+'.png'))
        bpy.ops.render.render(write_still=True,scene=scene.name)
def run():
    mat=surface()
    objs=[weapon(k,mat) for k in range(2)]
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
        stats.append((ob.name.split(".")[0],list(ob.dimensions),len(mesh.loop_triangles)))
        assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(root/(ob.name.split('.')[0]+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,path_mode='STRIP')
        ob.select_set(False)
    (root/'extra_metrics.json').write_text(json.dumps(stats,indent=2))
    others=[]
    for ref in ['GreatSword_02','GreatSword_04','DualAxe_03','DualAxe_05']:
        bpy.ops.import_scene.fbx(filepath=str(root/(ref+'.fbx')),use_image_search=False)
        ob=bpy.context.selected_objects[0]
        ob.data.materials[0]=mat
        others.append(ob)
    render([others[0],objs[0],others[1],others[2],objs[1],others[3]])
    return stats
old=bpy.context.window.scene
scene=bpy.data.scenes.new('P09_Extra_Studio')
try:
    bpy.context.window.scene=scene
    stats=run()
finally:
    bpy.context.window.scene=old

