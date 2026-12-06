"""라이브러리로 내보낸 각 건물을 바로 편집 가능한 독립 씬으로 저장한다."""
import bpy
import sys
from pathlib import Path

folder = Path(__file__).resolve().parent / 'Export'
targets=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
for path in ([folder/(name+'.blend') for name in targets] if targets else sorted(folder.glob('RB_*.blend'))):
    bpy.ops.wm.open_mainfile(filepath=str(path))
    scene = bpy.data.scenes[path.stem]
    bpy.context.window.scene = scene
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(path), compress=True)

