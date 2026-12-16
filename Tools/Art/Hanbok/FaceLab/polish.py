def polish():
    for o in sc.objects:
        if o.type!='MESH':continue
        name=o['part']
        for v in o.data.vertices:
            x,d,y=pt(v.co)
            if name in ['Pinna','Antihelix']:
                d-=1.3
                x+=copysign(.6,x)
            if d< -17:
                # 입꼬리의 힘을 풀고 턱끝에서 볼까지 한 곡선으로 연결한다.
                y+=.49*q(x,y,4.6,118.4,2.7,2)-.34*q(x,y,0,118.4,3,2)
                y+=.42*q(x,y,0,130,12,6)
                if name=='Face':
                    d-=.36*q(x,y,0,115.8,6.3,2.34)
                    d+=.21*q(x,y,0,119.9,5.52,1.18)
                if name in ['Limbus','Iris','Pool','Pupil','Glint']:
                    y+=.45
                    x-=copysign(.24,x)
                    d-=.15
                if name=='Glint':d-=.17
                if name=='Brow':
                    y+=.34-(17-abs(x))*.069
                    d-=.285
                if name=='Crease':y+=.45
                if name=='Lid':
                    y-=.24*q(x,y,16,91,6,3)
                if name=='Waterline':
                    d+=.54*q(x,y,13,100,7,4)
                if name=='Cupid':d-=.21
                if name=='Gloss':d+=.12
            v.co=world((x,d,y))
        o.data.update()
    # 실루엣에 드러나는 귓불과 이주를 이어 귀 앞의 빈 공간을 줄인다.
    part('Tragus')
    for s in (-1,1):
        strand('Tragus',skin,[(s*33,-7.7,96,.28,.3),(s*34.5,-7.8,98,1.56,1.16),(s*34.8,-7.62,100.5,1.42,1.46),(s*34.65,-7.2,103,.42,.51)],10,3)
    part('Eye accents')
    for s in (-1,1):
        # 눈꼬리에서 상하 눈꺼풀이 벌어져 보이던 틈을 메운다.
        strand('Outer lid','45212b',[(s*x,surface(x,y)-.82,y,w,w*.48) for x,y,w in [(26.5,92.45,.64),(27,93.7,.49),(26.75,95.21,.285),(25.26,96.91,.036)]],8,3)
        strand('Lower lash','683744',[(s*x,surface(x,y)-1.14,y,w,w*.48) for x,y,w in [(26.28,95.5,.1),(26.74,95.19,.14),(27.8,95,.022)]],7,2)
        strand('Lower lash','713f44',[(s*x,surface(x,y)-1.18,y,w,w*.48) for x,y,w in [(25.75,96.3,.11),(26.43,96.18,.091),(26.8,96.26,.022)]],7,2)
