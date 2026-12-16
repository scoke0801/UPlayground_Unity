import json
test=bpy.data.scenes.new('FBX Inspection')
bpy.context.window.scene=test
try:
    bpy.ops.import_scene.fbx(filepath=str(out/'Maehwa.fbx'),use_anim=False)
    meshes=[o for o in test.objects if o.type=='MESH']
    rep=dict(bones=[len(o.data.bones) for o in test.objects if o.type=='ARMATURE'],triangles=sum(len(o.data.loop_triangles) for o in meshes),meshes=[dict(name=o.name,uv=len(o.data.uv_layers),materials=[m.name for m in o.data.materials],morphs=[k.name for k in o.data.shape_keys.key_blocks] if o.data.shape_keys else [],groups=len(o.vertex_groups)) for o in meshes])
    (out/'RoundTrip.json').write_text(json.dumps(rep,indent=2))
    bpy.data.libraries.write(str(out/'RoundTrip.blend'),{test},fake_user=True,compress=True)
finally:
    bpy.context.window.scene=sc
