"""성채 점포에 공통으로 붙이는 내부 반자와 도리 위 마감."""
from pathlib import Path
import bpy

out=Path(__file__).resolve().parent
module={'__file__':str(out/'build_shops.py'),'__name__':'shop_library'}
exec(compile((out/'build_shops.py').read_text('utf-8'),str(out/'build_shops.py'),'exec'),module)
module.update(group='Ceiling',geo={})
box=module['box']

# 길드 건물 원점은 완성 바닥 높이. 3.58m 널 아래로 장선과 대들보가 내려온다.
for bay in range(4):
    x0=-5.04+bay*2.52
    for row in range(24):
        y=-3.82+(row+.5)*7.64/24
        box('Oak',x0+1.26,y,3.633,2.515,7.64/24-.004,.096)
    for i in range(1,4):
        x=x0+i*.63
        box('Oak',x,0,3.565,.092,7.64,.11)
for x in [-4.93,-2.47,0,2.47,4.93]:
    box('Timber',x,0,3.50,.19,7.66,.25)
    for side in [-1,1]:
        box('Oak',x,side*3.48,3.45,.30,.48,.16)
# 판재 이음새와 가장자리의 역광을 막는 배면 판, 벽 도리 안쪽 수평 띠.
box('Timber',0,0,3.70,10.09,7.65,.065)
for side in [-1,1]:
    box('Timber',side*5.015,0,3.665,.09,7.67,.20)
    box('Timber',0,side*3.795,3.655,10.08,.12,.18)


def run():
    previous=bpy.context.window.scene
    scene=bpy.data.scenes.new('CitadelShopCeiling')
    try:
        bpy.context.window.scene=scene
        mats={}
        for suffix in ['Oak','Timber']:
            mat=bpy.data.materials.get('Guild_'+suffix)
            if mat is None:
                with bpy.data.libraries.load(str(module['GUILD']/'CitadelGuildHall.blend')) as (src,dst):
                    dst.materials=['Guild_'+suffix]
                mat=dst.materials[0]
            mats[suffix]=mat
        obs=module['build_meshes'](scene,module['geo'],mats)
        bpy.ops.object.select_all(action='DESELECT')
        for o in obs:o.select_set(True)
        bpy.context.view_layer.objects.active=obs[0]
        bpy.ops.export_scene.fbx(filepath=str(out/'CitadelShopCeiling.fbx'),use_selection=True,
            object_types={'MESH'},axis_forward='Z',axis_up='Y',apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False)
        bpy.data.libraries.write(str(out/'CitadelShopCeiling.blend'),{scene},fake_user=True,compress=True)
        return scene,obs
    finally:
        bpy.context.window.scene=previous


if __name__=='__main__':
    run()
