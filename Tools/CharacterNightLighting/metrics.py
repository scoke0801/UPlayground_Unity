"""정면 사진의 양 볼과 코에서 개편 전후 같은 영역을 측정한다.

Pillow, NumPy가 필요하다. 원본 파일은 읽기만 하며 결과는
output/CharacterNightLighting/metrics.csv에 기록한다.
구도나 자세를 바꾸면 먼저 정면 사진에서 FACE 위치를 다시 확인한다.
"""
import csv
from pathlib import Path

import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[2] / "output/CharacterNightLighting"
# 480×720으로 환산한 좌상단 원점의 (왼쪽, 위, 오른쪽 제외, 아래 제외).
# 눈과 입을 피하고 코 옆의 명암을 포함한다. 색으로 선별하면 변색된 피부가 빠진다.
FACE = {
    "Bom": (161, 337, 322, 388),
    "Danhong": (170, 337, 311, 383),
    "Eunseol": (178, 388, 306, 436),
    "Cheongun": (183, 331, 304, 380),
    "Geumhwi": (171, 416, 299, 461),
    "Mukhwa": (173, 393, 302, 440),
    "Woryeong": (170, 398, 302, 443),
    "Seolhwa": (155, 396, 310, 449),
}


def stats(pixels):
    # JPEG의 8비트 sRGB를 선형화한 뒤 상대 휘도 Y를 구한다. 장면 HDR 값과는 다르다.
    rgb = pixels.reshape(-1, 3).astype(np.float64)
    srgb = rgb / 255
    linear = np.where(srgb <= 0.04045, srgb / 12.92, ((srgb + 0.055) / 1.055) ** 2.4)
    y = linear @ np.array([0.2126, 0.7152, 0.0722])
    p05, p50, p95 = np.percentile(y, [5, 50, 95])
    low, high = rgb.min(axis=1), rgb.max(axis=1)
    saturation = np.divide(high - low, high, out=np.zeros_like(high), where=high > 0)
    red, green, blue = np.median(rgb, axis=0)
    return {
        "R50": red, "G50": green, "B50": blue,
        "R50-G50": red - green, "B50-G50": blue - green,
        "Y50": round(p50, 6), "Y05": round(p05, 6), "Y95": round(p95, 6),
        "Y95-Y05": round(p95 - p05, 6),
        "대비(%)": round(100 * (p95 - p05) / (p95 + p05), 3) if p95 + p05 else 0,
        "HSV_S50(%)": round(100 * np.median(saturation), 3),
        "한 채널 이상 255(%)": round(100 * np.mean(high == 255), 5),
        "세 채널 모두 250 이상(%)": round(100 * np.mean(low >= 250), 5),
    }


def measure(path):
    person, scene, _ = path.stem.split("_")
    with Image.open(path) as im:
        w, h = im.size
        if im.mode != "RGB" or abs(w - h * 2 / 3) > 1:
            raise ValueError(f"촬영 형식을 확인하세요. {path} {im.mode} {im.size}")
        left, top, right, bottom = FACE[person]
        box = (round(left * w / 480), round(top * h / 720),
               round(right * w / 480), round(bottom * h / 720))
        pixels = np.asarray(im.crop(box))
    return {
        "인물": person, "환경": scene, "구분": path.parent.name, "가로": w, "세로": h,
        "왼쪽": box[0], "위": box[1], "오른쪽 제외": box[2], "아래 제외": box[3],
        **stats(pixels),
    }


def main():
    stages = ("before", "after")
    names = sorted({p.name for stage in stages for p in (ROOT / stage).glob("*_*_front.jpg")})
    if not names:
        raise SystemExit("before 또는 after에 정면 사진이 필요합니다.")
    rows = []
    for name in names:
        paths = [ROOT / stage / name for stage in stages]
        pair = [measure(path) for path in paths if path.is_file()]
        if len(pair) != 2:
            print("단독 촬영", name, pair[0]["구분"])
        elif len({(r["가로"], r["세로"]) for r in pair}) > 1:
            raise ValueError(f"개편 전후 해상도가 다릅니다. {name}")
        rows.extend(pair)
        if pair[0]["환경"] in ("1230", "1810", "2250") or pair[0]["인물"] == "Bom":
            print(name, " / ".join(
                f"{r['구분']} RGB {r['R50']:g} {r['G50']:g} {r['B50']:g} Y {r['Y50']:.4f} "
                f"S {r['HSV_S50(%)']:.2f}% 대비 {r['대비(%)']:.2f}% "
                f"포화 {r['한 채널 이상 255(%)']:.3f}%" for r in pair))
    with (ROOT / "metrics.csv").open("w", newline="", encoding="utf-8-sig") as out:
        writer = csv.DictWriter(out, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    print(f"정면 사진 {len(rows)}장 측정 완료")


if __name__ == "__main__":
    main()
