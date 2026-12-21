"""build.py에서 craft_only=True로 이 네 종을 선택한다. craft_targets로 부분 재생성 가능."""
crafted={'uncommon_hp_potion','rare_hp_potion','FisherWaterStone','SaltSack'}

def rope(k,path,r=.046,closed=False):
    # 단면의 봉우리 셋을 진행 방향으로 비틀어 실제 꼬임과 골을 만든다.
    pts=list(map(Vector,path))
    n,m=9,len(pts)
    off=len(V)
    length=0
    side=None
    for j,p in enumerate(pts):
        if j:length+=(p-pts[j-1]).length
        a=pts[(j+1)%m] if closed else pts[min(m-1,j+1)]
        b=pts[j-1] if closed else pts[max(0,j-1)]
        axis=(a-b).normalized()
        up=axis.cross(side if side is not None else axis.orthogonal()).normalized()
        side=up.cross(axis)
        twist=length/(r*3)
        for i in range(n):
            t=tau*i/n
            V.append(p+(cos(t)*side+sin(t)*up)*r*(1+.16*cos(3*t+twist*3)))
    for j in range(m if closed else m-1):
        for i in range(n):
            ids=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
            face([off+a%m*n+b%n for a,b in ids],[(b/n,abs((a%16)/8-1)) for a,b in ids],k,True)
    if not closed:
        for j in [0,m-1]:
            seq=list(range(n))[::1 if j else -1]
            face([off+j*n+i for i in seq],[(.5+.45*cos(tau*i/n),.5+.45*sin(tau*i/n)) for i in seq],k)

def band(k,z,r,w,tilt=0):
    rope(k,[(r*cos(t),r*sin(t),z+tilt*cos(t)) for t in [tau*i/52 for i in range(52)]],w,True)

def tassel(p,d):
    p=Vector(p)
    d=Vector(d).normalized()
    orb(5,p,(.054,.055,.059),n=8,l=5)
    for i in range(8):
        t=tau*i/8
        line(5,p,p+d*(.139+.025*cos(3*t))+Vector((.058*cos(t),.046*sin(t),0)),.017,.013,n=5)

def bottles_craft(square):
    # 원형 병과 모서리를 깎은 사각 병의 액면, 굴절 띠, 바닥을 별도 단면으로 구성한다.
    if square:
        section=[]
        for j in range(4):
            for m in range(5):
                t=j*pi/2+m*pi/8
                section.append((.824*(1 if j in (0,3) else -1)+.176*cos(t),.824*(1 if j<2 else -1)+.176*sin(t)))
        rows=[(-.962,.876,12),(-.941,.951,12),(-.898,1,13),(-.796,1,12),(-.762,1,2),(.083,1,2),(.137,1,2),(.17,.996,12),(.215,.932,12),(.315,.656,12),(.377,.516,12)]
        radius=.64
    else:
        section=[(cos(t),sin(t)) for t in [i*tau/32 for i in range(32)]]
        rows=[(-.96,.447,12),(-.925,.542,13),(-.826,.711,12),(-.776,.778,12),(-.646,.891,2),(-.422,.989,2),(-.208,1,2),(-.028,.941,2),(.041,.902,2),(.094,.851,2),(.139,.802,12),(.264,.633,12),(.37,.398,12),(.415,.299,12),(.51,.272,12)]
        radius=.751
    n=len(section)
    for z,w,k in rows:
        for x,y in section:
            V.append(Vector((x*w*radius,y*w*radius,z)))
    for j in range(len(rows)-1):
        for i in range(n):
            ids=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
            # 각 면의 방향에 따라 좌우로 대칭 전개해 닫힘선을 피한다.
            def uv(a,b):
                u=(abs(1-(b%10)/5) if square else abs(1-2*b/n))
                if k==2:
                    t=(rows[a][0]+.796)/.933 if square else (rows[a][0]+.776)/.87
                    return ((b-i) if square else u, .08+1.01*t)
                return (u,(rows[a][0]+1)/1.55)
            k=rows[j+1][2]
            if square and k==2 and i%5!=4:k=12
            face([a*n+b%n for a,b in ids],[uv(a,b) for a,b in ids],k,True)
    for j in (0,len(rows)-1):
        ids=list(range(n))[::1 if j else -1]
        face([j*n+i for i in ids],[(.5+.456*section[i][0],.5+.456*section[i][1]) for i in ids],12)
    loft(12,[(.351,.256),(.423,.243),(.697,.231),(.722,.294),(.763,.313),(.813,.31),(.834,.268)],24)
    loop(1,(0,0,.761),.306,.014,n=24)
    loop(13,(0,0,.821),.29,.014,n=24)
    loft(0,[(.809,.205),(.974,.243),(.998,.227)],20,noise=.022)
    if square:
        loft(3,[(.345,.423),(.37,.417),(.47,.349),(.558,.296),(.59,.264),(.648,.268)],32)
        for z,r in [(.358,.42),(.404,.397),(.564,.29),(.635,.27)]:
            loop(4,(0,0,z),r,.015,n=24)
        for j in range(12):
            a=j*tau/12
            pts=[]
            for i in range(9):
                t=tau*i/8
                r=.355-.034*sin(t)
                b=a+.178*cos(t)
                pts.append((r*cos(b),r*sin(b),.487+.045*sin(t)))
            tube(4,pts,.012,5)
        save('rare_hp_potion',(0,0,.785))
    else:
        band(5,.513,.251,.042,.016)
        band(5,.597,.25,.045,-.023)
        orb(5,(-.185,.208,.566),(.091,.081,.089),n=9,l=5)
        path=[(-.19,.213,.56),(-.203,.225,.512),(-.207,.245,.457),(-.219,.277,.391),(-.244,.343,.349),(-.256,.425,.27),(-.27,.502,.2),(-.294,.573,.105),(-.31,.631,.022),(-.331,.684,-.074)]
        rope(5,path,.026)
        tassel(path[-1],(-.16,.3,-1))
        path=[(-.206,.179,.58),(-.258,.156,.574),(-.322,.157,.55),(-.389,.171,.527),(-.448,.173,.495),(-.502,.174,.454)]
        rope(5,path,.026)
        tassel(path[-1],(-.65,.04,-.76))
        save('uncommon_hp_potion')

def sinker():
    # 관통 구멍에서 외곽으로 펼쳐 앞뒤 돌 표면과 구멍 내벽을 하나로 잇는다.
    n=48
    steps=[0,.043,.14,.33,.56,.76,.9,.97,1]
    def stone(x,z):
        return .497*sqrt(max(0,1-z*z-(x/(.82*(1-.233*z)))**2))
    rings=[]
    for s in (1,-1):
        side=[]
        for j,t in enumerate(steps):
            if s==-1 and t==1:
                side.append(rings[0][-1])
                continue
            row=[]
            for i in range(n):
                a=tau*i/n
                z=.529*(1-t)+(.168*(1-t)+t)*sin(a)
                x=cos(a)*(.168*(1-t)+t*.82*(1-.233*sin(a)))
                y=s*stone(x,z)*(1 if j else .83)
                if t==1:y=0
                row.append(len(V))
                V.append(Vector((x,y,z)))
            side.append(row)
        rings.append(side)
        for a,b in zip(side,side[1:]):
            for i in range(n):
                u=(i+1)%n
                ids=[a[i],a[u],b[u],b[i]][::s]
                face(ids,[(.5+.53*V[l].x,.5+.48*V[l].z) for l in ids],7,True)
    for i in range(n):
        j=(i+1)%n
        a,b=rings[0][0],rings[1][0]
        face([a[j],a[i],b[i],b[j]],[(i/n,0),((i+1)/n,0),((i+1)/n,1),(i/n,1)],15)
    # 같은 표면 식을 따라 띠 두 줄을 감아 돌을 가로지르지 않도록 한다.
    for s in [-1,1]:
        pts=[]
        for j in range(80):
            t=tau*j/80
            z=-.372+s*.55*cos(t)
            d=sqrt(1-z*z)
            lift=.035+(.087*abs(sin(t))**22 if s==1 else 0)
            pts.append(((.82*(1-.233*z)*d+lift)*cos(t),(.497*d+lift)*sin(t),z))
        rope(6,pts,.057,True)
        pts=[]
        for j in range(21):
            a=.178+1.388*j/20
            pts.append((s*(.82*(1-.233*sin(a))+.048)*cos(a),0,1.044*sin(a)))
        rope(6,pts,.056)
        orb(6,(s*.807,0,.174),(.102,.094,.099),n=8,l=5)
        loop(6,(0,s*.547,-.372),.087,.038,(pi/2,.44,0),.83,n=14)
    path=[(0,.077,1.123),(0,.148,1.018),(0,.249,.94),(0,.348,.843),(0,.431,.753),(0,.468,.663),(0,.48,.598),(0,.441,.552),(0,.353,.526),(0,.206,.517),(0,.094,.513)]
    rope(6,path+[(0,0,.51)]+[(x,-y,z) for x,y,z in path[::-1]],.071)
    band(5,1.087,.136,.058,.025)
    band(6,1.163,.125,.061,-.038)
    pts=[]
    for j in range(46):
        t=tau*j/45
        pts.append((-.229*sin(t)-.24*(1-cos(t)),.064*sin(t),1.148+.227*(1-cos(t))-.085*sin(t)))
    rope(6,pts,.056)
    save('FisherWaterStone')

def salt():
    # 오므린 입구를 한 겹 뒤집어 목 안쪽까지 잇는다.
    rows=[(-.777,.635),(-.72,.793),(-.589,.787),(-.43,.716),(-.291,.678),(-.072,.612),(.17,.516),(.365,.342),(.445,.22),(.548,.215),(.64,.29),(.75,.381),(.887,.473),(.928,.472),(.92,.437),(.87,.405),(.753,.321),(.618,.212),(.521,.109)]
    n=48
    for j,(z,r) in enumerate(rows):
        for i in range(n):
            a=tau*i/n
            wrinkle=.074+.11*max(0,z)
            wave=sin(a*8+.58*z)+.51*sin(5*a-2*z)+.21*cos(14*a+z)
            d=r*(1+wrinkle*wave*(.47 if z<.1 else .82))
            heave=.048*sin(4*a+1)+.036*cos(7*a)
            za=z+(heave if j>=11 else (0 if j==0 else .016*sin(4*a)))
            if 13<=i<=20 and j==3:
                za+=.083*sin((i-13)*pi/7)-.082
            V.append(Vector((d*cos(a)*1.082-.07*z,d*sin(a)*.88,za)))
    for j in range(len(rows)-1):
        for i in range(n):
            if 13<=i<20 and 1<=j<3:continue
            ids=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
            if 1<=i<13 and j<6:
                k=9
                uv=[(-.09+1.18*(b-1)/12,(rows[a][0]+.777)/.947) for a,b in ids]
            else:
                k=8
                uv=[(abs(1-(b%24)/12),abs(1-a/10)) for a,b in ids]
            face([a*n+b%n for a,b in ids],uv,k,True)
    for j in [0,len(rows)-1]:
        ids=list(range(n))[::1 if j else -1]
        face([j*n+i for i in ids],[(.5+.45*cos(tau*i/n),.5+.45*sin(tau*i/n)) for i in ids],8 if j==0 else 11)
    # 터진 부분의 두꺼운 마포 가장자리 아래에서 소금 더미가 시작한다.
    tube(8,[V[a*n+b] for a,b in [(1,13),(2,13)]+[(3,b) for b in range(13,21)]+[(2,20),(1,20)]],.028)
    orb(11,(-.30,.472,-.584),(.337,.19,.152),(0,.0,.50),n=16)
    orb(10,(-.332,.58,-.622),(.302,.281,.161),(0,.0,.52),n=11,noise=.17,smooth=False)
    # 결정이 안쪽에서는 높게 뭉쳤다가 바깥으로 갈수록 비대칭으로 흩어진다.
    for j in range(126):
        t=j*2.4
        d=sqrt(j/126)
        u=.34*d*cos(t)*(1+.16*cos(3*t))
        v=.429*d*sin(t)
        r=random.uniform(.046,.086)
        p=Vector((-.397,.734,-.774+r*.63))+Euler((0,0,.52)).to_matrix()@Vector((u+.084*v,v,max(0,.169*(1-d*d)-.28*v)))
        loft(10,[(-r*.69,r*.72),(0,r),(r*.77,.73*r)],5,p,(.5*sin(j),.44*cos(t),j*.82),noise=.17,smooth=False)
    band(5,.514,.26,.045,.041)
    band(5,.45,.254,.043,-.024)
    orb(5,(-.188,.193,.46),(.102,.076,.095),n=9,l=4)
    rope(5,[(-.17-.225*(1-cos(t)),.198+.09*sin(t),.47+.103*sin(t)-.076*(1-cos(t))) for t in [tau*j/32 for j in range(33)]],.033)
    path=[(-.173,.207,.455),(-.154,.276,.411),(-.132,.353,.324),(-.112,.417,.247),(-.106,.484,.149),(-.114,.531,.068)]
    rope(5,path,.029)
    tassel(path[-1],(.17,.28,-1))
    save('SaltSack')

def make_craft():
    random.seed(207)
    bottles_craft(False)
    bottles_craft(True)
    sinker()
    salt()
