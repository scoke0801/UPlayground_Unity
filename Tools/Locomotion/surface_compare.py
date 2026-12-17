"""Unity 측정과 표면 추출을 같은 리그에서 마친 후 프로젝트 루트에서 실행한다.

python -B Tools/Locomotion/surface_compare.py --survey output/stride
surface-summary.csv는 클립·슬롯, surface-feet.csv는 마커·지지 구간별 결과다.
첫 바퀴에서 각 발의 모든 지지 후보를 구하고 둘째 바퀴에서 반복 오차를 확인한다.
위상은 클립 전체 기준이다. 같은 표면 지지 구간에 기존 본 추정 속도와 새 공통 속도를
각각 넣어 수평 변위를 대조한다. 두 수치는 모두 보정 전 프리뷰 추정치다.
속도 추천은 에셋 쓰기나 관절 고정을 승인하지 않으며, 판정 한계는 검토용이다.
"""
import argparse
import csv
import math
import statistics as stats
import sys
from collections import Counter, defaultdict
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path("Tools/Locomotion").resolve()))
from curves import measure, quantile, slope
from special import direction, join, read, selection
from report import save


def tracks(folder, name, ids):
    out = defaultdict(list)
    for row in read(folder, name):
        if row["sample"] not in ids:
            continue
        key = row["sample"], row["index"]
        point = tuple(float(row[k]) for k in ("x", "y", "z", "ax", "ay", "az"))
        if int(row["frame"]) != len(out[key]) or not all(map(math.isfinite, point)):
            raise ValueError((name, key, row["frame"]))
        out[key].append(point)
    return out


def windows(points, period, axis):
    """순환 경계를 넘는 지지 구간도 한 번만 센다. 좌우 짝이나 정수 분할은 가정하지 않는다."""
    n = len(points)//2
    if n < 8 or len(points) != 2*n or not period > 0:
        raise ValueError("측정 길이 오류")
    dt = period/n
    x, z = axis
    along = [x*p[0]+z*p[2] for p in points]
    cross = [z*p[0]-x*p[2] for p in points]
    y = [p[1] for p in points[:n]]
    low = quantile(y, .04)
    lift = quantile(y, .94)-low
    repeat = max(math.dist(a[:3], b[:3]) for a, b in zip(points, points[n:]))
    # 미분 간격은 한 클립의 길이가 아닌 실제 시간으로 잡아 긴 클립의 빠른 걸음을 보존한다.
    step = min(n//4, max(1, round(.018/dt)))
    v = [(along[(j-step) % n]-along[(j+step) % n])/(2*dt*step) for j in range(n)]
    down = [lift >= .002 and h <= low + max(.003, .28*lift) for h in y]
    speeds = [s for d, s in zip(down, v) if d and s > .05]
    median = stats.median(speeds) if speeds else 0
    mask = [d and median > 0 and median*.52 <= s <= median*1.56 for d, s in zip(down, v)]
    events = []
    for j, valid in enumerate(mask):
        if not valid or mask[j-1]:
            continue
        end = j+1
        while end < j+n and mask[end % n]:
            end += 1
        if end-j < 4:
            continue
        speed = -slope(along[j:end])/dt
        lateral = slope(cross[j:end])/dt
        events.append(dict(start=j, steps=end-j-1, phase=j/n, length=(end-j-1)/n,
                           speed=speed, lateral=lateral))
    return dict(events=events, low=low, lift=lift, repeat=repeat, n=n, dt=dt)


def drift(points, event, step, axis):
    """두 바퀴 각각의 첫 접점으로부터 최대 XZ 변위를 구한다."""
    n = len(points)//2
    peak = 0.
    for start in (event["start"], event["start"]+n):
        x, _, z = points[start][:3]
        for j in range(1, event["steps"]+1):
            u, _, v = points[(start+j) % (2*n)][:3]
            peak = max(peak, math.hypot(u-x+j*step*axis[0], v-z+j*step*axis[1]))
    return peak


def spread(values):
    return (max(values)-min(values))/stats.median(values) if values and min(values) > 0 else None


def fmt(value, scale=1):
    return round(value*scale, 5 if scale == 1 else 2) if value is not None else ""


def compare(group, paths, meta, bones, skin):
    b = group[0]
    sample = b["sample"]
    axis = direction(b["slot"])
    period = (float(b["end"])-float(b["start"]))/float(b["rate"])
    excluded = selection(paths)
    ids = set(paths)-set(excluded)
    info = dict(표본=sample, 체형=b["shape"], 셋=b["set"], 슬롯=join(r["slot"].split("Locomotion.")[-1] for r in group),
                클립=b["name"], GUID=b["clip"], fileID=b["fileId"], 주기초=fmt(period))
    old, faces, issues = {}, {}, defaultdict(set)
    used = set()
    flags = set()
    if len(ids) < 2:
        flags.add("독립 마커 부족")
    if "반대쪽 앞발 미검출" in excluded.values():
        flags.add("반대쪽 앞발 미검출")
    if b["loop"] != "True" or b["complex"] != "False":
        flags.add("비순환 또는 복합")
    for i in sorted(paths, key=int):
        key = sample, i
        m = meta[key]
        if paths[i] != m["path"]:
            raise ValueError(("마커 경로 변경", key, paths[i], m["path"]))
        old[i] = measure(bones[key], period, axis)
        if m["status"] == "missing":
            if key in skin:
                raise ValueError(("누락 마커에 좌표 존재", key))
            issues[i].add("정점 없음")
            continue
        pts = skin[key]
        if not pts or len(pts) != len(bones[key]) or any(
                math.dist(a[3:], b[3:]) > .0001 for a, b in zip(pts, bones[key])):
            raise ValueError(("바퀴 길이 또는 부모 본 불일치", key))
        if m["status"] != "ok" or m["method"] != "BakeMesh":
            issues[i].add("표면 선택 검토")
        if (float(m["weight"]) < .6 or float(m["near"]) < .75 or float(m["gap"]) > .025
                or int(m["probes"]) < 24):
            issues[i].add("낮은 가중치 또는 접점 불안정")
        identity = m["renderer"], m["vertex"]
        if i in ids:
            if identity in used:
                flags.add("다른 발의 정점 중복")
            used.add(identity)
        face = faces[i] = windows(pts, period, axis)
        if face["repeat"] > .002:
            issues[i].add("두 바퀴 차이")
        events = face["events"]
        if not events:
            issues[i].add("지지 불명")
            continue
        phases = [e["phase"] for e in events]
        gaps = [q-p for p, q in zip(phases, phases[1:]+[phases[0]+1])]
        if spread(gaps) > .35:
            issues[i].add("접점 간격 불균일")
        for e, gap in zip(events, gaps):
            if not .115 <= e["length"]/gap <= .72:
                issues[i].add("짧거나 긴 지지")
            if not .08 <= e["speed"] <= 14 or abs(e["lateral"]) > .42*e["speed"]:
                issues[i].add("속도 또는 방향 이상")
        if (spread([e["speed"] for e in events]) or 0) > .22:
            issues[i].add("주기별 속도 불일치")
    # 각 발을 한 표로 계산한다. 더 자주 움직이는 다리에 과도한 가중치를 주지 않는다.
    speeds = [stats.median(e["speed"] for e in f["events"]) for i, f in faces.items()
              if i in ids and f["events"]]
    original = [c["speed"] for i, c in old.items() if i in ids and c["speed"] > 0]
    base = stats.median(original) if original else None
    pace = stats.median(speeds) if speeds else None
    span = spread(speeds)
    if len(speeds) != len(ids) or not pace:
        flags.add("지지 마커 부족")
    if span is not None and span > .22:
        flags.add("발별 속도 차이")
    floors = [f["low"] for i, f in faces.items() if i in ids]
    height = max(floors)-min(floors) if floors else None
    if height is not None and height > .06:
        flags.add("접지 높이 차이")
    details, order, before, after = [], [], [], []
    for i in sorted(paths, key=int):
        key = sample, i
        m, prior = meta[key], old[i]
        face = faces.get(i, {})
        events = face.get("events", [])
        for e in events or [None]:
            delta = prev = current = None
            if e:
                if prior["length"]:
                    phases = [(prior["start"]+k)/prior["cycles"] for k in range(prior["cycles"])]
                    delta = min(((e["phase"]-p+.5) % 1-.5 for p in phases), key=abs)
                if base:
                    prev = drift(skin[key], e, base*face["dt"], axis)
                if pace:
                    current = drift(skin[key], e, pace*face["dt"], axis)
                if i in ids:
                    order.append((e["phase"], i))
                    if prev is not None:
                        before.append(prev)
                    if current is not None:
                        after.append(current)
                        if current > .055:
                            issues[i].add("지지 중 변위 55mm 초과")
            details.append(dict(**info, 마커=i, 경로=paths[i], 제외=excluded.get(i, ""),
                상태=m["status"], 메시=m["renderer"], 정점=m["vertex"], 가중치=m["weight"],
                근접비율=m["near"], 간극m=m["gap"], 선정근거=m["reason"],
                본저점mm=fmt(prior["low"], 1000), 표면저점mm=fmt(face.get("low"), 1000),
                두바퀴오차mm=fmt(face.get("repeat"), 1000), 본속도=fmt(prior["speed"]),
                본주기수=prior["cycles"], 본주기내착지=fmt(prior["start"]) if prior["length"] else "",
                본주기내지지=fmt(prior["length"]), 표면지지횟수=len(events),
                표면착지=fmt(e["phase"]) if e else "", 표면지지=fmt(e["length"]) if e else "",
                최근본착지와위상차=fmt(delta), 표면속도=fmt(e["speed"]) if e else "",
                표면횡속도=fmt(e["lateral"]) if e else "", 본속도표면변위mm=fmt(prev, 1000),
                표면속도표면변위mm=fmt(current, 1000)))
    for row in details:
        row["검토"] = join(issues[row["마커"]])
    flags.update(s for i in ids for s in issues[i])
    if before and after and max(after) > max(before)+.002:
        flags.add("기존 속도보다 최대 변위 증가")
    summary = dict(**info, 프리팹=join(r["prefab"] for r in group), 대상마커=len(ids),
                   지지마커=len(speeds), 착지순서="|".join(f"{p:.4f} #{i}" for p, i in sorted(order)),
                   본중앙속도=fmt(base), 표면중앙속도=fmt(pace), 다리속도범위비=fmt(span),
                   저점높이차mm=fmt(height, 1000), 본속도표면최대변위mm=fmt(max(before, default=None), 1000),
                   표면속도표면최대변위mm=fmt(max(after, default=None), 1000),
                   판정="보류" if flags else "프리뷰 속도 시험 후보",
                   속도추천="" if flags else fmt(pace), 사유=join(flags) or "재생 상한·목표 속도·실전 지면 별도 확인")
    return summary, details


def analyse(folder):
    if not (folder/"surface.txt").read_text(encoding="utf-8-sig").startswith("OK "):
        raise ValueError("Unity 표면 추출 미완료")
    paths, groups, meta = defaultdict(dict), defaultdict(list), {}
    for r in read(folder, "bones"):
        if r["human"] == "False":
            if paths[r["shape"]].setdefault(r["index"], r["path"]) != r["path"]:
                raise ValueError("동일 체형의 마커 불일치")
    expected = set()
    for r in read(folder, "bindings"):
        if r["shape"] not in paths or int(r["sample"]) == 0:
            continue
        key = tuple(r[k] for k in ("sample", "shape", "set", "clip", "fileId", "start", "end", "rate", "loop", "complex"))
        groups[key, direction(r["slot"])].append(r)
        expected.update((r["sample"], i) for i in paths[r["shape"]])
    for r in read(folder, "surface-markers"):
        key = r["sample"], r["index"]
        if key in meta:
            raise ValueError(("중복 마커", key))
        meta[key] = r
    if not expected or expected != set(meta):
        raise ValueError(("표면 마커 목록 불일치", sorted(expected ^ set(meta))[:5]))
    ids = {k[0] for k in expected}
    bones = tracks(folder, "samples", ids)
    skin = tracks(folder, "surface", ids)
    if set(bones) != expected or set(skin) != {k for k in meta if meta[k]["status"] != "missing"}:
        raise ValueError("표본·본·선택 정점 키 불일치")
    summary, details = [], []
    for key, group in sorted(groups.items()):
        row, legs = compare(group, paths[group[0]["shape"]], meta, bones, skin)
        summary.append(row)
        details.extend(legs)
    return summary, details


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--survey", type=Path, default=Path("output/stride"))
    parser.add_argument("--out", type=Path)
    args = parser.parse_args()
    out = args.out or args.survey
    summary, details = analyse(args.survey)
    out.mkdir(parents=True, exist_ok=True)
    save(out/"surface-summary.csv", summary)
    save(out/"surface-feet.csv", details)
    print("클립·슬롯", len(summary), "발 구간·누락", len(details), Counter(r["판정"] for r in summary))


if __name__ == "__main__":
    main()
