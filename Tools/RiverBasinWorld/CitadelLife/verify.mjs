// 저장 씬과 조사표를 대조한다. 미술 품질과 실제 이동은 별도로 확인한다.
import {readFileSync, existsSync, readdirSync} from 'node:fs'
import {resolve,dirname} from 'node:path'
import assert from 'node:assert/strict'
import {gunzipSync} from 'node:zlib'
import {createHash} from 'node:crypto'
const root='docs/work-status/evidence/citadel/', art='Assets/Art/CitadelSupply/'
const read=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'')
const scene=read('Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity')
const rows=read(root+'final.csv').trim().split(/\r?\n/).slice(1)
const legacy=read('Assets/02.Scripts/Tool/Editor/Map/CitadelAssetAudit.cs').match(/[a-f0-9]{32}/g)
assert.equal(new Set(legacy).size,20)
for(const row of rows){
 assert.ok(!legacy.some(g=>row.includes(g)),row.slice(0,140))
 assert.doesNotMatch(row,/",(?:")?(?:Cube|Sphere|Capsule|Cylinder|Plane|Quad)","(?:Library|Resources)/)
}
for(const name of readdirSync(art).filter(s=>!s.endsWith('.meta'))){
 const guid=read(art+name+'.meta').match(/^guid: (\w+)/m)[1]
 assert.ok(scene.includes(guid)||['Supply.mat','Paper.mat','CitadelWeighHouse.prefab','CitadelGranary.prefab','CitadelGuardPost.prefab','CitadelWarehouse.prefab'].some(p=>read(art+p).includes(guid)),name)
}
for(const name of ['Granary','GuardPost','Warehouse']){
 const src=name==='Granary'?'granary':'renew'
 assert.ok(readFileSync(art+name+'.fbx').equals(readFileSync('Tools/CitadelSupply/'+src+'/'+name+'.fbx')))
 const old=read('Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelExpansion/RB_CitadelFacility_'+name+'.prefab.meta').match(/^guid: (\w+)/m)[1]
 assert.ok(!scene.includes(old),'구형 시설 참조 '+name)
 assert.ok(read('Assets/10.Datas/Camera/CameraOccluderNameRules.asset').includes('namePattern: COL_'+name+'\n'))
}
for(const name of ['WeighHouse','Lantern','Fittings']){
 const hash=p=>createHash('sha256').update(readFileSync(p+name+'.fbx')).digest('hex')
 assert.equal(hash(art),hash('Tools/CitadelSupply/export/'))
}
assert.equal((read('Assets/10.Datas/Camera/CameraOccluderNameRules.asset').match(/namePattern: WeighHouse_LOD/g)||[]).length,1)
const points=scene.match(/_pointId: rb_supply_\w+/g)||[]
assert.equal(points.length,12);assert.equal(new Set(points).size,12)
const table=name=>read(root+name+'.csv').trim().split(/\r?\n/).slice(1).map(l=>l.split(','))
assert.equal(table('routes').length,12);assert.ok(table('routes').every(a=>a[4]==='PathComplete'))
assert.equal(table('capsules').length,22);assert.ok(table('capsules').every(a=>!a[2]))
assert.ok(table('footings').length>0&&table('footings').every(a=>Number(a[4])<0))
assert.equal(table('entries').length,5)
assert.ok(table('entries').every(a=>a[3]==='PathComplete'&&!a[4]))
for(const m of read(root+'repair.html').matchAll(/(?:href|src)="([^"]+)"/g)){
 assert.ok(existsSync(resolve(root,m[1])),m[1])
}
for(let i=0;i<5;i++)assert.ok(gunzipSync(readFileSync(root+'catalog'+i+'.csv.gz')).length)
for(const p of [root+'index.html','docs/work-status/citadel-life.md','docs/wiki/world-art.md','Assets/docs/design/world-art/open-world/RIVER_BASIN_SETTLEMENT_PLAN.html']){
 for(const m of read(p).matchAll(/(?:href="|src="|\]\()([^"#)]+)[#")]/g)){
 const path=m[1]
 if(!path.includes('citadel')&&!path.includes('CITADEL_LIFE')&&p!==root+'index.html')continue
 if(p!==root+'index.html'&&!/citadel-life|citadel\/|CITADEL_LIFE/.test(path))continue
 assert.ok(existsSync(resolve(dirname(p),path)),p+' → '+path)
 }
}
console.log({renderers:rows.length,legacy:legacy.length,points:points.length,casts:table('capsules').reduce((s,a)=>s+Number(a[1]),0)})
