"""한복 소체와 장구. 정면 원화의 픽셀 및 측면 깊이로 단면을 저작한다."""


def hanbok_body():
    leather, welt, plum, brass = '39333E', '251F2A', '573649', 'AF8876'

    # 곡면 단면을 잇고 양 끝은 봉합한다. 노멀은 공통 메시 생성기에서 정렬한다.
    def shell(name, color, rows, point, n=16):
        rings(name, color, [[point(row, 2*pi*j/n) for j in range(n)] for row in rows])

    loft('Neck_Trunk', skin, [
        (0,-3,108,14,14),(0,-2,130,14,15),(0,1,143,15,16),
        (0,1,154,21,19),(0,0,163,44,24),(0,0,170,54,28),
        (0,-1,184,52,33),(0,-5,198,50,40),(0,-7,210,48,43),
        (0,-5,220,45,38),(0,-1,235,40,29),(0,0,256,35,26),
        (0,0,280,38,30),(0,2,301,47,35),(0,3,330,55,39),
        (0,2,351,54,37),(0,0,366,43,30),(0,0,379,13,17)])

    # 각진 금속 테두리와 유색 원석
    def clasp(name, x, d, y, r, stone):
        def ring(row, a):
            z, w = row
            k = r*w*(1 if cos(4*a)>0 else .75)
            return x+sin(a)*k,d-z*r,y+cos(a)*k
        shell(name, gold, [(0,.86),(.19,1),(.31,.85),(.34,.62)], ring, 16)
        oval(name+'_gem',stone,(x,d-r*.36,y),(r*.51,r*.24,r*.59),8,5)
        for j in range(4):
            a = j*pi/2
            oval(name+'_pin',brass,(x+r*.75*sin(a),d-r*.32,y+r*.75*cos(a)),
                 (.94,.63,.94),5,3)

    for side in (-1,1):
        def part(name, col, rows, n=16):
            loft(name,col,[(side*x,d,y,w,h) for x,d,y,w,h in rows],n)

        def stroke(name,col,rows,n=6):
            tube(name,col,[(side*x,d,y,w) for x,d,y,w in rows],n)

        def leg(row,a):
            x,d,y,w,h=row
            # 무릎뼈, 대퇴 안쪽 돌출부, 종아리의 안쪽과 바깥쪽 근복.
            f=max(0,-sin(a))
            patella=exp(-((y-548)/13)**2)
            inside=max(0,-cos(a))
            contour=(1.2*exp(-((y-530)/16)**2)*inside
                     +1.1*exp(-((y-590)/23)**2)*inside
                     +.8*exp(-((y-609)/20)**2)*(1-inside))
            return (side*(x+(w+contour)*cos(a)),
                    d+h*sin(a)-patella*(4.1*f**7-2*f**2),y)
        shell('Leg', skin, [
            (28,3,332,24,31),(29,3,350,30,37),(30,1,375,32,39),
            (31,-2,399,32.3,38),(32,-4,422,31.7,36.5),(32,-4,444,30.7,34),
            (31,-4,467,28.6,32),(30,-4,482,27,30),(28,-4,502,24,26),
            (26,-3,522,21,23),(25,-3,535,19.7,22.6),(25,-4,541,20,22.1),
            (25,-4,548,20.2,21.5),(25.5,-4,554,19.8,21),(26,-3,560,19.2,20.2),
            (27,-1,568,18.6,19.7),(28,2,579,18.4,20.3),(29,4,587,19.4,21.4),
            (30,6,595,20.9,23),(30,9,611,22.5,24.8),(29,10,624,22.6,24.5),
            (28,10,641,20.4,22.2),(27,10,658,18,20),(26,10,680,16,17),
            (24,10,717,12,14),(21,9,758,10,12),(21,9,788,11,14)],leg,20)

        # 소매 끝과 완갑은 팔의 기울기에 수직인 단면을 사용한다.
        def arm(row,a):
            x,d,y,w,h,tilt,fold = row
            c,s=cos(a),sin(a)
            if not fold:
                return side*(x+w*c),d+h*s,y-w*c*tilt
            # 팔꿈치 양쪽에서 압축되는 골과 아래로 풀리는 장력선을 분리한다.
            pinch=exp(-((y-259)/12)**2)
            turn=max(0,min(1,(y-258)/60))
            cut=sum(depth*exp(-20*(1-cos(a-direction)))
                    for depth,direction in [(1.4,-1.2-.92*turn),(.95,-2.52+.19*turn),
                                            (1.24,1.94-.71*turn),(.7,.49+.35*turn)])
            u=1+fold*(.35-cut)
            crease=pinch*(1.8*sin(3*a+.7)+1.5*c)+turn*turn*(1.3*cos(4*a)-1.5*s)
            return side*(x+w*c*u),d+h*s*u,y-w*c*tilt+crease

        shell('Silk_Sleeve', ivory, [
            (51,0,163,6,9,.02,0),(52,0,167,10,15,.1,0),(53,0,174,13,19,.19,0),
            (55,0,184,15,21,.24,.03),(58,0,204,16,20,.33,.03),
            (65,0,222,15.8,17,.4,.045),(71,1,234,16.5,18,.34,.06),
            (76,2,244,18.2,20,.29,.115),(76,2,249,17,19,.26,.16),
            (77,2,253,16,18.6,.27,.19),(78,1,257,13,15,.29,.09),
            (79,1,259,13.7,15.4,.31,.11),(81,0,262,16,18,.34,.18),
            (83,0,266,15.4,17.6,.38,.19),(87,0,274,16,18,.43,.10),
            (94,0,288,19,20,.5,.052),(101,0,302,22.4,22.6,.55,.06),
            (104,0,308,23.2,23.5,.57,.10),(106,0,314,21,22,.6,.18),
            (108,0,319,16,18,.61,.19),(110,0,323,11.5,13,.61,.06)],arm,28)
        shell('Bracer',leather,[
            (108,0,315,13,14,.61,0),(110,-1,321,16,17,.61,0),
            (114,-1,328,15,17,.61,0),(122,-2,341,14,15,.61,0),
            (133,-4,360,11,12,.61,0),(143,-5,376,9,10,.61,0),
            (148,-6,383,10,11,.61,0),(150,-6,388,11,12,.61,0)],arm,16)
        for x,d,y,w,h,width in [(118,-2,335,16,17,4.6),(142,-5,375,11,12,3.3)]:
            for k,c,b in [(0,welt,width),(-width,brass,.55),(width,brass,.55)]:
                shell('Bracer_Band',c,[(x+.61*t,d,y+t,w+.12*(k!=0),h+.18*(k!=0),.61,0)
                                       for t in (k-b,k+b)],arm)
            clasp('Bracer_Stud',side*x,d-h,y,width*1.33,brass)
        stroke('Inlay',gold,[(121,-17,338,.75),(131,-16,355,.72),(141,-16,372,.7)])
        stroke('Inlay',gold,[(133,-4,338,.72),(143,-6,355,.72),(151,-7,372,.68)])
        stroke('Sleeve_Lotus',ink,[(108,-16,324,3),(115,-18,313,3.5),(117,-19,301,.4)])
        for sign in (-1,1):
            stroke('Sleeve_Leaf',ink,[(112,-17,319,1),(112+7*sign,-17,316,2.6),
                                      (112+10*sign,-16,311,.2)])
        # 손바닥 옆면에 엄지 자리를 비우고 손바닥 끝 단면을 네 손가락이 공유한다.
        # u는 손등 방향이고 v는 검지에서 소지로 가는 축이다.
        verts, faces = [], []
        def vertex(x,d,y,u,v):
            verts.append((side*(x+.86*u+.47*v),d-.48*u+.88*v,y))
            return len(verts)-1

        def bridge(a,b):
            for j in range(len(a)):
                faces.append((a[j-1],a[j],b[j],b[j-1]))

        def perimeter(w):
            return ([(j,2) for j in range(w+1)] + [(w,1)] +
                    [(j,0) for j in range(w,-1,-1)] + [(0,1)])

        palm=[]
        for i,(x,d,y,w,h) in enumerate([
                (147,-6,381,7,8),(151,-6,390,6.7,9.6),
                (153,-6,395,6.8,11),(155,-6,399,7,12.6),
                (157,-7,403,7.1,13.5),(159,-8,407,6.7,14.6),
                (162,-8,411,5.6,15.1),(164,-8,415,4.4,15)]):
            row={}
            for j,k in perimeter(12):
                if j==0 and k==1 and i in (3,4):
                    continue
                t = j/6-1
                u = w*(k-1)*(1-.14*t*t-.29*t**8)
                row[j,k]=vertex(x,d,y-.18*u-abs(t)*max(0,i-5)*.6,u,t*h)
            if i:
                p=perimeter(12)
                for a,b in zip(p,p[1:]+p[:1]):
                    if 3<=i<=5 and a[0]==b[0]==0:
                        continue
                    faces.append((palm[-1][a],palm[-1][b],row[b],row[a]))
            else:
                faces.append(tuple(row.values()))
            palm.append(row)
        for j in (3,6,9):
            palm[-1][j,1]=vertex(164,-8,416,0,15*(j/6-1))

        # 각 마디 양옆 지지 루프와 손끝의 살집을 따로 조형한다.
        ranges=[]
        for i,(x,d,y,tx,td,ty,r) in enumerate([
                (153,-25,404,160,-24,431,3.7),(159,-18,415,170,-23,446,3.2),
                (163,-11,415,176,-12,453,3.35),(167,-5,415,183,-3,450,3.12),
                (170,1,415,188,7,443,2.78)]):
            ranges.append(len(verts))
            loop=([palm[j+2][0,k] for j,k in perimeter(3)] if i==0 else
                  [palm[-1][j+3*(i-1),k] for j,k in perimeter(3)])
            for t,s in [(.12,1.08),(.26,.95),(.34,1),(.42,.92),(.59,.82),
                        (.67,.87),(.74,.79),(.86,.74),(.95,.61),(1,.23)]:
                cx=x+(tx-x)*t+(1.9 if i else -.35)*sin(t*pi)
                cd=d+(td-d)*t-.65*sin(t*pi)
                cy=y+(ty-y)*t
                ring=[]
                # 엄지 뿌리 단면은 손바닥을 벗어나며 옆에서 아래로 꺾인다.
                tilt=1.35*(1-t) if i==0 else 0
                for j in range(10):
                    a=(j-1.5)*tau/10
                    u,v=r*s*cos(a),r*s*sin(a)
                    ring.append(vertex(cx,cd,cy-.22*u+v*sin(tilt),u,v*cos(tilt)))
                bridge(loop,ring)
                loop=ring
            faces.append(tuple(loop))
            # 손톱은 마지막 두 마디의 손등 쪽 정점에 밀착한다.
            nail=[]
            for u,width in [(.55,.36),(1,.84),(1.7,.92),(2.15,.73),(2.45,.22)]:
                j=int(u)
                row=[]
                for f in range(8):
                    a=tau*f/8
                    q=1.5+width*cos(a)
                    k=int(q)
                    base=ranges[-1]+60+10*j+k
                    def edge(m):
                        return tuple((1-q+k)*p+(q-k)*b for p,b in zip(verts[m],verts[m+1]))
                    px,pd,py=((1-u+j)*p+(u-j)*b for p,b in zip(edge(base),edge(base+10)))
                    row.append((px+side*.36*sin(a),pd-.2*sin(a),py))
                nail.append(row)
            rings('Nail' if i else 'Thumb_Nail','FCD3CD',nail)
        hand=mesh('Palm',skin,verts,faces)
        hand['digit_ranges']=ranges
        # 단색 피부용 투영. 주축을 선택해 손가락 사이와 끝마개도 면적을 확보한다.
        uv=hand.data.uv_layers.new()
        for poly in hand.data.polygons:
            axis=max(range(3),key=lambda k:abs(poly.normal[k]))
            for j in poly.loop_indices:
                x,d,y=verts[hand.data.loops[j].vertex_index]
                uv.data[j].uv=(((d+33) if axis==0 else (x*side-133))/78,
                               ((d+33) if axis==2 else (y-379))/78)

        if side<0:
            part('Garter',leather,[(31,-4,468,29,32.6),(31,-4,470,30,33),
                                    (30,-4,481,28.6,31),(30,-4,484,28,30.5)],24)
            stroke('Garter_Tab',welt,[(49,-29,477,5),(48,-28,493,4.6),(47,-27,503,4.2)])
            clasp('Garter_Rose',-49,-32,476,10,plum)
            for y in (473,480,497):
                oval('Rivet',gold,(-28 if y<490 else -48,-37 if y<490 else -32,y),(1.4,1,1.4),6,4)
        else:
            # 커다란 소매 자수는 팔 바깥 곡면을 따라 배치한다.
            def flower(t,z,r):
                return (71.5+.24*(z-189)-16*(1-cos(t)),20*sin(t),z,r)
            for j in range(8):
                a = 2*pi*j/8
                stroke('Shoulder_Petal',ink,[flower(-.17+.72*k*sin(a),189+15*k*cos(a),r)
                       for k,r in [(.13,1.7),(.48,3.2),(.8,3.4),(1,.65)]],8)
                stroke('Shoulder_Petal',gold,[flower(-.17+.72*k*sin(a),189+15*k*cos(a),r)
                       for k,r in [(.91,.46),(1,.83),(1.05,.38)]],5)
            oval('Shoulder_Heart',gold,(73,-3,189),(2,3,3),8,5)
            stroke('Shoulder_Tip',ink,[(73,-1,201,3),(76,-2,208,4),(78,-3,218,.5)])

        # R01 캐릭터 오른쪽에만 높은 부츠와 옥 장식, 왼쪽은 짧은 가죽 덧단.
        high=side<0
        start,w,x=(628,24,29) if high else (653,20.6,27)
        def shaft(row,a):
            x,d,y,w,h=row
            crease=exp(-((y-774)/12)**2)
            offset=(2.1*cos(a)-1.1*sin(2*a))*crease
            gather=crease*(1.2*cos(2*a+.22*(y-774))-.75*sin(3*a))
            return side*(x+(w+gather)*cos(a)),d+(h+gather)*sin(a),y+offset
        shell('Boot_Shaft',leather,[(x,10,start,w,w+2),(x,10,start+4,w+.25,w+2),
             (x-.7,10,start+17,w-1,w+1),(26,10,682,18.5,20),(25,10,710,16,19),
             (23,10,743,12.6,17),(21,10,757,12.2,16.5),(21,10,764,12.8,17),
             (21,10,769,14.7,19),(21,10,771,14.2,18),(21,9,774,13.2,17.5),
             (21,9,778,15.4,20),(21,8,782,13.5,18.5),(21,8,788,15,22),
             (21,7,802,15,23)],shaft,20)
        part('Boot_Piping',welt,[(x,10,start,w+.6,w+2.6),(x,10,start+2,w+.7,w+2.7)])
        for sign in (-1,1):
            def ribbon(row,a):
                y,r = row
                return side*(27+(r+.45*sign)*cos(a)),10+(r+2+.45*sign)*sin(a),y+sign*10*cos(a)
            if high:
                shell('Boot_Ribbon',wine if sign>0 else plum,
                      [(655,23),(666,22.4)],ribbon,20)
            elif sign==1:
                shell('Boot_Ribbon',leather,[(665,21),(676,20.2)],ribbon,20)
        if high:
            clasp('Boot_Jewel',side*27,-15,661,10,jade)
        offset=0 if high else 11
        oval('Boot_Knot',wine,(side*46,12,668+offset),(4,6,5),8,5)
        strand('Bow',wine,[(side*46,11,668+offset,3,3),(side*51,17,686+offset,4,3),
                           (side*55,24,699+offset,5,2)],8,2)
        strand('Tie',wine,[(side*46,11,669+offset,3,3),(side*45,15,696+offset,4,2),
                           (side*47,20,740-offset,5,1.4)],8,2)

        # 부츠 표면의 타원 반경에 맞추어 자수의 좌표를 구한다.
        def motif(t,y,r):
            x=26-(y-682)*.05
            w=max(12.6,18.5-(y-682)*.097)
            h=20-(y-682)*.048
            return x+(w+.32)*sin(t),10-(h+.32)*cos(t),y,r
        stroke('Embroidery',brass,[motif(1.35-.018*j,685+j,.68) for j in range(0,66,5)])
        for j in range(5):
            z=696+j*10
            t=1.35-.018*(z-685)
            for s in (-1,1):
                stroke('Embroidered_Leaf',brass,[motif(t-.1,z+6,.35),motif(t+.2*s,z,1.35),
                       motif(t+.34*s,z-4,.32)],5)
        for j in range(7):
            a=tau*j/7
            stroke('Bloom',gold,[motif(1.68+.55*sin(a+u),717+10*cos(a+u),r)
                  for u,r in [(-.35,.42),(0,.85),(.35,.42)]],5)
        # 신발의 전족과 굽 사이에 빈 아치가 남도록 측면 단면을 직접 잇는다.
        def shoe(row,a):
            d,y,r,h=row
            # 바닥 쪽은 넓게 눌러 밑창에 닿고 위는 발등 곡선으로 이어진다.
            c,s=cos(a),sin(a)
            flat=max(0,min(1,(-d-8)/25))
            return side*(21+r*c*(1+.27*flat*max(0,s))),d,y+h*s*(1+.13*flat*c*c)
        shell('Boot_Vamp',leather,[(51,810,7,10),(48,809,12,16),(41,808,16,21),
               (26,806,17,24),(10,804,16,26),(-7,808,16,25),(-15,816,16,20),
               (-24,825,17.4,15),(-36,830,18.9,12),(-44,831,18.7,12),
               (-51,831.5,17.5,11.5),(-56,832.4,14.2,10),(-59,834,10,8),
               (-60.6,837,6,4.5)],shoe,20)
        sole=[(51,826,9),(48,826,15),(39,826,17),(19,827,17),(7,830,16),
              (-10,836,17),(-19,840,18),(-38,841,19.9),(-46,841,19.6),
              (-51,841,18.3),(-57,840,14.8),(-60,840,10.4),(-61,840,6.7)]
        for name,col,rows,depth in [('Sole',welt,sole,6),('Welt',gold,sole,2.3),
             ('Heel',welt,sole[:4],0),('Platform',welt,sole[6:],0)]:
            sections=[]
            for d,y,r in rows:
                if name=='Welt':
                    r+=.45
                    y-=.45
                if not depth:
                    y+=4
                    r-=.28
                z=y+depth if depth else 860
                r=min(r,20.85)
                sections.append([(side*(21+dx),d,sy) for dx,sy in [
                    (r-.6,y),(r,y+.5),(r-.2,z-.6),(r-1,z),(-r+1,z),
                    (-r+.2,z-.6),(-r,y+.5),(-r+.6,y)]])
            rings(name,col,sections)
        def ankle(row,a):
            z,w,h=row
            return side*(21+w*cos(a)),8+h*sin(a),z+5*sin(a)
        shell('Ankle_Strap',welt,[(791,16,23),(793,17,24),(800,18,25),(801,17,24)],ankle,20)
        shell('Ankle_Strap',gold,[(791,16.5,24),(792.5,17,24.6)],ankle,20)
        oval('Shoe_Clasp',gold,(side*38,8,795),(2,4.8,5),9,6)
        oval('Shoe_Clasp',brass,(side*40,8,795),(1.3,2.8,3),8,4)
        stroke('Shoe_Seam',brass,[(37,8,789,1.4),(38,9,806,1.3),(38,10,831,1.3)])
        for sign in (-1,1):
            stroke('Toe_Crest',gold,[(21,-50,819,1.3),(21+sign*8,-49,821,1.5),
                                       (21+sign*15,-48,825,.55)])
            stroke('Toe_Crest',brass,[(21,-56,824,1.1),(21+sign*8,-55,824,1.4),
                                       (21+sign*15,-50,825,.5)])
        clasp('Toe_Crest',side*21,-55,823,5,brass)


hanbok_body()
