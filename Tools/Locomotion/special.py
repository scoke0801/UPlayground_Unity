"""비휴머노이드 발 후보를 검토한다. 저장소 루트에서 python -B Tools/Locomotion/special.py.

--survey 경로에 같은 시점의 Unity 원시 TSV와 curves.py 결과를 둔다.
비율과 거리 기준은 보수적인 검토 필터다. 추천은 원본 재생 속도에서의 이동 속도이며
목표 속도나 상한이 아니다. 저점에서 뒤로 움직이는 관절은 실제 접점과 다를 수 있다.
"""
import argparse
import csv
import io
import math
import statistics
from collections import defaultdict, Counter
from pathlib import Path


def read(folder, name):
    with (folder / (name + ".tsv")).open(encoding="utf-8-sig", newline="") as f:
        yield from csv.DictReader(f, delimiter="\t")


def join(xs):
    return "|".join(sorted(set(filter(None, xs))))


def direction(slot):
    side = 1 if ".R" in slot.replace(".Run", "") else -1
    forward = -1 if ".B" in slot else 1
    if slot.endswith("90"):
        return side, 0
    if slot.endswith("45"):
        return side / math.sqrt(2), forward / math.sqrt(2)
    return 0, forward


def selection(paths):
    """자손 마커를 우선하고 동일 사슬의 제어용 복제본을 제거한다."""
    names = {p.rsplit("/", 1)[-1] for p in paths.values()}
    omitted = {}
    for i, path in paths.items():
        name = path.rsplit("/", 1)[-1]
        if not path:
            omitted[i] = "미검출"
        elif any(p.startswith(path+"/") for p in paths.values()):
            omitted[i] = "말단의 조상"
        elif "DEF-"+name in names:
            omitted[i] = "변형 본과 중복"
        elif name.startswith("hand_dupli_") or name.startswith("hand.") and "toes_01.l" in names:
            omitted[i] = "추가 팔·손"
        elif name == "Finger1_L" and "Toe2_L 1" in names and "Finger1_L 1" not in names:
            omitted[i] = "반대쪽 앞발 미검출"
    return omitted


def replay(points, contact, pace, axis, duration):
    """접힌 평균 궤적 대신 두 바퀴의 각 지지 구간을 동일 속도로 전진시킨다."""
    count = int(contact["count"])
    cycles = int(contact["cycles"])
    if len(points) != count*cycles*2:
        raise ValueError("주기와 프레임 수 불일치")
    dt = duration / (count*cycles)
    start = round(float(contact["start"])*count)
    steps = round(float(contact["length"])*count)
    worst = 0.
    for k in range(2*cycles):
        base = k*count+start
        x, _, z = points[base]
        for i in range(1, steps+1):
            px, _, pz = points[(base+i) % len(points)]
            worst = max(worst, math.hypot(px-x+axis[0]*pace*i*dt, pz-z+axis[1]*pace*i*dt))
    return worst


def analyse(bindings, markers, raw, contacts, fits):
    b = bindings[0]
    sample, shape = b["sample"], b["shape"]
    period = (float(b["end"])-float(b["start"]))/float(b["rate"]) if sample else 0
    axis = direction(b["slot"])
    paths = {i: marker["path"] for i, marker in markers.items()}
    excluded = selection(paths)
    selected = sorted(set(paths)-set(excluded), key=int)
    names = {i: p.rsplit("/", 1)[-1] for i, p in paths.items()}
    markerset = set(names.values())
    note = []
    hard = []
    verify = []
    avatar = markers["0"]["avatar"]
    # 기존 표본의 계층에서 찾은 후보만 기록한다. 다른 리그의 측정값을 대입하지 않는다.
    if avatar == "d19f0e375a0203a4ca72964404dbd39e" and not selected:
        verify.extend(["Bn_Root/Bone007/Bone008/Be_0",
                       "Bn_Root/Bone007(mirrored)/Bone008(mirrored)/Be_1"])
    if "FrontLeg31_L" in markerset or "BackLeg7_L" in markerset:
        hard.append("다리 말단 관절이 높음·스킨 끝 접점 추가 측정")
        verify.append("8개 말단별로 가중치가 큰 최하단 정점의 본 로컬 위치")
    if "반대쪽 앞발 미검출" in excluded.values():
        hard.append("Finger1_L 1 추가 후 앞뒤 지지 분리")
        verify.append("Hand_L 1/Finger1_L 1 및 양쪽 Finger2 계열의 최하점")
    if {"ForeFoot", "HindFoot"} <= markerset:
        hard.append("앞뒤 연동 이동·발바닥 변형 관찰")
    if any("추가 팔" in v for v in excluded.values()):
        hard.append("손 제외·부유와 지상 구분")
        verify.append("발끝과 몸통 상승·하강 위상 비교")
    if len(selected) == 4 and any("finger" in names[i].lower() for i in selected):
        verify.append("전지 손가락과 후지 발끝의 지면 높이 차이 확인")
    if b["complex"] == "True":
        hard.append("복합 모션")
    if b["loop"] == "False":
        hard.append("비순환")
    if not sample:
        hard.append("이동 바인딩 없음")
    elif sample == "0":
        hard.append("마커 미검출·모델 원점과 지면 기준 확인")
        if "hop" in b["name"].lower():
            note.append("도약 착지 시점 별도")
        if "burrow" in b["name"].lower():
            note.append("잠행 이동")
    if len(selected) < 2:
        hard.append("독립 말단 부족")
    candidates = {}
    for i in selected:
        if sample in ("", "0"):
            continue
        key = sample, i, round(axis[0], 5), round(axis[1], 5), round(period, 5)
        c = contacts[key]
        if c["name"] != names[i]:
            raise ValueError((key, c["name"], names[i]))
        if float(c["speed"]) <= 0 or float(c["length"]) <= 0:
            hard.append(names[i]+" 지지 없음")
            continue
        candidates[i] = c
        if c["issue"]:
            note.append(names[i]+" "+c["issue"])
        if float(c["repeat"]) > .002 or float(c["speed"]) > 14 or float(c["speed"]) < .08:
            hard.append("반복·속도 이상")
        if abs(float(c["lateral"])) > .42*float(c["speed"]):
            hard.append("이동 방향과 불일치")
    speeds = [float(c["speed"]) for c in candidates.values()]
    pace = statistics.median(speeds) if speeds else 0
    spread = (max(speeds)-min(speeds))/pace if pace else 0
    drift = {}
    order = []
    details = []
    for i, c in candidates.items():
        drift[i] = replay(raw[sample, i], c, pace, axis, period)
        n = int(c["cycles"])
        for k in range(n):
            order.append(((float(c["start"])+k)/n, names[i]))
        details.append(f"{names[i]}={c['speed']}/{c['low']}/{c['length']}/{n}/{drift[i]*1000:.1f}")
    peak = max(drift.values(), default=0)
    if spread > .22:
        hard.append("다리별 속도 불일치")
    if peak > .18:
        hard.append("동속 재현 변위 과다")
    if len({c["cycles"] for c in candidates.values()}) > 1:
        hard.append("발별 주기 다름")
    if not candidates:
        hard.append("지지 속도 산출 불가")
    if not hard and (spread > .1 or peak > .055):
        note.append("가상 접점과 지지 경계 재확인")
    confidence = "보류" if hard else "중간" if note else "높음"
    originals = [fits[b["set"], shape, r["slot"].split("Locomotion.")[-1], r["asset"]]
                 for r in bindings if sample not in ("", "0")]
    if any(f["sample"] != sample for f in originals):
        raise ValueError("측정 파일 버전 불일치")
    return dict(체형=shape, 아바타=avatar, 프리팹=join(r["prefab"] for r in bindings), 셋=b["set"],
                슬롯=join(r["slot"].split("Locomotion.")[-1] for r in bindings),
                클립=b["name"], GUID=b["clip"], fileID=b["fileId"], 표본=sample, 주기초=round(period, 6),
                마커경로=join(f"{i}={paths[i]}" for i in selected),
                추가측정후보=join(verify),
                제외=join(f"{paths[i]}({reason})" for i, reason in excluded.items()),
                지지후보시작순서="|".join(f"{phase:.3f} {name}" for phase, name in sorted(order)),
                발별속도_저점_지지비율_주기수_변위mm="|".join(details),
                전체마커원추정=originals[0]["speed"] if originals else "",
                선택마커중앙값=round(pace, 5) if pace else "",
                다리속도범위비=round(spread, 4) if pace else "",
                동일속도최대변위mm=round(peak*1000, 1) if pace else "",
                속도신뢰도=confidence, 속도시험추천=round(pace, 5) if not hard else "",
                사유=join(hard+note) or "독립 말단 속도 일치·실제 지면 확인 필요")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--survey", type=Path, default=Path("output/stride"))
    parser.add_argument("--out", type=Path, default=Path("output/stride/special.csv"))
    args = parser.parse_args()
    folder = args.survey
    bones = defaultdict(dict)
    prefabs = defaultdict(set)
    for b in read(folder, "bones"):
        if b["human"] == "True":
            continue
        shape = b["shape"]
        previous = bones[shape].setdefault(b["index"], b)
        if previous["path"] != b["path"]:
            raise ValueError("동일 체형의 본 불일치")
        prefabs[shape].add(b["prefab"])
    groups = defaultdict(list)
    ids, bound = set(), set()
    for b in read(folder, "bindings"):
        if b["shape"] not in bones:
            continue
        ids.add(b["sample"])
        bound.add(b["shape"])
        key = tuple(b[k] for k in ("shape", "set", "clip", "fileId", "sample", "start", "end", "rate", "complex"))
        groups[key, direction(b["slot"])].append(b)
    for shape in sorted(bones.keys()-bound):
        for p in sorted(prefabs[shape]):
            groups[shape].append(defaultdict(str, shape=shape, prefab=p))
    contacts = {(c["sample"], c["index"], *(round(float(c[k]), 5) for k in ("x", "z", "period"))): c
                for c in read(folder, "contacts") if c["sample"] in ids}
    fits = {(f["guid"], f["shape"], f["slot"], f["asset"]): f for f in read(folder, "fits")}
    raw = defaultdict(list)
    for p in read(folder, "samples"):
        if p["sample"] not in ids:
            continue
        target = raw[p["sample"], p["index"]]
        if len(target) != int(p["frame"]):
            raise ValueError("프레임 누락")
        target.append(tuple(float(p[k]) for k in ("x", "y", "z")))
    records = [analyse(group, bones[group[0]["shape"]], raw, contacts, fits) for group in groups.values()]
    data = io.StringIO()
    writer = csv.DictWriter(data, fieldnames=records[0].keys(), lineterminator="\n")
    writer.writeheader()
    writer.writerows(sorted(records, key=lambda r: (r["프리팹"], r["슬롯"])))
    path = args.out
    path.parent.mkdir(parents=True, exist_ok=True)
    payload = data.getvalue().encode("utf-8-sig")
    if not path.exists() or path.read_bytes() != payload:
        path.write_bytes(payload)
    print("체형", len(bones), "연결 체형", len(bound), "분석 행", len(records),
          Counter(r["속도신뢰도"] for r in records))


if __name__ == "__main__":
    main()
