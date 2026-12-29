// 저장소 루트에서 실행한다. 원본 PNG는 다시 인코딩하지 않고 HTML에 담는다.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
function check(ok, why) { if (!ok) throw Error(why); }
const sha = b => crypto.createHash('sha256').update(b).digest('hex');
const read = f => JSON.parse(fs.readFileSync(f, 'utf8').replace(/^\uFEFF/, ''));
const write = (f, data) => fs.writeFileSync(f, data, {flag:'wx'});
// 비교 문서의 스크립트는 실행하지 않고 저장된 JPEG 자료만 읽는다.
function raonPhotos(mode) {
  check(['base','clay','hair'].includes(mode), '제출본은 촬영본에 맞는 raonMode(base, clay, hair)가 필요하다.');
  const file=path.resolve(__dirname,'../../../../docs/reviews/RaonFace360.html');
  const html=fs.readFileSync(file,'utf8');
  const found=/const\s+photos\s*=\s*(\{[^}]+\})\s*;/.exec(html);
  check(found,'라온 촬영본 확인 필요');
  return JSON.parse(found[1]);
}
function build([action, name, output, ...extra]) {
  const usage='init 목록.json 15 또는 build/report 목록.json 회전표.html';
  check(name && output && !extra.length, usage);
  if (action === 'init') {
    const step = Number(output);
    check([15,30].includes(step), '각도 간격은 15 또는 30이다.');
    const views = Array.from({length:360/step}, (_,i) => ({
      angle:i*step, file:'', source:'', note:''
    }));
    return write(name, JSON.stringify({title:'얼굴 360°',step,views}, null, 2)+'\n');
  }
  const report=action==='report';
  check((action==='build'||report) && /\.html$/i.test(output), usage);
  const {title, step, views, before, after, raonMode, original} = read(name);
  check([15,30].includes(step) && Array.isArray(views) && views.length===360/step, '360° 방향 수 불일치');
  check(!after || before, '수정 전 촬영본도 지정한다.');
  check(!report || (before && after), '제출본은 수정 전과 수정 후가 모두 필요하다.');
  const photos=report && raonPhotos(raonMode);
  const images = {}, cache = new Map(), seen = new Set();
  const resolve = f => path.resolve(path.dirname(name),f);
  function png(file) {
    check(typeof file==='string' && file.trim(), '이미지 파일이 비어 있다.');
    const abs = resolve(file);
    if (cache.has(abs)) return cache.get(abs);
    const b=fs.readFileSync(abs);
    check(b.length>32 && b.subarray(0,8).toString('hex')==='89504e470d0a1a0a' &&
          b.toString('ascii',12,16)==='IHDR', 'PNG 확인 '+file);
    const id=sha(b), w=b.readUInt32BE(16), h=b.readUInt32BE(20);
    images[id] ??= 'data:image/png;base64,'+b.toString('base64');
    cache.set(abs,{id,w,h});
    return cache.get(abs);
  }
  // Blender 촬영기는 270°를 -090_+00으로 쓴다.
  function capture(pattern, a) {
    const shot = (a>180 ? '-' : '+')+String(Math.min(a,360-a)).padStart(3,'0')+'_+00';
    check(typeof pattern==='string' && /\{(shot|deg)\}/.test(pattern), '촬영 파일명에 {shot} 또는 {deg} 필요');
    return png(pattern.replaceAll('{shot}',shot).replaceAll('{deg}',String(a)));
  }
  function validPair(pair,w,h) {
    return Array.isArray(pair) && pair.length===2 && pair.every(p=>Array.isArray(p) &&
      p.length===2 && p.every(Number.isFinite) && p[0]>=0 && p[0]<w && p[1]>=0 && p[1]<h) &&
      Math.hypot(pair[1][0]-pair[0][0],pair[1][1]-pair[0][1])>=2;
  }
  let size;
  const frames=views.map((v,i)=>{
    const a=i*step;
    check(v.angle===a, a+'° 순서·누락 확인');
    check(['original','approved','imagegen'].includes(v.source), a+'° 출처 확인');
    const ref=png(v.file), box=v.crop ?? [0,0,ref.w,ref.h];
    check(Array.isArray(box) && box.length===4 && box.every(Number.isInteger),a+'° 영역 형식');
    const [x,y,w,h]=box;
    check(x>=0&&y>=0&&w>0&&h>0&&x+w<=ref.w&&y+h<=ref.h, a+'° 원화 영역 범위');
    const key=ref.id+'/'+box.join(',');
    check(!seen.has(key), a+'° 같은 그림과 영역이 중복됨');
    seen.add(key);
    const data={angle:a,source:v.source,note:String(v.note||''),ref:ref.id,box};
    if(report){
      const key=raonMode+a, photo=photos[key];
      check(typeof photo==='string' && photo.startsWith('/9j/') && /^[a-zA-Z0-9+/]+=*$/.test(photo),
            '라온 '+a+'° 비교 사진 확인 필요');
      images[key]='data:image/jpeg;base64,'+photo;
      data.raon=key;
    }
    for (const [k,pattern] of [['before',before],['after',after]]) {
      if (pattern===undefined) continue;
      const img=capture(pattern,a);
      size ??= [img.w,img.h];
      check(img.w===size[0] && img.h===size[1], a+'° 촬영본 크기 불일치');
      data[k]=img.id;
    }
    if (v.align!==undefined) {
      check(before && validPair(v.align.from,w,h) && validPair(v.align.to,...size),a+'° 정렬점 확인');
      data.align=v.align;
    }
    return data;
  });
  const originals=frames.filter(v=>v.source==='original').map(v=>({
    ref:v.ref,box:v.box,label:'제공 원화 '+v.angle+'°'
  }));
  if(report && original){
    const img=png(original);
    originals.unshift({ref:img.id,box:[0,0,img.w,img.h],label:'제공 원화 전체'});
  }
  check(!report || originals.length,'제출본은 제공 원화가 필요하다. original에 원본 경로를 넣거나 해당 방향의 출처를 확인한다.');
  const html=fs.readFileSync(path.join(__dirname,'viewer.html'),'utf8');
  const data=JSON.stringify({title,frames,images,size,originals,raonMode:report?raonMode:null}).replaceAll('<','\\u003c');
  write(output,html.replace('/*DATA*/',()=>data));
  console.log(frames.length+'방향 · 정렬 '+frames.filter(v=>v.align).length+'방향 · '+output);
}
try { build(process.argv.slice(2)); }
catch (err) { console.error(err.message); process.exitCode=1; }
