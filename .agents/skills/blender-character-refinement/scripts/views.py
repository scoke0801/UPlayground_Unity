import re
from pathlib import Path


def unity(path=Path("Assets/10.Datas/Camera/CameraSettings.asset")):
    if not path.exists():
        return {}
    data = path.read_text(encoding="utf-8")
    result = {}
    for key in ("explore", "sweep", "duel"):
        match = re.search(
            r"^  "
            + key
            + r":\s*distanceRange: \{x: ([\d.]+), y: ([\d.]+)\}\s*pitch: ([-\d.]+)\s*fieldOfView: ([\d.]+)\s*pivotOffset: \{x: .*?, y: ([\d.]+)",
            data,
            re.M,
        )
        if match:
            result[key] = list(map(float, match.groups()))
    return result


def views(c):
    level = c["level"]
    angles = {0, 30, -30, 45, -45, 90, -90, *c["extraAngles"]}
    if level != "quick":
        angles.update(range(-90, 91, 15))
    if level == "full":
        angles.update(range(-165, 181, 15))
    size = c["resolution"][level]

    def shot(
        a, e=0, tag="", target=None, distance=None, fov=None, ratio=1, expression=None
    ):
        yield dict(
            name=tag or f"{a:+04d}_{e:+03d}",
            yaw=a,
            pitch=e,
            center=target or c["center"],
            distance=distance or c["distance"],
            fov=fov or c["fov"],
            span=c["span"],
            projection="PERSP" if fov else c["projection"],
            width=round(size * ratio),
            height=size,
            sensor=36,
            fit="VERTICAL",
            expression=expression,
        )

    for a in sorted(angles):
        yield from shot(a)
    if level != "full":
        return
    for a in (0, -45, 45):
        for e in (-30, -20, -10, 10, 20, 30):
            yield from shot(a, e)
    for i, expr in enumerate(c["expressions"]):
        for a in (0, 45, 90):
            yield from shot(a, 0, f"expr{i}_{a}", expression=expr)
    for name, a, e, h, d, f, r in [
        ("dialogue", 20, 0, c["center"][2], 0.7, 32, 16 / 9),
        ("select", 30, 0, 1, 3, 38, 0.75),
        ("body", 0, 0, 0.9, 3.5, 34, 0.625),
        ("upper", 0, 0, 1.3, 1.5, 39, 1),
        ("rear", 180, 5, 1.2, 3, 50, 16 / 9),
        ("low", 0, -25, 1, 3, 45, 1),
        ("high", 0, 25, 1, 3, 45, 1),
    ]:
        yield from shot(a, e, name, [*c["center"][:2], h], d, f, r)
    for tag, key in (("tps", "explore"), ("combat", "sweep")):
        d, _, e, f, h = c["unity"].get(key, [5, 5, 14, 55, 1.3])
        yield from shot(180, e, tag, [*c["center"][:2], h], d, f, 16 / 9)


def passes(c):
    return (
        c["passes"]
        or {
            "quick": ["clay"],
            "standard": ["clay", "toon", "silhouette"],
            "full": [
                "clay",
                "geometric",
                "toon",
                "silhouette",
                "normal",
                "depth",
                "wire",
                "unlit",
                "id",
                *c["masks"],
            ],
        }[c["level"]]
    )
