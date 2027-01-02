"""가려짐, 바람, 알파 테스트를 적용하기 전 주력 잎의 투영 삼각형 합계. GPU 실측과 분리한다."""
from blades import vertices,roots
from verify import d,read,write,stages,p
import numpy as np
blades=np.split(vertices,roots[1:])
original=[]
for b in blades:
    for a in range(0,len(b)-3,2):
        original.extend([b[[a,a+1,a+3]],b[[a,a+3,a+2]]])
    original.append(b[[-3,-2,-1]])
new=np.loadtxt(p/'arc')[:,:3].reshape(-1,5,3)[:,[[0,3,1],[0,2,3],[2,4,3]]].reshape(-1,3,3)
assert len(original)==180 and len(new)==90
rows=[]
for stage,tri in zip(stages,[np.stack(original),new]):
    sites=read(d/(stage+'-frustum.csv'))
    layers=read(d/(stage+'-layers.csv'))
    for j in range(3):
        seed=str(810100+j)
        layer=next(r for r in layers if r['tile']=='11' and r['seed']==seed)
        w=(float(layer['minW'])+float(layer['maxW']))/2
        h=(float(layer['minH'])+float(layer['maxH']))/2/float(layer['height'])
        a,b,c=np.moveaxis(tri*[w,h,w],1,0)
        area=np.cross(b-a,c-a)*.5
        # 양면 절댓값과 수평 방향 회전 평균. 후면 제거 전의 기하 면적이다.
        floor=np.abs(area[:,1]).sum()
        front=np.hypot(area[:,0],area[:,2]).sum()*2/np.pi
        count=sum(int(r['rootsInFrustum']) for r in sites if r['site']=='plain' and r['seed']==seed)
        rows.append([stage,seed,count,len(tri),round(floor,4),round(front,4),round(floor*count,1),round(front*count,1)])
write('projection.csv','stage,seed,frustum,triangles,topM2,sideM2,topSum,sideSum',rows)
print(rows)
