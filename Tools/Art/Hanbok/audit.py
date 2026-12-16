import json
audit={}
for o in obs:
    m=o.data;bm=bmesh.new();bm.from_mesh(m)
    invalid=sum(not e.is_contiguous for e in bm.edges)
    duplicate=len(bmesh.ops.find_doubles(bm,verts=list(bm.verts),dist=1e-7)['targetmap'])
    bm.free()
    uv=m.uv_layers.active
    out_of_bounds=sum(min(v.uv)<0 or max(v.uv)>1 for v in uv.data)
    if invalid or duplicate or out_of_bounds:audit[o.name]=[invalid,duplicate,out_of_bounds]
(out/'Topology.json').write_text(json.dumps(audit,indent=2))
