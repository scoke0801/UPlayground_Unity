"""편집용 Blender 파일을 저장한 뒤 메모리에서만 Unity용 재질과 정점 색상을 정리한다."""
import bpy
from pathlib import Path

def fbx(out):
    assert bpy.app.background
    sc=bpy.context.scene
    # Unity가 첫 번째 색상만 받더라도 외곽선 굵기가 정확해야 한다. 홍조는 이미 얼굴 텍스처에 있다.
    for name in ('MH_Head','MH_Hair'):
        layers=sc.objects[name].data.color_attributes
        if 'Blush' in layers:layers.remove(layers['Blush'])
        assert list(layers.keys())==['Stroke']
        # lilToon의 알파 모드는 RGB를 접선 공간 노멀로 사용한다. 기본 노멀을 유지하는 R 모드로 전달한다.
        for vertex in layers['Stroke'].data:
            width=vertex.color[3]
            vertex.color_srgb=(width,1.,1.,width)
    bpy.ops.object.select_all(action='DESELECT')
    for ob in sc.objects:
        if ob.type in ('ARMATURE','MESH'):ob.select_set(True)
    bpy.context.view_layer.objects.active=sc.objects['Hanbok']
    for name in ['Silk_Garment','Silk_Portrait','Dew_Hair']:
        nt=bpy.data.materials[name].node_tree
        nt.nodes.clear()
        tx=nt.nodes.new('ShaderNodeTexImage')
        tx.image=bpy.data.images.load(str(out/(name+'.png')),check_existing=False)
        bs=nt.nodes.new('ShaderNodeBsdfPrincipled')
        bs.inputs['Roughness'].default_value=.78
        nt.links.new(tx.outputs[0],bs.inputs['Base Color'])
        nt.links.new(bs.outputs[0],nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    assert 'FINISHED' in bpy.ops.export_scene.fbx(filepath=str(out/'Maehwa.fbx'),use_selection=True,
        axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,
        use_mesh_modifiers=False,path_mode='RELATIVE',apply_scale_options='FBX_SCALE_UNITS')
if __name__=='__main__':
    assert bpy.app.background
    dst=Path('ArtSource/Hanbok/FaceLab/Dew').resolve()
    bpy.ops.wm.open_mainfile(filepath=str(dst/'Maehwa.blend'))
    fbx(dst)
