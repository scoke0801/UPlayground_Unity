'use strict';
const byId=id=>document.getElementById(id);
const put=(id,value)=>byId(id).textContent=value;
const panes=['w','u'].map(id=>({id,v:byId(id),bar:byId(id+'Seek')}));
const pad=n=>String(n).padStart(2,'0');
const sec=f=>(f/30).toFixed(2)+'초';
const glyphs=[
'M4 22 18 8 M8 5Q13 6 14 3L21 10Q18 11 19 16Q12 15 8 5ZM12 10L6 9 3 3 9 4Z M15 13L16 20 22 21 21 15Z',
'M3 3 8 5 18 17 16 19 4 7Z M21 3 17 5 13 9 M9 14 5 18 7 20 11 16 M21 15 14 21 M10 21 3 14 M17 18 21 22 M6 18 3 22 M20 4 19 8 15 12',
'M3 4Q21 4 21 22L3 4Z M2 21 20 3M15 3H20V8 M7 17 3 17 M7 17 7 21',
'M21 3 20 10 10 18 6 14 15 4Z M3 12 12 21 M8 17 3 22 M10 14 21 3',
'M3 22 10 15 Q17 10 21 2 Q21 9 12 17L10 15 M7 13 14 20 M3 19 6 22',
'M3 22 16 9 M12 10 17 5 22 2 19 8 15 12Z M12 9 16 13 M9 12 8 17 M13 16 10 18',
'M14 8 21 11V15Q20 20 14 22Q8 20 7 15V11Z M14 11V19 M10 14H18 M3 2 7 4 11 9 M3 2 4 7 7 10 M3 9 7 13 M5 11 2 15',
'M3 22 13 12 M12 12 10 7 14 2 21 3 22 10 17 14Z M14 9 17 5 19 8 16 11Z M4 16 9 21 M4 4V10 M1 7H7'
];
let current=-1, playing=false, preview=true, frameLoop=0, version=0;
const defaultHint=byId('hint').textContent;
function file(d,index){return 'media/'+(index?'fx-'+d.b:'web-'+d.a)}
function indicate(index){
 [...byId('jumps').children].forEach((el,i)=>el.setAttribute('aria-pressed',i===index));
}
function frame(p){return Math.max(0,Math.min(Number(p.bar.max),Math.floor(p.v.currentTime*30+.001)))}
function stamp(p,n){
 p.bar.value=n;
 put(p.id+'Time',sec(n)+'  ·  F'+String(n).padStart(3,'0'));
}
function seek(p,n){
 const k=Math.max(0,Math.min(+p.bar.max,n));
 p.v.currentTime=(k+.08)/30;
 stamp(p,k);
}
function pause(){
 playing=false;cancelAnimationFrame(frameLoop);
 panes.forEach(({v})=>v.pause());
 put('play',preview?'▶  같이 재생':'▶  이어 보기');
}
function moveTo(frames,cue=-1){
 preview=false;pause();indicate(cue);
 panes.forEach((p,i)=>seek(p,frames[i]));
 if(frames.every(x=>!x))put('play','▶  같이 재생');
}
function update(){
 if(!playing)return;
 for(const p of panes)stamp(p,frame(p));
 if(panes.every(({v})=>v.ended)){preview=true;pause();return}
 frameLoop=requestAnimationFrame(update);
}
async function play(){
 if(playing){pause();return}
 if(preview)moveTo([0,0]);
 const token=version;
 playing=true;put('play','Ⅱ  일시 정지');indicate(-1);
 try{
   await Promise.all(panes.filter(p=>!p.v.ended).map(({v})=>v.play()));
   if(token===version&&playing){cancelAnimationFrame(frameLoop);update()}
 }catch(err){
   if(token!==version||!playing)return;
   pause();put('hint','영상을 재생할 수 없습니다. 압축을 모두 풀고 media 폴더와 함께 Chrome 또는 Edge에서 열어 주세요.');
 }
}
function select(index){
 if(index===current)return;
 current=index;version++;preview=true;pause();
 const d=scenes[index];put('hint',defaultHint);
 document.querySelectorAll('#tabs button').forEach((b,i)=>b.setAttribute('aria-pressed',i===index));
 for(const key of ['issue','obs','risk','fix','subject','one','two','goal','source','extra','key','event','input','test'])put(key,d[key]);
 put('priority','P'+d.p);byId('priority').classList.toggle('later',!!d.p);
 put('count',pad(index+1)+' / 08');put('wName',d.who+' · '+d.name);put('uName',d.unit+' · '+d.name);
 put('note',d.who!==d.unit?'웹은 '+d.who+', Unity는 '+d.unit+'의 촬영본입니다. 무기가 같은 두 장면에서 효과의 역할을 비교합니다.':index===4?'웹의 후속 강공격과 Unity의 일반 발도는 동작이 다릅니다. 검선과 빛의 위치를 비교합니다.':'');
 byId('jumps').replaceChildren(...d.cues.map((title,i)=>{
   const el=document.createElement('button');el.innerHTML=title+' <small>F'+d.points[i][1]+'</small>';
   el.title='웹 '+sec(d.points[i][0])+' · Unity '+sec(d.points[i][1]);
   el.onclick=()=>moveTo(d.points[i],i);return el;
 }));
 indicate(d.pick);
 panes.forEach((p,i)=>{
   const {v,bar,id}=p;
   const path=file(d,i);const num=d.points[d.pick][i];
   v.onloadedmetadata=()=>{
     bar.max=Math.round(v.duration*30)-1;v.playbackRate=+byId('rate').value;
     if(preview)seek(p,num);
   };
   v.onerror=()=>put('hint','미디어를 찾지 못했습니다. 압축을 모두 풀고 media 폴더를 index.html 옆에 두세요.');
   v.poster=path+'.jpg';v.src=path+'.mp4';byId(id+'Link').href=v.src;
   v.defaultPlaybackRate=+byId('rate').value;bar.max=200;stamp(p,num);v.load();
 });
 try{history.replaceState(null,'','#'+d.b)}catch{}
}
scenes.forEach((d,i)=>{
 const b=document.createElement('button');
 b.innerHTML='<svg viewBox="0 0 24 24" aria-hidden="true"><path d="'+glyphs[i]+'"/></svg>'+d.name;
 b.onclick=()=>select(i);byId('tabs').append(b);
 const tr=document.createElement('button');
 tr.innerHTML='<span class="tag '+(d.p?'later':'')+'">P'+d.p+'</span><b>'+d.name+'</b><span>'+d.issue+'</span><span>'+d.fix+'</span><span>↗</span>';
 tr.onclick=()=>{select(i);byId('review').scrollIntoView()};byId('matrix').append(tr);
 const art=document.createElement('article');
 art.innerHTML='<h2>'+pad(i+1)+' / '+d.name+' · '+d.issue+'</h2><p>왼쪽은 WebGame '+d.who+', 오른쪽은 Unity '+d.unit+'</p>'+
 [0,1].map(j=>'<img alt="'+d.name+' '+(j?'유니티':'웹')+'" src="'+file(d,j)+'.jpg">').join(' ')+
 '<p>'+d.cues.map((c,j)=>c+'　'+d.points[j].map(sec).join(' / ')).join('　·　')+'</p><p>'+d.obs+' '+d.risk+'</p><h3>개선안　'+d.fix+'</h3><p>'+d.one+'</p><p>'+d.two+'</p><p><b>완료 기준　</b>'+d.goal+'</p><p><code>'+d.source+'</code>　'+d.extra+'</p><p><code>'+d.key+'</code>　'+d.event+'</p><p>'+d.input+'　'+d.test+'</p>';
 byId('printOnly').append(art);
});
panes.forEach(p=>{
 p.bar.oninput=()=>{preview=false;pause();indicate(-1);seek(p,+p.bar.value)};
 p.v.onclick=play;
});
byId('play').onclick=play;byId('reset').onclick=()=>moveTo([0,0]);
byId('rate').onchange=e=>panes.forEach(p=>p.v.playbackRate=+e.target.value);
byId('zoom').onclick=()=>{const active=document.querySelector('.pair').classList.toggle('zoom');byId('zoom').setAttribute('aria-pressed',active);put('zoom',active?'기본 크기':'2배 확대')};
for(const [id,step] of [['prev',-1],['next',1]])byId(id).onclick=()=>moveTo(panes.map(p=>frame(p)+step));
const cinema=byId('cinema'),reel=cinema.querySelector('video');
byId('reel').onclick=()=>{pause();cinema.showModal();reel.currentTime=0;reel.play().catch(()=>{})};
byId('close').onclick=()=>cinema.close();cinema.onclose=()=>reel.pause();
document.addEventListener('keydown',e=>{
 if(cinema.open||e.altKey||e.ctrlKey||e.metaKey||/INPUT|SELECT|BUTTON|SUMMARY|A/.test(e.target.tagName))return;
 const id={Space:'play',ArrowLeft:'prev',ArrowRight:'next'}[e.code];
 if(id&&byId('review').getBoundingClientRect().bottom>0&&byId('review').getBoundingClientRect().top<innerHeight){e.preventDefault();byId(id).click()}
});
const initial=scenes.findIndex(d=>d.b===location.hash.slice(1));select(Math.max(0,initial));
