"""분석 원본과 현재 에셋을 대조하여 툴 런처의 선택 적용용 계획을 만든다. 에셋 자체는 쓰지 않는다."""
import csv
import hashlib
import json
import math
import statistics as stats
from collections import Counter, defaultdict
from pathlib import Path
from curves import BASE, DATA, read, samples, axis, save

def player_rate(walk, run, sprint):
    """실측한 앞걸음만 사용하고, 약입력에서 걷기 상한 때문에 달리기가 너무 일찍 나오지 않게 한다."""
    demand = max(6.5 / run if run else 0, 10 / sprint if sprint > run else 0)
    if 0 < walk < run:
        # PlayerGroundMoveState.ShouldWalk와 같은 전환 속도 sqrt(walk * run)를 걷기 배율로 환산한다.
        demand = max(demand, math.sqrt(run / walk))
    if not demand:
        if not walk:
            return 0.
        demand = 3 / walk
    return round(max(1.26, min(1.58, demand)), 3)


def catalog(name):
    with (DATA / (name + ".csv")).open(encoding="utf-8-sig") as stream:
        return list(csv.DictReader(stream))


def common_plant(variants, raw, reference, side, speed, step=None):
    """같은 방향에서 모든 리그와 발걸음이 함께 허용하는 연속 접지 구간만 사용한다."""
    dx,dz = axis("."+variants[0]["slot"])
    windows = []
    edges = None
    center = float(variants[0]["l" if side == 0 else "r"])
    for data in variants:
        pts = raw[int(data["sample"])][side]
        size = len(pts)//2
        cycles = int(data["cycles"])
        n = size//cycles
        leg = float(data["leg"])
        dt = float(data["period"])/size
        pace = speed*leg/reference
        if edges is None:
            edges = [True]*n
        if len(edges)!=n:
            return 0,0,0
        # 각 발을 독립적으로 보고, 공중이거나 발을 앞으로 내미는 구간은 제외한다.
        # 경계 직전 착지와 다음 주기 0프레임의 같은 착지를 두 걸음으로 세지 않는다.
        shift = round((center-.25)*n) if cycles>1 else 0
        for k in range(cycles) if step is None else (step,):
            begin = (k*n+shift)%size
            foot = pts[begin:begin+n]
            y = sorted(v[1] for v in foot)
            floor = y[round(n*.04)]
            span = y[round(n*.93)]-floor
            if span < .002:
                return 0,0,0
            height = floor + max(min(leg*.10,span*.35),leg*.025)
            for i in range(n):
                # 한 클립에 여러 주기가 있어도 현재 걸음 앞뒤의 실제 프레임을 사용한다.
                a,b = pts[begin+i-1],pts[begin+i+1]
                backwards = ((a[0]-b[0])*dx+(a[2]-b[2])*dz)/(2*dt)
                if foot[i][1]>height or not pace*.24 < backwards < pace*2.05:
                    edges[i] = False
            windows.append((pts,begin,pace*dt,leg*.112))
    best = (0,0,0)
    cap = round(n*(.53 if variants[0]["slot"].startswith("Walk") else .4))
    for i,good in enumerate(edges):
        if not good:
            continue
        if cycles>1 and i>n*.56: continue
        peak = 0
        for distance in range(1,cap+1):
            if cycles>1 and i+distance>=n: break
            if not edges[(i+distance)%n]: break
            for pts,begin,step,limit in windows:
                a,b = pts[begin+i],pts[begin+i+distance]
                v = step*distance
                d = math.hypot(b[0]-a[0]+dx*v,b[2]-a[2]+dz*v)/limit
                peak=max(peak,d)
                if peak>1: break
            if peak>1: break
            if distance>best[1] or (distance==best[1] and peak<best[2]):
                best=i,distance,peak
    return (best[0]+shift)/n,best[1]/n,best[2]


def measure_group(variants, reference, raw):
    """측정한 속도로 지지 구간을 다시 재생한다. 양발·전체 체형이 통과한 위상만 채택한다."""
    first = variants[0]
    cycles = {int(f["cycles"]) for f in variants}
    if len(cycles)!=1 or len({f["asset"] for f in variants})!=1:
        return None,"주기·원본 불일치"
    blocked = {"두 바퀴 불일치","속도 이상","지지 없음","지지 구간 불명","방향 검토","주기 차이","복합 모션","개별 관절 검토"}
    if any(blocked.intersection(f["issue"].split("|")) for f in variants):
        return None,"지지·클립 신뢰도 부족"
    speeds = [float(f["speed"])*reference/float(f["leg"]) for f in variants]
    speed = stats.median(speeds)
    difference = max(abs(v/speed-1) for v in speeds) if speed > 0 else float('inf')
    mismatch = max(float(f['mismatch']) for f in variants)
    if not .1 < speed < 12 or difference > .22 or mismatch>.43:
        return None,"리그별 보폭 차이"
    result = dict(tag="Motion.Locomotion."+first["slot"], motion=first["asset"], clip=first["clip"],
                  fileId=first["fileId"], period=float(first["period"]), speed=round(speed,5), cycles=cycles.pop(),
                  l=0.,r=0.,dl=0.,dr=0.)
    choices = []
    for ratio in (1.,.96,1.04,.92,1.08,.88,1.12):
        pace = speed*ratio
        poses = []
        for step in range(result['cycles']):
            l,dl,dl_error = common_plant(variants,raw,reference,0,pace,step)
            r,dr,dr_error = common_plant(variants,raw,reference,1,pace,step)
            if abs(((l+dl*.5)-(r+dr*.5))%1-.5)>.17: break
            poses.append((l,dl,r,dr,dl_error+dr_error))
        if len(poses)!=result['cycles'] or any(abs(p[side]-poses[i-1][side])>.29 or
                poses[i-1][side+1]>.75*(1+p[side]-poses[i-1][side])
                for i,p in enumerate(poses) for side in (0,2)):
            continue
        shortest = min(min(p[1],p[3]) for p in poses)
        score = shortest + stats.mean(.15*(p[1]+p[3])-.03*p[4] for p in poses) - abs(ratio-1)*.48
        choices.append((score,shortest,pace,poses))
    minimum = .17 if first["slot"].startswith("Walk") else .12
    if choices:
        _,shortest,pace,poses = max(choices, key=lambda p:(p[1]>=minimum,p[0]))
        if shortest>=minimum:
            windows = [dict(l=round(l,6),dl=round(dl,6),r=round(r,6),dr=round(dr,6)) for l,dl,r,dr,_ in poses]
            result.update(**windows[0],extra=windows[1:],speed=round(pace,5))
            return result,"양발"
    # 같은 원본을 다른 아바타에서 검증할 때 다수 체형의 속도 합의와 개별 예외를 함께 본다.
    if difference>.14 or mismatch>.30 or stats.median(float(f['mismatch']) for f in variants)>.25:
        return None,"양발 속도 차이"
    return result,"속도만"


def split_avatars(variants, reference, raw, rigs, result, reason):
    """공통 지지가 불가능한 정면 슬롯만 같은 Avatar의 모든 체형으로 다시 측정한다."""
    first = variants[0]
    if (len(variants)<2 or first["slot"] not in ("Walk", "Run", "Sprint") or
            reason not in ("속도만", "양발 속도 차이")):
        return result, reason, []
    groups=defaultdict(list)
    for v in variants:
        b=rigs.get(v["shape"])
        if not b or b["human"]!="True" or not b["avatar"]:
            return result, reason, []
        groups[b["avatar"]].append(v)
    if len(groups)<2:
        return result, reason, []
    # 각 Avatar에는 같은 체형·스케일이 공유할 수 있는 양발 구간만 허용한다.
    resolved=[]
    for avatar,group in sorted(groups.items()):
        fit,state=measure_group(group,reference,raw)
        if state!="양발":
            continue
        b=rigs[group[0]["shape"]]
        resolved.append(dict(fit,avatar=avatar,prefab=b["prefab"],actor=b["actor"]))
    if not resolved:
        return result, reason, []
    if result is None:
        # 지지 위치가 다른 체형에서도 보폭에 합의해야 한다. 약한 합의는 자동 적용하지 않는다.
        speeds=[float(f["speed"])*reference/float(f["leg"]) for f in variants]
        speed=stats.median(speeds)
        gaps=[float(f["mismatch"]) for f in variants]
        enough=(len(groups)>=5 and len(resolved)*2>=len(groups) and
                stats.median(gaps)<=.10 and max(gaps)<=.33)
        all_verified=(len(groups)>=3 and len(resolved)==len(groups) and
                      all(abs(s["speed"]/speed-1)<=.10 for s in resolved))
        if not (enough or all_verified) or any(abs(v/speed-1)>.10 for v in speeds):
            return None, reason, []
        result=dict(tag="Motion.Locomotion."+first["slot"],motion=first["asset"],clip=first["clip"],
                    fileId=first["fileId"],period=float(first["period"]),speed=round(speed,5),
                    cycles=int(first["cycles"]),l=0.,r=0.,dl=0.,dr=0.)
    return result, f"공통 속도·아바타별 양발 {len(resolved)}/{len(groups)}", resolved


def forward_only(bindings):
    """실제 전진 모션 참조만 허용한다. 방향 키 이름만 다른 별칭은 전용 모션이 아니다."""
    if not bindings or any(r.get("map") for r in bindings):
        return False
    forward = {r["asset"] for r in bindings if r["slot"] in ("Motion.Locomotion.Walk", "Motion.Locomotion.Run")}
    if not forward or "" in forward:
        return False
    if not all(any(r["slot"] == "Motion.Locomotion." + tag for r in bindings) for tag in ("Walk", "Run")):
        return False
    return all(r["asset"] in forward or r["slot"] == "Motion.Locomotion.Sprint" for r in bindings)


def plan():
    survey = (BASE / "survey.txt").read_text(encoding="utf-8-sig")
    if not survey.startswith("프리팹 ") or (BASE/"fits.tsv").stat().st_mtime < (BASE/"survey.txt").stat().st_mtime:
        raise ValueError("Unity 검사가 끝난 뒤 curves.py를 먼저 실행하세요.")
    raw = samples()
    groups = defaultdict(lambda:defaultdict(list))
    # 장비에 없는 슬롯은 맨손 표에서 재생된다. 무기 소유 셋에 맨손의 측정값을 써 넣지 않는다.
    inventory = catalog("inventory")
    parents = {s['guid']:s['fallback'] for s in inventory}
    for fit in read("fits"):
        if fit.get("pace") and fit["pace"] != fit["guid"]: continue
        source = fit["guid"]
        for _ in range(9):
            if source == fit["owner"]: break
            source = parents.get(source)
        else:
            continue
        groups[fit["guid"]][fit["slot"]].append(fit)
    bindings = list(read("bindings"))
    maps = {b["set"] for b in bindings if b["map"]}
    by_set = defaultdict(list)
    for binding in bindings:
        by_set[binding["set"]].append(binding)
    rigs = {b["shape"]:b for b in read("bones") if b["index"]=="0"}
    ids = {r['id']:r for r in catalog('inventory-actors') if r["database"]=="1"}
    # 무기표상 폴백 공급과 실제 보폭 소유자를 구분한다. 실험용 프리팹 단독 표본은 보존하되 자동 적용하지 않는다.
    registered = {a["prefab"] for a in ids.values() if a["prefab"]}
    registered.update(b["prefab"] for b in catalog("links-bindings") if b["ids"] and b["prefab"])
    sampled = {b.get("pace", b["set"]) for b in bindings if b["prefab"] in registered and int(b["sample"])}
    plan, notes = [], []
    for setrow in inventory:
        guid = setrow["guid"]
        if setrow["type"]=="무기표": continue
        path = setrow["path"]
        data = Path(path).read_bytes()
        entry = dict(guid=guid,path=path,sha256=hashlib.sha256(data).hexdigest(),enabled=False,reason="",
                     left="",right="",leg=0.,limit=0.,rate=0.,faceTravel=False,walkBack=0.,runStart=0.,
                     runBack=0.,sprintStart=0.,acceleration=0.,brake=0.,slots=[],rigs=[])
        plan.append(entry)
        locked = float(setrow["maxStrideRate"] or 0)>0 or float(setrow["maxPlantCorrection"] or 0)>0
        if not groups[guid]:
            entry["reason"]="지상 보행 표본 없음"
            continue
        rows = groups[guid]
        owners = [ids[k] for k in setrow["actorIds"].split("|") if k in ids]
        if guid not in sampled:
            entry["reason"]="등록 외 프리팹만 보폭 소유"
            continue
        npc = bool(owners) and all(a["type"]=="NPC" for a in owners)
        player = guid in maps
        if not owners or (not player and any(a["type"] in ("펫","플레이어") for a in owners)):
            entry["reason"]="스폰·전용 제어 확인"
            continue
        # 보폭 보류 중인 지상 적도 전진 전용이면 사용자가 방향만 따로 선택할 수 있다.
        entry["forwardOnly"] = not player and not npc and forward_only(by_set[guid])
        legs = [float(f["leg"]) for variants in rows.values() for f in variants]
        if min(legs)<.25 or max(legs)>min(legs)*1.6:
            entry["reason"]="리그 체형 확인"
            continue
        reference = round(stats.median(legs),6)
        entry["leg"]=reference
        for slot,variants in sorted(rows.items()):
            if npc and slot not in ("Walk","Walk.B","Walk.Carry","Run","Run.B"): continue
            result,reason = measure_group(variants,reference,raw)
            result,reason,overrides = split_avatars(variants,reference,raw,rigs,result,reason)
            entry["rigs"].extend(overrides)
            notes.append(dict(guid=guid,slot=slot,shapes=len(variants),leg=reference,
                              speed=result['speed'] if result else "",reason=reason))
            if result: entry["slots"].append(result)
        by_key = {s["tag"].split("Locomotion.")[-1]:s for s in entry["slots"]}
        if not by_key:
            entry["reason"]="일치하는 보폭 없음"
            continue
        pinned = sum(s["dr"]>0 for s in by_key.values())
        entry["limit"]=round(reference*.14,5) if pinned or entry["rigs"] else 0
        walk = by_key.get("Walk",{}).get("speed",0)
        run = by_key.get("Run",{}).get("speed",0)
        sprint = by_key.get("Sprint",{}).get("speed",0)
        if npc:
            if not walk or not pinned:
                entry["reason"]="주민 보행 검토"
                continue
            entry["rate"]=round(min(1.6,max(1.18,3./walk)),3)
        elif player:
            if not run and not walk and not sprint:
                entry["reason"]="장비 기본 동작 확인"
                continue
            entry["rate"] = player_rate(walk, run, sprint)
        else:
            if not walk or run<walk*1.18:
                entry["reason"]="긴 이동 동작 검토"
                continue
            request=max(float(a['run'] or 0)*float(a['chaseMultiplier'] or 0) for a in owners)
            front_only=entry["forwardOnly"]
            has_sprint=sprint>run*1.1
            top=sprint if has_sprint else run
            if request<=0 or request>top*1.7:
                entry["reason"]="추격 속도 차이 검토"
                continue
            rate=round(max(1.18,min(1.57,request/top)),3)
            threshold=round(min(walk*rate*.975,(walk*run)**.5),4)
            entry.update(faceTravel=front_only,rate=rate,walkBack=round(threshold*.87,4),runStart=threshold,
                         acceleration=round(min(request,top*rate)/.30,3),brake=round(min(request,top*rate)/.21,3))
            if has_sprint:
                threshold=round(min(run*rate*.975,(run*sprint)**.5),4)
                entry.update(runBack=round(threshold*.90,4),sprintStart=threshold)
        entry["enabled"]=not locked
        entry["reason"]=("기존 보정 보호 " if locked else "적용 후보 ")+f"{len(by_key)}슬롯, 지지 {pinned}"
        if entry["rigs"]:
            entry["reason"]+=f", 아바타별 지지 {len(entry['rigs'])}건"
    (BASE/"plan.json").write_text(json.dumps(dict(version=1,entries=plan),ensure_ascii=False,indent=2),encoding="utf-8")
    save(notes,"recommendations")
    print(Counter(e["reason"] for e in plan))
    print("검토 후보",len([p for p in plan if p["enabled"]]))
    for entry in plan:
        if not entry["rate"]:continue
        print(entry["guid"][:6],Path(entry["path"]).stem,entry["reason"],entry["rate"],
              *(f"{s['tag'].split('.')[-1]}={s['speed']:.2f}" for s in entry["slots"] if s["tag"].count(".")==2))


if __name__=="__main__":
    plan()
