"""Unity가 다시 읽은 출전 메시의 몸체 마스크와 동일한 손 모서리를 두 버전에서 비교한다."""
import json
import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree
from records import ROOT, MODELS, load, FINGERS
from fit import edges


def zones(m, head):
    far = near = 0
    for s in m.slots:
        if s.mode not in (1, 2) or s.layout == 4:
            continue
        t = s.t
        dist = np.linalg.norm(m.q[0, t].mean(1) - head, axis=1)
        if s.mode == 2:
            g = m.uv3[t, 1].mean(1)
        else:
            tex = np.asarray(Image.open(s.tex).convert('RGBA'), float)[:, :, 1] / 255
            u, v = m.uv[t].mean(1).T
            g = map_coordinates(tex, [(1-v)*len(tex)-.5, u*tex.shape[1]-.5], order=1, mode='nearest')
        far += int(((dist > .235) & (g > .1)).sum())
        near += int(((dist < .17) & (g > .1)).sum())
    return far, near


def wrong_digit(m, e):
    bone = [FINGERS.index(b)//3 if b in FINGERS and 'Proximal' not in b else -1 for b in m.bones]
    digit = np.array(bone)[m.idx[e, 0]]
    return int(((digit.min(1) >= 0) & (digit[:, 0] != digit[:, 1]) & (m.w[e, 0].min(1) > .45)).sum())


def compare(actor):
    pts, ms, keys = load(actor)
    pts2, after, k2 = load(actor, 'after')
    assert k2 == keys and len(ms) == len(after)
    result = np.zeros((2, 6), int)
    for old, new in zip(ms, after):
        assert (old.name, old.active) == (new.name, new.active)
        assert np.array_equal(old.t, new.t) and np.array_equal(old.uv, new.uv)
        if old.name != 'Palm':
            assert np.array_equal(old.pos, new.pos)
        if not old.active:
            continue
        e = edges(old.t)
        f = np.isin(old.idx, [j for j,b in enumerate(old.bones) if b in FINGERS])
        hand = e[(old.w * f).sum(1)[e].max(1) > .25]
        d0 = np.linalg.norm(old.q[0, hand[:, 0]] - old.q[0, hand[:, 1]], axis=1)
        a, b = hand[(d0 > .001) & (d0 < .015)].T
        for row, m, head in zip(result, [old,new], [pts['Head'], pts2['Head']]):
            row[:2] += zones(m, head)
            row[2] += wrong_digit(m, e)
            d = np.linalg.norm(m.q[:, a] - m.q[:, b], axis=2)
            ratio = d[1:] / np.maximum(1.e-6, d[0])
            out = (ratio > 1.6) | (ratio < .5)
            row[3:] += out.sum(), out[1::2].sum(), out.size
    if actor == 'Danhong':
        hand, palm = [next(m for m in after if m.name == name) for name in ['SkinHand','Palm']]
        np.savez(ROOT/'actual.npz', q=hand.q, u=palm.q, t=hand.t, s=palm.t)
    if actor == 'Cheongun':
        hand, arm = [next(m for m in ms if m.name == name) for name in ['body','Body13_Arms']]
        fitted = next(m for m in after if m.name == hand.name)
        d, i = cKDTree(hand.q[0]).query(arm.q[0])
        seam = i[d < .001]
        assert len(seam) and np.allclose(hand.q[:, seam], fitted.q[:, seam], atol=1e-6)
        print('청운 손목 경계 유지', len(seam))
    img = [np.asarray(Image.open(ROOT/(actor+str(i)+'.png')).convert('RGB'), int) for i in (0, 1)]
    pixels = int((np.abs(img[0]-img[1]).max(2) >= 8).sum())
    print(actor, result.tolist(), pixels, flush=True)
    return dict(before=result[0].tolist(), after=result[1].tolist(), pixels=pixels)


if __name__ == '__main__':
    data = {actor:compare(actor) for actor in MODELS}
    (ROOT/'result.json').write_text(json.dumps(data, indent=2), encoding='utf8')

