"""원본을 저장하지 않고 기본 얼굴과 헤어를 정사영으로 촬영한다."""
import bpy
from mathutils import Vector
from math import radians, sin, cos
from pathlib import Path

out=Path('ArtSource/Hanbok/FaceLab/Petal').resolve()
out.mkdir(exist_ok=True)
if not bpy.app.background:
    raise RuntimeError('백그라운드 실행 전용')
for name,sub,file in [('Nenmir','Nenmir','FBX/MB_Nenmir.fbx'),('Bokusei','ROKO SHOP/Bokusei','00_FBX/Bokusei.fbx')]:
    folder=Path('Assets/ExternalAssets/Character',sub).resolve()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(folder/file),use_anim=False)
    sc=bpy.context.scene
    sc.render.engine='CYCLES'
    sc.cycles.samples=8
    sc.cycles.use_denoising=False
    sc.view_settings.view_transform='Standard'
    sc.render.resolution_x=sc.render.resolution_y=800
    sc.render.resolution_percentage=100
    sc.world=bpy.data.worlds.new('Studio')
    sc.world.color=(.38,.34,.39)
    body=bpy.data.objects['Body']
    low=min((body.matrix_world@v.co).z for v in body.data.vertices)
    height=max((body.matrix_world@v.co).z for v in body.data.vertices)-low
    hair=[]
    for o in sc.objects:
        if o.type!='MESH':
            continue
        o.hide_render=o!=body
        if 'Hair' in o.name:
            hair.append(o)
        if o==body or o in hair:
            print('OBJECT',o.name,[m.name for m in o.data.materials])
    for mat in list(bpy.data.materials):
        if 'Face' not in mat.name and 'Hair' not in mat.name:
            continue
        typ='Hair' if 'Hair' in mat.name else 'FaceParts' if 'Parts' in mat.name else 'Face'
        print('MAT',mat.name,typ)
        mat.use_nodes=True
        nt=mat.node_tree
        nt.nodes.clear()
        def node(t):
            return nt.nodes.new('ShaderNode'+t)
        def tex(key):
            f=next(f for f in folder.rglob('Tx_'+name+'_'+key+'.*') if f.suffix in ['.tga','.png'])
            n=node('TexImage')
            n.image=bpy.data.images.load(str(f),check_existing=True)
            return n.outputs[0]
        link=nt.links.new
        em=node('Emission')
        link(tex(typ),em.inputs[0])
        color=em.outputs[0]
        if typ!='Face':
            mix=node('MixShader')
            link(tex(typ+'_Opacity'),mix.inputs[0])
            link(node('BsdfTransparent').outputs[0],mix.inputs[1])
            link(color,mix.inputs[2])
            color=mix.outputs[0]
        link(color,node('OutputMaterial').inputs[0])
    bpy.ops.object.camera_add()
    cam=sc.camera=bpy.context.object
    cam.data.type='ORTHO'
    cam.data.ortho_scale=height*1.20
    target=Vector((0,-height*.02,low+height*.48))
    for style in ['FaceOnly','WithHair']:
        for o in hair:
            o.hide_render=style=='FaceOnly'
        for key,deg in [('front',0),('right',45),('side',90),('left',-45)]:
            a=radians(deg)
            cam.location=target+Vector((sin(a),-cos(a),0))*4
            cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
            sc.render.filepath=str(out/f'{name}_{style}_{key}.png')
            bpy.ops.render.render(write_still=True)
