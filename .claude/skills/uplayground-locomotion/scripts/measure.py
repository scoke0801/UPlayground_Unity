"""Unity 이동 기록과 양발 지지 표본을 오프라인으로 검사한다."""
import argparse
import csv
import json
from collections import defaultdict
from itertools import groupby
from math import acos, atan2, ceil, degrees, dist, floor, hypot, isfinite
from pathlib import Path


def number(value):
    result = float(value)
    if not isfinite(result):
        raise ValueError("유한한 수가 필요합니다")
    return result


def samples(args):
    previous = {}
    with args.path.open(encoding="utf-8-sig") as source:
        for line_no, line in enumerate(source, 1):
            if not line.strip():
                continue
            try:
                if args.mode == "trace":
                    f, motion, x, y, z, rate, time = line.translate(
                        str.maketrans("(),", "   ")).split()
                    number(y)
                    number(time)
                    key = ("", motion)
                    value = number(rate)
                    if value < 0:
                        raise ValueError("음수 이동 배율")
                    stream = ""
                else:
                    variant, f, foot, phase, x, z = line.split()
                    value = number(phase)
                    if not 0 <= value < 1:
                        raise ValueError("위상은 0 이상 1 미만입니다")
                    key = stream = (variant, foot)
                frame = int(f)
                x, z = number(x), number(z)
                if stream in previous and frame != previous[stream] + 1:
                    raise ValueError("프레임 누락·중복·역순")
                previous[stream] = frame
                if frame >= args.start and (args.end is None or frame < args.end):
                    yield frame, key, value, x, z
            except ValueError as exc:
                raise ValueError(f"{line_no}행 형식 오류 ({exc})") from exc


def trace(args, rows):
    if args.fps <= 0 or (args.limit is not None and args.limit <= 0):
        raise ValueError("fps와 상한은 양수여야 합니다")
    if not rows or rows[0][0] != args.start:
        raise ValueError("시작 프레임이 없습니다")
    print("시작초\t프레임\t모션\t최대배율\t최대배율프레임\t최대수평속도(m/s)")
    exceeded = False
    prev = None
    previous_speed = previous_gait = None
    changes = []
    acceleration = []
    for (_, motion), block in groupby(rows, key=lambda row: row[1]):
        segment = list(block)
        gait = "walk" if motion in args.walk else "run" if motion in args.run else None
        if previous_gait and gait and gait != previous_gait:
            changes.append(segment[0][0])
        previous_gait = gait
        peak = max(segment, key=lambda row: row[2])
        speeds = []
        for frame, _, _, x, z in segment:
            if prev is not None:
                speeds.append(hypot(x - prev[0], z - prev[1]) * args.fps)
                if previous_speed is not None:
                    acceleration.append(((speeds[-1] - previous_speed) * args.fps, frame))
                previous_speed = speeds[-1]
            prev = x, z
        start = segment[0][0]
        speed = f"{max(speeds):.3f}" if speeds else "-"
        print(f"{(start-args.start)/args.fps:.3f}\t{start}-{frame}\t{motion}\t"
              f"{peak[2]:.4f}\t{peak[0]}\t{speed}")
        exceeded |= args.limit is not None and peak[2] > args.limit + 1e-6
    if set(args.walk).intersection(args.run):
        raise ValueError("같은 모션 이름을 두 걸음에 지정할 수 없습니다")
    if args.walk and args.run:
        print(f"걷기·달리기 직접 전환 {len(changes)}회, 프레임 {changes}")
    if acceleration:
        for label, (value, frame) in (("최소", min(acceleration)), ("최대", max(acceleration))):
            print(f"속력 변화율 {label} {value:.3f} m/s², 프레임 {frame}")
    return exceeded


def feet(args, rows):
    if not 0 < args.stance < 1:
        raise ValueError("지지 길이는 0과 1 사이여야 합니다")
    groups = {}
    for frame, key, phase, x, z in rows:
        groups.setdefault(key, []).append((frame, phase, x, z))
    if not groups:
        raise ValueError("선택 구간에 표본이 없습니다")
    print("조건\t발\t비교표본수\t최대수평변위(mm)\t발생프레임")
    for (variant, foot), points in sorted(groups.items()):
        if points[0][0] != args.start or points[-1][0] != rows[-1][0]:
            raise ValueError(f"{variant}/{foot} 표본 범위가 다릅니다")
        anchor = None
        distances = []
        for frame, phase, x, z in points:
            if phase >= args.stance:
                anchor = None
            elif anchor is None or phase < last:
                anchor = x, z
            else:
                distances.append((hypot(x - anchor[0], z - anchor[1]), frame))
            last = phase
        if not distances:
            raise ValueError(f"{variant}/{foot} 연속 지지 표본이 없습니다")
        distance, frame = max(distances)
        print(f"{variant}\t{foot}\t{len(distances)}\t{distance*1000:.2f}\t{frame}")


def read_capture(path):
    with path.open(encoding="utf-8-sig", newline="") as source:
        reader = csv.DictReader(source, strict=True)
        if not reader.fieldnames or len(set(reader.fieldnames)) != len(reader.fieldnames):
            raise ValueError(f"{path} 헤더 누락 또는 중복")
        for row in reader:
            if None in row or None in row.values():
                raise ValueError(f"{path} {reader.line_num}행 열 수 불일치")
            yield row


def optional(row, field):
    value = row[field]
    return None if value.lower() == "nan" else number(value)


def point(row, joint):
    xyz = tuple(optional(row, joint + axis) for axis in "XYZ")
    return None if None in xyz else xyz


def statistics(points):
    if not points:
        return {"count": 0}
    ordered = sorted(points)
    low = ordered[0]
    high = ordered[-1]
    return {"count": len(points), "min": low[0], "minFrame": low[1], "max": high[0],
            "maxFrame": high[1], "p95": ordered[ceil(.95 * len(points)) - 1][0],
            "mean": sum(x for x, _ in points) / len(points)}


def frame_ranges(indices):
    spans = []
    for frame in indices:
        if spans and frame == spans[-1][1] + 1:
            spans[-1][1] = frame
        else:
            spans.append([frame, frame])
    return spans


def angle_delta(a, b):
    return (a - b + 180) % 360 - 180


def frames(args):
    if args.short <= 0 or args.still < 0 or set(args.walk).intersection(args.run):
        raise ValueError("짧은 구간 기준은 양수, 정지 속도는 0 이상, 걷기와 달리기 키는 서로 달라야 합니다")
    path = args.path / "frames.csv" if args.path.is_dir() else args.path
    rows = {}
    last = None
    for row in read_capture(path):
        f, unity = int(row["frame"]), int(row["unity"])
        if last and (f, unity) != (last[0] + 1, last[1] + 1):
            raise ValueError(f"{f} 프레임 또는 Unity 표본 누락·중복·역순")
        last = f, unity
        rows[f] = row
    end = args.end if args.end is not None else (last[0] + 1 if last else 0)
    if args.start >= end or args.start not in rows or end - 1 not in rows:
        raise ValueError("요청한 프레임 구간이 없습니다")
    bones = {}
    for row in read_capture(args.bones or path.with_name("bones.csv")):
        f, foot = int(row["frame"]), int(row["foot"])
        if f not in rows or foot not in (0, 1) or (f, foot) in bones or row["unity"] != rows[f]["unity"]:
            raise ValueError(f"{f} 프레임 발 {foot} 표본 불일치 또는 중복")
        bones[f, foot] = row

    metrics = defaultdict(list, {"leftSlipMm": [], "rightSlipMm": []})
    events = defaultdict(list)
    anchors = {}
    segments, changes = [], []
    prev_speed = prev_dt = prev_yaw = None
    elapsed = real = 0.
    for f in range(args.start, end):
        r = rows[f]

        def add(name, value):
            if value is not None:
                metrics[name].append((value, f))

        dt, unscaled, scale = (number(r[k]) for k in ("dt", "unscaledDt", "timeScale"))
        if min(dt, unscaled, scale) < 0:
            raise ValueError(f"{f} 프레임 음수 시간")
        if dt == 0:
            events["paused"].append(f)
        if scale != 1:
            events["scaled"].append(f)
        if not int(r["stable"]):
            events["unstableOrNoKcc"].append(f)
        for field in ("timeScale", "dt", "unscaledDt", "slope", "groundY", "strideRate",
                      "graphRate", "stateRate", "scaleX", "scaleY", "scaleZ"):
            add(field, optional(r, field))
        if optional(r, "graphRate") == 0:
            events["graphStopped"].append(f)
        motion = r["motion"]
        gait = "walk" if motion in args.walk else "run" if motion in args.run else None
        if gait:
            add("gaitStrideRate", number(r["strideRate"]))
        if not segments or motion != segments[-1]["motion"]:
            if segments and gait and segments[-1]["gait"] and segments[-1]["gait"] != gait:
                changes.append(f)
            segments.append(dict(motion=motion, gait=gait, start=f, gameStart=elapsed, realStart=real,
                                 seconds=0., unscaledSeconds=0.))
        seg = segments[-1]
        seg["endExclusive"] = f + 1
        seg["seconds"] += dt
        seg["unscaledSeconds"] += unscaled
        for key in ("strideRate", "stateRate", "graphRate"):
            value = optional(r, key)
            if value is not None and (key not in seg or value > seg[key]):
                seg[key] = value
                seg[key + "Frame"] = f
        elapsed += dt
        real += unscaled
        yaw = number(r["yaw"])
        vx, vz = optional(r, "kccX"), optional(r, "kccZ")
        kcc = hypot(vx, vz) if None not in (vx, vz) else None
        add("kccMps", kcc)
        if kcc is None:
            events["missingKcc"].append(f)
        speed = None
        if prev_yaw is not None:
            dx, dz = number(r["dx"]), number(r["dz"])
            distance = hypot(dx, dz)
            turn = abs(angle_delta(yaw, prev_yaw))
            add("yawStepDeg", turn)
            if unscaled:
                add("unscaledRootMps", distance / unscaled)
            if dt:
                speed = distance / dt
                add("rootMps", speed)
                add("yawDegPerSec", turn / dt)
                if speed > args.still:
                    add("travelFacingDeg", abs(angle_delta(degrees(atan2(dx, dz)), yaw)))
                elif turn > .01:
                    events["stationaryTurn"].append(f)
                if kcc is not None:
                    add("speedErrorMps", abs(kcc - speed))
                    add("velocityErrorMps", hypot(dx / dt - vx, dz / dt - vz))
                if prev_speed is not None:
                    add("accelMps2", 2 * (speed - prev_speed) / (prev_dt + dt))
            elif distance:
                events["pausedDisplacement"].append(f)
        prev_speed, prev_dt, prev_yaw = speed, dt, yaw

        for i, side in enumerate(("left", "right")):
            toe, ankle, knee, hip = (point(r, side + j) for j in ("Toe", "Ankle", "Knee", "Hip"))
            for name, pos in (("Toe", toe), ("Ankle", ankle), ("Knee", knee), ("Hip", hip)):
                if pos is None:
                    events[side + name + "Missing"].append(f)
            if ankle and knee and hip:
                upper, lower = dist(hip, knee), dist(knee, ankle)
                add(side + "ThighM", upper)
                add(side + "ShinM", lower)
                if upper * lower:
                    span = dist(hip, ankle)
                    cosine = (upper**2 + lower**2 - span**2) / (2 * upper * lower)
                    add(side + "KneeDeg", degrees(acos(max(-1, min(1, cosine)))))
                    add(side + "Extension", span / (upper + lower))
                else:
                    events[side + "Collapsed"].append(f)
            b = bones.get((f, i))
            key = None
            if b is None:
                events[side + "SampleMissing"].append(f)
            else:
                if not toe or dist(toe, tuple(number(b[k]) for k in "xyz")) > .0001:
                    raise ValueError(f"{f} 프레임 {side} 발끝 좌표 불일치")
                cycle, contact, duration = optional(b, "normalized"), number(b["contact"]), number(b["duration"])
                if not 0 <= duration < 1:
                    raise ValueError(f"{f} 프레임 지지 길이 오류")
                if cycle is not None and (cycle - contact) % 1 < duration:
                    key = (motion, r["clip"], r["set"], r["weapon"], contact, duration, floor(cycle - contact))
                    events[side + "Support"].append(f)
            if i in anchors and (key is None or key != anchors[i][0] or cycle < anchors[i][1]):
                events[side + "Release"].append(f)
                del anchors[i]
            if key is not None:
                if i in anchors:
                    start = anchors[i][2]
                    add(side + "SlipMm", 1000 * hypot(toe[0] - start[0], toe[2] - start[2]))
                else:
                    start = toe
                anchors[i] = key, cycle, start

    result = dict(start=args.start, endExclusive=end, samples=end - args.start, gameSeconds=elapsed,
                  unscaledSeconds=real, gaitTransitions=changes,
                  shortGaits=[s["start"] for s in segments[1:-1] if s["gait"] and s["seconds"] < args.short],
                  segments=segments, metrics={k: statistics(v) for k, v in metrics.items()},
                  ranges={k: frame_ranges(v) for k, v in events.items()})
    report = json.dumps(result, ensure_ascii=False, allow_nan=False, indent=2)
    if args.json:
        if args.json.suffix.lower() != ".json":
            raise ValueError("결과 파일은 .json 확장자를 지정합니다")
        args.json.write_text(report + "\n", encoding="utf-8")
        print(f"{result['samples']}프레임, 걸음 전환 {len(changes)}회, 결과 {args.json}")
    else:
        print(report)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_subparsers(dest="mode", required=True)
    for name in ("trace", "feet", "frames"):
        sub = modes.add_parser(name)
        sub.add_argument("path", type=Path)
        sub.add_argument("--start", type=int, default=0)
        sub.add_argument("--end", type=int)
        if name == "frames":
            sub.add_argument("--json", type=Path)
            sub.add_argument("--bones", type=Path)
            sub.add_argument("--short", type=number, default=.15)
            sub.add_argument("--still", type=number, default=.03)
            sub.add_argument("--walk", action="append", default=[])
            sub.add_argument("--run", action="append", default=[])
        elif name == "trace":
            sub.add_argument("--fps", type=number, required=True)
            sub.add_argument("--limit", type=number)
            sub.add_argument("--walk", action="append", default=[])
            sub.add_argument("--run", action="append", default=[])
        else:
            sub.add_argument("--stance", type=number, required=True)
    options = parser.parse_args()
    try:
        if options.mode == "frames":
            frames(options)
            parser.exit()
        data = list(samples(options))
        if options.end is not None and (not data or data[-1][0] != options.end - 1):
            raise ValueError("요청한 끝 프레임이 없습니다")
        if options.mode == "trace":
            if trace(options, data):
                parser.exit(1, "이동 배율 상한 초과\n")
        else:
            feet(options, data)
    except (ValueError, OSError, KeyError, csv.Error) as error:
        parser.error(str(error))
