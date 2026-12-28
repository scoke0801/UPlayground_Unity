"""uv run --with imageio-ffmpeg python Tools/CharacterSkinRefinement/encode.py frames [live]"""
from pathlib import Path
import subprocess as sp
import sys
from imageio_ffmpeg import get_ffmpeg_exe

root=Path(__file__).resolve().parents[2]/'output/CharacterSkinRefinement'
dest=root/'videos'
dest.mkdir(exist_ok=True)
exe=get_ffmpeg_exe()
for folder in sys.argv[1:]:
    raw=root/folder
    for prefix in sorted(set(f.stem[:-4] for f in raw.glob('*.jpg'))):
        files=sorted(raw.glob(prefix+'????.jpg'))
        name=prefix.rsplit('_',2)[0] if prefix else folder
        if not files or len(files)<(90 if prefix else 60):continue
        assert all(f.stem==prefix+str(i).zfill(4) for i,f in enumerate(files))
        target=dest/(name+'.mp4')
        if target.exists() and target.stat().st_mtime>files[-1].stat().st_mtime:continue
        sp.run([exe,'-loglevel','error','-y','-framerate','30','-i',str(raw/(prefix+'%04d.jpg')),
                '-threads','5','-c:v','libx264','-preset','veryfast','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart',str(target)],check=True)
        sp.run([exe,'-loglevel','error','-xerror','-i',str(target),'-f','null','-'],check=True)
        print(name,len(files),flush=True)
