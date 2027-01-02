"""저장본 조사 자료에서 월드 좌표 기준으로 에코토프와 신규 Detail만 계산한다."""
import json
import argparse
import hashlib
from pathlib import Path
import numpy as np
from scipy import ndimage as nd
from PIL import Image

cfg = json.loads(Path(__file__).with_name('basin.json').read_text(encoding='utf8'))
args = argparse.ArgumentParser()
args.add_argument('--original', action='store_true', help='최적화 전 분포 재현')
args.add_argument('--tiles', type=int, nargs='+', choices=range(64))
args.add_argument('--verify', action='store_true', help='앞서 만든 분포와 타일별로 대조하고 new를 덮어쓰지 않음')
options = args.parse_args()
opt=cfg['optimization']
root = Path('output/basin-opt')
out = root / ('original' if options.original else 'result')
out.mkdir(exist_ok=True, parents=True)
rng = np.random.default_rng(cfg['seed'])
profiles = list(cfg['profiles'].values())
palette = np.array([list(bytes.fromhex(p[0])) for p in profiles]+[[40,64,91],[72,65,59]], np.uint8)
density = np.array([p[1:] for p in profiles], np.float32)
np.savetxt(root/'layers', cfg['layers'], fmt='%g')
(root/'keep').write_text(' '.join(map(str,opt['keepTiles'])))
(root/'variant').write_text(opt['mesh'])
np.savetxt(root/'width', opt['width'], fmt='%g')
world = (4096,4096)
height = np.empty((4097,4097),np.float32)
old = np.zeros(world,bool)
holes = old.copy()
alpha = np.zeros((6,1024,1024),np.float32)
groups = [['Forest','ForestWestForest'],['Sandstone','StarterDryMeadow'],['Rock','WeatheredRock','NorthCliff','QuarryCrushedLimestone'],['Snow'],['FineDesertSand'],['Shore']]
seams = []
for line in (root/'tiles').read_text(encoding='utf-8-sig').splitlines():
    i,guid,n,scale,w,l,names=line.split()
    assert n=='513' and w=='128'
    z,x=divmod(int(i),8)
    area=np.s_[z*512:z*512+512,x*512:x*512+512]
    h=np.fromfile(root/(i+'h'),'f4').reshape(513,513)*float(scale)-32
    region=height[z*512:z*512+513,x*512:x*512+513]
    if x: seams.append(abs(region[:,0]-h[:,0]).max())
    if z: seams.append(abs(region[0]-h[0]).max())
    region[:]=h
    old[area]=np.fromfile(root/(i+'d'),'u1').reshape(512,512)>0
    holes[area]=np.fromfile(root/(i+'b'),'u1').reshape(512,512)==0
    a=np.fromfile(root/(i+'a'),'f4').reshape(128,128,-1)
    for j,name in enumerate(names.split(',')):
        for k,group in enumerate(groups):
            if name in group: alpha[k,z*128:z*128+128,x*128:x*128+128]+=a[:,:,j]
print('경계 수, 최대 단차',len(seams),max(seams),flush=True)
h=(height[:-1,:-1]+height[1:,:-1]+height[:-1,1:]+height[1:,1:])*.25
water=np.fromfile(root/'water.bin','f4').reshape(world)
human=np.fromfile(root/'protect.bin','u1').reshape(world)>0
wet=h<=water+.12
distance,idx=nd.distance_transform_edt(~wet,return_indices=True)
dh=h-water[tuple(idx)]
del idx
distance=distance.astype('f4')
human_dist=nd.distance_transform_edt(~human).astype('f4')
blocked=nd.maximum_filter(wet|holes|human,3)
# 승인된 범람원 못 주변의 빈 곳까지 보존
old[2560:3072,2048:2560]=nd.maximum_filter(old[2560:3072,2048:2560],25)
for x0,z0,x1,z1 in cfg['preserveXZ']:
    old[z0:z1,x0:x1]=True
old_dist=nd.distance_transform_edt(~old).astype('f4')
canopy=np.zeros(world,np.float32)
for tx,tz,r in np.loadtxt(root/'trees'):
    x,z=int(tx),int(tz)
    radius=np.clip(r*6,2.5,11)
    a,b=max(0,x-11),max(0,z-11)
    patch=canopy[b:z+12,a:x+12]
    v,u=np.ogrid[b:b+patch.shape[0],a:a+patch.shape[1]]
    patch+=np.maximum(0,1-((u-tx)**2+(v-tz)**2)/radius**2)
def fade(a,b,t):
    q=np.clip((t-a)/(b-a),0,1)
    return q*q*(3-2*q)
def noise(m):
    grid=rng.random((4096//m+2,)*2,dtype=np.float32)
    return nd.zoom(grid,m,order=1,grid_mode=True,mode='nearest')[:4096,:4096]
large,medium,small=noise(69),noise(17),noise(4)
basin=nd.uniform_filter(h,17)-h
valley=nd.uniform_filter(h,83)-h
moist=np.zeros(world,np.float32)
eco=np.zeros(world,np.uint8)
count=np.zeros(world,np.uint8)
stats=[]
hashes=[]
for i in range(64):
    iz,ix=divmod(i,8)
    z,x=np.mgrid[iz*512:iz*512+512,ix*512:ix*512+512].astype('f4')
    s=np.s_[iz*512:iz*512+512,ix*512:ix*512+512]
    forest,dry,rock,snow,sand,shore=[nd.map_coordinates(a,[(z-1.5)/4,(x-1.5)/4],order=1,mode='nearest') for a in alpha]
    y=h[s]
    dx=height[iz*512:iz*512+512,ix*512+1:ix*512+513]-height[s]
    dz=height[iz*512+1:iz*512+513,ix*512:ix*512+512]-height[s]
    slope=np.rad2deg(np.arctan(np.hypot(dx,dz)))
    sun=np.clip(.57+.55*dz-.25*dx,0,1)
    patch=large[s]*.41+medium[s]*.36+small[s]*.23
    shade=fade(.05,.95,canopy[s])
    bank=fade(34,1,distance[s])*fade(5,.55,abs(dh[s]))*fade(28,8,slope)
    marsh=fade(500,160,np.hypot(x-570,z-900))+fade(310,110,np.hypot(x-2020,z-2710))
    flood=fade(580,220,np.hypot(x-2310,z-2840))
    moisture=np.clip(.51+.24*np.tanh(basin[s]*2)+.14*np.tanh(valley[s]*.27)+.22*(patch-.5)+.16*(.5-sun)+.13*shade+.14*forest+.43*bank+.16*marsh+.09*flood-.25*dry-.54*sand-.27*fade(9,35,slope)-.11*fade(125,300,y),0,1)
    moist[s]=moisture
    # 습도와 수관을 먼저 혼합하고 국소 환경을 순서대로 반영한다.
    weights=np.zeros((13,512,512),np.float32)
    weights[3]=1
    def mix(k,w):
        weights[:]*=1-w
        weights[k]+=w
    mix(4,fade(.49,.21,moisture))
    mix(2,fade(.56,.78,moisture)*fade(18,6,slope)*np.maximum(flood,fade(100,15,distance[s])*fade(9,2,abs(dh[s]))))
    woods=np.maximum(fade(.24,.82,forest),fade(.01,.42,canopy[s]))
    mix(5,woods)
    mix(6,shade)
    mix(7,np.maximum.reduce([fade(16,34,slope),fade(125,226,y),fade(.32,.88,rock)]))
    mix(11,np.maximum(fade(.17,.8,shore),fade(6,1,y)))
    mix(9,fade(.12,.85,sand))
    mix(8,np.maximum(fade(.08,.7,snow),fade(246,342,y)))
    mix(1,np.maximum(fade(.18,.74,bank),fade(.55,.8,moisture)*marsh*fade(22,6,slope)*fade(12,3,abs(dh[s]))*fade(90,25,distance[s])))
    mix(0,bank*fade(9,2,distance[s])*fade(2,.35,abs(dh[s])))
    rx,rz=cfg['ruinXZ']
    mix(12,fade(96,43,np.hypot(x-rx,z-rz))*fade(32,6,human_dist[s]))
    mix(10,fade(10,3,human_dist[s]))
    eco[s]=weights.argmax(0)
    eco[s][wet[s]]=13
    eco[s][human[s]|holes[s]]=14

    gain=fade(44,27,slope)*fade(.99,.42,rock)*fade(1,.48,snow)*fade(0,9,old_dist[s])*fade(1,4,human_dist[s])
    gain*=.18+1.1*fade(.2,.69,patch)
    gain[blocked[s]|old[s]|(y<.25)]=0
    if not options.original:
        (gain>0).tofile(root/f'{i}eligible')
    # 수면과의 상대 높이, 거리, 경사가 맞는 곳만 수변 하층을 유지한다.
    damp=np.maximum(bank,fade(42,10,distance[s])*fade(6,1,abs(dh[s]))*fade(22,7,slope))
    adjust=not options.original and i not in opt['keepTiles']
    if adjust:
        # 승인 타일과 닿는 변과 모서리에서 원래 밀도로 부드럽게 돌아간다.
        transition=1
        for tile in opt['keepTiles']:
            tz,tx=divmod(tile,8)
            if abs(iz-tz)>1 or abs(ix-tx)>1: continue
            dist=np.hypot(np.maximum(0,abs(x+.5-512*tx-256)-256),np.maximum(0,abs(z+.5-512*tz-256)-256))
            transition=np.minimum(transition,fade(4,62,dist))
    # 바위 틈새의 키 작은 풀을 제외하고 포장과 절벽에는 뿌리를 두지 않는다.
    layers=[]
    for j in range(len(cfg['layers'])):
        rate=np.einsum('i,ijk->jk',density[:,j],weights)*gain
        if j in (5,6,7,8):
            rate*=fade(4,12,human_dist[s])*fade(30,15,slope)
        if j==8: rate*=fade(.58,.83,.7*small[s]+.3*large[s])*4
        if j in (6,7): rate*=fade(.36,.69,medium[s] if j==6 else 1-medium[s])
        if j==3: rate*=.48+medium[s]
        if j==2: rate*=1.55-medium[s]
        if adjust:
            retain=opt['retention'][j]
            if j<3:
                retain=retain+(opt['wetUnderstory'][j]-retain)*damp
            # 건조지와 산등성이의 고유종은 남기고 초원에 성기게 섞이는 보조종은 군락에 모은다.
            if j in (3,9):
                native=weights[4]+weights[7]+weights[8]+weights[9]+weights[11]+weights[12]
                retain*=np.maximum(native,fade(.43,.68,large[s] if j==3 else 1-large[s]))
            if j==4: retain*=np.maximum(woods,np.maximum(damp,fade(.56,.8,moisture)))
            if j==5: retain*=np.maximum(woods,np.maximum(damp,fade(.38,.63,large[s])))
            if j==8: retain*=fade(.27,.54,medium[s])
            if opt['cluster']:
                # 약한 혼합 성분 때문에 먼 지역의 Detail 패치까지 켜지지 않도록 한다.
                # 저층과 중층을 교대로 주종으로 삼되 가장자리에서 함께 보이도록 한다.
                group=large[s]*.96+medium[s]*.04
                if j in (0,1):
                    low,green=np.einsum('ij,ikl->jkl',density[:,:2],weights)
                    low*=opt['retention'][0]
                    green*=opt['retention'][1]
                    toLow=fade(.49,.44,group)*fade(.08,.28,low)
                    toGreen=fade(.51,.56,group)*fade(.08,.28,green)
                    move=(green*toLow-low*toGreen)*gain*transition*(1-fade(.0,.25,damp))
                    rate=rate*(1-transition*(1-retain))+(move if j==0 else -move)
                    retain=1
                if j==3: retain*=np.maximum(fade(.23,.52,native-weights[7]-weights[8]),fade(.68,.79,large[s]))
                if j==4: retain*=fade(.08,.28,np.maximum(woods,np.maximum(damp,moisture-.58)))
                if j==5: retain*=np.maximum(fade(.14,.44,woods+damp),fade(.66,.8,large[s]))
                if j==7: retain*=np.maximum(fade(.05,.3,damp+weights[4]+weights[11]),fade(.6,.75,large[s]))
                if j==8: retain*=fade(.42,.63,large[s])
                if j==9: retain*=fade(.22,.55,native+woods)
            rate*=1-transition*(1-retain)
        layers.append(np.minimum(rate+rng.random(y.shape,dtype=np.float32),5).astype('u1'))
    layers=np.stack(layers)
    count[s]=layers.sum(0)
    assert not count[s][blocked[s]|old[s]|(slope>=44)].any()
    if options.tiles is None or i in options.tiles:
        candidate=(out if options.original else root)/f'{i}new'
        if options.verify:
            if candidate.read_bytes()!=layers.tobytes():
                raise ValueError(f'{i}번 타일의 분포가 다릅니다.')
        else:
            layers.tofile(candidate)
        hashes.append(hashlib.sha256(layers.tobytes()).hexdigest())
    stats.append([i,round(float(y.min()),2),round(float(y.max()),2),round(float(moisture.mean()),3),int(wet[s].sum()),int(human[s].sum()),int(old[s].sum()),int(count[s].sum()),int((count[s]>0).sum())])
np.savetxt(out/'tiles.csv',stats,fmt='%g',delimiter=',',header='tile,minY,maxY,moisture,water,protected,preserved,newInstances,newCells',comments='')
for name,arr in [('ecotope',palette[eco]),('moisture',(moist*255).astype('u1')),('density',np.minimum(count,8)*30)]:
    Image.fromarray(arr[::-1]).resize((1536,1536),Image.Resampling.BOX).save(out/(name+'.png'))
for k,label in enumerate(list(cfg['profiles'])+['물','보호']):
    print(label,(eco==k).sum(),count[eco==k].sum())
print('총합',count.sum(),'빈 타일',[r[0] for r in stats if not r[-1]])
if options.verify:
    print('재현 대조',len(hashes),'개 일치')
    if not options.original and options.tiles is None:
        (root/'hash.json').write_text(json.dumps(hashes))
for axis in (0,1):
    a=np.moveaxis(count,axis,0).astype('f4')
    print('접합부 평균 밀도 차이',np.round([a[j-4:j].mean()-a[j:j+4].mean() for j in range(512,4096,512)],3))
