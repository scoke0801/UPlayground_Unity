"""머리, 얼굴, 옷을 함께 확인하는 정면·사선·측면과 감정 사진. 그림은 모델에서 직접 렌더한다."""
from pathlib import Path
import sys,bpy
sys.path.insert(0,str(Path(__file__).resolve().parent))
from dew_studio import camera,out,configure
from dew_pose import pose
assert bpy.app.background

expressions={
    'Calm':({},(0,0)),
    'Petal':({'Smile':.61,'BrowUp':.13,'Blink_Left':.047,'Blink_Right':.047},(8,-1.5)),
    'Kind':({'Smile':.76,'BrowUp':.11,'Blink_Left':.071,'Blink_Right':.071},(0,0)),
    'Joy':({'Smile':1,'Blink_Left':1,'Blink_Right':1},(8,-2)),
    'Frown':({'Angry':1,'BrowDown':.08},(-6,1)),
    'Sad':({'Sad':.94},(6,4)),
    'Oh':({'Surprise':1},(0,-2)),
    'Talk':({'A':.68,'Smile':.5},(-6,0)),
    'Wink':({'Blink_Left':1,'Smile':.87,'BrowUp':.22},(6,-1)),
    'Rest':({'Blink_Left':1,'Blink_Right':1},(0,0))
}
def paper(sc):
    # 창 좌표로 만든 배경은 인물의 색이나 윤곽을 보정하지 않는다.
    sc.world=bpy.data.worlds.new('Rice paper')
    sc.world.use_nodes=True
    nt=sc.world.node_tree
    bg=next(n for n in nt.nodes if n.type=='BACKGROUND')
    uv=nt.nodes.new('ShaderNodeTexCoord')
    dist=nt.nodes.new('ShaderNodeVectorMath');dist.operation='DISTANCE'
    dist.inputs[1].default_value=(.42,.54,0.)
    tone=nt.nodes.new('ShaderNodeValToRGB')
    tone.color_ramp.elements[0].color=(.918,.811,.744,1)
    tone.color_ramp.elements[1].color=(.493,.425,.477,1)
    tone.color_ramp.elements[1].position=.84
    tone.color_ramp.interpolation='EASE'
    nt.links.new(uv.outputs['Window'],dist.inputs[0])
    nt.links.new(dist.outputs['Value'],tone.inputs[0])
    nt.links.new(tone.outputs[0],bg.inputs['Color'])
    sc.render.film_transparent=False

def shoot(name,options=()):
    test=name!='Dew'
    dst=Path('output/dew').resolve() if test else out
    path=dst/(name+'.blend' if test else 'Maehwa.blend')
    bpy.ops.wm.open_mainfile(filepath=str(path))
    sc=bpy.context.scene
    sc.render.resolution_percentage=100
    sc.cycles.samples=5 if test else 32
    configure(sc)
    sc.render.use_persistent_data=True
    sc.view_settings.view_transform='Standard'
    paper(sc)
    sc.render.film_transparent=False
    sc.render.image_settings.file_format='PNG'
    sc.render.image_settings.color_mode='RGB'
    if not options:
        options=['Calm0','Calm45','Calm90','Calm-45','Calm-90','Petal22','Kind18','Joy20','Frown30','Sad-24','Oh0','Talk22','Wink-14','Rest0']
    for label in options:
        key=next(k for k in expressions if label.startswith(k))
        angle=int(label[len(key):])
        pose(sc,*expressions[key])
        camera(sc.camera,1.458,.194,angle)
        sc.camera.data.ortho_scale=.367 if key=='Calm' else .389 if key=='Petal' else .279
        sc.camera.location.z-=.029 if key=='Petal' else .02
        sc.render.resolution_x=sc.render.resolution_y=760 if test else 1600
        sc.render.filepath=str(dst/f'{name}_Card_{label}.png')
        assert 'FINISHED' in bpy.ops.render.render(write_still=True,scene=sc.name)
if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    shoot(args[0],args[1:])
