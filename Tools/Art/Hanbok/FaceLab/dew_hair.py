"""기존 헤어의 실루엣을 수정하고 가르마에서 비녀까지 이어지는 묶음과 잔가닥을 추가한다."""
import numpy as np
import bpy,bmesh
from math import sin,cos,pi
from mathutils import Vector
def refine(hair):
    m=hair.data
    v=np.array([p.co for p in m.vertices],float)*1000
    v[:,2]-=1458
    # 앞머리와 귀 주변의 단면은 dew_fringe에서 한 번에 정리한다.
    # 관자놀이를 타고 꺾이는 두 가닥은 안쪽 곡률 반경에 비해 넓어 고리끼리 접혔다.
    for start in [14328,17298]:
        rings=v[start:start+330].reshape(33,10,3)
        bend=np.exp(-((np.arange(33)-10.5)/4.8)**2)[:,None,None]
        rings[:]-=.21*bend*(rings-rings.mean(1,keepdims=True))
        for _ in range(4):
            rings[1:-1]+=.19*bend[1:-1]*(rings[2:]+rings[:-2]-2*rings[1:-1])

    # 뒷자락에 걸리던 묶음을 뒤로 펼치되 고리별 굵기와 꼬리 본 가중치는 보존한다.
    strand=v[7203:7464].reshape(29,9,3)
    t=np.linspace(0,1,29)
    u=np.clip((t-.58)/.42,0,1)
    strand[:,:,1]+=(51*u*u*(3-2*u))[:,None]
    strand[:,:,0]-=(9*u*u)[:,None]

    # 의상의 뒷선에 맞춰 허리 아래에서 끝으로 갈수록 바깥으로 흐르게 한다.
    sections=[(i,29,9) for i in range(6942,8769,261)]
    sections.extend([(8769,25,10),(9019,21,7),(9166,17,6),(9268,21,7),(9415,17,6)])
    for idx,n,r in sections:
        bundle=v[idx:idx+n*r].reshape(n,r,3)
        path=bundle.mean(1)
        depth=path[:,1]
        f=np.clip((110-path[:,2])/390,0,1)
        weight=f*f*(3-2*f)
        f=np.clip((-path[:,2]-210)/255,0,1)
        swing=f*f*(3-2*f)
        relax=np.exp(-((path[:,2]+195)/171)**2)
        shift=weight*(52-32*relax)+swing*(23+np.clip((219-depth)*.77,0,63))
        bundle[:,:,1]+=shift[:,None]
    # 옆머리의 뿌리가 앞머리 표면을 가로질러 끊기지 않게 안으로 모은다.
    for a,b in [(13668,16638),(16638,19608),(1512,2529),(3249,4402)]:
        x,y,z=v[a:b].T
        factor=np.clip((z-122)/42,0,1)**1.5
        x*=1-.048*factor
        y+=2.9*factor
    v[:,2]+=1458
    m.vertices.foreach_set('co',(v/1000).astype('f').ravel())
    bm=bmesh.new();bm.from_mesh(m)
    uv=bm.loops.layers.uv.active
    deform=bm.verts.layers.deform.verify()
    group=hair.vertex_groups['Head'].index
    made=[]
    wisps=[]
    def strand(points,seed,side=1,mode='crown'):
        pts=np.array(points,float);pts[:,0]*=side
        path=[]
        for i in range(len(pts)-1):
            a,b,c,d=[pts[np.clip(i+j,0,len(pts)-1)] for j in (-1,0,1,2)]
            steps=3 if mode in ('nape','wisp') else 5
            for t in np.arange(steps)/steps:
                path.append(b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*b-a-3*c+d))))
        path.append(pts[-1])
        rings=[];coords={}
        n=7 if mode=='nape' else 6 if mode=='wisp' else 10
        prev=None
        for j,(x,y,z,w,h) in enumerate(path):
            tangent=Vector((path[min(j+1,len(path)-1)]-path[max(j-1,0)])[:3]).normalized()
            outward=Vector((x,y-7,z-111)).normalized() if mode=='crown' else Vector((x*.004,-1,0))
            if mode=='nape':outward=Vector((x,y-26,z-92)).normalized()
            width=outward.cross(tangent).normalized()
            if prev is not None and prev.dot(width)<0:width.negate()
            prev=width
            normal=tangent.cross(width).normalized()
            ring=[]
            for k in range(n):
                angle=k*2*pi/n
                p=Vector((x,y,z+1458))+width*(w*cos(angle))+normal*(h*sin(angle)+w*.09*cos(angle))
                vert=bm.verts.new(p*.001)
                vert[deform][group]=1.
                if mode=='wisp':
                    wisps.append((vert,.49*(1-j/(len(path)-1))+.09))
                ring.append(vert)
                tu=.5+.425*cos(angle)+.045*sin(seed+j*.13)
                tv=np.clip((151-(262-z)*.5+seed*.62)/124,.018,.98)
                if mode=='nape':tv=.074+.13*j/len(path)+.012*seed
                coords[vert]=((1040+tu*992)/2048,(680+tv*1360)/2048)
            if j:
                for k in range(n):
                    made.append(bm.faces.new((rings[-1][k-1],rings[-1][k],ring[k],ring[k-1])))
            rings.append(ring)
        made.append(bm.faces.new(tuple(reversed(rings[0]))))
        made.append(bm.faces.new(rings[-1]))
        for f in made[-((len(path)-1)*n+2):]:
            f.material_index=1;f.smooth=True
            for l in f.loops:l[uv].uv=coords[l.vert]
    for side in (-1,1):
        for j in range(5):
            # 두피의 둥근 단면을 따라 겹쳐진 묶음은 장식 아래쪽으로 모인다.
            a=.19+.251*j
            p=[]
            for k in range(8):
                t=k/7
                phi=a+.29*sin(pi*t)
                rad=sin(pi*(.31+.56*t))
                x=rad*89*sin(phi)
                y=8-102*cos(pi*(.31+.56*t))
                # 정수리에서 평평한 단면이 앞머리 밖으로 나오지 않게 뿌리를 묻는다.
                z=112+rad*94*cos(phi)-(9 if k==0 else 0)
                w=[3,11,14,15,15,13,10,2][k]
                p.append((x,y,z,w,4.5 if k in (2,3,4) else 2.8))
            strand(p,j,side)
        strand([(41,-46,172,2,1),(65,-42,150,10,5),(73,-36,130,14,5),(77,-32,115,13,5),(78,-29,99,8,3),(77,-31,84,.18,.1)],-2,side,'crown')
        strand([(34,-65,170,3,1.5),(56,-64,153,11,6),(67,-56,132,13,8),(72,-45,113,14,8),(76,-36,98,11,7),(78,-30,85,3,2),(80,-29,74,.2,.13)],0,side,'crown')
        strand([(31,-62,176,2,1),(58,-64,156,10,4),(72,-55,133,14,7),(77,-47,112,14,7),(78,-41,98,10,5),(80,-38,78,4,2),(78,-36,65,.1,.07)],-3,side,'side')
        strand([(31,-57,169,1.8,1),(56,-61,158,9,3.4),(72,-53,136,12,4.7),(80,-39,116,9,3.8),(80,-33,94,6,3.5),(79,-32,69,.13,.1)],1,side,'side')
        strand([(46,-57,171,1.4,.6),(72,-50,148,5,2),(79,-43,121,4.4,1.8),(84,-42,101,2.4,1.3),(85,-41,82,.1,.09)],2,side,'side')
        strand([(56,-58,157,2,1),(75,-67,129,6,2.2),(83,-53,100,5,2.1),(78,-48,74,3.5,1.8),(67,-52,53,2,1),(56,-58,44,.12,.08)],2,side,'side')
        strand([(40,-80,157,1.2,.55),(65,-78,131,2,1),(75,-66,106,1.45,.7),(74,-53,85,.83,.46),(70,-53,74,.09,.05)],-1,side,'side')
        strand([(70,-26,134,3,1),(87,-23,102,4,1.6),(88,-22,66,3,1.5),(84,-34,28,1.65,.84),(75,-42,4,.07,.05)],4,side,'side')
    strand([(3,-66,174,.76,.36),(-14,-94,147,2.2,1.1),(-15,-101,120,1.3,.65),(-10,-98,101,.69,.33),(-3,-93,94,.07,.04)],-3,1,'front')
    strand([(16,-67,172,.85,.39),(28,-92,144,1.69,.87),(34,-91,119,1.24,.52),(46,-81,98,.09,.05)],3,1,'front')
    for side in [-1,1]:
        # 귀 뒤와 목덜미 사이의 곡면을 따라 올린 묶음은 윗머리보다 어둡게 둔다.
        strand([(71,19,65,3,1),(80,33,67,14,4),(74,52,70,15,5),(64,72,78,14,4),(49,92,93,12,4),(22,102,119,2,.3)],1,side,'nape')
        strand([(65,18,50,2,1),(74,30,51,10,4),(68,49,56,12,5),(56,74,63,13,5),(33,97,79,13,5),(16,101,104,2,.4)],2,side,'nape')
        strand([(56,25,41,1,.5),(61,35,41,10,4),(56,56,46,12,4),(43,79,55,14,5),(24,99,74,12,5),(12,105,105,2,.3)],-1,side,'nape')
        strand([(30,28,31,1,.2),(42,47,30,7,3),(35,66,35,10,4),(24,87,44,11,5),(13,101,64,13,5),(3,108,98,7,1)],-2,side,'nape')
        strand([(2,50,28,2,.4),(10,68,27,6,2),(12,82,33,9,4),(8,96,47,10,5),(4,103,62,8,5),(-2,102,83,3,1)],-4,side,'nape')
        strand([(75,25,75,2,.5),(81,41,79,9,3),(73,61,85,12,5),(62,76,96,13,5),(47,92,108,10,4),(31,101,114,2,1)],-4,side,'nape')
    # 귓바퀴 뒤에서 올려 묶은 쪽으로 이어지는 잔결과 관자놀이의 가느다란 바깥 가닥.
    for side in (-1,1):
        strand([(75,7,84,.35,.23),(80,16,91,7,2.5),(80,34,99,10,4),
                (69,60,112,12,4.4),(43,88,128,8,3),(20,98,146,1.2,.6)],-1,side,'nape')
        strand([(72,5,70,.24,.16),(75,14,73,7.7,2.6),(79,31,81,11,3.25),
                (69,57,92,12,4.1),(53,80,105,10,3.8),(36,94,123,1,.45)],-4,side,'nape')
        strand([(53,17,32,.2,.1),(64,13,44,6,2.7),(73,12,56,9,3),
                (79,14,70,9,3.1),(79,20,83,8,3.6),(76,44,99,5,2.1),(65,65,112,1,.35)],1,side,'nape')
        strand([(67,3,55,.16,.09),(69,16,50,5.3,2.25),(68,31,48,8,3.5),
                (61,54,54,11,4),(44,78,67,8,3.5),(23,94,84,.3,.18)],-2,side,'nape')
        air=1 if side<0 else 0
        strand([(56,-58,169,1.13,.7),(78,-63,140,1.24,.62),(86,-58,111,.94,.48),
                (92+3*air,-42,90,.71,.4),(94+5*air,-28,70,.51,.28),
                (88+8*air,-22,55-8*air,.29,.16),(76+9*air,-21,50-10*air,.08,.04)],2,side,'wisp')
        # 75도에서 반대쪽 가닥이 입술과 턱끝에 붙어 보이지 않도록 귀 앞으로 감아 넣는다.
        strand([(78,-36,120,.65,.32),(84,-47,95,.94,.46),
                (86,-43,64,.72,.4),(77+2*air,-35,27,.5,.31),(79+2*air,-35,-6,.32,.17),
                (91,-49,-19-10*air,.08,.05)],-4,side,'wisp')
        strand([(17,-72,180,.7,.46),(38,-97,148,.9,.52),(51,-98+6*air,121,.63,.37),
                (58,-90+4*air,103,.41,.21),(62,-79,92+5*air,.08,.05)],1,side,'wisp')
    bmesh.ops.recalc_face_normals(bm,faces=made)
    bm.verts.index_update()
    lines={p.index:width for p,width in wisps}
    bm.to_mesh(m);bm.free();m.update()
    return lines
