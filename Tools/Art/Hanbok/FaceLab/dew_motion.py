"""편집용 리그를 건드리지 않고 프레임마다 카메라·본·표정 키를 평가한다."""
from pathlib import Path
import sys,bpy
from math import pi,sin,cos,radians,exp
from mathutils import Vector,Matrix
assert bpy.app.background
sys.path.insert(0,str(Path(__file__).resolve().parent))
import dew_frames
from dew_studio import configure
from dew_portraits import paper
out=Path('ArtSource/Hanbok/FaceLab/Dew').resolve()
tmp=Path('output/dew').resolve()
bpy.ops.wm.open_mainfile(filepath=str(out/'Maehwa.blend'))
sc=bpy.context.scene
configure(sc)
paper(sc)
cam=sc.camera
rig=sc.objects['Hanbok']
keys=sc.objects['MH_Head'].data.shape_keys
sc.render.fps=30
sc.render.resolution_x=sc.render.resolution_y=1080
sc.render.resolution_percentage=100
sc.render.use_persistent_data=True
sc.cycles.samples=20
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.render.image_settings.compression=20
def pose(name,yaw,pitch,roll=0):
    p=rig.pose.bones[name]
    m=p.bone.matrix_local.to_3x3()
    rotate=Matrix.Rotation(radians(yaw),3,'Z')@Matrix.Rotation(radians(pitch),3,'X')@Matrix.Rotation(radians(roll),3,'Y')
    p.matrix_basis=(m.inverted()@rotate@m).to_4x4()
def view(deg,tilt,z,scale):
    target=Vector((0,0,z))
    cam.location=target+Vector((sin(radians(deg)),-cos(radians(deg)),tilt))*4
    cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=scale
def frame(name,f,n):
    a=2*pi*f/n
    if name=='Orbit':
        view(360*f/n,.04*sin(a*2),1.531,.373)
        return
    def close(mid):
        dt=f-mid
        return exp(-(dt/(1.98 if dt<0 else 2.95))**2)
    def pulse(mid,width):return .5+.5*cos(pi*min(1,abs(f-mid)/width))
    def sweep(points):
        for (start,p),(end,q) in zip(points,points[1:]):
            if start<=f<=end:return p+(q-p)*(.5-.5*cos(pi*(f-start)/(end-start)))
        raise ValueError(f)
    # 시선이 먼저 향하고 고개와 어깨가 따라간다. 양 끝 표정은 루프에서 이어진다.
    turn=sweep([(0,-12),(13,-10),(39,17),(50,15),(65,5),(86,-18),(107,-5),(135,7),(170,17),(207,-13),(240,-12)])
    nod=sweep([(0,1.4),(25,-2),(43,3.6),(57,0),(67,3),(87,4.3),(105,-4),(120,1),(145,-.8),(170,1.6),(187,-2),(211,2.5),(240,1.4)])
    tilt=2.1*cos(a*2)-2.3*pulse(41,18)+2.6*pulse(88,24)
    smile=sweep([(0,.59),(20,.18),(38,.99),(45,.99),(56,0),(183,0),(208,.96),(223,.55),(240,.59)])
    face={'Smile':smile,'Sad':.96*pulse(85,17),'BrowUp':.31*pulse(27,16),
          'Angry':.97*pulse(65,13),'Surprise':.98*pulse(106,14)}
    for i,key in enumerate('AIUEO'):face[key]=.97*pulse(127+15*i,12)
    gaze=sweep([(0,6),(12,5),(19,-5),(44,-6),(59,-1),(73,6),(93,5),(102,-1),(125,-3),(164,-6),(184,1),(197,7),(240,6)])
    for side in ['Left','Right']:
        face['Blink_'+side]=sum(close(j) for j in [16,42,96,167,219])
        pose(side+'Eye',gaze,.67*sin(4*a)-.53*nod+3.9*pulse(85,14))
    for k in keys.key_blocks[1:]:k.value=face.get(k.name,0)
    pose('Head',.77*turn,.76*nod,tilt)
    pose('Neck',.23*turn,.24*nod)
    pose('Chest',1.55*sin(a*2-.25),0)
    view(5*cos(a*2),.014*sin(2*a),1.53,.299)
def render(path):
    sc.render.filepath=str(path)
    assert 'FINISHED' in bpy.ops.render.render(write_still=True,scene=sc.name)
args=sys.argv[sys.argv.index('--')+1:]
# 렌더 결과가 손상된 구간은 시간축을 유지한 채 해당 프레임만 다시 계산한다.
span=next((tuple(map(int,a[7:].split('-'))) for a in args if a.startswith('--redo=')),None)
for name in [a for a in args if not a.startswith('--')]:
    if name=='Still':
        sc.cycles.samples=32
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
