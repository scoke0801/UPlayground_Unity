"""FBX를 새 데이터로 읽어 텍스처, 리그와 표정 키의 왕복을 검사한다."""
from pathlib import Path
import bpy,json,bmesh,sys
if not bpy.app.background:
    raise RuntimeError('백그라운드 전용')
out=Path('ArtSource/Hanbok/FaceLab').resolve()/('Pearl' if '--pearl' in sys.argv else 'Silk')
stats=json.loads((out/'audit.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Maehwa.fbx'),use_anim=False,use_image_search=False)
sc=bpy.context.scene
rig=next(o for o in sc.objects if o.type=='ARMATURE')
assert len(rig.data.bones)==stats['bones']
result={}
for name,data in stats['meshes'].items():
    o=sc.objects[name]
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
    bm.free()
for m in bpy.data.materials:
    if not m.users:continue
    im=next(n.image for n in m.node_tree.nodes if n.type=='TEX_IMAGE')
    assert im.has_data or im.size[0]>0
    assert Path(bpy.path.abspath(im.filepath)).resolve().parent==out,im.filepath
    result[m.name]=Path(im.filepath).name
print(result)
(out/'roundtrip.json').write_text(json.dumps(result,indent=2))
bpy.ops.wm.open_mainfile(filepath=str(out/'Maehwa.blend'))
print('BLEND',[(o.name,len(o.data.vertices)) for o in bpy.context.scene.objects if o.type=='MESH'])
print('PACKED',[(i.name,bool(i.packed_file)) for i in bpy.data.images])
