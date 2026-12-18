"""30fps 프레임 전수 확인과 H.264 인코딩, 디코딩 확인. Pillow, numpy, imageio-ffmpeg 필요."""
from pathlib import Path
from PIL import Image
import imageio_ffmpeg as ff
import numpy as np
import subprocess,json,sys,shutil,hashlib,dew_frames
tmp=Path('output/dew')
out=Path('ArtSource/Hanbok/FaceLab/Dew')
for name in sys.argv[1:]:
    n={'Orbit':210,'Expression':240}[name]
    folder=dew_frames.folder(name)
    frames=[]
    for i in range(n):
        with Image.open(folder/f'{i:04d}.png') as im:
            assert im.size==(1080,1080)
            im.thumbnail((144,144))
            frames.append(np.asarray(im.convert('RGB')))
    f=np.array(frames,dtype='f')
    diff=abs(f-np.roll(f,1,axis=0)).mean(axis=(1,2,3))
    assert f.std(axis=(1,2,3)).min()>8
    # 재질 캐시가 유실된 프레임에서는 의상만 남아 전체 명암 검사를 통과할 수 있다.
    dark=(f[:,16:118,14:130,:].max(axis=3)<8).mean(axis=(1,2))
    assert dark.max()<.10,(name,'검은 영역',np.where(dark>=.10)[0])
    assert diff.max()<13,(name,'프레임 불연속',np.where(diff>=13)[0])
    for batch in range((n+59)//60):
        sheet=Image.new('RGB',(1440,864))
        for i,p in enumerate(frames[batch*60:batch*60+60]):
            sheet.paste(Image.fromarray(p),(144*(i%10),144*(i//10)))
        sheet.save(tmp/f'{name}{batch}.jpg',quality=94)
    dst=out/(name+'.mp4')
    if not dst.exists() or dst.stat().st_mtime<max(p.stat().st_mtime for p in folder.glob('*.png')):
        subprocess.run([ff.get_ffmpeg_exe(),'-v','error','-y','-framerate','30','-i',str(folder/'%04d.png'),
        '-frames:v',str(n),'-an','-c:v','libx264','-pix_fmt','yuv420p','-crf','15','-preset','medium','-threads','3',
        '-movflags','+faststart',str(dst)],check=True)
    reader=ff.read_frames(str(dst),output_params=['-s','144x144','-threads','2'])
    m=next(reader)
    errors=[]
    for i,raw in enumerate(reader):
        errors.append(float(abs(np.frombuffer(raw,'uint8').reshape(144,144,3)-f[i]).mean()))
    assert len(errors)==n and m['fps']==30 and m['source_size']==(1080,1080)
    info=dict(frames=n,fps=30,width=1080,height=1080,seconds=n/30,mean_change=float(diff.mean()),max_change=float(diff.max()),
              fastest=int(diff.argmax()),loop_change=float(diff[0]),max_codec_error=max(errors),max_dark=float(dark.max()))
    # 재생 전에도 프레임 표시와 같은 시점의 표정과 카메라를 보여 준다.
    first=folder/'0000.png'
    shutil.copyfile(first,out/(name+'Start.png'))
    info['frame0_sha256']=hashlib.sha256(first.read_bytes()).hexdigest()
    info['mp4_sha256']=hashlib.sha256(dst.read_bytes()).hexdigest()
    print(name,info)
    (out/(name+'.json')).write_text(json.dumps(info,indent=2))
