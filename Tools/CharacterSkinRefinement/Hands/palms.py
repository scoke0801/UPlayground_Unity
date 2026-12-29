from records import *
from fit import network
pts,ms,ks=load('Danhong')
hand=next(m for m in ms if m.name=='SkinHand')
palm=next(m for m in ms if m.name=='Palm')
out=ROOT/'fit'
q=np.load(out/'Danhong_SkinHand.npz')['q']
z=np.load(out/'Danhong_Palm.npz')
idx=z['idx'];w=z['w']
from scipy.spatial import cKDTree
# 반장갑의 안감과 겉감이 함께 움직일 수 있도록 손 표면을 기준으로 방향을 찾는다.
dist,ii=cKDTree(hand.q[0]).query(palm.q[0],k=12)
ww=1/np.maximum(dist,.0001)**2
ww/=ww.sum(1,keepdims=True)
normal=np.einsum('nk,nkj->nj',ww,hand.normal[ii])
_,g=np.unique(palm.pos.round(6),axis=0,return_inverse=True);g=g.ravel()
n=np.zeros((g.max()+1,3));np.add.at(n,g,normal);n/=np.maximum(1.e-7,np.linalg.norm(n,axis=1,keepdims=True))
v=np.zeros_like(n)
v[g]=palm.q[0]*1000
G=network(g[palm.t],v)
for _ in range(2): n=.6*n+.4*(G@n)
n/=np.maximum(1.e-7,np.linalg.norm(n,axis=1,keepdims=True))
mix=np.clip((abs(v[:,0])-503)/35,0,1)
delta=n[g]*mix[g,None]
trials=[]
for mm in [0,.8,1.55,2.2]:
    h=np.column_stack((palm.pos+delta*mm*.001,np.ones(palm.n)))
    trials.append(np.array([np.einsum('nkij,nj,nk->ni',b[idx],h,w,optimize=True) for b in palm.B]))
np.savez(ROOT/'pair.npz',a=hand.q,b=palm.q,t=hand.t,s=palm.t,q=q,trials=trials,delta=delta)

