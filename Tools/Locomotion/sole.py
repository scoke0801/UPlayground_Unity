"""실제 스킨에서 접지점이 변하는 발을 검사한다. 에셋과 보폭은 수정하지 않는다.

서로 다른 정점의 위치를 빼면 뒤꿈치에서 발끝까지의 길이가 미끄러짐으로 잡힌다.
두 프레임의 평균 높이가 가장 낮은 정점 하나를 고르고 두 시점에서 같은 점을 뺀다.
이 구간별 잔차를 누적한다. 무게 중심이나 마찰력을 계산하는 물리량은 아니다.

python -B Tools/Locomotion/sole.py <접점 쌍 CSV> <결과 CSV>
"""
import argparse
import csv
import math
from itertools import groupby
from typing import NamedTuple


class Interval(NamedTuple):
    # 이전 프레임과 다음 프레임의 최저 높이, 같은 정점의 위치 차이 (모델 원점 기준, m)
    height: float
    next_height: float
    dx: float
    dz: float
    vertex: int


class Support(NamedTuple):
    start: int
    steps: int
    changes: int
    peak_mm: float
    length_mm: float


def supports(pairs, period, velocity, *, band=.020, min_seconds=.05):
    """한 바퀴의 연속 구간을 검사한다. 마지막 구간은 다음 바퀴의 첫 프레임에서 끝난다."""
    count = len(pairs)
    x, z = velocity
    if count < 8 or period <= 0 or band <= 0 or min_seconds < 0 or not all(
            map(math.isfinite, (period, band, min_seconds, x, z))):
        raise ValueError("주기, 속도, 지면 오차 또는 표본 수 확인")
    for i, pair in enumerate(pairs):
        if pair.vertex < 0 or not all(map(math.isfinite, pair)):
            raise ValueError(f"잘못된 접지 표본 {i}")
        if not math.isclose(pair.height, pairs[i-1].next_height, abs_tol=1.e-5):
            raise ValueError(f"표본 누락 또는 반복 경계 불일치 {i}")

    active = [max(abs(p.height), abs(p.next_height)) <= band for p in pairs]
    if all(active):
        raise ValueError("주기 내내 닿는 부위는 발의 지지 구간으로 분리할 수 없음")

    result = []
    dt = period / count
    for i, touch in enumerate(active):
        if not touch or active[i-1]:
            continue
        steps = changes = 0
        dx = dz = peak = path = 0.
        last = None
        while active[(i+steps) % count]:
            p = pairs[(i+steps) % count]
            sx = p.dx + dt*x
            sz = p.dz + dt*z
            dx += sx
            dz += sz
            path += math.hypot(sx, sz)
            peak = max(peak, math.hypot(dx, dz))
            if last is not None and p.vertex != last:
                changes += 1
            last = p.vertex
            steps += 1
        if steps >= 4 and steps * dt >= min_seconds:
            result.append(Support(i, steps, changes, 1000*peak, 1000*path))
    return result


def summarize(rows):
    seen = set()
    for key, group in groupby(rows, lambda r: (r['sample'], r['limb'])):
        if key in seen:
            raise ValueError(f"떨어져 있는 중복 부위 {key}")
        seen.add(key)
        records = list(group)
        settings = {tuple(float(r[k]) for k in ('period', 'vx', 'vz')) for r in records}
        if len(settings) != 1 or any(int(r['frame']) != i for i, r in enumerate(records)):
            raise ValueError(f"시각, 주기 또는 속도 불일치 {key}")
        period, vx, vz = settings.pop()
        pairs = [Interval(*(float(r[k]) for k in ('height', 'next_height', 'dx', 'dz')),
                          int(r['vertex'])) for r in records]
        spans = supports(pairs, period, (vx, vz))
        if not spans:
            yield [*key, 0, '', '', '', '', '']
        for index, span in enumerate(spans, 1):
            yield [*key, index, span.start, span.steps, span.changes,
                   round(span.peak_mm, 3), round(span.length_mm, 3)]


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('pairs')
    parser.add_argument('output')
    args = parser.parse_args()
    with open(args.pairs, encoding='utf-8-sig', newline='') as source:
        results = list(summarize(csv.DictReader(source)))
    with open(args.output, 'w', encoding='utf-8-sig', newline='') as target:
        writer = csv.writer(target)
        writer.writerow(['sample', 'limb', 'step', 'start', 'intervals', 'changes',
                         'peakMm', 'totalMm'])
        writer.writerows(results)
