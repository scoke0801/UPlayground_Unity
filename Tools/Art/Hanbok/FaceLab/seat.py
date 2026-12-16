def seat():
    bm=bmesh.new();bm.from_mesh(head.data)
    tree=BVHTree.FromBMesh(bm);bm.free()
    for o in sc.objects:
        if o.type!='MESH' or o['part'] not in ['Gloss','Cupid','Brow','Crease']:continue
        depths=[]
        for v in o.data.vertices:
            x,d,y=pt(v.co)
            hit=tree.ray_cast(world((x,-120,y)),Vector((0,1,0)))[0]
            depths.append((pt(hit)[1]-d) if hit else 0)
        n=8
        for i,v in enumerate(o.data.vertices):
            block=depths[i//n*n:i//n*n+n]
            x,d,y=pt(v.co)
            h={'Gloss':.028,'Cupid':.054,'Brow':.058,'Crease':.036}[o['part']]
            v.co=world((x,d+sum(block)/len(block)-h,y))
        o.data.update()
def audit():
    bm=bmesh.new();bm.from_mesh(head.data);bm.faces.ensure_lookup_table()
    tree=BVHTree.FromBMesh(bm)
    pairs=[(a,b) for a,b in tree.overlap(tree) if a<b and not set(bm.faces[a].verts).intersection(bm.faces[b].verts)]
    bm.free()
    info=stats(head);info['self_intersecting_pairs']=len(pairs)
    info['source']=stats(orig)
    info['hair_objects']=len(haircol.objects)
    info['unchanged_hair_meshes']=sum(any(o.data==h.data for h in ref.objects if h.type=='MESH') for o in haircol.objects)
    (out/'audit.json').write_text(json.dumps(info,indent=2))
    return info
def finish():
    transfer('C • refined')
    polish();adjust();balance();seat()
    render('Selected')
    facepaint()
    plates('Beauty')
    light=next(n for n in head.active_material.node_tree.nodes if n.type=='VECT_MATH')
    light.inputs[1].default_value=(.7,-.51,.49)
    view('Opposite',-37,86,118,840,840,-2)
    light.inputs[1].default_value=(-.42,-.64,.64)
    view('Beauty_front',0,86,118,960,960,-2)
    archive('FaceOnly')
    combine()
    plates('Matched',True)
    archive('WithHair')
    return audit()
