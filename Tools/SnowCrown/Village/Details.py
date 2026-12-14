"""마을 기본 모델의 발자국과 슬롯 순서를 유지하는 근접 장식 패스."""
from pathlib import Path
from math import sin,cos,pi,tau
import runpy,bpy,bmesh
from mathutils import Vector as V
ROOT=Path(__file__).resolve().parent
lib=runpy.run_path(str(ROOT/'build.py'))
g=lib['bake'].__globals__
box,rod,loft,line,turn=(lib[k] for k in ('box','rod','loft','line','turn'))
S,G,B,W,I,L,T='Slate Gold Wood Ivory Ice Light Tile'.split()
signs=(-1,1)
names=['HouseA','HouseB','HouseC','Workshop']
stats={}

def trim(m,x,y,z,w,d,h,cut=.015):
    k=min(cut,w*.23,d*.31,h*.23)
    loft(m,[[(x+a*(w/2-q),y+b*(d/2-q),z+c) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]] for c,q in [(-h/2,k),(-h/2+k,0),(h/2-k,0),(h/2,k)]])

def plate(x,y,z,r,m=G):
    loft(m,[[(x+a*q,y+b,z+c*q) for a,c in [(0,r),(.64*r,0),(0,-r),(-.64*r,0)]] for b,q in [(.016,.96),(-.012,1),(-.033,.73)]])

def window(x,y,z,w,h,side=False):
    start=len(g['vs'])
    for s in signs:
        a=s*(.5*w+.035)
        trim(S,a,-.106,0,.101,.168,h+.176)
        box(G,a,-.198,0,.022,.018,h+.013)
        # 창대 받침은 벽까지 연결한다.
        p=s*w*.354
        trim(B,p,-.073,-h/2-.245,.117,.167,.298)
        rod(B,(p,-.09,-h/2-.359),(p,-.205,-h/2-.114),.057,5)
        rod(G,(p,-.147,-h/2-.293),(p,-.192,-h/2-.293),.029,6)
        for k in signs:
            trim(G,a,-.183,k*(h*.5-.072),.109,.074,.063)
        rod(B,(s*w*.313,-.148,h*.231),(s*w*.17,-.148,h*.49),.032,5)
        rod(B,(s*w*.17,-.148,h*.49),(0,-.148,h*.23),.024,5)
    trim(B,0,-.119,h*.5+.033,w+.26,.277,.083)
    trim(G,0,-.231,-h*.5-.056,w+.261,.033,.044)
    plate(0,-.183,h*.23,.086)
    if w>1.8:
        for i in [-1,1]:
            for k in signs:
                rod(G,(i*w*.32,-.155,h*.23),(i*w*.32+k*.114,-.155,h*.331),.022,5)
                rod(G,(i*w*.32+k*.114,-.155,h*.331),(i*w*.32,-.155,h*.448),.022,5)
    def transform(p):
        a,b,c=p
        if side=='back':return x-a,y-b,z+c
        if side:return x-side*b,y+side*a,z+c
        return x+a,y+b,z+c
    g['vs'][start:]=[transform(p) for p in g['vs'][start:]]

def doorway(x,y,z=.39):
    for s in signs:
        p=x+s*.136
        # 고리 손잡이와 받침판
        plate(p,y-.196,z+.882,.221,S)
        rod(G,(p,y-.22,z+.885),(p,y-.254,z+.885),.089,10)
        line(G,[(p+.074*cos(i*tau/16),y-.311,z+.815+.105*sin(i*tau/16)) for i in range(17)],.016,5)
        for h in [.35,1.43]:
            for q in [.391,.654]:rod(G,(x+s*q,y-.236,z+h),(x+s*q,y-.267,z+h),.032,7)
            plate(x+s*.31,y-.254,z+h,.088)
        trim(B,x+s*.438,y-.191,z+1.854,.667,.068,.099)
        for q in [.194,.679]:
            box(B,x+s*q,y-.187,z+.886,.047,.064,.936)
        trim(S,x+s*.905,y-.175,z+.156,.245,.318,.318)
        trim(G,x+s*.905,y-.175,z+.31,.257,.328,.052)
        trim(G,x+s*.905,y-.175,z+1.955,.229,.265,.065)
        line(G,[(x+s*a,y-.27,z+b) for a,b in [(.901,.331),(.901,1.947),(.763,2.299),(0,2.853)]],.023)
    for j in range(3):
        a=y-.544-.513*j
        trim(S,x,a,z*(3-j)/3-.048,2.048,.037,.038)
    trim(B,x,y-.202,z+1.993,1.571,.115,.079)

def boards(x,y,w,d,h,start):
    # 입면의 가로 널판과 맞댄 끝선. 창면보다 뒤에 머물게 한다.
    count=round((h-start)/.301)
    for j in range(count):
        dz=(h-start)/count
        z=start+(j+.5)*dz
        for f in signs:
            box(B,x,y+f*(d*.5+.017),z,w-.074,.045,dz-.018)
            box(B,x+f*(w*.5+.017),y,z,.045,d-.074,dz-.018)
    for f in signs:
        trim(S,x,y+f*(d*.5+.047),start+.053,w-.057,.114,.124)
        trim(S,x+f*(w*.5+.047),y,start+.053,.114,d-.057,.124)

def house(k):
    d=[-.79,.74,0][k]
    h=[3.8,4.13,4.55][k]
    rise=[3.34,3.45,2.78][k]
    boards(0,0,5.91,4.06,h-.19,.622)
    for s in signs:
        a=d+s*1.15
        trim(B,a,-3.17,3.032,.29,.299,.189)
        trim(G,a,-3.17,2.937,.285,.278,.064)
        trim(G,a,-3.17,1.051,.233,.234,.075)
        box(G,a,-3.284,1.997,.032,.021,1.774)
        for j in [1.207,2.789]:
            plate(a,-3.304,j,.085)
        trim(S,a,-3.17,.824,.253,.252,.281)
        rod(B,(a,-3.17,2.606),(a-s*.47,-3.17,3.184),.066,6)
        if s==1:trim(G,d,-3.273,3.191,2.369,.074,.053)
        # 눈을 받는 처마 아래 돌출된 서까래와 고정쇠
        for j in range(-4,5):
            b=j*.469
            trim(B,s*3.102,b,h-.313,.571,.118,.165)
            box(G,s*3.338,b,h-.318,.051,.135,.156)
        for j in [-1,0,1]:
            b=j*1.752
            rod(B,(s*3.003,b,h-.954),(s*3.35,b,h-.307),.073,5)
        for j in signs:
            # 모서리의 석재 띠
            trim(T,s*2.957,j*2.031,h-.672,.356,.368,.161)
            trim(G,s*2.957,j*2.031,h-.743,.37,.379,.038)
            for a0 in range(1,6):
                u=a0/6
                z=h+rise*(1-u)**1.48+.33*(1-u)
                box(B,s*3.395*u,j*2.343,z-.203,.123,.391,.154)
            for a0 in range(1,5):
                box(B,s*1.81,j*2.081,h-.34*a0,.121,.139,.316)
    for i in range(-3,4):
        trim(B,d+.309*i,-3.254,3.347,.103,.285,.127)
    plate(d,-3.328,3.199,.146)
    if k==2:
        for s in signs:
            x=s*1.77
            for a in signs:
                trim(G,x,-2.328,3.27+a*.226,1.32,.034,.039)
    elif k==1:
        # 양옆 가죽끈에 매단 왼쪽 창의 접이식 목제 차양
        for i in range(9):
            x=-1.98+(i-4)*.161
            y=-2.08
            loft('Roof' if i%3 else 'Wood',[[(x+u,y+v,3.048+v*.51+q) for u,q in [(-.079,-.042),(.079,-.042),(.079,.042),(-.079,.042)]] for v in [.048,-.537]])
        trim(B,-1.98,-2.597,2.771,1.491,.083,.105)
        trim(W,-1.98,-2.597,2.847,1.513,.098,.049)
        for s in signs:
            x=-1.98+s*.653
            rod(S,(x,-2.114,3.383),(x,-2.595,2.776),.025)
            trim(G,x,-2.614,2.764,.058,.094,.116)
    elif k==0:
        for s in signs:
            a=1.98+s*.798
            for j in range(3):box(S,a+s*j*.084,-2.106,1.877,.078,.124,1.568)
            for j in signs:trim(B,a+s*.084,-2.177,1.877+j*.55,.241,.079,.098)

def workshop():
    boards(-.68,.3,8.67,4.61,3.62,.425)
    for i in range(3):
        x=-3.56+2.88*i
        for s in signs:
            a=x+s*1.39
            trim(T,a,-2.09,.539,.248,.303,.229)
            trim(G,a,-2.09,.697,.235,.294,.073)
            trim(G,a,-2.09,3.439,.217,.285,.092)
        for j in range(-3,4):
            trim(B,x+j*.399,-2.196,3.587,.116,.55,.158)
        # 채광창 하부의 격자와 줄눈
        for j in range(5):
            a=x+.045+j*.262
            top=4.46+j*.261
            trim(B,a,-2.065,(3.821+top)/2,.095,.106,top-3.821)
        rod(G,(x-.91,-2.086,3.882),(x+1.266,-2.086,5.177),.032,6)
        plate(x+.783,-2.181,4.352,.214)
    for x in [-4.48,-1.94]:
        for z,r in [(5.16,.655),(5.413,.657),(6.611,.454)]:
            turn(S,x,1.64,z,[(0,r),(.095,r)],16)
    for x in [-3.63,-1.92]:
        for s in signs:
            trim(S,x+s*.594,-2.865,.95,.116,.963,.171)
            rod(G,(x+s*.594,-3.331,.951),(x+s*.594,-3.381,.951),.042,8)
        trim(B,x,-2.87,.514,.942,.149,.125)
    for y in [-3.932,-3.19]:
        for s in signs:
            trim(G,4.17+s*.618,y,2.995,.054,.059,1.093)
    trim(B,2.201,-2.17,3.337,2.379,.418,.179)
    for s in signs:lib['lantern'](2.201+s*1.06,-2.263,3.248)

def detailed(name):
    def plan():
        events=[]
        def observe(fn,kind):
            def call(*args,**kwargs):
                events.append((kind,args,kwargs))
                return fn(*args,**kwargs)
            return call
        g['window']=observe(lib['window'],window)
        g['door']=observe(lib['door'],doorway)
        try:lib['plans'][name]()
        finally:
            g['window']=lib['window']
            g['door']=lib['door']
        def bounds():
            return [(min(a),max(a)) for a in zip(*g['vs'])]
        before=bounds()
        slots=list(dict.fromkeys(g['slots']))
        count=sum(len(f)-2 for f in g['fs'])
        for func,args,kwargs in events:func(*args,**kwargs)
        if name=='Workshop':workshop()
        else:house(names.index(name))
        after=bounds()
        assert slots==list(dict.fromkeys(g['slots']))
        assert all(abs(a-b)<.001 for pair,pair2 in zip(before,after) for a,b in zip(pair,pair2)),(name,before,after)
        stats[name]=[count,sum(len(f)-2 for f in g['fs']),slots,str(after)]
    return plan

def run():
    previous=bpy.context.window.scene
    scene=bpy.data.scenes.new('SnowDetailReview')
    materials=set(bpy.data.materials)
    try:
        bpy.context.window.scene=scene
        g['plans']={n:detailed(n) for n in names}
        g['objects']={}
        g['mats']={k:bpy.data.materials.get('Village_'+k) or lib['material'](k) for k in lib['colors']}
        for n in names:
            obj=lib['bake'](n,scene)
            assert obj.name==n and obj.data.name==n
            g['objects'][n]=obj
            bpy.context.view_layer.update()
        for n,obj in g['objects'].items():lib['export'](n,obj)
        # 촬영은 상세 패스만 별도 이름으로 보존한다.
        def capture(sc,obj,name,close=False,back=False):
            if not close and not back:
                lib['photo'](sc,obj,name+'Detail',True)
                if name in ('HouseA','Workshop'):lib['photo'](sc,obj,name+'DetailWide')
        class Views(dict):
            def __missing__(self,key):return self['HouseA']
        g['objects']=Views(g['objects'])
        g['photo']=capture
        lib['reviews'](scene)
    finally:
        bpy.context.window.scene=previous
        sky=scene.world
        for ob in list(scene.objects):
            data=ob.data
            bpy.data.objects.remove(ob,do_unlink=True)
            if not data.users:bpy.data.batch_remove(ids=[data])
        bpy.data.scenes.remove(scene)
        if sky and not sky.users:bpy.data.worlds.remove(sky)
        for m in set(bpy.data.materials)-materials:
            if not m.users:bpy.data.materials.remove(m)
    return stats

if __name__=='__main__':report=run()

