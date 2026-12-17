"""inventory.py 실행 후 python -B Tools/Locomotion/links.py. 입력은 동일 시점의 조사표.

실측이 아닌 직렬화 해석이다. 무기표의 모든 키를 후보로 검사한다.
씬 배치, 저작 프리셋, 보조 Animator, 플레이어가 무시하는 기반 필드를 구분한다.
"""
import csv
import io
import re
import subprocess
from collections import Counter, defaultdict
from pathlib import Path

from inventory import OUT, GUID, REF, DB, field, ref, search


def table(suffix):
    with (OUT / ("inventory" + suffix + ".csv")).open(encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def save(suffix, rows):
    buf = io.StringIO()
    writer = csv.DictWriter(buf, rows[0].keys(), lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)
    path = OUT / ("links" + suffix + ".csv")
    data = buf.getvalue().encode("utf-8-sig")
    if not path.exists() or path.read_bytes() != data:
        path.write_bytes(data)


def pairs(text):
    return dict(pair.split("=", 1) for pair in text.split("|") if pair)


def join(values):
    return "|".join(sorted(set(values)))


def read(path):
    return Path(path).read_text(encoding="utf-8-sig")


def guid(path):
    return REF.search(read(path + ".meta"))[1]


def verify(actors):
    db = {}
    for path, _ in search("m_Script: .*guid: " + DB, "*.asset"):
        entries = read(path).split("_actors:", 1)[1]
        for item in re.findall(r"^  - (\{.+\})$", entries, re.M):
            key = REF.search(item)
            if not key or key[1] in db:
                raise ValueError((path, item))
            db[key[1]] = path
    ids = set()
    for row in actors:
        if row["database"] == "1":
            db.pop(guid(row["definition"]))
            key = field(read(row["definition"]), "actorId")
            if not key or key in ids or key != row["id"]:
                raise ValueError(row["definition"])
            ids.add(key)
    if db:
        raise ValueError(db)
    print("DB 고유 ID", len(ids), flush=True)


def bindings(path):
    data = read(path)
    subs = set(re.findall(r"_subAnimator: \{fileID: (-?\d+)", data))
    roots = set()
    for transform in data.split("--- !u!4 &")[1:]:
        block = transform.partition("\n--- !u!")[0]
        obj = re.search(r"m_GameObject: \{fileID: (-?\d+)", block)
        if obj and "m_Father: {fileID: 0}" in block:
            roots.add(obj[1])
    objects = dict(re.findall(r"^--- !u!1 &(-?\d+)\nGameObject:\n(?:  [^\n]*\n)*?  m_Name: (.*)", data, re.M))
    for part in data.split("--- !u!114 &")[1:]:
        block = part.partition("\n--- !u!")[0]
        if "_motionSet:" not in block and "_playerActorAnimationMotionSet:" not in block:
            continue
        obj = re.search(r"m_GameObject: \{fileID: (-?\d+)", block)
        name = objects.get(obj[1], "") if obj else ""
        sub = block.splitlines()[0] in subs
        player = "_playerActorAnimationMotionSet:" in block
        if player:
            yield ref(block, "_playerActorAnimationMotionSet"), "무기표", name
        child = roots and obj and obj[1] not in roots
        role = "보조" if sub else "기반필드" if player else "하위 오브젝트" if child else "본체"
        yield ref(block, "_motionSet"), role, name


def inspect_sources(sets):
    # 프리셋의 원본 모델이 다른 경로로 스폰되는지, GUID·주소로 쓰이는지 역추적한다.
    presets = {}
    for key, row in sets.items():
        for path in row["references"].split("|"):
            if not path.endswith(".asset"):
                continue
            src = read(path)
            if ref(src, "ExternalMotionSet") == key and ref(src, "ExternalModelPrefab"):
                presets[key] = (path, ref(src, "ExternalModelPrefab"))
    ids = set(sets) | {m for _, m in presets.values()}
    ids.update(guid(p) for p, _ in presets.values())
    sources = defaultdict(set)
    for path, line in search("|".join(sorted(ids)), "*.asset", "*.unity", "*.prefab",
                             "*.prefab.meta", "*.cs", "*.json", "*.playable"):
        for k in re.findall(GUID, line):
            if k in ids:
                sources[k].add(path)
    code = defaultdict(set)
    files = subprocess.check_output(["rg", "--files", "--hidden", "--no-ignore", "-g", "*.cs",
                                     "--path-separator", "/", "Assets/02.Scripts"]).decode().splitlines()
    names = defaultdict(set)
    for key, row in sets.items():
        names[Path(row["path"]).stem].add(key)
    pattern = re.compile(r'(?<!\w)(' + "|".join(map(re.escape, names)) + r')(?:\.asset)?(?!\w)')
    for path in files:
        for name in set(pattern.findall(read(path))):
            for k in names[name]:
                code[k].add(path)
    return presets, sources, code


def main():
    sets = {r["guid"]: r for r in table("")}
    actors = table("-actors")
    verify(actors)
    presets, sources, code = inspect_sources(sets)
    slots = {g: pairs(r["slots"]) for g, r in sets.items()}
    weapons = {g: pairs(r["weaponSets"]) if r["type"] == "무기표" else {} for g, r in sets.items()}
    fallback = {g: r["fallback"] for g, r in sets.items()}
    contexts = defaultdict(set)
    for a in actors:
        if a["database"] == "1" or a["type"] == "교대 모델":
            for path in [a["prefab"]] + a["inherited"].split("|"):
                if path:
                    contexts[path].add(a["id"])
    direct = defaultdict(set)
    sides = defaultdict(set)
    objects = []
    for path in sorted(contexts):
        for g, role, name in bindings(path):
            if not g:
                continue
            if g not in sets:
                raise ValueError((path, g))
            (direct if role in ("본체", "무기표") else sides)[g].update(contexts[path])
            objects.append(dict(guid=g, role=role, object=name, prefab=path, ids=join(contexts[path])))

    def chain(g):
        # ActorAnimationMotionSet.GetMotionSetAsset는 깊이 0~8까지 검사한다.
        seq = []
        while g and len(seq) <= 8:
            if g in seq:
                raise ValueError("순환 " + g)
            seq.append(g)
            g = fallback[g]
        return seq

    resolved = defaultdict(set)
    available = defaultdict(set)
    forwarding = defaultdict(set)
    paths = []
    keys = sorted({k for d in slots.values() for k in d} | {"Walk", "Run", "Sprint"})
    for root in sorted(sets):
        for weapon, selected in (weapons[root] or {"": root}).items():
            primary = chain(selected)
            secondary = chain(weapons[root].get("0")) if weapon and weapon != "0" else []
            providers = defaultdict(list)
            for slot in keys:
                owner = next((g for g in primary + secondary if slot in slots[g]), "")
                if not owner:
                    continue
                providers[owner].append(slot)
                if direct[root]:
                    available[owner].add(slot)
                    resolved[owner].update(direct[root])
            for owner, provided in providers.items():
                if direct[root]:
                    seq = primary if owner in primary else primary + secondary
                    for before in seq[:seq.index(owner)]:
                        forwarding[before].add(owner)
                paths.append(dict(root=root, ids=join(direct[root]), weapon=weapon, selected=selected,
                    fallback="|".join(primary[1:]), noWeapon="|".join(secondary),
                    provider=owner, viaNoWeapon=int(owner not in primary), slots=join(provided)))

    result = []
    for key, row in sets.items():
        preset, model = presets.get(key, ("", ""))
        refs = sources[key]
        candidates = [r for r in refs if r.endswith((".unity", ".prefab"))]
        if direct[key]:
            kind = "본체 직접"
        elif resolved[key]:
            kind = "무기표·폴백 공급"
        elif forwarding[key]:
            kind = "슬롯 위임"
        elif sides[key]:
            kind = "보조·기반 필드·하위"
        elif int(row["databaseOwners"]):
            kind = "간접 참조·이동 공급 미확인"
        elif preset:
            kind = "빌더 프리셋"
        elif candidates:
            kind = "DB 밖 프리팹·씬"
        elif refs:
            kind = "DB 밖 간접 참조"
        elif code[key]:
            kind = "코드 문자열 후보만"
        else:
            kind = "사용 근거 없음"
        result.append(dict(guid=key, path=row["path"], status=kind, body=join(direct[key]),
            suppliedTo=join(resolved[key]), suppliedSlots=join(available[key]),
            delegatesTo=join(forwarding[key]), auxiliary=join(sides[key]),
            preset=preset, presetReferences=join(sources[guid(preset)]) if preset else "",
            modelGuid=model, modelReferences=join(sources[model]), references=join(refs),
            codeCandidates=join(code[key])))
    print(Counter(r["status"] for r in result))
    save("", result)
    save("-bindings", objects)
    save("-slots", paths)


if __name__ == "__main__":
    main()
