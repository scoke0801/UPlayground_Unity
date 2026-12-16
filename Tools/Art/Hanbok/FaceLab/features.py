def eyes():
    for s in [-1,1]:
        part('Eye.L' if s>0 else 'Eye.R')
        # 안쪽으로 접힌 눈꺼풀에 맞춰 흰자의 바깥쪽을 묻는다.
        def depth(x,y):
            r=((x-16.9)/10.2)**2+((y-95.1+.149*(x-16.9))/5.32)**2
            return surface(x,y)-1.72+1.85*r
        def shell(name,color,cx,cy,w,h,z):
            rows=[]
            for r in [.034,.22,.46,.64,.79,.91,1,.93,.4]:
                row=[]
                for j in range(48):
                    a=tau*j/48;x=cx+w*cos(a)*r;y=cy+h*sin(a)*r
                    if name=='Sclera':y-=.149*(x-16.9)
                    row.append((x*s,depth(x,y)-z+(1.85 if len(rows)>6 else 0),y))
                rows.append(row)
            return rings(name,color,rows)
        shell('Sclera','fffcfa',16.9,95.1,11.1,6.16,0)
        shell('Limbus','422d44',16.25,94.82,5.16,5.63,.124)
        shell('Iris','815976',16.25,94.92,4.67,5.1,.237)
        shell('Pool','d591a8',16.25,97.36,3.86,2.46,.34)
        shell('Pupil','342334',16.25,93.87,2.02,3.46,.46)
        for x,y,r in [(16.25-s*2.65,93.69,.84),(16.25+s*2.63,98.02,.41),(16.25-s*1.51,98.76,.24)]:
            oval('Glint','ffffff',(s*x,depth(x,y)-.61,y),(r,.29,r),12,7)
        def stroke(name,c,ps,h=.92):
            path=[]
            for x,y,w in smooth(ps,4):
                path.append((s*x,surface(x,y)-h,y,max(.018,w),max(.022,w*.45)))
            return strand(name,c,path,8,1,(0,0,1))
        # 리본형 속눈썹과 안쪽 점막
        for upper in [True,False]:
            path=[]
            for j in range(37):
                f=j/36;t=pi+pi*f if upper else pi-pi*f
                x,y=eyelid(t)
                w=.075+1.09*sin(pi*f)**1.15*(.48+f) if upper else .038+.29*f**2
                path.append((s*x,surface(x,y)-.84,y+(-.32 if upper else .1),w,.16+.32*w))
            strand('Lid' if upper else 'Waterline','341e2a' if upper else 'ad6b68',path,9,1,(0,0,1))
        stroke('Outer','311c29',[(20,90.2,.48),(23,90.1,1),(26.6,91.33,1.19),(30.1,89.5,.024)],1.47)
        stroke('Wing','281623',[(23.2,91,.5),(26.4,92.25,1),(29.2,91.45,.016)],1.24)
        for x,y in [(22.3,90),(24.7,90.3),(26.2,90.8)]:
            stroke('Tip','341c29',[(x,y,.42),(x+.92,y-.74,.27),(x+1.29,y-1.98,.02)],1.25)
        stroke('Crease','c48981',[(7.7,92.28,.02),(12.5,89.3,.21),(20.2,87.5,.245),(25,88.51,.018)],.66)
        stroke('Brow','51333b',[(6.9,85,.15),(10,84.1,.56),(16,82.95,.72),(21.7,82.41,.61),(28.2,83.72,.025)],.46)
        # 귓바퀴와 귀 안쪽을 한 곡면으로 연결한다.
        part('Ear')
        rows=[]
        for r,off in [(.04,1),(.39,.85),(.58,-.65),(.71,-.15),(.83,-1.35),(.92,-1.7),(1,-.25),(.89,1.3),(.52,2.3),(.08,2.4)]:
            row=[]
            for i in range(32):
                a=tau*i/32;u=cos(a)*r;v=sin(a)*r
                row.append((s*(34.5+4.08*u*(1-.17*v)-1.41*v-.65*off),-3+3.83*u+v*.46+off,99+8.7*v))
            rows.append(row)
        ear=rings('Pinna',skin,rows)
        ear.data.materials.append(mat('eaa59e'))
        for p in ear.data.polygons:
            if p.index<91:p.material_index=1
        tube('Antihelix',skin,[(s*x,d,y,r) for x,d,y,r in [(34,-6,96,.12),(35.4,-4.8,95,.58),(36.8,-2.85,96.7,.62),(36.5,-2.7,99.6,.65),(34.7,-4.28,102,.37),(34,-5,104,.12)]],8)
    part('Mouth')
    rows=[]
    for r in [.03,.51,1,.92,.14]:
        row=[]
        for i in range(44):
            t=tau*i/44;x,y=lip(t);x*=r;y=118.6+(y-118.6)*r
            row.append((x,surface(x,y)+(.045 if len(rows)<3 else .95),y))
        rows.append(row)
    rings('Oral fissure','80373f',rows)
    for s in [-1,1]:
        tube('Cupid','d6807a',[(s*x,surface(x,y)-h,y,w) for x,y,h,w in [(0,118.27,.54,.12),(1.62,118.1,.65,.23),(3.28,118.41,.56,.17),(4.74,118.95,.45,.023)]],8)
    tube('Gloss','fffaf5',[(-1.15,surface(1.15,119.8)-.89,119.8,.04),(0,surface(0,119.8)-1.07,119.8,.21),(1.15,surface(1.15,119.8)-.89,119.8,.04)])
