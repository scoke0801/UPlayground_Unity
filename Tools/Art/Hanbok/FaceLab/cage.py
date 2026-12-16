# 단면마다 이마·관자·후두부 폭과 깊이를 독립적으로 보간한다.
def cubic(pts,y):
    for j,(p,b) in enumerate(zip(pts,pts[1:])):
        if y<=b[0]:
            a=pts[max(0,j-1)];d=pts[min(len(pts)-1,j+2)]
            h=b[0]-p[0];t=max(0,(y-p[0])/h)
            return [(1-3*t*t+2*t**3)*p[k]+(3*t*t-2*t**3)*b[k]+t*(1-t)**2*h*(b[k]-a[k])/(b[0]-a[0])-(1-t)*t*t*h*(d[k]-p[k])/(d[0]-p[0]) for k in range(1,len(p))]
    return pts[-1][1:]
skull=[(34,.4,1.6,2.4),(34.6,5.7,-4,8),(36,10.8,-10,14),(40,18.8,-19.5,24),(47,26.3,-29,32),(58,32.6,-37.3,40.2),(69,35.3,-41,43.5),(78,35.8,-42.15,43.8),(85,35.55,-42.1,42.9),(93,35.15,-40.55,40.2),(99,34.8,-40.8,36.8),(104,33.95,-41.05,33.5),(109,32.28,-40.6,28.6),(114,29.45,-39.75,21.4),(118,25.86,-39.0,13.8),(122,20.73,-37.72,5),(127,13.05,-36.08,-7),(131,6.63,-35.4,-17),(133,3.22,-34.5,-24),(133.76,.38,-31.75,-30.4)]
def surface(x,y):
    w,f,b=cubic(skull,y)
    z=f+(b-f)*.5*(1-max(0,1-(x/w)**2)**.43)
    # 눈썹뼈에서 눈확으로, 콧대에서 코끝과 인중으로 흐르는 깊이
    def g(a,h,u,v):return q(x,y,a,h,u,v)
    return z-.74*g(15,84,10,4.8)+1.82*g(17,94.1,10.7,6.7)-1.36*g(18,105,11,7.5)-1.8*g(0,100,4,8)-3.86*g(0,105.75,2.94,3.15)-.56*g(2.68,107.2,1.55,1.25)+.26*g(0,111.4,1.65,2.22)-.71*g(0,117,6.4,3.7)-.66*g(0,126.4,7.7,4.2)
def eyelid(t):
    c=cos(t);s=sin(t)
    x=16.9+10.2*c
    mid=95.45-1.52*c-.42*(1-c*c)
    return x,mid+copysign(abs(s)**1.18,s)*(5.32 if s>0 else 4.27)*(1+.095*c)
def lip(t):
    c=cos(t);s=sin(t)
    return 4.52*c,118.58+.29*c*c-.14*exp(-((abs(c)-.39)/.24)**2)+s*.13
def cage(tag):
    global head
    init(tag)
    part('Sculpt base')
    n=96
    levels=[34,34.25,34.6,35.2,36,37.3,39,41,43,46,49,52,55,58,61,64,67,70,73,76,79,81,83,85,87,89,91,93,95,97,99,101,103,105,106,107,108,109,110,111,112,113,114,115,116,117,118,119,120,121,122,123,124,125,126,127,128,129,130,131,132,132.6,133,133.4,133.62,133.76]
    V=[];F=[]
    # 앞면에 정점을 더 배분해 코 근방의 곡률을 확보한다.
    for y in levels:
        w,f,b=cubic(skull,y)
        for i in range(n):
            t=tau*i/n
            if i>n/2:t-=tau
            t-=.172*sin(2*t)
            x=w*sin(t)
            d=surface(x,y) if cos(t)>=0 else (f+b)*.5-(b-f)*.5*cos(t)
            V.append((x,d,y))
    def ix(j,i):return j*n+i%n
    patches=[(2,19,levels.index(85),levels.index(105),1),(-19,-2,levels.index(85),levels.index(105),-1),(-8,8,levels.index(113),levels.index(124),0)]
    for j in range(len(levels)-1):
        for i in range(-48,48):
            if any(a<=i<b and h<=j<k for a,b,h,k,s in patches):continue
            F.append((ix(j,i),ix(j,i+1),ix(j+1,i+1),ix(j+1,i)))
    for a,b,h,k,s in patches:
        edge=[ix(h,i) for i in range(a,b)]+[ix(j,b) for j in range(h,k)]+[ix(k,i) for i in range(b,a,-1)]+[ix(j,a) for j in range(k,h,-1)]
        border=[V[i] for i in edge]
        def linkring(vv):
            nonlocal edge
            ids=list(range(len(V),len(V)+len(vv)));V.extend(vv)
            F.extend((edge[i-1],edge[i],ids[i],ids[i-1]) for i in range(len(ids)))
            edge=ids
        coords=[]
        for i,(x,d,y) in enumerate(border):
            # 모서리를 중심으로 몰리던 정점을 등각 분할해 눈꺼풀 끝의 흐름을 편다.
            t=tau*(i-(b-a)-(k-h)*.5)/len(edge)
            if s<0:t=pi-t
            xx,yy=eyelid(t) if s else lip(t)
            coords.append((xx*(s or 1),yy,t))
        for u in [.19,.38,.57,.72,.835,.91,.964,1]:
            row=[]
            for (x0,_,y0),(xx,yy,t) in zip(border,coords):
                x=x0+(xx-x0)*u;y=y0+(yy-y0)*u
                if s:
                    lift=.85*exp(-((u-.925)/.151)**2)+.27*exp(-((u-.66)/.135)**2)-.21*exp(-((u-.78)/.066)**2)
                    lift*=.56+.44*abs(sin(t))
                else:
                    lift=(.96 if sin(t)<0 else 1.03)*exp(-((u-.816)/.149)**2)*abs(sin(t))**.66
                row.append((x,surface(x,y)-lift,y))
            linkring(row)
        for scale,dep in [(.998,.13),(1.018,.82),(1.02,2.4),(.82,3.5),(.38,4.15)]:
            row=[]
            for x,y,t in coords:
                cx,cy=(16.9*s,95.4) if s else (0,118.6)
                row.append((cx+(x-cx)*scale,surface(x,y)+dep,cy+(y-cy)*scale+(0 if s else sin(t)*dep*.39)))
            linkring(row)
        pole=len(V);V.append((16.9*s,-31 if s else -35,95.38 if s else 118.6))
        for i in range(len(edge)):F.append((edge[i-1],edge[i],pole))
    for j,y,d in [(0,33.99,2),(len(levels)-1,133.78,-31.1)]:
        pole=len(V);V.append((0,d,y))
        for i in range(n):F.append((ix(j,i-1),ix(j,i),pole))
    used=sorted(set(i for f in F for i in f));lookup={i:j for j,i in enumerate(used)}
    head=mesh('Face',skin,[V[i] for i in used],[[lookup[v] for v in f] for f in F])
