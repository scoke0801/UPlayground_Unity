"""Raon 비교 HTML에서 원본 컷과 직접 열람할 각도별 비교표를 꺼낸다."""

import argparse
import base64
import io
import json
from pathlib import Path

from PIL import Image, ImageDraw

SOURCE = Path(__file__).resolve().parents[4] / "docs/reviews/RaonFace360.html"
MODES = ("base", "clay", "hair")


def extract(folder):
    html = SOURCE.read_text(encoding="utf-8")
    _, marker, data = html.partition("const photos=")
    if not marker:
        raise ValueError("Raon 촬영본을 찾을 수 없습니다.")
    photos, _ = json.JSONDecoder().raw_decode(data.lstrip())
    frames = {}
    for angle in range(0, 360, 15):
        for mode in MODES:
            key = f"{mode}{angle}"
            raw = base64.b64decode(photos[key], validate=True)
            with Image.open(io.BytesIO(raw)) as image:
                if image.format != "JPEG" or image.size != (768, 768):
                    raise ValueError(f"촬영 규격 확인 필요 — {key}")
                image.load()
            frames[key] = raw
    folder.mkdir(parents=True, exist_ok=False)
    for key, raw in frames.items():
        (folder / f"{key}.jpg").write_bytes(raw)


def sheet(folder, name, angles, columns, size):
    height = 24 + len(MODES) * size
    canvas = Image.new("RGB", (columns * size, height * (len(angles) // columns)), "#181c21")
    draw = ImageDraw.Draw(canvas)
    for i, angle in enumerate(angles):
        x, y = i % columns * size, i // columns * height
        draw.text((x + 8, y + 4), f"{angle:03d}°", fill="#ffc4a0", font_size=15)
        for j, mode in enumerate(MODES):
            with Image.open(folder / f"{mode}{angle}.jpg") as image:
                image.thumbnail((size, size), Image.Resampling.LANCZOS)
                canvas.paste(image, (x, y + 24 + j * size))
    canvas.save(folder / name, quality=95)
    print(folder / name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    output = parser.parse_args().folder.resolve()
    extract(output)
    sheet(output, "front.jpg", [270, 300, 315, 330, 0, 30, 45, 60, 90], 9, 200)
    sheet(output, "orbit.jpg", range(0, 360, 15), 8, 140)
    print("두 비교표와 관심 각도의 단독 컷을 직접 열어 확인하세요. 위부터 채색, 클레이, 헤어 포함입니다.")
