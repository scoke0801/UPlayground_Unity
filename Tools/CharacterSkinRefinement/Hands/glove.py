"""배경 Blender에서 단홍 손과 반장갑의 교차를 비교한다."""
import bpy, numpy as np
from pathlib import Path
from mathutils.bvhtree import BVHTree
assert bpy.app.background
root=Path('output/skin-hands')
src=np.load(root/'pair.npz')
def tree(q,t):
    return BVHTree.FromPolygons(q.tolist(),t.tolist(),all_triangles=True)
def calc(tag,q,u):
    scores=[]
    for a,b in zip(q,u):
        hand=tree(a,src['t'])
        palm=tree(b,src['s'])
        scores.append(len(hand.overlap(palm)))
    print(tag,scores)
    return scores
calc('기존',src['a'],src['b'])
for i in range(len(src['trials'])):
    calc(str(i),src['q'],src['trials'][i])
if (root/'actual.npz').exists():
    src=np.load(root/'actual.npz')
    calc('적용 후',src['q'],src['u'])

