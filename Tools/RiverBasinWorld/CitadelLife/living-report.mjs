import {readFileSync as read,writeFileSync as write,existsSync as has} from 'node:fs'
const dir='docs/work-status/evidence/citadel/'
const list=file=>read(dir+file,'utf8').trim().split(/\r?\n/).slice(1)
const names={Barracks:'병영',Jail:'감옥',Bakehouse:'제빵소',MarketArcade:'장터 회랑',WorkShed:'수레 수리소',CourtHomes:'공동주택',Stable:'마구간',WashCourt:'세탁마당',WatchGarden:'지휘 정자',TeaGarden:'차 정자',GuardPost:'초소',Warehouse:'물류창고',WeighHouse:'검량소',Granary:'곡물창고'}
const fig=(file,label)=>{if(!has(dir+file))throw Error(file)
return '<figure><a href="'+file+'"><img loading="lazy" src="'+file+'" alt="'+label+'"></a><figcaption>'+label+'</figcaption></figure>'}
const pair=(a,b)=>'<div>'+fig(a+'.jpg','이전')+fig(b+'.jpg','수정 후')+'</div>'
let page=`<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>중앙 성채의 하루</title>
<style>body{max-width:1120px;margin:auto;padding:4vw;background:#f6f3e9;color:#232d2b;font:17px/1.75 system-ui;word-break:keep-all}a{color:#126351}h1{font-size:clamp(34px,6vw,72px);margin:32px 0}h2{margin-top:60px;border-top:2px solid #374943;padding-top:16px}figure{margin:0 0 12px}div{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(310px,100%),1fr));gap:14px}img{display:block;width:100%;border-radius:4px}figcaption,small{font-size:14px;color:#4e6055}table{width:100%;border-collapse:collapse}td,th{border-bottom:1px solid #c7c8b9;text-align:left;padding:7px}details{padding:12px 0}summary{cursor:pointer;font-weight:650}</style>
<a href="districts.html">시설 10동과 장독대</a> · <a href="crowd.html">군중 생활 검증</a> · <a href="population.html">주민 지도</a> · <a href="../../citadel-life.md">작업 상태</a>
<h1>중앙 성채의 하루</h1>
<p>외성 농가의 마루부터 중성 상점과 내성 경비실까지, 거주와 작업에 쓰이는 공간을 다시 살폈다. 사진을 누르면 원본이 열린다. 사용자 미술 판정은 대기 중이다.</p>
<h2>01　외성 주택과 망루, 중성 우물</h2>
<p>Unity Editor에서 같은 위치로 촬영했다. 기존 주택의 앞뒤 통로와 누마루를 유지했고, 망루 네 곳은 기존 폐쇄식 석축을 따랐다. 망루 내부로 올라가는 계단은 없다.</p>`
for(const i of [3,0,1,2,4,5,6,7])page+='<h3>'+(i===3?'누마루 농가':i<3?'우물 '+(i+1):'모서리 망루 '+(i-3))+'</h3>'+pair('remain-legacy'+i,'court-legacy'+i)
page+='<h3 id="tower">외성 망루 4곳 · 성벽 접합 보정</h3><p>위 망루 교체 사진은 석축 재작업 전 기록이다. 기존 검은 기단을 제거하고 성벽과 같은 석재로 하부를 넓혀 쌓았다. 경사면에서는 석축의 아랫단을 지표 아래까지 연장하고, 여장보다 높게 올린 수평 돌림띠 위에 누각을 얹었다. <a href="tower-joints.csv">석축 접지 검사</a>에서 네 곳의 외곽선 872개 표본 모두 지면 아래에 있었다. 새로운 망루 한 동의 삼각형 수는 LOD 순서대로 33,512 · 11,032 · 3,944개다.</p>'
for(let i=0;i<4;i++){
 page+='<h4>'+['동북쪽','동남쪽','서남쪽','서북쪽'][i]+' 망루 · Unity Editor</h4>'
 page+=fig('jointwide-face'+i+'.jpg','수정 후 전경')
 for(const view of ['face','side','rear'])page+=pair('jointold-'+view+i,'joint-'+view+i)
}
if(has(dir+'tower-tps.jpg'))page+='<div>'+fig('tower-front.jpg','실제 TPS · 성벽 정면')+fig('tower-tps.jpg','실제 TPS · 오르막 쪽에서')+'</div><p>격리 플레이에서 캐릭터 위치와 카메라 방향을 설정하고 촬영했다.</p>'
page+=fig('livingroom-OuterHome.jpg','Unity Editor · 농가 침상과 식탁')
page+='<h3>누마루 농가 통과 · 실제 TPS</h3><div>'+fig('tps-farm-entry.jpg','앞문 · 출발 위치 설정')+fig('tps-farm-room.jpg','실내 도착 · 보조 이동 6.1m')+fig('tps-farm-exit.jpg','뒷문 통과 · 가상 게임패드 6.0m')+'</div><p>실내에서 뒷문 바깥으로 자동 이동할 때 두 차례 경로 오류가 발생했다. 동일 출발점에서 가상 게임패드로 통과했다. 위치 보정 반경 0.8m의 직접 NavMesh 검사와 자동 이동 도구의 3m 검색은 서로 다른 조건이다. 3m 검색이 출발점으로 지붕 위 Y 61.60m를 선택했다. 상부를 제외한 뒤 Y 58.72m의 마루가 선택됐다. 새 플레이에서 같은 위치와 목적지를 사용한 <a href="retry.json">재검사</a>는 0.7초, 2.1m로 통과했다.</p>'+fig('tps-farm-retry.jpg','실제 TPS · 보행 영역 재계산 후 재검사')+''
page+='<details><summary>Blender 제작 원본</summary><div>'+['OuterHomeBed','CourtyardWell','CornerTower','Furnishings'].map(n=>fig('../../../../Tools/CitadelSupply/remainder/'+n+'.png','Blender · '+n)).join('')+'</div></details>'
page+='<h2>02　상점과 농가의 집기</h2><p>건물 구조와 출입구를 유지한 채 직물·도기 등 15종의 메시를 81곳에 교체했다. 원경까지 세 단계로 표시한다. Unity Editor 사진이며 외부는 지형에 가렸던 구도를 조정했다.</p>'
for(const n of ['CourtyardFarm','TimberCottage','PorchFarm','TeaInn','ClothShop','CropShelter','Forge','RowWorkshops','DyeHouse','Granary'])page+=pair('retailold-'+n,'retail-'+n)
page+='<h2>03　길에서 실내로</h2><p>13곳에 필지별 흙길과 길섶 식생을 추가했다. 검량소는 기존 운반길을 유지했다. 아래는 Unity Editor 작업 화면이다. 편집 중 보이는 주민 기본 자세는 플레이 동작 판정에서 제외했다.</p>'
for(const [key,title] of Object.entries(names)){
const items=list('living-items.csv').map(r=>r.split(',')).filter(r=>r[0]==='Citadel'+key)
page+='<h3>'+title+'</h3><p>'+items.map(a=>a[1]).join(' · ')+'</p><div>'+fig('laneold-'+key+'.jpg','기존 마당')+fig('lanenew-'+key+'.jpg','현재 마당')+fig('livingroom-'+key+'.jpg','실내와 작업 공간')+'</div>'}
page+='<h3>플레이 중 확인한 골목과 마당</h3><p>Unity Play Mode 보조 카메라로 진입로에서 촬영했다. 길섶 식생은 125개다. 일부 장면은 주민과 기둥이 시야를 가린다.</p><div>'
for(const key of Object.keys(names))if(key!=='WeighHouse')page+=fig('street-'+key+'.jpg',names[key])
page+='</div><h3>장터 보행면</h3><p>포석과 겹친 흙길·자갈 표면을 경사로 아래로 내렸다. 보행 충돌체는 유지했다.</p><div>'+fig('street-MarketArcade.jpg','Play Mode · 보정 전')+fig('clip-MarketArcade.jpg','Play Mode · 임시 적용 검사')+fig('saved-MarketArcade.jpg','Unity Editor · 저장 후')+fig('finalstreet-MarketArcade.jpg','Play Mode · 재진입 후')+'</div>'
const rows=['district-routine','district-cycle'].flatMap(n=>list(n+'.tsv').map(l=>l.split('\t')))
const entries=list('district-residents.csv').map(l=>l.split(','))
page+='<h2>04　주민 일과와 실제 플레이</h2><p>격리 저장으로 라온을 각 시설 입구로 이동시키고 오전 10시와 다음 날 오전 9시 45분으로 시각을 조정했다. 주민은 게임 일과에 따라 움직였다. TPS는 실제 플레이 카메라, 작업점 근접 사진은 플레이 중 별도 카메라로 찍었다. 입구 간 플레이어 자동 보행이나 저장 복원을 검증하는 시험은 아니다.</p>'
let count=0
const clock=m=>String(Math.floor(m/60)).padStart(2,'0')+'시 '+String(m%60).padStart(2,'0')+'분'
for(const key of new Set(entries.map(r=>r[0]))){
 const times=entries.filter(r=>r[0]===key), samples=rows.filter(r=>r[2]===key&&r[9]==='True')
 const work=samples.filter(r=>r[4]==='True'&&r[8]==='True'&&Number(r[6])<.26)
 const points=new Set(work.map(r=>r[3]))
 const moved=samples.filter(r=>r[4]==='False'&&r[8]==='True'&&r[7]==='Npc_Walk')
 const pass=points.has(times[0][4])&&points.has(times[1][4])&&new Set(moved.map(r=>r[5])).size>1
 if(pass)count++
 const ops=[...new Set(work.map(r=>r[7]))]
 page+='<h3>'+names[key]+' · '+times[0][1]+'</h3><p>'+clock(+times[0][2])+' 업무 시작, '+clock(+times[0][3])+' 휴식. '+(pass?'두 지점 도착 및 이동 관찰':'이동 추가 확인 필요')+' · '+ops.join(' / ')+'</p>'
 const shots=[['route-'+key+'-moving','실제 TPS · 작업 전'],['route-'+key+'-working','실제 TPS · 작업 중'],['cycle-'+key+'-first','Play Mode · 첫 관찰'],['cycle-'+key+'-walk','Play Mode · 이동'],['cycle-'+key+'-second','Play Mode · 다른 작업점']]
 page+='<div>'+shots.filter(([f])=>has(dir+f+'.jpg')).map(([f,l])=>fig(f+'.jpg',l)).join('')+'</div>'
}
page+='<h2>05　검증 범위</h2><p>주민 '+count+'명에게서 두 작업점 도착과 이동을 기록했다. 예약 상태, 작업점과의 거리, 동작 이름을 함께 대조했다. 이 결과로 손가락과 도구의 접촉이나 의자 높이까지 판정하지 않았다.</p>'
page+='<p>실내 진입로 12개에서 761번의 연속 캡슐 검사와 NavMesh 경로 계산을 통과했다. 주민은 반경 0.5m, 높이 2m로 경유점과 작업점 사이를 검사했다. 소품은 중앙 바닥 접지 기준이다. 배치 소품 57개의 충돌체 1,596쌍 중 경계 상자가 겹친 한 쌍은 실제 물리 관통 검사에서 분리돼 있었다. 마루와 지표가 겹친 4곳을 보정했다. 밭 쉼터 4곳 진입 경사로의 지표는 끝단에서 2~3cm 높다.</p>'
page+='<p>전체 시간대, 전투 중단 후 복귀와 장거리 귀가, 스트리밍과 저장 복원은 이 시험에서 다루지 않았다. 플레이 시작 때 기존 Terrain_1_4 나무 ID 오류 1건을 확인했다. 성채 지형은 Terrain_4_3이다.</p>'
for(const [file,label] of Object.entries({'points-live.csv':'플레이 중 작업점 왕복 검사','living.csv':'현재 배치','living-items.csv':'소품별 접지','living-paths.csv':'출입 검사','district-residents.csv':'일과와 위치','district-routine.tsv':'첫 방문','district-cycle.tsv':'연속 관찰','underfloor.csv':'지형 1차','underfloor-edge.csv':'가장자리 보정'}))page+='<a href="'+file+'">'+label+'</a>　'
write(dir+'living.html',page+'</html>');console.log({count,images:[...page.matchAll(/<img /g)].length})
