"""Unity에서 추출한 손의 기준 자세와 동작을 사용해 기하를 보존하면서 가중치만 맞춘다."""
import sys
import numpy as np
from scipy.sparse import csr_matrix, diags
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree
from records import ROOT, MODELS, load, FINGERS, DIGITS, SIDES, JOINTS

def ramp(x):
    s=np.clip(x,0,1)
    return s*s*(3-2*s)

def edges(t):
    return np.unique(np.sort(np.stack((t.ravel(),t[:,[1,2,0]].ravel()),1),axis=1),axis=0)

def network(t,v):
    i,j=edges(t).T
    d=np.linalg.norm(v[i]-v[j],axis=1)
    g=csr_matrix((1/np.maximum(1,d)**1.7,(i,j)),shape=(len(v),len(v)))
    g=g+g.T
    return diags(1/np.maximum(g.sum(1).A1,1e-8))@g

def smooth(W,G,amount,count):
    for _ in range(count):
        W+=amount[:,None]*(G@W-W)
    W/=np.maximum(W.sum(1,keepdims=True),1e-12)

def fold(W):
    ix=np.argsort(-W,axis=1)[:,:4].astype('i')
    w=np.take_along_axis(W,ix,axis=1)
    return ix,w/w.sum(1,keepdims=True)

def branch_weights(actor,side,v,t,W,bones,pts):
    # 손바닥에서 독립된 각 갈래를 찾아 다른 손가락의 뼈가 손끝을 당기지 않게 한다.
    x,y,z=v.T
    X=abs(x)
    hand=bones.index(side+'Hand')
    ids=[]
    if actor=='Cheongun':
        tri=t[(X[t]>670).all(1)]
        graph=csr_matrix((np.ones(tri.size),(tri.ravel(),tri[:,[1,2,0]].ravel())),shape=(len(v),len(v)))
        _,cc=connected_components(graph,directed=False)
        ids=np.where(np.bincount(cc)>40)[0]
        ids=sorted(ids,key=lambda k:-z[cc==k].mean())
        assert len(ids)==len(DIGITS), (actor,side,len(ids))
    for branch,digit in zip(ids,DIGITS):
        pick=cc==branch
        joint=[side+digit+s for s in JOINTS]
        lo,mid,hi=[abs(pts[b][0])*1000 for b in joint]
        # 새끼손가락은 원본 뼈 끝보다 짧다. 손끝 길이에서 관절을 역산한다.
        if digit=='Little':
            end=X[pick].max()
            mid=lo+(end-lo)*.47
            hi=lo+(end-lo)*.75
        step=np.stack([ramp((X[pick]-u)/(2*h)+.5) for u,h in [(lo,11),(mid,10),(hi,8)]],axis=1)
        weights=np.column_stack((1-step[:,0],step[:,0]-step[:,1],step[:,1]-step[:,2],step[:,2]))
        W[pick]=0
        W[np.ix_(pick,[hand]+[bones.index(b) for b in joint])]=np.maximum(0,weights)
    if actor=='Danhong':
        # 원본 엄지는 기부와 가운데 마디가 사실상 빠져 있다. 독립된 엄지 쪽에서만 복원한다.
        thumb=[bones.index(side+'Thumb'+s) for s in JOINTS]
        amount=ramp((z+6)/17)*ramp((X-520)/18)*ramp((589-X)/17)
        amount=np.maximum(amount,ramp(W[:,thumb].sum(1)*4))
        amount=np.maximum(amount,ramp((z-9)/6)*ramp((X-535)/14))
        amount[X>=588]=0
        dist=.82*(X-534)+.57*(z+7)
        a,b,c=(ramp((dist-r)/h+.5) for r,h in [(0,30),(23,30),(44,24)])
        F=np.zeros_like(W)
        F[:,[hand]+thumb]=np.column_stack((1-a,a-b,b-c,c))
        W+=(F-W)*amount[:,None]

def balance(P,initial,e,target,movable,steps=70):
    # 선형 스키닝으로 추정한 각 자세의 모서리 길이에서 과한 신장과 수축을 함께 줄인다.
    i,j=e.T
    active=movable[i]|movable[j]
    i,j=i[active],j[active]
    r=target[active]
    keep=(r>.35)&(r<18)
    i,j,r=i[keep],j[keep],r[keep]
    N=len(initial)
    L=csr_matrix((np.tile([1.,-1.],len(i)),(np.stack([i,j],1).ravel(),np.repeat(np.arange(len(i)),2))),shape=(N,len(i)))
    A=initial.copy()
    P=P.astype('f')
    diff=P-P[:,:1]
    diff[initial<1e-7]=0
    scale=np.sum(diff**2,axis=(1,2))/P.shape[2]
    inv=1/(.002+scale*np.maximum(.1,np.bincount(np.r_[i,j],weights=np.tile(1/np.maximum(1.4,r)**2,2),minlength=N)))
    inv[~movable]=0
    allowed=initial>1e-7
    rate=np.maximum(1.4,r)[:,None]
    for step in range(steps):
        q=np.einsum('nk,nkj->nj',A,P,optimize=True)
        d=(q[i]-q[j]).reshape(len(i),-1,3)
        length=np.maximum(.0001,np.linalg.norm(d,axis=2))
        err=(length-np.clip(length,.74*r[:,None],1.29*r[:,None]))/(rate*rate)
        grad=L@((d*(err/length)[:,:,None]).reshape(len(i),-1))
        delta=np.einsum('nkj,nj->nk',diff,grad,optimize=True)/P.shape[2]
        delta-=np.sum(delta*allowed,axis=1,keepdims=True)/np.maximum(allowed.sum(1,keepdims=True),1)
        trial=A-.28*inv[:,None]*delta-.006*(A-initial)
        trial[~allowed]=0
        trial=np.maximum(0,trial)
        A=trial/np.maximum(trial.sum(1,keepdims=True),1e-12)
    return A

def solve(m,pts,side,seed=None):
    hand=m.bones.index(side+'Hand')
    digits=[m.bones.index(b) for b in FINGERS if b.startswith(side)]
    finger=(np.isin(m.idx,digits)*m.w).sum(1)
    wrist=pts[side+'Hand']
    use=np.linalg.norm(m.q[0]-wrist,axis=1)<.216
    use&=(finger+(m.w*(m.idx==hand)).sum(1)>.001)
    mask=use[m.t].all(1)
    chosen,t=np.unique(m.t[mask],return_inverse=True)
    # UV 경계의 정점은 묶고 원래 손목과 다른 신체 부위는 고정한다.
    _,rep,g=np.unique(m.pos[chosen].round(6),axis=0,return_index=True,return_inverse=True)
    g=g.ravel()
    t=g[t.reshape(-1,3)]
    rep=chosen[rep]
    v=m.q[0,rep].astype(float)*1000
    x,y,z=v.T
    W=np.zeros((len(rep),len(m.bones)))
    np.add.at(W,(g[:,None],m.idx[chosen]),m.w[chosen])
    W/=W.sum(1,keepdims=True)
    old=W.copy()
    G=network(t,v)
    e=edges(t)
    rest=np.linalg.norm(v[e[:,0]]-v[e[:,1]],axis=1)
    q=m.q[:,rep]*1000
    ratios=np.linalg.norm(q[:,e[:,0]]-q[:,e[:,1]],axis=2)/np.maximum(.5,rest)
    bad=((ratios.max(0)>1.35)|(ratios.min(0)<.68))&(rest>.6)
    amount=np.zeros(len(v));amount[e[bad]]=1
    for _ in range(6):
        amount=np.maximum(amount,G@amount)
    amount=ramp(amount*3)
    digit=W[:,digits].sum(1)
    influence=ramp(digit*8)
    for _ in range(3):
        influence=np.maximum(influence,G@influence)
    if m.actor in ('Cheongun','Danhong') and seed is None:
        branch_weights(m.actor,side,v,t,W,m.bones,pts)
        amount=np.maximum(amount,ramp((abs(x)-abs(wrist[0])*1000-12)/25))
        influence=np.maximum(influence,amount)
    if seed is not None:
        sv,sw=seed
        d,j=cKDTree(sv).query(v,k=6)
        w=1/np.maximum(d,.4)**3
        w/=w.sum(1,keepdims=True)
        fitted=np.einsum('nk,nkj->nj',w,sw[j])
        mix=ramp((abs(x)-abs(wrist[0])*1000+6)/20)
        W+=(fitted-W)*mix[:,None]
        amount=mix
        influence=mix
    amount*=ramp(influence*4)
    strength=.55 if m.actor in ('Cheongun','Danhong') else .44
    smooth(W,G,amount*strength,7 if seed is None else 3)
    idx,w=fold(W)
    h=np.column_stack((m.pos[rep],np.ones(len(rep)))).astype('f')
    pose=m.B[1::2]
    P=np.array([np.einsum('nkij,nj->nki',b[idx],h) for b in pose]).transpose(1,2,0,3)*1000
    P=P.reshape(len(rep),4,-1)
    move=(amount>.01)&(w[:,1]>.00001)
    wt=balance(P,w,e,rest,move)
    final=np.zeros_like(W);np.put_along_axis(final,idx,wt,axis=1)
    # 손목의 분리 메시 경계와 UV 절개선을 보존한다. 외피는 별도 보정값을 사용한다.
    if seed is None:
        blend=ramp((abs(x)-abs(wrist[0])*1000-1)/20)
        final=old+(final-old)*blend[:,None]
        idx,wt=fold(final)
        final.fill(0)
        np.put_along_axis(final,idx,wt,axis=1)
    sel=(amount[g]>.0001)&(abs(final-old).max(1)[g]>1.e-5)
    return chosen[sel],idx[g[sel]],wt[g[sel]],(v,final)

def evaluate(m,idx,w):
    h=np.column_stack((m.pos,np.ones(m.n))).astype('f')
    change=np.where((idx!=m.idx).any(1)|(np.abs(w-m.w)>.0001).any(1))[0]
    f=np.isin(m.idx,[j for j,b in enumerate(m.bones) if b in FINGERS])
    e=edges(m.t)
    e=e[((m.w*f).sum(1)[e].max(1)>.25)]
    q=m.q.copy()
    base=q.copy()
    sc=h[change]
    def diff(i,a):
        return np.array([np.einsum('nkij,nj,nk->ni',b[i[change]],sc,a[change],optimize=True) for b in m.B])
    q[:,change]+=diff(idx,w)-diff(m.idx,m.w)
    d0=np.linalg.norm(base[0,e[:,0]]-base[0,e[:,1]],axis=1)*1000
    e=e[(d0>1)&(d0<15)]
    def score(q):
        d=np.linalg.norm(q[:,e[:,0]]-q[:,e[:,1]],axis=2)
        ratio=d[1:]/np.maximum(.0001,d[0])
        return [int(((r>1.6)|(r<.5)).sum()) for r in [ratio[:20],ratio[20:]]]+[round(float(ratio.max()),2)]
    print(m.actor,m.name,len(change),score(base),score(q),'mm',np.round(np.percentile(np.linalg.norm(q[:,change]-base[:,change],axis=2)*1000,[90,99,100]),1),flush=True)
    return q

def run(actor):
    pts,ms,keys=load(actor)
    seeds={}
    out=ROOT/'fit';out.mkdir(exist_ok=True)
    for m in sorted(ms,key=lambda m:m.name=='Palm'):
        if not m.active or m.name not in ('SkinHand','Palm','Body25','body','Astera_Upper','AsterBody','GH_Astera','SkinTorso'):continue
        if m.name=='SkinTorso' and actor=='Danhong':continue
        idx=m.idx.copy();w=m.w.copy()
        for side in SIDES:
            change,i,a,seed=solve(m,pts,side,seeds.get(side))
            seeds[side]=seed
            idx[change]=i;w[change]=a
        assert np.isfinite(w).all() and np.abs(w.sum(1)-1).max()<1e-5 and w.min()>-1e-6
        pred=evaluate(m,idx,w)
        order=np.argsort(-w,axis=1)
        idx=np.take_along_axis(idx,order,axis=1)
        w=np.take_along_axis(w,order,axis=1)
        np.savez(out/(actor+'_'+m.name+'.npz'),idx=idx,w=w,q=pred)

if __name__=='__main__':
    for actor in sys.argv[1:] or MODELS:
        run(actor)
