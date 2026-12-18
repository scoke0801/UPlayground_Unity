"""매화 얼굴 설정화의 이목구비와 윤곽. 단위는 mm, 아래턱 기준으로 위가 +Z다."""
import numpy as np

def smooth(a):
    t=np.clip(a,0.,1.)
    return t*t*(3-2*t)

def bell(x,b,r):
    return np.exp(-((x-b)/r)**2)

def contour(v,name):
    x,y,z=v.T
    u=np.abs(x)
    d=-y
    h=z-1458
    face=smooth((d+16)/53)
    front=smooth((d-14)/30)
    # 턱뼈와 귓밑은 옆으로 퍼지지 않도록 줄이되 광대 앞면에는 두께를 남긴다.
    angle=smooth((u-16)/46)
    taper=(.104*bell(h,33,35)+.035*bell(h,73,37))
    dx=-u*taper*angle*smooth((d+45)/53)
    dx-=(.65*bell(h,7,10)-.64*bell(h,28,16))*smooth(u/23)*face
    depth=(4.25*bell(u,45,20)*bell(h,51,24)
           +1.6*bell(u,39,25)*bell(h,74,17)
           -2.7*bell(u,23,32)*bell(h,108,20))*front
    # 옆얼굴의 코부터 턱까지. 콧등의 방향을 살리고 입술을 한 단면 안에 모은다.
    depth+=front*(.26*bell(h,53,4.75)*bell(u,0,9)
                  -.49*bell(h,60,6.2)*bell(u,0,10)
                  -.71*bell(h,46,4.9)*bell(u,0,8)
                  +2.26*bell(h,35,4.46)*bell(u,0,11)
                  -1.4*bell(h,76,9)*bell(u,0,17)
                  -3.36*bell(h,33,12)*bell(u,0,15)
                  -.91*bell(h,32.8,3.65)*bell(u,0,9)
                  -1.51*bell(h,25.8,4.65)*bell(u,0,10)
                  -1.2*bell(h,15,6.85)*bell(u,0,20)
                  -5.52*bell(h,7,14)*bell(u,0,36))
    lip=bell(h,29,9)*bell(u,0,19)*front
    dx-=.045*u*lip
    dz=.72*bell(h,6,11)*face
    # 입꼬리 양끝의 검은 선과 중심의 밝은 틈이 보이도록 기본 표정을 중립에 가깝게 둔다.
    dz-=(.34*smooth(u/11)-.12)*lip
    dz+=.74*smooth((u-16)/22)*bell(h,14,16)*face

    # 안와, 흰자, 홍채, 속눈썹은 항상 같은 좌표계에서 돌아간다.
    eye=smooth((u-4)/13)*smooth((70-u)/16)*smooth((h-48)/17)*smooth((117-h)/20)*front
    dx+=eye*(.36-.037*(u-32))
    dz+=eye*(-.093*(u-32)-.32-.013*(h-79))
    # 눈웃음은 눈꼬리를 내리고 눈 밑과 입꼬리를 함께 올린다.
    if name=='Smile':
        dz+=lip*.99*smooth(u/11)
    for offset in (0,2738):
        sl=slice(8441+offset,9161+offset)
        dx[sl]+=.037*(u[sl]-31)+.24
        dz[sl]+=.032*(h[sl]-79)+.068*(u[sl]-31)
    x+=np.sign(x)*dx
    y-=depth
    z+=dz
    if name=='Smile':
        # 블렌드셰이프 합성 시 눈꺼풀 안쪽에서 깊이에 따라 올리는 양이 달라지지 않게 한다.
        u=abs(x)
        lift=smooth((u-3)/8)*smooth((79-u)/14)*smooth((-y-10)/25)
        lift*=smooth((z-1496)/21)*smooth((1584-z)/22)
        z+=lift*(1.2-.049*(u-28)-.78*smooth((u-45)/12))
    # 옆머리 뒤로 귓바퀴가 자연스럽게 이어지도록 귓불 아래를 머리에 붙인다.
    for start,end in [(10339,10747),(13077,13485),(13745,13945)]:
        ear=v[start:end]
        h=ear[:,2]-1458
        ear[:,0]-=np.sign(ear[:,0])*(2.1+2.35*smooth((78-h)/22))
        ear[:,1]+=3.05
        ear[:,2]+=1.8+.08*(h-72)
    for offset,side in [(0,-1),(2738,1)]:
        brows(v,offset,side,name)
        lashes(v,offset,side,name)

def brows(v,offset,side,name):
    # 바깥을 세우지 않은 가늘고 긴 눈썹. 안쪽의 높이가 감정을 전달한다.
    row=v[10107+offset:10243+offset].reshape(17,8,3)
    center=row.mean(1)
    radius=row-center[:,None,:]
    t=np.linspace(0,1,17)
    inner=1-smooth(t/.82)
    outer=smooth((t-.55)/.45)
    y=101.4+3.63*np.sin(2.72*t)+.4*t
    if name=='Sad':y+=7.4*inner-3.6*outer
    if name=='Angry':y-=7.1*inner-2.7*outer
    if name=='Surprise':y+=6.3+2.5*np.sin(t*np.pi)
    if name=='Smile':y+=1.9*np.sin(t*np.pi)+2.5*inner
    if name=='BrowUp':y+=7.5-2.*outer
    if name=='BrowDown':y-=5.25-2.4*outer
    center[:,0]=side*(14.2+43.1*t)
    center[:,2]=1458+y
    row[:]=center[:,None,:]+radius*[.65,.9,.87]

def lashes(v,offset,side,name):
    # 바깥 모서리의 짧은 두 획을 같은 눈매에서 뽑는다. 눈을 감는 쪽은 두께만 남긴다.
    closed=name==('Blink_Left' if side>0 else 'Blink_Right')
    for start,n,wing in [(9827,13,True),(9931,9,False)]:
        part=v[start+offset:start+offset+8*n].reshape(n,8,3)
        t=np.linspace(0,1,n)
        delta=part-part.mean(1,keepdims=True)
        p=part.mean(1)
        if wing:
            p[:,0]-=side*3.1*t**2.2
            p[:,2]-=(2.45 if closed else 2.5)*t**3
            p[:,1]+=6.8*t**2
        else:
            p[:,0]-=side*.32*t
            p[:,2]-=(.03 if closed else 1.06)*t**2
            p[:,1]+=7.6*t**2
        part[:]=p[:,None,:]+delta*[.84,.7,.82 if wing else 1.04]
    # 하단의 가는 아이라인과 가닥은 뭉치지 않도록 길이와 두께를 분리한다.
    for start,n,w,scale in [(10003,13,8,.55),(9494,37,9,.72),(9161,37,9,1.02)]:
        part=v[start+offset:start+offset+n*w].reshape(n,w,3)
        center=part.mean(1,keepdims=True)
        if closed and start==9161:scale=1.63
        part[:,:,2]=center[:,:,2]+(part[:,:,2]-center[:,:,2])*scale
    # 윗눈꺼풀의 곡면에서 잔속눈썹 한 가닥을 뽑아 올린다. 감을 때는 눈꼬리 쪽으로 눕힌다.
    t=np.linspace(0,1,8)
    strip=v[10293+offset:10309+offset].reshape(8,2,3)
    root=v[9161+offset:9494+offset].reshape(37,9,3)[23].mean(0)
    curve=np.column_stack((side*(6*t-1.6*t*t),-1.4-.28*t,
          -.27*t-1.33*t*t if closed else 1.6+1.68*t+1.62*t*t))
    w=(.62-.57*t**.83)[:,None]
    across=w*np.array([side*.48,.12,1.0]) if closed else w*np.array([-side*.75,-.17,.86])
    strip[:,0]=root+curve-across
    strip[:,1]=root+curve+across
    if closed:
        # 세분화된 피부와 본래 고리의 같은 위치에는 같은 변위를 준다.
        x,y,z=v.T
        u=x*side
        area=smooth((u-6)/9)*smooth((73-u)/14)*smooth((-y-13)/28)
        area*=smooth((z-1500)/20)*smooth((1560-z)/18)
        z+=area*(1.56*bell(u,33,12)-.58)
