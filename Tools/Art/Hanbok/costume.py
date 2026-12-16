"""정면 원화의 옷본 좌표를 공통 메시 함수로 넘긴다."""


def hanbok_costume():
    black, plum, silk, copper = '201D28', '422838', 'FFF5E7', 'B58972'

    def sheet(name, color, rows, loop=False, reverse=False):
        n = len(rows[0])
        faces = []
        for j in range(len(rows)-1):
            for i in range(n if loop else n-1):
                a, b = j*n+i, j*n+(i+1)%n
                face = (a, a+n, b+n, b)
                faces.append(face[::-1] if reverse else face)
        ob = mesh(name, color, sum(rows, []), faces)
        uv = ob.data.uv_layers.new()
        for p in ob.data.polygons:
            for j in p.loop_indices:
                v = ob.data.loops[j].vertex_index
                u = v%n
                if loop and not u and p.index%n == n-1:
                    u = n
                uv.data[j].uv = (u/(n if loop else n-1), 1-v//n/(len(rows)-1))
        return ob

    def band(name, color, rows, rev=False):
        # 폭 중앙에 볼륨을 주고 바깥단을 살짝 접어 넣는다.
        side = 1 if rev else -1
        return sheet(name, color, [[(x+u*w, d+side*(1-u*u)*1.7, y+u*h)
                                    for u in (-1,-.8,0,.8,1)]
                                   for x,d,y,w,h in rows], reverse=rev)

    def rose(name, x, d, y, r, color, core, count=6, tilt=0, back=False):
        # 꽃잎 가운데의 능선 양쪽으로 색이 갈리도록 접는다.
        s = 1 if back else -1
        vs, fs = [], []
        delicate = name.startswith(('Orchid','Norigae','Enamel','Jade'))
        for k in range(count):
            a = k*2*pi/count+tilt
            i = len(vs)
            outline = ((.06,0,0),(.56,-.33,.04),(.91,-.24,.11),
                       (1,0,.13),(.91,.24,.11),(.56,.33,.04),(.58,0,.31))
            if delicate:
                outline = ((.10,0,.03),(.57,-.34,.10),(.85,-.32,.12),
                           (.98,-.13,.18),(.91,0,.15),(.98,.14,.18),
                           (.85,.32,.12),(.57,.34,.1),(.55,0,.28))
            n = len(outline)-1
            for l,w,t in outline:
                dx = r*(l*sin(a)+w*cos(a))
                vs.append((x+dx, d+s*t*r+dx*tilt, y+r*(l*cos(a)-w*sin(a))))
            for j in range(n):
                f = (i+j, i+(j+1)%n, i+n)
                fs.append(f[::-1] if back else f)
        ob = mesh(name, color, vs, fs)
        uv = ob.data.uv_layers.new()
        for j,l in enumerate(ob.data.loops):
            xx,_,yy = vs[l.vertex_index]
            uv.data[j].uv = (.5+(xx-x)/r*.48,.5-(yy-y)/r*.48)
        oval(name+'_Seed', core, (x,d+s*r*.22,y), (.28*r,.18*r,.28*r),8,5)

    # 저고리의 가슴 아래에는 사선으로 모이는 잔주름을 넣는다.
    profile = [(145,19,18,0),(150,28,24,0),(157,45,28,0),(163,55,31,0),(170,59,33,0),
               (182,56,37,-2),(193,51,44,-6),(204,51,50,-9),
               (212,51,51,-9),(219,50,48,-9),(226,47,42,-7),
               (231,44,36,-4),(238,41,32,-2),(243,40,31,0)]

    def bodice(a, row):
        y,w,r,d = row
        b = max(0,cos(a))
        z = y+max(0,165-y)*b**4*.78
        # 진동선과 허리띠에서 안으로 잡아당기는 방향을 따른다.
        shoulder = abs(atan2(sin(a),cos(a)))-.93-.012*(y-178)
        waist = abs(atan2(sin(a),cos(a)))-.58+.036*(y-228)
        ripple = (1.35*exp(-((y-182)/15)**2)*(exp(-((shoulder-.14)/.14)**2)-exp(-(shoulder/.10)**2))
                  +1.65*exp(-((y-229)/9)**2)*(exp(-((waist+.15)/.15)**2)-exp(-(waist/.12)**2)))
        bust = exp(-((y-211)/16)**2)*b**3*(6*exp(-(sin(a)/.23)**2)-3)
        return (sin(a)*(w+ripple), d-cos(a)*(r+ripple)+bust,z)

    sheet('Jeogori',ivory,[[bodice(i*pi/24,row) for i in range(48)] for row in profile],True)
    # 안깃에서 뒷고대를 거쳐 겉깃 끝까지 끊기지 않는 두 재단선을 따라 감싼다.
    collar = [(4,-37,164,-7,-42,178),(0,-34,158,-13,-38,172),
              (-7,-29,149,-20,-33,165),(-12,-22,141,-23,-27,161),
              (-15,-16,137,-23,-19,158),(-17,-9,133,-22,-10,155)]
    for i in range(19):
        a = pi*i/18
        collar.append((-18*cos(a),18*sin(a),131-4*sin(a),
                       -22*cos(a),22*sin(a),154-5*sin(a)))
    collar += [(17,-9,133,22,-10,155),(15,-16,137,23,-19,158),
               (12,-22,141,23,-27,161),(8,-29,148,20,-34,166),
               (2,-35,156,14,-38,173),(-4,-39,164,8,-43,181),
               (-10,-44,173,3,-51,189),(-17,-51,182,-3,-59,198),
               (-21,-57,193,-6,-64,207),(-22,-62,205,-7,-64,216),
               (-20,-62,216,-9,-54,225),(-17,-51,225,-10,-45,232),
               (-13,-40,234,-10,-39,236)]
    def lapel(row,u,lift):
        x,d,y,X,D,Y = row
        p = x+u*(X-x)
        q = d+u*(D-d)
        roll = (.96*sin(pi*u)+lift)/hypot(p,q)
        return p*(1+roll),q*(1+roll),y+u*(Y-y)
    for col,us,lift in [(ink,(0,.23,.32,.67,.9,1),0),
                        (silk,(0,.11,.27),.62),(gold,(.27,.315),.62),
                        (copper,(.895,.95),.5)]:
        sheet('Dongjeong',col,[[lapel(row,u,lift) for u in us] for row in collar])
    rose('CollarGold',-13,-67,207,5,copper,ink,4,.1)
    # 원화의 비대칭 어깨 자수
    for x,d,y,r in [(39,-28,173,11),(29,-34,179,6),(28,-40,187,4),(34,-42,194,3)]:
        rose('Orchid',x,d,y,r,ink,copper,7 if r>8 else 5,.55)
    rose('OrchidHeart',39,-31,173,6,'574752',gold,5,.38)
    for x,d,y,dx,dy in [(30,-36,182,-7,-2),(29,-38,184,5,2),(30,-42,191,-5,4),(33,-44,194,6,4)]:
        tube('OrchidLeaf',ink,[(x,d,y,.28),(x+.53*dx,d-1,y+.36*dy,1.34),(x+dx,d-1.5,y+dy,.16)],5)
    rose('OrchidBack',40,26,174,10,ink,gold,7,-.55,True)
    rose('OrchidBack',29,27,168,6,ink,gold,6,-.4,True)
    tube('Vine',copper,[(46,-22,166,.68),(31,-33,178,.76),(27,-40,187,.55),(36,-44,198,.25)],5)

    # 넓은 허리싸개와 줄띠
    def girdle(name,c,rows):
        loft(name,c,[(0,d,y,w,r) for y,w,r,d in rows],36)
    girdle('Sash',ink,[(232,44,39,-4),(236,45,39,-4),(247,41,34,-2),
                       (260,40,33,0),(278,43,35,1),(292,49,39,1)])
    girdle('Belt',black,[(247,42,35,-2),(250,42,35,-2),(263,42,35,0),
                         (276,44,37,1),(279,44,37,1)])
    for yy,w,r,d in [(247,42,35,-2),(278,44,37,1),(291,50,40.5,1)]:
        girdle('Piping',copper,[(yy,w+.5,r+.5,d),(yy+1.2,w+.6,r+.6,d)])
    for y,c,h in [(258,wine,6),(260,'C47778',1.6)]:
        girdle('Cord',c,[(y,43,36.5,0),(y+h,43.4,36.9,0)])
    # 고름의 접힌 귀와 긴 끝
    band('Goreum',wine,[(-18,-54,191,5,0),(-26,-61,198,5,-2),
                         (-30,-65,212,5,0),(-30,-50,231,5,0),
                         (-29,-36,249,5,1),(-29,-34,272,6,-1)])
    band('Bow',wine,[(-8,-56,186,13,-1),(-8,-59,188,14,-1),
                     (-8,-58,191,15,0),(-8,-60,194,14,1),(-8,-58,196,13,2)])
    band('Knot',plum,[(-17,-60,186,4,0),(-17,-62,191,4,.5),(-17,-61,197,4,0)])
    rose('Pin',-17,-64,191,5,copper,jade,6)
    for x in (-27,0,27):
        rose('Clasp',x,-31 if x else -38,261,12 if x else 5,gold,jade if x else wine,8,x/36)
    rose('Enamel',27,-35,261,8,jade,silk,5,.45)
    rose('EnamelCore',27,-38,261,4,'699B98',silk,4,.48)

    # 맞주름의 시작점, 밑단 골 깊이, 허리에서 밑단까지 벌어지는 각도. 앞뒤 모란 아래는 넓게 편다.
    pleats = [(-11,6,-1),(13,10,2),(38,7,-3),(57,11,2),(78,6,-2),
              (103,9,3),(127,6,0),(143,11,-1),(169,5,2),(195,9,-1),
              (218,7,3),(238,10,-1),(258,6,-2),(282,9,3),(303,6,0),(321,10,-2)]
    def skirt(k,v,t,extra):
        def crease(j):
            a,depth,fan = pleats[j%len(pleats)]
            return radians(a+360*(j//len(pleats))+fan*t**1.6),depth
        a0,d0 = crease(k)
        a1,d1 = crease(k+1)
        a = a0+(a1-a0)*v
        q = (1.2+(d0-1.2)*t)*exp(-(v/.12)**2)+(1.2+(d1-1.2)*t)*exp(-((1-v)/.19)**2)
        crown = 1.4*t*sin(pi*v)-q
        w = 41+52*t**.79+crown+extra+2*sin(pi*t)
        h = 33+41*t**.83+crown+extra+4*sin(pi*t)
        return sin(a)*w, 4*t-cos(a)*h, 278+t*(166-9*sin(a)**2+2*sin(a*4)-.21*q)
    def hem(t,e=0):
        return [skirt(k,v,t,e) for k in range(len(pleats)) for v in (0,.065,.18,.43,.69,.84,.94)]
    sheet('Chima',ink,[hem(t) for t in (0,.085,.18,.34,.55,.76,.91,1)],True)
    for col,lo,hi in [(copper,.938,.946),(gold,.96,.979)]:
        sheet('Chima',col,[hem(lo,.55),hem(hi,.55)],True)
    sheet('Facing',black,[hem(1),hem(1,-2),hem(.92,-2)],True)
    # 앞자락과 금사 겹선
    def apron(u,t):
        x = -3+u*(24+25*t)
        return x,-(39+46*min(t*1.35,1)+3*t)+x*x/205,279+t*(199+26*u)
    for c,l,r,lo,hi,off in [(ink,0,1,0,1,0),(gold,.065,.09,0,.965,1),
                            (gold,.915,.94,0,.965,1),(gold,.065,.94,.965,.975,1),
                            (copper,.06,.94,.983,.987,1)]:
        n = 8 if r-l>.1 else 1
        m = 12 if hi-lo>.1 else 1
        sheet('Apron',c,[[(x,d-off,y) for x,d,y in [apron(l+(r-l)*i/n,t) for i in range(n+1)]]
                         for t in [lo+(hi-lo)*j/m for j in range(m+1)]])
    # 치마의 모란 자수는 금속 장식과 달리 바탕색이 보이게 꽃잎 외곽을 수놓는다.
    def peony(side):
        def stitch(line, layer, color):
            pts = []
            for x,y,w in line:
                d = side*((72 if side<0 else 79)+.21*(y-413)+.23*(x+30)+layer)
                pts.append((x if side<0 else -x,d,y,w))
            tube('Peony',color,pts,5)
        for layer,count,angle,r in [(0,6,.14,18),(1,5,.54,12),(2,4,.1,7)]:
            for k in range(count):
                a = angle+k*tau/count
                size = r*(1+.11*sin(k*5))
                line = []
                for h,u,w in [(.39,-.21,.24),(.75,-.34,.68),(1,-.14,1.1),
                              (.93,.17,.83),(.78,.32,.46),(.45,.29,.21)]:
                    line.append((-30+size*(sin(a)*h+cos(a)*u),413+size*(cos(a)*h-sin(a)*u),w))
                stitch(line,layer,copper if layer==0 else gold)
        stitch([(-32,413,.31),(-30,410,.88),(-27,414,.75),(-30,415,.5),(-31,413,.34)],3,gold)
        stitch([(-46,431,.25),(-36,426,.6),(-23,427,.82),(-12,420,.57),(-8,406,.26)],1,copper)
        for x,y,dx,dy in [(-27,428,17,7),(-23,427,16,2),(-16,423,10,-7),(-37,427,-10,-4)]:
            stitch([(x,y,.25),(x+dx*.48,y+dy*.5,1.9),(x+dx*.8,y+dy*.75,1.45),
                    (x+dx,y+dy,.18)],1.5,gold)
    peony(-1)
    peony(1)
    rose('ApronLotus',32,-86,479,8,gold,copper,6,.27)
    for s in (-1,1):
        tube('SashSeam',black,[(23*s,-38,233,.65),(20*s,-33,240,.8),(18*s,-33,247,.6)],5)
        tube('ShoulderSeam','C7A69A',[(50*s,-8,162,.32),(47*s,-21,173,.52),
                                     (44*s,-26,184,.43),(43*s,-33,196,.31)],5)
        band('HipFold',ink,[(33*s,-26,282,5,2*s),(43*s,-31,301,8,4*s),
                             (56*s,-31,321,9,6*s),(74*s,-16,348,4,1*s)])
        band('HipFoldBack',ink,[(33*s,26,282,5,2*s),(43*s,34,301,8,4*s),
                                 (56*s,35,321,9,6*s),(74*s,21,348,4,1*s)],True)
        band('LongTie',wine if s<0 else plum,[
            (30*s,-31 if s<0 else 28,278,6,0),(41*s,-41 if s<0 else 42,306,7,1),
            (58*s,-48 if s<0 else 49,359,9,3),(72*s,-55 if s<0 else 56,424,9,3),
            (83*s,-54 if s<0 else 54,488,10,3),(82*s,-50 if s<0 else 52,532,11,-6*s)],s>0)
        band('SideTie',plum,[(39*s,-8,283,6,0),(59*s,-8,320,7,2),
                              (76*s,-7,357,9,3),(90*s,-11,391,10,-6*s)])
        band('BackBow',wine,[(25*s,39,272,21,-6*s),(26*s,45,284,24,-4*s),(24*s,42,298,19,6*s)],True)
        rose('TieEmbroidery',82*s,-53 if s<0 else 55,516,9,'965E66',plum,5,0,s>0)
        band('BackStreamer',plum,[(34*s,30,286,6,0),(49*s,41,309,7,2*s),
                                  (66*s,52,375,10,3*s),(81*s,57,432,13,4*s),
                                  (89*s,49,491,17,10*s)],True)
        rose('StreamerEmbroidery',89*s,54,472,12,'965E66',plum,6,0,True)
    rose('BackKnot',0,49,285,11,copper,jade,6,0,True)
    band('BackTail',wine,[(-23,42,286,6,1),(-26,58,331,8,0),(-27,76,392,10,1),(-28,82,464,11,2)],True)
    tube('BackChain',gold,[(-24,46,286,1),(-27,59,323,1),(-27,72,361,1)],6)
    for y,d,r in [(292,49,8),(323,61,13),(344,69,5),(355,73,5)]:
        rose('BackPendant',-27,d,y,r,gold,jade,5,0,True)
    loft('BackTassel','E5BB95',[(-27,76,360,4,4),(-27,80,377,6,5),(-28,86,410,8,6)],14)
    # 노리개 매듭, 구슬, 술
    tube('NorigaeChain',copper,[(27,-35,268,.75),(28,-41,291,.82),(32,-56,322,.86),(35,-68,363,.72)],6)
    for y in (279,303,312,341):
        x,d = 28+(y-279)*.08,-38-(y-279)*.4
        tube('NorigaeKnot',gold,[(x,d+1.8,y-5,.54),(x-3,d,y,.75),(x,d-2,y+4,.72),
                                 (x+3,d,y,.75),(x+.6,d+1.8,y-4.7,.48)],5)
    for x,d,y,r in [(28,-42,292,8),(32,-57,322,14),(34,-65,345,5)]:
        rose('Norigae',x,d,y,r,gold,jade,4,.18)
        rose('Jade',x,d-3,y,r*.65,jade,silk,5)
        if r>7:
            for i in range(4):
                a = i*pi/2
                oval('NorigaePearl',silk,(x+r*.74*cos(a),d-1.8,y+r*.74*sin(a)),
                     (r*.23,r*.15,r*.23),8,4)
                a += pi/4
                oval('NorigaeStud',gold,(x+r*.57*cos(a),d-3.4,y+r*.57*sin(a)),
                     (r*.12,r*.11,r*.12),6,4)
    for y in (279,303,312,336,355):
        oval('NorigaeBead',silk if y!=355 else jade,(28+(y-279)*.08,-38-(y-279)*.4,y),
             (2,2,2.5) if y<330 else (3,3,4),8,5)
    loft('TasselCap',gold,[(35,-68,358,3,3),(35,-69,360,4.6,4.6),(35,-70,363,5,5)],10)
    loft('Tassel','E5BB95',[(35,-68,360,4,4),(36,-73,371,6,5),(37,-80,409,9,6)],14)
    for i in range(-3,4):
        tube('TasselThread',copper if i%2 else silk,[(35+i,-73+i*i*.19,362,.42),(36+1.75*i,-81+i*i*.28,383,.41),
             (37+2.5*i,-86.5+i*i*.31,409+sin(i)*1.2,.42)],5)


hanbok_costume()
