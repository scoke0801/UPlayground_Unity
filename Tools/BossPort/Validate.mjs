// 생성된 Unity 에셋에서 직접 읽어 웹 이식 입력의 값과 대조한다.
import fs from 'node:fs';
const input=JSON.parse(fs.readFileSync('output/BossPort/Trial.json','utf8'));
const signatures=new Map(), problems=[];
const guide=fs.readFileSync('docs/전달용/webgame-boss-unity-guide.md','utf8');
const extra=new Set([...guide.matchAll(/\*\*[^*\n]+\*\* `(\w+)`/g)].map(m=>m[1]));
const found=new Set();
const looks='Assets/10.Datas/Actor/Boss/Trial/Effects/';
const meta=path=>fs.readFileSync(looks+path+'.meta','utf8');
const guidOf=path=>meta(path).match(/^guid: (\w+)/m)?.[1];
const fx=fs.readFileSync(looks+'Trials.asset','utf8');
const decal=fs.readFileSync(looks+'GroundImprint.mat','utf8');
const {points,normals,uv,indices}=JSON.parse(fs.readFileSync('Tools/BossPort/EclipseEdge.json','utf8'));
const blade=fs.readFileSync(looks+'EclipseEdge.asset','utf8');
const regions=uv.map(v=>Math.floor(v.x*8));
if(!points.length||!indices.length||indices.length%3||normals.length!==points.length||uv.length!==points.length||
   !normals.every(n=>Math.abs(Math.hypot(n.x,n.y,n.z)-1)<.001)||
   !uv.every(v=>v.x>=0&&v.x<1&&v.y>=0&&v.y<=1)||
   indices.some((i,k)=>!points[i]||regions[i]!==regions[indices[k-k%3]])||
   ![0,1,2,3,4,5,6,7].every(region=>regions.includes(region))||
   Number(blade.match(/vertexCount: (\d+)/)?.[1])!==points.length||
   Number(blade.match(/indexCount: (\d+)/)?.[1])!==indices.length)problems.push(['공중검 면과 재질']);
const tip=points.reduce((a,b)=>a.z>b.z?a:b,{z:-Infinity});
const bladeLength=Number(fx.match(/bladeLength: ([\d.]+)/)?.[1]);
if(tip.x!==0||tip.y!==0||!Number.isFinite(bladeLength)||Math.abs(tip.z-bladeLength)>.00001)
 problems.push(['공중검 끝과 타격 위치']);
if(!fs.readFileSync(looks+'EclipseSteel.mat','utf8').includes('guid: '+guidOf('EclipseSteel.shader')))
 problems.push(['공중검 셰이더']);
for(const path of ['EclipseEdge.asset','EclipseSteel.mat','GroundImprint.mat','Motes.mat'])
 if(!fx.includes('guid: '+guidOf(path)))problems.push(['효과 연결',path]);
if(!decal.includes('guid: '+guidOf('Snare.png'))||!decal.includes('guid: '+guidOf('SnareNormal.png'))||
   !/textureType: 1\b/.test(meta('SnareNormal.png'))||!/sRGBTexture: 0/.test(meta('SnareNormal.png')))
 problems.push(['거미줄 색상과 노멀']);
const effectsId=guidOf('Trials.asset');
// 여러 영역이 동시에 타격하는 경우를 한 번으로 센다. 경로와 위치에 따른 실제 회피 여부는 Play에서 확인한다.
const invul=Number(fs.readFileSync('Assets/10.Datas/Combat/PlayerGuard_Standard.asset','utf8')
 .match(/dodgeInvulnerability: ([\d.]+)/)[1]);
const single=[], successive=[], other=[];

let total=0,independent=0;
for(const {key,list} of input.bosses){
 for(const move of list){
  const path='Assets/10.Datas/Actor/Boss/Trial/'+key+'/';
  const read=kind=>fs.readFileSync(path+kind+'_'+move.id+'.asset','utf8');
  const ga=read('GA'), field=read('Field'), motion=read('Motion');
  const name=key+'.'+move.id;
  const num=(src,k)=>Number(src.match(new RegExp('^ +'+k+': ([-.0-9eE+]+)','m'))?.[1]);
  const min=num(ga,'minDistance'), max=num(ga,'maxDistance'), cd=num(ga,'durationSeconds'), w=num(ga,'selectionWeight');
  if(!motion.includes('effects: {fileID: 11400000, guid: '+effectsId)||motion.includes('jetPrefab:'))problems.push([name,'입자 연결']);
  if(key==='Golem' && ['castStone','counterweight'].includes(move.id)){
    const release=num(motion,'release'),flight=num(motion,'flight');
    if(!motion.includes('hand: hand.r')||!(release>0&&flight>0)||
        (move.id==='counterweight'&&!(release+flight<num(field,'limit'))))
      problems.push([name,'손 위치와 투척 시각']);
  }
  const lo=num(field,'minHp'), hi=num(field,'maxHp');
  const match=(a,b)=>Number.isFinite(a)&&Math.abs(a-b)<.0001;
  if(!(min>=0&&max>min&&(cd>0||cd===0&&move.priority>0&&num(field,'heatRequired')>0)&&(w>0||w===0&&move.priority>0)&&lo>=0&&hi>lo&&hi<=1)) problems.push([name,'선택 범위',min,max,cd,w,lo,hi]);
  if(![move.min,move.max,move.cd,move.weight,move.minHp??0,move.maxHp].every((x,i)=>match([min,max,cd,w,lo,hi][i],x)))
     problems.push([name,'입력 불일치',min,max,cd,w,lo,hi]);
  for(const k of ['spread','priority','brood','hatch','capacity','misses','need','heatRequired','first','beyond','within','rearSpace','late','once','realStun']){
   if(!match(num(field,k),Number(move[k]??0)))problems.push([name,'발동 조건',k,num(field,k),move[k]]);
  }
  for(const k of ['code','after']){
   const saved=field.match(new RegExp('^  '+k+': *(.*?)\\r?$','m'))?.[1];
   if(saved!==(move[k]??''))problems.push([name,'연계',k,saved,move[k]]);
  }
  if(move.hatch && !/^  helper: \{fileID: 11400000, guid: /m.test(field)) problems.push([name,'소환체 누락']);
  const cues=[...motion.matchAll(/- start: ([\d.eE+-]+)\s+warn: ([\d.eE+-]+)/g)];
  if(cues.length!==move.fields.length||!move.fields.every((f,i)=>match(Number(cues[i][1]),f.start)&&match(Number(cues[i][2]),f.warn)))problems.push([name,'시각 불일치']);
  total++;
  if(!move.follow)independent++;
  const fields=field.split(/\n  - shape: /).slice(1).map((s,i)=>{
   const area={shape:Number(s.split('\n')[0])};
   for(const k of ['anchor','radius','inner','length','angle','yaw','side','forward','height','phase']) area[k]=num(s,k);
   area.start=Number(cues[i]?.[1]);
   area.warn=Number(cues[i]?.[2]);
   for(const [k,v] of Object.entries(area))if(!match(v,move.fields[i]?.[k]))problems.push([name,i,k,v,move.fields[i]?.[k]]);
   return area;
  });
  if(!fields.length||fields.length!==move.fields.length||num(field,'rule')!==move.rule) problems.push([name,'판정 개수 또는 규칙']);
  if(extra.has(move.id)){
    found.add(move.id);
    const ticks=fields.map(f=>f.start+f.warn);
    if(move.rule!==0)other.push(name);
    else if(Math.max(...ticks)-Math.min(...ticks)<=invul+.00001)single.push(name);
    else successive.push(name);
  }
  const sig=JSON.stringify([num(field,'rule'),move.jet,fields]);
  if(!signatures.has(sig))signatures.set(sig,[]);
  signatures.get(sig).push(name);
 }
}
console.log({invul,single:single.length,successive:successive.length,other:other.length});
if(process.argv.includes('--timing'))console.log({single,successive,other});
const root='Assets/10.Datas/Actor/Boss/Trial/';
let poseCount=0;
for(const c of JSON.parse(fs.readFileSync('Tools/BossPort/Poses.json')).clips){
 const [boss,move]=c.name.split('.'), path=root+boss+'/';
 let file='Fatigue.anim';
 if(move!=='fatigue'){
  const guid=fs.readFileSync(path+'Motion_'+move+'.asset','utf8').match(/motionClip:.*guid: (\w+)/)?.[1];
  file=fs.readdirSync(path).find(f=>f.endsWith('.anim.meta')&&fs.readFileSync(path+f,'utf8').includes(guid))?.slice(0,-5);
 }
 if(!file){problems.push([c.name,'모션 누락']);continue;}
 const raw=fs.readFileSync(path+file,'utf8').replaceAll('\r','');
 const tracks=raw.split(/\n  - (?:serializedVersion: 2\n    )?curve:\n/).slice(1);
 const sizes=new Map();
 for(const track of tracks){
  // 런타임 오일러 트랙은 세 축의 키 시각을 합친다. 편집한 Z축은 저장된 축별 곡선으로 검사한다.
  const attribute=track.match(/^    attribute: (.+)$/m)?.[1];
  const bone=track.match(/^    path: (.+)$/m)?.[1]?.split('/').pop();
  if(attribute==='localEulerAnglesRaw.z')sizes.set(bone,(track.match(/^        time: /gm)??[]).length);
  const name=attribute??bone;
  if(name&&!sizes.has(name))sizes.set(name,(track.match(/^        time: /gm)??[]).length);
 }
 for(const channel of c.channels){
  if(sizes.get(channel.key)!==channel.values.length)problems.push([c.name,channel.key,sizes.get(channel.key),channel.values.length]);
  else poseCount++;
 }
}
const overlap=[...signatures.values()].filter(g=>g.length>1);
if(found.size!==72||found.size!==extra.size||overlap.some(g=>g.some(s=>extra.has(s.split('.')[1]))))problems.push(['확장 기술 누락 또는 중복', [...extra].filter(x=>!found.has(x))]);
console.log(JSON.stringify({total,independent,poseCount,expanded:found.size,forms:signatures.size,overlap,problems:problems.slice(0,15),errors:problems.length}));
if(problems.length)process.exitCode=1;
