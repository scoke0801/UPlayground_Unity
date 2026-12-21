# Blender 5.2 MCP. 원본 폴더에서 실행. 1단위 = 1m.
import bpy, bmesh, math, zlib, struct, json
from pathlib import Path
from math import sin, cos, pi
from mathutils import Vector
root=Path(__file__).parent
# ImageGen 원본의 위에서 아래로 은, 철, 흑철 / 동, 금, 청칠 / 나무, 가죽, 수정
def chunk(tag,d):
    return struct.pack('>I',len(d))+tag+d+struct.pack('>I',zlib.crc32(tag+d))
def mask():
    rgba=[(185,173),(162,127),(132,99),(180,150),(184,166),(45,155),(0,62),(0,45),(15,210)]
    raw=b''.join((b'\0'+b''.join(bytes([r,r,r,a])*128 for r,a in rgba[j:j+3]))*128 for j in [0,3,6])
    (root/'P09_Spear_Metallic.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',384,384,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b''))
mask()
def surface():
    mat=bpy.data.materials.new('P09_Spear')
    mat.use_nodes=True
    nt=mat.node_tree
    bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    for i,s in enumerate(['Albedo','Metallic']):
        tex=nt.nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(str(root/('P09_Spear_'+s+'.png')))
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
def spear(k,mat):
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
    accent=[1,3,0,5,4][k]
    base=[6,6,2,2,2][k]
    neck=[684,641,620,586,554][k]
    pole(base,[(-930,17),(-570,18),(200,18),(neck,18)])
    pole(2,[(-1000,2),(-934,25),(-910,22),(-868,19)])
    rim(-923,27,accent,11);rim(-870,22,accent,5)
    pole(7 if k<3 else 2,[(-465,19),(-225,19),(15,19),(255,19),(495,19)])
    for z in [-465,495]:
        rim(z,22,accent,7);rim(z+(-17 if z<0 else 17),21,accent,3)
    pole(2,[(neck-109,18),(neck-83,25),(neck-35,23),(neck-12,32),(neck+26,21)])
    rim(neck-84,27,accent,8);rim(neck-64,25,accent,4);rim(neck-13,34,accent,10)
    shapes=[
      [(0,18),(47,48),(92,54),(167,42),(241,24)],
      [(0,16),(19,30),(42,72),(76,59),(129,40),(218,33)],
      [(0,20),(54,34),(92,68),(124,50),(197,34),(244,35)],
      [(0,21),(45,46),(103,36),(134,59),(215,35),(276,30)],
      [(0,19),(60,37),(119,63),(161,40),(212,52),(286,32)]]
    blade([(neck+z,0,w,19-z*.035) for z,w in shapes[k]]+[(1000,0,1,.85)],0,[1,3,1,5,4][k],[2,2,0,8,0][k])
    for side in [-1,1]:
        def wing(rows,e,b,s):
            blade([(neck+z,side*x,w,d) for z,x,w,d in rows],e,b,s)
        if k==1:
            wing([(-36,61,1,1),(24,40,20,9),(52,31,21,10),(77,24,4,3)],3,2,3)
        if k==2:
            wing([(-15,21,6,4),(17,37,22,10),(49,62,12,7),(114,89,1,1)],0,2,5)
        if k>=3:
            wing([(-27,14,9,6),(11,44,28,14),(50,79,23,11),(99,94,13,8),(167,106,1,1)],0,accent,2)
            wing([(-8,19,5,5),(13,60,21,9),(32,95,16,7),(84,128,1,1)],accent,2,accent)
        if k==4:
            wing([(-64,41,1,1),(-12,29,14,8),(35,39,15,10),(90,66,10,6),(152,75,1,1)],4,2,4)
            wing([(-31,22,4,4),(-6,63,16,9),(17,108,14,7),(48,145,1,1)],4,4,0)
        if k>=2:
            blade([(neck-32,0,2,2),(neck+37,0,26,12),(neck+116,0,1,1)],accent,2,2,side*17)
            blade([(neck+4,0,1,1),(neck+38,0,15,9),(neck+79,0,1,1)],0,8,8,side*26)
    name='P09_Spear_%02d'%(k+1)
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
    for i,o in enumerate(objs):o.location.x=(i-2)*.32
    for label,deg in [('Full',0),('Front',0),('Side',74),('Back',195)]:
        full=label=='Full'
        cam.location=(0,-4,0 if full else .74)
        cam.data.ortho_scale=2.2 if full else 1.64
        scene.render.resolution_x,scene.render.resolution_y=(880,1100) if full else (1344,500)
        for o in objs:o.rotation_euler.z=math.radians(deg)
        scene.render.filepath=str(root/(label+'.png'))
        bpy.ops.render.render(write_still=True,scene=scene.name)
def run():
    mat=surface()
    objs=[spear(k,mat) for k in range(5)]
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
scene=bpy.data.scenes.new('P09_Spear_Studio')
try:
    bpy.context.window.scene=scene
    stats=run()
finally:
    bpy.context.window.scene=old

# 내장 ImageGen 알베도 생성 프롬프트
# Create an exact square 3x3 texture atlas of NINE equal square material tiles edge to edge with no gaps, no borders, no text or objects. Hand painted detailed stylized fantasy game flat albedo color texture for UV mapping, delicate painterly irregular brushed strokes, low contrast fine wear, no lighting highlights or shadows. Top row from left to right: pale near-white frosty silver metal, blue grey steel, midnight blue blackened iron. Middle row: warm orange copper metal, bright honey gold metal, saturated cobalt blue enamel. Bottom row: warm walnut wood straight vertical fine grain, dark mahogany leather subtly worn, luminous aqua turquoise crystal with fine marbling. Materials uniform edge to edge in each square. Strict equal 3x3 layout, square image.
