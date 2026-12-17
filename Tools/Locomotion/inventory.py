"""프로젝트 루트에서 python Tools/Locomotion/inventory.py 실행. Python 3.9+, rg 필요.

Git 무시 파일 포함 Unity 텍스트 직렬화의 직접 참조를 추적한다. 동적 교체,
프리팹 오버라이드의 최종값 및 실행 여부는 Unity 결과와 대조해야 한다.
"""
import csv
import io
import json
import re
import subprocess
from collections import Counter, defaultdict
from pathlib import Path

OUT = Path("docs/work-status/evidence/locomotion")
GUID = r"([0-9a-f]{32})"
REF = re.compile("guid: " + GUID)
SET = "4c61bf11921341aca44d36d106ffae16"
PLAYER = "be592edd0ab34c119345129b1cc49c1d"
ACTOR = "938c75d2325d197469d3e708cad85fec"
CHAR = "940d6c5352deee74f972326a1b044f7e"
PET = "6dc1448bd3ef6304e92f80a591b2397c"
DB = "bbda9b4748068704abb1ac6d2d195e71"


def search(pattern, *globs):
    args = ["rg", "--no-ignore", "--hidden", "--no-config", "--no-heading",
            "--no-line-number", "--color=never", "--path-separator", "/"]
    for glob in globs:
        args.extend(["-g", glob])
    result = subprocess.run(args + [pattern, "Assets"], stdout=subprocess.PIPE)
    result.check_returncode()
    for line in result.stdout.decode().splitlines():
        yield line.split(":", 1)


def field(data, key):
    m = re.search(r"^ +" + re.escape(key) + r":[ \t]*(.*)$", data, re.M)
    value = m[1].strip() if m else ""
    if value.startswith('"') and value.endswith('"'):
        return json.loads(value)
    return value


def ref(data, key):
    m = REF.search(field(data, key))
    return m[1] if m else ""


def export(name, rows):
    buf = io.StringIO()
    writer = csv.DictWriter(buf, fieldnames=rows[0].keys(), lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    path = OUT / ("inventory" + name + ".csv")
    payload = buf.getvalue().encode("utf-8-sig")
    if not path.exists() or path.read_bytes() != payload:
        path.write_bytes(payload)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    paths = {}
    for path, line in search("^guid: " + GUID, "*.asset.meta", "*.prefab.meta"):
        guid = line.split()[1]
        if guid in paths:
            raise ValueError((guid, path, paths[guid]))
        paths[guid] = path[:-5]
    by_path = {v: k for k, v in paths.items()}

    def read(guid):
        return Path(paths[guid]).read_text(encoding="utf-8-sig") if guid in paths else ""

    defs = defaultdict(dict)
    scripts = "|".join([SET, PLAYER, ACTOR, CHAR, PET, DB])
    for path, line in sorted(search("m_Script: .*guid: (" + scripts + ")", "*.asset")):
        guid = by_path[path]
        defs[REF.search(line)[1]][guid] = read(guid)
    sets = {**defs[SET], **defs[PLAYER]}
    registered = {g for db in defs[DB].values() for g in REF.findall(db.split("_actors:", 1)[1])}
    print("일반/무기표/정의/DB/캐릭터", len(defs[SET]), len(defs[PLAYER]),
          len(defs[ACTOR]), len(registered), len(defs[CHAR]), flush=True)
    if registered - defs[ACTOR].keys():
        raise ValueError("DB 미확인 " + str(registered - defs[ACTOR].keys()))
    addresses = {}
    for group in Path("Assets/AddressableAssetsData/AssetGroups").glob("*.asset"):
        addresses.update({a: g for g, a in re.findall(
            "m_GUID: " + GUID + r"\s+m_Address: (.+)", group.read_text(encoding="utf-8-sig"))})
    sources = defaultdict(set)
    links = defaultdict(set)
    for path, line in search("guid: (" + "|".join(sets) + ")", "*.prefab", "*.asset", "*.unity"):
        for g in REF.findall(line):
            if g in sets:
                sources[g].add(path)
                links[path].add(g)

    def reachable(roots):
        found = set()
        stack = list(roots)
        while stack:
            g = stack.pop()
            if g not in found:
                found.add(g)
                stack.extend(links[paths[g]])
        return sorted(found)

    def inherit(prefab):
        chain = []
        while prefab in paths and prefab not in chain:
            chain.append(prefab)
            model = read(prefab)
            if "m_TransformParent: {fileID: 0}" not in model:
                break
            parent = re.findall(r"m_SourcePrefab: .*guid: " + GUID, model)
            if len(parent) != 1:
                break
            prefab = parent[0]
        return chain

    owners = defaultdict(set)
    db_owners = defaultdict(set)
    actors = []
    party = Path("Assets/10.Datas/Party/PartyConfig.asset").read_text(encoding="utf-8-sig")
    companion = party.split("  companions:", 1)[1].split("  maxBattleSize:", 1)[0]
    models = [addresses.get(field(d, "modelAddress")) for d in defs[CHAR].values()]
    pets = {ref(p, "actor"): read(ref(p, "followProfile")) for p in defs[PET].values()}
    for g, data in {**defs[ACTOR], **defs[CHAR]}.items():
        addr = field(data, "modelAddress")
        prefab = addresses.get(addr) if g in defs[CHAR] else ref(data, "prefab")
        path = paths.get(prefab, "")
        chain = inherit(prefab)
        model = "\n".join(read(p) for p in chain)
        def speed(key):
            override = re.search("propertyPath: " + key + r"\s+value: (.+)", model)
            return override[1] if override else field(model, key)
        profile = read(ref(data, "monsterProfile"))
        behavior = read(ref(profile or data, "behaviorData"))
        grade = field(profile or data, "grade")
        kind = {1: "플레이어", 2: {"0": "일반", "1": "엘리트", "2": "보스",
                "3": "약체"}.get(grade, "몬스터"), 8: "NPC", 64: "펫",
                128: "동료"}.get(int(field(data, "actorType") or "0") & ~(16 | 32),
                                "교대 모델" if addr else "기타")
        key = field(data, "actorId") or addr
        roots = sorted(links[path])
        candidates = chain + (models if kind == "플레이어" else [])
        all_sets = reachable(s for p in candidates if p in paths for s in links[paths[p]])
        for s in all_sets:
            owners[s].add(key)
            if g in registered:
                db_owners[s].add(key)
        actors.append(dict(id=key, name=field(data, "displayName") or field(data, "m_Name"),
            type=kind, database=int(g in registered), definition=paths[g], prefab=path,
            prefabGuid=prefab, character=field(data, "characterType"), weapon=field(data, "defaultWeaponType"),
            inherited="|".join(paths[p] for p in chain[1:]), rootMotion=speed("m_ApplyRootMotion"),
            walk=field(pets.get(g, ""), "walkSpeed") or speed("MaxWalkMoveSpeed"),
            run=field(pets.get(g, ""), "runSpeed") or speed("MaxRunMoveSpeed"),
            sprint=speed("MaxSprintMoveSpeed"), chaseMultiplier=field(behavior, "chaseSpeedMultiplier"),
            companionWalk=field(companion, "walkSpeed") if addr else "",
            companionRun=field(companion, "runSpeed") if addr else "",
            direct="|".join(roots), reachable="|".join(all_sets)))
    print(Counter((r["type"], bool(r["reachable"])) for r in actors if r["database"]))
    export("-actors", actors)
    rows, clips = [], []
    for g, data in sets.items():
        # 일반 셋의 구형 정수 키는 무기표가 아니라 개별 모션을 가리킨다.
        weapons = re.findall(r"- Key: (\d+)\s+Value: .*guid: " + GUID, data) if g in defs[PLAYER] else []
        slots = dict(re.findall(r"_tagName: Motion\.Locomotion\.(\S+)\s+Value: .*guid: " + GUID, data))
        for name in ("Run", "Sprint"):
            override = ref(data, name.lower()+"Override")
            if override:
                slots[name] = override
        slots = list(slots.items())
        for slot, motion in slots:
            source = read(motion)
            segments = source.split("motionClip: ")[1:]
            for index, segment in enumerate(segments or [""]):
                clip = segment.partition("}")[0]
                clip_guid = REF.search(clip)
                file_id = re.search(r"fileID: (-?\d+)", clip)
                embedded = file_id and re.search(r"^--- !u!74 &" + file_id[1] + r"\b", source, re.M)
                clips.append(dict(setGuid=g, slot=slot, motionGuid=motion,
                    motionPath=paths.get(motion, ""), segment=index,
                    clipGuid=clip_guid[1] if clip_guid else (motion if embedded else ""),
                    fileId=file_id[1] if file_id else "",
                    playbackSpeed=field(segment, "playbackSpeed"), start=field(segment, "clipStartTime"),
                    end=field(segment, "clipEndTime")))
        rows.append(dict(guid=g, path=paths[g], type="무기표" if g in defs[PLAYER] else "일반",
            fallback=ref(data, "fallbackMotionSet"), weaponSets="|".join(k+"="+v for k,v in weapons),
            slots="|".join(k+"="+v for k,v in slots), owners=len(owners[g]),
            databaseOwners=len(db_owners[g]), actorIds="|".join(sorted(owners[g])),
            references="|".join(sorted(sources[g])),
            **{k: field(data, k) for k in ["faceTravel", "maxStrideRate", "gaitThresholds",
                "strideAcceleration", "strideBraking", "leftToePath", "rightToePath", "maxPlantCorrection",
                "sprintSpeed", "sprintThresholds"]},
            strides="|".join(re.findall(r"^    (?:speed|stance): (.*)$", data, re.M))))
    export("", rows)
    export("-clips", clips)
    print("소유자 확인", sum(bool(v) for v in owners.values()), "DB 소유", sum(bool(v) for v in db_owners.values()),
          "직접 참조 없음", sum(not sources[g] for g in sets), "클립 행", len(clips))


if __name__ == "__main__":
    main()
