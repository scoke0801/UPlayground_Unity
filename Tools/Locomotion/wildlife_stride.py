"""야생동물의 한 바퀴 본 기록에서 지지 후보를 찾는다. Unity 에셋은 수정하지 않는다.

먼저 wildlife.py의 조사표를 만든다. --prepare는 원본 .anim과 프리팹별 후보만 대조한다.
측정 시 --tracks는 끝점 미포함의 한 바퀴다. i번 시각은 duration * i / frames이다.
후보 본의 변위는 실제 발바닥 접촉·플레이 검증과 구분한다.
"""
import argparse
import csv
import hashlib
import json
import math
import re
from collections import Counter, defaultdict
from dataclasses import dataclass
from pathlib import Path
from statistics import median

if __package__:
    from .wildlife import TASKS, guid, read_clip, selected_slots
else:
    from wildlife import TASKS, guid, read_clip, selected_slots


BASE = Path("output/stride")
HEADER = "prefab species slot clip duration frames index path frame x y z".split()
FEET = ("앞왼발", "앞오른발", "뒤왼발", "뒤오른발")
BIPED = ("왼발", "오른발")
NAMED = re.compile(r"_([lr])_(FrontLeg|HindLeg|Leg)_(Toe|Ball)SHJnt$")


def markers(paths):
    """같은 발의 Ball과 Toe 및 여러 발가락을 서로 다른 다리로 세지 않는다."""
    bones = {p.rsplit("/", 1)[-1]: p for p in sorted(paths)}
    feet = defaultdict(list)
    for name, path in bones.items():
        match = NAMED.search(name)
        if match:
            side, leg, tip = match.groups()
            label = {"FrontLeg": "앞", "HindLeg": "뒤", "Leg": ""}[leg] + BIPED[side == "r"]
            feet[label].append((tip != "Toe", path))
    if feet:
        labels = BIPED if any(label in feet for label in BIPED) else FEET
        return "다리", {key: [p for _, p in sorted(feet[key])] for key in labels}

    # 숫자 본 리그는 프리팹의 좌우 X·전후 Z와 사슬을 대조했다. 동일 번호의 귀·꼬리·IK를 제외한다.
    mirror = "(mirrored)"
    for starts, ends, suffixes in (
        ((14, 9), (17, 13), ("", mirror * 2)),
        ((16,), (19,), ("",)),
        ((22, 28), (27, 33), ("", "")),
        ((25, 30), (29, 34), ("", "")),
    ):
        candidates = []
        for start, end, right in zip(starts, ends, suffixes):
            for suffix in (mirror, right):
                chain = "/".join(f"Bone{i:03}{suffix}" for i in range(start, end + 1))
                path = bones.get(chain.rsplit("/", 1)[-1], "")
                candidates.append([path] if path.endswith(chain) else [])
        if all(candidates):
            return "다리", dict(zip(BIPED if len(ends) == 1 else FEET, candidates))
    body = sorted(p for p in paths if re.search(r"_(Front|Back)_01_\d+SHJnt$", p))
    if not body and "Bone001/Bone002/Bone003/Bone004/Bone005/Bone006" in paths and len(bones) <= 13:
        body = [p for name, p in bones.items() if re.fullmatch("Bone00[2-9]", name)]
    return ("기어가기", {"몸통": body}) if body else ("미분류", {})


def table(folder, name):
    with (folder / name).open(encoding="utf-8-sig", newline="") as stream:
        yield from csv.DictReader(stream)


@dataclass
class Case:
    label: dict
    profile: dict
    duration: float
    mode: str
    paths: dict


def catalog(folder):
    profiles = {r["종GUID"]: r for r in table(folder, "profiles.csv")}
    clips = {(r["종GUID"], r["키"]): r for r in table(folder, "clips.csv")}
    cache, cases = {}, {}
    for item in table(folder, "wildlife.csv"):
        if item["이동"] != "지상":
            continue
        species, prefab = item["종GUID"], item["프리팹GUID"]
        if item["연결검토"] or guid(Path(item["프리팹경로"])) != prefab:
            raise ValueError(f"프리팹 연결 재검사 필요 {item['프리팹']}")
        slots = ["Move", "Flee"]
        if profiles[species].get("전용회피적용") == "1":
            slots.append("StrideAvoidClip")
        for slot in slots:
            clip = clips[species, slot]
            key = (prefab, species, slot, clip["클립GUID"])
            if key in cases or clip["확인사항"]:
                raise ValueError(f"중복·미해결 이동 연결 {key}")
            clip_key = (clip["클립GUID"], clip["클립fileID"])
            if clip_key not in cache:
                path = Path(clip["클립경로"])
                info, paths, issue = read_clip(path, clip["클립fileID"])
                if issue or guid(path) != key[-1] or info["이름제외SHA256"] != clip["이름제외SHA256"]:
                    raise ValueError(f"클립 변경·조사표 갱신 필요 {path}")
                cache[clip_key] = markers(paths)
            mode, selected = cache[clip_key]
            label = {"종": item["종"], "프리팹": item["프리팹"], "키": slot, "분류": mode,
                     "종GUID": species, "프리팹GUID": prefab, "클립GUID": key[-1], "클립fileID": clip_key[1]}
            duration = float(clip["종료초"]) - float(clip["시작초"])
            cases[key] = Case(label, profiles[species], duration, mode, selected)
    if not cases:
        raise ValueError("조사표에 지상 프리팹이 없습니다.")
    return cases


def load_tracks(stream, cases):
    """행 순서에 의존하지 않고 인덱스·본 이름·모든 프레임을 대조한다."""
    reader = csv.DictReader(stream, delimiter="\t")
    if reader.fieldnames != HEADER:
        raise ValueError(f"표본 헤더 불일치 {reader.fieldnames}")
    groups = {}
    for row in reader:
        key = tuple(row[k] for k in HEADER[:4])
        if key not in cases or None in row or None in row.values():
            raise ValueError(f"{reader.line_num}행 이동 연결·열 확인 {key}")
        duration, frames = float(row["duration"]), int(row["frames"])
        index, frame = int(row["index"]), int(row["frame"])
        point = tuple(float(row[k]) for k in ("x", "y", "z"))
        if not all(map(math.isfinite, point)) or not (index >= 0 and 0 <= frame < frames):
            raise ValueError(f"{reader.line_num}행 좌표·인덱스 오류")
        if not math.isclose(duration, cases[key].duration, abs_tol=.0001) or duration <= 0 or frames < 16:
            raise ValueError(f"{reader.line_num}행 클립 길이·표본 수 확인")
        period, n, bones = groups.setdefault(key, (duration, frames, {}))
        if period != duration or n != frames:
            raise ValueError(f"{reader.line_num}행 표본 수·길이 불일치")
        if index not in bones:
            bones[index] = row["path"], [None] * n
        path, points = bones[index]
        if path != row["path"] or points[frame] is not None:
            raise ValueError(f"{reader.line_num}행 경로 변경·프레임 중복")
        points[frame] = point
    if cases.keys() != groups.keys():
        raise ValueError(f"이동 조합 누락 {sorted(cases.keys() - groups.keys())}")
    for key, (duration, n, bones) in groups.items():
        if set(bones) != set(range(len(bones))) or any(None in points for _, points in bones.values()):
            raise ValueError(f"본 인덱스·프레임 누락 {key}")
        tracks = {path: points for path, points in bones.values()}
        missing = {p for choices in cases[key].paths.values() for p in choices} - tracks.keys()
        if missing or len(tracks) != len(bones):
            raise ValueError(f"동일 경로 중복·후보 본 누락 {key} {sorted(missing)}")
        yield cases[key], duration, n, tracks


def check_survey(folder, cases, flying=None):
    status = (folder / "survey.txt").read_text(encoding="utf-8-sig").strip()
    match = re.fullmatch(r"OK 지상 (\d+)개체 (\d+)슬롯, 비행 제외 (\d+)개체", status)
    if (not match or (int(match[1]), int(match[2])) != (len({key[0] for key in cases}), len(cases))
            or flying is not None and int(match[3]) != flying):
        raise ValueError(f"Unity 추출 미완료·목록 불일치 {status}")
    return status


def digest(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            result.update(chunk)
    return result.hexdigest()


def intervals(mask):
    """루프 경계를 가로지르는 지지 구간은 한 번만 센다. 길이는 프레임 간격 수다."""
    n = len(mask)
    for start, yes in enumerate(mask):
        if not yes or mask[start - 1]:
            continue
        steps = 1
        while steps < n and mask[(start + steps) % n]:
            steps += 1
        yield start, steps


@dataclass
class Contact:
    start: int
    steps: int
    speed: float
    residual: float
    lateral: float


def contacts(points, duration, band=.24):
    """발이 낮고 뒤로 움직이는 구간에서 전진 속도와 측면 변위를 따로 계산한다."""
    n, dt = len(points), duration / len(points)
    heights = sorted(p[1] for p in points)
    low = heights[int(.03 * n)]
    lift = heights[int(.95 * n)] - low
    travel = max(p[2] for p in points) - min(p[2] for p in points)
    if lift < .001 or travel < .002:
        return low, lift, []
    ceiling = low + max(.0008, band * lift)
    mask = []
    for i, (_, y, z) in enumerate(points):
        _, y1, z1 = points[(i + 1) % n]
        mask.append(max(y, y1) <= ceiling and z > z1)
    spans = []
    for start, steps in intervals(mask):
        group = [points[(start + i) % n] for i in range(steps + 1)]
        # 이동량 대비 수직 속도가 큰 입사·이탈 프레임은 발 구름으로 분리한다.
        def tilted(a, b):
            return abs(a[1] - b[1]) > .3 * abs(a[2] - b[2]) + .0003
        while len(group) > 4 and tilted(group[0], group[2]):
            group.pop(0)
            start += 1
        while len(group) > 4 and tilted(group[-1], group[-3]):
            group.pop()
        steps = len(group) - 1
        distance = group[0][2] - group[-1][2]
        if steps < 4 or steps * dt < .03 or distance < max(.002, .15 * travel):
            continue
        center = steps / 2
        slope = sum((j - center) * p[2] for j, p in enumerate(group)) / sum((j - center)**2 for j in range(steps + 1))
        residual = max(abs(p[2] - group[0][2] - j * slope) for j, p in enumerate(group))
        lateral = max(abs(p[0] - group[0][0]) for p in group)
        spans.append(Contact(start % n, steps, -slope / dt, residual / distance, lateral / distance))
    return low, lift, sorted(spans, key=lambda s: s.start)


def displacements(points, spans, duration):
    n = len(points)
    for span in spans:
        x, _, z = points[span.start]
        for j in range(1, span.steps + 1):
            u, _, v = points[(span.start + j) % n]
            yield u - x, v - z, duration * j / n


def drift(points, spans, duration, speed):
    """정속으로 전진시킬 때 지지 시작점 대비 최대 수평 거리(m)."""
    return max((math.hypot(x, z + speed * t) for x, z, t in displacements(points, spans, duration)), default=0.)


def speed_limits(points, spans, duration, peak):
    """모든 프레임에서 x² + (z + vt)² ≤ 기존 최대 거리²를 만족하는 공통 속도 구간."""
    low, high = 0., math.inf
    for x, z, t in displacements(points, spans, duration):
        slack = math.sqrt(max(0., peak**2 - x**2))
        low = max(low, (-z - slack) / t)
        high = min(high, (-z + slack) / t)
    return low, high


def discontinuous(points):
    return math.dist(points[0], points[-1]) > max(.005, 3 * max(map(math.dist, points, points[1:])))


def cycle_count(points, spans, low, lift):
    """걸음 중 저점에서 잠깐 되돌아간 구간을 새 착지로 세지 않는다."""
    n = len(points)
    count = 0
    for a, b in zip(spans, spans[1:] + spans[:1]):
        start = a.start + a.steps
        gap = (b.start - start) % n
        if max(points[(start + i) % n][1] for i in range(gap + 1)) >= low + .5 * lift:
            count += 1
    return count


def measure(points, duration):
    low, lift, spans = contacts(points, duration)
    n = len(points)
    row = {"저점m": low, "들림m": lift, "루프단차m": math.dist(points[0], points[-1]),
           "축대조": "", "지지구간수": 0, "주기수": "", "속도mps": "",
           "평균주기초": "", "추정보폭m": "", "지지비율": "", "발별검토": ""}
    # 클립 안에서 직접 전진한 본이 한 바퀴 뒤 원점으로 돌아오는 변위는 보폭에 넣지 않는다.
    if discontinuous(points):
        row["발별검토"] = "루프 경계 불연속"
        return row, []
    reverse = contacts([(x, y, -z) for x, y, z in points], duration)[2]
    forward_m = sum(s.speed * s.steps for s in spans) * duration / n
    reverse_m = sum(s.speed * s.steps for s in reverse) * duration / n
    row.update({"정방향지지m": forward_m, "반대축지지m": reverse_m})
    if reverse_m > forward_m:
        row["축대조"] = "반대축 우세"
        row["발별검토"] = "반대축 우세"
        return row, []
    if not spans:
        row["발별검토"] = "연속 지지 미검출"
        return row, spans
    row["축대조"] = "혼재" if reverse_m > .4 * forward_m else "전방"
    speed = median(s.speed for s in spans)
    cycles = cycle_count(points, spans, low, lift)
    period = duration / cycles if cycles else None
    narrow = contacts(points, duration, .16)[2]
    gaps = [(b.start - a.start) % n or n for a, b in zip(spans, spans[1:] + spans[:1])]
    issues = []
    if cycles != len(spans):
        issues.append("지지 분절")
    if row["축대조"] == "혼재":
        issues.append("전후 방향 혼재")
    if len(narrow) != len(spans) or abs(median(s.speed for s in narrow) / speed - 1) > .12:
        issues.append("높이 범위 민감")
    if any(not .115 <= s.steps / gap <= .8 for s, gap in zip(spans, gaps)):
        issues.append("지지 길이")
    if max(gaps) > 1.35 * min(gaps) or max(s.speed for s in spans) > 1.25 * min(s.speed for s in spans):
        issues.append("주기별 편차")
    if max(s.residual for s in spans) > .18:
        issues.append("전진 불균일")
    if max(s.lateral for s in spans) > .4:
        issues.append("측면 이동")
    if abs(low) > max(.02, .25 * lift):
        issues.append("원점 높이 차이")
    row.update({"속도mps": speed, "지지구간수": len(spans), "주기수": cycles,
                "평균주기초": period or "", "추정보폭m": speed * period if period else "",
                "지지비율": sum(s.steps for s in spans) / n, "발별검토": "|".join(issues)})
    return row, spans


def simultaneous(feet, frames):
    """지지 후보의 동시성만 기록한다. 발 후보가 없는 프레임을 체공으로 확정하지 않는다."""
    support = {leg: {(span.start + j) % frames for span in spans for j in range(span.steps)}
               for leg, spans in feet.items()}
    counts = Counter(sum(i in active for active in support.values()) for i in range(frames))
    result = {"지지수별프레임": "|".join(f"{k}={v}" for k, v in sorted(counts.items())),
              "무지지후보비": counts[0] / frames, "동시지지비": 1 - (counts[0] + counts[1]) / frames}
    pairs = [("앞", FEET[:2]), ("뒤", FEET[2:])] if len(feet) == 4 else [("양", BIPED)]
    overlaps = []
    for tag, (l, r) in pairs:
        lhs, rhs = support.get(l, set()), support.get(r, set())
        if lhs and rhs:
            overlap = len(lhs & rhs) / min(len(lhs), len(rhs))
            overlaps.append(overlap)
            result[tag + "발동시비"] = overlap
    if len(overlaps) != len(pairs):
        result["보행유형"] = "미판정"
        result["무지지후보비"] = result["동시지지비"] = ""
    elif min(overlaps) >= .55 and counts[0] > .05 * frames:
        result["보행유형"] = "도약 후보"
    elif max(overlaps) >= .55:
        result["보행유형"] = "좌우 동시 지지"
    else:
        result["보행유형"] = "교대 지지"
    return result


def speeds(case, measured):
    profile = case.profile
    walking = case.label["키"] == "Move"
    name = "회피" if case.label["키"] == "StrideAvoidClip" else "걷기" if walking else "달리기"
    source = profile[name + "기준mps"]
    row = {"기존기준mps": "", "기존동작비교": profile["동작비교"], "기준대비차이율": "",
           "수동기준mps": profile.get("수동" + name + "기준mps", source),
           "기준출처": profile.get(name + "기준출처", "WalkCycleSpeed" if walking else "RunCycleSpeed"),
           "보폭활성": profile.get("보폭활성", 0), "보폭판정": profile.get("보폭판정", "보폭 필드 없는 조사표"),
           "지상선택상태": "", "회피선택키": "", "도주선택키": ""}
    if name == "회피":
        source = profile["StrideAvoidSpeed"]
        row["수동기준mps"] = ""
        row["기준출처"] = "StrideAvoidSpeed"
    if str(profile.get("지상배율적용", 1)) != "1":
        row["보폭판정"] = "비단계 지상 배율 대상 외"
        return row
    source = row["기존기준mps"] = float(source)
    selected = selected_slots(profile, float(profile["걷기기준mps"]), float(profile["달리기기준mps"]))
    row["지상선택상태"] = "|".join(t for t in TASKS if selected.get(t) == case.label["키"])
    row["회피선택키"] = selected.get("회피", "")
    row["도주선택키"] = selected["도주"]
    if measured:
        row["기준대비차이율"] = measured / source - 1
    for task in TASKS:
        if selected.get(task) != case.label["키"]:
            continue
        target = profile[task + "목표mps"]
        if not target:
            continue
        row[task + "목표mps"] = target
        row[task + "기존필요배율"] = float(target) / source
        row[task + "상한mps"] = source * float(profile["배율상한"])
        row[task + "상한초과mps"] = max(0, float(target) - row[task + "상한mps"])
        if measured:
            required = float(target) / measured
            low, high = float(profile["배율하한"]), float(profile["배율상한"])
            row[task + "추정필요배율"] = required
            row[task + "추정상한초과mps"] = max(0, float(target) - high * measured)
            row[task + "추정하한미달mps"] = max(0, low * measured - float(target))
    return row


def loop_jump(chosen, tracks):
    """같은 상위 본의 전진을 여러 발의 독립적인 보폭으로 세지 않는다."""
    bad = [row["경로"] for row, _ in chosen.values() if "루프 경계 불연속" in row["발별검토"]]
    result = {"루프불연속발수": len(bad)}
    if not bad:
        return result
    for path in sorted(tracks, key=lambda p: (len(p), p)):
        if not path or not all(p.startswith(path + "/") for p in bad) or not discontinuous(tracks[path]):
            continue
        pts = tracks[path]
        heights = [p[1] for p in pts]
        jump = max(heights) - max(heights[0], heights[-1])
        result.update({"루프전진본": path, "루프첫끝차Zm": pts[-1][2] - pts[0][2],
                       "루프상하진폭m": max(heights) - min(heights),
                       "루프최고위상": heights.index(max(heights)) / len(heights),
                       "보행유형": "도약·루프 이동" if jump > .05 else "루프 이동"})
        break
    return result


def body_wave(points, duration):
    """가장 큰 축의 저점→고점→저점을 센다. 복부나 몸통의 반복을 발 접지로 해석하지 않는다."""
    axes = list(zip(*points))
    ranges = [max(a) - min(a) for a in axes]
    result = dict(zip(("좌우진폭m", "상하진폭m", "전후진폭m"), ranges))
    if max(ranges) < .001 or discontinuous(points):
        return result
    index = ranges.index(max(ranges))
    values = axes[index]
    origin = values.index(min(values))
    rising, count = True, 0
    for i in range(origin, origin + len(values) + 1):
        position = (values[i % len(values)] - values[origin]) / ranges[index]
        if rising and position >= .75:
            rising = False
        elif not rising and position <= .25:
            rising = True
            count += 1
    result.update({"몸통주축": "XYZ"[index], "몸통반복수": count, "몸통반복초": duration / count})
    return result


def avoid_speed(profile, basis):
    """회피 목표로 정속 전진할 때 재생 상·하한 적용 후의 클립 한 초당 전진 거리."""
    target = float(profile["회피목표mps"])
    rate = max(float(profile["배율하한"]), min(target / basis, float(profile["배율상한"])))
    return target / rate


def trial_speed(case, summary, legs):
    """속도 신뢰도와 실제 데이터 적용 가능성을 따로 판정한다."""
    if case.label["키"] == "StrideAvoidClip":
        return "", "독립 회피는 기존 걷기의 지지 변위와 발별 비교"
    pace = summary["추정속도mps"]
    if summary["루프불연속발수"]:
        return "", "루프 전진·되감기 수정 전 보류"
    if not summary["기존기준mps"]:
        return "", "비단계 지상 배율 대상 외"
    if str(case.profile.get("보행공유적용", 0)) == "1":
        return "", "공유 Move의 평상·회피·도주 확인" if case.label["키"] == "Move" else "공유 보행으로 원본 Flee 미사용"
    if summary["기존동작비교"]:
        return "", "동일 동작의 위상 유지·한 기준으로 재검토"
    if summary["반대축채택수"]:
        return "", "액터 전방과 본 방향 대조"
    if summary["보행유형"] == "도약 후보":
        return "", "도약·착지 시점과 이동 궤적 대조"
    if summary["신뢰도"] == "보류" or not pace:
        return "", "측정 보류 사유와 접지점 재검토"
    profile = case.profile
    low, high = float(profile["배율하한"]), float(profile["배율상한"])
    walking = case.label["키"] == "Move"
    target = float(profile["평상목표mps" if walking else "도주목표mps"])
    # 발 하나의 최대 변위라도 악화하면 허용 구간에 맞춰 한 번만 조정하고 원 측정과 구분한다.
    minimum = max(row["비악화최소mps"] for row in legs)
    maximum = min(row["비악화최대mps"] for row in legs)
    single = min(max(pace, minimum), maximum)
    if minimum > maximum or abs(single / pace - 1) > .10:
        return "", "모든 발의 변위를 유지하며 개선할 속도 재검토"
    if not low <= target / single <= high:
        return "", "목표 속도와 배율 범위 조율 전 보류"
    # 평상시에는 개선되어도, 기존 회피가 상한에 걸렸을 때보다 밀리면 양쪽 제약으로 다시 좁힌다.
    if case.label["키"] == summary["회피선택키"]:
        avoid = float(profile["회피목표mps"])
        summary["평상단독후보mps" if walking else "도주단독후보mps"] = single
        minimum = max(minimum, target / high, avoid / high, min(single, summary["기존기준mps"]),
                      max(row["회피비악화최소mps"] for row in legs))
        maximum = min(maximum, target / low, avoid / low, max(single, summary["기존기준mps"]),
                      min(row["회피비악화최대mps"] for row in legs))
    # CSV를 다시 입력해도 경계를 넘지 않게 소수점 여섯 자리 안쪽의 값만 사용한다.
    lower = math.ceil(minimum * 1e6) / 1e6
    upper = math.floor(maximum * 1e6) / 1e6
    value = min(max(round(pace, 6), lower), upper)
    if lower > upper or abs(value - summary["기존기준mps"]) < .0001:
        return "", "기존 회피와 평상의 발별 변위·배율 동시 충족 불가"
    if not low <= target / value <= high:
        return "", "목표 속도와 배율 범위 조율 전 보류"
    walk = value if walking else float(profile["걷기기준mps"])
    run = float(profile["달리기기준mps"]) if walking else value
    if selected_slots(profile, walk, run).get("회피", "") != summary["회피선택키"]:
        return "", "회피 전환 키가 바뀌므로 두 클립 재비교"
    if walk * high < run * low:
        return "", "걷기·달리기 배율 공백 조율 전 보류"
    summary["시험가능최소mps"], summary["시험가능최대mps"] = lower, upper
    summary["시험편차율"] = value / pace - 1
    if abs(single - value) > .000001:
        return value, "평상과 회피의 발별 변위 절충 후 프리뷰"
    return value, "발별 변위 한계 내 보정 후 프리뷰" if abs(value - pace) > .000001 else "실측 중앙값 프리뷰"


def analyze(case, duration, n, tracks):
    summary = {**case.label, "클립초": duration, "표본수": n, "표본Hz": n / duration,
               "보행유형": case.mode, "추정속도mps": "", "속도시험후보mps": "", "신뢰도": "", "사유": "",
               "적용권고": "", "지지시작순서": "", "발별주기수": ""}
    detail, events = [], []
    if case.mode != "다리":
        for path in case.paths.get("몸통", []):
            detail.append({**case.label, "다리": "몸통", "경로": path,
                           "저점m": min(p[1] for p in tracks[path]), "채택": 0,
                           **body_wave(tracks[path], duration)})
        counts = Counter(row["몸통반복수"] for row in detail if "몸통반복수" in row)
        summary["몸통반복별본수"] = "|".join(f"{k}={v}" for k, v in sorted(counts.items()))
        summary.update(speeds(case, None))
        summary.update({"신뢰도": "해당 없음" if case.mode == "기어가기" else "보류",
                        "사유": "발 지지 속도 산출 대상 외" if case.mode == "기어가기" else "리그 미분류",
                        "적용권고": "복부·지면 접촉과 이동 대조" if case.mode == "기어가기" else "리그 확인"})
        return summary, detail, events

    chosen = {}
    for leg, candidates in case.paths.items():
        options = []
        for path in candidates:
            row, spans = measure(tracks[path], duration)
            item = {**case.label, "다리": leg, "경로": path, "채택": 0, **row}
            detail.append(item)
            options.append((item, spans))
        if options:
            # 지지가 보이면 발끝 우선. 발 구름·저점 민감도가 큰 경우만 같은 발의 볼을 비교한다.
            item, spans = min(options, key=lambda pair: (not pair[1], bool(pair[0]["발별검토"]),
                                                        pair[0]["발별검토"].count("|")))
            item["채택"] = 1
            chosen[leg] = item, spans
    support = {leg: chosen[leg][1] if leg in chosen else [] for leg in case.paths}
    observed = [row["속도mps"] for row, spans in chosen.values() if spans]
    pace = median(observed) if len(observed) >= 2 else None
    summary.update(simultaneous(support, n))
    summary.update(loop_jump(chosen, tracks))
    summary.update(speeds(case, pace))
    summary["측정발수"] = len(observed)
    summary["기대발수"] = len(support)
    summary["반대축후보수"] = sum(row["축대조"] == "반대축 우세" for row in detail)
    summary["반대축채택수"] = sum(row["축대조"] == "반대축 우세" for row, _ in chosen.values())
    summary["발별주기수"] = "|".join(f"{leg}={row['주기수']}" for leg, (row, _) in chosen.items())
    hard, notes = [], []
    if len(observed) != len(support):
        hard.append("독립 지지 부족")
    if len({row["주기수"] for row, _ in chosen.values()}) > 1:
        hard.append("발별 주기 수 차이")
    if any(spans and len(spans) != row["주기수"] for row, spans in chosen.values()):
        hard.append("주기 내 지지 분절")
    if n + .001 < 96 * duration:
        hard.append("96Hz 미만")
    if summary["보행유형"] in ("도약 후보", "좌우 동시 지지"):
        notes.append("동시 지지·체공 검토")
    if pace:
        spread = (max(observed) - min(observed)) / pace
        summary["추정속도mps"] = pace
        summary["발별속도범위비"] = spread
        if spread > .22:
            hard.append("다리별 속도 불일치")
        elif spread > .10:
            notes.append("다리별 속도 편차")
    for leg, (row, spans) in chosen.items():
        if row["발별검토"]:
            notes.append(leg + " " + row["발별검토"])
        if not spans:
            continue
        points = tracks[row["경로"]]
        for j, span in enumerate(spans):
            gap = (spans[(j + 1) % len(spans)].start - span.start) % n or n
            period = gap * duration / n if len(spans) == row["주기수"] else None
            events.append({**case.label, "다리": leg, "경로": row["경로"], "순번": j + 1,
                           "시작프레임": span.start, "경계포함끝프레임": span.start + span.steps,
                           "시작위상": span.start / n, "지지초": span.steps * duration / n,
                           "다음지지까지초": gap * duration / n, "주기초": period or "", "속도mps": span.speed,
                           "추정보폭m": span.speed * period if period else "", "전진잔차비": span.residual,
                           "측면이동비": span.lateral})
        if not summary["기존기준mps"]:
            continue
        old = drift(points, spans, duration, summary["기존기준mps"])
        row["기존기준변위mm"] = old * 1000
        manual = float(summary["수동기준mps"] or 0)
        if manual > 0:
            row["수동기준변위mm"] = drift(points, spans, duration, manual) * 1000
        row["비악화최소mps"], row["비악화최대mps"] = speed_limits(points, spans, duration, old)
        if case.profile["회피목표mps"]:
            speed = avoid_speed(case.profile, summary["기존기준mps"])
            old_avoid = drift(points, spans, duration, speed)
            row["회피기존변위mm"] = old_avoid * 1000
            if manual > 0:
                row["수동회피변위mm"] = drift(points, spans, duration, avoid_speed(case.profile, manual)) * 1000
            row["회피비악화최소mps"], row["회피비악화최대mps"] = speed_limits(points, spans, duration, old_avoid)
        if pace:
            row["추정기준변위mm"] = drift(points, spans, duration, pace) * 1000
            row["추정증감mm"] = row["추정기준변위mm"] - row["기존기준변위mm"]
    events.sort(key=lambda e: (e["시작프레임"], e["다리"]))
    summary["지지시작순서"] = "|".join(f"{e['시작프레임']}={e['다리']}" for e in events)
    legs = [row for row, spans in chosen.values() if spans]
    if pace and summary["기존기준mps"]:
        for label in ("기존기준변위mm", "추정기준변위mm"):
            summary[label] = max(row[label] for row in legs)
        summary["수동기준변위mm"] = max((r["수동기준변위mm"] for r in legs if "수동기준변위mm" in r), default="")
        summary["추정악화발수"] = sum(row["추정증감mm"] > .0001 for row in legs)
        summary["발별최대악화mm"] = max(0., max(row["추정증감mm"] for row in legs))
        if summary["추정기준변위mm"] > summary["기존기준변위mm"] + .5:
            hard.append("최대 변위 증가")
    summary["신뢰도"] = "보류" if hard else "중간" if notes else "높음"
    summary["사유"] = "|".join(hard + notes)
    trial, summary["적용권고"] = trial_speed(case, summary, legs)
    if trial:
        summary["속도시험후보mps"] = trial
        for row, spans in chosen.values():
            row["시험기준변위mm"] = drift(tracks[row["경로"]], spans, duration, trial) * 1000
            row["시험증감mm"] = row["시험기준변위mm"] - row["기존기준변위mm"]
            if case.profile["회피목표mps"]:
                speed = avoid_speed(case.profile, trial)
                row["회피시험변위mm"] = drift(tracks[row["경로"]], spans, duration, speed) * 1000
                row["회피시험증감mm"] = row["회피시험변위mm"] - row["회피기존변위mm"]
        summary["시험기준변위mm"] = max(row["시험기준변위mm"] for row in legs)
        summary["시험악화발수"] = sum(row["시험증감mm"] > .0001 for row in legs)
        if case.label["키"] == summary["회피선택키"]:
            summary["회피시험악화발수"] = sum(row["회피시험증감mm"] > .0001 for row in legs)
    return summary, detail, events


def avoid_comparison(samples, details):
    """같은 프리팹을 같은 회피 속도로 보내는 세 가지 정속 가정에서 각 발의 최대 변위를 비교한다."""
    grouped = defaultdict(dict)
    points = defaultdict(dict)
    for sample in samples:
        grouped[sample["프리팹GUID"]][sample["키"]] = sample
    for row in details:
        if row["채택"] and "회피기존변위mm" in row:
            points[row["프리팹GUID"], row["키"]][row["다리"]] = row
    for guid_, slots in grouped.items():
        move, flee = slots["Move"], slots["Flee"]
        left, right = points[guid_, "Move"], points[guid_, "Flee"]
        result = {k: move[k] for k in ("종", "프리팹", "종GUID", "프리팹GUID", "기존동작비교")}
        selected = move["회피선택키"]
        current = slots.get(selected, {})
        active = points[guid_, selected]
        result.update({"회피목표mps": current.get("회피목표mps", ""),
                       "회피선택키": selected, "회피선택클립GUID": current.get("클립GUID", ""),
                       "회피선택클립fileID": current.get("클립fileID", ""),
                       "회피기준mps": current.get("기존기준mps", ""), "회피상한mps": current.get("회피상한mps", ""),
                       "회피상한초과mps": current.get("회피상한초과mps", ""),
                       "수동Move최대mm": max((r["수동회피변위mm"] for r in left.values()
                                            if "수동회피변위mm" in r), default=""),
                       "회피선택최대mm": max((r["회피기존변위mm"] for r in active.values()), default=""),
                       "Move신뢰도": move["신뢰도"], "Flee신뢰도": flee["신뢰도"],
                       "Move시험기준mps": move["속도시험후보mps"],
                       "Move기존최대mm": max((r["회피기존변위mm"] for r in left.values()), default=""),
                       "Flee기존최대mm": max((r["회피기존변위mm"] for r in right.values()), default=""),
                       "Move시험최대mm": max((r["회피시험변위mm"] for r in left.values()
                                           if "회피시험변위mm" in r), default="")})
        if active and active.keys() == left.keys() and all("수동회피변위mm" in r for r in left.values()):
            result["회피선택악화발수"] = sum(active[k]["회피기존변위mm"] > r["수동회피변위mm"] + .0001
                                         for k, r in left.items())
        if left and left.keys() == right.keys():
            result["Flee전환악화발수"] = sum(right[k]["회피기존변위mm"] > r["회피기존변위mm"] + .0001
                                          for k, r in left.items())
            result["Flee전환최대증감mm"] = result["Flee기존최대mm"] - result["Move기존최대mm"]
        if result["Move시험최대mm"] != "":
            result["Move시험악화발수"] = sum(r["회피시험증감mm"] > .0001 for r in left.values())
        yield result


def by_species(samples):
    grouped = defaultdict(list)
    for row in samples:
        grouped[row["종GUID"], row["키"]].append(row)
    for rows in grouped.values():
        first = rows[0]
        output = {k: first.get(k, "") for k in ("종", "종GUID", "키", "클립GUID", "기존기준mps", "기존동작비교",
                                               "클립fileID", "수동기준mps", "기준출처", "보폭활성", "보폭판정",
                                               "지상선택상태", "회피선택키", "도주선택키")}
        rates = [row["추정속도mps"] for row in rows if row["추정속도mps"]]
        approved = [row["속도시험후보mps"] for row in rows if row["속도시험후보mps"]]
        output.update({"체형수": len(rows), "측정수": len(rates), "시험후보수": len(approved),
                       "최소mps": min(rates, default=""), "최대mps": max(rates, default=""),
                       "체형별판정": "|".join(r["프리팹"] + "=" + r["신뢰도"] for r in rows),
                       "보행유형": "|".join(dict.fromkeys(r["보행유형"] for r in rows)),
                       "적용권고": "|".join(dict.fromkeys(r["적용권고"] for r in rows)),
                       "수동최대변위mm": max((r["수동기준변위mm"] for r in rows
                                         if r.get("수동기준변위mm", "") != ""), default=""),
                       "기존최대변위mm": max((r["기존기준변위mm"] for r in rows if "기존기준변위mm" in r), default=""),
                       "추정최대변위mm": max((r["추정기준변위mm"] for r in rows if "추정기준변위mm" in r), default=""),
                       "추정악화발수": sum(r.get("추정악화발수", 0) for r in rows),
                       "공통시험후보mps": ""})
        # 같은 종의 모든 체형에서 발별 변위를 악화하지 않는 공통 프리뷰 시험값만 낸다.
        if len(approved) == len(rows) and max(approved) / min(approved) <= 1.05 and all(
                row["시험가능최소mps"] <= median(approved) <= row["시험가능최대mps"] for row in rows):
            output["공통시험후보mps"] = median(approved)
        elif approved:
            output["적용권고"] = "체형별 차이로 공통값 보류"
        yield output


def gait_window(profile, walk, run):
    """두 키의 배율 범위로 모두 소화할 수 있는 속도 구간. 음수 폭은 공백이다."""
    selected = selected_slots(profile, walk, run)
    if not selected:
        return {"겹침mps": "", "회피허용키": "대상 외", "회피선택키": "", "도주선택키": ""}
    low, high = float(profile["배율하한"]), float(profile["배율상한"])
    bottom, top = max(walk, run) * low, min(walk, run) * high
    result = {"걷기기준mps": walk, "달리기기준mps": run, "걷기상한mps": walk * high,
              "달리기하한mps": run * low, "겹침mps": top - bottom, "회피허용키": "정지", "회피선택키": ""}
    for task, slot in selected.items():
        ceiling = (float(profile["StrideAvoidSpeed"]) if slot == "StrideAvoidClip" else walk if slot == "Move" else run) * high
        result[task + "선택키"] = slot
        result[task + "상한mps"] = ceiling
        result[task + "상한초과mps"] = max(0., float(profile[task + "목표mps"]) - ceiling)
    if profile["회피목표mps"]:
        avoid = float(profile["회피목표mps"])
        allowed = []
        candidates = [("Move", walk), ("Flee", run)]
        if str(profile.get("전용회피적용", 0)) == "1":
            candidates.append(("StrideAvoidClip", float(profile["StrideAvoidSpeed"])))
        for key, speed in candidates:
            ratio = avoid / speed
            result["회피" + key + "필요배율"] = ratio
            if (low <= ratio <= high or math.isclose(ratio, low) or math.isclose(ratio, high)) and (
                    key in ("Move", "StrideAvoidClip") or selected["도주"] == "Flee"):
                allowed.append(key)
        result["회피허용키"] = "+".join(allowed) or "없음"
    return result


def transitions(species, profiles):
    """프로필 단위로 현재 회피 목표와 Move·Flee 간 전환 위험을 대조한다."""
    grouped = defaultdict(dict)
    for row in species:
        grouped[row["종GUID"]][row["키"]] = row
    for key, slots in grouped.items():
        profile = profiles[key]
        move, flee = slots["Move"], slots["Flee"]
        walk, run = move["기존기준mps"], flee["기존기준mps"]
        original = gait_window(profile, walk, run)
        test = gait_window(profile, move["공통시험후보mps"] or walk, flee["공통시험후보mps"] or run)
        notes = []
        shared = original["도주선택키"] == "Move"
        if not original["도주선택키"]:
            notes.append("비단계 지상 배율 대상 외")
        if shared:
            notes.append("Move 공유·도주도 걷기 기준")
        elif profile["동작비교"]:
            notes.append("동일 동작 재시작 방지")
        if "기어가기" in move["보행유형"]:
            notes.append("복부 지면 대조")
        if "루프" in flee["보행유형"]:
            notes.append("루프 전진 해결 전 회피에 Flee 사용 보류")
        if any("도약" in row["보행유형"] for row in slots.values()):
            notes.append("도약 중 전환·착지 확인")
        if not shared and original["겹침mps"] != "" and original["겹침mps"] <= 0:
            notes.append("기존 배율에 양의 겹침 없음")
        if original["회피허용키"] == "Flee":
            notes.append("기존 회피는 Flee만 배율 충족")
        if original["회피허용키"] != test["회피허용키"]:
            notes.append("시험값으로 회피 전환 조건 변경")
        if not shared and test["겹침mps"] != "" and test["겹침mps"] <= 0:
            notes.append("시험 배율에 양의 겹침 없음")
        yield {"종": move["종"], "종GUID": key, "체형수": move["체형수"],
               "Move클립GUID": move["클립GUID"], "Flee클립GUID": flee["클립GUID"],
               "Move클립fileID": move["클립fileID"], "Flee클립fileID": flee["클립fileID"],
               "수동걷기기준mps": move["수동기준mps"], "수동달리기기준mps": flee["수동기준mps"],
               "보폭활성": move["보폭활성"], "보폭판정": move["보폭판정"],
               **{k: profile[k] for k in ("동작비교", "평상목표mps", "회피목표mps", "도주목표mps",
                                         "배율하한", "배율상한")},
               **{"기존" + k: v for k, v in original.items()},
               **{"시험" + k: v for k, v in test.items()}, "전환검토": "|".join(notes)}


def save(path, rows):
    fields = list(dict.fromkeys(k for row in rows for k in row))
    with path.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        for row in rows:
            writer.writerow({k: round(v, 6) if isinstance(v, float) else v for k, v in row.items()})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--inventory", type=Path, default=BASE / "wildlife")
    parser.add_argument("--tracks", type=Path, default=BASE / "wildlife-input/tracks.tsv")
    parser.add_argument("--out", type=Path, default=BASE / "wildlife-study")
    parser.add_argument("--prepare", action="store_true", help="추출 전 원본 하위 경로만 검사")
    args = parser.parse_args()
    hashes = {file: digest(args.inventory / file) for file in ("wildlife.csv", "profiles.csv", "clips.csv")}
    cases = catalog(args.inventory)
    rows = []
    for case in cases.values():
        for leg, paths in case.paths.items():
            rows.append({**case.label, "다리": leg, "후보경로": "|".join(paths)})
    args.out.mkdir(parents=True, exist_ok=True)
    save(args.out / "candidates.csv", rows)
    unknown = [c.label for c in cases.values() if not c.paths or not all(c.paths.values())]
    if unknown:
        raise ValueError(f"후보 미확인 {unknown}")
    if args.prepare:
        print("추출 준비", len(cases), "조합. 측정 미수행", Counter((c.mode, len(c.paths)) for c in cases.values()))
        return
    flying = sum(row["이동"] == "비행" for row in table(args.inventory, "wildlife.csv"))
    status = check_survey(args.tracks.parent, cases, flying)
    original = digest(args.tracks)
    rows_read = 0
    samples, details, events = [], [], []
    with args.tracks.open(encoding="utf-8-sig", newline="") as stream:
        for case, duration, n, tracks in load_tracks(stream, cases):
            rows_read += n * len(tracks)
            sample, legs, spans = analyze(case, duration, n, tracks)
            samples.append(sample)
            details.extend(legs)
            events.extend(spans)
    if (digest(args.tracks) != original or check_survey(args.tracks.parent, cases, flying) != status
            or any(digest(args.inventory / file) != key for file, key in hashes.items())):
        raise ValueError("계산 중 Unity 입력이나 조사표가 변경되었습니다. 추출 완료 후 다시 실행하세요.")
    species = list(by_species(samples))
    windows = list(transitions(species, {c.label["종GUID"]: c.profile for c in cases.values()}))
    avoidance = list(avoid_comparison(samples, details))
    save(args.out / "samples.csv", samples)
    save(args.out / "points.csv", details)
    save(args.out / "contacts.csv", events)
    save(args.out / "species.csv", species)
    save(args.out / "transitions.csv", windows)
    save(args.out / "avoidance.csv", avoidance)
    result = {
        "범위": "Unity 한 바퀴 표본에서 본의 저점과 후방 이동을 추정. 실제 스킨·지면 접지, 실전 속도와 반복성은 미검증.",
        "기존값": "기존 기준은 조사표의 원본 클립별 유효값, 수동 기준은 보존한 WalkCycleSpeed·RunCycleSpeed다. 선택 상태가 비어도 두 원본 궤적을 분석했다.",
        "기준": "지지수는 프레임 간격 기준. 동시비는 짧은 쪽 지지 대비 교집합. 무지지는 체공 확정이 아니다.",
        "주기": "한 바퀴의 독립적인 들림 횟수로 클립 초를 나눴다. 지지 분절 시 구간별 보폭은 공란. 기어가기는 최대 진폭 축의 왕복 횟수만 산출했다.",
        "변위": "기존·추정 기준으로 직선 전진시킨 지지 후보의 시작점 대비 최대 수평 변위. 실제 플레이 오차와 구분.",
        "판정": "속도시험후보는 프리뷰용이다. 다리별 속도 범위 22% 초과, 지지·주기 불일치, 도약과 동일 동작은 보류.",
        "시험": "발별 최대 변위를 악화하지 않는 구간으로 평상·도주 중앙값을 10% 이내 조정하고 회피 변위와 배율로 더 제한했다. 배율 공백은 보류.",
        "전환": "겹침은 배율 범위 교집합의 폭으로 음수는 공백. 시험값이 없으면 기존값을 유지했다. 허용키는 배율만 대조했다.",
        "회피": "동일 목표 속도를 배율 제한 후 정속 재생했다. 회피선택은 현재 키, 수동Move는 변경 전 경로다. 전환 프레임은 미측정.",
        "입력": args.tracks.as_posix(), "원본SHA256": original, "조사표SHA256": hashes,
        "추출상태": status, "궤적행수": rows_read,
        "종수": len({r["종GUID"] for r in samples}),
        "프리팹수": len({r["프리팹GUID"] for r in samples}), "조합수": len(samples),
        "발수": sum(r["채택"] for r in details), "지지구간수": len(events),
        "지지검출발수": sum(r.get("측정발수", 0) for r in samples),
        "루프불연속발수": sum(r.get("루프불연속발수", 0) for r in samples),
        "반대축후보수": sum(r.get("반대축후보수", 0) for r in samples),
        "반대축채택수": sum(r.get("반대축채택수", 0) for r in samples),
        "속도신뢰도": Counter(r["신뢰도"] for r in samples),
        "이동분류": Counter(r["보행유형"] for r in samples),
        "기존회피허용키별종수": Counter(w["기존회피허용키"] for w in windows),
        "시험회피허용키별종수": Counter(w["시험회피허용키"] for w in windows),
        "회피선택키별종수": Counter(w["기존회피선택키"] or "대상 외" for w in windows),
        "도주선택키별종수": Counter(w["기존도주선택키"] or "대상 외" for w in windows),
        "회피상한초과종": [w["종"] for w in windows if w.get("기존회피상한초과mps", 0) > .0000005],
        "회피선택악화발수": sum(r.get("회피선택악화발수", 0) for r in avoidance),
        "추정악화발수": sum(r.get("추정악화발수", 0) for r in samples),
        "시험악화발수": sum(r.get("시험악화발수", 0) for r in samples),
        "회피시험악화발수": sum(r.get("회피시험악화발수", 0) for r in samples),
        "시험발수": sum("시험기준변위mm" in r for r in details),
        "종별공통시험후보수": sum(bool(r["공통시험후보mps"]) for r in species),
        "종별공통시험후보mps": {r["종"] + "." + r["키"]: round(r["공통시험후보mps"], 6)
                          for r in species if r["공통시험후보mps"]},
    }
    payload = json.dumps(result, ensure_ascii=False, indent=2)
    (args.out / "summary.json").write_text(payload + "\n", encoding="utf-8")
    print(payload)


if __name__ == "__main__":
    main()
