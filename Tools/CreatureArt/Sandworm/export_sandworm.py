import bpy,bmesh
from pathlib import Path
from mathutils import Vector
out=Path(bpy.data.filepath).parent
sc=bpy.context.scene
graph=bpy.context.evaluated_depsgraph_get()
obs=[o.evaluated_get(graph) for o in sc.objects]
bpy.ops.export_scene.fbx(filepath=str(out/'Sandworm.fbx'),object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP')
verts=[o.matrix_world@v.co for o in obs for v in o.data.vertices]
bad=deg=tris=0
for o in obs:
    bm=bmesh.new()
    bm.from_mesh(o.data)
    bad+=sum(not e.is_manifold for e in bm.edges)
    deg+=sum(f.calc_area()<1e-10 for f in bm.faces)
    bm.free()
    o.data.calc_loop_triangles()
    tris+=len(o.data.loop_triangles)
result={'scene':sc.name,'meshes':len(obs),'tris':tris,'nonmanifold':bad,'degenerate':deg,'mins':[min(p[i] for p in verts) for i in range(3)],'maxs':[max(p[i] for p in verts) for i in range(3)],'packed':[i.name for i in bpy.data.images if i.packed_file],'slots':sorted({m.name for o in obs for m in o.data.materials}),'fbx_bytes':(out/'Sandworm.fbx').stat().st_size}
print(result)

