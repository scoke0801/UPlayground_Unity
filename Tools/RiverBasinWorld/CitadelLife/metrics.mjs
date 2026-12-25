// 격리 플레이 구간에서 첫 다섯 프레임을 빼고 중앙값과 유효 개수를 기록한다.
import {readFileSync, writeFileSync, existsSync} from 'node:fs'
import assert from 'node:assert/strict'
const dir='docs/work-status/evidence/citadel/'
const result={}
for(const name of ['initial','revised']){
  if(!existsSync(dir+name+'.csv'))continue
  const [header,...lines]=readFileSync(dir+name+'.csv','utf8').trim().split(/\r?\n/)
  const keys=header.split(',')
  assert.equal(lines.length,60)
  const rows=lines.map(l=>l.split(',').map(Number))
  assert.equal(new Set(rows.map(r=>r[0])).size,60)
  result[name]={}
  for(const [i,key] of keys.entries()){
    if(!i)continue
    const values=rows.slice(5).map(row=>row[i]).filter(v=>Number.isFinite(v)&&v>0).sort((a,b)=>a-b)
    const middle=Math.floor(values.length/2)
    result[name][key]={n:values.length,median:values.length? (values[middle]+values[Math.floor((values.length-1)/2)])/2:null}
  }
}
writeFileSync(dir+'frames.json',JSON.stringify(result,null,2)+'\n')
console.log(result)
