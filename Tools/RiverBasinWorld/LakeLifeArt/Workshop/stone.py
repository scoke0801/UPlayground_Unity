"""부두와 계류주의 상부 석재. 중심 지면 원점, 기존 Wharf 아틀라스 아래쪽 사용."""
from pathlib import Path
import runpy
api=runpy.run_path(str(Path(__file__).with_name('author.py')),run_name='stone')
g=api['execute'].__globals__
from math import sin,cos,pi,tau
def pillar(moor):
    lod=g['lod']
    n=(24 if moor else 20) if not lod else 12
    # 수면과 만나는 부재는 목재로 두고 갑판 위만 깎은 돌로 바꾼다.
    if moor:
        profile=[(.236,0),(.251,.016),(.252,.103),(.244,.129),(.221,.141),(.22,.268),(.236,.285),(.239,.315),(.229,.337),(.191,.348),(.19,.499),(.195,.525),(.211,.551),(.212,.64),(.197,.682),(.168,.695)]
        if lod:profile=[profile[i] for i in [0,1,3,4,5,7,9,10,12,13,15]]
    else:
        profile=[(.246,0),(.262,.021),(.265,.087),(.249,.117),(.228,.132),(.219,.271),(.213,.415),(.222,.535),(.242,.553),(.247,.578),(.24,.598),(.227,.607),(.249,.617),(.263,.642),(.26,.704),(.245,.742),(.217,.769),(.146,.779)]
        if lod:profile=[profile[i] for i in [0,2,4,6,7,9,11,13,14,16,17]]
    rings=[]
    for j,(r,z) in enumerate(profile):
        row=[]
        for i in range(n):
            t=tau*i/n
            a=t+.016*sin(17*i+.6)
            chip=1 if i in [2,n//2+2,n-4] and j>=len(profile)-3 else 0
            neck=moor and .337<z<.525
            scale=.0004 if neck else .0048
            radius=r+scale*(.83*sin(t*5+.47)+.87*sin(t*7+z*5)+.34*sin(j*1.7+i*2.41))-chip*.015
            dz=0 if not j or neck else .004*sin(3*t+z*2)+.002*cos(t*7+j)-chip*.012
            row.append((radius*cos(a),radius*sin(a),z+dz))
        rings.append(row)
    def shell(rings):
        start=len(g['verts'])
        for ring in rings:g['verts'].extend(ring)
        n=len(rings[0])
        for j in range(len(rings)-1):
            for i in range(n):
                ix=(i+1)%n
                p=start+j*n
                quad=(p+i,p+ix,p+n+ix,p+n+i)
                g['faces'].append(quad)
                g['smooths'].append(False)
                for idx,s in zip(quad,[i,i+1,i+1,i]):
                    x,y,z=g['verts'][idx]
                    if j>=len(rings)-3 or abs(profile[min(j+1,len(profile)-1)][0]-profile[j][0])>abs(profile[min(j+1,len(profile)-1)][1]-profile[j][1]):
                        g['uv'].append((.5+.62*x,.248+.62*y))
                    else:
                        g['uv'].append((.977-.95*s/n if moor else .023+.95*s/n,.011+z*.59))
        for first,order in [(start,list(reversed(range(n)))),(start+(len(rings)-1)*n,list(range(n)))]:
            ids=[first+i for i in order]
            g['faces'].append(ids)
            g['smooths'].append(False)
            for i in ids:
                x,y,z=g['verts'][i]
                g['uv'].append((.5+.62*x,.248+.62*y))
    shell(rings)
    if moor:
        # 돌장부 양쪽 끝을 둥글게 다듬고 눌린 모서리를 한 번 더 자른다.
        rings=[]
        sections=[(-.418,.084,.055),(-.396,.108,.079),(-.208,.114,.083),(.207,.111,.082),(.397,.105,.076),(.418,.083,.053)]
        if lod:sections=[sections[i] for i in [0,1,4,5]]
        length=12 if not lod else 8
        for j,(y,w,h) in enumerate(sections):
            row=[]
            for i in range(length):
                a=tau*(i+.5)/length
                x=w*cos(a)/(abs(cos(a))**.49)
                z=.608-h*sin(a)/(abs(sin(a))**.49)
                row.append((x+.002*cos(i+j),y+.003*sin(i*7+j),z+.0025*sin(i+j)))
            rings.append(row)
        # 길이 방향에 따라 표면을 펴서 중간 단면의 겹침을 막는다.
        start=len(g['uv'])
        shell(rings)
        for j in range(len(rings)-1):
            for i in range(length):
                idx=start+(j*length+i)*4
                for k,(s,t) in enumerate([(i,j),(i+1,j),(i+1,j+1),(i,j+1)]):
                    g['uv'][idx+k]=(.5+sections[t][0],.025+.427*s/length)
        for side in [0,1]:
            for i,p in enumerate(rings[-1 if side else 0][::1 if side else -1]):
                g['uv'][start+4*length*(len(rings)-1)+side*length+i]=(.5+p[0],.25+p[2]-.608)
    assert all(.005<u<.995 and .004<v<.49 for u,v in g['uv'])
api['execute']('Stone','Wharf',dict(DeckStone=lambda:pillar(False),MooringStone=lambda:pillar(True)),2)
audit=g['audit']
