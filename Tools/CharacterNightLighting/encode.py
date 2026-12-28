"""원본 프레임을 순서대로 H.264로 묶고 전체 디코딩을 확인한다."""
from pathlib import Path
import subprocess
import sys
from imageio_ffmpeg import get_ffmpeg_exe

root = Path(__file__).resolve().parents[2] / 'output/CharacterNightLighting'
ffmpeg = get_ffmpeg_exe()
for movie in sys.argv[1:]:
    frames = sorted((root / movie).glob('*.jpg'))
    if not frames:
        raise FileNotFoundError(movie)
    prefix = frames[0].stem.rstrip('0123456789')
    assert [f.stem for f in frames] == [f'{prefix}{n:04}' for n in range(len(frames))]
    dest = str(root / (movie + '.mp4'))
    subprocess.run([ffmpeg, '-loglevel', 'error', '-y', '-framerate', '30', '-i',
                    str(root / movie / (prefix+'%04d.jpg')), '-threads','4','-c:v','libx264',
                    '-preset','fast','-crf','16','-pix_fmt','yuv420p','-movflags','+faststart',dest],check=True)
    subprocess.run([ffmpeg,'-loglevel','error','-xerror','-i',dest,'-f','null','-'],check=True)
    print(movie,len(frames))
