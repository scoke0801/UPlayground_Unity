"""Unity의 녹화 프레임을 같은 시계의 좌우 비교 또는 한 화면으로 편집한다.

uv run --offline --no-project --with pillow --with imageio-ffmpeg python -B Tools/Locomotion/film.py 장면.json --out 결과폴더
원본 게임 프레임에 보간·광류·시간 왜곡을 적용하지 않는다. 각 구간은 출처와 재생 속도를 표시한다.
"""
import argparse
import csv
from functools import lru_cache
import json
import math
from pathlib import Path
import subprocess
import tempfile

import imageio_ffmpeg
from PIL import Image, ImageDraw, ImageFont, ImageOps

WIDTH, HEIGHT, FPS = 1600, 900, 30
BG, INK, SECONDARY = "#101920", "#F3F4EC", "#BDCAD3"
GOLD, MINT, LINE = "#F8BE75", "#6EE3C0", "#334651"
GAMMA = [min(255, round((i / 255) ** .5 * 275)) for i in range(256)] * 3


@lru_cache(maxsize=24)
def font(size, bold=False):
    return ImageFont.truetype("C:/Windows/Fonts/malgun" + ("bd" if bold else "") + ".ttf", size)


def label(draw, point, value, size, color=INK, bold=False, anchor="lm", limit=None):
    while size >= 17 and limit and draw.textlength(value, font(size, bold)) > limit:
        size -= 1
    if size < 17:
        raise ValueError(f"표시 영역보다 긴 자막 {value}")
    draw.text(point, value, font=font(size, bold), fill=color, anchor=anchor)


def source_folder(panel):
    if "play" in panel:
        return Path(f"output/loc-play{int(panel['play'])}")
    return Path(panel["preview"])


def start(panel):
    return int(panel.get("start", 0))


def raw_frame(panel, index):
    folder = source_folder(panel)
    digits = 5 if "play" in panel else 4
    return folder / f"{index:0{digits}}.jpg"


@lru_cache(maxsize=32)
def read_trace(folder):
    with (folder / "frames.csv").open(encoding="utf-8-sig") as stream:
        return {int(r["frame"]): r for r in csv.DictReader(stream)}


def reading(panel, index):
    if "play" in panel and panel.get("metrics", True):
        row = read_trace(source_folder(panel))[index]
        if panel.get("metrics") == "evade":
            origin = int(panel["origin"])
            ref = read_trace(source_folder(panel))[origin]
            distance = math.hypot(*(float(row["root" + axis]) - float(ref["root" + axis]) for axis in "XZ"))
            if index <= origin:
                return "회피 직전"
            contact = "접지" if int(row["stable"]) else "공중"
            return f"시작점에서  {distance:.2f} m     {contact}"
        velocity = math.hypot(float(row["kccX"]), float(row["kccZ"]))
        scale = float(row["timeScale"])
        metrics = f"KCC  {velocity:.2f} m/s     보폭 배율  {float(row['strideRate']):.2f}×"
        if abs(scale - 1) > .005:
            metrics += f"    게임 시간  {scale:.2f}×"
        return metrics
    return panel.get("value", "")


def prepare(panel, number, size):
    with Image.open(raw_frame(panel, number)) as raw:
        im = raw.convert("RGB")
    if "preview" in panel and panel.get("linear", True):
        # 별도 스튜디오 카메라로 읽은 선형 색 표본에만 표시 변환을 적용한다.
        im = im.point(GAMMA)
    if panel.get("rect"):
        rect = panel["rect"]
        if not (0 <= rect[0] < rect[2] <= im.width and 0 <= rect[1] < rect[3] <= im.height):
            raise ValueError(f"원본 밖의 확대 범위 {rect}")
        im = im.crop(rect)
    if panel.get("contain"):
        return ImageOps.pad(im, size, color=BG, method=Image.Resampling.LANCZOS)
    return ImageOps.fit(im, size, method=Image.Resampling.LANCZOS, centering=tuple(panel.get("center", [.5, .56])))


def layout(scene, chapter, count, half):
    canvas = Image.new("RGB", (WIDTH, HEIGHT), BG)
    draw = ImageDraw.Draw(canvas)
    panels = scene["panels"]
    if not 1 <= len(panels) <= 2:
        raise ValueError("한 구간은 원본 하나 또는 좌우 한 쌍입니다")
    if len({"play" in panel for panel in panels}) != 1:
        raise ValueError("플레이와 프리뷰를 한 비교로 묶지 않습니다")
    title = "격리 플레이" if "play" in panels[0] else "평지 프리뷰"
    label(draw, (37, 41), title, 24, MINT, True)
    draw.line((203, 25, 203, 59), LINE, 2)
    label(draw, (230, 40), scene["title"], 34, INK, True, limit=1060)
    label(draw, (WIDTH - 36, 43), "0.5×   느린 재생" if half else "1×   정속 재생", 25, INK, True, "rm")
    draw.rectangle((0, 82, WIDTH, 151), "#192931")
    panel_width = WIDTH // len(panels)
    for i, panel in enumerate(panels):
        x = panel_width * i
        color = GOLD if not i and len(panels) == 2 else MINT
        draw.rectangle((x + 36, 102, x + 40, 132), color)
        label(draw, (x + 56, 116), panel["label"], 26, color, True, limit=panel_width - 475)
    label(draw, (37, 856), scene["note"], 24, INK, False, limit=1380)
    label(draw, (WIDTH - 36, 855), f"{chapter:02}   /   {count:02}", 22, SECONDARY, True, "rm")
    return canvas, panel_width


def movie_frames(scenes, ledger):
    frame_no = 0
    for chapter, scene in enumerate(scenes, 1):
        panels = scene["panels"]
        for half in scene.get("halves", [False, True]):
            template, width = layout(scene, chapter, len(scenes), half)
            count = round(scene["seconds"] * FPS * (2 if half else 1))
            if count < 1:
                raise ValueError("길이 0인 구간")
            ledger.append(dict(chapter=chapter, start=frame_no, count=count, fps=FPS,
                               playback=.5 if half else 1, source=scene))
            last = [None] * len(panels)
            images = [None] * len(panels)
            for step in range(count):
                canvas = template.copy()
                pen = ImageDraw.Draw(canvas)
                for i, panel in enumerate(panels):
                    idx = start(panel) + step * int(panel.get("fps", FPS)) // (FPS * (2 if half else 1))
                    if last[i] != idx:
                        images[i] = prepare(panel, idx, (width, 658))
                        last[i] = idx
                    canvas.paste(images[i], (i * width, 152))
                    label(pen, ((i + 1) * width - 32, 117), reading(panel, idx),
                          22, SECONDARY, True, "rm", 400 if len(panels) == 2 else 800)
                if len(panels) == 2:
                    pen.rectangle((width - 2, 82, width + 1, 809), BG)
                pen.rectangle((0, 810, WIDTH, 813), LINE)
                pen.rectangle((0, 810, round(WIDTH * (step + 1) / count), 813), MINT)
                frame_no += 1
                yield canvas


def render(source, out, sheet=False):
    ledger = []
    out.parent.mkdir(parents=True, exist_ok=True)
    frames = movie_frames(source, ledger)
    if sheet:
        keys = []
        for scene in source:
            for panel in scene["panels"]:
                panel["start"] = start(panel) + round(scene["seconds"] * panel.get("fps", FPS) * .5)
            scene.update(halves=[False], seconds=1 / FPS)
        for im in frames:
            keys.append(im.resize((800, 450), Image.Resampling.LANCZOS))
        image = Image.new("RGB", (800, 450 * len(keys)))
        for i, im in enumerate(keys):
            image.paste(im, (0, i * 450))
        image.save(out.with_suffix(".jpg"), quality=91)
        return
    with tempfile.TemporaryDirectory(dir=out.parent) as tmp:
        file = Path(tmp) / out.name
        command = [imageio_ffmpeg.get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error", "-nostdin",
                   "-f", "rawvideo", "-pix_fmt", "rgb24", "-video_size", f"{WIDTH}x{HEIGHT}", "-r", str(FPS),
                   "-i", "pipe:0", "-an", "-c:v", "libx264", "-crf", "17", "-preset", "veryfast", "-threads", "3",
                   "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(file)]
        with subprocess.Popen(command, stdin=subprocess.PIPE) as proc:
            try:
                for frame in frames:
                    proc.stdin.write(frame.tobytes())
            finally:
                proc.stdin.close()
            if proc.wait():
                raise RuntimeError(f"영상 인코딩 실패 {out.name}")
        total = sum(s["count"] for s in ledger)
        actual, seconds = imageio_ffmpeg.count_frames_and_secs(str(file))
        if total != actual or abs(seconds - total / FPS) > 1 / FPS:
            raise RuntimeError(f"영상 길이 불일치 {total} / {actual}프레임 {seconds}초")
        file.replace(out)
        out.with_suffix(".json").write_text(json.dumps(ledger, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(out.name, actual, "프레임", seconds, "초")


def main():
    cli = argparse.ArgumentParser()
    cli.add_argument("manifest", type=Path)
    cli.add_argument("--out", type=Path, required=True)
    cli.add_argument("--sheet", action="store_true")
    cli.add_argument("--only", nargs="+")
    args = cli.parse_args()
    movies = json.loads(args.manifest.read_text(encoding="utf-8-sig"))
    for name in args.only or movies:
        if Path(name).name != name or not name.endswith(".mp4") or not movies[name]:
            raise ValueError(name)
        render(movies[name], args.out / name, args.sheet)


if __name__ == "__main__":
    main()
