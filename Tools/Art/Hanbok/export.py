def select(items):
    bpy.ops.object.select_all(action='DESELECT')
    for o in items:o.select_set(True)
    bpy.context.view_layer.objects.active=rig
def save():
    bpy.data.libraries.write(str(out/'Maehwa.blend'),{sc,preview},fake_user=True,compress=True)
def fbx(name):
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=False,path_mode='RELATIVE',apply_scale_options='FBX_SCALE_UNITS')
def export():
    use(preview)
    packed=[]
    for category in ['Head','Hair','Body','Wear']:
        select([o for o in obs if category==('Head' if (o.data.shape_keys and not o.users_collection[0].name.startswith('costume')) or o['part'] in ['Ear','Helix','Concha'] else 'Body' if o.users_collection[0].name.startswith('body') else 'Wear' if o.users_collection[0].name.startswith('costume') else 'Hair')])
        bpy.ops.object.duplicate()
        dup=list(bpy.context.selected_objects)
        bpy.context.view_layer.objects.active=max(dup,key=lambda o:len(o.data.vertices))
        bpy.ops.object.join()
        merged=bpy.context.object
        merged.name='MH_'+category
        packed.append(merged)
    select(packed+[rig])
    fbx('Maehwa')
    bpy.ops.export_scene.gltf(filepath=str(out/'Maehwa.glb'),use_active_scene=True,export_format='GLB',use_selection=True,export_animations=False,export_morph=True,export_skins=True)
    for o in packed:
        if o.data.shape_keys and "Head" in o.name:continue
        if o.data.shape_keys:o.shape_key_clear()
        bpy.context.view_layer.objects.active=o
        m=o.modifiers.new('Distance','DECIMATE')
        m.ratio=.46 if 'Hair' in o.name else .42
        bpy.ops.object.modifier_move_to_index(modifier=m.name,index=0)
        bpy.ops.object.modifier_apply(modifier=m.name)
    select(packed+[rig])
    fbx('Maehwa_LOD1')
    (out/'LOD1.txt').write_text(str(sum(len(o.data.loop_triangles) for o in packed)))
    for o in packed:bpy.data.objects.remove(o,do_unlink=True)
    use(toon)
def quality():
    import json
    stats=dict(objects=len(obs),bones=len(arm.bones),tris=0,openEdges=0,zeroArea=0,missingWeights=0,missingUV=0,shapeKeys=set(),issues=[])
    for o in obs:
        m=o.data
        bm=bmesh.new();bm.from_mesh(m)
        e=sum(not ed.is_manifold for ed in bm.edges)
        z=sum(f.calc_area()<1e-12 for f in bm.faces)
        bm.free()
        if e or z:stats['issues'].append([o['part'],e,z])
        stats['tris']+=len(m.loop_triangles)
        stats['openEdges']+=e;stats['zeroArea']+=z
        stats['missingWeights']+=sum(abs(sum(g.weight for g in v.groups)-1)>.001 for v in m.vertices)
        stats['missingUV']+=int(not m.uv_layers)
        if m.shape_keys:stats['shapeKeys'].update(k.name for k in m.shape_keys.key_blocks)
    stats['shapeKeys']=sorted(stats['shapeKeys'])
    (out/'MeshAudit.json').write_text(json.dumps(stats,indent=2))
    return stats
