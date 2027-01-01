import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// 파일 크기와 수정 시각만 수집한다. Codex는 개인 경로와 세션명을 기록하지 않는다.
const root = fileURLToPath(new URL('../../', import.meta.url));
const page = path.join(root, 'output', '작업목록.html');
for (const file of [path.dirname(page), page]) {
  const entry = fs.lstatSync(file, { throwIfNoEntry: false });
  if (entry?.isSymbolicLink() || (file === page && entry?.nlink > 1)) {
    throw new Error('작업 목록 경로에 연결된 파일이 있어 저장하지 않았습니다.');
  }
}
const areas = [
  ['전달 자료', 'docs/전달용', '한 주제의 문서와 이미지, 영상은 같은 폴더에 둔다.'],
  ['제작 원본', 'ArtSource', '편집 원본과 재생성 입력은 유지하고 이전 전달본은 해당 작업의 Archive에 둔다.'],
  ['작업 중', 'output', '검수 페이지가 참조하는 사진, 진행 중인 촬영, 복구용 사본을 먼저 확인한다.'],
  ['웹 게임', 'WebGame', 'dist에는 실행본, raw에는 추출 원본, backup에는 변경 전 사본이 있다.'],
  ['Codex', '.codex', '세션과 원본 이미지, 데이터베이스는 프로그램이 관리한다. 주요 항목의 합계만 표시한다.'],
  ['촬영', 'Builds/Film', '편집 계획과 촬영 원본을 확인한 뒤 다시 만들 수 있는 장면별 출력만 정리한다.']
];
const codexNames = new Map([
  ['sessions', '세션 기록'], ['generated_images', '생성 이미지'], ['packages', '설치 패키지'],
  ['log', '로그'], ['cache', '캐시'], ['plugins', '플러그인'], ['skills', '스킬'],
  ['attachments', '첨부 파일'], ['tmp', '임시 폴더'], ['.tmp', '임시 패키지']
]);
const rows = [];
let skipped = 0;
function inspect(file, item) {
  try {
    const s = fs.lstatSync(file);
    if (s.isSymbolicLink()) return;
    if (s.isDirectory()) {
      for (const entry of fs.readdirSync(file)) {
        if (entry !== '.git') inspect(path.join(file, entry), item);
      }
    } else if (s.isFile()) {
      item.count++;
      item.size += s.size;
      item.disk += s.blocks * 512;
      item.time = Math.max(item.time, s.mtimeMs);
    }
  } catch (e) {
    if (!['ENOENT', 'EPERM', 'EACCES', 'EBUSY'].includes(e.code)) throw e;
    skipped++;
  }
}
function makeRow(area, name, target) {
  const link = target ? path.relative(path.dirname(page), target).split(path.sep).map(encodeURIComponent).join('/') : '';
  const item = { area, name, link, time: 0, size: 0, disk: 0, count: 0 };
  rows.push(item);
  return item;
}
for (const [area, dir] of areas) {
  const privateArea = dir === '.codex';
  const base = privateArea ? path.join(os.homedir(), dir) : path.join(root, dir);
  if (!fs.existsSync(base) || fs.lstatSync(base).isSymbolicLink()) continue;
  const database = privateArea && makeRow(area, '데이터베이스');
  for (const name of fs.readdirSync(base)) {
    const file = path.join(base, name);
    if (file === page || name === '.git') continue;
    if (privateArea && /\.sqlite(?:-wal|-shm)?$/.test(name)) {
      inspect(file, database);
    } else if (!privateArea || codexNames.has(name)) {
      inspect(file, makeRow(area, privateArea ? codexNames.get(name) : name, privateArea ? null : file));
    }
  }
}

const content = rows.filter(r => r.count);
const stats = fs.statfsSync(root);
const free = (stats.bavail * stats.bsize / 1e9).toFixed(2);
const stamp = new Date().toLocaleString('ko-KR');
const json = data => JSON.stringify(data).replaceAll('<', '\\u003c');
const html = `<!doctype html>
<html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>UPlayground 작업 목록</title>
<style>
*{box-sizing:border-box}body{margin:0 auto;padding:38px 4vw;max-width:1280px;color:#182727;background:#f7f8f6;font:15px/1.6 "Malgun Gothic",sans-serif}
header,nav,section{display:flex;flex-wrap:wrap;align-items:center;gap:10px}header{justify-content:space-between}
h1{font-size:25px;margin:0}small,footer{color:#536662}nav{margin:26px 0 16px}
button,input,select{border:1px solid #cad3d0;background:white;color:inherit;border-radius:8px;padding:10px;font:inherit}
button{text-align:left;flex:1;min-width:116px;cursor:pointer}button strong{display:block;font-size:17px}
button[aria-pressed=true]{background:#155c53;color:white;border-color:#155c53}
input{flex:1;min-width:150px}p{margin:12px 0}section{margin-top:18px}
table{width:100%;border-collapse:collapse;background:white}td,th{text-align:right;padding:9px 12px;border-bottom:1px solid #e6ebe8;white-space:nowrap;font-variant-numeric:tabular-nums}
td:first-child,th:first-child{text-align:left;white-space:normal;overflow-wrap:anywhere;min-width:190px}
th{font-size:13px;background:#e3ebe7}a{color:#07584d;text-underline-offset:3px}tr:hover{background:#edf6f0}
div{overflow:auto}footer{margin-top:18px}code{color:#164239}
</style>
<header><h1>UPlayground 작업 목록</h1><strong>드라이브 여유 ${free} GB</strong></header>
<small>${stamp} 기준</small>
<nav aria-label="폴더 선택"></nav>
<p id="hint"></p>
<section><input type="search" aria-label="항목 검색" placeholder="파일이나 폴더 이름으로 검색">
<select aria-label="정렬"><option value="disk">디스크 사용량순</option><option value="time">최근 수정순</option><option value="count">파일 수순</option><option value="name">이름순</option></select></section>
<p id="summary" aria-live="polite"></p>
<div><table><thead><tr><th>파일 · 폴더</th><th>분류</th><th>디스크 사용량</th><th>파일 크기</th><th>파일 수</th><th>최근 수정</th></tr></thead><tbody></tbody></table></div>
<footer>선택한 폴더 안의 파일을 합산했다. 압축이나 디스크 할당 단위에 따라 두 크기는 다를 수 있다. 접근하지 못한 경로 ${skipped}개는 제외했다.<br>
저장소 루트에서 <code>node Tools/Harness/Workspace.mjs</code>를 실행하면 이 목록이 갱신된다.</footer>
<script>
const rows=${json(content)},areas=${json(areas)};
const get=s=>document.querySelector(s),fmt=n=>n>=1e9?(n/1e9).toFixed(2)+' GB':n>=1e6?(n/1e6).toFixed(1)+' MB':Math.ceil(n/1000)+' KB';
const total=(items,key)=>items.reduce((a,r)=>a+r[key],0);
const input=get('input'),sort=get('select'),body=get('tbody');
let area='전체';
function render(){
  for(const b of get('nav').children)b.setAttribute('aria-pressed',String(b.dataset.name===area));
  get('#hint').textContent=areas.find(a=>a[0]===area)?.[2]||'폴더를 선택하면 해당 항목만 볼 수 있다. 이름을 누르면 파일이나 폴더가 열린다.';
  const view=rows.filter(r=>(area==='전체'||r.area===area)&&r.name.toLowerCase().includes(input.value.trim().toLowerCase()));
  const key=sort.value;
  view.sort((a,b)=>key==='name'?a.name.localeCompare(b.name,'ko'):b[key]-a[key]);
  get('#summary').textContent=view.length+'개 항목 · 파일 '+total(view,'count').toLocaleString('ko-KR')+'개 · '+fmt(total(view,'disk'));
  body.replaceChildren();
  for(const r of view){
    const tr=body.insertRow(),label=document.createElement(r.link?'a':'span');
    if(r.link)label.href=r.link;
    label.textContent=r.name;
    tr.insertCell().append(label);
    for(const text of [r.area,fmt(r.disk),fmt(r.size),r.count.toLocaleString('ko-KR'),new Date(r.time).toLocaleDateString('ko-KR')])tr.insertCell().textContent=text;
  }
}
for(const [name] of [['전체'],...areas]){
  const b=document.createElement('button'),size=document.createElement('strong');
  b.dataset.name=name;
  size.textContent=fmt(total(rows.filter(r=>name==='전체'||r.area===name),'disk'));
  b.append(name,size);
  b.onclick=()=>{area=name;input.value='';render()};
  get('nav').append(b);
}
input.oninput=sort.onchange=render;
render();
</script></html>`;
fs.mkdirSync(path.dirname(page), { recursive: true });
fs.writeFileSync(page, html, 'utf8');
console.log('작업 목록 갱신', page, content.length, '개 항목');
