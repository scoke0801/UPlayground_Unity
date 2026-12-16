for ob in [o for o in sc.objects if o.type=='MESH' and o.users_collection[0].name.startswith('costume')]:
    bm=bmesh.new()
    bm.from_mesh(ob.data)
    if any(e.is_boundary for e in bm.edges):
        bmesh.ops.solidify(bm,geom=list(bm.faces),thickness=.00042)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(ob.data)
    bm.free()
