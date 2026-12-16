def adjust():
    for ob in list(sc.objects):
        if ob.type!='MESH':continue
        label=ob['part']
        for v in ob.data.vertices:
            x,d,y=pt(v.co);s=copysign(1,x)
            if d< -15:
                t=exp(-((abs(x)-17)/12.5)**6-((y-95)/9)**6)
                # 앞머리 아래에서 보이는 눈꺼풀 호를 보정한다.
                if label not in ['Iris','Pool','Glint','Limbus','Pupil']:
                    dx=-.076*(abs(x)-16.4)*t
                    d+=dx*(abs(x)/39)
                    x+=s*dx
                y+=.29*t-.34*q(x,y,16.5,91.2,5.7,2.7)+.14*q(x,y,16,99.8,7,2)
                if label=='Brow':y+=.94*q(x,y,9,84,8,5)
                if label in ['Pool','Iris','Limbus','Pupil','Glint']:
                    y-=.31
                    d-=.13
                if label=='Pupil':
                    x=s*(16.13+(abs(x)-16.13)*.91)
                    y=94.5+(y-94.5)*.86
                if label in ['Lid','Outer','Wing','Tip']:
                    y=91.33+(y-91.33)*1.09
                if label=='Face':
                    d+=.35*q(x,y,2,106.75,3.1,2.7)
                    d-=.39*q(x,y,0,105.46,1.68,1.83)
                    d-=.28*q(x,y,0,127,6,4.5)
                    d+=.44*q(x,y,2.9,118.9,3,2.6)
                if label in ['Cupid','Oral fissure','Gloss']:
                    x*=.93
                    d+=.12
                if label=='Glint':
                    x-=s*.04
                    d-=.09
            if label in ['Pinna','Antihelix','Tragus']:
                x-=.83*s;d-=.58
            v.co=world((x,d,y))
        ob.data.update()
