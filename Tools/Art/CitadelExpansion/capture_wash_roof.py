"""세탁장의 설비 간격과 창고 부속채의 처마를 접근 방향별로 촬영한다."""
import bpy,sys
from pathlib import Path
from mathutils import Vector

src,dest,name=sys.argv[sys.argv.index('--')+1:]
dest=Path(dest)
dest.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(Path(src)/(name+'.blend')))
sc=bpy.data.scenes[name]
bpy.context.window.scene=sc
sc.render.engine='CYCLES'
sc.cycles.samples=6
sc.render.resolution_x=768
sc.render.resolution_y=512
sc.render.resolution_percentage=100
sc.render.image_settings.file_format='JPEG'
# Unity의 한쪽 면 렌더링을 재현해 밑면이나 박공의 뒤집힌 면을 숨긴다.
for ma in {m for o in sc.objects if o.type=='MESH' for m in o.data.materials if m and m.use_nodes}:
    nt=ma.node_tree
    output=next((n for n in nt.nodes if n.type=='OUTPUT_MATERIAL' and n.is_active_output),None)
    if not output or not output.inputs['Surface'].links:continue
    shader=output.inputs['Surface'].links[0].from_socket
    g=nt.nodes.new('ShaderNodeNewGeometry')
    mix=nt.nodes.new('ShaderNodeMixShader')
    transparent=nt.nodes.new('ShaderNodeBsdfTransparent')
    nt.links.new(g.outputs['Backfacing'],mix.inputs[0])
    nt.links.new(shader,mix.inputs[1])
    nt.links.new(transparent.outputs[0],mix.inputs[2])
    nt.links.new(mix.outputs[0],output.inputs['Surface'])
camera=sc.camera
views={'RB_Warehouse': [('east',(12,1.9,6.3),(5.15,1.37,5.38),35),('west',(-1,1.8,6.6),(5.15,1.37,5.39),31),('rear',(8.1,9.7,6.8),(5.15,1.37,5.35),36),('front',(5.6,-6.6,5.9),(5.15,1.37,5.40),36),('below',(10.25,4.7,3.4),(5.15,1.37,5.6),28)],
       'RB_WashCourt':[('court',(4,-11,5.2),(0,-.2,1.25),32),('basin',(7.0,-5.5,3.3),(2.45,-.30,.90),32),('cloth',(-2.15,-6.9,2.3),(-2.45,-3.58,2.03),32)]}
for label,eye,look,lens in views[name]:
    camera.location=eye
    camera.rotation_euler=(Vector(look)-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.lens=lens
    sc.render.filepath=str(dest/(name+'-'+label+'.jpg'))
    bpy.ops.render.render(write_still=True,scene=sc.name)

