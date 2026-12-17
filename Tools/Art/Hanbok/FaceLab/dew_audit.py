"""메시와 키가 섞이는 구간을 검사한다. 눈 장식과 머리카락은 독립된 부품이다."""
import bpy,bmesh,numpy as np,json,sys
from mathutils.bvhtree import BVHTree
from pathlib import Path
from collections import Counter
assert bpy.app.background
out=Path('ArtSource/Hanbok/FaceLab/Dew').resolve()
tmp=Path('output/dew').resolve()
def report(o):
    mesh=o.data
    bm=bmesh.new();bm.from_mesh(mesh)
    result=dict(vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),
        uv=len(mesh.uv_layers),materials=[m.name for m in mesh.materials],
        weights=sum(abs(sum(g.weight for g in v.groups)-1)>.001 for v in mesh.vertices),
        keys=[k.name for k in mesh.shape_keys.key_blocks] if mesh.shape_keys else [],
        boundary=sum(e.is_boundary for e in bm.edges),
        nonmanifold=sum(not e.is_manifold and not e.is_boundary for e in bm.edges),
        flipped=sum(e.is_manifold and not e.is_contiguous for e in bm.edges),
        degenerate=sum(f.calc_area()<1e-13 for f in bm.faces),
        dimensions_mm=[round(d*1000,3) for d in o.dimensions],
        custom_normals=mesh.has_custom_normals)
    bm.free()
    return result
def intersections(v,tris):
    tree=BVHTree.FromPolygons(v,tris,all_triangles=True)
    return [(tris[i],tris[j]) for i,j in tree.overlap(tree) if i<j and not set(tris[i]).intersection(tris[j])]
def components(mesh):
    # 서로 붙지 않은 가닥과 눈 화장은 섬 단위로 검사한다.
    ps=list(range(len(mesh.vertices)))
    def root(i):
        while ps[i]!=i:
            ps[i]=ps[ps[i]]
            i=ps[i]
        return i
    triangles=[list(t.vertices) for t in mesh.loop_triangles]
    for a,b,c in triangles:
        for j in (b,c):
            x,y=root(a),root(j)
            ps[max(x,y)]=min(x,y)
    islands={}
    for t in triangles:islands.setdefault(root(t[0]),[]).append(t)
    for k,rows in islands.items():
        ix,order=np.unique(np.array(rows).ravel(),return_inverse=True)
        yield k,ix,order.reshape(-1,3).tolist()
def check_components(v,groups):
    result={}
    for k,ix,rows in groups:
        hits=intersections(v[ix],rows)
        if hits:result[k]=len(hits)
    return result
def tests(sc):
    h=sc.objects['MH_Head'].data
    keys=h.shape_keys.key_blocks
    coords={k.name:np.array([p.co for p in k.data]) for k in keys}
    base=coords['Basis']
    tris=[list(t.vertices) for t in h.loop_triangles if min(t.vertices)<8009 or min(t.vertices)>=14245]
    edges=Counter(tuple(sorted((a,b))) for tri in tris for a,b in zip(tri,tri[1:]+tri[:1]))
    cases={'Basis':{}}
    for k in keys[1:]:
        for w in (.25,.5,.75,1):cases[f'{k.name}_{w}']={k.name:w}
    for w in (.25,.5,.75,1):
        cases[f'joy_{w}']=dict(Blink_Left=w,Blink_Right=w,Smile=.95)
        cases[f'speech_{w}']=dict(A=w,Smile=1-w,BrowUp=.25)
        cases[f'turn_{w}']=dict(O=w,I=1-w,Blink_Left=.57,Blink_Right=.57)
    cases['joy_full']=dict(Blink_Left=1,Blink_Right=1,Smile=1)
    # 완전히 감은 눈에는 다른 감정 키가 동시에 남아 있어도 겹침이 없어야 한다.
    cases['blink_transition']=dict(Blink_Left=1,Blink_Right=1,Sad=.22,Surprise=.105)
    cases['blink_smile']=dict(Blink_Left=1,Blink_Right=1,Smile=.81)
    for name in ['Smile','Sad','Angry','Surprise','BrowUp','BrowDown','Open','A']:
        for weight in [.45,1.]:
            for close in [.92,1.]:
                cases[f'blink_{close}_{name}_{weight}']=dict(Blink_Left=close,Blink_Right=close,**{name:weight})
    groups=[g for g in components(h) if g[0]!=0]
    checks={};extras={}
    for label,weights in cases.items():
        v=base.copy()
        for k,w in weights.items():v+=(coords[k]-base)*w
        hits=intersections(v,tris)
        if hits:print(label,len(hits),hits[:1],flush=True)
        checks[label]=len(hits)
        extras[label]=check_components(v,groups)
    hair=sc.objects['MH_Hair'].data
    # 머리카락끼리 겹쳐지는 부위와 개별 가닥이 뒤집히는 부위를 분리한다.
    v=np.array([p.co for p in hair.vertices])
    parts=list(components(hair))
    hair_self=check_components(v,parts)
    # 방향이 뒤집힌 닫힌 부품은 모서리 검사만으로 발견할 수 없다.
    inside_out=[]
    for first,ix,rows in parts:
        tri=(v[ix]-v[ix].mean(0))[rows]
        if np.sum(tri[:,0]*np.cross(tri[:,1],tri[:,2]))<=0:
            inside_out.append(first)
    # Pearl을 바탕으로 만든 첫 29,368정점 뒤에 목덜미와 새 꽃 장식이 차례로 들어간다.
    nape=BVHTree.FromPolygons(v,[list(t.vertices) for t in hair.loop_triangles if min(t.vertices)>=29368],all_triangles=True)
    head=BVHTree.FromPolygons(base,[list(t.vertices) for t in h.loop_triangles],all_triangles=True)
    nape_hits=len(nape.overlap(head))
    clashes=intersections(v,[list(t.vertices) for t in hair.loop_triangles])
    print('Hair',hair_self,len(clashes))
    return dict(skin_intersections=checks,skin_boundary_errors=sum(c!=2 for c in edges.values()),
        head_part_self_intersections=extras,hair_part_self_intersections=hair_self,
        hair_inside_out=inside_out,nape_head_intersections=nape_hits,
        hair_overlaps=len(clashes)-sum(hair_self.values()))
def audit(sc):
    rig=sc.objects['Hanbok']
    stats={o.name:report(o) for o in sc.objects if o.type=='MESH'}
    print(stats,flush=True)
    return dict(bones=len(rig.data.bones),meshes=stats,**tests(sc))
if __name__=='__main__':
    name=sys.argv[-1]
    path=out/'Maehwa.blend' if name=='Dew' else tmp/(name+'.blend')
    bpy.ops.wm.open_mainfile(filepath=str(path))
    result=audit(bpy.context.scene)
    (path.parent/('audit.json' if name=='Dew' else name+'_audit.json')).write_text(json.dumps(result,indent=2))
