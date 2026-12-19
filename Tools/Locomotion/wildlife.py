"""야생동물의 직접 연결과 지상 목표 속도를 정적으로 대조한다.

저장소 루트에서 python -B Tools/Locomotion/wildlife.py --out output/stride/wildlife
Python 3.9 이상. 프리팹의 로컬 참조와 종 데이터의 GUID·fileID를 함께 검사한다.
종료 코드 0은 직접 연결 검사 통과다. 속도·동작 검토 항목은 summary.json에서 따로 본다.
"""
import argparse
import csv
import hashlib
import json
import math
import mmap
import re
from collections import defaultdict
from pathlib import Path

if __package__:
    from .inventory import REF, field, ref
else:
    from inventory import REF, field, ref


DATA = Path("Assets/10.Datas")
PREFABS = Path("Assets/03.Prefabs")
CREATURE = Path("Assets/02.Scripts/Gameplay/World/LivingWorld/WildlifeCreature.cs")
PROFILE = Path("Assets/02.Scripts/Data/World/WildlifeProfileSO.cs")
DOCUMENT = re.compile(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?$", re.M)
CLIP_KEYS = ("Idle", "Move", "Flee", "StrideAvoidClip", "Hop", "Feed", "Observe", "Rest", "Threaten", "Death")
TRAVEL = ("Move", "Flee", "StrideAvoidClip", "Hop")
TASKS = ("평상", "회피", "도주")


def guid(asset):
    meta = Path(str(asset) + ".meta")
    match = re.search("^" + REF.pattern + "$", meta.read_text(encoding="utf-8-sig"), re.M)
    if not match:
        raise ValueError(f"GUID 누락 {meta}")
    return match[1]


def file_id(block, key):
    match = re.search(r"fileID: (-?\d+)", field(block, key))
    return match[1] if match else ""


def documents(data):
    entries = DOCUMENT.split(data)
    return {entries[i + 1]: (entries[i], entries[i + 2]) for i in range(1, len(entries), 3)}


def components(paths, script):
    # 큰 월드 에셋은 스크립트 GUID가 있는 파일만 디코딩한다.
    for path in sorted(paths):
        with path.open("rb") as source:
            if not source.read(1):
                continue
            with mmap.mmap(source.fileno(), 0, access=mmap.ACCESS_READ) as data:
                if data.find(script.encode("ascii")) < 0:
                    continue
                objects = documents(data[:].decode("utf-8-sig").replace("\r\n", "\n"))
        for key, (kind, block) in objects.items():
            if kind == "114" and ref(block, "m_Script") == script:
                yield path, key, block, objects


def clip_index():
    clips = {}
    for root in (DATA, PREFABS):
        for meta in root.rglob("*.anim.meta"):
            path = meta.with_suffix("")
            key = guid(path)
            if key in clips:
                raise ValueError(f"애니메이션 GUID 중복 {key} {clips[key]} {path}")
            clips[key] = path
    return clips


def read_clip(path, local_id):
    if path is None or not path.is_file():
        return {}, set(), "클립 경로 미해결"
    kind, block = documents(path.read_text(encoding="utf-8-sig")).get(local_id, ("", ""))
    if kind != "74":
        return {}, set(), "AnimationClip fileID 불일치"
    # Walk와 Run의 GUID가 달라도 이름만 바꾼 복제본일 수 있다.
    content = re.sub(r"^  m_Name: .*$", "", block, count=1, flags=re.M)
    bindings = set(re.findall(r"^    path: (.+)$", block, re.M))
    return {
        "클립명": field(block, "m_Name"), "샘플Hz": field(block, "m_SampleRate"),
        "시작초": field(block, "m_StartTime"), "종료초": field(block, "m_StopTime"),
        "반복": field(block, "m_LoopTime"), "루트변환곡선": field(block, "m_HasGenericRootTransform"),
        "모션곡선": field(block, "m_HasMotionFloatCurves"), "하위경로수": len(bindings),
        "이름제외SHA256": hashlib.sha256(content.encode()).hexdigest(),
    }, bindings, ""


def profile_fields(data):
    """최상위 원본 클립과 보폭 필드만 읽고 같은 이름의 하위 직렬화 필드는 제외한다."""
    return "\n".join(line for line in data.splitlines() if re.match(r"^  \S", line))


def profile_clips(data, paths, cache):
    data = profile_fields(data)
    rows, bindings = {}, {}
    for slot in CLIP_KEYS:
        key, local_id = ref(data, slot), file_id(data, slot)
        if not key and local_id in ("", "0") and slot not in ("Idle", "Move", "Flee"):
            continue
        path = paths.get(key)
        if (key, local_id) not in cache:
            cache[key, local_id] = read_clip(path, local_id)
        details, targets, issue = cache[key, local_id]
        if slot in TRAVEL and details:
            bindings[slot] = targets
        if slot in ("Move", "Flee", "StrideAvoidClip") and details and details["반복"] != "1":
            issue = "이동 반복 설정 확인"
        rows[slot] = {"키": slot, "클립GUID": key, "클립fileID": local_id,
                      "클립경로": path.as_posix() if path else "", **details, "확인사항": issue}
    return rows, bindings


def animator_paths(objects, animator):
    """클립의 상대 경로 기준점은 실제 Animancer가 가리키는 Animator다."""
    root = file_id(animator, "m_GameObject")
    children = defaultdict(list)
    pending = []
    for local_id, (kind, transform) in objects.items():
        if kind != "4":
            continue
        owner = file_id(transform, "m_GameObject")
        if owner == root:
            pending.append((local_id, ""))
        else:
            name = field(objects.get(owner, ("", ""))[1], "m_Name")
            children[file_id(transform, "m_Father")].append((local_id, name))
    paths = set()
    while pending:
        parent, prefix = pending.pop()
        for local_id, name in children[parent]:
            path = prefix + name
            paths.add(path)
            pending.append((local_id, path + "/"))
    return paths


def selected_slots(profile, walk, run, running=False):
    """WildlifeProfileSO.SelectGroundClip의 정속 판정. 기본은 정지에서 목표까지 가속한 경우다."""
    if str(profile.get("지상배율적용", 1)) != "1":
        return {}
    shared = str(profile.get("보행공유적용", 0)) == "1"
    result = {"평상": "Move", "도주": "Move" if shared else "Flee"}
    active = str(profile.get("보폭활성", 1)) == "1" and not shared
    high = walk * float(profile["배율상한"])
    for label in ("회피", "도주"):
        if profile.get(label + "목표mps", "") == "":
            continue
        fleeing = label == "도주"
        target = float(profile[label + "목표mps"])
        separate = active and str(profile.get("전용회피적용", 0)) == "1"
        if fleeing and separate and run > float(profile["StrideAvoidSpeed"]):
            short = float(profile["StrideAvoidSpeed"])
            short_high = short * float(profile["배율상한"])
            full_low = run * float(profile["배율하한"])
            enter = max(full_low, min(math.sqrt(short * run), short_high))
            leave = short_high if full_low >= short_high else max(full_low, (short + enter) * .5)
            fleeing = (target >= enter or math.isclose(target, enter, rel_tol=1e-7) or
                       (running and target > leave and not math.isclose(target, leave, rel_tol=1e-7)))
        if not fleeing:
            result[label] = "Move"
        override = not fleeing and separate
        basis = float(profile["StrideAvoidSpeed"]) if override else run
        low = basis * float(profile["배율하한"])
        overlap = active and basis > walk and low < high and not math.isclose(low, high, rel_tol=1e-7)
        if not overlap or (not fleeing and str(profile.get("회피달리기적용", 0)) != "1"):
            continue
        enter = min(high, max(math.sqrt(walk * basis), (low + high) * .5)) if fleeing else high
        leave = max(low, (walk + enter) * .5)
        starts = target >= enter or math.isclose(target, enter, rel_tol=1e-7)
        stays = running and target > leave and not math.isclose(target, leave, rel_tol=1e-7)
        result[label] = ("StrideAvoidClip" if override else "Flee") if starts or stays else "Move"
    return result


def stride_settings(data, staged):
    """두 원본 클립과 보폭 기준의 GUID·fileID가 모두 일치할 때만 새 설정을 사용한다."""
    switches = {name: int(field(data, name) == "1") for name in ("RunWhenAvoiding", "SharedGroundGait")}
    row = dict(switches)
    configured = any(switches.values())
    missing = []
    for slot in ("Move", "Flee"):
        binding = "Stride" + slot + "Clip"
        key = ref(data, binding), file_id(data, binding)
        speed = "Stride" + slot + "Speed"
        row[binding + "GUID"], row[binding + "fileID"] = key
        row[speed] = field(data, speed)
        configured |= bool(key[0] or key[1] not in ("", "0") or float(row[speed] or 0))
        if (not key[0] or key[0] == "0" * 32 or key[1] in ("", "0")
                or key != (ref(data, slot), file_id(data, slot))):
            missing.append(slot)
    active = staged and not missing
    if not staged:
        reason = "비행" if field(data, "IsFlying") == "1" else "비단계 지상"
    elif not configured:
        reason = "보폭 미설정"
    elif missing:
        reason = "·".join(missing) + " 참조 누락·불일치"
    else:
        reason = "Move·Flee GUID와 fileID 일치"
    row.update({"보폭활성": int(active), "보폭판정": reason,
                "미적용보폭검토": reason if configured and not active else "",
                "보행공유적용": int(active and switches["SharedGroundGait"]),
                "회피달리기적용": int(active and switches["RunWhenAvoiding"] and not switches["SharedGroundGait"])})
    clip, local_id = ref(data, "StrideAvoidClip"), file_id(data, "StrideAvoidClip")
    speed = float(field(data, "StrideAvoidSpeed") or 0)
    if not math.isfinite(speed) or speed < 0:
        raise ValueError("회피 전용 보폭 수치 오류")
    linked = bool(clip and clip != "0" * 32 and local_id not in ("", "0"))
    row.update(StrideAvoidSpeed=speed, StrideAvoidClipGUID=clip, StrideAvoidClipfileID=local_id,
               전용회피적용=int(row["회피달리기적용"] and linked and speed > 0))
    if linked != (speed > 0):
        row["미적용보폭검토"] = "회피 전용 클립과 보폭을 함께 지정해야 합니다"
    for slot, name, manual in (("Move", "걷기", "WalkCycleSpeed"), ("Flee", "달리기", "RunCycleSpeed")):
        measured = "Stride" + slot + "Speed"
        value = float(row[measured] or 0)
        if not math.isfinite(value):
            raise ValueError(f"{field(data, 'm_Name')} {measured} 유한한 수가 아님")
        source = measured if active and value > 0 else manual
        row["수동" + name + "기준mps"] = field(data, manual)
        row[name + "기준mps"] = field(data, source)
        row[name + "기준출처"] = source
    return row


def speeds(data):
    """정속 목표와 재생 배율을 대조한다. 원본 클립과 수동 기준은 그대로 보존한다."""
    data = profile_fields(data)

    def number(key):
        value = float(field(data, key) or 0)
        if not math.isfinite(value):
            raise ValueError(f"{field(data, 'm_Name')} {key} 유한한 수가 아님")
        return value

    flying = field(data, "IsFlying") == "1"
    staged = field(data, "UseStagedResponse") == "1" and not flying
    frozen = staged and field(data, "FreezesWhenApproached") == "1"
    # 위협 판단은 도주가 우선이다. 회피가 성립하려면 두 거리 사이에 여유가 필요하다.
    avoid = staged and not frozen and min(number("AvoidDistance"), number("AlertDistance")) > number("FleeDistance")
    move, flee = number("MoveSpeed"), number("FleeSpeed")
    avoid_speed = number("AvoidSpeed")
    if avoid_speed <= 0:
        avoid_speed = move
    row = {
        "이동": "비행" if flying else "지상", "지면투영": int(field(data, "ProjectGroundMovement") == "1"),
        "착지": int(flying and field(data, "CanLand") == "1"),
        "새모션": int(flying and field(data, "UseBirdMotion") == "1"),
        "접근시정지": int(frozen), "지상배율적용": int(staged),
        "평상목표mps": move, "회피설정mps": field(data, "AvoidSpeed"),
        "회피목표mps": avoid_speed if avoid else "", "도주목표mps": flee,
        "걷기기준mps": field(data, "WalkCycleSpeed"), "달리기기준mps": field(data, "RunCycleSpeed"),
        "가속mps2": field(data, "Acceleration"), "도주가속설정mps2": field(data, "FleeAcceleration"),
        "배율하한": "", "배율상한": "", "속도검토": "",
    }
    row.update(stride_settings(data, staged))
    if not staged:
        return row
    limits = re.fullmatch(r"\{x: ([^,]+), y: ([^}]+)\}", field(data, "PlaybackSpeedRange"))
    walk, run = number(row["걷기기준출처"]), number(row["달리기기준출처"])
    if not limits or min(walk, run, move, flee) <= 0:
        raise ValueError(f"{field(data, 'm_Name')} 지상 속도·배율 범위 누락 또는 오류")
    low, high = map(float, limits.groups())
    if not 0 < low <= high < math.inf:
        raise ValueError(f"{field(data, 'm_Name')} 배율 범위 오류")
    row.update({"배율하한": low, "배율상한": high, "걷기상한mps": round(walk * high, 6),
                "달리기상한mps": round(run * high, 6)})
    issues = []
    selected = selected_slots(row, walk, run)
    row["회피선택근거"] = (
        "회피 목표 없음" if not avoid else "공유 보행" if row["보행공유적용"] else
        "회피 전용 보폭" if selected["회피"] == "StrideAvoidClip" else
        "회피 달리기 미사용" if not row["회피달리기적용"] else
        "전환 가능 구간 없음" if run <= walk or walk * high <= run * low else
        "걷기 상한 도달" if selected["회피"] == "Flee" else "전환 경계 미달")
    for label in TASKS:
        slot = row[label + "선택키"] = selected.get(label, "")
        if not slot:
            continue
        speed = row[label + "목표mps"]
        cycle = row["StrideAvoidSpeed"] if slot == "StrideAvoidClip" else walk if slot == "Move" else run
        previous = number("RunCycleSpeed" if label == "도주" else "WalkCycleSpeed")
        row[label + "선택클립GUID"] = ref(data, slot)
        row[label + "선택클립fileID"] = file_id(data, slot)
        row[label + "기준mps"] = cycle
        row[label + "상한mps"] = round(cycle * high, 6)
        row["수동" + label + "상한mps"] = round(previous * high, 6)
        row["수동" + label + "상한초과mps"] = round(max(0, speed - previous * high), 6)
        rate = speed / cycle
        row[label + "필요배율"] = round(rate, 6)
        row[label + "제한후배율"] = round(min(high, max(low, rate)), 6)
        row[label + "상한초과mps"] = round(max(0, speed - cycle * high), 6)
        if rate > high and not math.isclose(rate, high):
            issues.append(label + " 상한 초과")
        if rate < low and not math.isclose(rate, low):
            issues.append(label + " 하한 미달")
    row["속도검토"] = "|".join(issues)
    return row


def binding(path, local_id, creature, objects, profiles, targets):
    def component(source, key, expected):
        kind, data = objects.get(file_id(source, key), ("", ""))
        return data if kind == expected and not ref(source, key) else ""

    animancer = component(creature, "_animation", "114")
    animator = component(animancer, "_Animator", "95")
    agent = component(creature, "_agent", "195")
    owner = file_id(creature, "m_GameObject")
    transform = next((d for k, d in objects.values() if k == "4" and file_id(d, "m_GameObject") == owner), "")
    profile = (ref(creature, "_profile"), file_id(creature, "_profile"))
    row = profiles.get(profile, {})
    issues = []
    if not row:
        issues.append("종 GUID·fileID 미해결")
    if not animator or not field(animancer, "m_EditorClassIdentifier").endswith("::Animancer.AnimancerComponent"):
        issues.append("Animancer·Animator 연결 누락")
    elif field(animator, "m_ApplyRootMotion") != "0":
        issues.append("루트 모션 확인")
    if row.get("이동") == "지상":
        if not agent or field(agent, "m_Enabled") != "1" or file_id(agent, "m_GameObject") != owner:
            issues.append("지상 NavMeshAgent 연결 확인")
    elif row.get("이동") == "비행" and agent:
        issues.append("비행 NavMeshAgent 연결 확인")
    paths = animator_paths(objects, animator)
    missing = [f"{slot} {name}" for slot, expected in targets.get(profile, {}).items()
               for name in sorted(expected - paths)]
    if missing:
        issues.append("이동 클립 하위 경로 누락")
    return {
        "프리팹": path.stem, "프리팹GUID": guid(path), "프리팹경로": path.as_posix(),
        "개체fileID": local_id, "종GUID": profile[0], "종fileID": profile[1],
        "종": row.get("종", ""), "이동": row.get("이동", ""),
        "개체스케일": field(transform, "m_LocalScale"), "애니메이터fileID": file_id(animancer, "_Animator"),
        "아바타GUID": ref(animator, "m_Avatar"), "루트모션": field(animator, "m_ApplyRootMotion"),
        "NavMeshAgent": int(bool(agent)), "에이전트초기mps": field(agent, "m_Speed"),
        "이동키수": len(targets.get(profile, {})),
        "키별하위경로합": sum(map(len, targets.get(profile, {}).values())),
        "누락경로수": len(missing), "누락경로": "|".join(missing),
        "속도검토": row.get("속도검토", ""), "동작비교": row.get("동작비교", ""),
        "연결검토": "|".join(issues),
        **{k: row.get(k, "") for k in ("보폭활성", "보폭판정", "회피선택키", "도주선택키",
                                     "회피상한mps", "회피상한초과mps")},
    }


def survey():
    paths, cache, profiles, targets, clips = clip_index(), {}, {}, {}, []
    for path, local_id, data, _ in components(DATA.rglob("*.asset"), guid(PROFILE)):
        key = (guid(path), local_id)
        if key in profiles:
            raise ValueError(f"종 GUID·fileID 중복 {key} {path}")
        header = {"종": field(data, "m_Name"), "종GUID": key[0], "종fileID": key[1], "종경로": path.as_posix()}
        slots, targets[key] = profile_clips(data, paths, cache)
        settings = speeds(data)
        for slot, value in slots.items():
            if slot in ("Move", "Flee") and settings["지상배율적용"]:
                name = "걷기" if slot == "Move" else "달리기"
                value.update({"지상선택상태": "|".join(t for t in TASKS if settings[t + "선택키"] == slot),
                              "수동기준mps": settings["수동" + name + "기준mps"],
                              "적용기준mps": settings[name + "기준mps"], "기준출처": settings[name + "기준출처"]})
            clips.append({**header, **value})
        move, flee = slots["Move"], slots["Flee"]
        same = ""
        if move.get("이름제외SHA256") and move.get("이름제외SHA256") == flee.get("이름제외SHA256"):
            same_id = all(move[k] == flee[k] for k in ("클립GUID", "클립fileID"))
            same = "동일 클립" if same_id else "이름 제외 동일"
        profiles[key] = {**header, **settings, "동작비교": same}

    prefabs, owners = [], defaultdict(list)
    prefab_paths = (p for root in (PREFABS, DATA) for p in root.rglob("*.prefab"))
    for path, local_id, data, objects in components(prefab_paths, guid(CREATURE)):
        item = binding(path, local_id, data, objects, profiles, targets)
        prefabs.append(item)
        owners[item["종GUID"], item["종fileID"]].append(item["프리팹"])
    for key, row in profiles.items():
        row.update({"연결수": len(owners[key]), "연결프리팹": "|".join(owners[key])})
    for clip in clips:
        clip["연결수"] = len(owners[clip["종GUID"], clip["종fileID"]])
    if not profiles or not prefabs or not clips:
        raise ValueError("야생동물 조사 결과가 비어 있습니다. 저장소 루트와 스크립트 GUID를 확인하세요.")
    return prefabs, list(profiles.values()), clips


def summarize(prefabs, profiles, clips):
    connected = [p for p in profiles if p["연결수"]]
    ground = [p for p in connected if p["이동"] == "지상"]
    used = [c for c in clips if c["연결수"]]
    measured = defaultdict(dict)
    for item in used:
        if item.get("지상선택상태") and item["기준출처"].startswith("Stride"):
            measured[item["종"]][item["키"]] = float(item["적용기준mps"])

    def unique(rows):
        return len({(c["클립GUID"], c["클립fileID"]) for c in rows if c.get("이름제외SHA256")})

    return {
        "범위": "03.Prefabs·10.Datas의 직접 직렬화 참조. 씬 배치·오버라이드·실제 출현·발 접지는 미측정.",
        "속도해석": "정속 목표(m/s) ÷ 상태별 선택 클립의 유효 1배속 기준. 수동 비교는 보폭 설정 전 회피 Move·도주 Flee 가정이다.",
        "보폭해석": "단계형 지상에서 양쪽 원본 참조가 일치해야 측정값·공유·회피 전환을 적용한다. 가감속과 전환 순간은 미측정.",
        "예외": "비행은 보행 배율을 쓰지 않는다. 접근 시 정지하는 종도 비치명 피격으로 도주할 수 있다.",
        "프리팹수": len({p["프리팹GUID"] for p in prefabs}), "직접연결행수": len(prefabs),
        "종데이터수": len(profiles), "미연결종": [p["종경로"] for p in profiles if not p["연결수"]],
        "지상종수": len(ground), "비행종수": len(connected) - len(ground),
        "지상연결수": sum(p["연결수"] for p in ground),
        "비행연결수": sum(p["연결수"] for p in connected if p["이동"] == "비행"),
        "루트모션사용수": sum(p["루트모션"] == "1" for p in prefabs),
        "클립키수": len(clips), "고유클립수": unique(clips),
        "연결종클립키수": len(used), "연결종고유클립수": unique(used),
        "연결종고유이동클립수": unique(c for c in used if c["키"] in TRAVEL),
        "프리팹별이동키합": sum(p["이동키수"] for p in prefabs),
        "프리팹별이동키하위경로합": sum(p["키별하위경로합"] for p in prefabs),
        "누락하위경로수": sum(p["누락경로수"] for p in prefabs),
        "연결검토수": sum(bool(p["연결검토"]) for p in prefabs),
        "클립검토수": sum(bool(c["확인사항"]) for c in clips),
        "목표배율범위이탈": {p["종"]: p["속도검토"] for p in ground if p["속도검토"]},
        "목표배율범위이탈연결수": sum(p["연결수"] for p in ground if p["속도검토"]),
        "지상이동도주동일": [p["종"] for p in ground if p["동작비교"]],
        "보폭활성종": [p["종"] for p in ground if p["보폭활성"]],
        "측정기준적용종": dict(measured),
        "미적용보폭검토": {p["종"]: p["미적용보폭검토"] for p in connected if p["미적용보폭검토"]},
        "보행공유종": [p["종"] for p in ground if p["보행공유적용"]],
        "회피달리기종": [p["종"] for p in ground if p.get("회피선택키") == "Flee"],
        "수동회피상한초과종": [p["종"] for p in ground if p.get("수동회피상한초과mps", 0) > 0],
        "회피상한초과종": [p["종"] for p in ground if p.get("회피상한초과mps", 0) > 0],
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=Path("output/stride/wildlife"))
    out = parser.parse_args().out
    prefabs, profiles, clips = survey()
    summary = summarize(prefabs, profiles, clips)
    out.mkdir(parents=True, exist_ok=True)
    for filename, rows in (("wildlife.csv", prefabs), ("profiles.csv", profiles), ("clips.csv", clips)):
        with (out / filename).open("w", encoding="utf-8-sig", newline="") as stream:
            columns = list(dict.fromkeys(k for row in rows for k in row))
            writer = csv.DictWriter(stream, fieldnames=columns, lineterminator="\n")
            writer.writeheader()
            writer.writerows(rows)
    report = json.dumps(summary, ensure_ascii=False, indent=2)
    (out / "summary.json").write_text(report + "\n", encoding="utf-8")
    print(report)
    return int(bool(summary["연결검토수"] or summary["클립검토수"]))


if __name__ == "__main__":
    raise SystemExit(main())
