"""마구간 접지와 창고 처마를 같은 눈높이에서 전후 비교한다."""
import bpy
import sys
from pathlib import Path
from mathutils import Vector

source,destination=map(Path,sys.argv[sys.argv.index('--')+1:])
destination.mkdir(parents=True,exist_ok=True)
views={
    'RB_Stable': [('watering',(-6.18,-7.5,1.40),(-4.65,-1.55,.62),36),('rail',(-3.98,-3.33,1.16),(-3.71,.48,.94),30)],
    'RB_Warehouse': [('eaves',(-11.5,-6.22,2.70),(-5.20,-.05,3.94),32)]}
for name,shots in views.items():
    bpy.ops.wm.open_mainfile(filepath=str(source/(name+'.blend')))
    scene=bpy.data.scenes[name]
    bpy.context.window.scene=scene
    bpy.ops.mesh.primitive_plane_add(size=90,location=(0,0,-.004))
    ground=bpy.context.object
    mat=bpy.data.materials.new('비교용 평탄 지면')
    mat.diffuse_color=(.20,.20,.18,1)
    ground.data.materials.append(mat)
    scene.cycles.samples=8
    scene.render.resolution_percentage=90
    scene.render.image_settings.file_format='JPEG'
    for label,eye,target,lens in shots:
        cam=scene.camera
        cam.location=eye
        cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler()
        cam.data.lens=lens
        scene.render.filepath=str(destination/(name+'-'+label+'.jpg'))
        bpy.ops.render.render(write_still=True,scene=scene.name)

