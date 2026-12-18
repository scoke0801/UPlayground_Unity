"""저장소 루트에서 inventory.py, links.py, Unity 측정, curves.py, plan.py 후 실행.

python -B Tools/Locomotion/report.py --out output/loc-report
--catalog와 --survey로 입력 폴더를 바꾼다. --override는 UTF-8 CSV로 열은
대상,키,판정,근거,증거와 선택 열 조건. 대상은 셋(GUID) 또는 액터(ID), 증거는 저장소 상대 파일 경로.
미등록/N 조건은 등록 0건과 기존 프리팹 표본 수 N이 모두 유지될 때만 예외를 허용한다.
완료·양호 판정에는 직접 확인한 증거 파일과 검토 기록을 연결한다.
등록·장비별 설정은 실행 가능 경로다. 프리뷰 수치를 실제 플레이 결과로 해석하지 않는다.
"""
import argparse
import csv
import hashlib
import io
import json
import re
from collections import Counter, defaultdict
from pathlib import Path

DONE, GOOD, NA, OTHER, HOLD, WAIT = STATES = (
    "개선 적용 및 검증 완료", "기존 상태 양호 확인", "해당 이동 방식에 적용 불필요",
    "별도 방식으로 개선 완료", "기술적 제약으로 보류", "사용자 테스트 대기")
BASE = "Motion.Locomotion."
GUID = r"([0-9a-f]{32})"


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t" if path.suffix == ".tsv" else ","))


def index(records, key):
    result = {r[key]: r for r in records}
    if len(result) != len(records) or "" in result:
        raise ValueError(f"{key} 중복 또는 빈 값")
    return result


def save(path, records):
    buf = io.StringIO()
    writer = csv.DictWriter(buf, fieldnames=records[0].keys(), lineterminator="\n")
    writer.writeheader()
    writer.writerows(records)
    payload = buf.getvalue().encode("utf-8-sig")
    if not path.exists() or path.read_bytes() != payload:
        path.write_bytes(payload)


def join(items):
    return "|".join(sorted(set(filter(None, items))))


def field(text, key):
    match = re.search(r"^ +" + key + r":[ \t]*(.*)$", text, re.M)
    return match[1].strip() if match else ""


def number(text, key):
    return float(field(text, key) or 0)


def vector(text, key):
    s = field(text, key)
    if not s:
        return 0., 0.
    x, y = re.findall(r"[xy]:\s*([^,}]+)", s)
    return float(x), float(y)


def stride(text):
    x, y = vector(text, "stance")
    lx, ly = vector(text, "leftStance")
    return dict(speed=number(text, "speed"), cycles=max(1, int(number(text, "cycles"))),
                l=lx if ly or not y else (x+.5) % 1, dl=ly or y, r=x, dr=y)


def settings(row, plan):
    """직렬화된 SO 설정을 읽는다. 계획에는 아직 적용하지 않은 추천치도 있다."""
    payload = Path(row["path"]).read_bytes()
    text = payload.decode("utf-8-sig")
    data = {}
    issues = set()
    for key, section in (("Walk", "walkStride"), ("Run", "runStride")):
        block = re.search(r"^  " + section + r":\n((?:    .*\n)+)", text.replace("\r\n", "\n"), re.M)
        if block:
            data[key] = stride(block[1])
            match = re.search(r"^  measured"+key+r"Clip: \{fileID: (-?\d+), guid: "+GUID, text, re.M)
            if match:
                data[key].update(fileId=match[1], clip=match[2])
    sprint = number(text, "sprintSpeed")
    if sprint:
        data["Sprint"] = dict(stride(""), speed=sprint)
    limits = {k: number(text, k) for k in ("maxStrideRate", "maxPlantCorrection", "referenceLegLength",
                                           "strideAcceleration", "strideBraking", "faceTravel")}
    walk, run = (data.get(k, {}).get("speed", 0) for k in ("Walk", "Run"))
    rate = limits["maxStrideRate"]
    low, high = vector(text, "gaitThresholds")
    back, start = vector(text, "sprintThresholds")
    enabled = bool(rate and walk and run and 0 < low < high and limits["strideAcceleration"]
                   and limits["strideBraking"])
    fast = bool(sprint > run and high < back < start <= run*rate)
    if enabled and high > walk*rate:
        issues.add("걷기 상한과 전환점 검토")
    block = text.partition("\n  slotStrides:")[2]
    if block:
        block = re.split(r"\n  \w+:", block, 1)[0]
    seen = set()
    for part in block.split("\n  - slot:")[1:]:
        key = field(part, "_tagName").removeprefix(BASE)
        clip = re.search(r"clip: \{fileID: (-?\d+), guid: " + GUID, part)
        if not clip or not key or key in seen:
            issues.add("슬롯 중복 또는 클립 누락")
            continue
        seen.add(key)
        data[key] = dict(stride(part), fileId=clip[1], clip=clip[2])
    data = {k: d for k, d in data.items() if d["speed"] > 0}
    # 에디터에서 적용한 아바타별 지지 구간만 읽는다. 계획에 후보가 있어도 설정으로 세지 않는다.
    rigs = {}
    section = re.split(r"\n  \w+:", text.partition("\n  rigStrides:")[2], 1)[0]
    for part in section.split("\n  - avatar:")[1:]:
        avatar = re.match(r" \{fileID: -?\d+, guid: " + GUID, part)
        key = field(part, "_tagName").removeprefix(BASE)
        clip = re.search(r"clip: \{fileID: (-?\d+), guid: " + GUID, part)
        if not avatar or not clip or not key or key not in data or (avatar[1], key) in rigs:
            issues.add("아바타 중복 또는 슬롯·원본 누락")
            continue
        rigs[avatar[1], key] = dict(stride(part), fileId=clip[1], clip=clip[2])
    same = hashlib.sha256(payload).hexdigest() == plan.get("sha256")
    if not plan:
        diff = "계획 없음"
    elif same:
        diff = "계획 시점 동일"
    else:
        diff = "계획 이후 변경"
        if plan["enabled"]:
            different = [e["tag"].removeprefix(BASE) for e in plan["slots"]
                         if any(abs(data.get(e["tag"].removeprefix(BASE), {}).get(k, -1)-e[k]) > 1e-5
                                for k in ("speed", "cycles", "l", "r", "dl", "dr"))]
            if different or abs(rate-plan["rate"]) > 1e-5:
                diff += "·추천과 차이 " + join(different or ["상한"])
            else:
                diff += "·추천 속도와 위상 일치"
    direct = dict(re.findall(r"_tagName: Motion\.Locomotion\.(\S+)\s+Value: .*guid: " + GUID, text))
    for name in ("Run", "Sprint"):
        replacement = re.search(r"^  "+name.lower()+r"Override: .*guid: "+GUID, text, re.M)
        if replacement:
            direct[name] = replacement[1]
    return dict(**limits, slots=data, rigs=rigs, direct=direct, walk=walk, run=run, sprint=sprint, enabled=enabled, fast=fast,
                left=field(text, "leftToePath"), right=field(text, "rightToePath"),
                diff=diff, issues=issues)


def verify_slot(cfg, slot, binding, bones, fit):
    """보폭 설정, Unity에서 해석한 클립, 양발과 실제 리그 길이를 비교한다."""
    issues = set()
    entry = cfg["slots"].get(slot)
    variant = cfg.get("rigs", {}).get((bones.get("0", {}).get("avatar"), slot))
    if variant:
        if any(variant[k] != binding[k] for k in ("clip", "fileId")):
            issues.add("아바타 측정 클립 변경")
        else:
            entry = variant
    if not entry:
        return "", 0, issues
    if "clip" in entry and (binding["complex"] == "True" or
                            any(entry[k] != binding[k] for k in ("clip", "fileId"))):
        return "", 0, {"클립 재측정 필요"}
    if not fit or fit["sample"] != binding["sample"]:
        return "", 0, {"설정 슬롯 실측 누락"}
    speed = entry["speed"]
    if cfg["referenceLegLength"]:
        speed *= float(fit["leg"]) / cfg["referenceLegLength"]
        if speed <= 0 or bones.get("0", {}).get("human") != "True":
            return "", 0, {"다리 길이 미확인"}
    if entry["dr"] and int(fit["cycles"]) != entry["cycles"]:
        issues.add("주기 불일치")
    measured = float(fit["speed"])
    if measured <= 0 or abs(speed/measured - 1) > .22:
        issues.add("설정 속도와 표본 차이 검토")
    if not (entry["dr"] and entry["dl"] and cfg["maxPlantCorrection"]):
        return "속도", speed, issues
    if not all(k in bones and bones[k]["path"] for k in ("0", "1")):
        return "속도", speed, issues | {"접지 본 누락"}
    if bones["0"]["footIK"] == "True":
        return "IK", speed, issues | {"기존 IK 연동 확인"}
    paths = [bones[k]["path"] for k in ("0", "1")]
    if cfg["left"] or cfg["right"]:
        if paths != [cfg["left"], cfg["right"]] and not (
                cfg["referenceLegLength"] and all(bones[k]["mask"] == "True" for k in ("0", "1"))):
            return "속도", speed, issues | {"발 경로 불일치"}
    elif bones["0"]["human"] != "True" or not (cfg["referenceLegLength"] or binding["map"]):
        return "속도", speed, issues | {"자동 본 연결 미확인"}
    if not all(bones[k]["mask"] == "True" for k in ("0", "1")):
        issues.add("관절 검토")
    return "양발", speed, issues


def current_clip(path, motion):
    """기본 레이어의 단일 클립을 읽는다. 서브에셋은 모션 자체 GUID를 사용한다."""
    if not path or not Path(path).is_file():
        return None
    text = Path(path).read_text(encoding="utf-8-sig").partition("\n    baseLayerIndex:")[0]
    clips = re.findall(r"motionClip: \{fileID: (-?\d+)(?:, guid: " + GUID + ")?", text)
    if len(clips) != 1:
        return None
    file_id, guid = clips[0]
    return guid or motion, file_id, number(text, "playbackSpeed")


def coverage(group):
    return join(r["slot"] for r in group if r["fit"])


def observation(group):
    """미보정 클립 프리뷰의 원속도와 지지 중 추정 변위만 표시한다."""
    speed = defaultdict(list)
    drift = []
    for r in group:
        if r["fit"] and r["slot"] in ("Walk", "Run", "Sprint"):
            speed[r["slot"]].append(float(r["fit"]["speed"]))
            drift.append(float(r["fit"]["drift"]))
    return (join(f"{s}={min(v):.3f}~{max(v):.3f}" for s, v in speed.items()),
            round(1000 * max(drift), 2) if drift else "")


def override(records, key, group, overrides):
    for r in records:
        edit = overrides.pop((group, r[key]), None)
        r["증거"] = ""
        if not edit:
            continue
        condition = (edit.get("조건") or "").strip()
        if condition:
            dormant = re.fullmatch(r"미등록/(\d+)", condition)
            if group != "셋" or not dormant or edit["판정"] != NA:
                raise ValueError(f"지원하지 않는 예외 조건 {edit}")
            if (str(r["등록경로"]) != "0" or int(r["프리팹표본"]) != int(dormant[1])
                    or r["설정"]):
                raise ValueError(f"미사용 판정 후 등록·표본·보폭이 바뀌어 재검사 필요 {r[key]}")
        path = Path(edit["증거"])
        if edit["판정"] not in STATES or not edit["근거"].strip() or not path.is_file():
            raise ValueError(edit)
        for col in ("판정", "근거", "증거"):
            r[col] = edit[col]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--catalog", type=Path, default=Path("docs/work-status/evidence/locomotion"))
    parser.add_argument("--survey", type=Path, default=Path("output/stride"))
    parser.add_argument("--out", type=Path, default=Path("output/loc-report"))
    parser.add_argument("--override", type=Path)
    args = parser.parse_args()
    overrides = {}
    if args.override:
        for item in rows(args.override):
            k = item["대상"], item["키"]
            if k in overrides:
                raise ValueError(k)
            overrides[k] = item
    catalog, survey = args.catalog, args.survey
    inv = index(rows(catalog/"inventory.csv"), "guid")
    links = index(rows(catalog/"links.csv"), "guid")
    actors = rows(catalog/"inventory-actors.csv")
    db = index([r for r in actors if r["database"] == "1"], "id")
    sets = {g for g in inv if inv[g]["type"] == "일반"}
    catalog_file = survey/"catalog.tsv"
    if catalog_file.exists():
        exported = index(rows(catalog_file), "GUID")
        if inv.keys() != exported.keys() or any(exported[g]["경로"] != item["path"] or
                exported[g]["유형"] != item["type"] for g,item in inv.items()):
            raise ValueError("디스크·AssetDatabase 경로 또는 유형 불일치")
    elif sets != index(rows(survey/"sets.tsv"), "GUID").keys():
        raise ValueError("디스크·AssetDatabase GUID 불일치")
    if inv.keys() != links.keys():
        raise ValueError("디스크·참조표·AssetDatabase GUID 불일치")
    plan = survey/"plan.json"
    plans = index(json.loads(plan.read_text(encoding="utf-8-sig"))["entries"], "guid") if plan.exists() else {}
    cfg = {g: settings(inv[g], plans.get(g, {})) for g in sets}
    baseline = {}
    for g in sets:
        old = survey/"before"/(g+".asset")
        if old.exists():
            previous = settings({"path": str(old)}, {})
            baseline[g] = "동일" if old.read_bytes() == Path(inv[g]["path"]).read_bytes() else (
                "기존 설정 변경" if previous["slots"] else "보폭 추가" if cfg[g]["slots"] else "기타 변경")
    clips = {r["motionGuid"]: r["motionPath"] for r in rows(catalog/"inventory-clips.csv")}
    current = {g: current_clip(path, g) for g, path in clips.items()}
    fits = {(f["guid"], f["shape"], f["slot"], f["asset"]): f for f in rows(survey/"fits.tsv")}
    skeleton = defaultdict(dict)
    for bone in rows(survey/"bones.tsv"):
        skeleton[bone["prefab"], bone["actor"], bone["shape"]][bone["index"]] = bone
    # 무기표에서 키 자체가 아닌 개별 슬롯이 빠져도 NoWeapon에서 보폭을 읽는다.
    bare = {g: dict(p.split("=") for p in r["weaponSets"].split("|") if p).get("0")
            for g, r in inv.items() if r["type"] == "무기표"}
    resolved = defaultdict(set)
    for r in rows(catalog/"links-slots.csv"):
        if r["root"] in bare and r["viaNoWeapon"] == "1":
            resolved[r["root"], r["selected"]].update(r["slots"].split("|"))
    by_prefab, by_set, supplied, mapped = (defaultdict(list) for _ in range(4))
    for b in rows(survey/"bindings.tsv"):
        slot = b["slot"].removeprefix(BASE)
        g, m = b["set"], b["map"]
        source = bare[m] if m and slot in resolved[m, g] else g
        if b.get("pace") and source != b["pace"]:
            raise ValueError(f"셋 {g}의 {slot} 보폭 소유자 불일치 {source} / {b['pace']}")
        bones = skeleton[b["prefab"], b["actor"], b["shape"]]
        fit = fits.get((g, b["shape"], slot, b["asset"]))
        mode, speed, issues = verify_slot(cfg[source], slot, b, bones, fit)
        if (cfg[b["owner"]]["direct"].get(slot) != b["asset"]
                or b["complex"] == "False" and current.get(b["asset"]) !=
                (b["clip"], b["fileId"], float(b["rate"]))):
            mode, speed, fit = "", 0, None
            issues.add("측정 원본 불일치")
        r = dict(slot=slot, source=source, binding=b, fit=fit, mode=mode, speed=speed, issues=issues)
        by_prefab[b["prefab"]].append(r)
        by_set[source].append(r)
        supplied[b["owner"]].append(r)
        if m:
            mapped[m].append(r)
    progress = []
    for g, item in inv.items():
        c, link = cfg.get(g, {}), links[g]
        group = by_set[g]
        observed = group or mapped[g] or supplied[g]
        slots = c.get("slots", {})
        risks = set(c.get("issues", set()))
        for r in group:
            risks.update(r["issues"])
        unseen = slots.keys() - {r["slot"] for r in group}
        if unseen:
            risks.add("보폭 원본 미확인 " + join(unseen))
        rig_keys = c.get("rigs", {})
        matched = {(skeleton[b["prefab"], b["actor"], b["shape"]].get("0", {}).get("avatar"), r["slot"])
                   for r in group for b in [r["binding"]]}
        if rig_keys.keys() - matched:
            risks.add("아바타 측정 연결 미확인")
        plan_reason = plans.get(g, {}).get("reason", "")
        if not slots and plans.get(g, {}).get("enabled"):
            plan_reason = "미적용 · " + plan_reason
        verdict, reason = HOLD, plan_reason or link["status"]
        if "측정 원본 불일치" in risks:
            reason = "슬롯 또는 클립 변경 후 재측정 필요"
        elif g in bare:
            verdict, reason = NA, "무기표에서 슬롯별 보폭 소유자로 위임"
        elif slots and any(r["mode"] for r in group):
            verdict, reason = WAIT, "설정과 프리뷰 대조, 개별 플레이 확인 필요"
        elif slots:
            reason = "설정의 실행 경로·클립 미확인"
        elif not group and link["status"] in {"빌더 프리셋", "보조·기반 필드·하위"}:
            verdict, reason = NA, link["status"] + " 전용, 본체 재생 경로 없음"
        elif not group and supplied[g]:
            verdict, reason = NA, "모션만 공급, 보폭은 호출 셋 소유"
        elif not group:
            reason = link["status"] + " · 보폭 측정 경로 없음"
        pace, drift = observation(observed)
        progress.append(dict(GUID=g, 경로=item["path"], 분류=item["type"], 등록경로=item["databaseOwners"],
            연결=link["status"], 폴백=item["fallback"], 무기표=item["weaponSets"], 위임=link["delegatesTo"],
            프리팹표본=len({r["binding"]["prefab"] for r in observed}),
            표본체형=len({r["binding"]["shape"] for r in observed}),
            실측슬롯=coverage(observed), 전진원속도=pace, 전진원본추정최대변위mm=drift,
            원본주의=join(v for r in observed if r["fit"] for v in r["fit"]["issue"].split("|")),
            양발설정=join(r["slot"] for r in group if r["mode"] == "양발"),
            아바타별설정=len(rig_keys), 아바타별연결=len(rig_keys.keys() & matched),
            속도만=join(r["slot"] for r in group if r["mode"] == "속도"),
            기존IK=join(r["slot"] for r in group if r["mode"] == "IK"),
            설정="|".join(f"{k}={v['speed']:g}" for k, v in sorted(slots.items())),
            상한=c.get("maxStrideRate", ""), 보정거리=c.get("maxPlantCorrection", ""),
            추격제어=c.get("enabled", ""), 이전파일대조=baseline.get(g, ""), 계획=plan_reason, 변경=c.get("diff", ""),
            위험=join(risks), 판정=verdict, 근거=reason))
    override(progress, "GUID", "셋", overrides)
    report = index(progress, "GUID")
    primary = defaultdict(set)
    for b in rows(catalog/"links-bindings.csv"):
        if b["role"] in ("본체", "무기표"):
            for actor_id in b["ids"].split("|"):
                primary[actor_id].add(b["guid"])
    registered = []
    for key, a in db.items():
        player = a["type"] == "플레이어"
        prefabs = {r["prefab"] for r in actors if r["type"] == "교대 모델"} if player else {a["prefab"]}
        reachable = set(a["reachable"].split("|"))
        group = [r for p in prefabs for r in by_prefab[p] if r["source"] in reachable]
        sources = {r["source"] for r in group} or primary[key]
        risks = set()
        request = float(a["run"] or 0)*float(a["chaseMultiplier"] or 0)
        ratios, ceilings = [], []
        for r in group:
            risks.update(r["issues"])
            c = cfg[r["source"]]
            slot = r["slot"]
            if request and c["enabled"] and slot == ("Sprint" if c["fast"] else "Run"):
                # 런타임 LimitTravelSpeed와 같은 기준 다리 길이 보정. 공유 셋도 프리팹별로 다르다.
                size = (float(r["fit"]["leg"])/c["referenceLegLength"]
                        if r["fit"] and c["referenceLegLength"] else 1.)
                ceilings.append((c["sprint"] if c["fast"] else c["run"])*size*c["maxStrideRate"])
            if slot not in ("Walk", "Run", "Sprint") or not r["fit"]:
                continue
            pace = float(r["fit"]["speed"])
            if pace and (slot == "Run" or player):
                requested = float(a[slot.lower()] or 0) if player else request
                if requested:
                    ratios.append(requested / pace)
        ceiling = min(ceilings) if ceilings else None
        if ceiling and request > ceiling + .001:
            risks.add("추격 제한·공격 도달 확인")
        modes = join(r["mode"] for r in group)
        missing = join(report[g]["근거"] for g in sources if report[g]["판정"] == HOLD)
        verdict, reason = HOLD, missing or ("실측 연결 없음" if not group else "보폭 설정 없음")
        if "측정 원본 불일치" in risks:
            reason = "슬롯 또는 클립 변경 후 재측정 필요"
        elif modes:
            verdict, reason = WAIT, "배율·접지 실전 확인" if "양발" in modes else "속도 보정·접지 별도 확인"
            if missing:
                risks.add("일부 연결 보류")
        elif sources and all(report[g]["판정"] == NA for g in sources):
            verdict, reason = NA, join(report[g]["근거"] for g in sources)
        pace, drift = observation(group)
        rigs = [b for (p, _, _), legs in skeleton.items() if p in prefabs for b in legs.values()]
        registered.append(dict(ID=key, 이름=a["name"], 분류=a["type"], 프리팹=a["prefab"],
            교대모델수=len(prefabs) if player else "", 직접연결=a["direct"], 도달경로=a["reachable"],
            체형=join(b["shape"] for b in rigs), 리그=join("Humanoid" if b["human"] == "True" else "비휴머노이드" for b in rigs),
            스케일=join(b["scale"] for b in rigs), 루트적용=join(b["applyRoot"] for b in rigs),
            발본수=join(str(len([b for b in legs.values() if b["path"]])) for (p, _, _), legs in skeleton.items() if p in prefabs),
            보폭소유=join(sources), 공급=join(r["binding"]["owner"] for r in group),
            이전파일대조=join(baseline.get(g) for g in sources),
            실측슬롯=coverage(group), 전진원속도=pace, 전진원본추정최대변위mm=drift, 보정=modes,
            원본주의=join(v for r in group if r["fit"] for v in r["fit"]["issue"].split("|")),
            적용슬롯=join(r["slot"] for r in group if r["mode"]),
            미적용슬롯=join(r["slot"] for r in group if not r["mode"]),
            걷기=a["walk"], 달리기=a["run"], 질주=a["sprint"], 추격요청=round(request, 4) if a["chaseMultiplier"] else "",
            추격상한=round(ceiling, 4) if ceiling else "", 최대요청원속도비=round(max(ratios), 3) if ratios else "",
            위험=join(risks), 판정=verdict, 근거=reason))
    override(registered, "ID", "액터", overrides)
    if overrides:
        raise ValueError("확인되지 않은 대상 " + str(list(overrides)))
    totals = []
    for label, records in (("셋", progress), ("액터", registered)):
        for kind in ["전체"] + sorted({r["분류"] for r in records}):
            subset = [r for r in records if r["분류"] == kind or kind == "전체"]
            count = Counter(r["판정"] for r in subset)
            totals.append(dict(대상=label, 분류=kind, 전체=len(subset),
                설정있음=sum(bool(r.get("설정") or r.get("보정")) for r in subset),
                양발포함=sum(bool(r.get("양발설정")) or "양발" in r.get("보정", "") for r in subset),
                **{s: count[s] for s in STATES}))
        print(label, len(records), Counter(r["판정"] for r in records))
    args.out.mkdir(parents=True, exist_ok=True)
    save(args.out/"progress.csv", progress)
    save(args.out/"registered.csv", registered)
    save(args.out/"totals.csv", totals)


if __name__ == "__main__":
    main()
