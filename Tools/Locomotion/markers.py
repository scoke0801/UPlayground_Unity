"""특수 리그의 발별 방향과 보폭을 검토한다. Unity 에셋이나 보정 계획은 수정하지 않는다.

저장소 루트에서 python -B Tools/Locomotion/markers.py --survey output/stride
같은 추출의 bones, bindings, samples, surface-markers, surface TSV를 사용한다.
스킨 정점의 모델 기준 Y=0 근처에서 수평 이동이 이어지는 구간을 찾는다.
본은 높이 기준이 달라 별도 참고치로만 남긴다. 실제 지면과 비행 여부는 Unity에서 확인한다.
markers-study/rigs.tsv에는 속도 시험 후보와 보류 근거, points.tsv에는 발별 구간이 남는다.
부분열은 원래 시각의 표본을 건너뛴 민감도 검사다. Unity 저속 재생이나 IK 품질은 측정하지 않는다.
"""
import argparse
import csv
import math
import statistics as stats
from collections import Counter, defaultdict
from pathlib import Path
from typing import NamedTuple

if __package__:
    from .curves import axis, quantile, read, save
else:
    from curves import axis, quantile, read, save


class Span(NamedTuple):
    start: int
    steps: int
    speed: float
    robust: float
    lateral: float


def spans(points, period, direction, plane=0., band=.020):
    """속도 문턱으로 걸음을 나누지 않는다. 높이와 이동 부호로 분리한 다음 양 끝의 입사각만 걷어낸다."""
    n = len(points) // 2
    if n < 8 or len(points) != 2*n or not math.isfinite(period) or period <= 0:
        raise ValueError("두 바퀴의 길이 또는 재생 시간 오류")
    dx, dz = direction
    dt = period / n
    along = [dx*p[0] + dz*p[2] for p in points]
    cross = [dz*p[0] - dx*p[2] for p in points]
    height = [p[1] - plane for p in points]
    signs = []
    for j in range(n):
        d = along[j] - along[j+1]
        grounded = max(abs(height[j]), abs(height[j+1])) <= band
        signs.append((1 if d > 0 else -1) if grounded and d else 0)

    def tangent(a, b):
        # 두 표본 구간의 높이 변화가 진행 거리의 1/4보다 크면 착지·이탈 경사로 본다.
        return abs(height[a]-height[b]) <= .25*abs(along[a]-along[b]) + .0005

    def speed(a, b):
        return (along[a]-along[b]) / ((b-a)*dt)

    found = []
    for start, sign in enumerate(signs):
        if not sign or sign == signs[start-1]:
            continue
        end = start+1
        while end < start+n and signs[end % n] == sign:
            end += 1
        while end-start >= 4 and not tangent(start, start+2):
            start += 1
        while end-start >= 4 and not tangent(end-2, end):
            end -= 1
        steps = end-start
        if steps < 4 or steps*dt < .05:
            continue
        # 실제 거리/시간과 긴 구간별 기울기의 중앙값을 별도로 대조한다.
        robust = stats.median(speed(a, b) for a in range(start, end)
                              for b in range(a+max(1, steps//4), end+1))
        found.append(Span(start % n, steps, speed(start, end), robust,
                          (cross[start]-cross[end])/(steps*dt)))
    return sorted(found)


def drift(points, span, period, direction, pace):
    """두 바퀴를 같은 속도로 평행 이동했을 때 지지 시작점 대비 최대 수평 변위(m)."""
    n = len(points) // 2
    dx, dz = direction
    step = pace*period/n
    worst = 0.
    for j in (span.start, span.start+n):
        x, _, z = points[j][:3]
        for i in range(1, span.steps+1):
            u, _, v = points[(j+i) % (2*n)][:3]
            worst = max(worst, math.hypot(u-x+dx*i*step, v-z+dz*i*step))
    return worst


def dominant(events):
    """진행축과 반대인 움직임도 보존한다. 왕복 중 이동 거리가 더 큰 쪽을 대표 방향으로 쓴다."""
    distance = sum(e.steps*e.speed for e in events)
    return [e for e in events if e.speed*distance > 0]


def chains(markers):
    """동일 사슬의 부모와 자식을 한 표로 센다. 자식 스킨이 누락된 경우에만 조상을 참고한다."""
    paths = {i: m["path"] for i, m in markers.items()}
    skinned = {p.rsplit("/", 1)[-1].casefold() for i, p in paths.items() if markers[i]["status"] != "missing"}
    leaves = []
    for i, path in paths.items():
        if any(q.startswith(path + "/") for q in paths.values()):
            continue
        # Unity 추출기처럼 스킨이 없는 제어용 말단만 제외한다. 다른 사슬의 실제 정점은 이름으로 지우지 않는다.
        parts = path.casefold().rsplit("/", 2)
        if (markers[i]["status"] == "missing" and len(parts) >= 2 and parts[-2].startswith("mch-")
                and "def-" + parts[-1] in skinned):
            continue
        leaves.append(i)
    selected = {}
    for i in leaves:
        available = [j for j, p in paths.items() if markers[j]["status"] != "missing"
                     and (j == i or paths[i].startswith(p+"/"))]
        selected[i] = max(available, key=lambda j: len(paths[j]), default=i)
    return selected


def part(path):
    name = path.lower().split("/")[-1]
    if "finger" in name or "hand" in name:
        return "손·앞발 후보"
    if "front" in name or "fore" in name:
        return "앞다리"
    if "middleleg" in name:
        return "가운데 다리"
    if "back" in name or "hind" in name:
        return "뒷다리"
    if "toe" in name or "foot" in name:
        return "발·발끝"
    return "다리 말단"


def diagnostic(points, period, direction, skin):
    n = len(points)//2
    heights = [p[1] for p in points[:n]]
    plane = 0. if skin else quantile(heights, 1/6)
    events = spans(points, period, direction, plane)
    picked = dominant(events)
    narrow = dominant(spans(points, period, direction, plane, .015))
    repeat = max(math.dist(p, q) for p, q in zip(points, points[n:]))
    # 경계에서 튄 한 점은 다음 변위도 키운다. 양쪽 두 구간씩의 중앙값과 비교한다.
    jump = math.dist(points[n-1][:3], points[n][:3])
    nearby = stats.median(math.dist(points[j][:3], points[j+1][:3]) for j in (n-3, n-2, n, n+1))
    flags = set()
    if jump > max(.020, 2*nearby):
        flags.add("경계 변위 급증")
    if repeat > .002:
        flags.add("두 바퀴 불일치")
    if min(heights) < plane-.050 or max(heights) < plane+.020:
        flags.add("기준면·들림 확인")
    if not picked:
        flags.add("지지 불명")
    else:
        if sum(abs(e.speed)*e.steps for e in events if e not in picked) > .25*sum(abs(e.speed)*e.steps for e in picked):
            flags.add("낮은 자세에서 왕복")
        gaps = [(picked[(k+1) % len(picked)].start-e.start) % n or n for k, e in enumerate(picked)]
        if (max(gaps)-min(gaps)) / stats.median(gaps) > .35:
            flags.add("지지 간격 불균일")
        if any(not .115 <= e.steps/gap <= .72 for e, gap in zip(picked, gaps)):
            flags.add("지지 비율 확인")
        if any(e.speed <= 0 for e in picked):
            flags.add("슬롯과 역방향")
        if any(not .08 <= abs(e.speed) <= 14 or abs(e.lateral) > .42*abs(e.speed) for e in picked):
            flags.add("속도·횡이동 확인")
        if any(abs(e.robust/e.speed-1) > .10 for e in picked):
            flags.add("구간 내 속도 편차")
        if len(narrow) != len(picked) or any(abs(f.speed/e.speed-1) > .10 for e, f in zip(picked, narrow)):
            flags.add("높이 기준에 민감")
    return dict(points=points, events=events, picked=picked, flags=flags, jump=jump, repeat=repeat,
                low=min(heights), high=max(heights), plane=plane,
                speed=stats.median(e.speed for e in picked) if picked else None)


def check_skin(m):
    if m["status"] == "missing":
        return {"스킨 누락"}
    if (m["status"] != "ok" or m["method"] != "BakeMesh" or float(m["weight"]) < .8
            or float(m["near"]) < .75 or float(m["gap"]) > .025 or float(m["floorGap"]) > .05
            or int(m["probes"]) < 24 or int(m["candidates"]) < 3):
        return {"스킨 선정 재확인"}
    return set()


def subsamples(legs, period, direction, pace):
    """30Hz 이상인 절반·1/4 밀도의 모든 시작점에서 같은 다리의 지지 횟수와 속도를 다시 구한다."""
    n = len(next(iter(legs.values()))["points"])//2
    rates, speeds, shifts = [], [], []
    changed = 0
    for skip in (2, 4):
        if n % skip or n/(skip*period) < 29.999:
            continue
        rates.append(n/(skip*period))
        for first in range(skip):
            estimates, errors = [], []
            for r in legs.values():
                points = r["points"][first::skip]
                events = dominant(spans(points, period, direction))
                if len(events) != len(r["picked"]) or any(e.speed <= 0 for e in events):
                    break
                estimates.append(stats.median(e.speed for e in events))
                errors.extend(drift(points, e, period, direction, pace) for e in events)
            else:
                speeds.append(stats.median(estimates))
                shifts.extend(errors)
                continue
            changed += 1
    return dict(부분열Hz="|".join(f"{v:.3f}" for v in rates), 부분열횟수방향불일치=changed if rates else None,
                부분열최저속도=min(speeds, default=None), 부분열최고속도=max(speeds, default=None),
                부분열원속도최대변위mm=max(shifts)*1000 if shifts else None)


def analyse_group(rows, markers, bones, skins, previous, prefab):
    b = rows[0]
    period = (float(b["end"])-float(b["start"]))/float(b["rate"])
    direction = axis(b["slot"])
    slots = "|".join(sorted({r["slot"].split("Locomotion.")[-1] for r in rows}))
    info = dict(표본=b["sample"], 체형=b["shape"], 셋=b["set"], 슬롯=slots, 클립=b["name"],
                GUID=b["clip"], fileID=b["fileId"], 주기초=period)
    chosen = chains(markers)
    flags = set()
    if b["loop"] != "True" or b["complex"] != "False":
        flags.add("비순환·복합")
    if not all(r["slot"].startswith("Motion.Locomotion.") for r in rows):
        flags.add("지상 보행 슬롯 외")
    if len(chosen) < 2:
        flags.add("독립 다리 부족")
    if any(i != j for i, j in chosen.items()):
        flags.add("말단 대신 조상 정점")
    vertices = [(markers[i]["renderer"], markers[i]["vertex"]) for i in chosen.values() if i in skins]
    if len(vertices) != len(set(vertices)):
        flags.add("서로 다른 다리에 같은 정점")
    for i in chosen.values():
        for j in chosen.values():
            if i < j and i in skins and j in skins and all(
                    math.dist(p[:3], q[:3]) < .001 for p, q in zip(skins[i], skins[j])):
                flags.add("서로 다른 다리에 같은 궤적")
    n = len(next(iter(bones.values())))//2
    diagnostics = {}
    for source, data in (("본", bones), ("스킨", skins)):
        for i, points in data.items():
            result = diagnostic(points, period, direction, source == "스킨")
            diagnostics[source, i] = result
            if source == "스킨":
                result["flags"].update(check_skin(markers[i]))
                # 본과 스킨의 단위가 크게 다르면 거리를 보정해 끼워 맞추지 않는다.
                radius = stats.median(math.hypot(*p[:3]) for p in points)
                joint = stats.median(math.hypot(*p[:3]) for p in bones[i])
                if radius < .25*joint or radius > 4*joint:
                    result["flags"].add("본·정점 배율 확인")
    legs = {}
    for i in chosen.values():
        if i not in skins:
            flags.add("스킨 누락")
            continue
        result = diagnostics["스킨", i]
        flags.update(result["flags"])
        if result["speed"] is not None:
            legs[i] = result
    velocities = {i: diagnostics["본", i]["speed"] for i in chosen}
    reverse = sum(v is not None and v < 0 for v in velocities.values())
    if reverse and reverse == len(velocities):
        flags.add("모든 말단 본이 슬롯과 역방향")
    if len(legs) != len(chosen):
        flags.add("독립 지지 부족")
    if len({len(r["picked"]) for r in legs.values()}) > 1:
        flags.add("다리별 횟수 다름")
    speeds = [r["speed"] for r in legs.values()]
    pace = stats.median(speeds) if speeds and min(speeds) > 0 and len(legs) == len(chosen) else None
    worst = held_out = None
    if pace:
        measured = [e.speed for r in legs.values() for e in r["picked"]]
        if (max(measured)-min(measured))/pace > .22:
            flags.add("다리·주기 속도 불일치")
        worst = max(drift(r["points"], e, period, direction, pace) for r in legs.values() for e in r["picked"])
        if len(legs) > 1:
            # 한 다리씩 빼고 구한 속도를 그 다리에서 검증한다.
            held_out = max(drift(r["points"], e, period, direction,
                                 stats.median(v["speed"] for j, v in legs.items() if i != j))
                           for i, r in legs.items() for e in r["picked"])
        if max(worst, held_out or 0.) > .055:
            flags.add("지지 중 수평 변위 55mm 초과")
    order = sorted((e.start, i) for i, r in legs.items() for e in r["picked"])
    air = None
    if len(vertices) == len(chosen) and chosen:
        air = sum(all(skins[i][j][1] > .020 for i in chosen.values()) for j in range(n))/n
    key = b["shape"], b["set"], b["clip"], b["fileId"], slots
    prior = previous.get(key, {})
    if prior and not math.isclose(float(prior["주기초"]), period, abs_tol=.00001):
        prior = {}
    old = float(prior.get("표면중앙속도") or 0.)
    old_drift = None
    if pace and old > 0 and math.isfinite(old):
        old_drift = max(drift(r["points"], e, period, direction, old) for r in legs.values() for e in r["picked"])
    repeats = {len(r["picked"]) for r in legs.values()}
    stride = period*pace/next(iter(repeats)) if pace and len(repeats) == 1 else None
    sensitivity = subsamples(legs, period, direction, pace) if pace else dict(
        부분열Hz="", 부분열횟수방향불일치=None, 부분열최저속도=None, 부분열최고속도=None, 부분열원속도최대변위mm=None)
    if sensitivity["부분열횟수방향불일치"] or any(
            v is not None and abs(v/pace-1) > .10 for v in (sensitivity["부분열최저속도"], sensitivity["부분열최고속도"])):
        flags.add("표본 간격에 따라 횟수·속도 차이")
    summary = dict(**info, 추출프리팹=prefab, 연결프리팹="|".join(sorted({r["prefab"] for r in rows})),
                   독립다리=len(chosen), 스킨지지수=sum(v > 0 for v in speeds), 역방향스킨수=sum(v < 0 for v in speeds),
                   한바퀴표본수=n, 모두20mm초과비율=air,
                   대표구간시작="|".join(f"{j} #{i}" for j, i in order),
                   말단본별속도="|".join(f"#{i} {v:.4f}" for i, v in velocities.items() if v is not None),
                   기존본추정=prior.get("본중앙속도", ""), 기존표면추정=prior.get("표면중앙속도", ""),
                   같은구간기존속도변위mm=old_drift*1000 if old_drift is not None else None,
                   거리시간추정=pace, 동일다리반복거리m=stride,
                   최대변위mm=worst*1000 if worst is not None else None,
                   한발씩제외검증mm=held_out*1000 if held_out is not None else None,
                   **sensitivity,
                   지지위상주의="부분열에서 55mm 초과" if (sensitivity["부분열원속도최대변위mm"] or 0) > 55 else "",
                   판정="보류" if flags else "속도 전용 프리뷰 후보", 시험속도=pace if not flags else None,
                   사유="|".join(sorted(flags)))
    details = []
    for (source, i), r in diagnostics.items():
        m = markers[i]
        used = i in (chosen.values() if source == "스킨" else chosen)
        offset = [math.dist(p[:3], q[:3]) for p, q in zip(r["points"], bones[i])] if source == "스킨" else []
        for e in r["events"] or [None]:
            picked = e in r["picked"]
            shift = drift(r["points"], e, period, direction, pace) if pace and picked else None
            details.append(dict(**info, 마커=i, 부위=part(m["path"]), 경로=m["path"], 자료=source,
                                독립사슬대표=used, 스킨상태=m["status"], 정점=m["vertex"],
                                바인드본=m["bindBone"], 가중치=m["weight"], 근접비=m["near"],
                                전체저점차m=m["floorGap"], 정점사유=m["reason"],
                                기준높이m=r["plane"], 최저m=r["low"], 최고m=r["high"],
                                본정점최단m=min(offset, default=None), 본정점최장m=max(offset, default=None),
                                경계변위mm=r["jump"]*1000, 반복오차mm=r["repeat"]*1000,
                                대표방향구간=picked, 시작=e.start if e else "", 구간수=e.steps if e else "",
                                시작위상=e.start/n if e else "", 지지비=e.steps/n if e else "",
                                속도=e.speed if e else "", 구간기울기중앙값=e.robust if e else "",
                                횡속도=e.lateral if e else "", 지지변위mm=shift*1000 if shift is not None else "",
                                검토="|".join(sorted(r["flags"]))))
    return summary, details


def load_points(folder, filename, ids):
    tracks = defaultdict(lambda: defaultdict(list))
    for r in read(filename, folder):
        if r["sample"] not in ids:
            if filename == "surface":
                raise ValueError(("대상에 없는 스킨 표본", r["sample"]))
            continue
        points = tracks[r["sample"]][int(r["index"])]
        p = tuple(float(r[k]) for k in ("x", "y", "z", "ax", "ay", "az"))
        if int(r["frame"]) != len(points) or not all(map(math.isfinite, p)):
            raise ValueError((filename, "표본 누락·비정상 좌표", r["sample"], r["index"], r["frame"]))
        points.append(p)
    return tracks


def validate(markers, bones, skins):
    wanted = {i for i, m in markers.items() if m["status"] != "missing"}
    if set(bones) != set(markers) or set(skins) != wanted:
        raise ValueError("표본의 본·스킨 목록 불일치")
    lengths = {len(p) for p in bones.values()}
    if len(lengths) != 1 or next(iter(lengths)) % 2:
        raise ValueError("본별 프레임 수 불일치")
    for i, points in skins.items():
        if len(points) != len(bones[i]) or any(
                math.dist(p[3:], q[3:]) > .0001 for p, q in zip(points, bones[i])):
            raise ValueError(("스킨과 본의 프레임·부모 좌표 불일치", i))
        m = markers[i]
        if (int(m["probes"])*8 != len(points) or not m["vertex"] or
                not all(math.isfinite(float(m[k])) for k in ("weight", "near", "gap", "floorGap"))):
            raise ValueError(("정점 정보·표본 길이 오류", i))


def analyse(folder):
    files = ["survey.txt", "surface.txt", "bindings.tsv", "bones.tsv", "samples.tsv",
             "surface.tsv", "surface-markers.tsv"]

    def stamp():
        return [(folder / name).stat().st_mtime_ns for name in files]

    before = stamp()
    if (not (folder/"survey.txt").read_text(encoding="utf-8-sig").startswith("프리팹 ")
            or not (folder/"surface.txt").read_text(encoding="utf-8-sig").startswith("OK ")):
        raise ValueError("Unity 추출 미완료")
    paths = defaultdict(dict)
    for r in read("bones", folder):
        if r["human"] == "False" and paths[r["shape"]].setdefault(int(r["index"]), r["path"]) != r["path"]:
            raise ValueError("같은 리그의 마커 경로 불일치")
    groups = defaultdict(list)
    source = {}
    for r in read("bindings", folder):
        sample = r["sample"]
        if r["shape"] not in paths or int(sample) == 0:
            continue
        original = source.setdefault(sample, r)
        if any(original[k] != r[k] for k in ("shape", "clip", "fileId", "start", "end")):
            raise ValueError(("표본의 리그 또는 클립 불일치", sample))
        key = sample, r["set"], axis(r["slot"]), r["rate"], r["loop"], r["complex"]
        groups[key].append(r)
    markers = defaultdict(dict)
    for m in read("surface-markers", folder):
        sample, i = m["sample"], int(m["index"])
        if sample not in source or i in markers[sample] or paths[source[sample]["shape"]].get(i) != m["path"]:
            raise ValueError(("마커 경로 불일치·중복", sample, i))
        markers[sample][i] = m
    if not groups or set(source) != set(markers):
        raise ValueError("측정 대상 표본 누락")
    bones = load_points(folder, "samples", source)
    skins = load_points(folder, "surface", source)
    for sample, row in source.items():
        if set(markers[sample]) != set(paths[row["shape"]]):
            raise ValueError(("리그의 마커 누락", sample))
        validate(markers[sample], bones[sample], skins[sample])
    # 기존 추정은 대조에만 쓴다. 재추출마다 바뀌는 표본 번호로 조인하지 않는다.
    previous = {}
    path = folder/"surface-summary.csv"
    if path.exists():
        with path.open(encoding="utf-8-sig", newline="") as stream:
            for r in csv.DictReader(stream):
                previous[r["체형"], r["셋"], r["GUID"], r["fileID"], r["슬롯"]] = r
    summaries, details = [], []
    for rows in groups.values():
        s = rows[0]["sample"]
        record, intervals = analyse_group(rows, markers[s], bones[s], skins[s], previous, source[s]["prefab"])
        summaries.append(record)
        details.extend(intervals)
    if before != stamp():
        raise ValueError("검사 중 원시 표가 바뀌었습니다. 추출이 끝난 뒤 다시 실행하세요.")
    return summaries, details


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--survey", type=Path, default=Path("output/stride"))
    args = parser.parse_args()
    rigs, markers = analyse(args.survey)
    out = args.survey/"markers-study"
    out.mkdir(parents=True, exist_ok=True)
    save(rigs, "rigs", out)
    save(markers, "points", out)
    print("리그·슬롯", len(rigs), "본·정점별 구간", len(markers), Counter(r["판정"] for r in rigs))
    for r in rigs:
        if r["시험속도"]:
            print(r["표본"], r["슬롯"], f'{r["시험속도"]:.5f} m/s', r["추출프리팹"])


if __name__ == "__main__":
    main()
