def balance():
    # 상안검과 흰자를 함께 회전시켜 눈꼬리를 낮추고 눈확의 깊이를 조절한다.
    for o in sc.objects:
        if o.type!='MESH':continue
        label=o['part']
        for v in o.data.vertices:
            x,d,y=pt(v.co)
            if d<-13:
                f=min(1,(-13-d)/9)
                eye=exp(-((abs(x)-17)/15)**8-((y-95)/8.4)**6)
                y+=f*eye*.088*(abs(x)-15.8)
                d+=f*.96*q(x,y,16,95,10,6)
                if label in ['Iris','Sclera','Pupil','Pool','Glint','Limbus']:
                    d+=.31*q(x,y,16,95,7,4.6)
                if label=='Brow':
                    y+=.083*(abs(x)-16)-.21
                if label=='Face':
                    d+=.83*q(x,y,0,105.4,2.54,1.99)-.35*q(x,y,0,107.6,2.8,1.82)
                    d-=.5*q(x,y,17,114,11,6)
            if label=='Face':
                x*=1+.039*q(x,y,18,121.5,11,6.2)
                y+=.6*q(x,y,16,124,8,5.7)
                y-=.14*q(x,y,0,133,4,2.3)
            v.co=world((x,d,y))
        o.data.update()
