"""환경과 후퇴 조건을 고정해 촬영한 Unity Play의 회피 구간을 대조한다.

Unity 프레임 번호로 상태·KCC·Animator의 원본 경로를 결합한다. 상태 전환 이전의
샘플을 원점으로 두고, 이동 방향 오차와 각 경로가 진행된 비율의 차이를 분리한다.
"""
import argparse
import csv
import math
from pathlib import Path
from statistics import mean


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def timeline(folder):
    frames, states, pose = [rows(folder / name) for name in ("frames.csv", "control.csv", "pose.csv")]
    if not frames or len(frames) != len(states) or len(frames) != len(pose):
        raise ValueError(f"{folder} 프레임 개수 불일치")
    result = []
    for i, (frame, control, body) in enumerate(zip(frames, states, pose)):
        if (frame["unity"] != body["unity"] or frame["unity"] != control["unity"] or
                int(frame["frame"]) != i or int(control["frame"]) != i or
                int(frame["unity"]) != int(frames[0]["unity"]) + i):
            raise ValueError(f"{folder} 상태·몸·물리 기록이 어긋난 {i}번 프레임")
        result.append({**frame, **control, **body})
    return result


def path_progress(segment, prefix):
    def point(row):
        return complex(float(row[prefix + "X"]), float(row[prefix + "Z"]))

    start = point(segment[0])
    span = point(segment[-1]) - start
    if any(not math.isfinite(abs(point(row))) for row in segment) or abs(span) < .01:
        raise ValueError(f"{prefix} 순이동이 너무 짧아 구르기 방향을 판정할 수 없음")
    return span, [((point(row) - start) / span).real for row in segment]


def torso_rotation(segment, travel):
    """골반에서 가슴 쪽으로 향한 축을 이동 방향과 수직축이 만드는 평면에 투영한다.

    손이나 무기 궤적은 쓰지 않는다. 몸이 진행하는 쪽으로 넘어가면 양수다.
    투영된 길이가 너무 작아 각도를 믿기 어려울 때는 회전량을 보고하지 않는다.
    """
    if not abs(travel):
        return None
    direction = travel / abs(travel)
    turns = 0.0
    previous = None
    for row in segment:
        if not all(k + axis in row for k in ("Chest", "Hips") for axis in "XYZ"):
            return None
        x, y, z = (float(row["Chest" + a]) - float(row["Hips" + a]) for a in "XYZ")
        projected = complex(y, x * direction.real + z * direction.imag)
        if not math.isfinite(abs(projected)) or abs(projected) < max(.001, .1 * math.hypot(x, y, z)):
            return None
        if previous is not None:
            change = projected / previous
            angle = math.atan2(change.imag, change.real)
            if abs(angle) >= math.pi * .75:
                return None
            turns += angle
        previous = projected
    return round(math.degrees(turns), 2)


def measure(data):
    indices = [i for i, r in enumerate(data) if r["state"] in {"JumpBack", "Dodge", "Dash"}]
    if not indices or indices[0] < 1 or indices[-1] == len(data) - 1:
        raise ValueError("회피 전후 프레임 누락")
    first, last = indices[0], indices[-1]
    segment = data[first-1:last+1]
    if any(r["state"] != data[first]["state"] for r in segment[1:]):
        raise ValueError("측정 구간에 둘 이상의 상태 존재")
    body, body_time = path_progress(segment, "odometer")
    kcc, kcc_time = path_progress(segment, "root")
    ratio = body / kcc
    degrees = abs(math.degrees(math.atan2(ratio.imag, ratio.real)))
    delta = [abs(a - b) * 100 for a, b in zip(body_time[1:], kcc_time[1:])]
    airborne = sum(1 for r in segment[1:] if float(r["stable"]) == 0)
    # 프레임마다 클립이 1% 이상 진행됐는데 모터 속도가 0인 구간을 따로 센다.
    # 보간된 화면 위치만 보면 물리 스텝을 건너뛴 순간을 구분할 수 없다.
    moving = [r for i, r in enumerate(segment[1:], 1) if body_time[i] - body_time[i-1] >= .01]
    stalls = sum(math.hypot(float(r["kccX"]), float(r["kccZ"])) < .001 for r in moving)
    return dict(state=data[first]["state"], slot=data[first]["slot"], first=first, last=last,
                kcc_m=round(abs(kcc), 3), clip_m=round(abs(body), 3),
                angle_deg=round(degrees, 2), phase_mae_pp=round(mean(delta), 2),
                phase_max_pp=round(max(delta), 2), airborne=airborne,
                moving_frames=len(moving), stalled_frames=stalls,
                protected_frames=sum(int(r["invincible"]) for r in segment[1:]) if "invincible" in segment[0] else None,
                torso_turn_deg=torso_rotation(segment, kcc),
                hip_min_m=round(min(float(r["HipsY"]) - float(r["rootY"]) for r in segment[1:]), 3))


def write(path, records):
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(records[0]))
        writer.writeheader()
        writer.writerows(records)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("captures", nargs="+", type=int)
    parser.add_argument("--out", type=Path)
    args = parser.parse_args()
    samples = []
    for capture in args.captures:
        data = timeline(Path(f"output/loc-play{capture}"))
        measurement = dict(capture=capture, set=data[0]["set"], **measure(data))
        print(*measurement.values())
        samples.append(measurement)
        if args.out:
            write(args.out / f"play-{capture}.csv", data)
    if args.out:
        write(args.out / "metrics.csv", samples)


if __name__ == "__main__":
    main()
