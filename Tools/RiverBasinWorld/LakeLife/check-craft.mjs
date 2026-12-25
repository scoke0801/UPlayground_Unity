// 호수 마을 전용 원본과 프리뷰에 이전 모델이 다시 등장하면 실패한다.
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import {resolve} from 'node:path';
import assert from 'node:assert/strict';
const read = f => readFileSync(f, 'utf8');
const base = 'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/';
const dir = base+'Authoring/LakeNext/';
const art = dir+'Workshop/';
const scene = read(base+'Preview/RiverBasin4km.unity');
const guid = name => read(art+name+'.meta').match(/^guid: (\w+)/m)[1];
const count = (s, str) => s.split(str).length-1;
const old = /TGV_(?:Wood_(?:Barrel|Crate)|Jar|Stool|Bucket)_\d+[AB]|Local_(?:Cask|Pail)_/;
assert.doesNotMatch(read('Tools/RiverBasinWorld/LakeLife/Yards.csx'),old);
const houses = readdirSync(dir).filter(f=>/^LakeHouse_(0[3-9]|1[0-3])_\d+.prefab$/.test(f));
assert.equal(houses.length,30);
const contents=houses.map(f=>read(dir+f)).join('\n');
assert.doesNotMatch(contents,old);
// 로컬 메시와 구매 프리팹은 인스턴스 이름이 바뀌어도 식별한다.
for(const id of [
    '74577c80e1d77684aa859782b39fd1c5','082eaaf165df0b7489727da318707849',
    'd118f81e891e50b4486b0ddab15f36d1','8c0950d86645f7045a28896aaafc1b59',
    '5fae904f7ec0a6b408fe06006ec4b680','fd0b7b64ec0b6e2428654e037490ca8d',
    '30ac00b6fee507e459067f6744e10d21','08667c40d7bcf2046b43561e5509e440',
    '6f0108e2caa90a543af8024a56008694','f103af06a47ad6f4d940873811f4cba6'
]){
    assert.ok(!scene.includes(id) && !contents.includes(id),id);
}
for(const name of ['Cask','Pail']) assert.ok(!existsSync(dir+name+'.asset'),name);
assert.equal(count(scene,guid('Interior_Bucket.asset')),1);
const folder='docs/work-status/evidence/river-basin-settlements/life';
for(const [,link] of read(folder+'/craft.html').matchAll(/(?:href|src)="([^"]+)"/g))
    assert.ok(existsSync(resolve(folder,link)),link);
for(const [id,n] of Object.entries({Barrel:11,Bucket:19,Crate:9,Box:19}))
    assert.equal(count(contents,guid('Interior_'+id+'.asset')),n,id);
for(const [id,n] of Object.entries({Barrel:7,Bucket:12,Jar:5,SmallJar:4,Crate:8,Box:2,Stool:8,DeckStone:12,MooringStone:1})){
    const file='LakeCraft_'+id+'.prefab';
    const model=read(art+file);
    for(let j=0;j<(id.endsWith('Stone')?2:3);j++) assert.ok(model.includes(guid(id+'_LOD'+j+'.asset')),id);
    assert.equal(count(scene,'m_SourcePrefab: {fileID: 100100000, guid: '+guid(file)),n,id);
}
for(const kind of ['TimberDeck','FishingSkiff'])for(const part of ['Trim','Wall'])
    assert.ok(scene.includes(guid('Harbor_'+kind+'_'+part+'_Wood.asset')),kind+part);
console.log('호수 마을 실내 58점 · 외부 46점 · 손질대 1점 · 돌기둥 13개 · 부두와 배 4개 메시 참조 확인');
