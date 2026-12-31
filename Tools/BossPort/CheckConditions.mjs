// 변환기의 조건표와 별개로 승인본의 when 함수를 직접 호출해 경계를 대조한다.
import fs from 'node:fs';
import assert from 'node:assert/strict';
import {BOSS_TRIALS} from '../../WebGame/src/data/bossTrials.js';
import {KNIGHT} from '../../WebGame/src/data/foes.js';
import {SPIDERLING} from '../../WebGame/src/data/spiderTrial.js';

const sources=[...BOSS_TRIALS.map(t=>t.foes[0][0]),KNIGHT];
const {bosses}=JSON.parse(fs.readFileSync('output/BossPort/Trial.json'));
let tests=0,conditional=0,events=0;
for(const foe of sources){
 const boss=bosses.find(b=>b.name===foe.name);
 assert.ok(boss,foe.name);
 for(const move of foe.moves.filter(m=>!m.variantOf)){
  const p=boss.list.find(m=>m.id===move.id);
  assert.ok(p,move.id);
  assert.equal(p.weight,move.w??3.5);
  if(!move.when)continue;
  conditional++;
  if(move.w===0){
   assert.ok(p.priority>0);
   assert.equal(move.when(),false);
   events++;
   continue;
  }
  for(const spent of [0,1,2])for(const gap of [2,3.4,4,4.1,4.5,7])
  for(const alive of [true,false])for(const swords of [1,2,6])for(const rear of [0,4,5]){
   const world={leader:{},arena:{x:0,z:0,r:16},enemies:[{helper:true,alive,def:SPIDERLING}]};
   const e={world,spent,gap:()=>gap,dist:()=>gap,swordCount:swords,ahead:d=>({x:0,z:16-rear-d})};
   const web=move.when(e,world.leader,world);
   const hp=spent?boss.phases[spent-1]:1;
   const actual=(!p.stage||hp<=p.maxHp) && (!p.within||gap<p.within) && (!p.beyond||gap>p.beyond)
      && (!p.brood||alive===(p.brood>0)) && (!p.need||swords>=p.need) && (!p.rearSpace||rear>p.rearSpace+1);
   assert.equal(actual,web,boss.key+'.'+move.id+' '+[hp,gap,alive,swords,rear]);
   tests++;
  }
 }
 if(foe.jet){
  const p=boss.list.find(m=>m.id==='breath');
  assert.deepEqual(p.jet.angles,foe.jet.angles);
  assert.deepEqual([p.jet.upper,p.jet.lower],foe.mouth);
  assert.equal(p.fields[0].length,foe.jet.range);
 }
}
assert.equal(conditional,18);
assert.equal(events,6);
console.log({conditional,events,tests});