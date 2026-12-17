"""편집용 리그를 건드리지 않고 프레임마다 카메라·본·표정 키를 평가한다."""
from pathlib import Path
import sys,bpy
from math import pi,sin,cos,radians,exp
from mathutils import Vector,Matrix
assert bpy.app.background
sys.path.insert(0,str(Path(__file__).resolve().parent))
import dew_frames
out=Path('ArtSource/Hanbok/FaceLab/Dew').resolve()
tmp=Path('output/dew').resolve()
bpy.ops.wm.open_mainfile(filepath=str(out/'Maehwa.blend'))
sc=bpy.context.scene
cam=sc.camera
rig=sc.objects['Hanbok']
keys=sc.objects['MH_Head'].data.shape_keys
sc.render.fps=30
sc.render.resolution_x=sc.render.resolution_y=1080
sc.render.resolution_percentage=100
sc.render.use_persistent_data=True
sc.cycles.samples=8;sc.cycles.use_denoising=False
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.render.image_settings.compression=20
def pose(name,yaw,pitch):
    p=rig.pose.bones[name]
    m=p.bone.matrix_local.to_3x3()
    p.matrix_basis=(m.inverted()@Matrix.Rotation(radians(yaw),3,'Z')@Matrix.Rotation(radians(pitch),3,'X')@m).to_4x4()
def view(deg,tilt,z,scale):
    target=Vector((0,0,z))
    cam.location=target+Vector((sin(radians(deg)),-cos(radians(deg)),tilt))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=scale
def frame(name,f,n):
    a=2*pi*f/n
    if name=='Orbit':
        view(360*f/n,.065*sin(a*2),1.544,.348)
        return
    def peak(mid,width):return exp(-((f-mid)/width)**2)
    def pulse(mid,width):return .5+.5*cos(pi*min(1,abs(f-mid)/width))
    face={'Smile':.95*pulse(39,33)+.68*pulse(208,26),'Sad':.9*pulse(85,18),
          'BrowUp':.5*pulse(27,16),'Angry':.83*pulse(65,14),'Surprise':.88*pulse(106,13)}
    for i,key in enumerate('AIUEO'):face[key]=.97*pulse(127+15*i,12)
    for side in ['Left','Right']:
        face['Blink_'+side]=sum(peak(j,2.38) for j in [16,42,96,167,219])
        pose(side+'Eye',6*sin(a*3)+1.4*sin(a*5),3*sin(4*a))
    for k in keys.key_blocks[1:]:k.value=face.get(k.name,0)
    pose('Head',16*sin(a*2),3*sin(3*a))
    pose('Neck',5*sin(a*2),1.45*sin(3*a))
    pose('Chest',2*sin(a*2),0)
    view(-9*sin(a),.018*sin(2*a),1.535,.294)
def render(path):
    sc.render.filepath=str(path)
    assert 'FINISHED' in bpy.ops.render.render(write_still=True,scene=sc.name)
args=sys.argv[sys.argv.index('--')+1:]
# 렌더 결과가 손상된 구간은 시간축을 유지한 채 해당 프레임만 다시 계산한다.
span=next((tuple(map(int,a[7:].split('-'))) for a in args if a.startswith('--redo=')),None)
for name in [a for a in args if not a.startswith('--')]:
    if name=='Still':
        sc.cycles.samples=16
        for label,angle,tilt,z,size in [('Portrait',22,.025,1.479,.453),('Neck',90,0,1.495,.404),('Back',155,.21,1.505,.451),('Full',0,0,.862,1.88),('Side',-90,.04,1.255,1.037),('Braid',170,.07,1.21,1.122),('Right',-45,.015,1.477,.425)]:
            view(angle,tilt,z,size);sc.render.resolution_x=sc.render.resolution_y=1920
            render(out/(label+'.png'))
        continue
    folder=dew_frames.folder(name)
    n={'Orbit':210,'Expression':240}[name]
    print('FRAME_DIR',str(folder),flush=True)
    for i in range(n):
        path=folder/f'{i:04d}.png'
        if span:
            if not span[0]<=i<=span[1]:continue
        elif path.exists() and path.read_bytes()[-8:-4]==b'IEND':continue
        frame(name,i,n)
        render(path)
