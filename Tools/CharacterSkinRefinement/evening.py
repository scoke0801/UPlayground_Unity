"""uv run --with numpy --with pillow python Tools/CharacterSkinRefinement/evening.py
기존 갤러리의 직전 촬영과 새 저녁 촬영을 대조한다. 추가 비교용 사진은 변환하지 않는다.
"""
import csv
import json
import re
from pathlib import Path
from urllib.parse import quote

import numpy as np
from PIL import Image

from gallery import ROOT, PEOPLE
from metrics import FACE, color

OUT = ROOT / "output/CharacterSkinEvening"
FOLDERS = {"old": "../CharacterSkinRefinement/after", "lil": "lil", "now": "after", "snow": "snow"}
TIMES = ("1230", "1810", "1930", "2250")
EXTRA = {"1930_neck":"19:30 턱과 목", "1930_right":"19:30 사선", "1930_upper":"19:30 상반신",
         "1930_full":"19:30 전신", "2250_neck":"22:50 턱과 목", "2250_right":"22:50 사선",
         "0000_face":"자정", "indoor_face":"야간 실내", "lamp_face":"등불", "fx_face":"전투광"}


def log(folder):
    rows = (OUT / folder / "measure.txt").read_text(encoding="utf-8").splitlines()
    return {row.split()[0]: row for row in rows if "_" in row.split()[0]}


def samples(path, who):
    with Image.open(path) as image:
        image.load()
        scale = image.height / 720
        assert image.width == 480 * scale
        points = FACE[who]
        regions = {"왼볼": (points[1], 7), "오른볼": (points[2], 7), "코끝": (points[3], 5),
                   "입술": (points[4], 4), "목": (points[6], 5)}
        output = {}
        for name, ((x, y), size) in regions.items():
            rect = [round(k * scale) for k in (x-size, y-size, x+size, y+size)]
            rgb = np.asarray(image.crop(rect)).reshape(-1,3)
            output[name] = np.median(rgb, axis=0)
        output["양볼"] = (output["왼볼"] + output["오른볼"]) / 2
        return output


def build():
    rows = []
    info = {}
    guide = (ROOT/"docs/work-status/player-skin.md").read_text(encoding="utf-8")
    refs = dict(re.findall(r"\| \[(\w+)\]\(.+?\) \| (\d+ \d+ \d+) →",guide))
    logs = {key:log(folder) for key, folder in FOLDERS.items()}
    for who, (name, ref, x, y, scale, _) in PEOPLE.items():
        assert (ROOT/ref).is_file()
        reference = np.array([list(map(float,refs[name].split()))])
        ref_lab = color(reference)[1][0]
        p = info[who] = dict(name=name, art="../../"+quote(ref), center=[x,y,scale], shots={}, extra={})
        for time in TIMES:
            key = who + "_" + time + "_face"
            views = p["shots"][time] = {}
            for group, folder in FOLDERS.items():
                if group=="snow" and who!="Seolhwa":
                    continue
                assert logs[group][key] == logs["now"][key], key
                path = folder + "/" + key + ".jpg"
                for part, rgb in samples(OUT/path, who).items():
                    lum, lab = color(rgb[None,:])
                    delta = round(float(np.linalg.norm(lab[0]-ref_lab)),2) if part=="양볼" else ""
                    rows.append([name,time,group,part,*rgb,round(lum[0],5),*lab[0].round(3),path,delta])
                    if part=="양볼":
                        views[group] = [path,round(lum[0],3),delta]
        for code in EXTRA:
            key = who+"_"+code
            paths = p["extra"][code] = []
            for group in ("old", "now"):
                if key in logs[group]:
                    assert logs[group][key]==logs["now"][key]
                    path = FOLDERS[group]+"/"+key+".jpg"
                    with Image.open(OUT/path) as photo:
                        photo.load()
                    paths.append(path)
    with (OUT/"comparison.csv").open("w",newline="",encoding="utf-8-sig") as stream:
        writer=csv.writer(stream)
        writer.writerow(["인물","시각","구분","부위","R","G","B","선형 Y","L*","a*","b*","사진","원화 볼과 ΔE76"])
        writer.writerows(rows)
    for time in TIMES:
        for group in FOLDERS:
            values=[r[7:11] for r in rows if r[1:4]==[time,group,"양볼"]]
            print(time,group,len(values),np.mean(values,axis=0).round(4))
    data=json.dumps(dict(people=info,extra=EXTRA),ensure_ascii=False).replace("<",r"\u003c")
    html=Path(__file__).with_name("evening.html").read_text(encoding="utf-8")
    (OUT/"index.html").write_text(html.replace("__DATA__",data),encoding="utf-8")


if __name__=="__main__":
    build()
