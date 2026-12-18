"""FBX를 새 데이터로 읽어 텍스처, 리그와 표정 키의 왕복을 검사한다."""
from pathlib import Path
import bpy,json,bmesh,numpy as np
if not bpy.app.background:
    raise RuntimeError('백그라운드 전용')
out=Path('ArtSource/Hanbok/FaceLab').resolve()/'Dew'
stats=json.loads((out/'audit.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Maehwa.fbx'),use_anim=False,use_image_search=False)
sc=bpy.context.scene
rig=next(o for o in sc.objects if o.type=='ARMATURE')
assert len(rig.data.bones)==stats['bones']
def points(obj):
    m=np.array(obj.matrix_world)
    data=obj.data
    groups=[(k.name,k.data) for k in data.shape_keys.key_blocks] if data.shape_keys else [('Basis',data.vertices)]
    result={}
    for key,vertices in groups:
        p=np.empty(len(vertices)*3,'f')
        vertices.foreach_get('co',p)
        result[key]=p.reshape(-1,3)@m[:3,:3].T+m[:3,3]
    return result
result={}
fbx={}
strokes={}
def mask(mesh):
    colors=mesh.color_attributes.active_color
    assert colors is not None,mesh.name
    alpha=np.array([c.color[3] for c in colors.data])
    if colors.domain=='POINT':alpha=alpha[[l.vertex_index for l in mesh.loops]]
    assert alpha.min()==0 and alpha.max()==1 and np.any((alpha>0)&(alpha<1))
    return alpha
for name,data in stats['meshes'].items():
    o=sc.objects[name]
    fbx[name]=points(o)
    mesh=o.data
    assert o.find_armature()==rig
    assert len(mesh.uv_layers)==1
    assert len(mesh.loop_triangles)==data['triangles']
    assert not any(abs(sum(g.weight for g in v.groups)-1)>.001 for v in mesh.vertices)
    keys=[k.name for k in mesh.shape_keys.key_blocks[1:]] if mesh.shape_keys else []
    assert set(keys)==set(data['keys'][1:]),keys
    bm=bmesh.new()
    bm.from_mesh(mesh)
    result[name]=dict(keys=keys,triangles=len(mesh.loop_triangles),
        degenerate=sum(f.calc_area()<1e-13 for f in bm.faces),
        boundary=sum(e.is_boundary for e in bm.edges),
        nonmanifold=sum(not e.is_manifold and not e.is_boundary for e in bm.edges),
        flipped=sum(e.is_manifold and not e.is_contiguous for e in bm.edges))
    for k in ['degenerate','boundary','nonmanifold','flipped']:assert result[name][k]==data[k],(name,k)
    assert [m.name for m in mesh.materials]==data['materials']
    assert mesh.has_custom_normals
    if name in ('MH_Head','MH_Hair'):
        assert list(mesh.color_attributes.keys())==['Stroke']
        strokes[name]=mask(mesh)
        red=np.array([c.color_srgb[0] for c in mesh.color_attributes['Stroke'].data])
        assert np.allclose(red,strokes[name],atol=1/255+1e-6),name
    bm.free()
for m in bpy.data.materials:
    if not m.users:continue
    im=next(n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE')
    assert im.has_data or im.size[0]>0
    assert Path(bpy.path.abspath(im.filepath)).resolve().parent==out,im.filepath
    result[m.name]=Path(im.filepath).name
assert len(result)==7 and result['Dew_Hair']=='Dew_Hair.png'
bpy.ops.wm.open_mainfile(filepath=str(out/'Maehwa.blend'))
print('BLEND',[(o.name,len(o.data.vertices)) for o in bpy.context.scene.objects if o.type=='MESH'])
print('PACKED',[(i.name,bool(i.packed_file)) for i in bpy.data.images])
# 축과 단위를 월드 좌표로 맞춘 다음 모든 정점을 순서대로 대조한다.
for name,imported in fbx.items():
    original=points(bpy.context.scene.objects[name])
    assert set(original)==set(imported)
    errors={}
    for key,p in original.items():
        assert p.shape==imported[key].shape
        errors[key]=round(float(1000*np.linalg.norm(p-imported[key],axis=1).max()),7)
    result[name]['max_error_mm']=errors
    assert max(errors.values())<.005,(name,errors)
    if name in strokes:
        alpha=mask(bpy.context.scene.objects[name].data)
        error=float(np.abs(strokes[name]-alpha).max())
        assert error<=1/255+1e-6,(name,error)
        result[name]['stroke_alpha_max_error']=error
assert all(i.packed_file and i.size[0]>0 for i in bpy.data.images)
print(result)
(out/'roundtrip.json').write_text(json.dumps(result,indent=2))
