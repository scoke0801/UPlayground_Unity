"""Unity 방향별 원시 궤적에서 지지 구간을 재현한다. 소스 에셋은 수정하지 않는다."""
from collections import Counter, defaultdict
import csv
import math
from pathlib import Path
import statistics as stats

BASE = Path("output/stride")
DATA = Path("docs/work-status/evidence/locomotion")


def read(name, folder=BASE):
    with (folder / (name + ".tsv")).open(encoding="utf-8-sig") as stream:
        yield from csv.DictReader(stream, delimiter="\t")


def samples():
    groups = defaultdict(lambda: defaultdict(list))
    for row in read("samples"):
        target = groups[int(row["sample"])][int(row["index"])]
        if len(target) != int(row["frame"]):
            raise ValueError("표본 누락")
        target.append(tuple(float(row[k]) for k in ("x", "y", "z", "ax", "ay", "az")))
    return groups

def axis(slot):
    back = ".B" in slot
    side = 1 if ".R" in slot.replace(".Run", "") else -1
    if slot.endswith("90"):
        return side, 0
    if slot.endswith("45"):
        return side / math.sqrt(2), (-1 if back else 1) / math.sqrt(2)
    return 0, -1 if back else 1


def quantile(values, q):
    values = sorted(values)
    return values[int((len(values) - 1) * q)]


def fold(points, period):
    """반 주기 대칭은 쓰지 않고 같은 발과 발목이 반복해서 그리는 궤적만 접는다."""
    size = len(points)
    variance = sum(stats.pvariance(col) for col in zip(*points))
    if variance < 1e-7:
        return points, 1, 0
    for cycles in range(min(8, int(period / .28)), 1, -1):
        if size % cycles:
            continue
        n = size // cycles
        error = sum(math.dist(a, b)**2 for a, b in zip(points, points[n:]+points[:n])) / size
        if error > variance * .18:
            continue
        mean = [tuple(map(stats.fmean, zip(*points[j::n]))) for j in range(n)]
        return mean, cycles, (error/6)**.5
    return points, 1, 0


def longest(mask):
    start, best, span = 0, 0, 0
    for i, accept in enumerate(mask + mask):
        span = span + 1 if accept else 0
        if span > best:
            start, best = (i-span+1) % len(mask), span
    return start, min(len(mask), best)


def slope(values):
    center = (len(values) - 1) / 2
    return sum((i-center)*z for i, z in enumerate(values)) / sum((i-center)**2 for i in range(len(values)))


def measure(series, period, direction):
    if len(series) < 16 or len(series) % 2 != 0 or period <= 0:
        raise ValueError("클립 길이 또는 표본 수 오류")
    size = len(series)//2
    # 서로 다른 두 바퀴를 반복 검증한다. 모델 원점 이동이 궤적에 섞였을 때 자동으로 지우지 않는다.
    repeat = max(math.dist(a,b) for a,b in zip(series[:size],series[size:]))
    points, cycles, spread = fold(series[size:], period)
    n, dt = len(points), period / size
    x, z = direction
    along = [x*v[0]+z*v[2] for v in points]
    across = [z*v[0]-x*v[2] for v in points]
    height = [v[1] for v in points]
    low = quantile(height, .04)
    lift = quantile(height,.94)-low
    step = max(1, round(n*.025))
    velocity = [(along[(i-step)%n]-along[(i+step)%n])/(2*step*dt) for i in range(n)]
    mask = [h <= low + max(.003, lift*.28) for h in height]
    candidates = [v for flag,v in zip(mask, velocity) if flag and v>.05]
    result = dict(cycles=cycles, repeat=repeat, spread=spread, low=low, lift=lift, count=n, dt=dt,
                  speed=0, start=0, length=0, residual=0, lateral=0, drift=0, issue="")
    if not candidates or lift < .002:
        return dict(result, issue="지지 없음")
    median = stats.median(candidates)
    # 전환과 되감기 구간의 순간 속도를 버린 뒤, 충분히 낮고 연속인 최장 구간을 회귀한다.
    mask = [ok and median * .52 <= v <= median*1.56 for ok,v in zip(mask, velocity)]
    start, width = longest(mask)
    if width < 4 or width > .78*n:
        return dict(result, issue="지지 구간 불명")
    indices = [(start+i) % n for i in range(width)]
    a = [along[i] for i in indices]
    b = [across[i] for i in indices]
    speed = -slope(a)/dt
    lateral = slope(b)/dt
    drift = max(math.hypot(a[i]-a[0]+i*speed*dt, b[i]-b[0]) for i in range(width))
    residual = max(abs(a[i]-a[0]+i*speed*dt) for i in range(width))
    issue = ""
    if repeat > .002:
        issue = "두 바퀴 불일치"
    elif speed < .08 or speed > 14 or speed > 2*median:
        issue = "속도 이상"
    elif width-1 < n*.115 or width-1 > n*.65:
        issue = "지지 길이 검토"
    elif abs(lateral) > speed * .42:
        issue = "방향 검토"
    elif spread > .07 or residual > .08:
        issue = "반복 오차"
    result.update(speed=speed, start=start/n, length=(width-1)/n, residual=residual, lateral=lateral,
                  drift=drift, issue=issue)
    return result


def save(rows, name, folder=BASE):
    with (folder / (name + ".tsv")).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), delimiter="\t", lineterminator="\n")
        writer.writeheader()
        for row in rows:
            writer.writerow({key:round(v,6) if isinstance(v,float) else v for key,v in row.items()})


def analyse():
    if not (BASE/"survey.txt").read_text(encoding="utf-8-sig").startswith("프리팹 "):
        raise ValueError("미완료 표본")
    raw = samples()
    bones = {(r['shape'],int(r['index'])):r for r in read("bones")}
    bindings = list(read("bindings"))
    measured, byfoot, combined = {}, [], []
    unique = set()
    for row in bindings:
        slot = row['slot'][len('Motion.Locomotion.'):]
        number = int(row['sample'])
        if not number:
            continue
        period = (float(row['end'])-float(row['start']))/float(row['rate'])
        key = number, period, axis('.'+slot)
        shape = row["shape"]
        if key not in measured:
            legs = []
            for idx, points in raw[number].items():
                bone = bones[shape,idx]
                result = measure(points,period,key[-1])
                legs.append(result)
                byfoot.append(dict(sample=number, x=key[-1][0], z=key[-1][1], period=period, index=idx,
                                   name=bone['path'].split('/')[-1], **result))
            measured[key] = legs
        identity = row["set"], row["slot"], shape, row['asset']
        if identity in unique:
            continue
        unique.add(identity)
        legs = measured[key]
        left, right = legs[0], legs[1] if len(legs)>1 else legs[0]
        speeds = [l['speed'] for l in legs if l['speed'] > .05]
        speed = stats.median(speeds) if speeds else 0
        bone = bones[shape,0]
        length = float(bone['lower'])+float(bone['upper'])
        mismatch = (max(speeds) - min(speeds)) / speed if speeds else 1
        drift = max(l['drift']+abs(l['speed']-speed)*period*l['length']/l['cycles'] for l in legs)
        problems = {l['issue'] for l in legs if l['issue']}
        if row["complex"]=="True": problems.add("복합 모션")
        if len(legs)!=2 or bone['mask']!="True" or bones[shape,1]['mask']!="True":
            problems.add("개별 관절 검토")
        if left["cycles"]!=right["cycles"]: problems.add("주기 차이")
        if mismatch>.20: problems.add("속도 차이")
        if drift>min(.115,length*.165): problems.add("보정 거리 검토")
        if left['length'] and right['length'] and abs((left["start"]-right["start"])%1-.5)>.14:
            problems.add("착지 비대칭")
        combined.append(dict(guid=row["set"], owner=row["owner"], pace=row.get("pace",row["set"]), shape=shape, sample=number,
                             slot=slot, name=row["name"], asset=row["asset"], clip=row["clip"], fileId=row['fileId'],
                             period=period, leg=length, cycles=left["cycles"], supportFeet=len(speeds), feet=len(legs),
                             speed=speed, root=math.hypot(float(row["rootX"]),float(row["rootZ"]))*float(row["rate"]),
                             l=left["start"], dl=left["length"], r=right["start"], dr=right["length"],
                             mismatch=mismatch, drift=drift, issue="|".join(sorted(problems))))
    save(byfoot,"contacts")
    save(combined,"fits")
    print("이동 연결",len(bindings),"고유 궤적",len(raw),"방향별 실측",len(combined),"발별",len(byfoot))
    print("주의",Counter(why for r in combined for why in r["issue"].split("|") if why))


if __name__ == "__main__":
    analyse()
