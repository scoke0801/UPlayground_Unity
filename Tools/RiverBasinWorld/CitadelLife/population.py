"""RiverBasin4km에 저장된 NPC와 일과를 대조한다. Python 3.10+, 외부 의존성 없음."""
from collections import Counter
from pathlib import Path
from html import escape
import math
import csv
import re
import json


ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "Assets"
OUT = ROOT / "docs/work-status/evidence/citadel/population.html"
SCENE, = (ASSETS / "WorldBuilder/Worlds").glob("*/Preview/RiverBasin4km.unity")


def read(path):
    return path.read_text(encoding="utf-8-sig")


def field(doc, key):
    match = re.search(r"^  " + key + r": *(.*)$", doc, re.M)
    val = match[1] if match else ""
    return json.loads(val.replace("\\x", "\\u00")) if val.startswith('"') and val.endswith('"') else val


def ref(doc, key):
    return re.search(r"fileID: (-?\d+)", field(doc, key))[1]


def guid(raw):
    match = re.search(r"guid: (\w+)", raw)
    return match[1] if match else ""


def assets(folder, ext):
    return {guid(read(p)): p.with_suffix("") for p in (ASSETS / folder).rglob(f"*.{ext}.meta")}


def xyz(doc, key):
    return tuple(float(s) for s in re.findall(r"[xyz]: ([^,}]+)", field(doc, key)))


def world(parent, pos):
    while parent != "0":
        tr = docs[parent]
        assert xyz(tr, "m_LocalScale") == (1, 1, 1), tr
        rx, ry, rz, rw = map(float, re.findall(r"[xyzw]: ([^,}]+)", field(tr, "m_LocalRotation")))
        assert rx == rz == 0, tr
        x, y, z = pos
        c, s = 1-2*ry*ry, 2*rw*ry
        pos = (x*c+z*s, y, z*c-x*s)
        pos = tuple(a+b for a, b in zip(pos, xyz(tr, "m_LocalPosition"), strict=True))
        parent = ref(tr, "m_Father")
    return pos


def location(p):
    return " / ".join(f"{v:.2f}" for v in p)


def clock(m):
    return f"{m//60:02}:{m%60:02}"


docs = {}
for block in read(SCENE).split("\n--- !u!")[1:]:
    line, doc = block.split("\n", 1)
    key = line.split("&")[1].split()[0]
    docs[key] = doc
transforms = {ref(d, "m_GameObject"): k for k, d in docs.items()
              if d.startswith("Transform:\n") and "m_GameObject:" in d}
points = {k: d for k, d in docs.items() if "LivingWorld.NpcWorkPoint\n" in d}
routines = {ref(docs[ref(d, "_actor")], "m_PrefabInstance"): d
            for d in docs.values() if "LivingWorld.NpcRoutine\n" in d}
prefabs = assets("03.Prefabs/Characters", "prefab")
prefabs.update(assets("10.Datas/World/ScenarioMaps/LakeOfLifeScenario/RedTree/R05", "prefab"))
motions = assets("10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc", "asset")
motions.update(assets("10.Datas/NpcLife/ResidentMotions", "asset"))
data = {}
for directory in ("Actor/Npc", "World/WorldCities/StonegateCitadel/Residents", "Dialogue/RiverBasinOpening"):
    data.update(assets("10.Datas/" + directory, "asset"))
npcs = {}
for key, doc in docs.items():
    if not doc.startswith("PrefabInstance:\n"):
        continue
    prefab = prefabs.get(guid(field(doc, "m_SourcePrefab")))
    if not prefab:
        continue
    source = read(prefab)
    if "UPlayGround.NpcActor\n" not in source and "propertyPath: _actorId\n" not in doc:
        continue
    root = re.search(r"--- !u!4 &(-?\d+)\nTransform:\n(?:(?!\n---).)*?m_Father: \{fileID: 0\}", source, re.S)
    if root:
        root = root[1]
    else:
        base, = set(re.findall(r"target: \{fileID: (-?\d+),.*\n      propertyPath: m_LocalPosition.x", source))
        root = str(int(base) ^ int(re.search(r"--- !u!1001 &(\d+)", source)[1]))
    mods = dict(re.findall(r"target: \{fileID: " + root + r",.*\n      propertyPath: (\S+)\n      value: (.*)", doc))
    parent = re.search(r"m_TransformParent: \{fileID: (\d+)", doc)[1]
    pos = world(parent, tuple(float(mods["m_LocalPosition." + c]) for c in "xyz"))
    overrides = dict(re.findall(r"propertyPath: (\S+)\n      value: (.*)", doc))
    npc = overrides.get("_actorId", field(source, "_actorId"))
    routine = routines.get(key, "")
    override = re.search(r"propertyPath: _data\n.*\n(.*)", doc)
    asset = data.get(guid(override[1] if override else field(source, "_data")))
    name = field(read(asset), "actorName") if asset else "미확인"
    kcc = " / ".join(field(source, c) or "?" for c in ("CapsuleRadius", "CapsuleHeight"))
    npcs[key] = (npc, prefab, pos, routine, name, kcc)

assert routines.keys() <= npcs.keys()
assert len(routines) == sum("LivingWorld.NpcRoutine\n" in d for d in docs.values())
assert len(points) == len({field(d, "_pointId") for d in points.values()})
jobs = {
    "Jail":"감옥 경비", "Barracks":"병영 경비", "WatchGarden":"지휘 정자 경비",
    "WashCourt":"세탁 담당", "Stable":"마구간 관리", "CourtHomes":"공동주택 주민",
    "MarketArcade":"장터 회랑 진열", "Bakehouse":"제빵 담당", "TeaGarden":"차 정자 접객",
    "WorkShed":"수레 수리", "GateWest":"남문 서측 경비", "GateEast":"남문 동측 경비",
    "CargoWorker":"남문 짐꾼", "Buyer":"남문 구매자"
}
sites = {}
for key, doc in points.items():
    tr = transforms[ref(doc, "m_GameObject")]
    pos = world(tr, (0, 0, 0))
    point = field(doc, "_pointId")
    motion = motions.get(guid(field(doc, "_motion")))
    flags = [label for k, label in (("_alignment", "정렬"), ("_heldPropPrefab", "손 소품"),
                                    ("_sceneProp", "현장 소품")) if ref(doc, k) != "0"]
    sheltered = field(doc, "_isSheltered") == "1"
    sites[key] = (point, pos, motion.stem if motion else "미확인", flags, sheltered)
    if not motion:
        print("모션 미확인", point, field(doc, "_motion"))

index = {p[0]: p for p in sites.values()}
errors = {}
if OUT.with_name("district-residents.csv").is_file():
    with OUT.with_name("district-residents.csv").open(encoding="utf-8-sig") as f:
        errors = {row["작업점"]: math.dist(index[row["작업점"]][1], tuple(float(row[c]) for c in "XYZ"))
                  for row in csv.DictReader(f)}
    print("기존 자료와 좌표 차이", {k:v for k,v in errors.items() if v > 0.002})


def region(title, anchor, residents):
    rows = []
    assigned = []
    for npc, prefab, pos, routine, name, kcc in residents:
        key = field(docs[ref(routine, "m_GameObject")], "m_Name") if routine else ""
        role = jobs.get(key, key.split(" · ")[-1]) if key else ("잡화상" if name == "하루" else name)
        ready = field(routine, "_isPlacementReady") == "1" and field(routine, "m_Enabled") == "1"
        periods = [int(field(routine, "_" + s + "Minute")) for s in ("prepare", "work", "rest", "night")] if routine else []
        refs = re.findall(r"^  (?:- |  )point: \{fileID: (\d+)\}", routine, re.M)
        assert not routine or len(refs) >= 2, routine
        assigned.extend(refs)
        rows.append((not ready, role, npc, name, prefab, pos, periods, refs, key, kcc))
    rows.sort()
    assert len({r[2] for r in rows}) == len(rows)
    active = [r for r in rows if not r[0]]
    active_sites = {k for r in active for k in r[7]}
    sheltered = sum(sites[k][4] for k in active_sites)
    props = sum(any("소품" in label for label in sites[k][3]) for k in active_sites)
    aligned = sum("정렬" in sites[k][3] for k in active_sites)
    rest_sheltered = sum(sites[r[7][-1]][4] for r in active)
    role_count = Counter("경비" if "경비" in r[1] else r[1] for r in rows)
    roles = " · ".join(f"{escape(role)} {count}명" for role, count in role_count.most_common())
    rest_count = Counter(sites[r[7][-1]][2] for r in active)
    rests = " · ".join(f"{escape(motion)} {count}명" for motion, count in rest_count.most_common())
    print(title, len(rows), len(active), len(assigned), sheltered, props, aligned)
    table = []
    point_table = []
    coords = [r[5] for r in rows] + [sites[k][1] for k in assigned]
    west = math.floor(min(p[0] for p in coords)/25)*25
    north = math.ceil(max(p[2] for p in coords)/25)*25
    width = math.ceil((max(p[0] for p in coords)-west)/25)*25
    height = math.ceil((north-min(p[2] for p in coords))/25)*25
    scale = 760/max(width, height)
    markers, labels = [], []
    for i,(off, role, npc, name, prefab, pos, periods, refs, key, kcc) in enumerate(rows, 1):
        rid = f"{anchor}-{i}"
        status = "보류" if off and refs else "별도 역할" if off else "일과"
        color = "#92756a" if off and refs else "#b36418" if off else "#136457"
        x, y = (pos[0]-west)*scale, (north-pos[2])*scale
        for k in refs:
            point, p, motion, flags, shelter = sites[k]
            markers.append(f'<circle cx="{(p[0]-west)*scale:.1f}" cy="{(north-p[2])*scale:.1f}" r="3" fill="#639d95"><title>{escape(point)}</title></circle>')
            props_text = " · ".join(flags) or "—"
            point_table.append(f'<tr><td><a href="#{rid}">{i:02}</a></td><td>{escape(point)}</td><td>{location(p)}</td><td>{escape(motion)}</td><td>{props_text}</td><td>{"예" if shelter else "—"}</td></tr>')
        # 숫자가 겹치는 생활권에서만 기호를 옮기고 원래 위치를 선으로 연결한다.
        lx, ly = next((x+rad*math.cos(a), y+rad*math.sin(a)) for rad in range(14, 120, 9)
                      for a in [j*math.pi/6 for j in range(12)]
                      if all(math.hypot(x+rad*math.cos(a)-cx,y+rad*math.sin(a)-cy) >= 26 for cx,cy in labels))
        labels.append((lx, ly))
        markers.append(f'''<a href="#{rid}"><title>{i} {escape(role)} · {escape(npc)}</title>
        <path d="M{x:.2f} {y:.2f}L{lx:.2f} {ly:.2f}" stroke="{color}"/>
        <circle cx="{x:.2f}" cy="{y:.2f}" r="4" fill="{color}"/>
        <circle cx="{lx:.2f}" cy="{ly:.2f}" r="11" fill="{color}"/>
        <text x="{lx:.2f}" y="{ly+4:.2f}" fill="white" text-anchor="middle">{i:02}</text></a>''')
        times = " · ".join(map(clock, periods)) or "—"
        link = "../../../../" + prefab.relative_to(ROOT).as_posix()
        table.append(f'''<tr id="{rid}"><td>{i:02}</td><td>{escape(role)}<small>{escape(key)}</small></td>
        <td>{escape(name)} · <a href="{escape(link)}">{escape(npc)}</a><small>{escape(prefab.stem) if npc != prefab.stem else ""}</small></td>
        <td>{location(pos)}<small>반경 / 높이 {escape(kcc)}</small></td>
        <td style="color:{color}">{status}<small>{times}</small></td></tr>''')
    ticks = []
    for ix in range(0, width+1, 25):
        ticks.append(f'<text x="{ix*scale}" y="-36" text-anchor="middle">{west+ix}</text>')
    for iz in range(0, height+1, 25):
        ticks.append(f'<text x="-32" y="{iz*scale+4}" text-anchor="end">{north-iz}</text>')
    counts = []
    for hour in range(0,24,2):
        phases = Counter(sum(m <= hour*60 for m in r[6]) % 4 for r in active)
        counts.append(f'<tr><td>{hour:02}시</td>' + "".join(f'<td>{phases[j]}</td>' for j in (1,2,3,0)) + "</tr>")
    return f'''<section id="{anchor}"><h2>{title}</h2>
    <p><strong>{len(rows)}명</strong> 배치 · 일과 준비 {len(active)}명 · 보류 {sum(bool(r[7]) and r[0] for r in rows)}명 · 별도 역할 {sum(not r[7] for r in rows)}명</p>
    <p>{roles}</p>
    <p>작업·휴식점 {len(set(assigned))}곳 중 준비된 일과에 연결한 곳은 {len(active_sites)}곳이다. 이 중 대피 가능 {sheltered}곳, 자세 정렬 데이터 {aligned}곳, 손 또는 현장 소품 직접 연결 {props}곳이다. 모션 이벤트와 운반 중 소품은 이 집계에서 제외했다.</p>
    <p>자기 휴식점에 대피할 수 있도록 등록한 일과는 {rest_sheltered}개다. 준비된 일과별 휴식 모션은 다음과 같다.</p><p>{rests}</p>
    <div class="pair"><div><h3>배치 좌표와 작업점</h3>
    <svg viewBox="-85 -55 {width*scale+135} {height*scale+110}" role="img" aria-label="{title} 주민 위치">
    <defs><pattern id="grid-{anchor}" patternUnits="userSpaceOnUse" width="{25*scale}" height="{25*scale}"><path d="M0 {25*scale} V0 H{25*scale}" fill="none" stroke="#aac8c2"/></pattern></defs>
    <rect width="{width*scale}" height="{height*scale}" fill="url(#grid-{anchor})" stroke="#aac8c2"/>
    {"".join(ticks+markers)}</svg>
    <p>가로 X · 세로 Z · 격자 25m. 작은 점은 작업점, 번호는 주민 표로 연결된다. 초록은 일과, 갈색은 보류, 주황은 별도 역할이다.</p></div>
    <div><h3>등록 시간표별 인원</h3>
    <table><thead><tr><th>시각</th><th>준비</th><th>근무</th><th>휴식</th><th>야간</th></tr></thead><tbody>{"".join(counts)}</tbody></table>
    <p>준비된 일과의 기준 시각만 계산했다. 근무 중 식사, 위험, 비, 퀘스트, 스트리밍에 따른 변화와 실제 가시 인원은 플레이에서 확인해야 한다.</p></div></div>
    <h3>주민과 시설</h3>
    <div class="scroll"><table><thead><tr><th>번호</th><th>역할과 일과</th><th>표시 이름 · ID와 외형 원본</th><th>X / Y / Z (m) · 프리팹 KCC</th><th>준비 · 근무 · 휴식 · 야간</th></tr></thead><tbody>{"".join(table)}</tbody></table></div>
    <details><summary>작업점과 모션 {len(assigned)}개 펼치기</summary><div class="scroll"><table><thead><tr><th>번호</th><th>작업점 ID</th><th>X / Y / Z (m)</th><th>모션</th><th>연결</th><th>대피</th></tr></thead><tbody>{"".join(point_table)}</tbody></table></div></details></section>'''


citadel = [r for r in npcs.values() if abs(r[2][0]-2390)<=310 and abs(r[2][2]-1815)<=255]
lake = [
    r for r in npcs.values() if (r[3] and field(docs[ref(r[3], "m_GameObject")], "m_Name").startswith("lake_")) or r[4] == "마을 경비병"]
assert sum(bool(r[3]) for r in citadel+lake) == len(routines)
assert set(points) == {k for d in routines.values() for k in re.findall(r"^  (?:- |  )point: \{fileID: (\d+)\}", d, re.M)}
html = '''<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>중앙 성채와 호수마을 주민 지도</title><style>
body{margin:auto;padding:3vw;max-width:1320px;color:#18352f;background:#f6f8f4;font:16px/1.65 "Malgun Gothic",sans-serif}
h1,h2,h3{line-height:1.25}h1{font-size:clamp(2rem,4vw,4rem)}h2{font-size:2rem}section{margin:3em 0;border-top:2px solid #136457}
table{width:100%;border-collapse:collapse;background:white;white-space:nowrap;font-size:14px;font-variant-numeric:tabular-nums}
th,td{text-align:left;padding:.65rem;border-bottom:1px solid #dee7e0}th{background:#173d36;color:white}
small{display:block;color:#536760;font-size:13px}a{color:#116654}tr:target,tr:hover{background:#ffedbd}
.pair{display:grid;grid-template-columns:2fr 1fr;gap:2em}svg{width:100%;background:#eef5ef;font-size:13px}
.scroll{overflow:auto}summary{padding:1rem;cursor:pointer;background:#ddebe4;margin-top:1em;font-weight:bold}
@media(max-width:900px){.pair{display:block}}@media print{table,small{font-size:9px}td,th{padding:2px}.scroll{overflow:visible}}
</style><body><nav><a href="index.html">성채 제작 기록</a>　<a href="#citadel">중앙 성채</a>　<a href="#lake">호수마을</a></nav>
<h1>누가 어디에서 일하는가</h1>
<p>RiverBasin4km 저장 씬 · 자동 조사. 주민 프리팹과 씬의 변경값, 일과가 참조하는 작업점과 모션을 연결했다. 각 위치는 편집 시점의 월드 좌표다. 역할은 시설과 일과명에서 읽었고 외형은 원본 프리팹에 연결했다. 외형의 시각적 차이와 런타임 충돌 크기는 미검증이다.</p>
<p>성채는 배치 설계의 620 × 510m 영역, 호수마을은 나루와 장터의 일과 및 북서 출구 경비를 집계했다. 시작 연출 동행자 라온과 아린은 제외했다. 주거 계약과 침상 배정은 확인되지 않아 야간 휴식점을 거주지로 세지 않았다.</p>'''
html += region("중앙 성채", "citadel", citadel)
comparison = (f"기존 시설 주민 배치표의 {len(errors)}점과 현재 좌표를 비교했다. 최대 차이는 {max(errors.values()):.4f}m다."
              if errors else "기존 배치표가 없어 좌표 비교는 생략했다.")
html += f'''<p>{comparison} 감옥의 세 점이 모두 같은 대기 모션이고, 세탁은 화물용 동작을 참조한다. 대장간과 농가에는 전용 일과가 없다.</p>'''
html += region("호수마을", "lake", lake)
html += '''<p>촌장과 어부의 원래 역할은 일과 보류 중에도 유지한다. 촌장과 다른 지역의 마루가 Npc_Yeonmok을 공유하므로 저장 복원 시 배치 식별자를 함께 확인해야 한다.</p>
<footer><a href="../../../../Tools/RiverBasinWorld/CitadelLife/population.py">재생성 스크립트</a> · <a href="living.html">기존 생활 시설 검증</a></footer></body></html>'''
for link in re.findall(r'href="([^"]+)"', html):
    if link.startswith("#"):
        assert html.count(f'id="{link[1:]}"') == 1, link
    else:
        assert (OUT.parent / link).is_file(), link
assert html.count("<tbody>") == html.count("</tbody>") == 6
assert html.count("<tr") == html.count("</tr>")
assert html.count("<td") == html.count("</td>")
OUT.write_text(html, encoding="utf-8")
