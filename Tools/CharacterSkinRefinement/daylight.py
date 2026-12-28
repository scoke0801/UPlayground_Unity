"""uv run --with numpy --with pillow python Tools/CharacterSkinRefinement/daylight.py

격리 Play의 Capture.csx로 original(변경 전), after(적용 후)를 같은 자세로 촬영한다.
기준은 사용자가 지정한 기존 저녁 갤러리의 인물별 12:30 정면이다.
"""
import csv
import json
import sys
from pathlib import Path
from urllib.parse import quote

import numpy as np

from evening import OUT as EVENING, PEOPLE, color, samples


OUT = EVENING.parent / "CharacterSkinStable"
SCENES = {
    "1230_face": "12:30", "1810_face": "18:10", "1930_face": "19:30", "2250_face": "22:50",
    "0000_face": "자정", "0500_face": "05:00", "0800_face": "08:00", "1240_face": "낮 실내",
    "indoor_face": "밤 실내", "lamp_face": "등불", "fx_face": "전투광", "back_face": "강한 역광",
    "dark_face": "주광·보조광 끔", "1930_neck": "19:30 턱과 목", "2250_right": "22:50 사선",
    "1930_upper": "19:30 상반신", "1930_full": "19:30 전신",
}


def capture_source(folder):
    """격리 세션의 execute_code 본문을 만든다. 두 촬영 사이에 셰이더를 변경한다."""
    source = Path(__file__).with_name("Capture.csx").read_text(encoding="utf-8")
    shots = " ".join(f"{who}_{scene}" for who in PEOPLE for scene in SCENES)
    return (source.replace("CharacterSkinRefinement", OUT.name)
            .replace("BATCH", folder).replace("HEIGHT", "1440").replace("SHOTS", shots)
            .replace('if(!settled && (scene=="pose"||scene=="talk"||scene=="idle"))', 'if(!settled)'))


def captures(folder):
    lines = (OUT / folder / "measure.txt").read_text(encoding="utf-8").splitlines()
    assert lines[-1] == f"끝 {len(PEOPLE) * len(SCENES)}"
    keys = {f"{who}_{scene}" for who in PEOPLE for scene in SCENES}
    return {line.split()[0]: line for line in lines if line and line.split()[0] in keys}


def build():
    before, after = captures("original"), captures("after")
    people, rows = {}, []
    for who, (name, art, x, y, scale, _) in PEOPLE.items():
        ref = EVENING / "after" / f"{who}_1230_face.jpg"
        reference = samples(ref, who)
        shots = {}
        assert (OUT.parent.parent / art).is_file(), art
        ref_y = color(reference["양볼"][None, :])[0][0]
        people[who] = [name, "../../"+quote(art), x, y, scale, round(ref_y, 3), shots]
        for scene in SCENES:
            key = who + "_" + scene
            assert before[key] == after[key], key
            shots[scene] = []
            for folder in ("original", "after"):
                path = OUT / folder / (key+".jpg")
                assert path.is_file()
                if not scene.endswith("_face"):
                    continue
                for part, rgb in samples(path, who).items():
                    lum, lab = color(np.array([reference[part], rgb]))
                    delta = float(np.linalg.norm(lab[1]-lab[0]))
                    rows.append([name, SCENES[scene], folder, part, *rgb, round(lum[1], 5), round(delta, 3)])
                    if part == "양볼":
                        shots[scene].append([round(lum[1], 3), round(delta, 2)])
    with (OUT/"comparison.csv").open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.writer(f)
        writer.writerow(["인물", "조건", "촬영", "부위", "R", "G", "B", "선형 Y", "기존 12:30 대비 ΔE76"])
        writer.writerows(rows)
    data = json.dumps([people, SCENES], ensure_ascii=False)
    html = Path(__file__).with_suffix(".html").read_text(encoding="utf-8")
    (OUT/"index.html").write_text(html.replace("__DATA__", data), encoding="utf-8")
    for scene in SCENES:
        values = [p[-1][scene] for p in people.values()]
        if values[0]:
            print(scene, np.mean(values, axis=0)[:, 1].round(2))


if __name__ == "__main__":
    if sys.argv[1:] in (["original"], ["after"]):
        sys.stdout.reconfigure(encoding="utf-8")
        print(capture_source(sys.argv[1]))
    else:
        build()
