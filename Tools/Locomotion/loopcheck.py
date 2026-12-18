"""Unity의 리그별 두 바퀴 표본에서 반복 경계와 주기 내부의 이동량을 대조한다.

끝 프레임과 시작 프레임 사이의 시간 간격을 포함한다. 경계 이동량 자체는
불연속도나 접지 미끄러짐이 아니다. 동일 주기 내부의 최대치와도 대조한다.
"""
import argparse
import csv
import io
import math
from collections import defaultdict
from pathlib import Path


def measure(track):
    if len(track) < 8 or len(track) % 2 or not all(math.isfinite(x) for p in track for x in p):
        raise ValueError("동일 간격 두 바퀴의 유한한 좌표 필요")
    n = len(track) // 2
    before = track[:n]
    steps = [math.dist(a, b) for a, b in zip(before, before[1:])]
    maximum = max(steps)
    change = math.dist(before[-1], track[n])
    drift = max(math.dist(a, b) for a, b in zip(before, track[n:]))
    # 한 프레임에 실제로 이동할 수 있는 거리로 가늠한다. 판정은 수동 검토용으로만 쓴다.
    excess = max(0., change - maximum)
    alert = []
    if drift > .001:
        alert.append("두 바퀴 불일치")
    if excess > .005 and change > maximum * 1.5:
        alert.append("경계 급변")
    return {"등분수": n, "경계한간격mm": round(change * 1000, 4),
            "내부최대mm": round(maximum * 1000, 4), "내부최대초과mm": round(excess * 1000, 4),
            "주기간최대차mm": round(drift * 1000, 4), "확인": "|".join(alert)}


def read(folder, name):
    with (folder / (name + ".tsv")).open(encoding="utf-8-sig", newline="") as f:
        yield from csv.DictReader(f, delimiter="\t")


def rows(folder, only=None):
    paths = {(b["shape"], b["index"]): b["path"] for b in read(folder, "bones") if b["path"]}
    refs = defaultdict(list)
    for row in read(folder, "bindings"):
        if int(row["sample"]) > 0 and (not only or row["set"] in only):
            refs[row["sample"]].append(row)
    tracks = defaultdict(list)
    for p in read(folder, "samples"):
        if p["sample"] not in refs:
            continue
        track = tracks[p["sample"], p["index"]]
        if len(track) != int(p["frame"]):
            raise ValueError(f"표본 순서, 중복 또는 누락 {p}")
        track.append(tuple(float(p[k]) for k in "xyz"))
    for sample, group in refs.items():
        b = group[0]
        indices = sorted((i for shape, i in paths if shape == b["shape"]), key=int)
        if not indices:
            raise ValueError(f"표본 본 누락 {sample}")
        for i in indices:
            yield {"표본": sample, "체형": b["shape"], "셋": "|".join(sorted({v["set"] for v in group})),
                   "슬롯": "|".join(sorted({v["slot"] for v in group})), "클립": b["name"],
                   "클립GUID": b["clip"], "파일ID": b["fileId"], "시작": b["start"], "끝": b["end"],
                   "재생반복": b["loop"], "인덱스": i, "경로": paths[b["shape"], i],
                   **measure(tracks[sample, i])}


def export(folder, out, only=None):
    data = list(rows(folder, only))
    if not data:
        raise ValueError("분석 가능한 표본 없음")
    stream = io.StringIO()
    writer = csv.DictWriter(stream, fieldnames=list(data[0]), lineterminator="\n")
    writer.writeheader()
    writer.writerows(data)
    payload = stream.getvalue().encode("utf-8-sig")
    out.parent.mkdir(parents=True, exist_ok=True)
    if not out.exists() or out.read_bytes() != payload:
        out.write_bytes(payload)
    print(f"반복 경계 {len(data)}행 · 검토 {sum(bool(v['확인']) for v in data)}행")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--survey", type=Path, default=Path("output/stride"))
    parser.add_argument("--out", type=Path)
    parser.add_argument("--set", action="append", help="필요한 셋의 전체 GUID")
    args = parser.parse_args()
    export(args.survey, args.out or args.survey / "loops.csv", args.set)
