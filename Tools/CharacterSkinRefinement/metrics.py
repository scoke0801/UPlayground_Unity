# /// script
# dependencies = ["numpy", "pillow"]
# ///
"""uv run Tools/CharacterSkinRefinement/metrics.py

Capture.csx의 고정 구도 전후 쌍에서만 색과 턱 아래 세로 단면을 측정한다.
모델·포즈·카메라를 바꾸면 좌표를 먼저 확인한다.
"""
import csv
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[2] / "output/CharacterSkinRefinement"
NAMES = dict(Bom="봄", Danhong="단홍", Eunseol="은설", Cheongun="청운",
             Geumhwi="금휘", Mukhwa="묵화", Woryeong="월령", Seolhwa="설화")
SCENES = {"1230": "12:30", "2250": "22:50", "0500": "05:00", "0800": "08:00",
          "1240": "12:40 실내", "1810": "18:10", "1930": "19:30", "0000": "00:00",
          "0300": "03:00", "indoor": "야간 실내", "tree": "나무", "shade": "처마",
          "below": "하단광", "side": "측면광", "lamp": "등불", "back": "역광", "fx": "전투광"}
# 480×720 좌상단 원점. 반경은 원본 해상도에 비례해 환산한다.
RADII = {"이마": 5, "볼 좌": 10, "볼 우": 10, "코끝": 6, "입술": 4,
         "턱": 7, "목 상단": 5, "목 하단": 5, "쇄골 부근": 5}
FACE = {
    "Bom": ((234, 210), (167, 348), (313, 348), (242, 363), (242, 410),
            (240, 447), (240, 488), (240, 525), (232, 541)),
    "Danhong": ((291, 239), (178, 346), (310, 346), (241, 364), (241, 405),
                (240, 436), (240, 473), (237, 499), (230, 515)),
    "Eunseol": (None, (188, 400), (296, 400), (242, 417), (240, 452),
                (240, 478), (240, 515), (238, 540), (228, 562)),
    "Cheongun": ((174, 253), (188, 345), (299, 345), (244, 361), (241, 399),
                 (241, 430), (240, 468), (240, 503), (229, 540)),
    "Geumhwi": ((223, 337), (179, 426), (291, 426), (235, 437), (235, 476),
                (235, 508), (235, 540), (231, 569), (228, 591)),
    "Mukhwa": ((208, 306), (180, 405), (300, 405), (243, 419), (241, 460),
               (240, 491), (240, 525), (237, 551), (230, 573)),
    "Woryeong": ((247, 308), (176, 416), (296, 416), (237, 426), (235, 462),
                 (235, 492), (235, 521), (235, 539), (301, 515)),
    "Seolhwa": (None, (173, 408), (299, 408), (231, 427), (232, 471),
                (234, 505), (235, 541), (234, 571), (228, 593)),
}
# 목 확대 구도에서 화면 왼쪽·중앙·오른쪽의 (x, 턱 아래 윤곽 y, 옷깃 위 종료 y).
NECK = {
    "Bom": ((211, 242, 315), (241, 254, 335), (271, 243, 315)),
    "Danhong": ((220, 232, 302), (240, 239, 307), (257, 234, 289)),
    "Eunseol": ((211, 272, 345), (240, 286, 362), (269, 272, 343)),
    "Cheongun": ((211, 211, 296), (241, 226, 309), (271, 210, 283)),
    "Geumhwi": ((205, 314, 395), (235, 326, 405), (265, 312, 379)),
    "Mukhwa": ((219, 295, 359), (240, 304, 362), (261, 295, 341)),
    "Woryeong": ((205, 288, 339), (235, 300, 351), (265, 288, 340)),
    "Seolhwa": ((203, 308, 391), (233, 325, 394), (263, 310, 362)),
}
# 목 확대 쌍이 없는 조명에서는 정면 사진의 경로를 사용한다.
FRONT = {
    "Bom": ((219, 467, 531), (241, 477, 545), (263, 467, 519)),
    "Danhong": ((225, 457, 505), (240, 462, 506), (252, 459, 495)),
    "Eunseol": ((219, 491, 551), (240, 502, 563), (261, 491, 546)),
    "Cheongun": ((219, 445, 505), (241, 456, 522), (262, 445, 498)),
    "Geumhwi": ((215, 520, 579), (235, 528, 586), (256, 518, 561)),
    "Mukhwa": ((225, 510, 553), (240, 516, 556), (255, 511, 542)),
    "Woryeong": ((214, 503, 537), (235, 511, 540), (256, 503, 535)),
    "Seolhwa": ((212, 517, 580), (234, 530, 584), (255, 519, 557)),
}


def color(rgb):
    srgb = rgb / 255
    linear = np.where(srgb <= .04045, srgb / 12.92, ((srgb + .055) / 1.055) ** 2.4)
    xyz = linear @ np.array([[.4124564, .2126729, .0193339],
                             [.3575761, .7151522, .1191920],
                             [.1804375, .0721750, .9503041]])
    rel = xyz / [.95047, 1, 1.08883]
    x, y, z = np.where(rel > (6 / 29)**3, np.cbrt(rel), rel * (841 / 108) + 4 / 29).T
    return xyz[:, 1], np.stack((116*y-16, 500*(x-y), 200*(y-z)), axis=1)


def stats(pixels):
    rgb = pixels.reshape(-1, 3).astype(float)
    y, lab = color(rgb)
    p05, p50, p95 = np.percentile(y, [5, 50, 95])
    low, high = rgb.min(axis=1), rgb.max(axis=1)
    sat = np.divide(high - low, high, out=np.zeros_like(high), where=high > 0)
    r, g, b = np.median(rgb, axis=0)
    return {"R": r, "G": g, "B": b, "Y": round(p50, 6), "Y05": round(p05, 6),
            "Y95": round(p95, 6), "a*": round(np.median(lab[:, 1]), 3),
            "채도%": round(100 * np.median(sat), 3),
            "대비%": round(100 * (p95-p05)/(p95+p05), 3) if p95 else 0,
            "채널255%": round(100 * np.mean(high == 255), 5),
            "모두250이상%": round(100 * np.mean(low >= 250), 5)}


def areas(im, person, key):
    for (label, r), xy in zip(RADII.items(), FACE[person], strict=True):
        if not xy:
            continue
        x, y = xy
        box = (round((x-r)*im.width/480), round((y-r)*im.height/720),
               round((x+r)*im.width/480), round((y+r)*im.height/720))
        yield {**key, "부위": label, "x0": box[0], "y0": box[1],
               "x1": box[2], "y1": box[3], **stats(np.asarray(im.crop(box)))}


def trace(im, person, key, lines, peaks, curves):
    zoom = key["파일"].endswith("_neck.jpg")
    paths = NECK[person] if zoom else FRONT[person]
    band = 14 if zoom else 10
    for name, (cx, jaw, stop) in zip("좌중우", paths, strict=True):
        x = round(cx * im.width/480)
        half = max(1, round(im.width/480))
        scale = im.height / 720
        ys = np.arange(round((jaw-24)*scale), round(stop*scale))
        # 각 행의 가로 중앙값으로 JPEG 잡음과 단일 픽셀의 영향을 줄인다.
        pixels = np.asarray(im.crop((x-half, ys[0], x+half+1, ys[-1]+1)))
        rgb = np.median(pixels, axis=1)
        lum, lab = color(rgb)
        step = max(1, round(scale))
        de = np.linalg.norm(np.diff(lab, axis=0), axis=1)
        dy = np.diff(lum)
        fixed = np.linalg.norm(lab[step:] - lab[:-step], axis=1)
        mid = (ys[:-step] + step/2) / scale - jaw
        # 턱 앞뒤의 어두운 쪽보다도 꺼지는 가는 선을 단순한 단차와 구분한다.
        offset = ys / scale - jaw
        inner, outer = (7, 12) if zoom else (5, 9)
        above = np.median(lum[(offset <= -inner) & (offset >= -outer)])
        below = np.median(lum[(offset >= inner) & (offset <= outer)])
        trough = np.min(lum[abs(offset) < inner])
        dip = max(0, min(above, below) - trough)
        if name == "중":
            curves[key["파일"], key["구분"]] = (offset, lum)
        for i, y in enumerate(ys):
            lines.append({**key, "경로": name, "x": x, "좌우반폭": half, "y": y,
                          "R": rgb[i, 0], "G": rgb[i, 1], "B": rgb[i, 2],
                          "Y": round(lum[i], 6), "ΔY": round(dy[i-1], 6) if i else "",
                          "ΔE76": round(de[i-1], 4) if i else ""})
        for zone, mask in (("턱 실루엣", abs(mid) <= band), ("목 안쪽", mid > band)):
            idx = np.where(mask)[0]
            k = idx[np.argmax(fixed[idx])]
            changes = lum[idx+step] - lum[idx]
            j = idx[np.argmax(abs(changes))]
            peaks.append({**key, "경로": name, "구간": zone, "x": x, "간격px": step,
                          "구간y0": ys[idx[0]], "구간y1": ys[idx[-1]+step],
                          "최대ΔE76": round(fixed[k], 4), "색차시작y": ys[k],
                          "턱선휘도하강": round(dip, 6) if zone == "턱 실루엣" else "",
                          "최대절대ΔY": round(max(abs(changes)), 6), "휘도차시작y": ys[j],
                          "최대차방향": "밝아짐" if lum[j+step] >= lum[j] else "어두워짐"})


def export(name, rows):
    with (ROOT / name).open("w", newline="", encoding="utf-8-sig") as out:
        writer = csv.DictWriter(out, fieldnames=rows[0])
        writer.writeheader()
        writer.writerows(rows)


def main():
    rows, lines, peaks, curves = [], [], [], {}
    for person in NAMES:
        for scene in SCENES:
            zoom = all((ROOT / part / f"{person}_{scene}_neck.jpg").is_file() for part in ("before", "after"))
            for view in ("face", "neck"):
                file = f"{person}_{scene}_{view}.jpg"
                sources = [ROOT / part / file for part in ("before", "after")]
                if not all(p.is_file() for p in sources):
                    if any(p.exists() for p in sources):
                        print("비교 제외 · 한쪽만 있음", file)
                    continue
                with Image.open(sources[0]) as a, Image.open(sources[1]) as b:
                    if a.size != b.size or a.mode != "RGB" or b.mode != "RGB" or abs(a.width-a.height*2/3)>1:
                        raise ValueError(f"전후 크기 또는 촬영 형식을 확인하세요. {file} {a.size} {b.size}")
                    for stage, im in (("전", a), ("후", b)):
                        key = {"인물": NAMES[person], "조명": SCENES[scene], "구분": stage,
                               "파일": file, "가로": im.width, "세로": im.height}
                        if view == "face":
                            rows.extend(areas(im, person, key))
                        if view == "neck" or not zoom:
                            trace(im, person, key, lines, peaks, curves)
    if not rows or not lines:
        raise SystemExit("정면 사진의 전후 쌍이 필요합니다.")
    export("metrics.csv", rows)
    export("metrics-lines.csv", lines)
    export("metrics-peaks.csv", peaks)
    report(rows, peaks, curves)
    print(f"부위 표본 {len(rows)}개, 세로 경로 {len(lines)}행, 경계 통계 {len(peaks)}개")


def overlay(person, file, neck):
    if neck:
        zoom = file.endswith("_neck.jpg")
        band = 14 if zoom else 10
        marks = "".join(
            f'<path d="M{x} {j-24}V{j+band}" stroke="#ffc660"/>'
            f'<path d="M{x} {j+band}V{end}" stroke="#64fff0"/>'
            for x, j, end in (NECK if zoom else FRONT)[person])
    else:
        marks = "".join(
            f'<rect x="{xy[0]-r}" y="{xy[1]-r}" width="{2*r}" height="{2*r}" '
            f'stroke="#64fff0"><title>{name}</title></rect>'
            for (name, r), xy in zip(RADII.items(), FACE[person], strict=True) if xy)
    return (f'<a class="sample" href="after/{file}"><img loading="lazy" width="480" height="720" '
            f'alt="{NAMES[person]} 측정 위치" src="after/{file}">'
            f'<svg viewBox="0 0 480 720" fill="none" stroke-width="1.6">{marks}</svg></a>')


def plot(file, curves):
    result = ['<svg viewBox="0 0 534 210" role="img" aria-label="턱 중앙에서 목 방향으로 측정한 선형 휘도">']
    for y in range(5):
        v = 180 - y*41
        result.append(f'<text x="0" y="{v+5}">{y/4:g}</text>'
                      f'<path d="M38 {v}H530" stroke="#464957"/>')
    for x in range(-20, 91, 20):
        u = 38 + (x+24)*4
        result.append(f'<text text-anchor="middle" x="{u}" y="202">{x}</text>')
    result.append('<path d="M134 16V180" stroke="#ffc660" stroke-dasharray="3 4"/>')
    for part, ink in (("전", "#d8b4fe"), ("후", "#64fff0")):
        xs, ys = curves[file, part]
        coords = " ".join(f"{38+(x+24)*4:.2f},{180-y*164:.2f}" for x, y in zip(xs, ys))
        result.append(f'<polyline stroke="{ink}" stroke-width="2" fill="none" points="{coords}"/>')
    return "".join(result) + '</svg>'


def report(rows, peaks, curves):
    out = ["""<!doctype html><html lang="ko"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>피부 측정 기록</title><style>
*{box-sizing:border-box}body{background:#121519;color:#efefed;max-width:1160px;margin:auto;padding:1.1rem;
font:16px/1.65 'Malgun Gothic',sans-serif;font-variant-numeric:tabular-nums;word-break:keep-all}
a,.new{color:#64fff0}a{margin-right:1em}.old{color:#d8b4fe}h1{margin-bottom:0}
summary{cursor:pointer;padding:.7em 0;font-weight:700}details{border-top:1px solid #393d41}
article{padding-bottom:1.4em}p,li{max-width:90ch;color:#bdc2c9}section{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,1fr);gap:20px}
table{border-collapse:collapse;white-space:nowrap;width:100%;font-size:14px}td,th{padding:.44em;text-align:right;border-bottom:1px solid #393d41}
td:first-child,th:first-child{text-align:left}th{color:#aaaeb5}div{overflow:auto}
svg,img{display:block;width:100%;height:auto}svg{fill:#bdc2c9;font-size:14px}
.sample{display:block;position:relative;margin:0}.sample svg{position:absolute;inset:0;fill:none}
i{display:inline-block;width:1em;height:1em;vertical-align:-.1em}
@media(max-width:900px){section{display:block}section.photos{display:grid}td,th{font-size:12px}}
</style><nav><a href="index.html">← 비교 갤러리</a><a href="metrics.csv">부위별 CSV</a>
<a href="metrics-lines.csv">전체 단면 CSV</a><a href="metrics-peaks.csv">최대 변화 CSV</a></nav>
<h1>피부 색과 턱 아래 단면</h1>
<p><span class="old">수정 전</span> → <span class="new">수정 후</span> · 촬영 원본의 같은 좌표를 비교했다.
볼은 화면 왼쪽과 오른쪽 영역에서 각각 구한 중앙값의 평균이다. 턱선 하강은 턱 부근이 양쪽 피부보다 더 어두워진 정도다.
두 구간의 최대 색차는 각 경로의 최댓값을 구한 뒤 세 경로의 중앙값을 택했다.</p>
<details><summary>측정 방법과 한계</summary><ul>
<li>JPEG의 8비트 sRGB에서 채널별 중앙값과 픽셀별 HSV 채도 중앙값을 산출했다. sRGB 역전달함수를 적용한 뒤
선형 상대 휘도 Y와 CIE Lab(D65, 2°)을 구했다. a*가 커지면 붉은 기가 강해진다. 장면 HDR 및 재질 원색과는 다르다.</li>
<li>각 영역의 명암 대비는 100 × (Y95 − Y05) / (Y95 + Y05)이다. 채널 하나라도 255인 픽셀과
세 채널이 모두 250 이상인 픽셀 비율을 구분했다. CSV 좌표는 원본 픽셀의 좌상단이 원점이며 부위 사각형의 오른쪽·아래 끝은 제외한다.</li>
<li>정면 기준 은설·설화의 이마는 머리카락에 가려 제외했다. 봄은 반투명 앞머리의 영향을 받는다. 쇄골 부근은 실제 뼈가 보이지 않아
옷깃 안쪽 맨살을 대리 표본으로 삼았다. 월령은 화면 오른쪽 목 뿌리이다. 목 상·하단도 고개와 옷깃 위치에 맞춰 인물별로 잡았다.</li>
<li>목 확대 사진이 양쪽 모두 있으면 확대 구도에서, 나머지는 정면에서 측정했다. 구도와 원본 해상도가 다른 장면끼리는 수치를 직접 비교하지 않는다.
세 경로를 원본 한 행씩 내려가며 가로 ±1 기준 픽셀 범위의 RGB 중앙값을 측정했다.
전체 단면 CSV의 ΔY·ΔE76은 직전 행과의 차이다. 최대 변화 표에서는 해상도 차이를 줄이기 위해
세로 720 기준 1픽셀에 해당하는 정수 간격으로 비교했다. ΔE76은 Lab에서의 유클리드 거리다.</li>
<li>턱선 하강은 예상 턱 끝에서 위·아래 7~12 기준 픽셀(정면 5~9)의 휘도 중앙값 중 낮은 값과 두 구간 사이의 최저 휘도 차이다.
차가 음수이면 0으로 두고 세 경로의 중앙값을 표시했다. 가느다란 어두운 선을 찾는 보조 지표로, 부드러운 접촉 음영도 일부 포함된다.</li>
<li>황색 경로 중 예상 턱 위치 ±14 기준 픽셀(정면 ±10)은 턱의 실루엣·접촉 그림자를 포함한다. 그 아래 청록 경로는 옷깃 직전까지의 목 안쪽이다.
수치에는 실제 음영, 디더링, 압축과 머리카락이 영향을 줄 수 있다. 최대 색차만으로 재질 경계를 판정할 수 없다.
확대 사진을 눌러 원본과 비교할 수 있다.</li></ul></details>"""]
    by_area = {(r["파일"], r["구분"], r["부위"]): r for r in rows}
    by_zone = {(p["파일"], p["구분"], p["구간"], p["경로"]): p for p in peaks}
    for scene, title in SCENES.items():
        files = [f'{p}_{scene}_face.jpg' for p in NAMES]
        if not any((f, "전", "턱") in by_area for f in files):
            continue
        out.append(f'<h2>{title}</h2><div><table><tr><th>인물</th><th>볼 a*</th><th>볼 Y</th>'
                   '<th>볼 채도 %</th><th>턱선 하강 Y</th><th>턱 ΔE76</th><th>목 안쪽 ΔE76</th><th>단면 구도</th></tr>')
        cards = []
        for person, face in zip(NAMES, files):
            if (face, "전", "턱") not in by_area:
                continue
            neck = f"{person}_{scene}_neck.jpg"
            if (neck, "전") not in curves:
                neck = face
            out.append(f'<tr><td>{NAMES[person]}</td>')
            for k, d in (("a*", 2), ("Y", 3), ("채도%", 2)):
                vals = [np.mean([by_area[face, t, side][k] for side in ("볼 좌", "볼 우")]) for t in "전후"]
                out.append(f'<td>{vals[0]:.{d}f} → {vals[1]:.{d}f}</td>')
            vals = [np.median([by_zone[neck, t, "턱 실루엣", path]["턱선휘도하강"] for path in "좌중우"]) for t in "전후"]
            out.append(f'<td>{vals[0]:.3f} → {vals[1]:.3f}</td>')
            for zone in ("턱 실루엣", "목 안쪽"):
                vals = [np.median([by_zone[neck, t, zone, path]["최대ΔE76"] for path in "좌중우"]) for t in "전후"]
                out.append(f'<td>{vals[0]:.2f} → {vals[1]:.2f}</td>')
            out.append('<td>정면</td></tr>' if neck == face else '<td>목 확대</td></tr>')
            before_neck = '' if neck == face else f'<a href="before/{neck}">수정 전 목</a>'
            cards.append(f'<details><summary>{NAMES[person]} · 영역과 단면 확인</summary><article><section>'
                         f'<section class="photos">{overlay(person, face, False)}{overlay(person, neck, True)}</section>'
                         '<div><b>턱 중앙에서 목으로 · 선형 휘도 Y</b>'
                         f'{plot(neck, curves)}<p>가로축은 예상 턱 끝(0)에서 아래로 내려간 거리다. '
                         '세로 720 기준 픽셀로 환산했다.</p>'
                         f'<a href="before/{face}">수정 전 정면</a>{before_neck}'
                         '</div></section><div><table><tr><th>부위</th><th>sRGB</th><th>Y</th><th>채도 %</th>'
                         '<th>대비 %</th><th>채널 포화 %</th></tr>')
            for area in RADII:
                if (face, "전", area) not in by_area:
                    continue
                pair = [by_area[face, t, area] for t in "전후"]
                chips = [" ".join(f"{r[ch]:g}" for ch in "RGB") for r in pair]
                chips = [f'<i style="background:rgb({c})"></i> {c}' for c in chips]
                cards.append(f'<tr><td>{area}</td><td>{chips[0]} → {chips[1]}</td>')
                for k, d in (("Y", 3), ("채도%", 2), ("대비%", 2), ("채널255%", 3)):
                    cards.append(f'<td>{pair[0][k]:.{d}f} → {pair[1][k]:.{d}f}</td>')
                cards.append('</tr>')
            cards.append('</table></div></article></details>')
        out.append('</table></div>')
        out.extend(cards)
    (ROOT / "metrics.html").write_text("".join(out) + "</html>", encoding="utf-8")


if __name__ == "__main__":
    main()
