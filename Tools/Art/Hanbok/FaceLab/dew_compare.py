"""두 원본의 스킨·본·기본 자세를 대조하고 피부 좌우 오차를 mm로 검사한다."""
from pathlib import Path
import json,bpy,numpy as np
from mathutils.bvhtree import BVHTree
assert bpy.app.background
root=Path('ArtSource/Hanbok/FaceLab').resolve()
def read(version):
    bpy.ops.wm.open_mainfile(filepath=str(root/version/'Maehwa.blend'))
    sc=bpy.context.scene
    rig=sc.objects['Hanbok']
    info={'rig':[(b.name,b.parent.name if b.parent else '',[tuple(r) for r in b.matrix_local]) for b in rig.data.bones]}
    for o in sc.objects:
        if o.type!='MESH':continue
        data=o.data
        info[o.name]=dict(vertex=np.array([v.co for v in data.vertices]),
            weights=[sorted((o.vertex_groups[g.group].name,round(g.weight,6)) for g in v.groups) for v in data.vertices],
            uv=np.array([p.uv for p in data.uv_layers.active.data]),
            keys={k.name:np.array([v.co for v in k.data]) for k in data.shape_keys.key_blocks} if data.shape_keys else {})
    return info
before,after=read('Pearl'),read('Dew')
assert before['rig']==after['rig']
result=dict(rest_pose_identical=True)
def proportions(points):
    # 26차와 같은 기준이다. 바깥머리·귀를 제외한 볼 앞쪽과 눈 부품의 국소 범위를 잰다.
    v=points*1000
    skin=v[:5898]
    band=skin[(abs(skin[:,2]-1513)<=2)&(skin[:,1]<-28)]
    def extent(a,b,axis=0):
        return round(float(np.ptp(v[a:b,axis])),3)
    return dict(cheek_width=round(float(np.ptp(band[:,0])),3),sclera_width=extent(8009,8441),
                sclera_height=extent(8009,8441,2),iris_width=extent(8441,8873),upper_lid_width=extent(9161,9494))
result['proportions_mm']=proportions(after['MH_Head']['vertex'])
for k in ['MH_Head','MH_Hair','MH_Body','MH_Wear']:
    a,b=before[k],after[k]
    assert a['weights']==b['weights'][:len(a['weights'])]
    assert list(a['keys'])==list(b['keys'])
    if k in ('MH_Wear','MH_Body'):
        assert np.array_equal(a['vertex'],b['vertex'])
        for key in a['keys']:assert np.array_equal(a['keys'][key],b['keys'][key])
    uv_error=(abs(a['uv']-b['uv'][:len(a['uv'])])>1e-6).any(axis=1)
    if k=='MH_Head':
        mesh=bpy.context.scene.objects[k].data
        assert all(7304+54*7<=mesh.loops[i].vertex_index<=8006 or 13485<=mesh.loops[i].vertex_index<13705 for i in np.flatnonzero(uv_error))
    elif k=='MH_Hair':
        # 올림머리와 이마의 반사광 위치만 바꾼다. 매듭·비녀·의상 칸은 원본 그대로다.
        mesh=bpy.context.scene.objects[k].data
        edit=np.flatnonzero(uv_error)
        hair_corners={i for f in mesh.polygons if f.material_index==1 for i in f.loop_indices}
        assert len(edit)>0 and hair_corners.issuperset(edit)
        vi=np.array([mesh.loops[i].vertex_index for i in edit])
        x,y,z=b['vertex'][vi].T*1000
        assert np.all(((vi>=4498)&(vi<5672))|((y<-12)&(z>1531)&(z<1667)))
        assert np.array_equal(a['uv'][:,0],b['uv'][:len(a['uv']),0])
        assert np.all((b['uv'][edit,1]>=680/2048)&(b['uv'][edit,1]<=1))
    else:assert not uv_error.any()
    result[k]={'matching_weights':len(a['weights']),'changed_uv_corners':int(uv_error.sum())}
def sample(name):
    if name=='Pearl':read(name)
    m=bpy.context.scene.objects['MH_Head'].data
    skin=[list(f.vertices) for f in m.polygons if min(f.vertices)<8009 or min(f.vertices)>=14245]
    tree=BVHTree.FromPolygons([p.co*1000 for p in m.vertices],skin)
    diffs=[]
    for z in range(1465,1595,2):
        for x in range(2,72,2):
            l,r=[tree.ray_cast((s*x,-200,z),(0,1,0))[0] for s in (-1,1)]
            if l and r and max(l.y,r.y)<-20:diffs.append(abs(l.y-r.y))
    return dict(samples=len(diffs),mean_mm=float(np.mean(diffs)),p95_mm=float(np.percentile(diffs,95)),max_mm=float(np.max(diffs)))
result['symmetry']={k:sample(k) for k in ['Dew','Pearl']}
print(result)
(root/'Dew'/'compatibility.json').write_text(json.dumps(result,indent=2))
