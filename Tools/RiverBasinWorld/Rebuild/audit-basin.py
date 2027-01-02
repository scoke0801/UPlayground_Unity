"""신규 풀의 보호 구역 중첩 및 타일 경계를 원본 조사 자료와 대조한다."""
from pathlib import Path
import csv
import numpy as np
from scipy import ndimage as nd

root=Path('output/basin-opt')
out=root/'result'
def grid(suffix,dtype):
    return np.fromfile(root/suffix,dtype).reshape(4096,4096)
matrix=np.zeros((4096,4096),'i2')
initial=np.zeros_like(matrix)
checks=[]
keep=list(map(int,(root/'keep').read_text().split()))
heights=[]
for i in range(64):
    z,x=divmod(i,8)
    layers=np.fromfile(root/f'{i}new','u1').reshape(-1,512,512)
    counts=layers.sum(0)
    original=np.fromfile(root/'original'/f'{i}new','u1').reshape(10,512,512)
    initial[z*512:z*512+512,x*512:x*512+512]=original.sum(0)
    if i in keep: assert np.array_equal(original,layers)
    checks.append([i,int(original.sum()),int(counts.sum()),int(((counts>0)&(original.sum(0)==0)).sum()),i in keep])
    matrix[z*512:z*512+512,x*512:x*512+512]=counts
    assert not counts[np.fromfile(root/f'{i}d','u1').reshape(512,512)>0].any()
    assert not counts[np.fromfile(root/f'{i}b','u1').reshape(512,512)==0].any()
    heights.append(np.fromfile(root/f'{i}h','f4').reshape(513,513)*800-32)
    if i==0: ys=np.empty_like(matrix,dtype='f4')
    h=heights[-1]
    ys[z*512:z*512+512,x*512:x*512+512]=(h[:-1,:-1]+h[1:,:-1]+h[1:,1:]+h[:-1,1:])*.25
for label,mask in [('보호',grid('protect.bin','u1')>0),('수면',ys<=grid('water.bin','f4')+.12)]:
    hits=matrix[nd.maximum_filter(mask,3)].sum()
    print(label,mask.sum(),hits)
    assert hits==0
rows=[]
for i,h in enumerate(heights):
    z,x=divmod(i,8)
    for axis,other,k,m in [(0,i-8,z,x),(1,i-1,x,z)]:
        if k==0: continue
        delta=abs(h.take(0,axis)-heights[other].take(-1,axis)).max()
        a=np.moveaxis(matrix,axis,0)
        middle=k*512
        region=a[middle-4:middle+4,m*512:m*512+512]
        before=np.moveaxis(initial,axis,0)[middle-4:middle+4,m*512:m*512+512]
        rows.append([other,i,float(delta),round(region[:4].mean(),4),round(region[4:].mean(),4),round(before[:4].mean(),4),round(before[4:].mean(),4)])
with (out/'seams.csv').open('w',newline='') as f:
    w=csv.writer(f)
    w.writerow(['tileA','tileB','maxHeightDifference','afterA','afterB','beforeA','beforeB'])
    w.writerows(rows)
print(len(rows),max(r[2] for r in rows),max(rows,key=lambda r:abs(r[3]-r[4])))
print('신규 합계',matrix.sum())
with (out/'roots.csv').open('w',newline='') as f:
    w=csv.writer(f)
    w.writerow(['tile','before','after','newOccupiedCells','locked'])
    w.writerows(checks)
