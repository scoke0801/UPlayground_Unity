"""독립 FBX의 충돌·가시 메시, 삼각형 수, UV, 마커와 재질을 다시 읽는다."""
import bpy
import json
import sys
from pathlib import Path

folder=Path(__file__).resolve().parent/'Export'
names=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
files=[folder/(name+'.fbx') for name in names] if names else sorted(folder.glob('RB_*.fbx'))
audit=[]
for path in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    objects=bpy.context.scene.objects
    visible=[obj for obj in objects if obj.name.startswith('VIS_')]
    markers={obj.name:list(obj.matrix_world.translation) for obj in objects if obj.type=='EMPTY'}
    entry=dict(name=path.stem,tris=sum(sum(len(face.vertices)-2 for face in obj.data.polygons) for obj in visible),
        colliders=sum(obj.name.startswith('COL_') for obj in objects),missingUV=[obj.name for obj in visible if not obj.data.uv_layers],
        anchors=markers,materials=sorted({slot.material.name.split('.')[0] for obj in visible for slot in obj.material_slots if slot.material}))
    assert entry['tris'] and entry['colliders'] and not entry['missingUV'] and 'Entry' in markers,path.stem
    audit.append(entry)
target=folder/('annex-fbx-audit.json' if names else 'fbx-audit.json')
target.write_text(json.dumps(audit,indent=2),encoding='utf-8')

