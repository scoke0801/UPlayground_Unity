"""uv run --with numpy --with imageio-ffmpeg --with pillow python Tools/CharacterSkinRefinement/motion.py
정면 영상의 목 중앙 고정 창에서 연속 프레임의 최대 변화 시점을 찾아 원본으로 재확인한다.
"""
import csv
from imageio_ffmpeg import read_frames
import numpy as np
from metrics import FRONT, ROOT, color

with (ROOT/"motion.csv").open("w", encoding="utf-8-sig", newline="") as stream:
    writer = csv.writer(stream)
    writer.writerow(["영상", "x", "y", "프레임", "선형Y", "a*", "이전과ΔE76"])
    for person, paths in FRONT.items():
        x0, chin, collar = paths[1]
        for kind in ["pose", "light", "time"]:
            clip = f"{person}_{kind}.mp4"
            frames = read_frames(str(ROOT/"videos"/clip), output_params=["-vf","scale=480:720","-threads","3"])
            meta = next(frames)
            assert meta['fps'] == 30 and meta['source_size'] == (1440, 2160)
            scale = 1.04/1.36 if kind == 'pose' else 1
            x = round(240 + (x0-240)*scale)
            y = round(360 + ((chin+collar)/2-360)*scale)
            rgb = []
            for frame in frames:
                view = np.frombuffer(frame, dtype=np.uint8).reshape(720, 480, 3)
                rgb.append(np.median(view[y-4:y+5, x-4:x+5], axis=(0,1)))
            assert len(rgb)==90
            lum, lab = color(np.array(rgb))
            delta = np.linalg.norm(np.diff(lab, axis=0, prepend=lab[:1]), axis=1)
            print(clip, delta.argmax(), round(delta.max(), 3), flush=True)
            for i, d in enumerate(delta):
                writer.writerow([clip, x, y, i, round(lum[i], 6), round(lab[i,1], 4), round(d, 4)])
