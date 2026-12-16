import bpy, bmesh, json
from collections import Counter
from pathlib import Path
from mathutils import Vector
from math import *
root=base/'ArtSource/Hanbok'
directory=root/'FaceLab'
directory.mkdir(exist_ok=True)
folder=base/'Tools/Art/Hanbok/FaceLab'
def read(fn):
    exec(compile((folder/(fn+'.py')).read_text(encoding='utf8'),fn,'exec'),globals())
if 'ref' not in globals():
    with bpy.data.libraries.load(str(root/'Maehwa.blend')) as (a,b):b.scenes=list(a.scenes)
    ref=b.scenes[0]
orig=next(o for o in ref.objects if o.get('part')=='Face')
def pt(v):return v.x*500,v.y*500,860-v.z*500
def stats(o):
    m=o.data
    bm=bmesh.new();bm.from_mesh(m)
    lengths=sorted(e.calc_length()*1000 for e in bm.edges)
    r=dict(v=len(bm.verts),faces=dict(Counter(len(p.verts) for p in bm.faces)),tri=len(m.loop_triangles),bad=sum(not e.is_manifold for e in bm.edges),winding=sum(not e.is_contiguous for e in bm.edges),poles=sum(len(v.link_edges)!=4 for v in bm.verts),mm=[round(lengths[i],5) for i in (0,len(lengths)//2,-1)],area0=sum(p.calc_area()<1e-13 for p in bm.faces),volume=round(bm.calc_volume(signed=True)*1e6,3))
    bm.free()
    return r
def init(tag):
    global sc,out,cam,sh
    exec((base/'Tools/Art/Hanbok/base.py').read_text(encoding='utf8'),globals())
    sc.name='Portrait '+tag
    out=directory
    run('camera')
    sh.studio_light='paint.sl'
    sh.show_object_outline=False
    sc.world.color=(.34,.31,.35)
    sc.display.render_aa='16'
def rawcopy(o,c):
    v=[pt(p.co) for p in o.data.vertices]
    return mesh(o['part'],c,v,[list(p.vertices) for p in o.data.polygons])
def copyset(which):
    part('Source '+which)
    found=[]
    alb=next(m for m in orig.active_material.node_tree.nodes if m.type=='TEX_IMAGE' and m.image.name.startswith('Albedo')).image
    import numpy as np
    pixels=np.empty(len(alb.pixels),dtype='f')
    alb.pixels.foreach_get(pixels)
    pixels=pixels.reshape(alb.size[1],alb.size[0],4)
    for o in ref.objects:
        if o.type!='MESH':continue
        g=o.users_collection[0].name.split('.')[0]
        if g not in (['01 Portrait','Eye','Lips'] if which=='head' else ['02 Silk','03 Chignon','04 Cascade','05 Plum']):continue
        uv=o.data.uv_layers.active.data[1].uv
        rgb=pixels[int(uv.y*alb.size[1]),int(uv.x*alb.size[0]),:3]
        c=''.join('%02x'%round(255*q) for q in rgb)
        if o['part']=='Face':c=skin
        ob=rawcopy(o,c)
        found.append(ob)
    return found
def archive(tag):
    bpy.data.libraries.write(str(out/(tag+'.blend')),{sc},fake_user=True,compress=True)
    (out/(tag+'.json')).write_text(json.dumps(stats(head),indent=2))
def render(tag,more=True):
    sh.color_type='MATERIAL'
    for nm,angle in [('front',0),('right',45),('left',-45),('side',90)]:
        view(tag+'_'+nm,angle,86,118,720,720,-2)
    if more:
        sh.color_type='SINGLE';sh.single_color=(.72,.65,.61)
        for nm,angle in [('clay',28),('clayFront',0),('claySide',90)]:
            view(tag+'_'+nm,angle,86,118,720,720,-2)
        sh.color_type='MATERIAL'
        wire(tag)
    archive(tag)
def wire(tag):
    # 실제 에지를 선으로 렌더해 삼각분할 보조선과 구분한다.
    sh.color_type='MATERIAL'
    engine=sc.render.engine
    sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.use_denoising=False
    backup={o:o.data.materials[0] for o in sc.objects if o.type=='MESH'}
    for o in backup:o.data.materials[0]=mat('dfc9c1')
    if len(head.data.vertices)>30000:
        obj=head.copy()
        obj.data=head.data.copy()
        sc.collection.objects.link(obj)
        obj.data.materials[0]=mat('291e2c')
        mod=obj.modifiers.new('Cage','WIREFRAME')
        mod.thickness=.00012
        mod.use_even_offset=False
        mod.offset=1
        sc.render.engine='BLENDER_WORKBENCH'
        sh.light='FLAT'
        view(tag+'_wire',26,86,118,1344,1344,-2)
        view(tag+'_loops',0,100,70,1152,1152,-23)
        sh.light='STUDIO'
        sc.collection.objects.unlink(obj)
        for o,m in backup.items():o.data.materials[0]=m
        sc.render.engine=engine
        return
    lines=bpy.data.curves.new('Edges','CURVE')
    lines.dimensions='3D';lines.bevel_depth=.000095 if len(head.data.vertices)<30000 else .000042
    lines.bevel_resolution=0;lines.resolution_u=1
    obj=bpy.data.objects.new('Cage',lines)
    sc.collection.objects.link(obj);lines.materials.append(mat('291e2c'))
    for e in head.data.edges:
        sp=lines.splines.new('POLY');sp.points.add(1)
        for p,i in zip(sp.points,e.vertices):
            v=head.data.vertices[i];p.co=(*v.co,1)
    sc.render.engine='BLENDER_WORKBENCH';sh.light='FLAT'
    view(tag+'_wire',26,86,118,1344,1344,-2)
    view(tag+'_loops',0,100,70,1152,1152,-23)
    sh.light='STUDIO'
    sc.collection.objects.unlink(obj)
    for o,m in backup.items():o.data.materials[0]=m
    sc.render.engine=engine
def q(x,y,a,b,rx,ry):
    return exp(-((abs(x)-a)/rx)**2-((y-b)/ry)**2)
def trialA(tag='A',modify=True):
    global head
    init(tag)
    items=copyset('head')
    head=next(o for o in items if o['part']=='Face')
    if modify:
        for o in items:
            for v in o.data.vertices:
                x,d,y=pt(v.co)
                chin=q(x,y,0,126,19,7)
                k=max(0,min(1,(-d-6)/18))
                d+=k*(.96*q(x,y,0,106,4,4)-.86*q(x,y,18,107,9,6)-.62*chin-.52*q(x,y,0,117,7,3))
                x*=1-.035*q(x,y,29,113,12,9)+.026*chin
                y+=k*(.8*q(x,y,0,118,8,3)-.5*q(x,y,24,94,7,6))
                if o['part'] in ['Upper lid','Lash','Tail','Wing','LashTip']:y+=.52
                v.co=world((x,d,y))
            o.data.update()
    render(tag)
