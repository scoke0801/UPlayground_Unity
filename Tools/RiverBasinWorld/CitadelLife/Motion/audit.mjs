// 저장소 루트에서 node Tools/RiverBasinWorld/CitadelLife/Motion/audit.mjs [--write]
// 정적 참조 검사 전용. 씬과 원본 에셋을 쓰지 않는다.
import assert from 'node:assert/strict';
import { readFileSync, writeFileSync, readdirSync, existsSync } from 'node:fs';

const read = p => readFileSync(p, 'utf8').replaceAll('\r', '');
const source = 'Assets/03.Prefabs/LivingWorld/NPC/YeonmokRoutine.prefab';
const directory = 'Assets/10.Datas/Actor/Animation/ActorMotion/MotionSet/Npc/LivingWorld';
const rig = 'Assets/03.Prefabs/Characters/EquipmentReview/NpcVariants/Npc_Yeonmok_Model.prefab';
const scene = 'Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity';
const propPath = 'Assets/03.Prefabs/LivingWorld/Props';
const blockList = path => read(path).split(/^--- !u!/m);
const guid = path => read(path+'.meta').match(/^guid: (\w+)/m)[1];
const asset = path => ({guid:guid(path), path});
const objectId = block => block.match(/^\d+ &(-?\d+)/)[1];
const reference = (block, key) => block.match(new RegExp('^ +'+key+': \\{fileID: (-?\\d+)(?:, guid: (\\w+))?', 'm'));
const number = (block, key) => Number(block.match(new RegExp('^ +'+key+': ([\\d.e+-]+)', 'm'))[1]);
const avatar = path => reference(read(path), 'm_Avatar')[2];
const records = blockList(source);
const work = records.find(b => b.includes('_pointId: lake.repair.work\n'));
const step = records.find(b => b.includes('_steps:')).split('  - point: ').find(b=>b.startsWith('{fileID: '+objectId(work)+'}'));
const hammerTransform = records.find(b => b.startsWith('4 &'+reference(work,'_sceneProp')[1]+' stripped'));
const hammerInstance = records.find(b => b.startsWith('1001 &'+reference(hammerTransform, 'm_PrefabInstance')[1]+'\n'));
const markerTransform = records.find(b => b.startsWith('4 &') && reference(b,'m_GameObject')?.[1]===reference(work,'m_GameObject')[1]);
assert.equal(reference(hammerInstance,'m_TransformParent')[1],objectId(markerTransform));
const motion = asset(directory+'/LW_Repair_P09R3.asset');
const endMotion = asset(directory+'/LW_RepairEnd_P09R3.asset');
const alignment = asset('Assets/10.Datas/NpcLife/Profiles/RepairWorkAlignment.asset');
const prop = asset(propPath+'/LW_Hammer_P09R3.prefab');
assert.equal(reference(work,'_motion')[2],motion.guid);
assert.equal(reference(work,'_alignment')[2],alignment.guid);
assert.equal(reference(work,'_heldPropPrefab')[1],'0');
assert.equal(reference(step,'travelPropPrefab')[1],'0');
assert.equal(reference(step,'endMotion')[2],endMotion.guid);
assert.equal(reference(hammerInstance,'m_SourcePrefab')[2],prop.guid);
const hammerRoot = blockList(prop.path).find(b=>b.startsWith('4 &'+reference(hammerTransform,'m_CorrespondingSourceObject')[1]+'\n'));
const localScale = JSON.parse(hammerRoot.match(/m_LocalScale: (.*)/)[1].replace(/([xyz]):/g,'"$1":'));
assert(!hammerInstance.includes('propertyPath: m_LocalScale.'));
function pose(key,axes) {
    return Object.fromEntries([...axes].map(k=>{
        const line=hammerInstance.split('propertyPath: m_Local'+key+'.'+k+'\n')[1];
        return [k,number(line,'value')];
    }));
}
const localRotation = pose('Rotation','xyzw');
assert(Math.abs(Math.hypot(...Object.values(localRotation))-1)<1e-5);
function contact(path,take) {
    const set = read(path);
    const event = set.split('class: NpcWorkPropEvent')[1];
    assert(event && number(event,'take')===take);
    assert.equal(number(event,'startTime'),number(event,'endTime'));
    const ids = [...set.matchAll(/- rid: (\d+)/g)].map(m=>m[1]);
    assert.equal(ids.length,2);
    assert.equal(ids[0],ids[1]);
    return number(event,'startTime');
}
const takeSeconds = contact(motion.path,1), placeSeconds = contact(endMotion.path,0);
assert(number(read(alignment.path),'endTime')<takeSeconds);
const clips = ['Start','Loop','End'].map((suffix,i)=>{
    const path='Assets/07.Animations/LivingWorld/NPC/P09RepairR3/P09_LW_Repair'+suffix+'_R3.anim';
    const data=read(path);
    assert(read(i===2?endMotion.path:motion.path).includes('motionClip: {fileID: 7400000, guid: '+guid(path)+','));
    for(const binding of ['RightHand.Thumb.1 Stretched','RightHand.Index.1 Stretched','Spine Front-Back','LeftFootT.y','RightFootT.y'])
        assert(data.includes('attribute: '+binding+'\n'),path+' '+binding);
    const duration=number(data,'m_StopTime'), fps=number(data,'m_SampleRate');
    assert.equal(number(data,'m_LoopTime'),Number(i===1));
    const contactTime=[takeSeconds,null,placeSeconds][i];
    if(contactTime!==null) assert(contactTime>0 && contactTime<duration);
    return {...asset(path),fps,duration,contactFrame:contactTime===null?null:contactTime*fps};
});
const recipe = {source,avatarGuid:avatar(rig),motion,endMotion,alignment,prop,
    localPosition:pose('Position','xyz'),localRotation,localScale,takeSeconds,placeSeconds,clips};
const sets = new Map(readdirSync(directory).filter(f=>f.endsWith('.asset')).map(f=>[guid(directory+'/'+f),f.slice(0,-6)]));
for (const file of readdirSync(directory+'/..').filter(f=>f.endsWith('.asset')))
    sets.set(guid(directory+'/../'+file),file.slice(0,-6));
// 양팔을 벌린 이전 휴식 자세가 대기나 물건 전달 도중 다시 섞이지 않게 한다.
const observations='Assets/10.Datas/NpcLife/ResidentMotions';
for(const file of readdirSync(observations).filter(f=>f.endsWith('.asset')))
    sets.set(guid(observations+'/'+file),file.slice(0,-6));
for(const dir of [directory,directory+'/..',observations,'Assets/10.Datas/Actor/WorldResidents/r01/Motions','Assets/10.Datas/Actor/ScenarioResidents'].filter(existsSync)){
    for(const file of readdirSync(dir).filter(f=>f.endsWith('.asset')))
        assert(!/3e54198e3d23a4a4d9869928cc3a55b1|e393bea72a6c9dd40b43977be1bb7ccf|0f69fd4f4ad106447896fb775199ed37|e92dfdac39279ec4d80e5b34b052507f/.test(read(dir+'/'+file)),file+' 이전 휴식 자세');
}
const props = new Map(readdirSync(propPath).filter(f=>f.endsWith('.prefab')).map(f=>[guid(propPath+'/'+f),f.slice(0,-7)]));
// 합본 건물에서 시각 메시만 바꾼다. 프리팹과 소품이 분리 배포된 경우를 검출한다.
const desk='Assets/Art/CitadelDeskUpgrade/';
for(const file of ['Desk.mat','Desk.png','MarketArcade.fbx','WatchGarden.fbx'])
    assert(existsSync(desk+file) && existsSync(desk+file+'.meta'),file+' 원본 및 메타 확인');
assert(read(desk+'Desk.mat').includes(guid(desk+'Desk.png')));
for(const key of ['WatchGarden','MarketArcade']){
    const prefab=blockList('Assets/Art/CitadelDistricts/Citadel'+key+'.prefab');
    for(const lod of [0,1]){
        const obj=prefab.find(b=>b.includes('  m_Name: VIS_'+key+'_LOD'+lod+'\n'));
        assert(obj,key+' 시각 메시 누락');
        const parts=prefab.filter(b=>reference(b,'m_GameObject')?.[1]===objectId(obj));
        const filter=parts.find(b=>b.startsWith('33 &'));
        const renderer=parts.find(b=>b.startsWith('23 &'));
        assert.equal(reference(filter,'m_Mesh')[2],guid(desk+key+'.fbx'));
        const slots=[...renderer.matchAll(/- \{fileID: 2100000, guid: (\w+)/g)].map(m=>m[1]);
        assert.deepEqual(slots,[guid('Assets/Art/CitadelSupply/Supply.mat'),guid(desk+'Desk.mat')]);
    }
}
for(const [motion,clip] of [['ReadLedger','ReadSurface'],['CheckSetting','CheckLowTable']]){
    const path='Assets/07.Animations/LivingWorld/NPC/LW_'+clip+'.anim';
    assert(existsSync(path) && read(observations+'/LW_'+motion+'.asset').includes(guid(path)),clip);
}
const sceneBlocks = blockList(scene).filter(b=>b.startsWith('114 &'));
const actors = new Map(sceneBlocks.map(b=>[objectId(b),b]));
const steps = new Map();
for(const routine of sceneBlocks.filter(b=>b.includes('LivingWorld.NpcRoutine\n'))) {
    for(const m of routine.matchAll(/^  (?:- |  )point: \{fileID: (\d+)\}\n([\s\S]*?)(?=^  (?:-|_|  point:)|(?![\s\S]))/gm)) {
        steps.set(m[1],{actor:actors.get(reference(routine,'_actor')[1]),step:m[2]});
    }
}
const workpoints = [];
for(const b of sceneBlocks.filter(b=>b.includes('LivingWorld.NpcWorkPoint\n'))) {
    const point = b.match(/_pointId: (.*)/)[1];
    if(!/^(rb_supply_|rb_district_|lake_)/.test(point)) continue;
    const {actor,step:record} = steps.get(objectId(b))??{};
    const name=sets.get(reference(b,'_motion')?.[2]);
    const end=sets.get(reference(record??'','endMotion')?.[2]);
    if(record) assert(record.includes('seconds:'),point+'의 시간 설정 확인 필요');
    const held=props.get(reference(b,'_heldPropPrefab')?.[2]);
    const sceneId=reference(b,'_sceneProp')?.[1]??'0';
    if(point.startsWith('rb_'))assert(![name,end].some(x=>x?.includes('Repair')&&x.includes('P09R3')),point+' 폐기한 수선 자세');
    const isRepair=name==='LW_TimberRepair';
    if(point==='rb_district_CourtHomes_1') assert.equal(name,'LW_CheckSetting');
    if(point==='rb_district_TeaGarden_0') assert.equal(name,'LW_ReadLedger');
    if(point==='rb_district_WatchGarden_0') assert.equal(name,'LW_ReadMap');
    const needsProp=['LW_Repair','LW_Repair_P09Contact','LW_ToolPrepare','LW_MealPrep','LW_CargoRope','LW_CarryWalk','LW_CarryIdle',
        'LW_CargoInspect','LW_CargoInspect_MorganCart','LW_SeedSort','LW_MedicinePack','LW_DeparturePack',
        'LW_MealServe','LW_MealServe_Calm','LW_CareVisit','LW_CareVisit_Calm'].includes(name);
    if(point.startsWith('rb_') && !isRepair){
        assert(!end,point+' 종료 동작 확인');
        assert(!needsProp || sceneId!=='0',point+' 실물 없는 손 작업');
    }
    const issue=!record?'일과 연결 확인 필요':!name?'모션 참조 확인 필요':
        isRepair && (sceneId==='0'||end!=='LW_TimberEnd'||reference(b,'_alignment')?.[2]!==alignment.guid||held)?'수선 접촉 연결 미완료':
        needsProp && sceneId==='0' && !held?'손 소품·작업 대상 미연결':
        held?'즉시 생성 소품, 인계 확인 필요':'정적 참조만 확인';
    if(point==='rb_district_WorkShed_0'){
        assert.equal(isRepair,true);
        const beginPath=directory+'/'+name+'.asset', finishPath=directory+'/'+end+'.asset';
        assert.equal(contact(beginPath,1),.8);
        assert.equal(contact(finishPath,0),1.2);
        for(const [path,keys] of [[beginPath,['Reach','DoubleTap']],[finishPath,['Release']]]){
            const expected=keys.map(key=>guid('Assets/07.Animations/LivingWorld/NPC/LW_Timber'+key+'.anim'));
            assert.deepEqual([...read(path).matchAll(/motionClip: \{fileID: 7400000, guid: (\w+)/g)].map(m=>m[1]),expected);
            for(const key of keys){
                const data=read('Assets/07.Animations/LivingWorld/NPC/LW_Timber'+key+'.anim');
                const wrist=data.split('attribute: Right Hand In-Out\n');
                assert(wrist.length>1,key+' 오른손 편위 누락');
                const keys=[...wrist[0].split('m_Curve:').at(-1).matchAll(/^ +value: (.+)$/gm)].map(m=>Number(m[1]));
                assert.equal(keys.length,61,key+' 손목 곡선 프레임');
                assert(keys.every(v=>Math.abs(v)<.67),key+' 과도한 손목 편위');
                for(const flag of ['m_KeepOriginalPositionXZ','m_LoopBlendPositionXZ'])assert.equal(number(data,flag),1,key+' 수평 변위 누락');
            }
        }
        assert.notEqual(sceneId,'0');
        assert.equal(issue,'정적 참조만 확인');
        assert.equal((record.match(/^    - \{fileID:/gm)??[]).length,2,'수선대 측면 경유점');
        const target='Assets/03.Prefabs/Characters/GeneratedNpcAppearances/Npc/NPC_Gen_S02_F_08/NPC_Gen_S02_F_08.prefab';
        assert.equal(reference(actor,'m_CorrespondingSourceObject')[2],guid(target));
        assert.equal(avatar(target),recipe.avatarGuid);
    }
    workpoints.push([point,name,end,held,sceneId,issue]);
}
assert(workpoints.length>0);
assert.equal(new Set(workpoints.map(p=>p[0])).size,workpoints.length);
const output = (file,data) => {
    const url=new URL(file,import.meta.url);
    if(process.argv.includes('--write')) writeFileSync(url,data);
    else assert.equal(read(url),data,file+'의 원본 변경을 검토하세요.');
};
output('repair.json',JSON.stringify(recipe,null,2)+'\n');
// Humanoid 근육값과 루트 곡선은 화면상의 손과 발 위치를 보증하지 않는다.
const curves = clips.map(({path,fps,duration})=>{
    const records = read(path).split('  m_PPtrCurves:')[0].split('  - serializedVersion: 2').slice(1);
    return new Map(records.map(block=>{
        const key=block.match(/attribute: (.*)/)[1];
        const values=[...block.matchAll(/time: ([\d.e+-]+)\n +value: ([\d.e+-]+)/g)]
            .map(([,time,value],i)=>{
                assert(Math.abs(Number(time)*fps-i)<0.0001,key);
                assert(Number.isFinite(Number(value)),key);
                return Number(value);
            });
        assert.equal(values.length,duration*fps+1,key);
        return [key,values];
    }));
});
const channels=[...curves[0].keys()];
const gaps=[[0,1],[1,1],[1,2]].map(([a,b])=>{
    const maxGap=Math.max(...channels.map(key=>Math.abs(curves[a].get(key).at(-1)-curves[b].get(key)[0])));
    assert(maxGap<0.00001,'수선 곡선 경계 불일치 '+maxGap);
    return maxGap.toFixed(7);
});
const chart=[
    ['루트 높이','RootT.y'],['허리 굽힘','Spine Front-Back'],['오른팔 높이','Right Arm Down-Up'],
    ['오른쪽 팔꿈치','Right Forearm Stretch'],['오른손 검지','RightHand.Index.1 Stretched']
].map(([label,key],i)=>{
    const values=curves.flatMap((c,j)=>c.get(key).slice(j?1:0));
    const lo=Math.min(...values),hi=Math.max(...values);
    const line=values.map((v,j)=>(170+j*5)+','+(135+105*i-68*(v-lo)/(hi-lo||1)).toFixed(2)).join(' ');
    return '<text x="14" y="'+(96+i*105)+'">'+label+'</text><text x="14" y="'+(121+i*105)+'" class="range">'+lo.toFixed(3)+' ~ '+hi.toFixed(3)+'</text><polyline points="'+line+'"/>';
}).join('\n');
output('repair.svg','<svg xmlns="http://www.w3.org/2000/svg" width="1100" height="670" viewBox="0 0 1100 670">\n'+
    '<style>text{font:16px sans-serif;fill:#223e43}.range{font-size:13px}polyline{fill:none;stroke:#11655f;stroke-width:2}</style>'+
    '<rect width="1100" height="670" fill="#fcfaf3"/><rect x="470" y="50" width="300" height="528" fill="#e1edeb"/>'+
    '<text x="14" y="30">P09 수선 R3</text><text x="170" y="30">시작 · 2초</text><text x="470" y="30">반복 1회 · 2초</text><text x="770" y="30">종료 · 2초</text>'+
    '<path d="M290 50V578 M950 50V578" stroke="#ad4b18" stroke-width="2" stroke-dasharray="4 4"/>'+chart+
    '<text x="290" y="600" text-anchor="middle">집기 · 시작 24프레임</text><text x="950" y="600" text-anchor="middle">놓기 · 종료 36프레임</text>'+
    '<text x="14" y="632">원본 곡선 '+channels.length+'개 · 시작→반복, 반복→반복, 반복→종료 경계의 최대 성분 차이 '+gaps.join(' / ')+'</text>'+
    '<text x="14" y="655" class="range">클립의 정규화된 값이며 행별 축이 다릅니다. 실제 작업 종료는 반복 중간에도 발생할 수 있습니다. 손 접촉과 체중 이동은 플레이 영상에서 확인해야 합니다.</text></svg>\n');
output('points.tsv','작업점\t작업\t종료\t손 소품\t현장 소품 ID\t정적 검사\n'+workpoints.sort().map(row=>row.join('\t')).join('\n')+'\n');
// 기존 분류에는 전투와 동물 동작도 섞여 있어 동작명과 Humanoid 여부를 같이 확인한다.
const external=read('docs/work-status/npc-daily-animation/external-clips.tsv').trim().split('\n')
    .slice(1).map(row=>row.split('\t')).filter(c=>c[6]==='True' && !c[3].startsWith('__preview__'));
const farm='Assets/ExternalAssets/Environment/PolyartStudio/FarmLand/PolyartStudio/Farmlands/Prefabs/Props/';
const options=[
    ['대장간',/^Blacksmith_Stand_(Start_1|Heat_1|Play_1|End_1)$/,farm+'FarmTools/PF_Farm_Hammer_01.prefab','가열 집게 별도 필요, 모루 높이와 망치 궤적 확인'],
    ['요리',/^Cooking_(Start|Play_1|Play_2|End)$/,propPath+'/LW_Spoon.prefab','솥 및 국자 접촉, 반죽 전용 동작 아님'],
    ['음료',/^Drinking_Stand_(Start|Play_1|End)$/,farm+'Interior/Kitchen/PF_Farm_cup_01.prefab','컵 손잡이와 입술 접촉'],
    ['밭일',/^Human[FM]@FarmingWithPlow01_R - (Begin|Loop|Stop)$/,farm+'FarmTools/PF_Farm_Hoe_01.prefab','손잡이 길이와 지면 접촉'],
    ['채굴',/^Human[FM]@MiningOneHand01_R - Ground$/,farm+'FarmTools/PF_Farm_Pickaxe_01.prefab','한손 작업에 맞는 무게와 크기 확인'],
    ['물건 집기',/^(A_Lift_Light_PickUp_0cm_02_R|A_ItemPickup_fromIdle_RH_100cm)$/,null,'바닥과 작업대 구분, 양손 중량물에 적용 금지'],
    ['바닥 휴식',/^Floor_(Sit_Down_1|Sit_Idle_1|Stand_Up_1)$/,null,'골반 높이와 양발 및 의상 확인'],
    ['의자',/^Chair_Sit_Idle_10(_Stand_Up)?$/,null,'착석 진입 별도 필요, 좌판 높이와 의상 확인'],
    ['상점 응대',/^Counter_(Start_1|Idle_1|End_1)$/,null,'판매대 높이와 손 접촉 확인'],
    ['대화',/^Dialogue_31_(Start|Idle_1|End)$/,null,'발화자와 청자 구분, 대화 상대 방향 확인'],
    ['위험',/^Cower_(Start|Idle|End)$/,null,'대피 전환 시점과 경로 확인'],
    ['인사',/^Waving_Hello$/,null,'시선과 양팔 점유 여부 확인'],
];
const candidates=['행동\t원본 클립\t길이(초)\tFPS\t루프\t원본 GUID\tLocal ID(기존 조사)\t원본 경로\t소품 후보 GUID\t소품 후보 경로\t미검증 항목'];
for(const [label,pattern,propFile,notes] of options){
    const found=external.filter(c=>pattern.test(c[3])).sort((a,b)=>a[3].localeCompare(b[3],'en'));
    assert(found.length>0,label);
    if(propFile) assert(existsSync(propFile));
    for(const [id,localId,path,name,length,fps,,loop] of found){
        assert(existsSync(path),path);
        assert.equal(guid(path),id);
        candidates.push([label,name,length,fps,loop,id,localId,path,propFile?guid(propFile):'',propFile,notes].join('\t'));
    }
}
output('candidates.tsv',candidates.join('\n')+'\n');
console.log('구매 동작 후보 경로·GUID 확인',candidates.length-1);
for(const prefix of ['rb_','lake_']){
    const group=workpoints.filter(row=>row[0].startsWith(prefix));
    console.log(prefix,group.length,group.reduce((n,row)=>{n[row[5]]=(n[row[5]]??0)+1;return n;},{}));
}
if(process.argv.includes('--strict')) {
    const unresolved = workpoints.filter(p=>p[5]!=='정적 참조만 확인');
    assert.equal(unresolved.length,0,unresolved.map(p=>p[0]+' '+p[5]).join('\n'));
}
