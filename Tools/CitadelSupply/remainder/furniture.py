"""실측한 기존 건물의 평상, 선반과 조명 소켓에 맞춰 교체용 집기를 내보낸다."""
from pathlib import Path
import csv,json
src=Path(__file__).resolve().parent
exec((src/'build.py').read_text(encoding='utf-8').split('name=sys.argv')[0])
parts=json.loads((src/'parts.json').read_text())
def jar(x,y,z,w,d,h,lid):
    r=w*.5
    z-=h*.5
    n=(36,20,10)[level]
    def shape(p,m,wave=0):
        turn(x,y,[(z+a*h,b*r) for a,b in p],m,n,wave)
    lip=.83 if h<.26 else .62
    middle=.52 if h<.26 else .60
    body=[(0,.52),(.038,.54),(.07,.63),(.18,.78),(.32,.91),(middle-.08,.985),(middle,1),(middle+.09,.989),(.77,.916),(.86,lip+.04),(.9,lip-.025),(.93,lip),(.94,lip+.055),(.975,lip+.055),(1,lip+.02),(1,lip-.045),(.96,lip-.065),(.89,lip-.095),(.75,.834),(middle,.915),(.32,.836),(.14,.64),(.10,.49)]
    if level==1:body=[body[i] for i in (0,2,4,6,8,10,12,14,15,17,19,21,22)]
    if level==2:body=[body[i] for i in (0,4,6,10,14,15,17,19,22)]
    shape(body,1)
    if level<2:
        for a,b in [(.39,.95),(.795,.90)]:
            if a>.75 and lip<.8:b=.85
            for A,B in zip(body,body[1:]):
                if A[0]<=a<B[0]:
                    b=A[1]+(B[1]-A[1])*(a-A[0])/(B[0]-A[0])
                    slope=(B[1]-A[1])/(B[0]-A[0])
                    break
            # 장식 띠는 목 안을 가리지 않는 환형 단면으로 만든다.
            section=[(a-.012,b-.012*slope-.01),(a-.011,b-.011*slope+.01),(a+.011,b+.011*slope+.01),(a+.012,b+.012*slope-.01)]
            sweep([[V((x+rr*r*cos(tau*i/n),y+rr*r*sin(tau*i/n),z+hh*h)) for hh,rr in section[::-1]] for i in range(n+1)],2,True)
    if lid:
        shape([(.864,.78),(.94,.744),(1.014,.704),(1.035,.53),(1.039,.22)],3,.032)
        shape([(.914,.803),(.936,.812),(.95,.797)],0)
        shape([(1.04,.13),(1.065,.17),(1.085,.16),(1.09,.10)],2)
def lamp(x,y,z):
    n=8
    turn(x,y,[(z+a,b) for a,b in [(-.16,.07),(-.124,.092),(-.09,.096),(.09,.096),(.124,.092),(.16,.07)]],3,n)
    for sign in (-1,1):
        rings=[(z+sign*a,b) for a,b in [(.118,.094),(.126,.097),(.14,.097),(.146,.078),(.176,.07),(.18,.044),(.19,.04)]]
        turn(x,y,sorted(rings),0,n)
        if not level:turn(x,y,sorted([(z+sign*.112,.098),(z+sign*.119,.099)]),2,n)
    if level<2:
        for i in range(n):
            a=i*tau/n
            beam((x+.096*cos(a),y+.096*sin(a),z-.126),(x+.096*cos(a),y+.096*sin(a),z+.126),.009,.009,0)
def pad(x,y,z,w,d,h,m):
    n=(24,12,8)[level]
    def curve(t):return math.copysign(abs(t)**.32,t)
    def ring(a,r):
        return [V((x+.5*w*r*curve(cos(tau*i/n)),y+.5*d*r*curve(sin(tau*i/n)),z+a*h)) for i in range(n)]
    sweep([ring(a,r) for a,r in ([(-.5,.84),(-.36,.956),(-.16,1),(.10,.988),(.35,.935),(.5,.8)] if level<2 else [(-.5,.89),(0,1),(.5,.815)])],m,True)
    if not level:
        pts=ring(-.085,1.004)
        for a,b in zip(pts,pts[1:]+pts[:1]):beam(a,b,.004,.004,2,n=4)
def awning(y,style):
    # 6미터 길이의 차양을 천 폭으로 나눠 앞단에는 굽은 늘어짐과 술을 준다.
    n=(8,4,2)[level]
    for j in range(12):
        x=-3+j*.5
        def point(t,u,offset):
            sag=sin(t*pi)*.048 if style else .076*sin(t*pi)
            return V((x+t*.5,y+.95*u,3.10-.154*u-.047*sin(u*pi)-sag*u+offset))
        rings=[]
        for i in range(n+1):
            t=i/n
            rings.append([point(t,k/n,-.027) for k in range(n+1)]+[point(t,k/n,0) for k in range(n,-1,-1)])
        mat=3 if (j+style)%3 else (0 if style else 1)
        sweep(rings,mat)
        sweep([[point(i/n,1,-.135),point(i/n,1.018,-.135),point(i/n,1.018,.002),point(i/n,1,.002)] for i in range(n+1)],mat)
        if level<2:
            for i in range(n):
                beam(point(i/n,1.021,-.111),point((i+1)/n,1.021,-.111),.012,.012,2)
            beam(point(0,0,.009),point(0,1,.009),.018,.016,0)
    beam((-3.02,y,3.128),(3.02,y,3.128),.115,.115,0,n=12)
def furnish(key,groups):
    for x,y,z,w,d,h in groups:
        if key.endswith('Clay'):
            if h<.149:continue
            lid=any(a==x and b==y and hh==.045 for a,b,_,_,_,hh in groups)
            if key.startswith('CropShelter'):x,y=(-1.12,-.3585) if x<0 else (1.12,-.8585)
            jar(x,y,z,w,d,h,lid)
        elif w==.202:lamp(x,y,z)
        elif w==.06:
            beam((x,y,z-h*.49),(x,y,z+h*.49),w*.84,d*.96,3)
            for side in (-1,1):beam((x+side*.028,y,z-h/2),(x+side*.028,y,z+h/2),.006,d,0)
            beam((x,y-.113,z-h/2),(x,y-.113,z+h/2),w,.009,1)
        elif w==6:
            if z==3.161:awning(y,key.startswith('Row'))
        elif w!=.14:
            if h==.062 and z==1.223:z=1.229
            if h==.062 and z==.996:z=.993
            pad(x,y,z,w,d,h,3 if z<1.2 else 1)
    if key in ('CourtyardFarm_Linen','TimberCottage_Linen','PorchFarm_Linen'):
        x,y,d=(1.9946,-1.592,.84) if key.startswith('Porch') else (2.5328,-.085,1.15)
        pad(x,y,.531,.336,d,.082,3)
        pad(x,y+d*(.25 if key.startswith('Timber') else -.25),.625,.278,d*.262,.106,1)
        if not key.startswith('Courtyard'):pad(x,y+d*(.25 if key.startswith('Timber') else -.25),.72,.244,d*.205,.084,3)
mapping=[]
for original,groups in parts.items():
    key=original.split('.')[0]
    if not (key.endswith('_Clay') or key.endswith('_Linen') and key!='DyeHouse_Linen'):continue
    names=[]
    for level in range(3):
        v,f,uv,shading,plaster=[],[],[],[],set()
        furnish(key,groups)
        name=f'VIS_{key}_LOD{level}'
        save(name,v,f,only_lime=False)
        names.extend([name,len(bpy.data.meshes[name].loop_triangles)])
    mapping.append([original,key,*names,'Supply'])
bpy.ops.export_scene.fbx(filepath=str(src/'Furnishings.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
with (src/'mapping.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    csv.writer(stream).writerows([['source','key','LOD0','tris0','LOD1','tris1','LOD2','tris2','material'],*mapping])
