from pathlib import Path
import json, math, hashlib
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw, ImageFont, ImageOps


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def write(path, value):
    tmp = path.with_suffix(".tmp")
    tmp.write_text(
        json.dumps(value, ensure_ascii=False, indent=2, allow_nan=False),
        encoding="utf8",
    )
    tmp.replace(path)


def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def align(src, dst):
    # 복소수 곱 하나로 회전과 균일 축척만 허용한다.
    a, b = [np.array([complex(*p[:2]) for p in points]) for points in (src, dst)]
    u = a - a.mean()
    if np.linalg.norm(u) < 1e-6:
        raise ValueError("정렬 기준점 중복")
    scale = np.vdot(u, b - b.mean()) / np.vdot(u, u)
    offset = b.mean() - scale * a.mean()
    inv = 1 / scale
    shift = -offset * inv
    return (
        inv.real,
        -inv.imag,
        shift.real,
        inv.imag,
        inv.real,
        shift.imag,
    ), lambda p: complex(*p[:2]) * scale + offset


def shape(a, b, length):
    if not a.any() or not b.any():
        raise ValueError("빈 마스크")
    edges = [x ^ ndimage.binary_erosion(x) for x in (a, b)]
    dist = [ndimage.distance_transform_edt(~x) for x in edges]
    errors = np.r_[dist[0][edges[1]], dist[1][edges[0]]] / length
    return dict(
        iou=float((a & b).sum() / (a | b).sum()),
        mean=float(errors.mean()),
        p95=float(np.percentile(errors, 95)),
        max=float(errors.max()),
        areaDelta=int(b.sum()) - int(a.sum()),
    ), edges


def measures(points, length):
    result = {}

    def dist(a, b):
        return abs(points[a] - points[b])

    for label, a, b in [
        ("광대", "cheekL", "cheekR"),
        ("턱", "jawL", "jawR"),
        ("눈 사이", "innerL", "innerR"),
        ("코 입", "nose", "mouth"),
        ("입 턱", "mouth", "chin"),
        ("하관", "noseBase", "chin"),
    ]:
        if a in points and b in points:
            result[label] = dist(a, b) / length
    if {"cheekL", "cheekR", "chin", "hairline"} <= points.keys():
        result["얼굴비"] = dist("cheekL", "cheekR") / dist("chin", "hairline")
    for side in "LR":
        try:
            v = points["outer" + side] - points["inner" + side]
            result["눈꼬리" + side] = math.degrees(math.atan2(-v.imag, abs(v.real)))
            h = dist("upper" + side, "lower" + side)
            result["눈비" + side] = abs(v) / h
            result["홍채비" + side] = dist("irisTop" + side, "irisBottom" + side) / h
        except KeyError:
            pass
    if "chin" in points:
        for k in points:
            if k.endswith("L") and k[:-1] + "R" in points:
                p = points[k] - points["chin"]
                result["대칭" + k] = (
                    abs(-p.conjugate() - (points[k[:-1] + "R"] - points["chin"]))
                    / length
                )
    return result


def landmarks(ref, cur, transform, length):
    shared = {k for k in ref.keys() & cur.keys() if min(ref[k][2], cur[k][2]) >= 0.7}
    a = {k: transform(ref[k]) for k in shared}
    b = {k: complex(*cur[k][:2]) for k in shared}
    errors = {k: abs(a[k] - b[k]) / length for k in shared}
    return (
        dict(
            errors=errors,
            skipped=sorted((ref.keys() | cur.keys()) - shared),
            nme=sum(errors.values()) / len(errors) if errors else None,
            reference=measures(a, length),
            render=measures(b, length),
        ),
        a,
        b,
    )


def rgb(im):
    out = Image.new("RGB", im.size, "#242732")
    rgba = im.convert("RGBA")
    out.paste(rgba, mask=rgba.getchannel("A"))
    return out


def sheet(items, path, title, cols=3, width=320):
    if not items:
        return
    cols = min(cols, len(items))
    font = next(
        (
            ImageFont.truetype(f, 15)
            for f in [
                "C:/Windows/Fonts/malgun.ttf",
                "/usr/share/fonts/truetype/nanum/NanumGothic.ttf",
            ]
            if Path(f).exists()
        ),
        ImageFont.load_default(),
    )
    lines = [
        title[i : i + max(12, cols * width // 16)]
        for i in range(0, len(title), max(12, cols * width // 16))
    ]
    top = 12 + len(lines) * 23
    out = Image.new(
        "RGB",
        (cols * width, top + math.ceil(len(items) / cols) * (width + 32)),
        "#161923",
    )
    draw = ImageDraw.Draw(out)
    for i, line in enumerate(lines):
        draw.text((8, 5 + 23 * i), line, font=font, fill="#80e6d6")
    for i, (label, item) in enumerate(items):
        im = rgb(Image.open(item) if isinstance(item, Path) else item)
        im = ImageOps.contain(im, (width - 4, width))
        x, y = i % cols * width, top + i // cols * (width + 32)
        out.paste(im, (x + (width - im.width) // 2, y))
        draw.text((x + 6, y + width), label, font=font, fill="white")
    out.save(path)


def compare(home, folder, history):
    cfg = load(folder / "config.json")
    profile = load(home / "profile.json")
    out = folder / "comparisons"
    out.mkdir(exist_ok=True)
    renders = folder / "renders"
    label = f"{profile['name']} · {folder.name} · {load(folder / 'changes.json').get('target', '기준')}"
    metrics = {}
    for mode in {p.stem.split("_", 2)[-1] for p in renders.glob("*_+00_*.png")}:
        items = [(p.stem, p) for p in sorted(renders.glob("*_" + mode + ".png"))]
        for i in range(0, len(items), 12):
            sheet(items[i : i + 12], out / f"{mode}_{i}.png", label + " · " + mode)
    for path in sorted(renders.glob("*.png")):
        if not history:
            break
        if path.name.endswith(("_silhouette.png", "_clay.png")):
            old = history[0] / "renders" / path.name
            if old.exists():
                a, b = [
                    np.array(Image.open(p).getchannel("A")) > 127 for p in (old, path)
                ]
                metrics[path.stem] = shape(a, b, min(a.shape))[0]
    projected = load(folder / "projected.json")
    manual = load(folder / "points.json") if (folder / "points.json").exists() else {}
    for i, r in enumerate(profile["references"]):
        tag = f"ref{i}"
        name = r["view"]
        mode = r.get(
            "pass",
            "clay"
            if cfg["level"] == "quick" and "toon" not in cfg["passes"]
            else "toon",
        )
        shot = f"{name}_{mode}.png"
        if not (renders / shot).exists():
            continue
        raw = home / r["file"]
        cur = rgb(Image.open(renders / shot))
        cache = home / "normalized"
        cache.mkdir(exist_ok=True)
        key = hashlib.sha256((sha(raw) + str(r) + str(cur.size)).encode()).hexdigest()
        cached = cache / (key + ".png")
        matrix, tf = align(r["anchors"], r["canvas"])
        if not cached.exists():
            Image.open(raw).convert("RGBA").transform(
                cur.size, Image.Transform.AFFINE, matrix, Image.Resampling.BICUBIC
            ).save(cached)
        ref = rgb(Image.open(cached))
        length = r["length"]
        scores, a, b = landmarks(
            r.get("points", {}), {**projected[name], **manual.get(name, {})}, tf, length
        )
        metrics[tag] = scores
        title = f"{label} · {name} · {mode} · {r['priority']} · 신뢰 {r['confidence']} · NME {scores['nme'] if scores['nme'] is None else round(scores['nme'], 4)}"
        versions = [
            (p.name, p / "renders" / shot)
            for p in history
            if (p / "renders" / shot).exists()
        ]
        sheet(
            [("원화", ref), *versions, ("현재", cur)],
            out / (tag + "_versions.png"),
            title,
            4,
            cur.width,
        )
        vectors = cur.copy()
        draw = ImageDraw.Draw(vectors)
        for k in a:
            x, y = a[k].real, a[k].imag
            u, v = b[k].real, b[k].imag
            draw.line((x, y, u, v), "yellow", 2)
            draw.ellipse((x - 3, y - 3, x + 3, y + 3), "cyan")
            draw.ellipse((u - 2, v - 2, u + 2, v + 2), "red")
        sheet(
            [
                ("원화", ref),
                ("현재", cur),
                ("50%", Image.blend(ref, cur, 0.5)),
                ("원화 청록 → 현재 빨강", vectors),
            ],
            out / (tag + "_overlay.png"),
            title,
            2,
            cur.width,
        )
        for j, box in enumerate(r.get("crops", [])):
            sheet(
                [("원화", ref.crop(box)), ("현재", cur.crop(box))],
                out / f"{tag}_crop{j}.png",
                title,
                2,
                box[2] - box[0],
            )
        for region, mask in r.get("masks", {}).items():
            img = (
                Image.open(home / mask)
                .convert("L")
                .transform(cur.size, Image.Transform.AFFINE, matrix)
            )
            x = np.array(img) > 127
            z = Image.open(renders / f"{name}_{region}.png")
            y = (
                np.array(
                    z.getchannel("A") if region == "silhouette" else z.convert("L")
                )
                > 127
            )
            stat, (e, f) = shape(x, y, length)
            scores[region] = stat
            panels = []
            for aa, bb in ((e, f), (x & ~y, y & ~x)):
                arr = np.array(cur) // 3
                arr[aa] = [0, 255, 230]
                arr[bb] = [255, 65, 80]
                panels.append(Image.fromarray(arr))
            sheet(
                [("경계", panels[0]), ("부족 청록 · 초과 빨강", panels[1])],
                out / f"{tag}_{region}_heat.png",
                title + f" · IoU {stat['iou']:.3f}",
                2,
                cur.width,
            )
    write(folder / "metrics.json", metrics)
