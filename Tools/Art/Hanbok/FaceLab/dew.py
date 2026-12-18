"""Pearl의 스킨과 표정 키를 유지하며 Dew를 별도 제작한다."""
from pathlib import Path
import bpy,numpy as np,sys,subprocess,json
from mathutils.bvhtree import BVHTree
from collections import Counter
sys.path.insert(0,str(Path(__file__).resolve().parent))
import dew_studio as studio
import dew_portrait
assert bpy.app.background
out=studio.out
src=out.parent/'Pearl'
tmp=Path('output/dew').resolve()
tag=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else 'Dew'
assert tag=='Dew' or tag.startswith('trial')
assert 'FINISHED' in bpy.ops.wm.open_mainfile(filepath=str(src/'Maehwa.blend'))
bpy.context.preferences.filepaths.save_version=0
sc=bpy.context.scene
head=sc.objects['MH_Head'];hair=sc.objects['MH_Hair']
mesh=head.data
keys=mesh.shape_keys.key_blocks
assert len(mesh.vertices)==14902 and len(keys)==15 and len(hair.data.vertices)==21338
def coords(points):
    p=np.empty(len(points)*3,'f')
    points.foreach_get('co',p)
    return p.reshape(-1,3)
def run():
    base=coords(keys[0].data)
    combined=np.vstack([base,coords(hair.data.vertices)])
    raw=''.join(f'{i if i<len(base) else len(base)-i-1} {x} {d} {z}\n' for i,(x,d,z) in enumerate(combined))
    result=subprocess.run([str(tmp/'dew.exe')],input=raw,text=True,capture_output=True,check=True)
    p=np.fromstring(result.stdout,sep=' ',dtype='f').reshape(-1,3)
    assert p.shape==combined.shape and np.isfinite(p).all()
    delta=p[:len(base)]-base
    for k in keys:
        k.data.foreach_set('co',(coords(k.data)+delta).ravel())
    mesh.vertices.foreach_set('co',p[:len(base)].ravel())
    hair.data.vertices.foreach_set('co',p[len(base):].ravel())
    mesh.update();hair.data.update();bpy.context.view_layer.update()
def ease(x):
    t=np.clip(x,0,1)
    return t*t*(3-2*t)
def gauss(x):return np.exp(-x*x)
def relax(v):
    # 가중 라플라시안으로 고리 바깥에서 생긴 단차를 완화한다. 눈꺼풀과 입술 경계는 고정한다.
    e=np.array([edge.vertices for edge in mesh.edges])
    e=np.vstack((e,e[:,::-1]))
    a,b=e.T
    n=len(v)
    x,d,h=v.T;x=abs(x);d=-d;h=h-1458
    weight=np.where((np.arange(n)<5898)|(np.arange(n)>=14245),1.,0.)
    for start in (5898,6601,7304):
        weight[start:start+216]=np.repeat([1.,.85,.48,.18],54)
    weight*=.55*(1-.93*gauss(x/10)*gauss((h-53)/12))*(1-.82*ease((h-59)/18))
    weight*=1-.85*ease((7-h)/6)
    for j in range(24):
        w=1/np.maximum(np.linalg.norm(v[a]-v[b],axis=1),.02)
        denom=np.bincount(a,w,minlength=n).clip(.0001)
        shift=np.column_stack([np.bincount(a,w*t,minlength=n)/denom for t in (v[b]-v[a]).T])
        v+=weight[:,None]*shift
    return v
expressions={'Smile':(1.23,.06,2.7),'Sad':(.94,.02,-2.15),'Angry':(1.06,.45,-1.4),
    'Surprise':(.65,3.75,0),'Open':(1,3.3,0),'A':(1.03,4.7,0),'I':(1.24,1.15,.95),
    'U':(.62,1.62,0),'E':(1.15,2.65,.65),'O':(.74,4.32,0)}
def lips(v,name):
    width,opening,smile=expressions.get(name,(1.,0.,.36))
    # 원래 위아래 입술을 덮던 색면을 구강 안쪽에 두고 실제 입술 고리로 발음한다.
    # 아래턱과 입 주변 살이 아랫입술을 따라간다.
    x,d,z=v.T
    follow=ease((1498-z)/18)*ease((-d+12)/65)*gauss(x/46)
    z-=opening*1.32*follow
    d+=opening*.18*follow
    for j in range(13):
        row=v[7304+54*j:7358+54*j]
        angle=(np.arange(54)-8)*(2*np.pi/54)
        u=np.sin(angle);a=np.cos(angle)
        upper=a>0
        r=[21.6,19.6,17.5,15.6,14,13,12.4,12.05,12,12.3,12,9.8,5.3][j]
        t=[.03,.19,.43,.62,.79,.92,.98,1,1,1,1,1,1][j]
        height=np.where(upper,[7.7,6.1,4.35,3.05,2.15,1.37,.76,.34,.42,1.19,2.68,3.78,4.25][j],
                              [11,8.8,6.5,4.45,2.8,1.65,.91,.34,.42,1.24,2.72,4.1,4.75][j])
        x=r*u*(1+(width-1)*t)
        z=29.65+.68*u**2+smile*t*u**2+height*a
        z+=opening*(a*(.65+.35*t)-.64)
        center=np.where(upper,[81.12,80.68,80.4,80.18,79.93,79.55,78.75,77.1,76.4,74.85,72.7,70,68][j],
                               [68.6,70.1,72.78,74.95,75.8,75.92,75.86,75.25,74.8,73.55,71.5,69.5,68][j])
        corner=[68.2,68.6,69.25,69.9,70.65,71.1,71.38,71.4,70.97,69.82,67.8,66.4,66.2][j]
        depth=corner+(center-corner)*abs(a)**2.3
        depth+=t*((1-width)*3.1-opening*(.17-.14*a))
        target=np.column_stack((x,-depth,z+1458))
        row+=([0,.24,.58,.85]+[1]*9)[j]*(target-row)
    v[8006]=(0,-65.7,1487.65-.64*opening)
    for j in range(5):
        row=v[13485+44*j:13529+44*j]
        angle=np.arange(44)*np.pi/22
        r=[.03,.52,1,.93,.16][j]
        u=r*np.cos(angle);a=-r*np.sin(angle)
        row[:,0]=12.3*width*u
        row[:,1]=-72.35+4.8*u*u+(2.1 if j>2 else 0)+.16*opening
        row[:,2]=1487.65+(.68+smile)*u*u+(2.05+opening)*a-.64*opening
    gloss=v[13705:13745]
    gloss[:,0]*=width
    gloss[:,1]+=-75.92-gloss[:,1].mean()+.31*opening-2.9*(1-width)+.50
    gloss[:,2]+=1485.92-gloss[:,2].mean()-1.58*opening
def blink(v,side):
    x,d,h=v.T
    u=abs(x)
    z=h-1458
    # 안와를 뒤집지 않도록 상하 순서를 보존한 채 압축한다.
    line=74.1+.088*(u-37)+.047*(d+65)
    w=ease((u-5)/11)*ease((76-u)/13)*ease((-d-19)/19)*(x*side>0)
    w*=ease((z-47)/16)*ease((111-z)/17)
    start=5898 if side>0 else 6601
    w*=.25
    for ring,t in enumerate([.31,.57,.83,.99,1,1,1,1,1,1,1,1,1]):
        w[start+54*ring:start+54*(ring+1)]=t
    w[start+702]=1
    ids=np.arange(len(v))
    skin=(ids<8009)|(ids>=14245)
    close=line-z+.035*(z-78)
    h[skin]+=(close*w)[skin]
    # 세분화로 추가된 정점은 이웃 고리의 변위 가중치를 따른다.
    adj={}
    for e in mesh.edges:
        a,b=e.vertices
        if a>=14245:adj.setdefault(a,[]).append(b)
        if b>=14245:adj.setdefault(b,[]).append(a)
    old=w.copy()
    for _ in range(6):
        for i,ns in adj.items():w[i]=np.mean(w[ns])
    w[14245:]=np.where(w[14245:]>.84,1.,w[14245:])
    h[14245:]+=((w-old)*close)[14245:]
    offset=2738 if side>0 else 0
    for l,r in [(8009+offset,10107+offset),(10243+offset,10339+offset),((14095 if side>0 else 13945),(14245 if side>0 else 14095))]:
        for i in range(l,r):
            j=i-offset
            a=u[i]
            depth=70.95-.102*(a-20)-.0053*(a-25)**2
            if j<9161:
                d[i]=-depth+9+.46*(d[i]+depth)
                h[i]=1458+line[i]+.76*(z[i]-79)
            elif 10003<=j<10107:
                # 감은 눈의 윗주름도 원래 단면의 두께와 앞뒤 순서를 남긴다.
                h[i]=1458+line[i]+2.65+.16*(z[i]-94)
                d[i]=-depth-.62+.22*(d[i]+depth)
            elif 9161<=j<9494 or 9827<=j<10003:
                h[i]=1458+line[i]+(.32*(z[i]-87)+.32)*(.12+.88*ease((a-17)/9))
                d[i]=-depth-2.25+.12*(d[i]+depth)
            else:
                # 아랫속눈썹 안쪽 끝이 한 줄로 납작해지지 않도록 세로 두께를 남긴다.
                h[i]=1458+line[i]+.071*(z[i]-69)
                d[i]=-depth-2.25+.19*(d[i]+depth)
def eyes(v):
    # 각막과 흰자의 깊이 차가 눈꼬리에서 역전되지 않게 부품별 곡률을 맞춘다.
    for offset in [0,2738]:
        for l,r in [(8009,8441),(8441,8873),(8873,9161)]:
            part=v[l+offset:r+offset]
            x,d,z=part.T
            u=abs(x)
            if l==8009:
                d+=1.15*gauss((u-42)/17)
            else:
                x[:]=np.sign(x)*(36.8+(u-36.8)*1.027)
                d-=.34+.64*gauss((u-47)/6)
        # 눈꼬리의 두 갈래를 가늘게 모은다.
        for l,r in [(9827,9931),(9931,10003)]:
            part=v[l+offset:r+offset]
            x,d,z=part.T
            u=abs(x)
            x*=1-.026*ease((u-54)/12)
            z-=ease((u-47)/15)*(1.9 if l==9827 else -.55)
        # 눈썹 꼬리와 눈 사이 간격
        brow=v[10107+offset:10243+offset]
        brow[:,2]-=2.1+.8*ease((abs(brow[:,0])-35)/20)
        brow[:,1]+=.58
        for first in [8873,8969,9065]:
            shine=v[first+offset:first+offset+96]
            shine[:,1]-=.58
            shine[:,2]+=.12
def contact(v):
    # 눈썹을 표정마다 이마 위에 놓고, 반사점은 평면 이동 대신 홍채 곡률에 맞춘다.
    def surface(lo,hi):
        tris=[list(t.vertices) for t in mesh.loop_triangles if lo<=min(t.vertices)<hi or (lo==0 and min(t.vertices)>=14245)]
        return BVHTree.FromPolygons(v,tris,all_triangles=True)
    def fit(tree,row,distance,thickness):
        delta=[]
        for x,y,z in row:
            loc=tree.ray_cast((x,-200,z),(0,1,0))[0]
            if loc is None:raise RuntimeError((x,y,z))
            delta.append(loc.y-y)
        d=np.array(delta)
        row[:,1]+=d-distance-thickness*(d-d.mean())
    face=surface(0,8009)
    for start in [10107,12845]:
        for row in v[start:start+136].reshape(17,8,3):fit(face,row,.42,.32)
def catchlights(v):
    # 홍채의 현재 모양에서 매번 곡면을 다시 구한다. 작은 고리의 깊이를 거듭 압축하지 않는다.
    lat=np.linspace(.075,np.pi-.075,8)[:,None]
    az=np.arange(12)[None,:]*(np.pi/6)
    constants=[(-.432,.287,.147,.139),(.431,-.41,.062,.059),(-.136,-.679,.035,.049)]
    for offset in (0,2738):
        tris=[list(t.vertices) for t in mesh.loop_triangles if 8441+offset<=min(t.vertices)<8873+offset]
        iris=BVHTree.FromPolygons(v,tris,all_triangles=True)
        surface=v[8441+offset:8873+offset]
        center=.5*(surface.min(0)+surface.max(0))
        radius=np.ptp(surface,axis=0)*.5
        for start,(cx,cz,rx,rz) in zip([8873,8969,9065],constants):
            row=v[start+offset:start+offset+96]
            row[:,0]=center[0]+radius[0]*(cx+rx*np.sin(lat)*np.cos(az)).ravel()
            row[:,2]=center[2]+radius[2]*(cz+rz*np.cos(lat)).repeat(12)
            depth=np.array([iris.ray_cast((x,-200,z),(0,1,0))[0].y for x,y,z in row])
            # 삼각형 경계에서 광점의 극점이 접히지 않도록 국소 접평면 위에 얹는다.
            plane=np.column_stack((row[:,0],row[:,2],np.ones(len(row))))
            estimate=plane@np.linalg.lstsq(plane,depth,rcond=None)[0]
            row[:,1]=estimate+np.min(depth-estimate)-.238+(.146*np.sin(lat)*np.sin(az)).ravel()
def silhouette(v):
    # mm 단위의 연속 변형장을 피부와 눈 부품, 모든 표정에 공통 적용한다.
    x,y,z=v.T
    u=abs(x)
    h=z-1458
    front=ease((-y+6)/50)
    eye=front*ease(u/15)*ease((74-u)/17)*ease((h-48)/16)*ease((118-h)/22)
    jaw=ease((-y+21)/49)*ease((128-h)/60)
    # 눈 사이 간격을 보존하면서 눈꼬리와 볼의 바깥선을 안쪽으로 모은다.
    dx=-.092*u*jaw-.037*u*front*gauss((h-79)/29)
    dx-=eye*(.158*(u-36)+1.1)
    dz=-.258*(h-79)*eye-1.2*front*gauss(h/24)
    # 광대 옆면과 눈두덩은 뒤로, 턱끝은 아랫입술 아래에서부터 앞으로 잇는다.
    depth=front*(-4.6*gauss((u-51)/21)*gauss((h-54)/28)
                 -2.2*gauss((h-80)/14)*gauss((u-34)/25)
                 +4.9*gauss((h-10)/14)*gauss(u/26)
                 +1.25*gauss((h-27)/4)*gauss(u/14)
                 -1.65*gauss((h-35)/5)*gauss(u/15)
                 -2.5*gauss((h-54)/8)*gauss(u/10)
                 +1.35*gauss((h-69)/11)*gauss(u/10))
    x+=np.sign(x)*dx
    y-=depth
    z+=dz

def features():
    base=relax(coords(keys[0].data).astype(float)*1000)
    # 원래 피부 UV를 공유하던 입술 안쪽 벽만 구강 전용 칸에 넣는다.
    uv=mesh.uv_layers.active.data
    for p in mesh.polygons:
        if min(p.vertices)<7304+54*7 or max(p.vertices)>8006:continue
        for idx in p.loop_indices:
            i=mesh.loops[idx].vertex_index
            t=(i-7304-8)*np.pi/27
            r=(i-7304)//54
            u=np.sin(t);h=np.cos(t)
            if r==13:u=h=0
            if r>=10:u*=.9;h*=.6
            uv[idx].uv=((1300+230*u)/2048,(597+28*h)/2048)
    for loop in mesh.loops:
        i=loop.vertex_index-13485
        if 0<=i<220:
            t=i*np.pi/22
            radius=[.03,.52,1,.93,.16][i//44]
            uv[loop.index].uv=((1300+231*radius*np.cos(t))/2048,(597-31*radius*np.sin(t))/2048)
    eyes(base)
    x,d,z=base.T
    h=z-1458
    # 눈매를 낮춰 평상시 윗눈꺼풀이 홍채 상단을 덮도록 한다.
    fall=gauss((abs(x)-37)/27)*ease((-d-27)/19)
    z-=1.82*fall*gauss((h-90)/10)
    z+=.56*fall*gauss((h-65)/6)
    d+=.72*gauss(x/9)*gauss((h-53)/5)*ease((-d-55)/15)
    d-=.71*gauss(x/17)*gauss((h-6)/7)*ease((-d-38)/16)
    x*=1.+.036*gauss((h-13)/14)*gauss(x/29)
    z-=.76*gauss((abs(x)-18)/14)*gauss((h-10)/13)*ease((-d-16)/32)
    # 미소를 살짝 남기고 눈썹 안쪽의 높이를 정돈한다.
    for i in [10107,12845]:
        row=base[i:i+136]
        row[:,2]-=1.95*gauss((abs(row[:,0])-25)/21)
    original=coords(keys[0].data)
    for key in keys:
        v=base.copy()
        lips(v,key.name)
        if key.name=='Smile':
            # 미소에서 아랫눈꺼풀과 볼이 함께 올라간다.
            x,d,z=v.T
            lift=ease((z-1499)/16)*ease((1570-z)/15)*ease((-d-19)/19)*ease((abs(x)-4)/12)*ease((78-abs(x))/14)
            lift[5898:7304]=1
            z+=1.16*lift
            d-=.72*gauss((z-1509)/7)*gauss((abs(x)-40)/21)*ease((-d-31)/18)
        if key.name.startswith('Blink'):blink(v,1 if key.name=='Blink_Left' else -1)
        if key.name in ('Sad','Angry','Surprise'):
            x,d,z=v.T
            # 감은 눈에 다른 감정이 합쳐져도 같은 단면 안에서 상하가 역전되지 않게 한다.
            # 눈꺼풀 안쪽에서는 높이에 따르는 가중치 차이를 없애고 바깥쪽에서만 감쇠한다.
            top=ease((z-1493)/20)*ease((1583-z)/24)*ease((-d-12)/23)*ease((abs(x)-1)/13)*ease((87-abs(x))/18)
            if key.name=='Surprise':z+=top*(1.45+.058*(z-1534))
            if key.name=='Angry':z-=3.6*top*((67-abs(x))/48)
            if key.name=='Sad':z-=3.75*top*((abs(x)-19)/43)
        for start in [10107,12845]:
            sl=slice(start,start+136)
            v[sl]+=(coords(key.data)[sl]-original[sl])*1000
        silhouette(v)
        dew_portrait.contour(v,key.name)
        contact(v)
        catchlights(v)
        key.data.foreach_set('co',(v*.001).astype('f').ravel())
    mesh.vertices.foreach_set('co',coords(keys[0].data).ravel())
    mesh.update();bpy.context.view_layer.update()
def inspect():
    tris=[list(t.vertices) for t in mesh.loop_triangles if min(t.vertices)<8009 or min(t.vertices)>=14245]
    def intersect(v):
        tree=BVHTree.FromPolygons(v,tris,all_triangles=True)
        return [(tris[i],tris[j]) for i,j in tree.overlap(tree) if i<j and not set(tris[i]).intersection(tris[j])]
    seen={}
    for key in keys:
        hits=intersect(coords(key.data))
        seen[key.name]=len(hits)
        if hits:print(key.name,len(hits),hits[:2],flush=True)
    print('SKIN',seen,flush=True)
    return seen
def save():
    sc.name='Maehwa '+tag
    sc.render.filepath='//'+tag+'_Hair0.png'
    rig=next(o for o in sc.objects if o.type=='ARMATURE')
    packed=[o for o in sc.objects if o.type=='MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for ob in packed+[rig]:ob.select_set(True)
    bpy.context.view_layer.objects.active=rig
    if tag=='Dew':
        from dew_portraits import paper
        paper(sc)
        studio.camera(sc.camera,1.458,.194,18)
        sc.camera.data.ortho_scale=.394
        sc.camera.location.z-=.029
        sc.render.resolution_x=sc.render.resolution_y=1440
        sc.cycles.samples=24
        sc.cycles.transparent_max_bounces=64
        sc.view_settings.view_transform='Standard'
        sc.render.filepath='//Portrait.png'
        sc.render.fps=30
    path=out/'Maehwa.blend' if tag=='Dew' else tmp/(tag+'.blend')
    assert 'FINISHED' in bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True)
def export():
    import dew_audit
    assert not any(hits.values())
    result=dew_audit.audit(sc)
    assert not any(result['skin_intersections'].values())
    assert not any(result['head_part_self_intersections'].values())
    assert not result['hair_part_self_intersections'] and not result['skin_boundary_errors']
    assert not result['hair_inside_out'] and result['nape_head_intersections']==0
    assert result['bones']==63 and len(result['meshes'])==4
    for r in result['meshes'].values():
        assert r['uv']==1 and not any(r[k] for k in ['weights','flipped','degenerate','nonmanifold'])
    (out/'audit.json').write_text(json.dumps(result,indent=2))
    from dew_export import fbx
    fbx(out)
run()
features()
import dew_surface,dew_hair,dew_crown,dew_fringe
dew_surface.atlas(out if tag=="Dew" else tmp)
dew_surface.collar(out if tag=='Dew' else tmp)
lines=dew_hair.refine(hair)
dew_crown.place(hair)
dew_fringe.comb(hair)
dew_surface.split_hair(hair,out if tag=="Dew" else tmp)
dew_surface.normals(mesh)
import dew_ink
dew_ink.install(head,hair,lines)
hits=inspect()
save()
if tag!='Dew' and '--cards' in sys.argv:
    import dew_portraits
    dew_portraits.shoot(tag,sys.argv[sys.argv.index('--cards')+1:])
elif tag!='Dew':
    studio.render(tag,720,True)
    import dew_pose
    dew_pose.shoot(tag)
else:export()
