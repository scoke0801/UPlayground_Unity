"""LocCapture의 실제 슬롯, 벽 접촉, 전투 이동 배율과 발소리 이벤트 반복을 대조한다.

python -B Tools/Locomotion/play_control.py --out output/stride/control-study output/loc-play25 output/loc-play26
입력은 같은 기록의 frames.csv, control.csv, events.csv다. 구간 양 끝은 원본 프레임을 포함한다.
"""
import argparse
import csv
import json
from bisect import bisect_left
from collections import Counter, defaultdict
from itertools import groupby
from math import ceil, floor, fsum, hypot, isfinite
from pathlib import Path


FRAME_FIELDS = ("frame unity timeScale dt unscaledDt motion weapon set clip clipTime "
                "stateRate graphRate strideRate yaw dx dz kccX kccZ stable")
CONTROL_FIELDS = "frame unity state blocked slot clipCycles"
EVENT_FIELDS = "frame unity motion clipCycles event start"
IDENTITY = ("slot", "motion", "clip", "weapon", "set")
SEGMENT_FIELDS = ("state", *IDENTITY, "blocked", "clock", "timeScale", "graphRate")
GAITS = ("walk", "run", "sprint")
ACTIONS = ("attack", "evade", "hit")
EPSILON = 1e-5
TABLE_FIELDS = {
    "events": ("capture " + EVENT_FIELDS + " foot release matchedFrame kind").split(),
    "loops": ("capture firstFrame lastFrame motion clip slot firstCycle lastCycle kind foot start "
              "events eventFrames repeats missingCandidates missingNearFrames duplicateCandidates").split(),
}


def read_table(path, fields):
    with path.open(encoding="utf-8-sig", newline="") as source:
        reader = csv.DictReader(source, strict=True)
        header = reader.fieldnames or []
        if not set(fields.split()).issubset(header) or len(header) != len(set(header)):
            raise ValueError(f"{path.name} 필수 열 누락 또는 헤더 중복")
        rows = []
        for row in reader:
            if None in row or None in row.values():
                raise ValueError(f"{path.name} {reader.line_num}행 열 수 불일치")
            rows.append(row)
    return header, rows


def number(value, optional=False):
    if optional and value.casefold() == "nan":
        return None
    result = float(value)
    if not isfinite(result):
        raise ValueError("유한한 수가 필요합니다")
    return result


def bit(value):
    if value not in ("0", "1"):
        raise ValueError(f"0 또는 1이 필요합니다 ({value!r})")
    return int(value)


def classify(row):
    # 정면이 막히면 GroundMove 안에서도 Idle을 재생한다. 전투·사망은 상태를 먼저 본다.
    state = row["state"].casefold()
    if state in ("death", "dead", "die"):
        return "death"
    if state.endswith("attack") or state in ("skill", "cast"):
        return "attack"
    if state in ("dodge", "evade", "evasion", "dash", "roll", "backstep"):
        return "evade"
    if state in ("hit", "hurt", "stun", "knockdown", "stagger", "knockback"):
        return "hit"
    parts = row["slot"].casefold().split(".")
    if parts[:2] == ["motion", "locomotion"]:
        parts = parts[2:]
    return parts[0] if parts and parts[0] in (*GAITS, "idle") else "other"


def clock(row):
    if not row["dt"] or not row["timeScale"]:
        return "정지"
    if row["graphRate"] is None or row["graphRate"] <= 0:
        return "그래프 미측정·정지·역재생"
    if abs(row["timeScale"] - 1) > EPSILON or abs(row["graphRate"] - 1) > EPSILON:
        return "배속"
    return "정속"


def wall_condition(row, still):
    if not row["blocked"]:
        return ""
    if (not row["normal"] or row["kind"] not in (*GAITS, "idle")
            or row["kcc"] is None or not row["stable"]):
        return "제외"
    if row["kcc"] <= still:
        return "정지·대기" if row["kind"] == "idle" else "정지·보행 후보"
    if row["kind"] == "idle":
        return "이동·대기 후보"
    return "이동·감속 후보" if row["strideRate"] < 1 - EPSILON else "이동·1배 이상"


def measure(row, prev, still):
    for key in ("timeScale", "dt", "unscaledDt", "strideRate", "yaw"):
        row[key] = number(row[key])
    if min(row[k] for k in ("timeScale", "dt", "unscaledDt", "strideRate")) < 0:
        raise ValueError("음수 시간 또는 이동 배율")
    for key in ("graphRate", "stateRate", "clipTime", "clipCycles", "kccX", "kccZ", "dx", "dz"):
        row[key] = number(row[key], optional=True)
    if (row["kccX"] is None) != (row["kccZ"] is None):
        raise ValueError("KCC 두 축 중 한쪽 누락")
    if prev and None in (row["dx"], row["dz"]):
        raise ValueError("화면 변위 누락")
    row["stable"], row["blocked"] = bit(row["stable"]), bit(row["blocked"])
    row["kind"], row["clock"] = classify(row), clock(row)
    valid = row["clip"].casefold() not in ("", "none", "null", "-") and row["kind"] != "death"
    row["active"] = valid and row["clock"] in ("정속", "배속")
    row["normal"] = valid and row["clock"] == "정속"
    row["kcc"] = None if row["kccX"] is None else hypot(row["kccX"], row["kccZ"])
    row["wall"] = wall_condition(row, still)
    row["speed"] = row["accel"] = row["yawStep"] = row["yawRate"] = None
    row["adjacent"] = prev is not None and row["active"] and prev["active"]
    row["directGaitChange"] = False
    if not row["adjacent"]:
        return
    # 피격 시작과 히트스톱이 겹치면 상태는 바뀌어도 화면 차분은 이어갈 수 없다.
    if any(row[k] != prev[k] for k in ("timeScale", "graphRate")):
        return
    dt = row["dt"]
    row["speed"] = hypot(row["dx"], row["dz"]) / dt
    row["yawStep"] = abs((row["yaw"] - prev["yaw"] + 180) % 360 - 180)
    row["yawRate"] = row["yawStep"] / dt
    if prev["speed"] is not None:
        row["accel"] = 2 * (row["speed"] - prev["speed"]) / (dt + prev["dt"])
    row["directGaitChange"] = (row["normal"] and row["kind"] in GAITS and prev["kind"] in GAITS
                               and row["kind"] != prev["kind"] and row["set"] == prev["set"]
                               and row["weapon"] == prev["weapon"])


def read_frames(folder, still):
    _, rows = read_table(folder / "frames.csv", FRAME_FIELDS)
    _, controls = read_table(folder / "control.csv", CONTROL_FIELDS)
    if not rows or len(rows) != len(controls):
        raise ValueError(f"프레임·제어 기록이 비었거나 개수가 다릅니다 ({len(rows)}, {len(controls)})")
    first_unity = int(rows[0]["unity"])
    for index, (row, control) in enumerate(zip(rows, controls)):
        expected = index, first_unity + index
        if any((int(r["frame"]), int(r["unity"])) != expected for r in (row, control)):
            raise ValueError(f"{index} 프레임 또는 Unity 번호 불일치·누락·중복·역순")
        row.update({k: control[k] for k in ("state", "slot", "blocked", "clipCycles")})
        row["frame"], row["unity"] = expected
        try:
            measure(row, rows[index-1] if index else None, still)
        except ValueError as error:
            raise ValueError(f"{index} 프레임 {error}") from error
    return rows


def read_events(folder, frames):
    header, events = read_table(folder / "events.csv", EVENT_FIELDS)
    detailed = header == (EVENT_FIELDS + " foot release").split()
    if not detailed and header != EVENT_FIELDS.split():
        raise ValueError("events.csv 헤더 형식을 확인하세요")
    last_frame = last_unity = -1
    for line, event in enumerate(events, 2):
        f, u = int(event["frame"]), int(event["unity"])
        index = u - frames[0]["unity"]
        if (f < last_frame or u < last_unity or abs(index - f) > 1
                or not 0 <= f < len(frames) or not 0 <= index < len(frames)):
            raise ValueError(f"events.csv {line}행 프레임·Unity 번호 불일치 또는 역순")
        last_frame, last_unity = f, u
        event.update(frame=f, unity=u, start=number(event["start"]),
                     clipCycles=number(event["clipCycles"], optional=True))
        # 콜백과 프레임 끝의 상태가 서로 한 장 늦을 수 있다. 한 이벤트는 한 표본에만 붙인다.
        choices = [j for j in (f, f-1, f+1) if 0 <= j < len(frames)
                   and abs(j - index) <= 1 and frames[j]["motion"] == event["motion"]]
        if not choices or not event["event"]:
            raise ValueError(f"events.csv {line}행 대응하는 모션 또는 이벤트 없음")

        def distance(j):
            a, b = event["clipCycles"], frames[j]["clipCycles"]
            return (abs(a-b) if None not in (a, b) else float("inf"), abs(j-index), abs(j-f))

        event["matchedFrame"] = min(choices, key=distance)
        event["kind"] = "기타"
        if event["event"] == "FootstepEvent":
            if detailed:
                if not event["foot"].strip():
                    raise ValueError(f"events.csv {line}행 발 식별자 누락")
                event["kind"] = "해제" if bit(event["release"]) else "발소리 요청"
            else:
                event["kind"] = "구형·미분류"
    return detailed, events


def short_gaits(frames, short):
    # 벽 접촉 on/off나 지지발 전환만으로 같은 걸음을 자르지 않는다.
    starts = []
    for _, group in groupby(frames, lambda r: r["slot"]):
        rows = list(group)
        first, last = rows[0]["frame"], rows[-1]["frame"]
        if first == 0 or last == len(frames) - 1 or any(r["kind"] not in GAITS for r in rows):
            continue
        if not all(r["normal"] for r in frames[first-1:last+2]):
            continue
        if fsum(r["dt"] for r in rows) < short:
            starts.append(first)
    return starts


def extrema(rows, field):
    valid = [r for r in rows if r["active"] and r[field] is not None]
    result = {field + "First": rows[0][field] if rows[0]["active"] else None}
    for suffix, select in (("Min", min), ("Max", max)):
        row = select(valid, key=lambda r: r[field]) if valid else None
        result[field + suffix] = row[field] if row else None
        result[field + suffix + "Frame"] = row["frame"] if row else None
    return result


def segment_rows(frames, short_starts):
    for _, group in groupby(frames, lambda r: tuple(r[k] for k in SEGMENT_FIELDS)):
        rows = list(group)
        first, last = rows[0], rows[-1]
        segment = dict(firstFrame=first["frame"], lastFrame=last["frame"], frames=len(rows),
                       gameSeconds=fsum(r["dt"] for r in rows), kind=first["kind"],
                       **{k: first[k] for k in SEGMENT_FIELDS},
                       shortGait=int(first["frame"] in short_starts),
                       directGaitChange=int(first["directGaitChange"]),
                       yawFirst=first["yaw"], yawLast=last["yaw"],
                       clipCyclesFirst=first["clipCycles"], clipCyclesLast=last["clipCycles"])
        for field in ("speed", "kcc", "strideRate", "stateRate", "yawStep", "yawRate", "accel"):
            segment.update(extrema(rows, field))
        steps = [r["yawStep"] for r in rows if r["yawStep"] is not None]
        segment["yawTravelDeg"] = fsum(steps) if steps else None
        segment["wall"] = " / ".join(dict.fromkeys(r["wall"] for r in rows))
        segment["actionRateCandidates"] = sum(rate_candidate(r) for r in rows)
        yield segment


def rate_candidate(row):
    return row["active"] and row["kind"] in ACTIONS and abs(row["strideRate"] - 1) > EPSILON


def gait_runs(frames):
    # control의 clipCycles는 원본 클립 한 바퀴가 1이다. 양발의 지지 위상과 다르다.
    run = []
    for row in frames:
        usable = row["active"] and row["kind"] in GAITS and None not in (row["clipCycles"], row["clipTime"])
        if run and (not usable or any(row[k] != run[-1][k] for k in IDENTITY)
                    or row["clipTime"] < run[-1]["clipTime"]
                    or not 0 < row["clipCycles"] - run[-1]["clipCycles"] < 1):
            yield run
            run = []
        if usable:
            run.append(row)
    if run:
        yield run


def loop_rows(frames, events):
    # 원본에 이벤트가 없을 수도 있다. 한 번이라도 본 동일 발·시작초·해제 여부만 비교한다.
    by_frame = defaultdict(list)
    for event in events:
        if event["event"] == "FootstepEvent":
            by_frame[event["matchedFrame"]].append(event)
    for run in gait_runs(frames):
        cycles = [r["clipCycles"] for r in run]
        base = dict(firstFrame=run[0]["frame"], lastFrame=run[-1]["frame"],
                    motion=run[0]["motion"], clip=run[0]["clip"], slot=run[0]["slot"],
                    firstCycle=cycles[0], lastCycle=cycles[-1])
        keys = defaultdict(list)
        for row in run:
            for event in by_frame[row["frame"]]:
                keys[event["start"], event.get("foot", ""), event["kind"]].append(row)
        if not keys:
            yield dict(**base, kind="발소리 이벤트 미관측")
        for (start, foot, kind), samples in keys.items():
            # 처음 실행된 시점의 원본 위상을 기준으로 한다. 가감속 중 초 간격은 일정하지 않다.
            anchor = samples[0]["clipCycles"]
            seen = Counter(round(r["clipCycles"] - anchor) for r in samples)
            missing = []
            if len(run) > 3:
                # 부분 녹화나 클립 교체 경계의 한 프레임 오차로 누락을 단정하지 않는다.
                first = floor(cycles[1] - anchor) + 1
                last = ceil(cycles[-2] - anchor)
                missing = [run[bisect_left(cycles, anchor+n)]["frame"] for n in range(first, last)
                           if n not in seen]
            yield dict(**base, kind=kind, foot=foot, start=start, events=len(samples),
                       eventFrames=" ".join(str(r["frame"]) for r in samples),
                       repeats=len(seen)-1, missingCandidates=len(missing),
                       missingNearFrames=" ".join(map(str, missing)),
                       duplicateCandidates=len(samples)-len(seen))


def ranges(frames, predicate):
    result = []
    for row in frames:
        if predicate(row):
            f = row["frame"]
            if result and result[-1][1] + 1 == f:
                result[-1][1] = f
            else:
                result.append([f, f])
    return result


def loop_counts(rows):
    return {k: sum(r.get(k, 0) for r in rows)
            for k in ("repeats", "missingCandidates", "duplicateCandidates")}


def analyze(folder, still=.03, short=.15):
    frames = read_frames(folder, still)
    detailed, events = read_events(folder, frames)
    starts = short_gaits(frames, short)
    segments = list(segment_rows(frames, starts))
    loops = list(loop_rows(frames, events))
    transitions = {k: [r["frame"] for prev, r in zip(frames, frames[1:])
                       if r["adjacent"] and r[k] != prev[k]]
                   for k in ("state", *IDENTITY, "blocked")}
    counts = Counter(e["kind"] for e in events)
    distances = [r["speed"] * r["dt"] for r in frames if r["speed"] is not None]
    by_kind = defaultdict(list)
    for row in loops:
        if "events" in row:
            by_kind[row["kind"]].append(row)
    summary = dict(
        capture=folder.name, frames=len(frames), segments=len(segments),
        gameSeconds=fsum(r["dt"] for r in frames), paused=ranges(frames, lambda r: r["clock"] == "정지"),
        scaledFrames=sum(r["clock"] == "배속" for r in frames),
        rootDeltaSamples=len(distances), rootTravelM=fsum(distances) if distances else None,
        deathFrames=sum(r["kind"] == "death" for r in frames),
        gaitFrames=sum(r["normal"] and r["kind"] in GAITS for r in frames),
        changes={k: len(v) for k, v in transitions.items()}, changeFrames=transitions,
        directGaitChanges=[r["frame"] for r in frames if r["directGaitChange"]],
        shortGaits=starts, wallFrames=Counter(r["wall"] for r in frames if r["blocked"]),
        wallCandidates=ranges(frames, lambda r: r["wall"].endswith("후보")),
        actionFrames={k: sum(r["active"] and r["kind"] == k for r in frames) for k in ACTIONS},
        actionRateCandidates=ranges(frames, rate_candidate),
        eventFormat="발·해제 구분" if detailed else "구형·발소리와 해제 구분 불가",
        eventTypes=Counter(e["event"] for e in events),
        offsetEvents=sum(e["matchedFrame"] != e["frame"] or frames[e["matchedFrame"]]["unity"] != e["unity"]
                         for e in events),
        requests=counts["발소리 요청"] if detailed else None, releases=counts["해제"] if detailed else None,
        unclassified=counts["구형·미분류"], loopByKind={k: loop_counts(v) for k, v in by_kind.items()},
        **loop_counts(loops))
    return summary, {"segments": segments, "events": events, "loops": loops}


def report(folders, out, still=.03, short=.15):
    if not folders or len({p.name.casefold() for p in folders}) != len(folders):
        raise ValueError("입력 누락 또는 폴더 이름 중복")
    if any(out.resolve().is_relative_to(p.resolve()) for p in folders) or any(
            (out / filename).exists() for filename in ("frames.csv", "control.csv")):
        raise ValueError("입력 폴더 밖에 출력하세요")
    if not isfinite(still) or not isfinite(short) or still < 0 or short <= 0:
        raise ValueError("정지 속도는 0 이상, 짧은 걸음 기준은 양수여야 합니다")
    captures = []
    tables = defaultdict(list)
    for folder in folders:
        try:
            summary, data = analyze(folder, still, short)
        except (ValueError, OSError, csv.Error) as error:
            raise ValueError(f"{folder} {error}") from error
        captures.append(summary)
        for key, rows in data.items():
            tables[key].extend(dict(capture=folder.name, **row) for row in rows)
    result = dict(stillMps=still, shortSeconds=short, frames=sum(c["frames"] for c in captures),
                  notes=[
                      "원본 프레임 양 끝 포함. 첫 표본과 시간 중단·배속 전환은 차분에서 제외한다.",
                      "rootTravelM은 차분 가능한 화면 변위의 합이다. 상태 변화는 연속 재생 표본끼리 센다.",
                      "speed는 화면 속력, kcc는 물리 속력(m/s), accel은 화면 속력 변화율(m/s²)이다.",
                      "yawTravelDeg는 직전 프레임부터 구한 회전각 절댓값의 합이다. yawRate는 도/초다.",
                      "벽은 정속·접지 중 KCC와 실제 슬롯으로 판정한다. 이동 감속 후보는 이동 배율이 1 미만이다.",
                      "공격·회피·피격의 이동 배율 이탈은 전파 후보이며 최종 재생 속도를 뜻하지 않는다.",
                      "원본 클립 내 동일 발·시작초·해제 여부의 반복을 비교한다. 발소리 요청은 실제 음향 확인과 구분한다.",
                      "구형은 시작초만 비교한다. repeats는 최초 관측을 뺀 반복 횟수이며 해제도 포함한다.",
                      "미관측은 통과 근거가 아니다. 파일 끝만으로 녹화 완주 여부를 알 수 없다.",
                  ], captures=captures)
    out.mkdir(parents=True, exist_ok=True)
    for name, rows in tables.items():
        fields = TABLE_FIELDS[name] if name != "segments" else list(rows[0])
        with (out / f"{name}.csv").open("w", encoding="utf-8-sig", newline="") as dest:
            writer = csv.DictWriter(dest, fieldnames=fields)
            writer.writeheader()
            writer.writerows(rows)
    (out / "summary.json").write_text(json.dumps(result, ensure_ascii=False, indent=2, allow_nan=False)
                                      + "\n", encoding="utf-8")
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("folders", type=Path, nargs="+")
    parser.add_argument("--still", type=number, default=.03, help="KCC 정지 속력 상한(m/s)")
    parser.add_argument("--short", type=number, default=.15, help="짧은 걸음 기준(게임 초)")
    options = parser.parse_args()
    try:
        result = report(options.folders, options.out, options.still, options.short)
    except (OSError, ValueError, csv.Error) as error:
        parser.error(str(error))
    print(f"기록 {len(result['captures'])}개, {result['frames']}프레임, 결과 {options.out}")


if __name__ == "__main__":
    main()
