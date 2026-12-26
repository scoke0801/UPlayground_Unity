"""분리 직후의 얼굴 메시에서 눈꺼풀 정점 채색과 표정 보간을 적용한다."""
import numpy as np
import re
from scipy.sparse import eye,vstack

def refine_lids(s):
    b=bytes.fromhex(s.split('_typelessdata: ')[1].splitlines()[0])
    n=30500
    v=np.frombuffer(b,'f',10*n).reshape(n,10)[:,:3]*1000
    f=np.frombuffer(bytes.fromhex(s.split('m_IndexBuffer: ')[1].splitlines()[0]),'H').reshape(-1,3)
    assert 'm_VertexCount: 30500' in s and f.size==91134
    def ramp(a,b,x):
        t=np.clip((x-a)/(b-a),0,1)
        return t*t*(3-2*t)
    def area(p):
        x,y,z=p.T
        X=abs(x)
        d=X-36
        return (X>16)&(X<66)&(abs(y+87-.25*d-.012*d*d)<12)&(z>1503)&(z<1531)
    W=eye(n,format='csr')
    F=f.astype(int)
    for step in range(5):
        P=W@v
        edges=np.sort(np.stack([F,np.roll(F,-1,axis=1)],2),axis=2)
        a,b1=P[edges[:,:,0]],P[edges[:,:,1]]
        length=np.linalg.norm((a-b1)[:,:,[0,2]],axis=2)
        mid=(a+b1)/2
        X=abs(mid[:,:,0])
        ridge=mid[:,:,2]-1522.1+.0098*(X-42)**2+.00021*np.maximum(42-X,0)**3-4.25*ramp(16,37,X)*ramp(70,58,X)-.4
        mask=area(mid.reshape(-1,3)).reshape(length.shape)&(length>np.where(abs(ridge)<1.75,.92,2.15))
        # 이마와 눈썹 사이의 좁은 피부 면을 보간한다.
        h=mid[:,:,2]
        mask|=(abs(mid[:,:,1]+106-.00555*X*X)<3.2)&(X<47)&(h>1535)&(h<1565)&(length>2.7)
        mask|=(X<17)&(mid[:,:,1]<-95)&(mid[:,:,1]>-104)&(h>1508)&(h<1515)&(length>.85)
        if not mask.any():break
        unique,idx=np.unique(edges[mask],axis=0,return_inverse=True)
        ids=np.full(mask.shape,-1);ids[mask]=len(P)+idx.flatten()
        W=vstack([W,(W[unique[:,0]]+W[unique[:,1]])*.5],format='csr')
        out=[]
        for i,(a,b2,c) in enumerate(F):
            j,k,l=ids[i]
            if j<0 and k<0 and l<0:out.append((a,b2,c));continue
            if min(j,k,l)>=0:
                out.extend([(a,j,l),(j,b2,k),(k,c,l),(j,k,l)]);continue
            while j<0 or l>=0:
                a,b2,c=b2,c,a;j,k,l=k,l,j
            out.append((a,j,c))
            if k>=0:out.extend([(j,b2,k),(j,k,c)])
            else:out.append((j,b2,c))
        F=np.array(out)
    P=W@v
    x,y,z=P.T
    X=abs(x);Z=z-1500
    delta=X-36
    depth=-y-(87-.25*delta-.012*delta**2)
    upper=22.1-.0098*(X-42)**2-.00021*np.maximum(42-X,0)**3
    lower=6.45+.008*(X-38)**2+.0022*np.maximum(X-47,0)**3
    d1=Z-upper;d2=lower-Z
    mask=ramp(13,21,X)*ramp(70,61,X)*ramp(1498,1505,z)*ramp(1536,1530,z)*ramp(62,70,-y)*ramp(14,10,depth-ramp(53,62,X)*5)
    # 상단 속눈썹과 가는 눈꺼풀 선
    width=4.25*ramp(16,37,X)*ramp(70,58,X)+.4
    ink=ramp(width+.55,width-.53,d1)*ramp(-5,-2,d1)*ramp(17,23,X)
    crease=np.exp(-((d1-width-1.9)/.52)**2)*ramp(18,32,X)*ramp(58,46,X)
    skin=np.tile([226.,196.,191.],(len(x),1))
    cavity=W@np.frombuffer(b,'f',9*n,1220000).reshape(n,9)[:,8]
    mask*=ramp(-.65,-.29,cavity)
    skin-=np.exp(-((d1-4)/5)**2)[:,None]*[8,17,16]
    skin-=np.exp(-((d2-.7)/2.7)**2)[:,None]*[2,11,10]
    skin-=crease[:,None]*[29,39,35]
    line=ramp(0.8,-.35,d2)*ramp(-4,-1,d2)*ramp(24,51,X)*ramp(62,51,X)
    skin-=line[:,None]*[61,76,72]
    ink*=1-.035*np.exp(-((d1-2)/1.2)**2)
    tone=skin*(1-ink[:,None])+ink[:,None]*[28,24,36]
    # 이마와 앞머리의 깊이 차이로 채색 영역을 나눈다.
    forehead=np.interp(z,[1505,1514,1520,1530,1540,1550,1565],[99,100,102,104,105.8,106.6,106])
    surface=forehead-.00555*x*x
    gap=-y-surface
    front=ramp(64,80,-y)*ramp(61,47,X)*ramp(1578,1558,z)
    hair=np.maximum(ramp(1.7,3.1,gap),ramp(.05,.2,-cavity)*ramp(.1,.87,gap))*front*ramp(1504,1510,z)
    # 눈썹은 원래 채색 유지
    brow=1544.3-.0085*(X-43)**2
    clean=front*ramp(1521,1530,z)*ramp(1540,1549,z)
    clean*=ramp(2.6,5.6,abs(z-brow))
    clean=np.maximum(clean,front*ramp(1522,1528,z)*ramp(1539,1533,z)*ramp(29,19,X))
    def coat(tone,mask,weight,rgb):
        a=weight+mask*(1-weight)
        fraction=weight/np.maximum(a,1e-6)
        return tone+(rgb-tone)*fraction[:,None],a
    clean=np.maximum(clean,front*ramp(30,18,X)*ramp(1504,1512,z)*ramp(1543,1536,z))
    # 콧등 위쪽의 피부 굴곡은 가닥에서 제외하고, 중앙 잔머리 끝은 가늘게 남긴다.
    bridge=ramp(10,7,X)*ramp(1545,1535,z)
    clean*=ramp(2.4,1.45,gap-3*bridge)
    hair*=1-bridge*ramp(3.55,2.35,gap)
    tip=np.interp(z,[1509,1514,1520,1530],[-.2,-3.1,-5,-9])
    hair=np.maximum(hair,bridge*ramp(1.4,.45,abs(x-tip))*ramp(1509,1511,z)*ramp(1.6,2.8,gap))
    clean*=ramp(1570,1552,z)
    # 콧등과 맞닿는 끝점 아래로 검은색이 흘러내리지 않게 한다.
    # 피부와 잔머리가 이어진 구간은 끝선이 흐려지지 않게 좁은 폭으로 전환한다.
    tips=ramp(18,15,X)*ramp(1519,1515,z)*ramp(1504,1508,z)*ramp(90,97,-y)
    edge=np.where((x>7)&(x<14),1.42,3.46)
    hair=hair*(1-tips)+tips*ramp(edge-.10,edge+.10,gap)*ramp(1509.9,1510.35,z)
    clean=np.maximum(clean,tips)
    nose=ramp(9,5,X)*ramp(1514,1510,z)*ramp(1499,1506,z)*ramp(91,98,-y)
    hair*=1-nose*(1-ramp(1509.8,1510.2,z))
    clean=np.maximum(clean,nose)
    # 눈썹 위에 남은 원본의 짧은 세로 획을 제거한다.
    clean=np.maximum(clean,front*ramp(3,1.5,gap)*ramp(1545.8,1548.5,z)*ramp(1566,1554,z))
    hair*=1-ramp(45,50,X)*ramp(1540,1530,z)*ramp(6,2,gap)
    tone,mask=coat(tone,mask,clean,np.array([226,196,191]))
    strand=.5+.5*np.cos(.41*x+.065*z)
    hairTone=np.array([49,47,62])+strand[:,None]*[15,15,19]
    tone,mask=coat(tone,mask,hair,hairTone)
    wing=ramp(54,61,X)*ramp(73,66,X)*ramp(1517,1521,z)*ramp(1527,1524,z)*ramp(1,2.8,depth)
    tone,mask=coat(tone,mask,wing,np.array([29,25,38]))
    # 가늘어지는 세 가닥 끝은 표면 깊이와 중심선을 함께 사용한다.
    for start,height,slope,span,radius in [(17.6,1512.7,-.45,7,1.4),(8.5,1519.4,-.90,5,1.65),(-33.6,1516.7,-1.2,6,1.3)]:
        level=z-height
        axis=start+slope*level
        stroke=ramp(radius+.45,radius-.25,abs(x-axis))*ramp(-.65,.05,level)*ramp(span+2,span,level)
        stroke*=ramp(.95,1.65,gap) if start==8.5 else ramp(-1.25,-.35,gap)
        tone,mask=coat(tone,mask,stroke,hairTone)
    # 분할한 정점에 원래 스킨, UV, 표정 변위를 같은 비율로 전달한다.
    N=len(P)
    assert N<65536
    A=(W@np.frombuffer(b,'f',10*n).reshape(n,10)).astype('<f')
    B=np.frombuffer(b,'f',9*n,40*n).reshape(n,9)
    D=np.frombuffer(b,'i',8*n,76*n).reshape(n,8)
    assert len(np.unique(D[W[n:].indices],axis=0))==1
    C=(W@B[:,1:]).astype('<f')
    colors=W@B.view('B')[:,:4]
    amount=mask[:,None]
    old=1-colors[:,3:]/255
    opacity=old*(1-amount)+amount
    target=np.clip(tone/255,0,1)**1.12*255
    mix=amount/np.maximum(opacity,1e-8)
    colors[:,:3]=np.sqrt(colors[:,:3]**2*(1-mix)+target**2*mix)
    colors[:,3]=(1-opacity[:,0])*255
    # 기존 홍채의 반사만 제거하고 앞머리 음수 마스크는 유지한다.
    C[:,7]=np.minimum(0,C[:,7])
    def pad(x):return x+bytes(-len(x)%16)
    data=pad(A.tobytes())+pad(np.hstack([colors.round().astype('B'),C.view('B')]).tobytes())+np.vstack([D,np.tile(D[W[n:].indices[0]],(N-n,1))]).tobytes()
    pre,rest=s.split('    vertices:\n',1)
    verts,rest=rest.split('    shapes:\n')
    shapes,rest=rest.split('    channels:\n')
    blocks=verts.split('    - vertex: ')[1:]
    new=[];desc=''
    for frame,part in enumerate(shapes.split('    - firstVertex: ')[1:]):
        start,count=map(int,re.findall(r'\d+',part)[:2])
        first=len(new);values=np.zeros((n,9))
        for block in blocks[start:start+count]:
            new.append(block)
            values[int(block.split('index: ')[1])]=[float(q) for q in re.findall(r'\b[xyz]: ([^,}]+)',block)]
        # 위쪽 속눈썹의 닫힘 높이를 접촉선 쪽으로 모은다. 좌우 윙크에도 같은 곡선을 적용한다.
        if frame in (2,3,4):
            u=np.abs(v[:,0])
            contact=1507.45+.0078*(u-28)**2
            dist=v[:,2]+1000*values[:,2]-contact
            w=ramp(16,28,u)*ramp(63,52,u)*ramp(1,7,-1000*values[:,2])*ramp(16,7,dist)
            values[:,2]-=.00054*w*np.maximum(0,dist-.45)
            for k in range(count):
                block=new[first+k]
                i=int(block.split('index: ')[1])
                if w[i]>0 and dist[i]>.45:
                    new[first+k]=re.sub('z: [^}]+','z: %.9g'%values[i,2],block,count=1)
        for i,vals in enumerate(W[n:]@values,n):
            if not vals.any():continue
            new.append(('{x: %.9g, y: %.9g, z: %.9g}\n      normal: {x: %.9g, y: %.9g, z: %.9g}\n      tangent: {x: %.9g, y: %.9g, z: %.9g}\n      index: %d\n')%(*vals,i))
        desc+=f'    - firstVertex: {first}\n      vertexCount: {len(new)-first}\n      hasNormals:'+part.split('      hasNormals:')[1]
    pre=pre.replace('indexCount: 91134','indexCount: '+str(F.size)).replace('vertexCount: 30500','vertexCount: '+str(N))
    rest=re.sub('m_IndexBuffer: .*','m_IndexBuffer: '+F.astype('<u2').tobytes().hex(),rest)
    rest=re.sub('_typelessdata: .*','_typelessdata: '+data.hex(),rest).replace('m_DataSize: '+str(len(b)),'m_DataSize: '+str(len(data))).replace('m_VertexCount: 30500','m_VertexCount: '+str(N))
    final=pre+'    vertices:\n'+''.join('    - vertex: '+a for a in new)+'    shapes:\n'+desc+'    channels:\n'+rest
    assert final.count('    - name: ')==28
    return final
