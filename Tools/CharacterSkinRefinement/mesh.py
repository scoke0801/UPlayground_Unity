"""Mesh.csx의 에디터 스냅숏을 읽는다. uv run --with numpy --with scipy python Tools/CharacterSkinRefinement/mesh.py"""

from collections import defaultdict
from pathlib import Path
from types import SimpleNamespace

import numpy as np
from scipy.spatial import cKDTree

OUT = Path(__file__).resolve().parents[2] / "output" / "CharacterSkinRefinement"


def load():
    path = OUT / "mesh.bin"
    result = defaultdict(list)
    with path.open("rb") as f:
        def array(n, t="<f4"):
            return np.frombuffer(f.read(4 * n), dtype=t, count=n)

        def string():
            size = shift = 0
            while True:
                a = f.read(1)[0]
                size |= (a & 127) << shift
                if a < 128:
                    return f.read(size).decode()
                shift += 7

        def integer():
            return int(array(1, "<i4")[0])

        while f.tell() < path.stat().st_size:
            actor, name, expr = string(), string(), string()
            neck_y = array(1)[0]
            slots = []
            for _ in range(integer()):
                mat = string()
                face, layout = array(2)
                tris = array(integer(), "<i4").reshape(-1, 3)
                slots.append((mat, face, layout, tris))
            bind = array(32).reshape(2, 4, 4).transpose(0, 2, 1)
            count = integer()
            idx = array(count, "<i4")
            values = array(count * 29).reshape(-1, 29)
            poses = array(21 * count).reshape(7, count, 3)
            inverse = np.full(1 + max(idx.max(), *(t.max() for *_, t in slots)), -1, dtype=np.int32)
            inverse[idx] = np.arange(count)
            for mat, face, layout, tris in slots:
                tri = inverse[tris]
                tri = tri[(tri >= 0).all(axis=1)]
                if not len(tri):
                    continue
                ids, indices = np.unique(tri.ravel(), return_inverse=True)
                p = values[ids, :3]
                item = SimpleNamespace(
                    name=name, mat=mat, face=int(face), layout=int(layout), expr=expr,
                    neck=neck_y, bind=bind, ids=idx[ids], tris=indices.reshape(-1, 3),
                    p=p, n=values[ids, 3:6], t=values[ids, 6:9], c=values[ids, 9:13],
                    uv=values[ids, 13:].reshape(-1, 4, 4),
                    w=(poses[:2, ids, 0].T-p[:, :1]) / 100,
                    poses=poses[2:, ids, :])
                result[actor].append(item)
    return result


def border(item):
    # UV를 따라 복제된 동일 위치의 정점을 합쳐, 재질 내부의 UV 절단선을 구분한다.
    cursor = np.arange(len(item.p))
    pairs = cKDTree(item.p).query_pairs(.002, output_type="ndarray")
    for _ in range(4):
        np.minimum.at(cursor, pairs[:, 1], cursor[pairs[:, 0]])
        np.minimum.at(cursor, pairs[:, 0], cursor[pairs[:, 1]])
    tri = cursor[item.tris]
    edges = np.concatenate([tri[:, [a, b]] for a, b in [(0, 1), (1, 2), (2, 0)]])
    edge, count = np.unique(np.sort(edges, axis=1), axis=0, return_counts=True)
    raw = np.unique(edge[count == 1])
    return raw[(item.p[raw, 1] < 45) & (item.p[raw, 1] > -155)
               & (np.abs(item.p[raw, 0]) < 85) & (np.abs(item.p[raw, 2]) < 85)]


def distance(a, b):
    return np.linalg.norm(a-b, axis=-1)


def angle(a, b):
    return np.degrees(np.arccos((a*b).sum(axis=-1).clip(-1, 1)))


def crossing(ta, tb):
    """삼각형 쌍의 교선 중 꼭짓점과 변 접촉을 제외한 실제 교차 횟수."""
    ax, ay, az = ta.transpose(1, 0, 2)
    edges = np.stack((ay-ax, az-ay, ax-az), axis=1)
    start, b, c = np.moveaxis(tb[:, :, None], 1, 0)
    h = np.cross(edges, c-start)
    det = ((b-start)*h).sum(-1)
    safe = np.where(abs(det) < 1e-6, 1, det)
    s = ta-start
    u = (s*h).sum(-1) / safe
    q = np.cross(s, b-start)
    v = (edges*q).sum(-1) / safe
    t = ((c-start)*q).sum(-1) / safe
    e = .0002
    return ((abs(det) >= 1e-6) & (u > e) & (v > e) & (u+v < 1-e) & (t > e) & (t < 1-e)).any(1)


def overlap(a, b, pa, pb):
    # 두 메시의 삼각형을 공통 AABB와 중심·반경으로 좁힌 뒤 양쪽 변을 검사한다.
    ta, tb = pa[a.tris], pb[b.tris]
    ta = ta[((ta.min(1) <= pb.max(0)) & (ta.max(1) >= pb.min(0))).all(axis=1)]
    tb = tb[((tb.min(1) <= pa.max(0)) & (tb.max(1) >= pa.min(0))).all(axis=1)]
    if not len(ta) or not len(tb):
        return 0, 0
    ca, cb = ta.mean(1), tb.mean(1)
    ra, rb = distance(ta, ca[:, None]).max(1), distance(tb, cb[:, None]).max(1)
    pairs = cKDTree(cb).query_ball_point(ca, ra+rb.max()+.01)
    i = np.repeat(np.arange(len(ca)), [len(v) for v in pairs])
    j = np.concatenate(pairs).astype(np.int32)
    valid = distance(ca[i], cb[j]) <= ra[i]+rb[j]+.01
    aa, bb = ta[i[valid]], tb[j[valid]]
    valid = ((aa.min(1)<=bb.max(1)+.01) & (bb.min(1)<=aa.max(1)+.01)).all(1)
    aa, bb = aa[valid], bb[valid]
    same = (distance(aa[:, :, None], bb[:, None]).min(2).max(1)<.01)
    touched = distance(aa[:, :, None], bb[:, None]).min((1, 2))<.01
    aa, bb = aa[~touched], bb[~touched]
    return int(same.sum()), int((crossing(aa, bb) | crossing(bb, aa)).sum())


def scan(item, points, orientation):
    """머리 피벗 아래를 가로지르는 수직 절단면의 가장 앞쪽 피부를 구한다."""
    theta = np.radians(orientation)
    x, y, z = points.T
    u, v = x*np.cos(theta)-z*np.sin(theta), x*np.sin(theta)+z*np.cos(theta)
    tri = item.tris
    tri = tri[(u[tri].min(1)<=0) & (u[tri].max(1)>=0) & (y[tri].min(1)<55) & (y[tri].max(1)>-90)]
    levels = np.arange(-90,55,.2)
    hit = np.full((len(levels), 6), np.nan)
    hit[:,0] = -np.inf
    if not len(tri): return hit
    a,b,c = tri.T
    x1,x2 = u[b]-u[a],u[c]-u[a]
    y1,y2 = y[b]-y[a],y[c]-y[a]
    det = x1*y2-y1*x2
    det[np.abs(det)<1e-7] = np.nan
    k = (levels[:, None]-y[a])
    f = (-u[a]*y2 - k*x2)/det
    g = (k*x1 + u[a]*y1)/det
    mask = (f>=-1e-5) & (g>=-1e-5) & (f+g<=1.00001)
    depth = v[a]+f*(v[b]-v[a])+g*(v[c]-v[a])
    best = np.where(mask,depth,-np.inf).argmax(1)
    i = np.flatnonzero(mask.any(1))
    j = best[i]
    fg = np.stack((1-f[i,j]-g[i,j],f[i,j],g[i,j]),axis=-1)
    cols = np.column_stack((v,item.n,item.w))
    hit[i] = np.einsum('ik,ikj->ij',fg,cols[tri[j]])
    return hit


def cuts(a, b):
    for orientation in [90, -90]:
        ha, hb = scan(a, a.p, orientation), scan(b, b.p, orientation)
        da, db = ha[:, 0], hb[:, 0]
        first = db >= da
        for idx in np.flatnonzero((~first[1:]) & first[:-1] & np.isfinite(db[:-1])):
            ca, cb = ha[idx+1], hb[idx]
            na, nb = ca[1:4], cb[1:4]
            yield orientation, ca[0]-cb[0], angle(na/np.linalg.norm(na), nb/np.linalg.norm(nb))


def edge_separation(a, b):
    """상대 메시의 정점 5 mm 안에 들어오는 경계에서 가장 가까운 변까지 거리를 잰다."""
    ei = border(a)
    d, _ = cKDTree(b.p).query(a.p[ei])
    i = ei[d < 5]
    e = np.concatenate([b.tris[:, [0, 1]], b.tris[:, [1, 2]], b.tris[:, [0, 2]]])
    lengths = []
    for ap, bp in zip([a.p, *a.poses], [b.p, *b.poses]):
        # 한 번에 다루는 삼각형 수를 경계로부터 5 mm 이내의 후보로 제한한다.
        start, end = bp[e[:, 0]], bp[e[:, 1]]
        pick = ((np.minimum(start, end) <= ap[i].max(0)+5) &
                (np.maximum(start, end) >= ap[i].min(0)-5)).all(axis=1)
        v = end[pick] - start[pick]
        u = ap[i, None]-start[pick]
        t = ((u*v).sum(-1)/np.maximum((v*v).sum(-1), 1e-9)).clip(0, 1)
        lengths.append(np.linalg.norm(u-t[:, :, None]*v, axis=2).min(1))
    return len(i), np.max(lengths, 1)


def inspect(actors):
    for actor, items in actors.items():
        # 프리팹 순서상 첫 얼굴과 첫 몸통이 각각 머리, 착의용 피부다. 이름을 출력해 대조한다.
        a = next(item for item in items if item.face)
        b = next(item for item in items if not item.face)
        print(actor, a.mat, b.mat, a.expr)
        d, nearest = cKDTree(b.p).query(a.p)
        print("최근접 정점 mm", round(d.min(), 5))
        if np.all(a.bind[:, 3, 3]) and np.all(b.bind[:, 3, 3]):
            print("바인드 변환 차", np.abs(a.bind-b.bind).max())
        hits = [overlap(a, b, pa, pb) for pa, pb in zip([a.p, *a.poses], [b.p, *b.poses])]
        print("중복·교차", hits)
        if a.expr:
            area = (d < 3) if d.min() < 3 else (a.p[:, 1] < 10)
            print("표정 최대 변위 mm", distance(a.p[area], a.poses[4, area]).max())
        pick = d < .01
        if not pick.any():
            if hits[0][1]:
                print("양 측면 절단의 깊이 차와 법선각", np.array(list(cuts(a, b))).round(2))
            pick = d < 3
        else:
            print("일치 정점 수", pick.sum(), len(np.unique(nearest[pick])))
            print("법선차 최댓값", angle(a.n[pick], b.n[nearest[pick]]).max())
            print("유효 영향도 편차", abs(a.w[pick]-b.w[nearest[pick]]).max())
            print("회전 및 표정 이격", distance(a.poses[:, pick], b.poses[:, nearest[pick]]).max(axis=1))
            for src, dest in [(a, b), (b, a)]:
                count, sep = edge_separation(src, dest)
                print("경계 정점과 변", src.mat, count, sep.round(5))
        if pick.any():
            dst = nearest[pick]
            print("UV 차", (distance(a.uv[pick, 0], b.uv[dst, 0]) > .005).mean())
            print("접선차 중앙값", np.median(angle(a.t[pick], b.t[dst])))
            print("정점색", a.c[pick].mean(0).round(3), b.c[dst].mean(0).round(3))
            print("영향도", a.w[pick].mean(0).round(3), b.w[dst].mean(0).round(3))


if __name__ == "__main__":
    inspect(load())
