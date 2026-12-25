"""기존 프리팹에 쓰이는 모델의 원점 기준 경계와 구성 확인."""
from pathlib import Path
from mathutils import Vector
import bpy
root=Path(__file__).resolve().parents[3]
world=root/'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring'
stone=root/'Assets/08.Models/WorldCities/Stonegate'
for path in (stone/'Deco_Well.fbx',stone/'Castle_Tower_Corner.fbx',world/'House_Tile_D_Explore.fbx'):
    scene=bpy.data.scenes.new(path.stem)
    bpy.context.window.scene=scene
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    for ob in scene.objects:
        if ob.type!='MESH':continue
        pts=[ob.matrix_world@Vector(p) for p in ob.bound_box]
        print(ob.name,len(ob.data.loop_triangles),[tuple(round(fn(p[i] for p in pts),3) for i in range(3)) for fn in [min,max]])
