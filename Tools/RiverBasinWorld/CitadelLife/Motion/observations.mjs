// 기존 구매 모캡을 연결한다. 손 작업이 아닌 관찰만 저작한다. 새 에셋만 만들고 수동 편집은 보존한다.
import {readFileSync,writeFileSync,existsSync,mkdirSync} from 'node:fs'
import {randomUUID} from 'node:crypto'
import assert from 'node:assert/strict'
const source='Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld/LW_RestStand.asset'
const folder='Assets/10.Datas/NpcLife/ResidentMotions'
const read=p=>readFileSync(p,'utf8').replaceAll('\r','')
const id=()=>randomUUID().replaceAll('-','')
const template=read(source),meta=read(source+'.meta')
const clips=new Map(read('docs/work-status/npc-daily-animation/external-clips.tsv').split('\n')
  .map(row=>row.split('\t')).filter(c=>c[6]==='True').map(c=>[c[3],c]))
const scan='Dialogue_10', consider='Think_All', guard='Standing_Idle_1', review='Dialogue_32'
const folded=['Dialogue_31_Start','Dialogue_31_Idle_1','Dialogue_31_End']
const actions={
  ReadMap:[scan,consider,scan],
  Sentry:[guard,guard,review,guard],
  Survey:folded,
  CheckStock:[review,scan,review],
  CompareGoods:[consider,scan,consider],
  CoolOff:[scan,'Wipe_Forehead',review,scan],
  Host:['Dialogue_25',review,'Dialogue_25'],
  InspectRow:[scan,review,scan],
  Reflect:[review,consider,review],
  ReadLedger:['LW_ReadSurface',guard,'LW_ReadSurface'],
  CheckSetting:['LW_CheckLowTable',review,'LW_CheckLowTable']
}
if(!existsSync(folder)){
  mkdirSync(folder)
  writeFileSync(folder+'.meta','fileFormatVersion: 2\nguid: '+id()+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n',{flag:'wx'})
}
for(const [key,names] of Object.entries(actions)){
  const name='LW_'+key,path=folder+'/'+name+'.asset'
  const motions=names.map(n=>{
    const baked=n.startsWith('LW_')
    const path='Assets/07.Animations/LivingWorld/NPC/'+n+'.anim'
    const [guid,local,file]=baked?[read(path+'.meta').match(/^guid: (\w+)/m)[1],'7400000',path]:clips.get(n)
    assert(read(file+'.meta').includes('guid: '+guid),n)
    return '    - id: '+id()+'\n      motionName: '+n+'\n      motionClip: {fileID: '+local+', guid: '+guid+', type: '+(baked?2:3)+'}\n      markers: []\n      clipStartTime: -1\n      clipEndTime: -1\n      playbackSpeed: 1\n      events: []\n'
  }).join('')
  const asset=template.replaceAll('LW_RestStand',name).replace(/- id: \w+/, '- id: '+id())
    .replace(/(?<=    motions:\n)[\s\S]*?(?=    internalBlendDuration:)/,motions)
    .replace('internalBlendDuration: 0.2','internalBlendDuration: 0.38')
  if(existsSync(path)){
    const normalize=s=>s.replace(/- id: \w+/g,'- id:')
    assert(normalize(read(path))===normalize(asset),name+' 수동 변경 확인')
    continue
  }
  assert(!existsSync(path+'.meta'))
  writeFileSync(path,asset,{flag:'wx'})
  writeFileSync(path+'.meta',meta.replace(/guid: \w+/,'guid: '+id()),{flag:'wx'})
}
console.log('관찰과 휴식 시퀀스 '+Object.keys(actions).length+'종')
