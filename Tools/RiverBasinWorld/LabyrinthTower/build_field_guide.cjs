// 저장소 루트에서 node Tools/RiverBasinWorld/LabyrinthTower/build_field_guide.cjs 로 실행한다.
// 씬에서 출발층별 배치와 계단 높이를 읽고 기존 촬영본을 단일 파일에 넣는다.
const assert=require('node:assert/strict');
const fs=require('node:fs');
const scene='Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity';
const base='docs/work-status/evidence/cloudspire-field-guide';
const evidence='docs/work-status/river-basin-labyrinth-tower-evidence';
const read=path=>fs.readFileSync(path,'utf8').replaceAll('\r\n','\n');
const blocks=read(scene).split(/^--- !u!/gm); const get=(b,k)=>((b||'').match(new RegExp('^  '+k+': *(.*)$','m'))||[])[1]?.trim()||'';
const select=(k)=>blocks.filter(b=>b.includes('::UPlayGround.')&&b.includes(k));
const byid=new Map(blocks.map(b=>[b.match(/^\d+ &(\d+)/)?.[1],b]));
const ref=(b,k)=>get(b,k).match(/fileID: (\d+)/)?.[1];
const ts=blocks.filter(b=>b.startsWith('4 &')&&b.includes('  m_LocalPosition:'));
const name=t=>get(byid.get(ref(t,'m_GameObject')),'m_Name');
const nodebyname=new Map(ts.map(t=>[name(t),t]));
const xyz=(t,k='m_LocalPosition')=>[...get(t,k).matchAll(/\w+: ([-\d.eE+]+)/g)].map(m=>+m[1]);
const tower=b=>b.includes('RiverBasin.Cloudspire.');
const floor=flag=>flag.includes('Summit')?67:flag.includes('LowerDrain')?-2:flag.includes('Canal')?-Number(flag.match(/Canal(\d+)/)[1]):Number(flag.match(/Floor(\d+)/)[1]);
const byFloor=(a,key)=>new Map(a.map(b=>[floor(get(b,key)),b]));
const captions=[null], images=[null];
const original=read(base+'/index.html');
for(const [_,url,caption] of original.matchAll(/<figure>.*?src="(data:image\/[^"]+)".*?<figcaption><span[^>]*>\d+<\/span>(.*?)<\/figcaption>/gs)){
 images.push(url);captions.push(caption);
}
assert.equal(images.length,38);
for(const [file,cap] of [
 [base+'/leap-crystal','46층 · 황동 날개와 청록 수정의 세부'],
 [base+'/leap-tps','46층 · 발판에 접근할 때의 게임 카메라'],
 [base+'/sight','61층 · 팔각별과 둘레 눈금, 중심의 청록 보석'],
 [evidence+'/gesture-aim','16층 · 중앙 조준틀을 조사하는 모습'],
 [evidence+'/gesture-reward','보급 상자 · 뚜껑 안에 보이는 회복물약 세 병'],
 [evidence+'/summit-play-2','48층 · 수로를 우회하는 경사로'],
 [evidence+'/summit-play-0','66층 · 저울팔 건너편 중앙 섬'],
 [evidence+'/hinge-guard-0','32층 · 다리 양쪽에 설치한 고정 난간']
]){
 images.push('data:image/jpeg;base64,'+fs.readFileSync(file+'.jpg').toString('base64'));captions.push(cap);
}
assert.equal(new Set(images.slice(1)).size,45);
const trials=byFloor(select('DungeonAscentTrial').filter(tower),'_solved');
const water=byFloor(select('DungeonWaterLevelInteractable').filter(tower),'_alignedFlag');
const chests=byFloor(blocks.filter(b=>b.includes('_openedFlag: RiverBasin.Cloudspire.')),'_openedFlag');
const seals=byFloor(select('DungeonSealInteractable').filter(b=>tower(b)&&get(b,'_armillary')==='1'),'_clearedFlag');
const gates=select('DungeonSealGate').map(b=>byid.get(b.match(/_seals:\s+- \{fileID: (\d+)/)[1])).filter(tower).map(b=>floor(get(b,'_clearedFlag'))).sort((a,b)=>a-b);
const roof='Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Authoring/LabyrinthTower/RoofBossEncounter.prefab';
const guid=read(roof+'.meta').match(/^guid: (\w+)/m)[1];
assert.equal(blocks.filter(b=>b.includes('m_SourcePrefab: {fileID: 100100000, guid: '+guid)).length,1);
const actors=[...select('DungeonBossEncounter').filter(tower),read(roof)];
const names={Skeleton_Sword:'해골 검사',Skeleton_Bow:'해골 궁수',Boss_Dryad:'드라이어드',Boss_ForestWarden:'숲의 수호자'};
const crew=f=>actors.filter(b=>floor(get(b,'_defeatedFlag'))===f);
const amount=(f,id)=>crew(f).filter(b=>get(b,'_actorId')===id).length;
const roster=f=>Object.entries(names).filter(([k])=>amount(f,k)).map(([k,n])=>n+' × '+amount(f,k)).join(' · ');
const stops=[1,16,32,48,64],pairs=[12,28,44,60];
const patrol=[...trials].filter(([f,b])=>b.includes('_bars: []')&&get(b,'_kind')==='3').map(([f])=>f).sort((a,b)=>a-b);
const required=[...trials].filter(([f,b])=>get(b,'_kind')==='3'&&!patrol.includes(f)).map(([f])=>f).sort((a,b)=>a-b);
const ids=[0,...Array.from({length:9},(_,i)=>-1-i),...Array.from({length:67},(_,i)=>i+1)];
const order=a=>ids.filter(f=>a.has(f));
assert.deepEqual(patrol,[13,23,26,35,41,54]);
assert.deepEqual(required,[4,9,15,20,25,30,36,43,49,56,63]);
assert.deepEqual(gates,[1,16,32,48,64,65,66]);
assert.deepEqual(order(chests),[-7,1,2,8,10,17,27,28,39,40,50,58,60,67]);
assert.deepEqual(order(water),[0,-2,1,5,16,21,32,37,48,53,64,65]);
assert.equal(seals.size,66);assert.equal(actors.length,34);
assert.deepEqual(Object.keys(names).map(id=>actors.filter(b=>get(b,'_actorId')===id).length),[14,18,1,1]);
assert.equal(ids.filter(f=>crew(f).length).length,20);
for(const [f,b] of chests)assert(b.includes(f===67?'itemId: 213\n      count: 1':'itemId: 200001\n      count: 3'));
for(const [f,b] of water)assert.equal(+get(b,'_autoFlow'),f===0?0:1);
const short=f=>f<0?'기단 '+(-f)+'번':f===0?'정문':f===67?'옥상':f+'층';
const anchor=f=>f<0?'c'+-f:'f'+f;
const is=(f,values)=>values.includes(f);
const picture=(i,cls='')=>'<button class="picture '+cls+'" type="button" data-photo="'+i+'" aria-label="사진 확대 · '+captions[i]+'"><img loading="lazy" alt="'+captions[i]+'" data-ref="'+i+'"><span>＋</span></button>';
const picLink=(i,txt)=>'<button type="button" class="piclink" data-photo="'+i+'">'+txt+' ↗</button>';
const go=(f,txt=short(f))=>'<a class="jump" href="#'+anchor(f)+'">'+txt+'</a>';
const bands=[
 ['정문과 기단','정문 다리에서 1층까지','수조를 맞추고 아홉 계단을 오른다. 두 번째 계단 끝에서 배수로를 건넌다.',0,9],
 ['1–15층','첫 봉인과 수로','1층 천구의로 첫 관문을 연다. 4층의 첫 전투를 지나 7층에서는 돌의 순서를 기억한다.',1,15],
 ['16–31층','세 갈래 다리와 중간 보스','중앙 조준틀로 길을 찾는다. 19층은 질주, 25층은 세 명과의 전투, 30층은 드라이어드다.',16,31],
 ['32–47층','도개교에서 도약석까지','32층 다리에서 적이 나뉘어 등장한다. 33층에서는 버틸지 싸울지 선택한다.',32,47],
 ['48–63층','두 갈래 길과 별의 관측','48층에서 경사로로 돌아갈 수 있다. 56층 지원군과 61층 관측에 대비한다.',48,63],
 ['64층–옥상','마지막 세 관문','64층부터 봉인을 차례로 풀고 저울팔을 건넌다. 옥상에서 수호자를 처치한 뒤 상자를 연다.',64,67]
];
const puzzles=[
 [0,'정문 수조','밸브를 돌려 부표를 가운데 눈금에 맞추고 첫 다리를 내린다.','낮은 눈금에서 한 번 돌리면 걸쇠가 잠긴다. 다리가 수평이 된 뒤 건넌다. 이후 수조는 조건을 충족하고 다가가면 자동으로 맞춰진다.',10],
 [-1,'물길의 징검돌','빛이 들어온 쪽을 따라 세 쌍의 돌을 건넌다.','오르는 방향을 보고 오른쪽 → 왼쪽 → 오른쪽 순서로 밟는다. 틀리면 같은 줄의 반대편으로 옮긴다. 한 줄마다 석문 하나가 사라진다.',2],
 [-4,'돌저울','돌의 홈은 각각 1, 2, 4를 뜻한다. 켜진 돌의 합을 3으로 맞춘다.','홈이 한 줄인 돌과 두 줄인 돌을 켠다. 잘못 켠 돌에서 내려왔다가 다시 밟으면 그 무게가 빠진다.',4],
 [-9,'서로 얽힌 등불','밟은 돌과 이웃한 돌의 불이 함께 바뀐다. 세 등을 모두 켠다.','처음에는 가운데만 켜져 있다. 가운데 돌을 피해 양 끝을 한 번씩 밟는다. 같은 돌을 다시 밟으면 직전 조작을 되돌릴 수 있다.',6],
 [7,'돌의 메아리','세 돌을 0.85초 간격으로 비추는 빛을 본 뒤 불이 꺼지면 순서를 재현한다.','계단을 바라보고 왼쪽 → 오른쪽 → 가운데 순서다. 바깥을 돌아 중간 돌을 피한다. 틀리거나 방에 다시 들어오면 순서를 다시 보여 준다.',26],
 [16,'네모 표식과 세 갈래 다리','가운데 조준틀을 조사한다. 네모 문양이 있는 길을 찾아 봉인으로 간다.','조사 기록이 있어야 수조가 작동한다. 수조에 다가가 부표가 맨 위에 닿으면 연결된 다리로 건넌다. 다른 갈래에서는 경사로로 돌아온다.',12],
 [19,'물살과 경주','첫 돌을 밟아 불을 옮기고 6초 안에 위쪽 돌까지 달린다.','두 돌의 수평 간격은 20m다. 시간이 지나면 첫 돌에서 벗어났다가 다시 밟아 시작한다.',27],
 [33,'폭풍의 눈','궁수 둘이 지키는 중앙 발판에서 4초 연속 버티거나, 두 궁수를 처치한다.','발판을 벗어나면 시간이 초기화된다. 발판에서 버티는 데 성공하면 남은 궁수도 물러난다. 처치로 통과하려면 둘 모두 쓰러뜨린다.',28],
 [46,'하늘에 닿는 발','황동 날개 사이에 청록 수정이 떠 있는 발판에서 위로 뛰어오른다.','발판 중심에서 수평 거리 1.2m 미만, 높이 0.75m 이상이면 성공한다. 기본 점프로 닿는다. 실패하면 착지 후 중심을 맞추고 다시 뛴다.',29],
 [61,'별을 보는 자리','관측석에 서서 팔각별 한가운데의 청록 보석을 화면 중앙에 1초간 유지한다.','고리는 발판에서 수평 7m, 높이 6m에 있다. 카메라를 올려 가운데에 맞춘다. 시선이 빗나가거나 발판을 떠나면 다시 1초가 필요하다.',30]
];
const rule=f=>puzzles.find(x=>x[0]===f);
assert.deepEqual(order(trials).filter(f=>get(trials.get(f),'_kind')!=='3'),[-1,-4,-9,7,19,33,46,61]);
assert.equal(get(trials.get(-1),'_values'),'000000000100000000000000');
assert.equal(get(trials.get(7),'_values'),'020000000000000001000000');
const special={
 0:'정문 밸브로 수위를 맞춘 뒤 다리를 건너 기단에 진입한다.',
 '-2':'계단 끝의 배수로에 다가간다. 부표가 낮아지면 다리를 건너 3번 계단으로 간다.',
 '-3':'다리 건너편에서 난간을 따라 올라 세 돌이 있는 참으로 간다.',
 '-5':'저울을 지나 위쪽 회랑으로 진입한다. 계단 끝에서 방향을 바꾼다.',
 '-6':'다음 계단 입구 옆에 보급 상자가 있다. 난간을 돌아 위로 간다.',
 '-7':'계단을 오르기 전에 옆으로 빠져 상자를 확인한다.',
 '-8':'기단 끝의 등불 세 개를 향해 올라간다.',
 1:'수조에 접근해 물이 빠지면 단상으로 건넌다. 상자 쪽 다리도 열린다. 천구의 뒤 철문을 지나 2층으로 오른다.',
 5:'아래 계단과 위 계단 사이에서 수위가 내려가면 도개교를 건넌다.',
 8:'바깥쪽 상자를 챙긴 뒤 맞은편 계단을 오른다.',
 16:'중앙 조준틀 조사 → 수조 접근 → 네모 표식 다리 → 천구의 순으로 진행한다.',
 21:'중간참에서 부표가 가운데에 멈추면 다리 건너 남은 계단을 오른다.',
 28:'두 계단 중 보급 상자가 있는 쪽을 택해도 29층에서 합류한다.',
 32:'16층 봉인 해제 후 궁수, 다리 연결 후 검사가 등장한다. 물길이 맞으면 천구의를 쓸 수 있다. 처치 수는 봉인 조건에 없다.',
 37:'중간참에서 수위가 낮아지면 다리를 건너 두 번째 계단을 오른다.',
 40:'계단 옆 외곽의 상자에 들렀다가 41층으로 오른다.',
 48:'자동으로 연결되는 다리와 반대편 경사로 중 하나를 택한다. 두 길 모두 천구의로 이어진다.',
 53:'중간참에서 부표가 맨 위에 오르면 다리 건너 두 번째 계단으로 간다.',
 56:'검사 둘 중 지정된 첫 검사를 처치하면 궁수가 합류한다. 세 명을 모두 처치해야 길이 열린다.',
 60:'상자 쪽 계단을 이용하거나 다른 계단으로 직행한다. 두 길은 61층에서 만난다.',
 64:'수조가 정렬되면 높이 4.5m의 단상에서 봉인을 푼다. 이곳이 마지막 재방문 거점이다.',
 65:'64층 봉인이 풀려야 수조가 반응한다. 부표가 맨 위에 닿으면 천구의를 조작해 66층으로 간다.',
 66:'65층의 봉인을 풀고 저울팔을 건너 중앙 섬으로 간다. 마지막 천구의를 조작해 옥상으로 오른다.',
 67:'66층 봉인 해제 후 옥상에 진입한다. 숲의 수호자를 처치하고 별지기의 외투를 수령한 뒤 정문으로 돌아간다.'
};
function describe(f){
 if(special[f])return special[f];
 if(rule(f))return rule(f)[2];
 if(f===30)return '중간 보스 드라이어드를 처치한다. 석문이 열리면 천구의 봉인도 풀 수 있다.';
 if(is(f,required))return (crew(f).length===1?'첫 경비병을 처치한다.':'나타난 '+(crew(f).length===2?'두':'세')+' 명을 모두 처치한다.')+' 석문이 열리면 계단을 오른다.';
 if(is(f,patrol))return '순찰병과 싸우거나 지나친다. 다음 계단은 처음부터 열려 있다.';
 if(chests.has(f))return '계단 시작점에서 조금 뒤로 물러나 옆에 놓인 보급 상자를 찾는다. 바로 올라가도 된다.';
 if(is(f,pairs))return '나란한 두 계단 중 하나를 고른다. 어느 쪽도 '+(f+1)+'층으로 이어진다.';
 if(gates.includes(f+1))return (f+1)+'층 관문으로 오르는 마지막 계단이다. 도착하면 승강장을 확인한다.';
 const next=f+1;
 if(rule(next))return '계단을 올라 '+next+'층에서 ‘'+rule(next)[1]+'’에 도전한다.';
 if(crew(next).length)return '다음 계단 끝에서 '+next+'층의 경비를 확인한다. '+roster(next)+' 출현.';
 return '상층 개구부를 통과해 '+next+'층으로 간다.'+(chests.has(next)?' 다음 층에 보급 상자가 있다.':'');
}
const mechanisms={0:10,'-2':1,1:32,5:9,16:41,21:9,32:45,37:9,48:43,53:9,64:17,65:44,66:44,67:25};
const levels=['낮음','중간','높음'];
const waterText=f=>water.has(f)?levels[get(water.get(f),'_initialLevel')]+' → '+levels[get(water.get(f),'_alignedLevel')]:'';
const tagStyle={퍼즐:'jade',전투:'red',보스:'red',순찰:'sand',관문:'jade',수조:'blue',보급:'sand',거점:'blue',갈림길:'blue',이동:'gray',사수:'red',교전:'red'};
const badge=t=>'<span class="badge '+tagStyle[t]+'">'+t+'</span>';
function tags(f){
 let tags=[];
 if(rule(f))tags.push('퍼즐');
 if(is(f,required)||f===67)tags.push('전투');
 if(f===30||f===67)tags.push('보스');
 if(is(f,patrol))tags.push('순찰');
 if(f===32)tags.push('교전');
 if(f===33)tags.push('사수');
 if(gates.includes(f))tags.push('관문');
 if(water.has(f))tags.push('수조');
 if(chests.has(f)&&f!==67)tags.push('보급');
 if(stops.includes(f))tags.push('거점');
 if(is(f,pairs))tags.push('갈림길');
 return tags.length?tags:['이동'];
}
function paths(f){
 if(f===67)return [];
 let key=f===0?'':f===1?'FirstFlight':f<0?'GalleryFlight_'+-f:'Flight_'+f;
 if(!key)return [];
 let steps=[5,21,37,53].includes(f)?[key+'_A',key+'_B']:pairs.includes(f)?[key,key+'_Shelf']:[key];
 return steps.map(k=>{
  let t=nodebyname.get(k);assert(t,k);
  let [x,y,z]=xyz(t),[a,b,c,w]=xyz(t,'m_LocalRotation'),[width,,rise]=xyz(t,'m_LocalScale');
  let dx=.4*width*(1-2*(b*b+c*c)),dz=.8*width*(a*c-w*b);
  return [x,y,z,x+dx,y+.23*rise,z+dz].map(v=>Math.round(v*100)/100);
 });
}
const figCount=new Set();
function diagram(f){
 const p=paths(f);if(!p.length)return f===67?'옥상 전장':'정문 다리';
 const badges=p.map(([x,y,z,X,Y,Z])=>{
  const xx=a=>a+34,zz=a=>34-a+(f<0?53:0);
  const x1=xx(x),y1=zz(z),x2=xx(X),y2=zz(Z);
  return '<path d="M'+x1+' '+y1+'L'+x2+' '+y2+'" stroke="#3d6c61" stroke-width="4"/><circle cx="'+x1+'" cy="'+y1+'" r="4.4" fill="#c68237"/><path d="M-8 -6L2 0L-8 6Z" fill="#173e36" transform="translate('+x2+' '+y2+') rotate('+Math.atan2(y2-y1,x2-x1)*180/Math.PI+')"/>';
 }).join('');
 const label='+'+p[0][1]+' → '+p.at(-1)[4]+' m';
 return '<svg class="diagram" viewBox="0 0 68 68" role="img" aria-label="계단 평면도"><circle cx="34" cy="34" r="31" stroke="#c8ccbf" fill="#f5f5eb"/><path d="M7 34H61M34 7V61" stroke="#dcdfd5"/>'+badges+'</svg><span>'+label+'</span>';
}
function row(f){
 const groups=tags(f),id=anchor(f);
 const title=rule(f)?.[1]||({1:'첫 천구의',30:'뿌리의 주인',32:'다리 양쪽의 경비병',48:'경사로 우회',56:'뒤늦게 합류하는 궁수',64:'마지막 승강장',65:'저울팔의 수조',66:'중앙 섬의 봉인',67:'최종 보스와 봉인함','-2':'배수로'})[f]||
 (patrol.includes(f)?'순찰대':required.includes(f)?'망루의 파수꾼':water.has(f)?'중간참 도개교':pairs.includes(f)?'두 갈래 계단':chests.has(f)?'보급 상자':f<0?'기단 회랑':'상행 계단');
 const annotation=[];
 if(water.has(f))annotation.push((f===0?'수동':'자동')+' 수위 '+waterText(f));
 if(chests.has(f))annotation.push(f===67?'별지기의 외투 1벌':'저급 회복물약 3병');
 if(required.includes(f)||f===67)annotation.push('처치 필수');
 if(f===33)annotation.push('사수 또는 처치');
 if(patrol.includes(f)||f===32)annotation.push('처치 선택');
 const links=[];
 if(rule(f))links.push('<a href="#p'+id+'">풀이 ↓</a>');
 if(crew(f).length)links.push('<a href="#m'+get(crew(f)[0],'_actorId')+'">적 정보 ↓</a>');
 if(water.has(f))links.push('<a href="#water">수조 ↓</a>');
 if(chests.has(f))links.push('<a href="#supply">보상 ↓</a>');
 if(gates.includes(f))links.push('<a href="#seal">관문 ↓</a>');
 if(!links.length&&pairs.includes(f))links.push('<a href="#supply">갈림길 ↓</a>');
 const image=rule(f)?.[4]||mechanisms[f]||(f===30?22:f===4?18:f===9?19:f===25?20:f===13?31:f===8?16:0);
 if(image&&(!water.has(f)||[0,1,16,32,48].includes(f)))links.push(picLink(image,'사진'));
 return '<tr id="'+id+'" data-level="'+f+'" data-types="'+groups.join(' ')+'"><th scope="row"><a href="#'+id+'">'+short(f)+'</a><div>'+groups.map(badge).join('')+'</div></th><td class="rise">'+diagram(f)+'</td><td class="todo"><b>'+title+'</b><p>'+describe(f)+'</p></td><td class="loot">'+(crew(f).length?'<strong>'+roster(f)+'</strong>':'')+annotation.map(x=>'<span>'+x+'</span>').join('')+(!crew(f).length&&!annotation.length?'—':'')+'</td><td class="way">'+links.join(' ')+'</td></tr>';
}
const route=bands.map(([label,title,desc,start,end],i)=>{
 let part=ids.filter(f=>i?f>=start&&f<=end:f<=0);
 return '<details class="band" id="part'+i+'" open><summary><b>'+label+'</b><span>'+title+'</span><small>'+part.length+'곳</small></summary><p>'+desc+'</p><table><thead><tr><th>장소</th><th>계단 · 높이</th><th>행동과 다음 길</th><th>등장 몬스터 · 보상</th><th>더 보기</th></tr></thead><tbody>'+part.map(row).join('')+'</tbody></table></details>';
}).join('');
function shot(i){
 assert(images[i]);figCount.add(i);
 return '<figure id="ph'+i+'">'+picture(i)+'<figcaption><b>'+String(i).padStart(2,'0')+'</b>'+captions[i]+'</figcaption></figure>';
}
const puzzleCards=puzzles.map(([f,n,act,solution,i])=>'<article class="puzzle" id="p'+anchor(f)+'">'+shot(i)+'<div><div class="eyebrow">'+go(f)+'　'+(f===0?'밸브':f===16?'조사':'발판 시련')+'</div><h3>'+n+'</h3><p>'+act+'</p><details class="answer"><summary>해답과 재시도</summary><p>'+solution+'</p></details></div></article>').join('');
const creatures=[
 ['Skeleton_Sword',18,'근접 경비','4층에서 처음 만난다. 9층부터는 궁수와 같이 출현한다. 궁수에게 다가갈 때 검사가 접근하는 방향을 살핀다.'],
 ['Skeleton_Bow',19,'원거리 경비','15·43층에서는 둘이 함께 등장한다. 33층에서는 두 궁수를 먼저 처치하거나 화살을 버티며 발판을 지킨다.'],
 ['Boss_Dryad',22,'중간 보스','30층의 단독 전투다. 꽃잎처럼 펼쳐진 하체와 긴 팔로 구분한다. 드라이어드를 쓰러뜨려야 석문이 열리고 천구의도 작동한다.'],
 ['Boss_ForestWarden',24,'최종 보스','66층 봉인을 풀고 옥상에 진입하면 중앙 문양 너머에 나타난다. 쓰러뜨리면 별지기의 외투가 든 상자와 정문 귀환 장치를 쓸 수 있다.']
].map(([id,photo,role,description])=>{
 const places=ids.filter(f=>amount(f,id));
 return '<article class="mob" id="m'+id+'">'+shot(photo)+'<div class="eyebrow">'+role+'　/　'+places.length+'곳 · '+actors.filter(b=>get(b,'_actorId')===id).length+'체</div><h3>'+names[id]+'</h3><p>'+description+'</p><div class="locations">'+places.map(f=>go(f,short(f)+(amount(f,id)>1?' × '+amount(f,id):''))).join('')+'</div></article>';
}).join('');
const battles=ids.filter(f=>crew(f).length).map(f=>'<tr><th>'+go(f)+'</th><td>'+roster(f)+'</td><td>'+(f===32?'교전 선택':f===33?'사수 또는 처치':patrol.includes(f)?'순찰 · 선택':'처치 필수')+'</td><td>'+({32:'16층 완료 후 궁수, 다리 정렬 후 검사',33:'궁수 두 명 또는 발판 4초',56:'검사 둘과 시작, 지정된 검사 처치 후 궁수',67:'66층 봉인 해제 후 옥상 진입',30:'드라이어드 단독 출현'}[f]||(patrol.includes(f)?'교전 없이 통과 가능':crew(f).length>1?'동시 출현':'단독 출현'))+'</td></tr>').join('');
const waterTable=order(water).map(f=>'<tr><th>'+go(f,f===-2?'기단 2번 끝':short(f))+'</th><td>'+waterText(f)+'</td><td>'+(f===0?'밸브 직접 조작':f===16?'조준틀 조사 후 접근':f===65?'64층 봉인 해제 후 접근':'접근 시 자동')+'</td><td>'+({0:'정문 다리 고정','-2':'3번 계단 진입',1:'봉인 단상과 보급 상자',16:'네모 표식으로 이어지는 다리',32:'다리 연결과 검사 출현',48:'경사로로 우회 가능',64:'봉인 단상으로 가는 길',65:'66층으로 이어지는 저울팔'}[f]||'두 계단 사이의 도개교')+'</td></tr>').join('');
const panels=[
 ['seal','천구의와 철문','천구의는 1~66층에 하나씩 있다. 이 가운데 일곱 관문은 봉인을 풀어야 상행 계단이 열린다. 세 고리가 정렬되면 별빛이 문 위로 이동하고 철문이 올라간다. 발판 앞의 석문은 해당 시련을 풀면 사라진다.',[32,34,35,33,36,37,13,15,14]],
 ['water','수조와 도개교','정문은 직접 밸브를 돌린다. 나머지 11곳에서는 조건을 갖추고 가까이 가면 부표와 다리가 자동으로 움직인다. 유리 수조의 눈금과 다리 각도를 함께 본다.',[8,9,11,41,45,43,44]],
 ['supply','보급과 재방문','보급 상자 13개에 저급 회복물약이 세 병씩 들어 있다. 모두 수령하면 39병이다. 12·28·44·60층은 두 계단이 위에서 다시 만나고 28·60층에는 갈림길 옆 상자가 있다. 옥상 봉인함은 별도로 계산한다.',[16,42,17]],
 ['closer','발판이 보내는 신호','징검돌은 한 줄씩 문이 열리고, 돌저울과 등불은 켜진 돌이 바뀐다. 46층은 위로 솟은 수정을 향해 뛰고, 61층은 고리 안을 바라본다.',[3,5,7,38,39,40]],
 ['formation','경비대와 두 보스의 전장','25·63층은 세 명이 동시에 나온다. 56층은 검사 둘이 먼저 등장한다. 30층 보스는 실내에, 마지막 보스는 66층 위 옥상에 있다.',[20,21,31,23,25]],
 ['entry','정문에서 본 첫 계단','정문 다리를 건넌 뒤 기단 안쪽으로 진입한다. 기단 회랑 번호와 위쪽 석실 층수는 따로 센다.',[1]]
];
const equipment=panels.map(([id,t,body,photos])=>{
 let extra='';
 if(id==='seal')extra='<div class="locations">'+gates.map(f=>go(f)).join('')+'</div>';
 if(id==='water')extra='<div class="scroll"><table><thead><tr><th>위치</th><th>시작 → 목표</th><th>작동 조건</th><th>연결 지점</th></tr></thead><tbody>'+waterTable+'</tbody></table></div>';
 if(id==='supply')extra='<h4>보급 상자 위치</h4><div class="locations">'+order(chests).filter(f=>f!==67).map(f=>go(f)).join('')+'</div><h4>재방문 승강장</h4><div class="locations">'+stops.map(f=>go(f)).join('')+'</div><p>처음 오를 때는 계단으로 이동한다. 상행 승강기는 목적지의 도착 또는 완료 기록이 있어야 한다. 64층의 정문 귀환 장치와 수호자 처치 후 열리는 옥상 귀환 장치는 별개다. 옥상 봉인함에서 <b>별지기의 외투 한 벌</b>을 수령한다.</p>';
 return '<article class="panel" id="'+id+'"><h3>'+t+'</h3><p>'+body+'</p>'+extra+'<div class="framegrid">'+photos.map(shot).join('')+'</div></article>';
}).join('');
assert.equal(figCount.size,45);

const css=`html{scroll-padding-top:88px;--ink:#172f2b;--paper:#f5f3eb;--line:#d6d8ca;--jade:#175c50;--dim:#53665f;--gold:#a56824;--serif:Georgia,"Batang","바탕",serif}
*{box-sizing:border-box}
body{margin:0;background:var(--paper);color:var(--ink);font:16px/1.7 "Pretendard","Malgun Gothic","Apple SD Gothic Neo",sans-serif;word-break:keep-all;overflow-wrap:anywhere}
a{color:inherit;text-decoration:none}button,input,select{font:inherit;color:inherit}button,summary,select{cursor:pointer}
button{border:0;background:transparent;padding:0}a:focus-visible,button:focus-visible,input:focus-visible,summary:focus-visible,select:focus-visible{outline:3px solid #eaa64e;outline-offset:2px}
.wrap{width:min(1190px,91%);margin:auto}
nav{background:#102c29;color:#edf2e8;position:sticky;top:0;z-index:6;border-bottom:1px solid #ffffff27}
nav .wrap,nav div div,.brand,.heroFoot,.subhead,.filter,.locations,.filters,.controls,.report,.kicker{display:flex;align-items:center}
nav .wrap,.heroFoot,.subhead,.report{justify-content:space-between}
nav .wrap{min-height:66px}nav div div{gap:clamp(12px,2.6vw,38px);font-size:14px}nav div a:hover,.controls button:hover{color:#f3c686}
.brand{font-family:var(--serif);font-size:21px;letter-spacing:.1em;gap:10px;font-weight:800}
.brand svg{width:32px;height:32px}nav button{border:1px solid #ffffff45;border-radius:35px;padding:5px 16px}
header{background:#102c29;color:#fffdf4}
.hero{display:grid;grid-template-columns:.87fr 1.13fr;gap:5%;align-items:center;padding:46px 0 38px}
h1,h2,h3,h4,p,figure{margin:0}
h1,h2,h3{font-family:var(--serif);letter-spacing:-.045em;line-height:1.22}
h1{font-size:clamp(38px,4.1vw,64px);margin:15px 0 20px;font-weight:800}
h1 em{color:#e7be7e;font-style:normal}header p{color:#d3e0d8;max-width:27em;line-height:1.85}
.kicker,.eyebrow,.chapter,.meter,figcaption b,.label,.heroFoot span{font:700 12px/1.5 Consolas,monospace;letter-spacing:.1em}
.kicker{color:#e6bd80;gap:12px}.kicker:before{content:"";width:27px;height:1px;background:currentColor}
.start{display:inline-block;margin-top:25px;padding:9px 18px;background:#e5bd82;color:#182e2a;font-weight:700;border-radius:3px;font-size:15px}
.start:hover{background:#ffdaa3}
.cover{position:relative;overflow:hidden;border:1px solid #e4c89366;border-radius:90px 3px 3px 3px}
.cover img{display:block;width:100%;aspect-ratio:1.82;object-fit:cover}
.controls{gap:8px}.controls button{font-size:18px;color:#e4bf88;padding:0 6px}
.heroFoot{margin-top:12px;font-size:14px;color:#daebe4;gap:8px}
.heroFoot span{color:#eac589;margin-right:9px}
.stats{display:grid;grid-template-columns:repeat(5,1fr);border-top:1px solid #ffffff35;padding:21px 0 26px}
.stats>*{display:flex;gap:14px;align-items:center;justify-content:center;border-left:1px solid #ffffff26;font-weight:500;font-size:14px}
.stats a:first-child{border:0}.stats b{font:normal 34px/1 Georgia,serif;color:#f0cb91}
.stats>*:hover{color:#efc487}
section{padding:58px 0 25px}.chapter,.eyebrow,.label{color:var(--gold);display:block}.chapter{margin-bottom:6px}
h2{font-size:clamp(29px,3vw,42px)}h3{font-size:25px}h4{margin:21px 0 5px}
.subhead{align-items:end;gap:20px;margin-bottom:24px}.subhead p{max-width:41em;color:var(--dim);font-size:15px}
.rail{display:grid;grid-template-columns:repeat(6,1fr);gap:1px;background:#d5dbd0;border:1px solid #c8cfc1}
.rail a{padding:15px 14px 14px;background:#fbfbf5;font-size:13px;color:var(--dim)}
.rail a b{display:block;color:var(--jade);font-size:16px;margin-bottom:4px}
.rail a:hover,.rail a.active{background:#dbe8dc}
.filter{margin:24px 0 12px;gap:11px;flex-wrap:wrap}
input[type=search],select{border:1px solid #adbfb4;background:#fffef9;border-radius:4px;padding:9px 12px;min-width:0;height:45px;font-size:15px}
input[type=search]{flex:1 1 280px}select{max-width:100%}
.filters,.locations{flex-wrap:wrap;gap:7px}
.filters button,.locations a,.linebtn{font-size:14px;line-height:1.65;padding:5px 14px;border:1px solid #b9c8bc;border-radius:30px;background:#fffdf8}
.filters [aria-pressed=true],.filters button:hover,.locations a:hover,.linebtn:hover{background:#185849;border-color:#185849;color:white}
.report{margin:15px 0;gap:9px;flex-wrap:wrap;font-size:13px;color:var(--dim)}#count{font-weight:700;color:var(--jade)}
#fold,#expand,#reset,.textLink,.piclink,.way a,.jump:not(.locations a){color:var(--jade);font-weight:bold;text-decoration:underline;text-underline-offset:4px}
#reset{padding:5px 7px;font-size:14px}.report button+button{margin-left:15px}
.band{border-top:1px solid #cad1c6;margin-bottom:10px;background:#fffef8}
summary{list-style:none}summary::-webkit-details-marker{display:none}
.band>summary{display:flex;gap:20px;align-items:center;background:#193c36;color:white;padding:14px 20px}
.band summary b{font-size:17px;color:#f0cb93;min-width:95px}
.band summary span{flex:1}.band summary small{color:#ceddd4}
summary:after{content:'＋';float:right;font-size:18px;line-height:1.3}details[open]>summary:after{content:'−'}
.band>p{padding:14px 20px;font-size:15px;color:#405c52;border-bottom:1px solid var(--line)}
table{border-collapse:collapse;width:100%;text-align:left;font-size:14px;line-height:1.62}
td,th{padding:13px 16px;border-bottom:1px solid #e3e5db;vertical-align:middle}thead th{background:#ebece3;font-size:13px;color:#53665e;white-space:nowrap}
tbody tr:hover{background:#f6f7ed}tr:target,article:target{background:#fff1d4;box-shadow:inset 4px 0 #b47a30}
.band table{table-layout:fixed}.band th:first-child{width:15%}.band thead th:nth-child(2){width:16%}.band thead th:nth-child(4){width:21%}.band thead th:nth-child(5){width:12%}
.band tbody th a,.todo b{font-size:16px}
.badge{display:inline-block;border-radius:2px;font-size:12px;line-height:1.7;font-weight:bold;padding:0 6px;margin:4px 4px 0 0}
.red{color:#923d2d;background:#f8e1d8}.blue{color:#2f5775;background:#dfeaf3}.jade{color:#195f51;background:#dbeee4}.sand{color:#7b5016;background:#f3e6c8}.gray{background:#e8ebe5;color:#57645a}
.diagram{display:block;width:45px;height:45px;margin-bottom:4px}.rise{font:12px Consolas,monospace;color:#51675d}
.todo p,.loot span{color:var(--dim);margin-top:3px}.loot span,.loot strong,.way a,.way button{display:block}
.loot strong{color:#8d4228}.way{line-height:2.1;font-size:13px}
#empty{padding:32px;text-align:center;background:#fffef9}
.puzzles,.monsters{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:20px}
.puzzle,.mob{border:1px solid var(--line);background:#fffef9;padding:18px;border-radius:3px}
.puzzle{display:grid;grid-template-columns:42% 1fr;gap:18px}
figcaption{font-size:13px;line-height:1.55;color:var(--dim);padding:7px 0 0}figcaption b{color:var(--gold);margin-right:8px}
.picture,.picture img{display:block;width:100%}.picture{position:relative;overflow:hidden;cursor:zoom-in;background:#1c302d}
.picture img{aspect-ratio:16/9;object-fit:contain}
.picture span{position:absolute;right:9px;bottom:9px;width:28px;line-height:26px;color:white;border:1px solid #ffffff9c;border-radius:100%;background:#152c28b8}
.picture:hover span{background:#a96a1e}.puzzle h3,.mob h3{margin:7px 0;font-size:22px}
.puzzle p,.mob p,.panel p{font-size:15px;color:#415750;line-height:1.78}
.answer{margin-top:12px;border-top:1px solid var(--line);font-size:14px}.answer summary{padding-top:8px;color:var(--jade);font-weight:bold}
.answer p{margin-top:7px;font-size:14px}
.mob .eyebrow{margin-top:19px}.mob h3{font-size:28px}.locations{margin-top:14px}.locations a{font-size:13px;padding:4px 11px}
.scroll{overflow:auto;margin:20px 0 0}.scroll table{background:#fffef9;min-width:580px}.scroll tbody th{white-space:nowrap}
.panel,.encounters{border-top:1px solid #b5c4b8;padding-top:25px;margin:34px 0 0}.panel>p,.encounters>p{max-width:810px;margin:9px 0 12px;color:var(--dim)}
.framegrid{display:grid;grid-template-columns:repeat(3,1fr);gap:24px 18px;margin:22px 0 40px}
.framegrid figure:only-child{grid-column:span 2}
footer{background:#123630;color:#dbe8df;margin-top:35px;padding:35px 0;font-size:14px}
footer h3{font-size:21px;color:#efcb93;margin-bottom:8px}footer p{margin-top:8px}
footer a{display:inline-block;margin-top:20px;color:white;text-decoration:underline}
dialog{background:#0c201e;color:white;border:none;padding:12px;max-width:min(96vw,1380px);max-height:95dvh}
dialog::backdrop{background:#040c0ce6}dialog img{width:100%;max-height:78dvh;object-fit:contain;display:block}
dialog div{display:flex;align-items:center;gap:8px;padding:10px 0 0}dialog div span{flex:1;font-size:14px}dialog button{padding:6px 12px;border:1px solid #ffffff60;white-space:nowrap}
[hidden]{display:none!important}
@media(max-width:1020px){.rail{grid-template-columns:repeat(3,1fr)}.puzzle{grid-template-columns:1fr}.subhead{display:block}.subhead p{margin-top:12px}.hero{grid-template-columns:1fr 1.25fr;gap:4%}.stats a{gap:7px}.band th,.band td{padding:12px 9px}.band thead th:nth-child(2){width:17%}}
@media(max-width:760px){
 html{scroll-padding-top:100px}.wrap{width:92%}nav .wrap{flex-wrap:wrap;padding:8px 0;gap:5px}nav div div{justify-content:space-between;width:100%;font-size:13px;gap:5px}nav button{padding:2px 9px}.brand{font-size:17px}.brand svg{width:23px;height:23px}
 .hero{display:block;padding:30px 0 20px}.hero>div+div{margin-top:25px}.heroFoot{font-size:12px}.kicker{font-size:11px}.hero p{font-size:14px}.start{margin-top:16px}
 .stats{padding:15px 0}.stats>*{flex-direction:column;gap:6px;font-size:11px;text-align:center}.stats b{font-size:25px}
 section{padding:36px 0 8px}.rail{grid-template-columns:repeat(2,1fr)}.rail a{padding:10px;font-size:12px}.rail a b{font-size:14px}.filter input{flex-basis:100%}.filter select{flex:1}.filters button{padding:4px 11px;font-size:13px}
 .band summary{padding:12px;font-size:14px;gap:8px}.band summary b{font-size:15px;min-width:0}.band>p{font-size:14px;padding:12px}
 .band table,.band tbody{display:block}.band thead{display:none}
 .band tr{display:grid;grid-template-columns:1fr auto;padding:14px;gap:8px;border-bottom:1px solid var(--line)}.band td,.band th{padding:0;border:0}.band th:first-child{width:auto}.todo,.loot,.way{grid-column:span 2}
 .rise{text-align:right}.diagram{margin-left:auto;width:38px;height:38px}.way a,.way button,.loot span{display:inline-block;margin-right:12px}
 .puzzles,.monsters{grid-template-columns:1fr}.framegrid{grid-template-columns:1fr 1fr;gap:14px 10px}.puzzle,.mob{padding:14px}figcaption{font-size:12px}.scroll table{min-width:0;font-size:12px}.scroll td,.scroll th{padding:8px 5px;white-space:normal}.scroll tbody th{white-space:normal;min-width:46px}
 dialog div{flex-wrap:wrap}dialog div span{flex-basis:100%}
}
@media print{
 @page{margin:12mm}nav,.start,.controls,.filters,.filter,.report,.way,.picture span,.rail,dialog,.band th:nth-child(5){display:none!important}
 *{print-color-adjust:exact}body{font-size:10pt;background:white}.wrap{width:100%}header{break-after:page}
 .hero{display:block;padding-top:10mm}.cover{margin-top:10mm}section{padding:12px 0;break-before:page}
 tr,figure,.puzzle,.mob{break-inside:avoid}h2,h3,summary{break-after:avoid}.band table{table-layout:auto}.band td,.band th{padding:6px}
 .puzzle{display:block}.framegrid{grid-template-columns:1fr 1fr}.puzzles,.monsters{display:block}.puzzle,.mob{margin-bottom:10px}.mob figure,.puzzle figure{width:47%;float:left;margin-right:18px}.mob,.puzzle{display:flow-root}.scroll{overflow:visible}.scroll table{min-width:0}
}`;
const client=String.raw`'use strict';
const one=s=>document.querySelector(s), all=s=>Array.from(document.querySelectorAll(s));
const photos=JSON.parse(one('#photos').textContent),captions=JSON.parse(one('#captions').textContent);
for(let img of all('[data-ref]'))img.src=photos[+img.dataset.ref];
const hero=[25,29,22,30,34],heroTitle=['옥상 원형 전장','46층 도약 수정','30층 드라이어드','61층 관측 고리','1층 별빛과 철문'];
let coverIndex=0;
function slide(d){
 coverIndex=(coverIndex+d+hero.length)%hero.length;
 const n=hero[coverIndex];
 one('#cover').dataset.photo=n;
 one('#cover').setAttribute('aria-label',heroTitle[coverIndex]+' 확대');
 one('#cover img').alt=captions[n];one('#cover img').src=photos[n];
 one('#coverName').textContent=heroTitle[coverIndex];one('#pos').textContent='0'+(coverIndex+1)+' / 05';
}
one('#back').onclick=()=>slide(-1);one('#next').onclick=()=>slide(1);slide(0);
const dialog=one('dialog');let current=1;
function show(n){
 current=(n-1+photos.length-1)%(photos.length-1)+1;
 dialog.querySelector('img').src=photos[current];
 dialog.querySelector('img').alt=captions[current];
 one('#caption').textContent=current+' / '+(photos.length-1)+'　'+captions[current];
 if(!dialog.open)dialog.showModal();
}
for(let b of all('[data-photo]'))b.onclick=()=>show(+b.dataset.photo);
one('#prevPhoto').onclick=()=>show(current-1);
one('#nextPhoto').onclick=()=>show(current+1);
one('#close').onclick=()=>dialog.close();
dialog.onkeydown=e=>{if(e.key==='ArrowLeft')show(current-1);if(e.key==='ArrowRight')show(current+1)};
dialog.onclick=e=>{if(e.target===dialog)dialog.close()};
const bands=all('.band'),rows=all('.band tr[data-level]'),box=one('#search'),choice=one('#zone'),filters=all('[data-filter]');
let active='전체';
function filter(){
 const q=box.value.toLowerCase().trim().replace(/\s+/g,'');
 let count=0;
 filters.forEach(btn=>btn.setAttribute('aria-pressed',String(active===btn.dataset.filter)));
 for(const [i,band] of bands.entries()){
  let hits=0;
  for(const tr of band.querySelectorAll('tr[data-level]')){
   const f=+tr.dataset.level,t=tr.dataset.types.split(' ');
   let match=tr.textContent.toLowerCase().replace(/\s+/g,'').includes(q);
   if(/^\d+층?$/.test(q))match=f>0&&f<67&&parseInt(q,10)===f;
   if(['궁수','해골궁수','검사','해골검사','드라이어드','숲의수호자','수호자','해골'].includes(q))
    match=(tr.querySelector('strong')?.textContent||'').replace(/\s+/g,'').includes(q);
   if(q==='정문'||q==='옥상')match=f===(q==='정문'?0:67);
   if(q==='기단')match=f<0;
   if(/^기단\d+번?$/.test(q))match=f<0&&-f===parseInt(q.slice(2),10);
   const ok=active==='전체'||t.includes(active)||(active==='몬스터'&&!!tr.querySelector('strong'))||(active==='필수 전투'&&t.includes('전투'));
   tr.hidden=!(match&&ok&&(!choice.value||+choice.value===i+1));
   if(!tr.hidden)hits++;
  }
  count+=hits;band.hidden=!hits;band.open=!!hits;
  band.querySelector('small').textContent=hits+'곳';
  one('[href="#part'+i+'"]').classList.toggle('active',+choice.value===i+1);
 }
 one('#count').textContent=count+' / '+rows.length+'곳';
 one('#empty').hidden=count>0;
}
function reset(){choice.value='';box.value='';active='전체';filter()}
box.oninput=filter;choice.onchange=filter;
for(let b of filters)b.onclick=()=>{active=b.dataset.filter;filter()};
one('#reset').onclick=()=>{reset();box.focus()};
one('#expand').onclick=()=>bands.forEach(b=>b.open=!b.hidden);
one('#fold').onclick=()=>bands.forEach(b=>b.open=false);
one('#answers').onclick=()=>{let answers=all('.answer'),open=answers.some(a=>!a.open);answers.forEach(a=>a.open=open)};
for(let a of all('.answer'))a.ontoggle=()=>{one('#answers').textContent=all('.answer').every(a=>a.open)?'해답 모두 접기':'해답 모두 보기'};
function reveal(hash){
 let el=document.getElementById(hash.slice(1));if(!el)return;
 if(el.matches('.band,tr[data-level]')){
  if(el.hidden||el.closest('.band').hidden)reset();
  el.closest('.band').open=true;
 }
 if(el.matches('#route'))reset();
 requestAnimationFrame(()=>el.scrollIntoView({block:'start'}));
}
for(let a of all('a[href^="#"]'))a.onclick=()=>{if(a.hash===location.hash)reveal(a.hash)};
window.onhashchange=()=>reveal(location.hash);
filter();if(location.hash)reveal(location.hash);
let printState;
window.onbeforeprint=()=>{
 printState=[box.value,choice.value,active,all('details').map(d=>d.open)];
 reset();all('details').forEach(d=>d.open=true);
};
window.onafterprint=()=>{
 if(!printState)return;
 [box.value,choice.value,active]=printState;filter();
 all('details').forEach((d,i)=>d.open=printState[3][i]);printState=null;
};
one('#print').onclick=()=>window.print();`;
const html=`<!doctype html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="color-scheme" content="light"><title>구름첨탑 66층 등반 도감 · 정문에서 옥상까지</title>
<style>${css}</style></head>
<body id="top">
<nav aria-label="도감 목차"><div class="wrap">
<a class="brand" href="#top"><svg viewBox="0 0 48 48" aria-hidden="true"><circle cx="24" cy="24" r="19" fill="none" stroke="#d9b77b" stroke-width="1.6"/><path fill="#e5bf7e" d="M24 0l3 17L39 9 31 21 48 24 31 27 39 39 27 31 24 48 21 31 9 39 17 27 0 24 17 21 9 9 21 17Z"/><circle cx="24" cy="24" r="5" fill="#103630"/><circle cx="24" cy="24" r="3" fill="#82dbcc"/></svg>구름첨탑</a>
<div><a href="#route">층별 길잡이</a><a href="#puzzles">퍼즐</a><a href="#monsters">몬스터</a><a href="#objects">장치와 보상</a><button id="print">인쇄</button></div>
</div></nav>
<header><div class="wrap"><div class="hero">
<div><div class="kicker">RIVER BASIN　 /　 CLOUDSPIRE</div>
<h1>구름첨탑<br><em>66층</em> 등반 도감</h1>
<p>정문 수조에서 옥상 수호자까지, 승강기 없이 오르는 길을 따라가세요. 각 층에서 풀어야 할 퍼즐과 마주칠 적, 놓치기 쉬운 상자를 한눈에 볼 수 있습니다.</p>
<a class="start" href="#route">등반 경로 찾기　↓</a></div>
<div><div class="cover"><button id="cover" class="picture" data-photo="25"><img alt="옥상 전장"><span>＋</span></button></div>
<div class="heroFoot"><div><span id="pos">01 / 05</span><b id="coverName">옥상 원형 전장</b></div><div class="controls"><button id="back" aria-label="이전 대표 사진">←</button><button id="next" aria-label="다음 대표 사진">→</button></div></div></div>
</div>
<div class="stats"><a href="#route"><b>77</b>경유 지점</a><a href="#puzzles"><b>10</b>퍼즐과 조작</a><a href="#monsters"><b>4</b>몬스터 종류</a><a href="#encounters"><b>20</b>적 출현 구간</a><button type="button" data-photo="1"><b>45</b>인게임 사진</button></div>
</div></header>
<main class="wrap">
<noscript>사진과 검색 기능을 이용하려면 브라우저에서 JavaScript를 허용하세요. 층별 표와 해답은 바로 읽을 수 있습니다.</noscript>
<section id="route"><div class="subhead"><div><span class="chapter">01　/　ROUTE</span><h2>층별 길잡이</h2></div><p>표의 층수는 계단이 시작되는 층입니다. 정문과 기단 계단 9곳, 1~66층, 옥상을 차례로 담았습니다. 층 번호나 적 이름으로 찾을 수 있습니다.</p></div>
<div class="rail">${bands.map(([n,title],i)=>'<a href="#part'+i+'"><b>'+n+'</b>'+title+'</a>').join('')}</div>
<div class="filter"><input type="search" id="search" aria-label="층·몬스터·장치 검색" placeholder="층·몬스터·장치 검색　예) 46층, 궁수, 도개교"><select id="zone" aria-label="구간 선택"><option value="">모든 구간</option>${bands.map(([n],i)=>'<option value="'+(i+1)+'">'+n+'</option>').join('')}</select><button id="reset">초기화</button></div>
<div class="filters" aria-label="종류로 거르기">${['전체','퍼즐','몬스터','필수 전투','보스','순찰','관문','수조','보급','갈림길','거점'].map(t=>'<button data-filter="'+t+'">'+t+'</button>').join('')}</div>
<div class="report"><span id="count" aria-live="polite">77 / 77곳</span><span>● 계단 시작점　→ 오르는 방향　·　탑 기준 높이, 정문 쪽이 그림 위</span><div><button id="expand">모두 펼치기</button><button id="fold">접기</button></div></div>
<p id="empty" hidden>일치하는 지점이 없습니다. 검색어를 줄이거나 필터를 초기화하세요.</p>
${route}
<p class="report">높이는 계단 양 끝의 탑 내부 기준값입니다. 기단은 회랑을 중심으로 표시했습니다. 1층은 높이 212m의 도착 지점에서 4.5m 단상으로 이동한 뒤 상행 계단을 탑니다.</p>
</section>
<section id="puzzles"><div class="subhead"><div><span class="chapter">02　/　PUZZLES</span><h2>퍼즐과 조작</h2></div><p>정문 수조와 16층 조준틀, 서로 다른 발판 시련 8곳입니다. 사진을 누르면 확대됩니다. 위치를 누르면 그 층의 표로 돌아갑니다.</p></div>
<div class="report"><button class="linebtn" id="answers">해답 모두 보기</button><span>숫자와 순서가 필요한 해답은 각 항목 안에 있습니다.</span></div>
<div class="puzzles">${puzzleCards}</div></section>
<section id="monsters"><div class="subhead"><div><span class="chapter">03　/　BESTIARY</span><h2>등장 몬스터</h2></div><p>해골 검사 14체, 해골 궁수 18체와 보스 두 체가 등장합니다. 34체는 모든 구간의 배치를 합한 수입니다. 순찰을 지나치거나 33층에서 발판을 지킬 수도 있습니다.</p></div>
<div class="monsters">${creatures}</div>
<article class="encounters" id="encounters"><h3>전투와 출현 조건</h3>
<p>실내에서 처치가 필수인 11곳에 30층 중간 보스가 포함됩니다. 나머지는 순찰 6곳, 32층 다리, 33층 사수, 옥상 최종 보스입니다. 두 보스의 전장은 ${picLink(23,'30층 석실')}과 ${picLink(25,'옥상 전경')}에서 볼 수 있습니다.</p>
<div class="scroll"><table><thead><tr><th>위치</th><th>구성</th><th>진행 조건</th><th>출현과 대안</th></tr></thead><tbody>${battles}</tbody></table></div></article>
</section>
<section id="objects"><div class="subhead"><div><span class="chapter">04　/　FIELD NOTES</span><h2>장치와 보상</h2></div><p>정규 관문 7곳, 수조 12곳, 보급 상자 13개와 옥상 보상 하나가 있습니다. 승강장은 방문한 층에 돌아갈 때 사용합니다.</p></div>
<div class="locations">${panels.map(([id,n])=>'<a href="#'+id+'">'+n+'</a>').join('')}</div>${equipment}</section>
</main>
<footer><div class="wrap"><h3>도감의 범위</h3><p>RiverBasin4km · 2026년 12월 13일 저장 씬 기준. 몬스터와 보상은 씬의 배치와 옥상 보스 프리팹에서 집계했습니다. 수조와 시련의 해법은 현재 작동 조건을 따릅니다.</p>
<p>사진 45장은 Unity 에디터 플레이 모드에서 촬영했습니다. 1~37번은 기존 도감, 38~40번은 새 장치, 41~45번은 이전 구간별 촬영 기록입니다. 30·37·39번은 UI를 제외한 게임 카메라 화면입니다. 촬영용 시점을 조정하거나 캐릭터 위치를 옮겼고, 일부 장면에서는 수위와 진행 기록을 설정했습니다. 이전 사진의 장치 외형은 현재와 다를 수 있습니다.</p>
<p>46층 기본 점프와 61층 시점 조작은 발판 위치에서 각각 확인했습니다. 전체 등정을 연속 촬영한 기록은 아닙니다. 사진 확대 후 ← → 키로 이동하고 Esc로 닫습니다.</p><a href="#top">맨 위로 돌아가기 ↑</a></div></footer>
<dialog aria-label="확대 사진"><img alt=""><div><span id="caption" aria-live="polite"></span><button id="prevPhoto">이전</button><button id="nextPhoto">다음</button><button id="close">닫기</button></div></dialog>
<script type="application/json" id="photos">${JSON.stringify(images)}</script>
<script type="application/json" id="captions">${JSON.stringify(captions)}</script>
<script>${client}</script>
</body></html>`;
new (require('node:vm').Script)(client);
fs.writeFileSync(base+'/cloudspire-66.html',html);
console.log('전체 경로',ids.length,'곳, 사진',figCount.size,'장, 몬스터',actors.length,'체');
