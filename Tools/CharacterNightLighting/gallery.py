"""촬영 원본을 수정하지 않고 로컬에서 바로 여는 야간 조명 비교표를 만든다."""
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "output/CharacterNightLighting"
PEOPLE = {
    "Bom": ("봄", "ArtSource/StarMage/00_reference/r002/face.png"),
    "Danhong": ("단홍", "ArtSource/RedLancer/00_reference/approved.png"),
    "Eunseol": ("은설", "ArtSource/ArcherConcepts/00_reference/r001/colors/silver.png"),
    "Cheongun": ("청운", "ArtSource/Cheongun/00_reference/source.png"),
    "Geumhwi": ("금휘", "ArtSource/Geumhwi/00_reference/portrait.png"),
    "Mukhwa": ("묵화", ".claude/skills/uplayground-character-production/assets/illustration.png"),
    "Woryeong": ("월령", "ArtSource/Woryeong/00_reference/portrait.png"),
    "Seolhwa": ("설화", "ArtSource/Seolhwa/00_reference/source_face.png"),
}
TIMES = {
    "0500": "05:00 새벽", "0800": "08:00 아침", "1230": "12:30 한낮",
    "1810": "18:10 노을", "1930": "19:30 초저녁", "2250": "22:50 밤",
    "0000": "00:00 심야", "0300": "03:00 새벽 직전",
}
SCENES = {
    **TIMES, "1240": "12:40 민가", "indoor": "밤 실내", "dark": "어두운 실내 재현",
    "tree": "나무 아래", "shade": "건물 그늘", "lamp": "등불 재현", "back": "역광 재현", "strong": "강한 사선광 재현",
    "fog": "안개 재현", "fx": "전투 광원 재현",
}
VIEWS = {
    "front": "정면", "left": "왼쪽 45°", "right": "오른쪽 45°", "side": "측면",
    "eye": "눈", "neck": "턱과 목", "upper": "상반신", "full": "전신", "tps": "TPS 거리",
}
FILMS = {
    "rotate": "봄 · 야간 한 바퀴", "time": "봄 · 한낮부터 자정 너머까지",
    "zoom": "봄 · 카메라 접근", "live": "청운 · 야간 플레이",
    "encounter": "청운 · 소환한 적과 전투", "reaction": "청운 · 적 공격 관찰",
    "lamp": "봄 · 등불 재현", "fx": "봄 · 전투 광원 재현",
}


def catalogue():
    photos = {}
    for stage in ("before", "after"):
        for path in sorted((OUTPUT / stage).glob("*")):
            if path.suffix.lower() not in (".jpg", ".jpeg", ".png") or not path.stat().st_size:
                continue
            parts = path.stem.split("_")
            if (len(parts) != 3 or parts[0] not in PEOPLE
                    or parts[1] not in SCENES or parts[2] not in VIEWS):
                print("분류하지 않은 이미지", path.name)
                continue
            photos.setdefault(path.stem, {})[stage] = path.relative_to(OUTPUT).as_posix()
    films = {key: title for key, title in FILMS.items()
             if (OUTPUT / f"{key}.mp4").is_file() and (OUTPUT / f"{key}.mp4").stat().st_size}
    people = {key: [name, "../../" + ref if (ROOT / ref).is_file() else ""]
              for key, (name, ref) in PEOPLE.items()
              if any(stem.startswith(key + "_") for stem in photos)}
    return dict(photos=photos, people=people, times=list(TIMES), scenes=SCENES, views=VIEWS, films=films)


PAGE = r"""<!doctype html>
<html lang="ko">
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>달빛 아래, 여덟 얼굴 · 캐릭터 조명 비교</title>
<style>
*{box-sizing:border-box}
:root{color-scheme:dark;--ink:#f4f1ec;--mist:#a5b1c4;--gold:#e9cca0;--line:#303948;--paper:#161e2a}
body{margin:0;background:#0b111b;color:var(--ink);font:14px/1.6 "Malgun Gothic",sans-serif;word-break:keep-all}
main{width:min(94%,1380px);margin:auto;padding:28px 0}
h1,h2{font-family:Batang,serif;font-weight:500;letter-spacing:-.055em;margin:0}
h1{font-size:clamp(25px,3vw,40px)}
h2{font-size:clamp(22px,2.4vw,32px)}
header,.row,nav,.switches,.bar{display:flex;align-items:center;flex-wrap:wrap;gap:10px}
header,.bar{justify-content:space-between}
header{padding-bottom:18px;border-bottom:1px solid var(--line)}
header h1:before{content:'';display:inline-block;height:.8em;width:.8em;border-radius:50%;box-shadow:-.15em .1em 0 var(--gold);margin:0 .5em .09em .2em}
a{color:var(--gold);text-underline-offset:4px}
header a{padding:4px;text-decoration:none}
header a:hover{text-decoration:underline}
button,select{font:inherit;color:var(--ink);background:var(--paper);border:1px solid var(--line);border-radius:5px;padding:7px 13px;cursor:pointer}
button:hover,select:hover{border-color:var(--gold)}
button[aria-pressed=true]{color:#171b20;background:var(--gold);border-color:var(--gold)}
:focus-visible{outline:2px solid #b3d5ff;outline-offset:3px}
label{color:var(--mist)}
select{margin-left:6px}
#people{margin:20px 0 14px;display:grid;grid-template-columns:repeat(8,1fr);gap:6px}
#people button{padding:8px}
.bar{margin:12px 0}
.switches{gap:5px}
.switches button{font-size:13px}
img,video{display:block;width:100%;object-fit:contain;background:#080c12}
img{border-radius:4px}
figure{margin:0;min-width:0}
figure a{display:block;cursor:zoom-in}
figcaption{padding:6px 0;color:var(--mist);text-align:center;font-size:13px}
#comparison,#strip,#lineup,.pair,#palette{display:grid;gap:10px}
#comparison{grid-auto-flow:column;grid-auto-columns:minmax(0,1fr);justify-content:center;max-width:100%}
#comparison:has(>figure:nth-child(2)):not(:has(>:nth-child(3),.art)){max-width:min(100%,94vh);margin:auto}
#comparison img{height:min(66vh,69vw);background:transparent}
#comparison:has(>:only-child) img{height:min(74vh,118vw)}
.wipe{position:relative;width:min(100%,44vh);margin:auto;align-self:center}
#comparison>.wipe:only-child{width:min(100%,49.34vh)}
.wipe img{pointer-events:none;user-select:none}
.wipe img+img{position:absolute;inset:0;clip-path:inset(0 0 0 var(--cut))}
.wipe input{position:absolute;inset:0;width:100%;height:100%;margin:0;opacity:0;cursor:ew-resize}
.wipe:focus-within{outline:2px solid var(--gold)}
.axis{position:absolute;top:0;bottom:0;left:var(--cut);width:2px;background:white;pointer-events:none;box-shadow:0 0 4px #0009}
.axis:after{content:'↔';position:absolute;top:66%;transform:translate(-50%,-50%);border:1px solid white;border-radius:50%;background:#101722cc;font:18px/34px sans-serif;width:34px;text-align:center}
.sub,footer{color:var(--mist);font-size:13px}
section+section,footer{margin-top:44px;padding-top:18px;border-top:1px solid var(--line)}
#strip{grid-template-columns:repeat(8,minmax(0,1fr))}
#palette{grid-template-columns:1.6fr repeat(3,1fr);margin-bottom:18px}
#palette img{height:min(31vw,420px)}
#lineup{grid-template-columns:repeat(4,minmax(0,1fr));row-gap:16px}
.pair{grid-template-columns:repeat(2,minmax(0,1fr));gap:4px}
.pair>:only-child{grid-column:1/-1;width:50%;margin:auto}
.thumb{padding:4px;background:transparent}
.thumb img{aspect-ratio:2/3}
.thumb span{display:block;padding:4px 2px}
.thumb[aria-pressed=true]{background:#2a2826;color:var(--gold)}
.pair small{display:block;color:var(--mist);font-size:12px;padding:3px}
video{max-height:76vh;margin:12px auto}
[hidden]{display:none!important}
@media(max-width:1120px){
  #strip{grid-template-columns:repeat(4,minmax(0,1fr))}
}
@media(max-width:850px){
  #people{grid-template-columns:repeat(4,1fr)}
  #palette{grid-template-columns:repeat(3,1fr)}
  #palette figure:first-child{grid-column:1/-1}
  #palette img{height:44vw}
  #lineup{grid-template-columns:repeat(2,minmax(0,1fr))}
  main{padding:14px 0}
  .switches button,select{padding:7px 9px}
  #comparison:has(>:nth-child(3)){grid-auto-flow:row;grid-template-columns:repeat(2,minmax(0,1fr))}
  #comparison:has(>:nth-child(3))>:last-child{grid-column:1/-1}
  #comparison:has(>:nth-child(3))>:last-child img{height:min(46vh,57vw)}
}
@media(max-width:530px){
  #strip{grid-template-columns:repeat(2,minmax(0,1fr))}
  .switches{gap:3px}
  #comparison,.bar,#lineup{gap:5px}
  .switches button{padding:7px 6px}
  .row{gap:6px}
  #comparison:has(.wipe){grid-auto-flow:row}
  #comparison .wipe{width:min(100%,48.67vh)}
  #comparison .wipe img{height:min(73vh,122vw)}
}
</style>
<main>
<header><h1>달빛 아래, 여덟 얼굴</h1>
<nav><a href="#portraits">인물</a><a href="#hours">시간의 흐름</a><a href="#group">전체 비교</a><a href="#motion">영상</a></nav>
</header>
<section id="portraits">
<nav id="people" aria-label="인물"></nav>
<div class="bar">
<div class="row">
<label>환경<select id="scene"></select></label>
<label>구도<select id="view"></select></label>
</div>
<div class="switches" id="mode" aria-label="비교 방식"></div>
</div>
<div id="comparison"></div>
<div class="bar sub"><span id="summary" aria-live="polite"></span><span id="original"></span></div>
</section>
<section id="hours">
<div class="bar"><h2 id="hoursTitle"></h2><div class="switches" id="stages"></div></div>
<div id="palette"></div>
<div id="strip"></div>
<p class="sub">사진을 누르면 위에서 크게 비교합니다. 같은 구도로 촬영한 야외 사진을 새벽부터 다음 날 새벽 직전까지 정렬했습니다.</p>
</section>
<section id="group">
<div class="bar"><h2>같은 빛에서</h2><span class="sub" id="groupTitle"></span></div>
<div id="lineup"></div>
</section>
<section id="motion">
<div class="bar"><h2>움직이는 빛</h2><div class="switches" id="films"></div></div>
<video id="movie" controls playsinline loop muted preload="metadata"></video>
</section>
<footer class="bar">
<span>촬영 원본을 표시합니다. 최종 미술 품질은 사용자 테스트 대기입니다.</span>
<a href="../PlayerSkin/index.html">기존 피부 비교</a><a href="#">맨 위로 ↑</a>
</footer>
</main>
<script>
const {people,photos,scenes,times,views,films} = __CATALOGUE__;
const el = id => document.getElementById(id);
const keys = Object.keys;
const labels = {before:'개편 전',after:'개편 후'};
const controls = {pair:'나란히',wipe:'슬라이더',...labels};
const source = (id,time,angle) => photos[[id,time,angle].join('_')];
function button(title,active,click) {
  const b = document.createElement('button');
  b.textContent = title;
  b.setAttribute('aria-pressed',active);
  b.onclick = click;
  return b;
}
function options(select,items,preferred) {
  select.replaceChildren(...items.map(([value,title])=>new Option(title,value)));
  if (items.some(([value])=>value===preferred)) select.value = preferred;
  return select.value;
}
function show(section,available) {
  el(section).hidden = !available;
  document.querySelector('a[href="#'+section+'"]').hidden = !available;
}
function image(url,title) {
  return '<img loading="lazy" src="'+url+'" alt="'+title+'">';
}
function link(url,content) {
  return '<a href="'+url+'" target="_blank" rel="noopener">'+content+'</a>';
}
function figure(url,title) {
  return '<figure>'+link(url,image(url,title))+'<figcaption>'+title+'</figcaption></figure>';
}
let who=keys(people)[0], when='2250', view='front', mode='pair', stage='after', art=false, split=50;
function select(id,time,angle) {
  who=id;
  el('people').replaceChildren(...keys(people).map(k=>button(people[k][0],k===id,()=>select(k,when,view))));
  const available = [...times,...keys(scenes).filter(k=>!times.includes(k))]
    .filter(t=>keys(views).some(v=>source(who,t,v)));
  when = options(el('scene'),available.map(t=>[t,scenes[t]]),time);
  view = options(el('view'),Object.entries(views).filter(([v])=>source(who,when,v)),angle);
  compare();
  timeline();
  cohort();
}
function compare() {
  const set=source(who,when,view), [name,ref]=people[who];
  const both=set.before && set.after;
  const current=both ? mode : keys(set)[0];
  const buttons=keys(controls).filter(k=>both || set[k]).map(k=>
    button(controls[k],k===current,()=>{mode=k;compare()}));
  if(ref) buttons.push(button('원화 함께',art,()=>{art=!art;compare()}));
  el('mode').replaceChildren(...buttons);
  el('summary').textContent=[name,scenes[when],views[view],current==='wipe'?'왼쪽은 개편 전, 오른쪽은 개편 후입니다':''].filter(Boolean).join('　·　');
  el('original').innerHTML='원본 확대　'+keys(set).map(k=>link(set[k],labels[k])).join('　');
  const tray=el('comparison');
  if(current==='wipe'){
    tray.innerHTML='<div class="wipe">'+image(set.before,labels.before)+image(set.after,labels.after)+
      '<div class="axis"></div><input type="range" aria-label="개편 전 영역 비율" min="0" max="100" value="'+split+'"></div>';
    const slider=tray.querySelector('input');
    slider.oninput=()=>{split=slider.value;tray.style.setProperty('--cut',split+'%')};
    slider.oninput();
  }else{
    tray.innerHTML=(current==='pair'?keys(labels):[current]).map(k=>figure(set[k],labels[k])).join('');
  }
  if(art && ref){
    tray.insertAdjacentHTML('beforeend',figure(ref,name+' 원화'));
    tray.lastElementChild.className='art';
  }
}
function enlarge(id,time) {
  select(id,time,view);
  el('portraits').scrollIntoView();
}
function timeline() {
  const stages=keys(labels).filter(k=>times.filter(t=>source(who,t,view)?.[k]).length>1);
  show('hours',stages.length);
  if(!stages.length) return;
  if(!stages.includes(stage)) stage=stages[0];
  el('hoursTitle').textContent=people[who][0]+'의 하루 · '+views[view];
  el('stages').replaceChildren(...stages.map(k=>button(labels[k],k===stage,()=>{stage=k;timeline()})));
  const list=times.filter(t=>source(who,t,view)?.[stage]);
  const [name,ref]=people[who];
  const picks=['1230','1810','2250'];
  const complete=ref && picks.every(t=>list.includes(t));
  el('palette').hidden=!complete;
  el('palette').innerHTML=complete ? figure(ref,name+' 원화')+
    picks.map(t=>figure(source(who,t,view)[stage],scenes[t])).join('') : '';
  el('strip').replaceChildren(...list.map(t=>{
    const b=button('',when===t,()=>{if(mode in labels) mode=stage;enlarge(who,t)});
    b.className='thumb';
    b.innerHTML=image(source(who,t,view)[stage],scenes[t])+'<span>'+scenes[t]+'</span>';
    return b;
  }));
}
function cohort() {
  const list=keys(people).filter(id=>source(id,when,view));
  show('group',list.length>1);
  if(list.length<2) return;
  el('groupTitle').textContent=scenes[when]+'　·　'+views[view];
  el('lineup').replaceChildren(...list.map(id=>{
    const b=button('',who===id,()=>enlarge(id,when));
    const pair=source(id,when,view);
    b.className='thumb';
    b.innerHTML='<div class="pair">'+keys(pair).map(k=>'<div>'+image(pair[k],labels[k])+
      '<small>'+labels[k]+'</small></div>').join('')+'</div><span>'+people[id][0]+'</span>';
    return b;
  }));
}
function film(key) {
  el('films').replaceChildren(...keys(films).map(k=>button(films[k],k===key,()=>film(k))));
  el('movie').src=key+'.mp4';
  el('movie').setAttribute('aria-label',films[key]);
}
el('scene').onchange=()=>select(who,el('scene').value,view);
el('view').onchange=()=>select(who,when,el('view').value);
for(const part of ['portraits','hours','group']) show(part,who);
show('motion',keys(films).length);
if(who) select(who,when,view);
if(keys(films).length) film(keys(films)[0]);
</script>
</html>
"""


if __name__ == "__main__":
    data = catalogue()
    OUTPUT.mkdir(exist_ok=True, parents=True)
    html = PAGE.replace("__CATALOGUE__", json.dumps(data, ensure_ascii=False))
    (OUTPUT / "index.html").write_text(html, encoding="utf-8")
    print(f"인물 {len(data['people'])}명, 사진 {sum(map(len, data['photos'].values()))}장, 영상 {len(data['films'])}편")
