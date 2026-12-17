"""저장소 루트에서 Blender -b -P Tools/Art/Hanbok/FaceLab/bloom_cpp.py 로 실행."""
import bpy, bmesh, json, subprocess, shutil
from math import exp, sin, atan2, radians, cos
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path

root = Path.cwd()
src = root / 'ArtSource/Hanbok/FaceLab/Bloom'
out = src.with_name('BloomCpp')
out.mkdir(exist_ok=True)
if not bpy.app.background:
    raise RuntimeError('백그라운드 실행 전용')
bpy.context.preferences.filepaths.save_version = 0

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

def rgb(s):
    return Vector([(int(s[i:i+2],16)/255)**2.2 for i in (0,2,4)])

def tint(part, v, attr):
    x,y=abs(v.co.x)*500,860-v.co.z*500
    def spot(u,h,w,r):
        return exp(-((x-u)/w)**2-((y-h)/r)**2)
    c=Vector(attr.color[:3])
    if part=='Face' and v.co.y<-.025:
        c=c.lerp(rgb('ff8689'),.27*spot(19,102,8,4.4))
        c=c.lerp(rgb('db746e'),.35*spot(19,99.9,7,.86))
        c=c.lerp(rgb('e76374'),.46*spot(0,119.6,4,1.15))
    if part in ('Iris','Pool','Pupil','Limbus'):
        a=atan2(y-95,x-16.25)
        r=(((x-16.25)/5)**2+((y-95)/5.5)**2)**.5
        t=min(1,max(0,(y-94)/6))
        if part in ('Iris','Pool'):
            c=rgb('37223f').lerp(rgb('de516f'),min(1,t*1.65))
            c=c.lerp(rgb('ffb990'),t**2)
            c*=1+.16*sin(19*a)*t
            c=c.lerp(rgb('ffdcac'),.68*exp(-((r-.76)/.11)**2)*t)
            c=c.lerp(rgb('9984af'),.46*spot(16,93.5,5,.94))
        elif part=='Pupil':
            c=rgb('21142c').lerp(rgb('9d3859'),t**1.4)
        else:
            c=rgb('26182e').lerp(rgb('9a4253'),t**2)
    if part=='Oral fissure':
        c=rgb('87364a')
    attr.color=(*c,attr.color[3])

def build(name):
    bpy.ops.wm.open_mainfile(filepath=str(src/(name+'.blend')))
    sc=bpy.context.scene
    sc.name='Maehwa • Bloom C++'
    head=next(o for o in sc.objects if o.get('part')=='Face')
    verts=[(o,v) for o in sc.objects if o.get('part') for v in o.data.vertices]
    raw=str(head.dimensions.z)+'\n'+''.join('%s %s %s\n'%tuple(v.co) for o,v in verts)
    res=subprocess.run([str(root/'output/bloom_fit.exe')],input=raw,text=True,capture_output=True,check=True)
    for (o,v),line in zip(verts,res.stdout.splitlines(),strict=True):
        tint(o['part'],v,o.data.color_attributes['Blush'].data[v.index])
        v.co=tuple(map(float,line.split()))
        # 눈꼬리에서 점막 뒤로 흰자 끝을 감춘다.
        if o['part']=='Sclera':
            v.co.y+=.0021*min(1,max(0,(abs(v.co.x)*500-22)/4))**2
        elif o['part']=='Gloss':
            v.co.y+=.00065
    for o in sc.objects:
        if o.get('part'):
            o.data.update()
    bpy.context.view_layer.update()
    sc.render.filepath='//'+name+'_front.png'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(out/(name+'.blend')))
    sc=bpy.context.scene
    head=next(o for o in sc.objects if o.get('part')=='Face')
    hair=next(c for c in sc.collection.children if c.name.startswith('Original Hair'))
    assert hair.hide_render==hair.hide_viewport==(name=='FaceOnly')
    stats=dict(cage=audit(head,False),surface=audit(head,True),size_m=list(head.dimensions),
               objects=len(sc.objects),materials=len(bpy.data.materials),
               packed=sum(bool(i.packed_file) for i in bpy.data.images))
    print(name,stats,flush=True)
    cam=sc.camera
    target=Vector((0,.028,1.556) if name=='WithHair' else (0,-.004,1.548))
    for key,deg in [('front',0),('right',45),('side',90),('left',-45)]:
        a=radians(deg)
        cam.location=target+Vector((sin(a),-cos(a),0))*4
        cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
        file=name+'_'+key+'.png'
        shutil.copyfile(src/file,out/('Bloom_'+file))
        sc.render.filepath=str(out/file)
        bpy.ops.render.render(write_still=True,scene=sc.name)
    return stats

results={name:build(name) for name in ('FaceOnly','WithHair')}
(out/'audit.json').write_text(json.dumps(results,indent=2))
shutil.copyfile(Path(__file__).with_name('BloomCpp.html'),out/'Compare.html')
