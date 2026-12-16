from mathutils.bvhtree import BVHTree
def transfer(tag):
    cage(tag)
    eyes()
    # 복셀 조각 표면과의 거리장을 대칭으로 평균하고 볼과 턱의 국소 굴곡만 평활화한다.
    bm=bmesh.new()
    bm.from_mesh(master.data)
    tree=BVHTree.FromBMesh(bm)
    bm.free()
    m=head.data
    deltas=[]
    around=[[] for _ in m.vertices]
    for e in m.edges:
        a,b=e.vertices;around[a].append(b);around[b].append(a)
    for v in m.vertices:
        p=v.co.copy();r=Vector((-p.x,p.y,p.z))
        u=tree.find_nearest(p)[0];w=tree.find_nearest(r)[0]
        w.x=-w.x
        deltas.append((u+w)*.5-p)
    for _ in range(9):
        deltas=[d*.36+sum((deltas[i] for i in ids),Vector())*(.64/len(ids)) for d,ids in zip(deltas,around)]
    for v,delta in zip(m.vertices,deltas):
        x,d,y=pt(v.co)
        front=max(0,min(1,(-d-5)/18))
        protect=max(q(x,y,17,95,12,7)**.46,q(x,y,0,118,8,3)**.52)
        v.co+=delta*(1-front*protect)*(.97-.31*q(x,y,0,129,10,5))
    m.update()
    for ob in sc.objects:
        if ob.type!='MESH':continue
        label=ob['part']
        for v in ob.data.vertices:
            x,d,y=pt(v.co);sign=copysign(1,x)
            if d< -18:
                # 안쪽과 바깥쪽 눈구석의 높이 차를 남기고 눈의 세로 폭만 줄인다.
                u=exp(-((y-95.3)/8.95)**4-((abs(x)-17)/13)**6)
                y+=u*((95.56-.119*(abs(x)-17)-y)*.113+.17)
                d+=u*.32
                if label in ['Sclera','Limbus','Iris','Pool','Pupil','Glint']:
                    r=((abs(x)-16.9)/10)**2+((y-95.35)/5.15)**2
                    d+=.52*max(0,1-r)
                    if label!='Sclera':
                        x=sign*(16.39+(abs(x)-16.25)*1.086)
                        y=95.16+(y-95.02)*1.073
                        d+=.43*(abs(x)-abs(pt(v.co)[0]))-.13
                if label in ['Brow']:
                    y+=.68-.42*(abs(x)-17)/12
                    d-=.16
                # 입술의 가장자리를 얕게 접고 턱 아래에서 목으로 이어지는 각도를 잡는다.
                if ob==head:
                    d+=.36*q(x,y,3.8,118,3.9,2.2)
                if label=='Cupid':d+=.18
                y-=.53*q(x,y,4.8,118.5,1.9,2.4)
                y+=.42*q(x,y,0,118.5,3,2)
                d-=.34*q(x,y,0,126,6,4)
            if label in ['Pinna','Antihelix']:
                x+=sign*1.13;d-=1.32
            v.co=world((x,d,y))
        ob.data.update()
    # 완만하게 퍼지는 면 흐름을 유지한다.
    for i in range(5):
        ps=[v.co.copy() for v in m.vertices]
        for v,adj in zip(m.vertices,around):
            x,d,y=pt(v.co)
            r=.36*q(x,y,0,129,20,6)+.2*q(x,y,22,111,15,7)
            if d< -26:r+=.24*q(x,y,4.6,118,3,1.9)
            v.co=ps[v.index].lerp(sum((ps[j] for j in adj),Vector())/len(adj),min(.55,r))
    m.update()
