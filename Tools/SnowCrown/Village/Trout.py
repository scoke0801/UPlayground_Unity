"""얼음 좌판과 간판용 무지개송어. 몸통과 지느러미에 독립적인 결을 입힌다."""
from math import pi, cos, sin, sqrt


def install(env):
    g=env['g']
    g['colors'].update(Trout='a0ab95', Fin='b57246')
    loft,line=env['loft'],env['line']
    base=env['surface']
    mapped={}

    def surface(mesh):
        base(mesh)
        data=mesh.uv_layers.active.data
        for face in mesh.polygons:
            if face.vertices[0] not in mapped:
                continue
            a,b,c=coords=[mapped[i] for i in face.vertices]
            # 마개와 지느러미의 얇은 테두리는 원래의 평면 투영을 둔다.
            if abs((b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1]))>1e-9:
                for li,p in zip(face.loop_indices,coords):
                    data[li].uv=p
        mapped.clear()

    def fish(x,y,z,s=1):
        sign=z>2
        row=round((y+1.014)/.229)
        tray=round(x/1.037)
        flip=-1 if not sign and (tray==-1 or (tray==0 and row==1)) else 1
        angle=0 if sign else (.49,.68,.57)[(row+tray)%3]
        bend=0 if sign else .019*sin(5*row+tray+1.1)
        length=1 if sign else 1.09+.053*cos(row*4+tray)
        height=z if sign else 1.185+s*sqrt((.095*cos(angle))**2+(.064*sin(angle))**2)

        def point(t,d,h):
            u=t+.067
            dx=t*length
            dy=d*cos(angle)+h*sin(angle)+bend*sin(8*u)
            dz=h*cos(angle)-d*sin(angle)
            if not sign:
                dz=max(dz,(1.184-height)/s)
            return x+flip*dx*s,y+dy*s,height+dz*s

        # 주둥이에서 꼬리자루까지 종단별 두께와 위쪽 윤곽을 각각 잡는다.
        body=[(-.372,.009,.009,.003),(-.366,.021,.019,.004),
              (-.34,.035,.038,.007),(-.303,.044,.055,.01),
              (-.26,.053,.071,.01),(-.221,.059,.084,.009),
              (-.189,.062,.091,.006),(-.147,.064,.098,.003),
              (-.092,.064,.099,.004),(-.017,.061,.096,.006),
              (.054,.053,.084,.01),(.126,.04,.067,.011),
              (.19,.025,.044,.012),(.224,.018,.034,.012),
              (.256,.014,.032,.012),(.276,.011,.036,.012)]
        n=20
        start=len(g['vs'])
        rings=[]
        for j,(t,r,h,c) in enumerate(body):
            ring=[]
            for k in range(n):
                a=k*2*pi/n
                ring.append(point(t,-r*sin(a),c-h*cos(a)))
                mapped[start+j*n+k]=(.016+.968*(t+.372)/.648,.018+.964*(1-abs(2*k/n-1)))
            rings.append(ring)
        loft('Trout',rings)

        def flank(t,h):
            for left,right in zip(body,body[1:]):
                if left[0]<=t<=right[0]:
                    q=(t-left[0])/(right[0]-left[0])
                    r,m,c=[a+q*(b-a) for a,b in zip(left[1:],right[1:])]
                    return r*sqrt(max(0,1-((h-c)/m)**2))
            raise ValueError(t)

        def fin(rays,depth=0):
            # 지느러미 뼈가 뻗는 방향을 U로 놓고 끝으로 갈수록 얇게 접는다.
            start=len(g['vs'])
            rings=[]
            for i,(a,b,c,d) in enumerate(rays):
                ring=[]
                for j,(t,w) in enumerate([(0,-.006),(.52,-.004),(1,-.0015),
                                          (1,.0015),(.52,.004),(0,.006)]):
                    h=b+t*(d-b)
                    ring.append(point(a+t*(c-a),depth*(1+t*.24)+w,h))
                    mapped[start+6*i+j]=(.02+.96*t,.025+.95*i/(len(rays)-1))
                rings.append(ring)
            loft('Fin',rings)

        fin([(.246,.039,.39,.111),(.253,.034,.383,.085),
             (.257,.024,.359,.054),(.259,.012,.345,.01),
             (.257,.001,.357,-.033),(.253,-.011,.383,-.067),(.245,-.016,.39,-.084)])
        fin([(-.102,.09,-.045,.154),(-.064,.09,-.022,.152),
             (-.032,.089,.008,.137),(.003,.087,.042,.117),(.035,.081,.072,.099)])
        fin([(.154,.059,.186,.086),(.165,.05,.201,.079),(.178,.047,.21,.058)])
        fin([(.094,-.048,.154,-.091),(.114,-.039,.166,-.079),(.139,-.03,.189,-.053)])
        for side in (-1,1) if sign else (-1,):
            def detail(path):
                return [point(t,side*(flank(t,h)+.0006),h) for t,h in path]
            line('Slate',detail([(-.372,.003),(-.366,-.001),(-.34,-.012),
                                  (-.314,-.015),(-.291,-.011)]),.0033*s)
            line('Slate',detail([(-.24,.058),(-.219,.042),(-.21,.017),
                                  (-.209,-.01),(-.226,-.044),(-.244,-.055)]),.0034*s)
            eye=flank(-.293,.029)
            for m,r,profile in [('Gold',.021,[(-.01,.77),(.002,1),(.007,.89)]),
                                ('Slate',.015,[(.005,1),(.012,.86),(.014,.43)])]:
                loft(m,[[point(-.293+r*k*cos(i*pi/7),side*(eye+q),.029+r*k*sin(i*pi/7))
                         for i in range(14)] for q,k in profile])
            env['rod']('Ivory',point(-.299,side*(eye+.009),.035),
                       point(-.299,side*(eye+.015),.035),.004*s,8)
            fin([(-.192,-.026,-.107,-.033),(-.19,-.034,-.092,-.049),
                 (-.184,-.041,-.088,-.064),(-.17,-.048,-.098,-.074)],side*.054)

    env.update(fish=fish,surface=surface)
