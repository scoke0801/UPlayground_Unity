"""LocCapture 결과를 세션·동작·이동 조건별로 집계한다. 표본이 없는 항목은 빈칸이다.

capture는 전체, category는 세트·무기·동작 유형, segment는 연속 구간이다.
condition은 표본 시점의 상황이다. steadyOnlySlip은 착지부터 해당 표본까지 계속
정속인 경우에만 집계한다. Slip은 지지 첫 관측점 대비 수평 누적 변위(mm)다.
세션별 JSON은 원본 스킬 결과이며 정지·비보행 제외 판정은 CSV를 사용한다.
"""
import argparse
import csv
import re
import sys
from collections import defaultdict
from math import atan2, degrees, floor, hypot
from pathlib import Path
from statistics import median
from types import SimpleNamespace

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[2] /
                       ".claude/skills/uplayground-locomotion/scripts"))
import measure as m

GAITS = {"walk", "run", "sprint"}
EMPTY = {"", "none", "null", "-"}
# 분류 우선순위가 중요하다. Sprint_F_To_Idle 같은 정지 클립을 전력 질주로 세지 않는다.
TOKENS = [
    ("reaction", "hit hurt death dead die knockdown knocked stun stagger damage"),
    ("evade", "step evade evasion roll dodge dash backstep"),
    ("attack", "attack atk combo skill ability cast strike"),
    ("transition", "stop stopping brake start starting end pivot landing"),
    ("turn", "turn turning"),
    ("idle", "idle idlea idleb rest"),
    ("special", "jump swim fly fall climb glide burrow"),
    ("sprint", "sprint sprinting spr"),
    ("run", "run running jog jogging rn"),
    ("walk", "walk walking wk wlk strafe"),
]
# 알려진 촬영 조건은 입력에만 주석으로 붙이고 계산식에는 반영하지 않는다.
NOTES = {"loc-play12": "벽 시험", "loc-play13": "벽 시험",
         "loc-play16": "교대로 중단, 이후 액터 미포함", "loc-play17": "사망 포함, 사망 시점 미확정"}


def classify(row):
    def scan(name):
        text = re.sub(r"([a-z])([A-Z])", r"\1_\2", name).lower()
        tokens = set(re.findall("[a-z]+", text))
        if re.search(r"(?:light|heavy)_\d+_flow", text):
            return "attack"
        return next((key for key, words in TOKENS if tokens.intersection(words.split())), None)

    motion, clip = row["motion"], row["clip"]
    if motion.lower() in EMPTY and clip.lower() in EMPTY:
        return "unknown"
    by_motion, by_clip = scan(motion), scan(clip)
    if by_motion in GAITS and by_clip and by_clip != by_motion:
        return "unknown"
    return by_motion or by_clip or "unknown"


def signature(r):
    return tuple(r[key] for key in ("set", "weapon", "motion", "clip"))


def write(path, items):
    fields = list(dict.fromkeys(key for item in items for key in item))
    with path.open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.DictWriter(f, fieldnames=fields)
        writer.writeheader()
        writer.writerows(items)


def summarize(records):
    out = dict(frames=len(records), seconds=sum(r["dt"] for r in records),
               paused=sum(r["paused"] for r in records),
               zeroDt=sum(r["dt"] == 0 for r in records),
               zeroScale=sum(r["timeScale"] == 0 for r in records),
               kccUnavailable=sum(r["noKcc"] for r in records),
               ungrounded=sum(not r["stable"] and not r["noKcc"] for r in records),
               missingSet=sum(r["set"].lower() in EMPTY for r in records),
               graphStopped=sum(r["graphRate"] == 0 for r in records),
               missingClip=sum(r["clip"].lower() in EMPTY for r in records),
               directTransitions=sum(r["change"] for r in records))
    for field in ("speed", "kcc", "accel", "yawRate", "facingError", "slope", "strideRate", "stateRate",
                  "graphRate", "timeScale", "leftSlip", "rightSlip", "leftSteadyOnlySlip", "rightSteadyOnlySlip"):
        values = [(r[field], r["frame"]) for r in records if r.get(field) is not None]
        out[field + "N"] = len(values)
        if not values:
            continue
        info = m.statistics(values)
        out[field + "Median"] = median(v for v, _ in values)
        for key in ("min", "max", "p95", "maxFrame", "minFrame"):
            out[field + key[0].upper() + key[1:]] = info[key]
    for side in ("left", "right"):
        for key in ("Samples", "Support", "Anchors", "Comparisons"):
            out[side + key] = sum(r[side + key] for r in records)
    return out


def analyze(folder, args, tables):
    name = folder.name
    rows = list(m.read_capture(folder / "frames.csv"))
    if not rows:
        raise ValueError("빈 기록")
    actor_path = folder / "actor.txt"
    actor = actor_path.read_text(encoding="utf-8-sig").strip() if actor_path.is_file() else ""
    # 스킬의 프레임·본 일치 검사와 전체 구간 지표를 그대로 보존한다.
    gait_names = defaultdict(set)
    for r in rows:
        gait_names[r["motion"]].add(classify(r))
    names = lambda kind: [key for key, kinds in gait_names.items() if kinds == {kind}]
    m.frames(SimpleNamespace(path=folder, start=0, end=None, short=args.short, still=args.still,
                             walk=names("walk"), run=names("run"), bones=None,
                             json=args.out / (name + ".json")))
    bones = {(int(b["frame"]), int(b["foot"])): b for b in m.read_capture(folder / "bones.csv")}
    records, anchors, groups = [], {}, defaultdict(list)
    elapsed = real = 0.
    prev = None
    switches, set_changes = [], []
    for row in rows:
        f = int(row["frame"])
        dt, unscaled = float(row["dt"]), float(row["unscaledDt"])
        kind = classify(row)
        stale = dt <= 0 or float(row["timeScale"]) == 0
        valid = row["clip"].lower() not in EMPTY
        sig = signature(row)
        kx, kz = m.optional(row, "kccX"), m.optional(row, "kccZ")
        kcc = None if None in (kx, kz) or stale else hypot(kx, kz)
        if prev:
            for key, changes in (("weapon", switches), ("set", set_changes)):
                if (row[key] != prev[key] and row[key].lower() not in EMPTY
                        and prev[key].lower() not in EMPTY):
                    changes.append(f)
        contiguous = prev and not stale and not prev["paused"]
        change = bool(contiguous and kind in GAITS and prev["kind"] in GAITS
                      and kind != prev["kind"] and valid and prev["clip"].lower() not in EMPTY
                      and sig[:2] == signature(prev)[:2])
        speed = accel = yaw_rate = facing = None
        yaw = m.number(row["yaw"])
        if contiguous:
            speed = hypot(m.number(row["dx"]), m.number(row["dz"])) / dt
            if speed > args.still:
                facing = abs(m.angle_delta(degrees(atan2(float(row["dx"]), float(row["dz"]))), yaw))
            yaw_rate = abs(m.angle_delta(yaw, prev["yaw"])) / dt
            if prev["speed"] is not None:
                accel = (speed - prev["speed"]) * 2 / (dt + prev["dt"])
        if not prev or sig != signature(prev) or prev["paused"] != stale:
            segment_start = f
            segment_time = elapsed
        if stale:
            phase = "paused"
        elif not valid:
            phase = "noClip"
        elif kind not in GAITS:
            phase = "other"
        elif speed is None:
            phase = "boundary"
        elif elapsed - segment_time < args.short:
            phase = "transition"
        elif yaw_rate >= args.turn:
            phase = "turn"
        elif accel is not None and abs(accel) >= args.accel:
            phase = "accel" if accel > 0 else "brake"
        elif speed <= args.still:
            phase = "still"
        elif facing >= args.angle:
            phase = "offAxis"
        elif not int(row["stable"]) and kcc is not None:
            phase = "ungrounded"
        else:
            phase = "steady"
        rec = dict(capture=name, frame=f, start=segment_start, kind=kind, phase=phase,
                   motion=row["motion"], clip=row["clip"], set=row["set"], weapon=row["weapon"],
                   yaw=yaw, dt=dt, unscaledDt=unscaled, timeScale=float(row["timeScale"]),
                   speed=speed, kcc=kcc, noKcc=int(None in (kx, kz)), yawRate=yaw_rate,
                   facingError=facing, accel=accel, slope=m.optional(row, "slope"),
                   stable=int(row["stable"]), paused=int(stale), change=int(change))
        for field in ("strideRate", "graphRate", "stateRate"):
            rec[field] = m.optional(row, field) if valid and not stale else None
        for i, side in enumerate(("left", "right")):
            b = bones.get((f, i))
            rec[side + "Samples"] = int(b is not None)
            rec[side + "Support"] = rec[side + "Anchors"] = rec[side + "Comparisons"] = 0
            key = slip = None
            steady = phase == "steady"
            if b and kind in GAITS and not stale and valid:
                n = m.optional(b, "normalized")
                contact, duration = float(b["contact"]), float(b["duration"])
                if n is not None and (n - contact) % 1 < duration:
                    key = sig, contact, duration, floor(n - contact)
                    rec[side + "Support"] = 1
                    x, z = float(b["x"]), float(b["z"])
                    if i not in anchors or anchors[i][0] != key or n < anchors[i][1]:
                        rec[side + "Anchors"] = 1
                        anchor = x, z
                    else:
                        anchor = anchors[i][2]
                        steady = steady and anchors[i][3]
                        slip = hypot(x - anchor[0], z - anchor[1]) * 1000
                        rec[side + "Comparisons"] = 1
                    anchors[i] = key, n, anchor, steady
            if key is None:
                anchors.pop(i, None)
            rec[side + "Slip"] = slip
            rec[side + "SteadyOnlySlip"] = slip if steady else None
        elapsed += dt
        real += unscaled
        records.append(rec)
        prev = rec
        groups["category", kind, row["set"], row["weapon"]].append(rec)
        groups["condition", kind, row["set"], row["weapon"], phase].append(rec)
        groups["segment", segment_start].append(rec)

    summary = summarize(records)
    notes = [NOTES[name]] if name in NOTES else []
    if summary["paused"]:
        notes.append("게임 정지 구간 제외")
    if not elapsed:
        notes.append("이동 판정 불가")
    if summary["kccUnavailable"]:
        notes.append("KCC 비활성 또는 미제공")
    if not all(summary[s + "Comparisons"] for s in ("left", "right")):
        notes.append("양발 지지 비교 불충분")
    tables["capture"].append(dict(capture=name, actor=actor, notes=" / ".join(notes),
                                  observedFps=len(rows) / real if real else None,
                                  gameFps=(len(rows) - summary["zeroDt"]) / elapsed if elapsed else None,
                                  weaponChangeFrames=" ".join(map(str, switches)),
                                  setChangeFrames=" ".join(map(str, set_changes)), **summary))
    tables["samples"].extend(records)
    for (table, *_), items in groups.items():
        first, last = items[0], items[-1]
        record = {k: first[k] for k in ("capture", "kind", "weapon", "set")}
        if table == "segment":
            record.update(start=first["frame"], endExclusive=last["frame"] + 1,
                          motion=first["motion"], clip=first["clip"],
                          shortGait=int(first["kind"] in GAITS and first["frame"] != 0
                                        and last["frame"] != len(rows)-1 and not first["paused"]
                                        and sum(r["dt"] for r in items) < args.short))
        if table == "condition":
            record["phase"] = first["phase"]
        stats = summarize(items)
        count = min(stats[s + "Comparisons"] for s in ("left", "right"))
        if first["kind"] == "unknown":
            record["confidence"] = "동작 판정 불가"
        elif first["kind"] not in GAITS:
            record["confidence"] = "보행 제외"
        elif not count:
            record["confidence"] = "양발 비교 불가"
        elif count < 10 or stats["missingClip"] or stats["paused"] or stats["missingSet"]:
            record["confidence"] = "저신뢰"
        else:
            record["confidence"] = "관측 표본"
        tables[table].append({**record, **stats})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("folders", type=Path, nargs="+")
    parser.add_argument("--turn", type=m.number, default=120, help="급선회 기준(도/초)")
    parser.add_argument("--angle", type=m.number, default=45, help="정면과 실제 변위의 각도 차이(도)")
    parser.add_argument("--accel", type=m.number, default=8, help="급가감속 기준(m/s²)")
    parser.add_argument("--still", type=m.number, default=.03, help="정지 기준(m/s)")
    parser.add_argument("--short", type=m.number, default=.15, help="초기 전환 구간(초)")
    args = parser.parse_args()
    if len({p.name.casefold() for p in args.folders}) != len(args.folders):
        parser.error("중복 폴더 이름")
    if min(args.turn, args.accel, args.short, args.angle) <= 0 or args.still < 0:
        parser.error("임계값을 확인하세요")
    if any(p.resolve() == args.out.resolve() or p.resolve() in args.out.resolve().parents for p in args.folders):
        parser.error("입력 폴더 밖에 출력하세요")
    args.out.mkdir(parents=True, exist_ok=True)
    tables = defaultdict(list)
    for folder in args.folders:
        try:
            analyze(folder, args, tables)
        except (OSError, ValueError, KeyError, csv.Error) as error:
            parser.error(f"{folder} {error}")
    for table, items in tables.items():
        write(args.out / (table + ".csv"), items)
    print(f"기록 {len(tables['capture'])}개, 표본 {len(tables['samples'])}개")


if __name__ == "__main__":
    main()
