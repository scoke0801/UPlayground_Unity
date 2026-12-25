// 생활권 보고서의 기존 촬영 원본을 참조하고, 군중 보고서의 절·판정·링크를 확인한다.
import {readFileSync, writeFileSync, existsSync} from 'node:fs'
import assert from 'node:assert/strict'
const dir='docs/work-status/evidence/citadel/'
const read=name=>readFileSync(dir+name,'utf8')
const source=read('living.html')
let html=read('crowd.html')
if(process.argv.includes('--embed')){
  html=html.replace(/<a href="([^"]+\.jpg)"><img loading="lazy" src="\1"/g,(_,name)=>{
    const id='photo-'+name.replace('.','-')
    const start=source.indexOf('data-file="'+name+'"')
    assert(start>=0,name)
    const data=source.slice(start).match(/src="(data:image\/jpeg;base64,[^"]+)"/)[1]
    return '<a href="living.html#'+id+'"><img loading="lazy" src="'+data+'"'
  })
  writeFileSync(dir+'crowd.html',html)
}
assert.equal((html.match(/<section /g)||[]).length,40)
assert.equal((html.match(/<tr><td>/g)||[]).length,38)
for(const [,link] of html.matchAll(/(?:href|src)="(?!data:)([^"]+)"/g)){
  const [file,id]=link.split('#')
  if(file)assert(existsSync(dir+file),file)
  if(id)assert((file?read(file):html).includes('id="'+id+'"'),link)
}
console.log('40개 절, 38개 판정, 링크 확인. 그림 '+(html.match(/<img /g)||[]).length+'개')
