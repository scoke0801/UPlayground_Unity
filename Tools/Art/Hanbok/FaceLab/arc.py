"""Blender 백그라운드에서 Petal의 정지 조형을 보정하고 재촬영한다."""
import bpy,bmesh,subprocess,json,sys
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from math import sin,cos,radians,exp
if not bpy.app.background:
    raise RuntimeError('백그라운드 실행 전용')
out=Path('ArtSource/Hanbok/FaceLab/Arc').resolve()
out.mkdir(exist_ok=True)
quick='--' in sys.argv
bpy.context.preferences.filepaths.save_version=0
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


def relax(mesh):
    # 입·코·눈꺼풀과 귀 접합부를 피해 이마와 하악 외곽의 국소 굴곡을 완화한다.
    p=np.array([tuple(v.co) for v in mesh.vertices])*500
    x,d,z=p.T
    y=860-z
    def ease(t):
        t=np.clip(t,0,1)
        return t*t*(3-2*t)
    weight=np.maximum(ease((82-y)/7)*ease((y-41)/12),
        ease((y-98)/10)*ease((abs(x)-7)/10)*ease((132-y)/9))
    weight*=ease((14-d)/23)
    edges=np.array([tuple(e.vertices) for e in mesh.edges])
    i,j=np.vstack([edges,edges[:,::-1]]).T
    count=np.bincount(i)
    for _ in range(22):
        mean=np.stack([np.bincount(i,weights=p[j,k])/count for k in range(3)],axis=1)
        p+=.46*weight[:,None]*(mean-p)
    for v,point in zip(mesh.vertices,p):
        v.co=point/500

def correct(sc):
    verts=[(o,v) for o in sc.objects if o.get('part') or o.name.startswith('눈매') for v in o.data.vertices]
    inside={'Sclera','Limbus','Pupil','Pool','Glint','Iris'}
    raw=''.join('%s %s %s %d\n'%(*v.co,o.get('part') in inside) for o,v in verts)
    p=subprocess.run([str(Path('output/arc.exe').resolve())],input=raw,text=True,capture_output=True,check=True)
    for (o,v),line in zip(verts,p.stdout.splitlines(),strict=True):
        v.co=tuple(map(float,line.split()))
    for o in sc.objects:
        if o.type!='MESH':
            continue
        if o.get('part')=='Face':
            relax(o.data)
        if o.name.startswith(('Tress','옆머리')):
            for v in o.data.vertices:
                x,d,y=v.co.x*500,v.co.y*500,860-v.co.z*500
                f=min(1,max(0,(-d-24)/15))*min(1,max(0,(y-58)/24))
                # 사선에서 먼 눈에 걸리는 중앙 앞머리와 가까운 쪽 옆머리를 함께 연다.
                v.co.z+=.019*f*exp(-(x/12)**2)
                if abs(x)>14:
                    side=exp(-((abs(x)-27)/10)**2-((y-90)/14)**2)
                    v.co.x+=(.008 if x>0 else -.008)*f*side
                    v.co.y+=.010*f*side
        if o.get('part') in ('Outer','Wing'):
            for v in o.data.vertices:
                f=max(0,(abs(v.co.x)*500-28)/10)
                v.co.x*=1-.061*f
                v.co.z-=.002*f
        if o.type=='MESH':
            o.data.update()
    bpy.context.view_layer.update()

def shoot(sc,name,key,deg,full=False):
    a=radians(deg)
    cam=sc.camera
    target=Vector((0,.028,1.556) if full else (0,-.00395,1.54925))
    cam.data.ortho_scale=.384 if full else .237
    cam.location=target+Vector((sin(a),-cos(a),0))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(out/(name+'_'+key+'.png'))
    bpy.ops.render.render(write_still=True,scene=sc.name)

stats={}
for name in ['FaceOnly','WithHair']:
    bpy.ops.wm.open_mainfile(filepath=str(out.parent/'Petal'/(name+'.blend')))
    sc=bpy.context.scene
    sc.name='Maehwa • Arc'
    correct(sc)
    if quick:
        sc.render.resolution_x=sc.render.resolution_y=680
        sc.cycles.samples=5
    else:
        sc.render.filepath='//'+name+'_front.png'
        bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
        bpy.ops.wm.open_mainfile(filepath=str(out/(name+'.blend')))
        sc=bpy.context.scene
    h=next(o for o in sc.objects if o.get('part')=='Face')
    hair=next(c for c in sc.collection.children if c.name.startswith('Original Hair'))
    assert hair.hide_render==hair.hide_viewport==(name=='FaceOnly')
    stats[name]=dict(cage=audit(h,False),surface=audit(h,True),size_m=list(h.dimensions),
        objects=len(sc.objects),materials=len(bpy.data.materials),packed=sum(bool(i.packed_file) for i in bpy.data.images))
    for key,deg in [('right',45),('side',90),('front',0),('left',-45)]:
        if quick and (key=='left' or name=='WithHair' and key=='side'):
            continue
        shoot(sc,name,key,deg)
        if name=='WithHair' and not quick:
            shoot(sc,'Portrait',key,deg,True)
    if not quick and name=='WithHair':
        sc.render.resolution_x=sc.render.resolution_y=800
        sc.cycles.samples=12
        for deg in (-60,-30,30,60):
            shoot(sc,name,str(deg),deg)
if not quick:
    (out/'audit.json').write_text(json.dumps(stats,indent=2))
