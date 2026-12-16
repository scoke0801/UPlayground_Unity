part('01 Portrait')
profile=[(38,3,-5,6),(45,21,-25,26),(58,32,-37,37),(75,36,-42,40),(86,36,-42,39),(96,34.6,-40.5,37),(103,33.3,-40.9,34),(108,31.6,-40.2,32),(114,28.3,-39.5,27),(119,24.1,-38.5,21),(124,17.8,-36.7,12),(129,10.2,-35.4,-4),(132,5.3,-34.7,-18),(133.4,2.6,-33.2,-25),(133.9,.55,-30,-29)]
profile=list(smooth(profile,6))
def section(y):
    for a,b in zip(profile,profile[1:]):
        if y<=b[0]:return [i+(j-i)*(y-a[0])/(b[0]-a[0]) for i,j in zip(a[1:],b[1:])]
    return profile[-1][1:]
def face(x,y):
    w,f,b=section(y)
    g=lambda a,h,u,v:exp(-((abs(x)-a)/u)**2-((y-h)/v)**2)
    return f+(b-f)*.5*(1-max(0,1-(x/w)**2)**.39)-3.65*g(0,105.9,3.15,3.75)-1.82*g(0,101,4.1,8.5)-1.41*g(0,117.7,5.4,1.96)-.94*g(0,120.15,4.1,1.32)+1.05*g(16,94,9,5)-1.12*g(18,105,10,7)
rows=[]
for y in [38,42,45,50,54,58,65,70,75,79,82,84,86,88,*range(89,126),127,129,130,132,133,133.4,133.9]:
    w,f,b=section(y);row=[]
    for i in range(72):
        t=tau*(18-i)/72;x=w*sin(t)
        row.append((x,face(x,y) if cos(t)>=0 else (b+f)/2-(b-f)/2*cos(t),y))
    rows.append(row)
# 두 눈과 입의 사각 격자를 고리형 쿼드로 바꿔 안쪽으로 잇는다.
def portrait(rows):
    n=72
    vs=sum(rows,[]);fs=[]
    idx=lambda j,i:j*n+i%n
    def span(y):return min(range(len(rows)),key=lambda j:abs(rows[j][0][2]-y))
    patches=[(7,17,span(86),span(105),17,95.2,10.15,4.95),(19,29,span(86),span(105),-17,95.2,10.15,4.95),(14,22,span(113),span(123),0,118.4,4.55,1.28)]
    for j in range(len(rows)-1):
        for i in range(n):
            if any(a<=i<b and h<=j<k for a,b,h,k,*_ in patches):continue
            fs.append([idx(j,i),idx(j,i+1),idx(j+1,i+1),idx(j+1,i)])
    for a,b,h,k,cx,cy,w,r in patches:
        edge=[idx(h,i) for i in range(a,b)]+[idx(j,b) for j in range(h,k)]+[idx(k,i) for i in range(b,a,-1)]+[idx(j,a) for j in range(k,h,-1)]
        border=[vs[i] for i in edge]
        for u in [.28,.57,.79,.93,1,1.22,1.5,1.77,1.96]:
            ring=[]
            for x0,d0,y0 in border:
                theta=atan2((y0-cy)/r,(x0-cx)/w)
                xx=cx+w*cos(theta);yy=cy+r*sin(theta)
                if cx:yy-=.135*(abs(xx)-17)
                x=x0*(1-u)+xx*u if u<=1 else cx+(xx-cx)*(2-u)
                y=y0*(1-u)+yy*u if u<=1 else cy+(yy-cy)*(2-u)
                d=face(x,y)-(.29 if cx else .13)*exp(-((u-.93)/.12)**2)
                ring.append(len(vs));vs.append((x,d,y))
            fs.extend((edge[i-1],edge[i],ring[i],ring[i-1]) for i in range(len(ring)))
            edge=ring
        fs.append(edge); 
    fs.extend([list(range(n)),list(range((len(rows)-1)*n,len(rows)*n))])
    used=sorted(set(i for f in fs for i in f));remap={v:i for i,v in enumerate(used)}
    ob=mesh('Face',skin,[vs[i] for i in used],[[remap[i] for i in f] for f in fs])
    me=ob.data;uv=me.uv_layers.new()
    for p in me.polygons:
        us=[]
        for j in p.loop_indices:
            x,d,y=vs[used[me.loops[j].vertex_index]]
            w,l,h=section(y)
            t=atan2(x,(h+l)/2-d)/tau+.5
            us.append((j,t,(y-38)/96))
        wrap=max(q[1] for q in us)-min(q[1] for q in us)>.5
        for j,u,v in us:uv.data[j].uv=(1 if wrap and u<.5 else u,v)
    return ob
head=portrait(rows)
dark='301e2b'
def line(name,c,ps,lift=.7):
    return tube(name,c,[(x,face(x,y)-lift,y,r) for x,y,r in ps],7)
for s in [-1,1]:
    oval('Ear',skin,(34*s,-2,99),(5,5,9))
    oval('Concha','da978c',(36*s,-5,99),(2.6,2.6,5))
    tube('Helix',skin,[(s*x,d,y,r) for x,d,y,r in [(34,-7,96,1),(37,-7,93,1.2),(39,-5,96,1.1),(38,-5,101,1),(35,-6,105,.5)]])
    part('Eye.L' if s>0 else 'Eye.R')
    def lens(name,c,cx,cy,w,h,z,almond=False):
        rows=[]
        for r in [.025,.43,.8,1,.91,.08]:
            row=[]
            for i in range(26):
                t=tau*i/26
                x=cx+w*r*cos(t);y=cy+h*r*sin(t)
                if almond:y+=-.14*(x-17)+.005*(x-17)**2
                bulge=max(0,1-((x-17)/11)**2-((y-95.8)/6.5)**2)
                row.append((s*x,face(x,y)-.36-z*.63-bulge*1.38+(3 if len(rows)>3 else 0),y))
            rows.append(row)
        return rings(name,c,rows)
    lens('Sclera','fff9f6',17,95.6,10.1,5.02,0,True)
    lens('Limbus','412d48',16.7,95.35,5.35,5.28,.23)
    lens('Iris','815977',16.7,95.65,4.65,4.72,.43)
    lens('Light','cc98ad',16.7,97.65,4.08,2.85,.61)
    lens('Pupil','372539',16.7,94.15,2.24,3.68,.83)
    for x,y,r in [(16.7-2.65*s,93.8,1.02),(16.7+2.6*s,98.1,.54),(16.7-1.45*s,99,.29)]:
        oval('Catchlight','ffffff',(x*s,face(x,y)-2.65,y),(r,.48,r),9,5)
    for name,c,pts,z in [
        ('Upper lid',dark,[(6.6,96.4,.09),(10,92.9,.72),(16,90.96,1.19),(22,90.28,1.57),(26,90.98,1.32),(30.3,89.24,.04)],2.17),
        ('Wing',dark,[(23,91.5,1.08),(26.4,92.65,1.06),(30.1,90.4,.06)],1.55),
        ('LashTip',dark,[(21.8,90.5,.48),(23.5,87.82,.03)],2),('Tail',dark,[(26,91,.61),(28.2,88.1,.03)],2),('Lash',dark,[(24,91.6,.85),(26,89,.06)],2),
        ('Lower lid','985c60',[(10,100,.03),(18,100.85,.17),(24,98.6,.36),(27,94,.58)],.73),
        ('Fold','ae6e6d',[(7,92,.05),(13,88.6,.32),(20,88,.16),(24,88.7,.04)],.5),
        ('Brow','412a32',[(7,85,.25),(13,83,.85),(21,82.4,.84),(28,83.55,.04)],.72)]:
        line(name,c,[(s*x,y,r) for x,y,r in pts],z)
    for i in range(0):line('Flush','f39f99',[(s*(18+i*2),104,.21),(s*(16.9+i*2),105.7,.08)],.45)
part('Lips')
line('Lip','d67e7a',[(-4.6,118.8,.05),(-2,118.1,.44),(0,118.35,.45),(2,118.1,.44),(4.6,118.8,.05)],.57)
oval('Mouth','702e3a',(0,-40.6,118.6),(4.2,.28,.26),24,10)
line('Gloss','fffafb',[(-1,120.4,.05),(0,120.45,.33),(1,120.4,.04)],.4)
