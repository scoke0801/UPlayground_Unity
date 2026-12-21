"""build.py 전용 세부 조형. detail_only=True와 detail_targets로 선택한다."""
from math import sqrt, atan2
detailed=set(["legendary_hp_potion","companion_exp_potion","AnimalMeat","Item_Monster_Common_Fish","LakeHerb","Item_Monster_Leaft","Feather","Item_Monster_Common_Eye","unique_hp_potion"])
def tube(k,pts,w,n=6):
    pts=list(map(Vector,pts))
    z=len(V)
    side=None
    m=len(pts)-1
    for j,p in enumerate(pts):
        t=(pts[min(m,j+1)]-pts[max(0,j-1)]).normalized()
        b=t.cross(side if side is not None else t.orthogonal()).normalized()
        side=b.cross(t)
        r=w if isinstance(w,(float,int)) else w[j]
        for i in range(n):
            a=tau*i/n
            V.append(p+(side*cos(a)+b*sin(a))*r)
    for j in range(m):
        for i in range(n):
            ids=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
            face([z+a*n+b%n for a,b in ids],[(b/n,a/m) for a,b in ids],k,True)
    for j in [0,m]:
        ids=list(range(n)) if j else list(reversed(range(n)))
        face([z+j*n+i for i in ids],[(.5+.46*cos(tau*i/n),.5+.46*sin(tau*i/n)) for i in ids],k)

def bottles():
    for gold in [True,False]:
        metal=0 if gold else 1
        body=[(-.81,.34),(-.74,.54),(-.60,.67),(-.41,.76),(-.18,.794),(.02,.76),(.17,.66),(.29,.51),(.35,.32),(.41,.24),(.7,.22)] if gold else [(-1,.29),(-.94,.44),(-.8,.579),(-.65,.606),(-.51,.58),(-.34,.49),(-.16,.34),(.02,.21),(.13,.17),(.37,.138),(.69,.131),(.83,.14)]
        loft(2 if gold else 3,body,32)
        # 병의 옆 경계에서 두 UV가 같은 지점을 보도록 반원씩 펼친다.
        for u in range(len(U)-64):
            a,b=U[u]
            p=(a*4-(2 if gold else 3)-.1)/.8
            U[u]=(((2 if gold else 3)+.10+.8*(1-abs(2*p-1)))/4,b)
        if gold:
            base=[(-.90,.365),(-.88,.42),(-.845,.43),(-.81,.35),(-.76,.49),(-.69,.625),(-.565,.708)]
            lid=[(.312,.345),(.37,.33),(.43,.253),(.58,.25),(.65,.296),(.69,.37),(.748,.345),(.828,.18),(.87,.09),(.92,.128),(.97,.106),(1.06,.012)]
        else:
            base=[(-1.07,.291),(-1.04,.36),(-.985,.33),(-.92,.50),(-.81,.588)]
            lid=[(.65,.144),(.689,.184),(.73,.169),(.789,.16),(.842,.223),(.883,.201),(.946,.114),(.987,.076),(1.04,.013)]
        loft(metal,base,24)
        loft(metal,lid,18)
        for z,r in [base[1],base[-1],lid[1],lid[4],lid[5]]:
            loop(metal,(0,0,z),r,.022,n=18)
        for j in range(10):
            a=tau*j/10
            orb(metal,(.129*cos(a),.129*sin(a),.816 if gold else .927),(.053,.044,.101 if gold else .071),(.0,.66,a),n=6,l=3)
        if gold:
            for sign in [-1,1]:
                loop(0,(0,sign*.298,.473),.106,.028,(pi/2,0,0),1.27)
                orb(4,(0,sign*.299,.473),(.097,.082,.129))
                for s in [-1,1]:
                    # 중앙의 큰 깃을 양면의 짧은 덮깃이 감싼다.
                    if sign==-1:
                        for i in range(7):
                            q=i/6
                            start=Vector((s*(.593+.146*q),0,.08-.195*q))
                            end=Vector((s*(1.035+.074*sin(pi*q)-.107*q),0,.683-.83*q))
                            vec=end-start
                            loft(0,[(0,.046),(.24,.102),(.63,.107),(.87,.084),(.97,.054),(1,.021)],8,start,(0,atan2(vec.x,vec.z),0),(1,.9,vec.length))
                    for i in range(5):
                        q=i/4
                        orb(0,(s*(.762+.037*q),sign*.073,.203-.248*q),(.086,.065,.212-.077*q),(0,s*(.65+q*.68),0),7,4)
                    orb(0,(s*.709,sign*.165,.022),(.112,.102,.201),(0,-s*.41,0),8,5)
                    for i in range(3):
                        orb(0,(s*(.672+i*.066),sign*(.232-.03*i),-.187+i*.055),(.061,.064,.213),(0,-s*.49,0),7,4)
                    # 고리 모양 금세공을 병 표면을 따라 감싼다.
                    pts=[]
                    for j in range(15):
                        t=j/14
                        a=1.9*pi*t
                        x=s*(.27-(.201-.17*t)*cos(a))
                        z=-.583+.106*sin(a)*(1-t*.58)
                        y=sign*sqrt(max(.005,(.709+(z+.58)*.55)**2-x*x))
                        pts.append((x,y,z))
                    tube(0,pts,[.033-.016*j/14 for j in range(15)])
                    tube(0,[(0,sign*.567,.24),(s*.107,sign*.445,.33),(s*.259,sign*.408,.29),(s*.43,sign*.468,.191),(s*.555,sign*.486,.066),(s*.707,sign*.272,.026)],.038)
                orb(0,(0,sign*.715,-.539),(.063,.039,.138),n=7,l=4,smooth=False)
            save('legendary_hp_potion')
        else:
            for i in range(24):
                a=tau*i/24
                z=-.125+.068*cos(a)
                r=.346-.87*(z+.16)
                loop(1,(r*cos(a),r*sin(a),z),.051,.013,(pi/2 if i%2 else .66,0,a+pi/2),.76,n=7)
            for s in [-1,1]:
                tube(1,[(0,s*.315,-.124),(0,s*.405,-.214),(0,s*.497,-.313),(0,s*.566,-.418),(0,s*.591,-.51)],.021)
                for j in range(8):
                    a=tau*j/8
                    h=.183 if not j%2 else .119
                    loft(1,[(0,.061),(.26,.048),(1,.002)],4,(0,s*.591,-.533),(0,a,0),scale=(1,.66,h),smooth=False)
                orb(5,(0,s*.615,-.533),(.054,.037,.054))
                pts=[]
                for j in range(33):
                    t=tau*j/32
                    z=-.857+.095*cos(t*6)
                    r=.555+.7*(z+.857)
                    pts.append((r*cos(t),r*sin(t),z))
                if s==1:tube(1,pts,.026)
            save('companion_exp_potion')

def eye():
    # 앞면에만 홍채를 두고 뒷면은 흰자 혈관을 구면에 투영한다.
    n=48
    for s in [-1,1]:
        start=len(V)
        for j in range(18):
            a=pi/2*j/17
            for i in range(n):
                b=tau*i/n
                V.append(Vector((cos(b)*sin(a),s*cos(a),sin(b)*sin(a))))
        for j in range(17):
            for i in range(n):
                ids=[(j,i),(j+1,i),(j+1,i+1),(j,i+1)]
                if j==0:ids.pop()
                if s==1:ids.reverse()
                coords=[(cos(tau*b/n)*sin(pi/2*a/17),sin(tau*b/n)*sin(pi/2*a/17)) for a,b in ids]
                if j<13 and s==1:
                    uv=[(.5+.648*x,.5+.648*y) for x,y in coords]
                else:
                    uv=[(.5+.49*cos(tau*b/n)*a/17,.5+.49*sin(tau*b/n)*a/17) for a,b in ids]
                face([start+a*n+b%n for a,b in ids],uv,14 if j<13 and s==1 else 15,True)
    save('Item_Monster_Common_Eye')

def fish():
    # 등에서 배 방향으로 비늘 색이 바뀐다.
    shape=[(-1.107,.049,.028),(-1.03,.052,.06),(-.86,.041,.104),(-.57,.022,.189),(-.23,.018,.253),(.14,.022,.297),(.45,.031,.276),(.64,.061,.23),(.85,.084,.17),(1.035,.116,.089),(1.10,.128,.024)]
    n=24
    for x,z,r in shape:
        for i in range(n):
            a=tau*i/n
            V.append(Vector((x,.61*r*sin(a),z+r*cos(a))))
    for j in range(len(shape)-1):
        for i in range(n):
            ids=[(j,i),(j+1,i),(j+1,i+1),(j,i+1)]
            face([a*n+b%n for a,b in ids],[((shape[a][0]+1.3)/2.4,.5+.495*cos(tau*b/n)) for a,b in ids],10,True)
    for j in [0,len(shape)-1]:
        ids=list(range(n)) if j==0 else list(reversed(range(n)))
        face([j*n+i for i in ids],[(.5+.4*cos(tau*i/n),.5+.4*sin(tau*i/n)) for i in ids],10)
    def fin(p,q,r,bend):
        rays=[]
        for i in range(10):
            t=i/9
            pt=Vector(q).lerp(Vector(r),t)+Vector(bend)*sin(pi*t)
            rays.append(pt)
            line(11,p,pt,.021,.009,5)
        normal=(Vector(q)-Vector(p)).cross(Vector(r)-Vector(p)).normalized()
        start=len(V)
        for s in [-1,1]:
            V.extend([Vector(p)+normal*.013*s]+[ray+normal*.006*s for ray in rays])
        for i in range(9):
            for j in range(2):
                first=start+j*11
                face([first,first+i+1,first+i+2][::2*j-1],[(.48,.05),(i/9,.92),((i+1)/9,.92)][::2*j-1],11)
        for i in range(11):
            a,b=start+i,start+(i+1)%11
            face([a,b,b+11,a+11],[(0,.2),(1,.2),(1,.4),(0,.4)],11)
    fin((-.86,0,.04),(-1.35,0,.315),(-1.36,0,-.248),(.107,0,0))
    fin((.06,0,.249),(-.29,0,.485),(-.54,0,.217),(-.024,0,.032))
    fin((-.42,0,-.146),(-.71,0,-.272),(-.67,0,-.11),(-.059,0,0))
    for s in [-1,1]:
        fin((.498,.117*s,-.055),(.06,.235*s,-.115),(.14,.185*s,-.253),(-.07,.012*s,0))
        fin((-.043,.061*s,-.213),(-.242,.137*s,-.39),(-.134,.117*s,-.423),(-.016,0,0))
        orb(0,(.811,.094*s,.149),(.069,.027,.069))
        orb(6,(.811,.116*s,.149),(.048,.02,.05))
        orb(5,(.828,.136*s,.17),(.013,.008,.013),n=6,l=3)
        tube(6,[(.705,.067*s,.24),(.639,.129*s,.165),(.618,.146*s,.052),(.642,.124*s,-.047),(.697,.067*s,-.091)],[.004,.009,.009,.008,.003])
        tube(6,[(.90,.10*s,.045),(.972,.077*s,.058),(1.091,.019*s,.126)],.015)
    save('Item_Monster_Common_Fish',(0,-.31,0))

def steak():
    # 불균일한 지방 띠와 단면을 따로 펼친다.
    n=36
    rings=[(-.315,.80),(-.306,.92),(-.266,.977),(-.203,1),(.121,.997),(.203,.989),(.274,.957),(.308,.9),(.315,.8)]
    def planar(ids):
        return [(.5+.415*V[k].x,.5+.53*V[k].y) for k in ids]
    for j,(z,r) in enumerate(rings):
        for i in range(n):
            a=tau*i/n
            d=r*(1+.017*sin(5*a+.19*j)+.006*cos(7*a))
            V.append(Vector((d*(cos(a)+.126*cos(2*a)),d*.735*(sin(a)-.17*sin(2*a)),z+.033*d*cos(a)+(.044*sin(a+.34) if j==4 else 0))))
    for j in range(len(rings)-1):
        for i in range(n):
            ids=[j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i]
            uv=planar(ids) if j>=5 or j<=2 else [(.1+.8*abs(1-(q%12)/6),.08+.82*(rings[p][0]+.355)/.725) for p,q in [(j,i),(j,i+1),(j+1,i+1),(j+1,i)]]
            face(ids,uv,9 if j==4 else 8,True)
    for j in [0,len(rings)-1]:
        ids=[j*n+i for i in range(n)][::1 if j else -1]
        face(ids,planar(ids),8,True)
    for j in range(3):
        a=.42+.58*j
        line(12,(.14,.34,.29),Vector((.14,.34,.34))+Vector((cos(a),sin(a),.18))*.54,.017,.006,6)
        for i in range(12):
            p=Vector((.14,.34,.34))+Vector((cos(a),sin(a),.18))*.048*i
            for s in [-1,1]:
                b=a+s*.48
                line(12,p,p+Vector((.31*cos(b),.31*sin(b),.07)),.022,.002,5)
    save('AnimalMeat',(-.33,.11,-.24))

def blade(base,rot,w,h,plume=False,bunch=False):
    base=Vector(base)
    R=Euler(rot).to_matrix()
    n=40 if not bunch else 16
    def at(t,q):
        x=q*w*(.012+max(0,sin(pi*t))**(.59 if plume else .83))*(1.1-.27*t)
        return base+R@Vector((x+.125*t*t,.144*abs(x)+.096*t*t,h*t))
    for s in [-1,1]:
        seq=[]
        for j in range(n+1):
            t=j/n
            length=(.94 if j%2 else 1) if not plume else (.41 if j in ([6,19,27,33] if s==1 else [4,7,13,29,36]) else .96+.04*sin(13*j))
            rise=(.14 if plume else .045)*sin(pi*t)
            seq.append([(t,0),(t+rise*length,s*length)])
        for sign in [-1,1]:
            start=len(V)
            for row in seq:
                for t,x in row:
                    V.append(at(t,x)+R@Vector((0,.009*sign,0)))
            for i in range(n):
                ids=[(i,0),(i,1),(i+1,1),(i+1,0)][::-s*sign]
                face([start+j*2+a for j,a in ids],[(.5+.47*seq[j][a][1],seq[j][a][0]*1.075) for j,a in ids],13 if plume else 12,True)
        d=2*(n+1)
        for j in range(n):
            k=start+j*2+1
            face([k,k-d,k+2-d,k+2][::s],[(.97,0),(.99,0),(.99,1),(.97,1)],13 if plume else 12)
        if not plume and not bunch:
            for j in range(6):
                t=.068+j*.116
                tube(12,[at(t,0)-Vector((0,.011,0)),at(t+.054,.39*s)-Vector((0,.012,0)),at(t+.17,.78*s)-Vector((0,.012,0))],[.014,.011,.004],5)
    tube(5 if plume else 12,[at(j/10,0) for j in range(11)],[.031-.0028*j for j in range(11)],7)

def botanical():
    for plume in [False,True]:
        blade((0,0,-.68),O,.32 if plume else .55,1.94 if plume else 1.66,plume)
        line(5 if plume else 12,(0,0,-1.1),(0,0,-.66),.034)
        save('Feather' if plume else 'Item_Monster_Leaft',(.18,.56,0))
    for j in range(12):
        a=2.4*j
        r=.11+.014*j
        p=Vector((r*cos(a),r*sin(a),-.09+.06*cos(4*a)))
        line(12,(.08*cos(a),.08*sin(a),-.58),p,.031)
        blade(p,(0,.09+.108*j,a),.14+.05*cos(j),1.21-.034*j,bunch=True)
        pts=[Vector((cos(a)*(.048+.046*i)+.064*sin(i*2+j),sin(a)*(.057+.044*i),-.50-.112*i-.045*sin(j*i))) for i in range(6)]
        tube(7,pts,[.041,.032,.025,.019,.014,.003],5)
        line(7,pts[3],pts[4]+Vector((.16,0,-.14)),.013,.002,5)
    for j in range(3):
        loop(7,(0,0,-.427+.06*j),.165,.044,(.12,-.08,0))
    for j in range(4):
        p=Vector((-.57+j*.364,-.37,.548+.19*sin(2*j)))
        tube(12,[(0,-.083,-.38),p*.65,p],.016)
        for i in range(6):
            a=2.4*i
            q=p+Vector((.123*cos(a),.081*sin(a),.12+.044*cos(i)))
            line(12,p,q,.008,n=4)
            orb(5,q,(.042,.047,.041),n=6,l=3)
    save('LakeHerb')

def lotus_potion():
    # 작은 금테의 원주 해상도는 유지하고 단면만 줄인다.
    def trim(k,p,r,w,rot=O,aspect=1,n=20):
        start=len(V)
        R=Euler(rot).to_matrix()
        m=5
        for i in range(n):
            t=tau*i/n
            for j in range(m):
                a=tau*j/m
                d=r+w*cos(a)
                V.append(Vector(p)+R@Vector((d*cos(t),d*sin(t)*aspect,w*sin(a))))
        for i in range(n):
            for j in range(m):
                ids=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
                face([start+a%n*m+b%m for a,b in ids],[(a/n,b/m) for a,b in ids],k,True)
    # 몸통의 육각 단면마다 모서리를 잘라 금테 안쪽으로 유리 반사 폭을 남긴다.
    def radial(angle,r,z):
        return Vector((cos(angle)*r,sin(angle)*r,z))
    def radius(z):
        if z<=-.375:return .492+(z+.904)*.684
        if z<=.113:return .854-(z+.375)*.414
        return .652-(z-.113)*1.67
    corners=[radial(i*tau/6,1,0) for i in range(6)]
    rows=[(-.904,0),(-.852,5),(-.794,2),(-.38,2),(-.043,2),(.018,2),(.029,5),(.091,5),(.119,5),(.213,5),(.311,5)]
    for z,k in rows:
        r=radius(z)
        for j in range(6):
            for s in (-1,1):
                V.append((corners[j]*.946+corners[(j+s)%6]*.054)*r+Vector((0,0,z)))
    for m,(z,k) in enumerate(rows[1:]):
        for i in range(12):
            ids=[(m,i),(m,i+1),(m+1,i+1),(m+1,i)]
            uv=[(.06+.88*(b-i),.07+.84*(rows[a][0]+.91)/1.23) for a,b in ids]
            if k==5 and z>.029:
                uv=[(.36+.17*(b-i),.39+.29*(rows[a][0]-.018)/.293) for a,b in ids]
            face([a*12+b%12 for a,b in ids],uv,k)
    for j in [0,len(rows)-1]:
        ids=list(range(12))[::1 if j else -1]
        face([12*j+i for i in ids],[(.5+.45*cos(tau*i/12),.5+.45*sin(tau*i/12)) for i in ids],0)

    # 넓은 금테는 육각 유리의 능선을 감싸며 밴드와 만나는 교차점에 작은 리벳을 둔다.
    for z,w in [(-.877,.046),(-.369,.033),(.118,.043),(.277,.024)]:
        pts=[radial(tau*j/6,radius(z),z) for j in range(7)]
        for a,b in zip(pts,pts[1:]):
            line(0,a,b,w,n=6)
    for j in range(6):
        a=j*tau/6
        pts=[radial(a,radius(z)-.006,z) for z in [-.878,-.375,.113,.312]]
        tube(0,pts,[.048,.051,.045,.031],7)
        for p,w in zip(pts,[.051,.068,.057,.035]):
            orb(0,p,(w,w,w*.92),n=6,l=3)
    loft(0,[(-.928,.418),(-.908,.465),(-.877,.449)],18)
    trim(0,(0,0,-.909),.446,.022,n=18)

    # 연꽃의 각 꽃잎은 앞면 능선과 끝이 올라간 가장자리를 함께 갖는다.
    def petal(start,tip,width,out,depth):
        axis=Vector(tip)-Vector(start)
        R=axis.cross(Vector(out)).normalized()
        normal=R.cross(axis).normalized()
        off=len(V)
        n=4
        width*=.87
        for t,w in [(0,.13),(.29,.79),(.59,1),(.81,.62),(1,.034)]:
            base=Vector(start)+axis*t+normal*(.012*sin(pi*t))
            for j in range(n):
                a=tau*j/n
                V.append(base+R*(w*width*sin(a))+normal*(depth*w*cos(a)))
        for j in range(4):
            for i in range(n):
                ids=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
                face([off+a*n+b%n for a,b in ids],[(abs(1-b/2),a/4) for a,b in ids],0)
        for j in [0,4]:
            ids=list(range(n))[::1 if j else -1]
            face([off+j*n+i for i in ids],[(.5+.48*cos(i*tau/n),.5+.48*sin(i*tau/n)) for i in ids],0)
    for s in [-1,1]:
        def front(x,z,d=.013):
            return (x,s*(radius(z)*.866+d),z)
        for x,z,w in [(0,-.476,.081),(-.147,-.54,.064),(.147,-.54,.064),(-.256,-.64,.065),(.256,-.64,.065),(-.237,-.763,.051),(.237,-.763,.051)]:
            petal(front(0,-.768),front(x,z),w,(0,s,-.5),.039)
        for x in (-.149,0,.149):
            petal(front(0,-.755,.06),front(x,-.599 if not x else -.657,.054),.051,(0,s,-.5),.033)
        orb(0,front(0,-.761,.062),(.063,.056,.062),n=7,l=4)
        for j in [-1,1]:
            petal(front(0,-.784,.052),front(j*.162,-.834,.026),.033,(0,s,-.5),.025)

    # 구름무늬 금속 목과 왕관의 살, 마개 끝 꽃봉오리.
    loft(6,[(.26,.31),(.298,.322),(.352,.27),(.478,.263),(.555,.302),(.596,.305)],24)
    for z,r,w in [(.278,.314,.024),(.333,.29,.021),(.557,.301,.023),(.586,.348,.034)]:
        trim(0,(0,0,z),r,w,n=20)
    for j in range(6):
        a=tau*j/6
        tube(0,[radial(a,.294,.319),radial(a,.269,.408),radial(a,.314,.556)],.021)
        a+=pi/6
        for s in [-1,1]:
            pts=[]
            for i in range(7):
                t=tau*i/6
                pts.append(radial(a+s*(.163+.129*cos(t)),.276+.009*sin(t),.424+.041*sin(t)+.02*cos(t)))
            tube(0,pts,.012,4)
        petal(radial(a,.281,.399),radial(a,.294,.531),.04,radial(a,1,0),.021)
    loft(0,[(.565,.311),(.601,.351),(.641,.321),(.711,.229),(.754,.125),(.772,.086)],24)
    trim(6,(0,0,.625),.334,.012,n=20)
    trim(0,(0,0,.758),.121,.021,n=12)
    for j in range(8):
        a=j*pi/4
        tube(0,[radial(a,.337,.624),radial(a,.236,.712),radial(a,.101,.762)],.015,5)
        petal(radial(a,.064,.755),radial(a,.041,.937),.051,radial(a,1,0),.061)
    loft(0,[(.755,.057),(.841,.089),(.915,.055),(.984,.007)],10)

    # 옥 장식과 술의 연결부는 목테에서 시작해 유리 어깨를 지나 바깥으로 나온다.
    trim(0,(-.302,.073,.502),.076,.02,(pi/2,0,0),n=10)
    path=[(-.321,.081,.47),(-.392,.122,.409),(-.444,.196,.317),(-.501,.235,.247),(-.594,.272,.157),(-.654,.271,.046),(-.711,.261,-.048),(-.766,.237,-.138),(-.806,.21,-.222)]
    tube(6,path,.025,5)
    for p in path[1:]:
        orb(6,p,(.041,.041,.047),n=6,l=3)
    jade=(-.627,.281,.112)
    loop(4,jade,.093,.038,(pi/2,-.53,0),1.11,n=22)
    tube(6,[(-.594,.325,.173),(-.631,.334,.116),(-.664,.337,.035),(-.72,.297,-.068)],.019)
    trim(0,(-.814,.209,-.25),.047,.014,(pi/2,.34,0),n=9)
    orb(6,(-.842,.199,-.314),(.068,.061,.082),n=8,l=4)
    trim(0,(-.842,.199,-.337),.061,.013,n=10)
    loft(2,[(-.815,.118),(-.759,.115),(-.562,.079),(-.398,.049),(-.374,.036)],18,(-.845,.2,0),wave=.076)
    for i in range(13):
        a=i*tau/13
        pts=[radial(a,r,z)+Vector((-.845,.2,0)) for r,z in [(.033,-.371),(.065,-.543),(.104,-.737),(.121,-.813+.015*sin(3*a))]]
        tube(2 if i%4 else 6,pts,[.013,.018,.021,.017],5)
    save('unique_hp_potion',(0,0,.365))

def make_detail():
    random.seed(369)
    bottles()
    steak()
    fish()
    botanical()
    eye()
    lotus_potion()
