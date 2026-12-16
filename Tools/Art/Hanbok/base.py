import bpy,bmesh,os,math
from math import *
from mathutils import Vector
from pathlib import Path
out=base/'ArtSource/Hanbok'
src=base/'Tools/Art/Hanbok'
sc=bpy.data.scenes.new('Maehwa')
bpy.context.window.scene=sc
skin,ivory,ink,wine,gold,jade='ffe4dc','f4e2d9','302b37','74344f','e5b790','9ac7bf'
mats={}
def mat(c):
    if c not in mats:
        ma=bpy.data.materials.new('MH_'+c)
        rgb=tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))
        ma.diffuse_color=(*rgb,1)
        ma.metallic=.55 if c==gold else 0
        ma.roughness=.32 if c==gold else .65
        mats[c]=ma
    return mats[c]
def world(p):
    x,d,y=p[:3]
    return Vector((x*.002,d*.002,(860-y)*.002))
def mesh(name,color,verts,faces):
    me=bpy.data.meshes.new(name)
    me.from_pydata([world(v) for v in verts],[],faces)
    bm=bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:p.use_smooth=True
    ob=bpy.data.objects.new(name,me)
    ob["part"]=name
    group.objects.link(ob)
    me.materials.append(mat(color))
    return ob
def rings(name,c,rows):
    n=len(rows[0]);l=len(rows)
    fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(l-1) for i in range(n)]
    fs.extend([tuple(reversed(range(n))),tuple(range(n*(l-1),n*l))])
    ob=mesh(name,c,sum(rows,[]),fs)
    uv=ob.data.uv_layers.new()
    for p in ob.data.polygons:
        for k,i in enumerate(p.loop_indices):
            v=ob.data.loops[i].vertex_index
            uv.data[i].uv=(((p.index%n)+(v%n==(p.index+1)%n))/n,v//n/(l-1)) if p.index<len(fs)-2 else (.5+.48*cos(tau*v/n),.5+.48*sin(tau*v/n))
    return ob
def loft(name,color,rows,n=24):
    return rings(name,color,[[(x+rx*sin(tau*i/n),d+rd*cos(tau*i/n),y) for i in range(n)] for x,d,y,rx,rd in rows])
def oval(name,color,center,radii,n=12,m=8):
    x,d,y=center;a,b,h=radii
    return loft(name,color,[(x,d,y-h*cos(t),a*sin(t),b*sin(t)) for t in [.04+(pi-.08)*j/m for j in range(m+1)]],n)
def smooth(ps,k=2):
    for i in range(len(ps)-1):
        for j in range(k):
            t=j/k
            yield tuple(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-a-3*c+d))) for a,b,c,d in zip(ps[max(i-1,0)],ps[i],ps[i+1],ps[min(i+2,len(ps)-1)]))
    yield ps[-1]
def strand(name,c,ps,n=10,k=3,axis=(1,0,0)):
    path=list(smooth(ps,k)); rows=[];u=Vector(axis)
    for j,p in enumerate(path):
        a=Vector(p[:3]);t=(Vector(path[min(j+1,len(path)-1)][:3])-Vector(path[max(j-1,0)][:3])).normalized()
        v=t.cross(u).normalized()
        if v.length<.01:v=t.orthogonal().normalized()
        u=v.cross(t).normalized()
        rows.append([a+u*(max(.015,p[3])*cos(tau*i/n))+v*(max(.015,p[-1])*sin(tau*i/n)) for i in range(n)])
    return rings(name,c,rows)
def tube(name,color,pts,n=8):
    return strand(name,color,pts,n,2)
def part(s):
    global group
    group=bpy.data.collections.new(s)
    sc.collection.children.link(group)
def run(s):
    exec(compile((src/(s+'.py')).read_text(encoding='utf-8-sig'),s+'.py','exec'),globals())
