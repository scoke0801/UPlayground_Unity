// 저장된 프리뷰와 Unity 재검사 표를 함께 검사한다.
import {readFileSync,existsSync,readdirSync} from 'node:fs'
import {resolve} from 'node:path'
import assert from 'node:assert/strict'
const art='Assets/Art/CitadelDistricts/', proof='docs/work-status/evidence/citadel/'
const read=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'')
const scene=read('Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity')
const rows=read(proof+'final.csv').trim().split(/\r?\n/).slice(1).map(r=>r.slice(1,-1).split('","'))
const guid=p=>read(p+'.meta').match(/^guid: (\w+)/m)[1]
const groups={north:['Jail','Barracks','Bakehouse','TeaGarden','WatchGarden'],east:['WashCourt','WorkShed','MarketArcade'],west:['CourtHomes','Stable'],terraces:['JarShelfA','JarShelfB','JarShelfC']}
let result=[]
for(const [group,keys] of Object.entries(groups))for(const key of keys){
 const path=art+(group==='terraces'?'':'Citadel')+key+'.prefab'
 const mesh=art+key+'.fbx'
 assert.ok(readFileSync(mesh).equals(readFileSync('Tools/CitadelSupply/'+group+'/'+key+'.fbx')),key)
 const count=scene.split('m_SourcePrefab: {fileID: 100100000, guid: '+guid(path)).length-1
 assert.equal(count,group==='terraces'?2:1,key)
 assert.ok(read(path).includes(guid(mesh))&&read(path).includes('MeshCollider:'))
 const old='Assets/03.Prefabs/Environment/RiverBasinWorld/CitadelExpansion/RB_CitadelFacility_'+key+'.prefab'
 if(existsSync(old))assert.ok(!scene.includes(guid(old)),old)
 const stats=[0,1,2].map(i=>{
 const parts=rows.filter(a=>a[8]===mesh&&a[7].endsWith('_LOD'+i))
 assert.ok(parts.length>=count&&parts.every(a=>a[13]==='True'&&a[14].startsWith(i+'@')&&a[18]),key+' LOD'+i)
 return parts.reduce((sum,a)=>sum+Number(a[12]),0)/count})
 assert.ok(stats[0]>stats[1]&&stats[1]>stats[2],key)
 result.push([key,count,...stats])
}
for(const file of readdirSync(art).filter(f=>f.endsWith('.asset')))assert.ok(scene.includes(guid(art+file)),file)
const paths=read(proof+'district-paths.csv').trim().split(/\r?\n/).slice(1).map(a=>a.split(','))
assert.equal(paths.length,12)
for(const row of paths)assert.ok(row[6]==='PathComplete'&&!row[7]&&Number(row[8])<.15&&Number(row[9])>0,row.join())
const html=read(proof+'districts.html')
for(const [,path] of html.matchAll(/(?:href|src)="([^"]+)"/g))
 assert.ok(path.startsWith('#')?html.includes('id="'+path.slice(1)+'"'):existsSync(resolve(proof,path)),path)
console.log(JSON.stringify({result,casts:paths.reduce((n,a)=>n+Number(a[9]),0)}))
