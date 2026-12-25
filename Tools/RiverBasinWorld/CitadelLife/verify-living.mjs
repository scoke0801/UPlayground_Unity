// 현재 저장된 배치와 실측표를 대조한다. 화면 품질은 별도 검수한다.
import {readFileSync as read} from 'node:fs'
import assert from 'node:assert/strict'
import {resolve} from 'node:path'
import {existsSync} from 'node:fs'
const txt=p=>read(p,'utf8').replace(/^\uFEFF/,'')
const proof='docs/work-status/evidence/citadel/',art='Assets/Art/CitadelDistricts/'
const scene=txt('Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity')
const guid=p=>txt(p+'.meta').match(/^guid: (\w+)/m)[1]
const csv=n=>txt(proof+n+'.csv').trim().split(/\r?\n/).slice(1).map(s=>s.split(','))
const rows=txt(proof+'living.csv').trim().split(/\r?\n/).slice(1).map(s=>s.slice(1,-1).split('","'))
const active=rows.filter(a=>a[4]==='True')
for(const [key,count] of Object.entries({OuterHome:1,CornerTower:4,CourtyardWell:3})){
 const path=art+'Citadel'+key+'.prefab'
 assert.equal(scene.split('m_SourcePrefab: {fileID: 100100000, guid: '+guid(path)).length-1,count)
 assert(txt(path).includes(guid(art+key+'.fbx')))
 assert(txt('Assets/10.Datas/Camera/CameraOccluderNameRules.asset').includes('namePattern: COL_'+key))
}
for(const key of ['OuterHome','CornerTower','CourtyardWell','Furnishings'])
 assert(read(art+key+'.fbx').equals(read('Tools/CitadelSupply/remainder/'+key+'.fbx')),key)
assert(!active.some(a=>/\/(House_Tile_D_Explore|Castle_Tower_Corner|Deco_Well)(\/|$)/.test(a[2])))
const sets=active.filter(a=>a[8]===art+'Furnishings.fbx')
const joints=csv('tower-joints')
assert.equal(joints.length,4)
assert(joints.every(r=>+r[2]>=200&&+r[3]>0&&+r[5]===2))
for(let level=0;level<3;level++){
 const walls=active.filter(a=>a[7]==='Stone_CornerTower_LOD'+level)
 assert.equal(walls.length,4)
 assert(walls.every(a=>a[13]==='True'&&a[14].startsWith(level+'@')&&a[17].includes('StonegateEast.mat')))
 const total=active.filter(a=>a[8]===art+'CornerTower.fbx'&&a[7].endsWith('_LOD'+level)).reduce((sum,a)=>sum+Number(a[12]),0)
 assert(joints.every(r=>+r[6+level]===total/4))
}
for(let i=0;i<3;i++)assert.equal(sets.filter(a=>a[7].endsWith('_LOD'+i)&&a[13]==='True'&&a[14].startsWith(i+'@')).length,81)
const items=csv('living-items'),people=csv('district-residents')
assert.equal(items.length,57)
assert.equal(new Set(items.map(a=>a[0])).size,14)
assert(items.every(a=>Math.abs(+a[9])<.05))
assert.equal(people.length,30)
assert.equal(new Set(people.map(a=>a[1])).size,10)
for(const a of people){assert.equal(a[11],'PathComplete');assert(scene.includes('m_Name: '+a[4]))}
const lanes=active.filter(a=>a[8].endsWith('Lane.asset'))
assert.equal(lanes.length,13)
const legacy=new Set(txt('Assets/02.Scripts/Tool/Editor/Map/CitadelAssetAudit.cs').match(/[a-f0-9]{32}/g))
assert(!rows.some(a=>legacy.has(a[6])||legacy.has(a[9])))
const routes=csv('living-paths')
const live=csv('points-live')
assert.equal(live.length,30)
for(const p of people){
 const q=live.find(r=>r[1]===p[4])
 assert(q&&q[3]==='True'&&!q[4]&&!q[5]&&Number(q[2])>=0&&Number(q[2])<=.33,p[4])
}
const retry=JSON.parse(txt(proof+'retry.json'))
assert(retry.status==='done'&&retry.horizontalDistance>=2&&retry.fidelity==='Assisted')
assert.equal(routes.length,12)
assert(routes.every(a=>a[6]==='PathComplete'&&!a[7]&&Number(a[8])<.15))
assert.equal(routes.reduce((sum,r)=>sum+Number(r[9]),0),761)
const samples=['district-routine','district-cycle'].flatMap(n=>txt(proof+n+'.tsv').trim().split(/\r?\n/).slice(1).map(row=>row.split('\t')))
for(const key of new Set(people.map(a=>a[0]))){
 const trace=samples.filter(r=>r[2]===key&&r[8]==='True'&&r[9]==='True')
 assert(trace.length&&trace.every(r=>+r[10]===.5&&+r[11]===2),key+' 캡슐')
 const walking=trace.filter(r=>r[4]==='False'&&r[7]==='Npc_Walk')
 assert(new Set(walking.map(r=>r[5])).size>=2,key+' 보행')
 for(const point of people.filter(p=>p[0]===key&&!p[4].endsWith('_2'))){
   assert(trace.some(r=>r[3]===point[4]&&r[4]==='True'&&+r[6]<.26&&r[7]==='LW_'+point[5]),point[4])
 }
 assert(existsSync(proof+'route-'+key+'-working.jpg'))
}
for(const [,ref] of txt(proof+'living.html').matchAll(/(?:href|src)="([^"]+)"/g))assert(existsSync(resolve(proof,ref)),ref)
console.log({items:items.length,residents:10,points:people.length,lanes:lanes.length,sets:sets.length/3})
