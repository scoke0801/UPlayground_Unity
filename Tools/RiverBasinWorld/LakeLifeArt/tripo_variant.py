import bpy,runpy
from mathutils import Vector as V
from pathlib import Path
from mathutils import Matrix
from math import pi
import json
base=str(Path(__file__).parent)+'/'
old=bpy.context.window.scene
sc=bpy.data.scenes.new('Tripo Catch Review')
bpy.context.window.scene=sc
types=['objects','meshes','images','materials','cameras','lights','collections','worlds']
def snapshot():
    return {x for t in types for x in getattr(bpy.data,t)}
before=snapshot()
try:
    assert bpy.ops.import_scene.gltf(filepath=base+'Tripo.glb')=={'FINISHED'}
    obs=[o for o in sc.objects if o.type=='MESH']
    bpy.context.view_layer.update()
    pts=[o.matrix_world@V(p) for o in obs for p in o.bound_box]
    lo=V(map(min,zip(*pts)))
    hi=V(map(max,zip(*pts)))
    mid=(lo+hi)*.5
    w=max(hi-lo)
    result=dict(tris=sum(len(o.data.loop_triangles) for o in obs),dims=list(hi-lo),count=len(obs))
    assert len(obs)==1
    ob=obs[0]
    pivot=V((mid.x,mid.y,lo.z))
    ob.data.transform(Matrix.Scale(2.3/w,4)@Matrix.Rotation(-pi/2,4,'Z')@Matrix.Translation(-pivot)@ob.matrix_world)
    ob.parent=None
    ob.matrix_world=Matrix.Identity(4)
    ob.name='CatchOriginal_LOD0'
    assert ob.data.uv_layers.active
    mat=ob.data.materials[0]
    bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    img=bs.inputs['Base Color'].links[0].from_node.image
    img.filepath_raw=base+'CatchOriginal.png'
    img.file_format='PNG'
    img.save()
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    result['lod']=[]
    for i,ratio in enumerate([1,.49,.24]):
        cur=ob
        if i:
            cur=ob.copy()
            cur.data=ob.data.copy()
            sc.collection.objects.link(cur)
            cur.name=f'CatchOriginal_LOD{i}'
            bpy.context.view_layer.objects.active=cur
            mod=cur.modifiers.new('Reduce','DECIMATE')
            mod.ratio=ratio
            assert bpy.ops.object.modifier_apply(modifier=mod.name)=={'FINISHED'}
            cur.select_set(True)
            cur.hide_render=True
            for v in cur.data.vertices:
                if v.co.z<.012: v.co.z=0
            cur.data.update()
        bpy.context.view_layer.update()
        result['lod'].append(dict(tris=len(cur.data.loop_triangles),size=list(cur.dimensions),zmin=min(v.co.z for v in cur.data.vertices)))
    assert bpy.ops.export_scene.fbx(filepath=base+'CatchOriginal.fbx',use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='RELATIVE')=={'FINISHED'}
    (Path(base).parents[2]/'output/LakeLifeArt/tripo.json').write_text(json.dumps(result,indent=2))
    w=2.3
    mid=V((0,0,.775))
    sc.render.engine='CYCLES'
    sc.cycles.samples=3
    sc.cycles.use_denoising=True
    sc.render.resolution_x=760
    sc.render.resolution_y=540
    sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('Tripo sky')
    sc.world.color=(.64,.69,.74)
    def link(data,p):
        ob=bpy.data.objects.new(data.name,data)
        sc.collection.objects.link(ob)
        ob.location=mid+V(p)*w
        ob.rotation_euler=(-V(p)).to_track_quat('-Z','Y').to_euler()
        return ob
    sc.camera=link(bpy.data.cameras.new('Tripo Camera'),(.76,-1.85,.46))
    light=link(bpy.data.lights.new('Tripo Key','AREA'),(-1,-1,2))
    light.data.energy=110*w*w
    light.data.size=w
    sc.render.filepath=base+'../../../output/LakeLifeArt/tripo-normalized.png'
    bpy.ops.render.render(write_still=True,scene=sc.name)
finally:
    bpy.context.window.scene=old
    bpy.data.batch_remove(ids=list(snapshot()-before)+[sc])
