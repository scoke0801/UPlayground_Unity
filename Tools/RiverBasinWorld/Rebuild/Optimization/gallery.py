from stats import metrics
from paired import paired,edge_trial,turns
from verify import verify,coverage,d,read,write,stages,p,layer_memory
from pathlib import Path
import json, re
from PIL import Image
import numpy as np

if (p/'hash.json').exists():
    verify()
    coverage()
pairs=[[r['site'],r['name'],*[float(r[k]) for k in ('x','z','height','yaw','pitch')]] for r in read(d/'coverage.csv')]
pairs.extend([['tps','시작 마을 · 실제 플레이'],['tps-plain','남쪽 평야 · 실제 플레이']])
assert len(pairs)==26 and len(read(d/'verify.csv'))==64
groups=metrics()
ab=paired()
assert len(ab)==7
template=Path(__file__).with_name('gallery.html').read_text(encoding='utf8')
names={r[0]:r[1] for r in pairs}
names.update(village='시작 마을',edge='숲 가장자리',delta='북부 늪',off='평야 · 표시 끔',valley='중앙 계곡',river='강변',road='주요 도로')
values={'sites':json.dumps(pairs,ensure_ascii=False)}
tiles=read(d/'roots.csv')
assert len(tiles)==64 and [int(t['tile']) for t in tiles]==list(range(64))
values['tiles']=json.dumps([[int(t['before']),int(t['after']),t['locked']=='True'] for t in tiles])
def table(columns,rows):
    return '<div class="panel"><table><thead><tr>'+''.join('<th>'+v+'</th>' for v in columns.split('|'))+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>'+str(x)+'</td>' for x in r)+'</tr>' for r in rows)+'</tbody></table></div>'
def delta(value,unit='%',good=0,bad=5,benefit=False):
    change=-value if benefit else value
    cl='good' if change<good else 'warn' if change>bad else 'muted'
    return f'<span class="{cl}">{value:+.2f}{unit}</span>'
trips=[]
motion=[]
for key,label in [('plain','남쪽 평야'),('seam','숲 진입 · 17 → 25번 경계'),('river','본류 남안'),('delta','북부 늪'),('road','도로변과 급회전'),('woods','가을 숲')]:
    records=[]
    tracks=[]
    for s in stages:
        rows=read(d/'motion'/f'{key}-{s}.csv')
        frames=[int(row['frame']) for row in rows if row['photo']]
        assert len(frames)==10 and np.all(np.diff(frames[:6])==1)
        tracks.append(np.array([[float(row[k]) for k in ('x','z','yaw')] for row in rows if row['photo']]))
        records.append(len(frames))
    trips.append([key,label,min(records)])
    r=[label]
    for s in stages:
        item=json.loads((d/f'input-{s}.json').read_text(encoding='utf8'))[key]
        r.append(str(item['horizontalDistance'])+' m')
    difference=tracks[1]-tracks[0]
    distance=np.linalg.norm(difference[:,:2],axis=1).max()
    yaw=np.max(abs((difference[:,2]+180)%360-180))
    assert yaw<.1 and distance<.5,(key,distance,yaw)
    motion.append(r+[f'{distance*100:.1f} cm',f'{yaw:.2f}°',f'<a href="motion/{key}-before.csv">전</a> · <a href="motion/{key}-after.csv">후</a>'])
values['motion']=table('경로|개선 전 변위|개선 후 변위|촬영 지점 최대 차이|방위 최대 차이|궤적',motion)
values['trips']=json.dumps(trips,ensure_ascii=False)
a={(r['site'],r['stage']):r for r in read(d/'timing.csv') if r['run']=='0'}
get=lambda k,s,x: float(a[k,s][x])
def comp(k,x):
    return ' → '.join(f'{get(k,s,x):.2f}' for s in stages)
values['timing']=table('구간|중앙값|p95|p95 변화|p99|CPU 중앙값|GPU 중앙값',[[names[k],comp(k,'median'),comp(k,'p95'),delta(z),comp(k,'p99'),comp(k,'cpu'),comp(k,'gpu')] for k,_,b,c,z,*r in groups])
values['runs']=table('p95 변화|1회|2회|3회',[[names[k],*[delta(v) for v in r]] for k,_,b,c,z,*r in groups])
slow=max([r for r in groups if r[0]!='off'],key=lambda r:r[2])
loss=[names[k] for k,_,b,c,z,*r in groups if k!='off' and sum(x>5 for x in r)>=2]
values['finding']=f'개선 전 p95가 가장 길었던 {names[slow[0]]} 구간은 {slow[2]:.2f} → {slow[3]:.2f}ms였습니다. '+('3회 중 2회 이상 5% 넘게 느려진 구간은 '+', '.join(loss)+'입니다.' if loss else '3회 중 2회 이상 5% 넘게 느려진 구간은 없었습니다.')
values['paired']=table('구간|중앙값 전 → 후|p95 전 → 후|p95 변화|1회|2회|3회|시점 최대 차이',[
    [names[k],f'{m0:.2f} → {m1:.2f}',f'{p0:.2f} → {p1:.2f}',delta(pct),delta(r1),delta(r2),delta(r3),f'{dist*100:.3f} cm'] for k,m0,p0,_,t0,m1,p1,_,t1,pct,r1,r2,r3,dist,angle in ab])
losses=[names[row[0]] for row in ab if sum(n>5 for n in row[10:13])>=2]
values['cross']=f"시작 마을은 {ab[0][2]:.2f} → {ab[0][6]:.2f}ms였습니다. "+('교차 측정에서도 세 쌍 중 두 쌍 이상 p95가 5% 넘게 길어진 구간은 '+', '.join(losses)+'입니다.' if losses else '교차 측정에서는 세 쌍 중 두 쌍 이상 p95가 5% 넘게 길어진 구간이 없었습니다.')
edge=np.genfromtxt(d/'reverse-edge.csv',delimiter=',',names=True,encoding='utf-8-sig',dtype=None)
e0,e1=[np.percentile(edge['ms'][edge['version']==v],95) for v in stages]
assert len(edge)==1800 and all(np.ptp(edge[x])<.001 for x in ('cx','cy','cz','pitch','yaw','fov'))
rates=[]
for run in (1,2,3):
    series=[edge['ms'][(edge['run']==run)&(edge['version']==v)] for v in stages]
    assert all(len(x)==300 for x in series)
    a0,a1=[np.percentile(x,95) for x in series]
    rates.append(f'{100*(a1/a0-1):+.2f}%')
values['reverse']=f'숲 가장자리는 <a href="reverse-edge.csv">순서를 뒤집은 추가 3회</a>에서 p95가 {e0:.2f} → {e1:.2f}ms로 바뀌었습니다. 회차별 변화는 {" · ".join(rates)}입니다. 승인된 숲 타일은 그대로 두고 맞닿은 35번 타일만 바꿨습니다. 첫 시도에서 카메라가 약 28cm 움직여 <a href="excluded-reverse-edge.csv">해당 기록</a>을 제외하고, 첫 준비 시간을 180프레임으로 늘려 다시 측정했습니다. 추가 결과는 앞 표에 합산하지 않았습니다.'
values['extra']=''
if (d/'edge-trial.csv').exists():
    test=edge_trial()
    values['extra']=table('35번 타일|중앙값|p95|p99|CPU|GPU|삼각형|배치|1회 p95|2회|3회|4회|5회|6회',[
        [name,*[f'{v:.2f}' for v in row[1:6]],f'{row[6]:,.0f}',f'{row[7]:,.0f}',*[f'{v:.2f}' for v in row[9:]]] for name,row in zip(['개선 전','저장본','숲 쪽 밀도 축소'],test)])
strip=read(d/'strip.csv')
assert len(strip)==9
values['strip']=table('지점|개선 전 %|저장본 %|숲 쪽 밀도 축소 %',[
    [f"X1568 · Z{z}",*[f"{float(t['ground']):.2f}" for t in strip if t['z']==str(z)]] for z in (2171,2235,2299)])
turns_data=turns()
values['turn']=table('회전 구간|분포|중앙값|p95|p99|최대|CPU|GPU|최대 방위차',[
    [names[r[0]],'개선 전' if r[1]=='before' else '개선 후',*[f'{v:.2f}' for v in r[3:9]],f'{r[-1]:.3f}°'] for r in turns_data])
cost=[]
for k,name in [('triangles','삼각형'),('batches','배치'),('drawCalls','드로우'),('setPass','SetPass')]:
    row=[name]
    for s in stages:
        off=get('off',s,k)
        on=get('plain',s,k)
        row.extend([f'{x:,.0f}' for x in [off,on,on-off]])
    cost.append(row)
values['cost']=table('중앙값|전 · 끔|전 · 켬|전 · 순증|후 · 끔|후 · 켬|후 · 순증',cost)
tri=[get('plain',s,'triangles')-get('off',s,'triangles') for s in stages]
frustum=[{r['seed']:r for r in read(d/f'{s}-frustum.csv') if r['site']=='plain'} for s in stages]
plants=['낮은 잔디','초록 잔디','겹잎','마른 풀','음지풀','무성한 풀','긴 풀','억새','꽃','짧은 가을풀']
heights={r['seed']:f"{float(r['minH'])*100:.0f}~{float(r['maxH'])*100:.0f}" for r in read(d/'after-layers.csv') if r['tile']=='11'}
values['frustum']=table('평야|높이 cm|전 · 뿌리|후 · 뿌리|전 · 삼각형/포기|후 · 삼각형/포기',[[name,heights[str(810100+i)],*[f[str(810100+i)][col] for col in ['rootsInFrustum','trianglesPerInstance'] for f in frustum]] for i,name in enumerate(plants)])
storage=[]
for col,name in [('bytes','TerrainData 파일'),('memory','TerrainData 메모리')]:
    for resolution in ('512','1024',None):
        v=[sum(int(r[col]) for r in read(d/f'{s}-terrain.csv') if resolution is None or r['res']==resolution)/1e6 for s in stages]
        storage.append([name+' · '+(resolution or '전체'),*[f'{x:.2f}' for x in v],delta((v[1]/v[0]-1)*100)])
if (d/'memory-56.csv').exists():
    copies=layer_memory()
    for resolution in ('512','1024',None):
        v=[sum(int(r[s+'LayerBytes']) for r in copies if resolution is None or r['resolution']==resolution)/1e6 for s in stages]
        if v[0]>0: storage.append(['생성 레이어 차액 · '+(resolution or '전체'),*[f'{x:.2f}' for x in v],delta((v[1]/v[0]-1)*100)])
values['storage']=table('항목|개선 전 MB|개선 후 MB|변화',storage)
cov=read(d/'coverage.csv')
values['cover']=table('제작 구도|수직 전 %|수직 후 %|증감|가용 면적 %|가용지 전 %|가용지 후 %|일반 구도 전 → 후 %',[
 [r['name'],round(float(r['groundBefore']),2),round(float(r['groundAfter']),2),delta(float(r['groundAfter'])-float(r['groundBefore']),'%p',-10,3,True),round(float(r['eligiblePct']),1),r['eligibleBefore'] or '—',r['eligibleAfter'] or '—',f"{float(r['screenBefore']):.1f} → {float(r['screenAfter']):.1f}"] for r in cov])
trial=[]
for key,label in [('slim','분절 축소'),('arc','잎 폭과 기울기 조정'),('wide','포기 폭 확대'),('sparse','밀도 조정'),('reed','가장 넓은 잎'),('tint','밑동 색과 바람 조정'),('cluster','군락 정리 · 채택')]:
    if (p/f'coverage-{key}-0.csv').exists():
        src={r['site']:r for r in read(p/f'coverage-{key}-0.csv')}
        trial.append([label,*[round(float(src[k]['ground']),2) for k in ['plain','valley','river','delta']]])
if len(trial)==7:
    write('candidates.csv','name,plain,valley,river,delta',trial)
else:
    trial=[list(row.values()) for row in read(d/'candidates.csv')]
notes=[
    '포기당 90삼각형. 네 지점 모두 피복 감소',
    '잎 수를 유지하면서 피복 회복',
    '피복 증가. 가까운 잎 겹침도 증가',
    '초원 밀도를 낮추고 수변 하층 유지',
    '근경에서 넓은 잎이 겹쳐 제외',
    '중간 폭으로 복귀. 밑동 명도와 휨 분리',
    '세 목표 지역의 피복 증가와 평야 제출량 감소를 함께 확인']
values['trial']=table('실험|평야 %|계곡 %|강변 %|북부 늪 %|관찰과 선택',[r+[n] for r,n in zip(trial,notes)])
def card(title,value,note,color=''):
    return f'<div>{title}<strong class="{color}">{value}</strong><span>{note}</span></div>'
values['cards']=card('평야 식생 삼각형',f'{100*(tri[1]/tri[0]-1):.1f}%',f'{tri[0]/10000:,.0f}만 → {tri[1]/10000:,.0f}만')+card('계곡 피복',f"{float(cov[22]['groundAfter'])-float(cov[22]['groundBefore']):+.1f}%p",'수직 화면의 RGB 차이')+card('지형 파일 64개',storage[2][2]+' MB',storage[2][1]+' MB에서 변경')+card('가장 느렸던 구간 p95',f'{slow[4]:+.1f}%',names[slow[0]]+' · 목표 −10%','warn' if slow[4]>-10 else '')
values['proof']=table('검사|결과',[['재임포트 후 지형과 생성 레이어','64 / 64 대조'],['시드 6149 · 분포 재현','64 / 64 동일'],['승인 구역 20 · 34 · 44번','저장 파일 바이트 일치'],['기존 레이어 · 높이 · 구멍 · 지표 · 수목','불일치 0건'],['수면 및 보호 마스크','신규 뿌리 중첩 0건'],['인접 경계 112개','최대 높이 차 0m']])
values['limits']='보호 검사는 1m 마스크와 선택한 이동 경로 기준입니다. 모든 잎 끝과 실제 NPC 우회 경로, 전투 중 시야, 야간·악천후를 전수 확인하지 못했습니다.'
values['files']=' '.join(f'<a href="{f.name}">{f.name}</a>　' for f in sorted(d.iterdir()) if f.suffix in ('.csv','.json','.txt','.png'))
for key,val in values.items():
    template=template.replace('@@'+key+'@@',val)
assert '@@' not in template
for key,*_ in pairs:
    for s in stages: Image.open(d/f'{key}-{s}.jpg').verify()
for key,_,count in trips:
    for i in range(count):
        for s in stages: Image.open(d/'motion'/f'{key}-{i:02d}-{s}.jpg').verify()
for link in re.findall('href="([^"#]+)"',template):
    assert (d/link).exists(),link
(d/'index.html').write_text(template,encoding='utf8')
