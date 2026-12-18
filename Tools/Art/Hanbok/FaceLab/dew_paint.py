"""매화 UV 표면색. 피부와 홍채의 실제 전개 좌표에서 셀 애니메이션의 색 단계를 만든다."""
import numpy as np

def color(code):
    return np.array(list(bytes.fromhex(code)),dtype='f')/255

def ramp(a):
    t=np.clip(a,0,1)
    return t*t*(3-2*t)

def tint(dst,c,w):
    dst+=(color(c)-dst)*np.clip(w,0,1)[...,None]

def oval(x,y,cx,cy,rx,ry):
    return np.exp(-((x-cx)/rx)**2-((y-cy)/ry)**2)

def skin(a):
    # 얼굴 좌우가 같은 UV를 공유한다. 광원 방향에 의존하지 않는 혈색과 가는 펜 선.
    dst=a[8:2040,8:1016]
    x=np.arange(1008,dtype='f')[None,:]
    y=np.arange(8,2040,dtype='f')[:,None]
    def spot(*args):return oval(x,y,*args)
    dst[:]=color('ffede5')
    tint(dst,'ebb0a7',.74*ramp((x-498)/575)+.74*ramp((y-992)/445))
    edge=1005+247*ramp((x-64)/290)-214*ramp((x-350)/380)
    tint(dst,'da8b8a',.37*ramp((y-edge)/54)*ramp((1550-y)/239))
    tint(dst,'fffbf6',.52*spot(183,549,530,302))
    tint(dst,'f3a79d',.24*spot(429,715,446,208))
    tint(dst,'fb8985',.24*spot(604,668,248,139)+.116*spot(399,679,197,102))
    tint(dst,'d87873',.25*spot(763,901,113,156)+.28*spot(527,1003,313,104))
    tint(dst,'a24955',.32*spot(550,1014,227,56)+.16*spot(733,949,125,74))
    tint(dst,'b86a63',.124*spot(630,757,133,32))
    tint(dst,'fffdf7',.76*spot(568,678,13,5)+.8*spot(598,683,5,5))
    # 코끝은 미간까지 이어지는 음영 대신 작은 윗면과 콧밑의 짧은 획으로 읽힌다.
    tint(dst,'f28b86',.24*spot(0,630,117,103)+.13*spot(0,708,115,103))
    tint(dst,'fffcf9',.92*ramp((1-((x/31)**1.26+(abs(y-706)/23)**1.26))*5.2))
    tint(dst,'c36e69',.70*ramp((1-((x/4.8)**1.6+(abs(y-610)/21.)**1.6))*3.0))
    # 입꼬리에서 진해지는 선, 아랫입술에만 얇은 반사색을 얹는다.
    tint(dst,'f99995',.32*spot(0,373,136,42))
    tint(dst,'f88482',.46*spot(2,355,77,21))
    tint(dst,'d75e62',.60*spot(23,391,57,10))
    tint(dst,'803740',.96*spot(127,387,17,8))
    tint(dst,'a73843',.75*spot(90,386,54,3.35))
    tint(dst,'cf8378',.11*spot(0,296,51,9))
    a[:,:1024]=np.pad(dst,((8,8),(8,8),(0,0)),mode='edge')

def iris(a):
    # 눈동자 위쪽은 눈꺼풀의 투영, 아래쪽은 금빛 반사. 반사점은 안구를 따라가는 별도 메시다.
    dst=a[8:520,1040:1552]
    x=(np.arange(1040,1552,dtype='f')[None,:]-1306)/267
    y=(np.arange(8,520,dtype='f')[:,None]-259)/254
    r=np.hypot(x,y)
    angle=np.arctan2(x,-y)
    def spot(*args):return oval(x,y,*args)
    def disk(cx,cy,w,h):return ramp((1-((x-cx)/w)**2-((y-cy)/h)**2)*7)
    dst[:]=color('493555')
    tint(dst,'9f79a0',ramp((.37-y)/.96))
    tint(dst,'edb4c0',ramp((.11-y)/1.18))
    tint(dst,'ad99d6',.66*spot(.51,-.27,.33,.38)+.45*spot(-.51,-.23,.32,.33))
    tint(dst,'fce5c3',.83*spot(.0,-.78,.73,.37))
    wave=.5+.5*np.cos(27*angle+.72*np.sin(9*angle)+2*r)
    tint(dst,'fff0dc',.34*wave**8*spot(0,-.63,.87,.30)*ramp((r-.44)/.14))
    tint(dst,'704564',.51*np.exp(-((r-.53)/.047)**2))
    tint(dst,'302139',.70*ramp((y-.1-.12*x*x)/.07))
    tint(dst,'a298cf',.51*disk(.43,.29,.29,.072)+.33*disk(-.39,.30,.32,.079))
    tint(dst,'51334c',disk(.0,-.005,.231,.368))
    tint(dst,'28192e',disk(.0,.028,.19,.325))
    tint(dst,'934361',.77*spot(0,-.233,.153,.128))
    tint(dst,'f6c890',.87*disk(.02,-.747,.24,.206))
    tint(dst,'ffe8c0',.8*ramp((1-abs(x)/.163-abs(y+.69)/.251)*6.))
    tint(dst,'f9e7ea',.85*disk(.442,-.466,.067,.061)+.8*disk(-.56,-.31,.041,.048))
    tint(dst,'33203d',ramp((r-.877)/.08))
    tint(dst,'99617b',.72*spot(.0,-.92,.66,.13)*ramp((r-.89)*28))
    a[:560,1024:1590]=np.pad(dst,((8,40),(16,38),(0,0)),mode='edge')

def accents(a):
    # 안구와 눈썹은 원래의 띠 UV를 이용해 눈앞머리, 중앙, 바깥의 색을 달리한다.
    def stripe(i,j,*stops):
        l=1576+91*i
        b=16+108*j
        f=np.linspace(0,1,80,dtype='f')
        t,c=zip(*stops)
        rgb=np.stack([color(x) for x in c])
        a[b:b+80,l:l+64]=np.column_stack([np.interp(f,t,k) for k in rgb.T])[:,None,:]
    stripe(0,0,(0,'aa93ac'),(.56,'d9c6d2'),(.63,'f3eaee'),(.86,'fff8f8'),(1,'fffdfa'))
    stripe(1,0,(0,'fff8ef'),(1,'f5fdff'))
    stripe(2,0,(0,'6e3237'),(.21,'3c222b'),(.55,'251820'),(.85,'301923'),(1,'54232a'))
    stripe(3,0,(0,'f6d4ca'),(.45,'e79b90'),(.82,'be5e55'),(1,'7e3233'))
    stripe(4,0,(0,'4f2836'),(1,'281923'))
    stripe(0,1,(0,'46202d'),(1,'221521'))
    stripe(1,1,(0,'dc8881'),(.45,'a95355'),(1,'c47b71'))
    stripe(2,1,(0,'6f454a'),(.55,'37242e'),(1,'382433'))
    stripe(3,1,(0,'884849'),(.5,'361c2a'),(1,'3d1c23'))
    stripe(4,1,(0,'542831'),(1,'352333'))
    stripe(0,2,(0,'7c363a'),(1,'71333a'))
    stripe(1,2,(0,'c26e6b'),(.41,'eaa69e'),(.61,'fbd0c3'),(.89,'ffecdf'),(1,'f5c1b4'))
    stripe(2,2,(0,'cc7471'),(.4,'e0978a'),(.72,'ffcbbd'),(1,'ffe5d9'))
    stripe(4,2,(0,'ffd6c2'),(1,'fff1e8'))
    stripe(0,3,(0,'da8377'),(.33,'e9968b'),(.54,'c26864'),(.65,'eea392'),(1,'ffd1bf'))
    stripe(1,3,(0,'9f4c4c'),(1,'512129'))
    stripe(2,3,(0,'bd6459'),(1,'822d36'))

def strands(a):
    # 가닥의 폭과 머리 위 높이로 정해지는 넓은 반사 띠. 가는 붓자국을 띠의 경계에만 넣는다.
    dst=a[680:2040,1040:2032]
    u=np.linspace(0,1,992,dtype='f')[None,:]
    y=np.linspace(151,27,1360,dtype='f')[:,None]
    u=u+.014*np.sin(y*.091+4*u)
    dst[:]=color('251e2c')
    body=.50+.20*np.cos((u-.54)*6.28)+.072*np.sin(15*u)+.04*np.cos(39*u)
    tint(dst,'534051',body)
    tint(dst,'181420',.66*ramp((abs(u-.5)-.32)/.18))
    tint(dst,'1c1425',.39*oval(u,y,.33,86,.85,12)+.51*oval(u,y,.4,39,.8,8))
    tint(dst,'966065',.47*oval(u,y,.55,104,.9,14))
    crest=58.3+1.26*np.sin(6*u)+.43*np.cos(17*u)
    cuts=1.51*np.sin(23*u)+.68*np.sin(49*u)+.48*np.sin(79*u)
    band=ramp((3.96+cuts*.46-abs(y-crest-cuts*.54))*3.6)
    weight=ramp((.476-abs(u-.53))/.19)
    tint(dst,'986c80',.24*weight*np.exp(-((y-crest)/11)**2))
    tint(dst,'be899b',(.34+.04*np.sin(12*u))*band*weight)
    tint(dst,'dba2aa',.28*weight*ramp((1.27-abs(y-crest-cuts*.83-3))*4)*ramp(np.sin(18*u)))
    tint(dst,'180f21',.39*ramp((.014-abs(u-.112))*120)+.18*ramp((.008-abs(u-.767))*250))
    a[640:,1024:]=np.pad(dst,((40,8),(16,16),(0,0)),mode='edge')
