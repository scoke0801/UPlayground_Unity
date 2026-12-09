"""내보낸 FBX를 다시 읽어 건물별 바닥 높이·축·크기·UV·정문 통로를 검사한다."""
from pathlib import Path
import bpy
import json
from mathutils import Vector

root=Path(__file__).resolve().parent
audit={}
for path in sorted(root.glob('SM_Elf*.fbx')):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.fbx(filepath=str(path))
    objects=[obj for obj in bpy.context.selected_objects if obj.type=='MESH']
    corners=[obj.matrix_world@Vector(v) for obj in objects for v in obj.bound_box]
    extent=[round(max(p[i] for p in corners)-min(p[i] for p in corners),3) for i in range(3)]
    for obj in objects:
        obj.data.calc_loop_triangles()
    floor=next(obj for obj in objects if '_Floor' in obj.name)
    top=max((floor.matrix_world@Vector(v)).z for v in floor.bound_box)
    hits=[]
    for x in [-.85,0,.85]:
        for z in [.15,1.,1.85]:
            for obj in objects:
                local=obj.matrix_world.inverted()
                start=local@Vector((x,-extent[1]/2-.05,z))
                end=local@Vector((x,-1.50,z))
                hit=obj.ray_cast(start,(end-start).normalized(),distance=(end-start).length)[0]
                if hit:
                    hits.append([x,z,obj.name])
    data={'meshes':len(objects),'dimensions_m':extent,'triangles':sum(len(obj.data.loop_triangles) for obj in objects),
          'floor_top_m':round(top,4),'all_uv':all(len(obj.data.uv_layers)>0 for obj in objects),
          'all_material_slots_assigned':all(all(slot.material for slot in obj.material_slots) for obj in objects),
          'entrance_ray_hits':hits}
    audit[path.stem]=data
(root/'blender-fbx-check.json').write_text(json.dumps(audit,indent=2),encoding='utf-8')
