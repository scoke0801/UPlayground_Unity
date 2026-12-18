"""표정과 시선이 겹치는 구간을 촬영한다."""
from pathlib import Path
import bpy,sys
from mathutils import Matrix
from math import radians
sys.path.insert(0,str(Path(__file__).resolve().parent))
from dew_studio import load,camera,out
def pose(sc,weights,look=(0,0)):
    for k in sc.objects['MH_Head'].data.shape_keys.key_blocks[1:]:
        k.value=weights.get(k.name,0)
    for name in ['LeftEye','RightEye']:
        p=sc.objects['Hanbok'].pose.bones[name]
        m=p.bone.matrix_local.to_3x3()
        p.matrix_basis=(m.inverted()@Matrix.Rotation(radians(look[0]),3,'Z')@Matrix.Rotation(radians(look[1]),3,'X')@m).to_4x4()
    bpy.context.view_layer.update()
def shoot(name):
    sc,h,hair,info,vs,low,H=load(name)
    test=name.startswith('trial')
    dst=Path('output/dew').resolve() if test else out
    sc.render.resolution_x=sc.render.resolution_y=640 if test else 1200
    sc.cycles.samples=4 if test else 20
    items=[('Blink',0),('Half',0),('Smile',0),('A',0),('A',75),('Blink',75),('O',45),('Sad',0),('Look',35),('LookBack',-35),('Angry',0),('Surprise',0),('Joy',20)]
    if not test:items+=[(k,0) for k in ('Open','I','U','E','O','BrowUp','BrowDown','Blink_Left','Blink_Right')]+[('Smile',60),('Blink',45),('Speech',35),('LookUp',0),('LookDown',0)]
    if not test:
        items.extend((key,az) for key in ('ClosedLeft','ClosedRight') for az in (0,75,-75))
    for key,az in items:
        expr={key:1}
        if key in ('Blink','Half','Joy'):expr=dict(Blink_Left=.5 if key=='Half' else 1,Blink_Right=.5 if key=='Half' else 1,Smile=float(key=='Joy'))
        if key=='Speech':expr=dict(A=.7,Smile=.28,BrowUp=.3)
        gaze={'Look':(9,3),'LookBack':(-9,-4),'LookUp':(0,-7),'LookDown':(0,7)}.get(key,(0,0))
        if key.startswith('Closed'):
            expr=dict(Blink_Left=1,Blink_Right=1)
            gaze=(-9,-4) if key=='ClosedLeft' else (9,3)
        pose(sc,expr,gaze)
        for o in hair:o.hide_render=test
        camera(sc.camera,low,H,az)
        sc.camera.data.ortho_scale=.217
        sc.camera.location.z-=.021
        sc.render.filepath=str(dst/f'{name}_{key}{az}.png')
        bpy.ops.render.render(write_still=True,scene=sc.name)
if __name__=='__main__':shoot(sys.argv[-1])
