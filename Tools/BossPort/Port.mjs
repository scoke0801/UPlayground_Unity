// 원본 기술 ID와 AI 수치, 단발 견제의 실제 판정 도형을 가져온다. WebGame 파일에는 쓰지 않는다.
import fs from 'node:fs';
import {BOSS_TRIALS} from '../../WebGame/src/data/bossTrials.js';
import {KNIGHT} from '../../WebGame/src/data/foes.js';
import {regalia} from '../../WebGame/src/data/knightField.js';
const root='Assets/10.Datas/';
const dest='output/BossPort';
fs.mkdirSync(dest,{recursive:true});
const roster={
 golem:['Golem','바위손','DataBase/Golem_Normal','f8b851',.34,.95, '1011020312101'],
 warden:['ForestWarden','숲의 수호자','Boss/ForestWarden/ActorDef_ForestWarden','80fc6d',.34,.95,'042666062020'],
 brute:['LavaBrute','용암 뿔마수','DataBase/LavaBrute','ff693b',0,.18,'101010110011'],
 sakura:['SakuraDragon','천룡 만앵','DataBase/SakuraDragon','fc8ece',1.05,1.83,'0123345441210'],
 griffin:['Griffin','바람갈기','Boss/Griffin/ActorDef_GriffinBoss','81e6fa',.38,.57,'01423546522540'],
 dryad:['Dryad','만개한 드라이어드','Boss/Dryad/ActorDef_BossDryad','ff80bb',.65,1.35,'023122453210'],
 queen:['SpiderQueen','거미여왕','DataBase/SpiderQueen_1','bd75ed',0,1.21,'054325105134'],
 fire:['Usurper','화염룡 우서퍼','Boss/Usurper/ActorDef_BossUsurper','ff782d',0,.65,'2115420135321'],
 soul:['SoulEater','식혼룡 소울이터','Boss/SoulEater/ActorDef_BossSoulEater','ca62ed',0,.65,'5045320231540'],
 storm:['TerrorBringer','뇌광룡 테러브링어','Boss/TerrorBringer/ActorDef_BossTerrorBringer','72bbff',0,.65,'5324353211453'],
 knight:['DarkKnight','흑기사 바르덴','Boss/DarkKnight/ActorDef_BossDarkKnight','bc80ff',0,.62,'0202120120001']
};
const multi=(n,f)=>Array.from({length:n},(_,i)=>f(i));
const zone=(shape,radius,warn,start=0,anchor=0,side=0,forward=0,yaw=0,length=0,angle=0,inner=0,dmg=960,height=3)=>({shape,radius,warn,start,anchor,side,forward,yaw,length,angle,inner,dmg,height});
const disk=(r,w,t=0,a=1,x=0,z=0,d=960)=>zone(0,r,w,t,a,x,z,0,0,0,0,d);
const ring=(i,r,w,t=0,a=0)=>zone(1,r,w,t,a,0,0,0,0,0,i);
const line=(width,len,w,t=0,yaw=0,x=0,z=0,a=0)=>zone(2,width/2,w,t,a,x,z,yaw,len);
const fan=(angle,r,w,t=0,y=0)=>zone(3,r,w,t,0,0,0,y,0,angle);
const spokes=(n,w,t=0,a=0,spread=36,len=15)=>multi(n,i=>line(1.65,len,w,t,(i-(n-1)/2)*spread,0,0,a));
const rain=(n,w,dt)=>multi(n,i=>disk(2.55,w,i*dt));
const pulse=(n,w,dt)=>multi(n,i=>({...ring(i*3,i*3+3.2,w,i*dt),height:.55}));
function breath(src){
 const {jet,element}=src;
 const fields=[{...line(2*jet.width,jet.range,1.4,0,0,0,0,7),dmg:jet.dmg+element.bonus}];
 return {fields,rule:rules.indexOf('Breath'),limit:4.6,required:1.4,count:4,opening:2.6,realStun:true,clip:2,
    jet:{upper:src.mouth[0],lower:src.mouth[1],skull:'Head',retreatAt:5.4,retreatTo:7.8,hopStart:.18,hopTime:.6,hopHeight:1.1,start:jet.start,angles:jet.angles,bias:jet.bias||0,track:jet.track||0,cooldown:.78,
        element:{...element,damage:element.damage*.025}}};
}
const split=(r,w)=>[-1,1].map(k=>line(3.1,17,w,0,0,k*r));
const rules='Avoid Weight Pillar Snap Still Passage FlankStrike Interrupt Shelter Return Trap Lure Breath Collect Cross Dodge Jump Vacate Intercept Recall Volley Muster Shift Bounce Coal Pollen Fuse Mirror Relay Absorb Thunder'.split(' ');
const written={};
function put(id, fields,rule='Avoid',spec={}) {
 if(!rules.includes(rule))throw Error(rule);
 written[id]={rule:rules.indexOf(rule),fields,...spec};
}
put('counterweight',[disk(6.4,1.12,0,2,0,0,1580)],'Weight',{radius:1.95,height:.12,required:.8,decay:2,offset:4.3,limit:3.4,returnTime:35/60,launchHeight:1.2,arcRise:4,arcFall:3.1,opening:3.2,flinch:.42,recovery:.84,clip:1,style:2});
put('castStone',[disk(2.7,1.4,1.24,1,0,0,1100),{...line(4.6,26,.95,1.28),height:2,dmg:1350}],'Pillar',{radius:2.02,speed:14,reach:26,acceleration:6.3216,opening:3.5,wallStun:2,recovery:1,realStun:true,clip:1,style:2});
put('quake',pulse(5,1.12,.53),'Avoid',{opening:2.2,clip:3});
put('rockfall',rain(5,1.16,.83),'Avoid',{opening:2});
put('hookL',[fan(125,7,1.18,-0,-24)],'Avoid',{opening:1.3,clip:0});
put('combo',[fan(108,6.8,.9),fan(114,6.8,.7,1,28),disk(5,1,1.85,0)],'Avoid',{clip:0});
put('stomp',[{...disk(5.6,1.2,0,0),height:.65}],'Jump',{clip:2,height:.42});
put('faultShift',[0,1,-1].flatMap((safe,i)=>[-2,-1,0,1,2].filter(k=>k!==safe).map(k=>line(3.65,19,[1.4,1.18,1.84][i],[0,1.4,2.58][i],0,k*3.65,-9.5,4))),'Shift',{offset:3.65,opening:2.3});
put('bankShot',[line(2.7,16,1.3,0,30),line(2.7,15,.91,1.3)],'Bounce');
put('swipeL',[fan(156,8,1.1,0,-20)]);
put('eruption',rain(3,1.15,1.12),'Avoid',{clip:4});
put('grandBlast',[disk(9,2.3,0,0,0,0,1540)],'Avoid',{clip:5,opening:2.4,maxHp:.7});
put('regrowth',[disk(17,6.7,0,0)],'Passage',{limit:6.7,required:120,radius:1.85,opening:4,realStun:true,exposure:1.3,heal:.2,maxHp:.4,clip:6});
put('tendril',[disk(11,2.85,0,0,0,0,1420)],'Snap',{offset:4.8,reach:11,opening:2.9,clip:6});
put('listen',spokes(4,1.16,2.7,4,90),'Still',{required:1,radius:.18,opening:2.6,clip:6});
put('timber',[line(3.8,17,1.7),{...line(10,17,.7,1.7),height:.45}]);
put('seedPods',[-1,0,1].map(i=>disk(2,1.3,(i+1)*.45,4,3*i,1)));
put('swipe',[fan(152,4.5,.82)]);
put('horns',[fan(133,6.1,1.1),fan(150,6.6,1.1,2.9)],'FlankStrike',{count:2,required:1.8,limit:5.8,realStun:true,opening:3,clip:0});
put('vent',[disk(7,1.73,0,0),ring(7,13,.86,1.73)],'Avoid',{maxHp:.35});
put('bellows',[disk(10,2.6,0,0)],'Still',{required:1.55,radius:12});
put('backdraft',[fan(300,10,2.15)],'FlankStrike',{count:1,opening:3});
put('castingMold',[disk(3,1.55,0,0),ring(6,14,1.55),ring(3,14,1.18,1.61)],'Avoid',{opening:2.7});
put('coalTrain',[line(3.25,14.5,1.27),...[-1,1].map(k=>line(7.05,14.5,1.58,1.27,0,k*5.25))],'Coal',{radius:1.65,opening:2.95,recovery:1});
put('cinderSkip',multi(4,i=>disk(2,.96,i*.38,0,i%2?1.4:-1.4,2.4+i*2)));
put('forgeClamp',[...split(2.1,.98),line(2.7,9,.64,1.03)]);
put('bite',[fan(68,5.8,.81)]);
put('claw',[fan(116,6,.88,0,21)]);
put('tail',[ring(1.9,7,1.18)]);
put('petals',multi(7,i=>disk(1.85,1.5,i*.24,1,Math.cos(i*2.4)*2.3,Math.sin(i*2.4)*2.3)));
put('sky',[disk(4.8,2.6),ring(4.8,12,.84,2.6,4)],'Avoid',{opening:3,clip:5});
put('twinBloom',[disk(36,5,0,0,0,0,1680)],'Shelter',{count:3,radius:2,offset:4.6,maxHp:.4,opening:4,clip:5});
put('silkRoad',[disk(28,3.5,0,0)],'Collect',{required:2.3,offset:5.1,radius:2,opening:3,clip:4});
put('moonWheel',multi(6,i=>fan(69,11,1,i*.44,60*i-120)));
put('dew',[disk(2.1,1.22),ring(2.2,5.5,.78,1.23,4)]);
put('peck',[fan(44,6.5,.72)]);
put('feathers',spokes(7,1.13,0,0,14));
put('wing',[fan(204,6.2,1.14,0,-45)]);
put('dive',[line(4.3,19,.96,1.6),disk(4.2,1,2.6,4)],'Lure',{offset:2,radius:1.6,required:1.55,opening:3.4});
put('squall',spokes(5,1.35,0,0,24));
put('vortex',[disk(5,2.8,0,0)],'Avoid',{pullSpeed:4.2});
put('galeRush',[line(3.6,19,1.24),...spokes(2,.86,1.24,4,84)]);
put('windbreak',[disk(27,3.2,0,0)],'Shelter',{offset:1.8,radius:1.85,opening:2.75});
put('falconEye',[line(5.3,20,1.08,1.7)],'Cross',{offset:2.3});
put('quillReturn',[...spokes(3,1.1),...multi(3,i=>line(1.8,15,1,1.3,180+(i-1)*29,(i-1)*7,14))]);
put('SweepL',[fan(180,4.7,1,0,-23)]);
put('beam',[line(2.45,18,1.34)]);
put('flower',[ring(1.6,5.4,1.58,0,1)]);
put('thornFan',spokes(7,1.27,0,0,21,13));
put('retreat',[-1,1].map(i=>line(2.5,16,1.55,0,-i*34,i*4.6)));
put('floralChain',rain(3,1.13,1.05),'Return',{limit:5.23,required:2,radius:1.95,opening:2.8});
put('flowerClock',multi(8,i=>line(2,12,1.15,.32*i,45*i,0,0,4)));
put('fullBloom',[disk(26,4.65,0,0)],'Pollen',{radius:1.8,opening:3,realStun:true});
put('dandelion',multi(6,i=>disk(1.62,1.16,.31*i,4,(i%3-1)*2.7,2.8-i)));
put('roseThorns',[line(1.4,10,1.52,0,90,-5,-3,4),line(1.4,10,1.52,0,30,-5,-3,4),line(1.4,10,1.52,0,-30,5,-3,4),disk(4.5,.95,1.52,4)]);
put('forelegs',[fan(72,6,.74,0,-25),fan(72,6,.65,.77,25)]);
put('silkVolley',spokes(3,1.1,0,0,28));
put('pincer',[line(2.75,15,1.56,0,90,-7.5,0,4),line(3,14,1.05,1.3)]);
put('silkRush',[line(4.2,20,1,1.95),fan(210,7,.9,3),disk(2.12,1.03,.54,1)],'Trap',{required:1.89,offset:2.6,radius:1.6,opening:3.4,realStun:true });
put('nestLeap',[disk(4.7,1.78),disk(3,1.1,1.78,0)]);
put('webRing',[ring(2.3,9,1.3),disk(2.9,.89,1.31,0)]);
put('venomFan',multi(4,i=>fan(39,13,.83,i*.38,i*39-55)));
put('silkReel',[fan(78,6,1.66)],'Avoid',{pullSpeed:5.2});
put('hatchlingEgg',[disk(2.7,1.96,0,4),...multi(4,i=>line(1.85,11,.92,1.93,i*90,0,0,4))]);

put('sakura.breath',[{...line(6.84,19,1.62,0,0,0,0,7),dmg:620}],'Breath',{limit:3.92,required:1.62,count:4,realStun:true,opening:1.6,recovery:1.6,clip:2,jet:{start:1.9,angles:[0],cooldown:.16,sweep:.72,upper:'head',lower:'jaw',skull:'neck_03'}});
 // 세 용은 너비, 사거리, 줄기의 수, 추적 속도와 지속 효과를 웹 원본에서 읽는다.
put('gore',[line(5.6,17,1.65),...multi(5,i=>disk(2,.96,1.63+.16*i,0,0,2.8*i))]);
put('plunge',[disk(4.8,2.05),{...ring(4.8,10,.83,2,4),height:.58}],'Avoid',{opening:3});
put('furnace',[ring(4,19,2),disk(4.6,1.37,2,0)],'Interrupt',{count:3,maxHp:.35});
put('fuse',multi(4,i=>({...disk(1.85,i===0?.93:.55,i===0?2.08:3.01+(i-1)*.55,1,0,0,705),height:.55})),'Fuse',{opening:2.55,required:.52,radius:.76});
put('fireBrand',[disk(6.5,1.24,3.25,2,0,0,1330),disk(3.2,1.24,3.25,2,0,0,810)],'Dodge',{radius:4.4,offset:0,opening:3.15,returnTime:1.7,recovery:.73});
put('wildfire',multi(4,i=>line(2.1,17,1,.47*i,0,-4+i*2.25)));
put('bell',[{...ring(1.15,7,1.06),height:.66},disk(2.6,.71,1.22,0)]);
put('kilnDoor',[...split(3.85,1.02),...[-1,1].map(i=>line(3.4,16,.8,1,0,i*1.7))]);
put('feast',[fan(83,7.8,2.15)],'Avoid',{pullSpeed:4.85});
put('devour',[disk(6,3.8,0,0,0,0,1890)],'Absorb',{required:370,radius:1.2,returnTime:2.4,heal:.08,realStun:true,opening:4});
put('lookingGlass',[disk(4.2,1.23,2.91,1,0,0,1330),disk(2.04,1.23,2.91,1,0,0,810),disk(2.04,1.23,2.91,5,0,0,810)],'Mirror',{offset:6,opening:2.8,recovery:.86});
put('toll',[ring(1.4,13,1.86),disk(10,1.85,1.93,0)],'Interrupt',{count:2,required:1.85,opening:3.15});
put('mourner',multi(4,i=>line(2.3,14,1.24,.55*i,90,-7,i*2.1-3,4)));
put('wake',[disk(2,1.21),disk(3.38,1.23,1.22,4)]);
put('soulPrice',[disk(3.5,1.5,0,0),ring(3.5,9,.93,1.56)]);
put('conduct',multi(5,i=>({...line(2.3,21,.95,i*.39,0,i*2.3-4.6),height:.52})));
put('thunderWaves',[disk(3.5,1.55,0,0),disk(5.4,1.25,1.55,0),disk(7.5,1.25,2.8,0),disk(7,2.9,6.05,0,0,0,2130)],'Thunder',{reach:4.8,required:410,decay:.25,realStun:true,opening:4});
put('relay',[-1,1].map(k=>disk(4.5,1.08,4.6,4,k*3.5,k<0?2:4)),'Relay',{radius:1.65,count:2,opening:3,recovery:.9});
put('stormGrid',multi(18,i=>disk(2,1.38,(Math.floor(i/9)+(i%2))%2*1.39,4,(i%3-1)*3.4,(Math.floor(i/3)%3-1)*3.4)));
put('shortCircuit',[line(2.55,17,1.01,0,90,-8.5,0,4),line(2.3,18,.82,1.07,0,0,-9,4)]);
put('sparkCross',[line(2.44,18,1.06,0,45,-6,-6,4),line(2.44,18,.68,.78,-45,6,-6,4)]);
put('lightningRod',[disk(1.65,.91),disk(1.91,.8,1.09,4),disk(2.15,.74,1.95)]);
put('skewer',[line(1.85,9,1.15)],'Avoid',{commit:.48,first:true,launchHeight:1.25});
put('rift',[line(2.75,16,1.33),...split(3.15,1.75)]);
put('knight.plunge',[disk(3.95,1.38,.35)],'Avoid',{launchHeight:5});
put('crown',multi(6,i=>line(1.25,12,1.46,.18*i,60*i,0,0,4)),'Avoid',{radius:1.4,offset:1,launchHeight:4.6,opening:1.95});
put('eclipse',[ring(2,12,1.81),disk(4,.9,1.86,0)],'Avoid',{radius:1.3,opening:2.05,priority:90});
put('volley',multi(6,i=>line(1.34,16,1.26,i*.44,0,(i%2?1:-1)*(1+i/2*.18),.32)),'Volley',{commit:.54,launchHeight:1.58,opening:.64});
put('sweep',[fan(143,2.5,.79)],'Avoid',{clip:0});
put('upper',[fan(70,2.55,.89)],'Avoid',{clip:1});
put('judge',[disk(4.4,1.23,0,0,0,1.45)],'Avoid',{clip:2,opening:1.6,major:true});
put('palm',[fan(102,2.35,.65)],'Avoid',{pressureHits:3,priority:100,opening:1.6,within:2.35});
put('dash',[fan(98,6,1.16)],'Avoid',{beyond:3.55,within:6,after:'skewer'});
put('blast',[disk(3.25,1.38,0,0,0,1.25)],'Avoid',{beyond:4,within:7,major:true,opening:1.75});
put('fury',[fan(102,2.5,.8),fan(165,2.8,.51,.8),fan(160,2.8,.76,1.31)],'Avoid',{major:true,opening:1.65,maxHp:.6});
const arc=[0,4,1,3,2].map((p,i)=>{
 const a=(57+61.5*p)*Math.PI/180;
 return disk(1.38,[1.10,1.10,1.58,1.58,2.06][i],0,4,3.7*Math.sin(a),-3.7*Math.cos(a),640);
});
put('swordField',[...arc,disk(1.95,.70,2.35,1,0,0,1080)],'Recall',
 {radius:regalia.pickup,required:regalia.active,returnTime:regalia.carried,flinch:.15,exposure:regalia.stagger,opening:.9,recovery:.9,clip:2});
for(const wave of regalia.interceptions){
 const {lock,overlap,hp,count}=wave;
 const gap=lock+.84-overlap,clench=.65;
 const rays=multi(count,k=>({...line(1.16,18,.84,clench+k*gap+lock),dmg:920}));
 const bombs=multi(count,k=>({...disk(2.6,.85,clench+k*gap+lock+.84,0,0,0,850),height:.55}));
 put('intercept'+count,[...rays,...bombs],'Intercept',{count,required:lock,once:true,maxHp:hp,opening:.55,recovery:.55,
  commit:clench,speed:0,reach:0,radius:.49,offset:5,coreStart:{x:2.25,y:3.6},coreEnd:{x:1.45,y:1.45},clip:2});
}
put('muster',[disk(1,.75,0,0,0,0,0),disk(1,.68,.75,0,0,0,0),disk(1,.70,1.43,0,0,0,0)],'Muster',{reach:0,offset:0,count:2,speed:0,clip:2,recovery:.14});
for(let key of ['dive','silkRush'])Object.assign(written[key],{speed:16,offset:3.4,reach:13,realStun:true,returnTime:1.15,limit:5.2});
Object.assign(written.twinBloom,{recovery:3,speed:11,returnTime:1.4});
Object.assign(written.silkRoad,{radius:2.4,offset:3.6,reach:10.5});
Object.assign(written.listen,{radius:.18,required:1,offset:1.7});

// 조건부 전환은 가중치 추첨과 분리한다. 원본의 spent는 체력선을 통과한 횟수다.
const turn={
 regrowth:{priority:80},vent:{maxHp:1,heatRequired:2,priority:90},
 twinBloom:{priority:80},furnace:{priority:80},devour:{priority:80},thunderWaves:{priority:80},
 vortex:{stage:1},galeRush:{stage:2},thornFan:{beyond:3.4},retreat:{within:4.5},
 floralChain:{stage:1,priority:60},flowerClock:{stage:1},fullBloom:{stage:2,priority:80},
 silkRush:{stage:1,brood:1,priority:65},nestLeap:{brood:-1,priority:75},
 backdraft:{rearSpace:3},volley:{need:2,beyond:4},swordField:{need:6,priority:85},
 intercept2:{priority:99},intercept3:{priority:98},muster:{misses:2,priority:80},
 horns:{maxHp:1,first:true},dive:{first:true},breath:{first:true},eruption:{first:true},
};
const follow={gore:'breath',feast:'breath',conduct:'breath',squall:'dive',silkVolley:'forelegs',pincer:'silkVolley',webRing:'pincer',venomFan:'webRing',flowerClock:'floralChain',swipe:'horns'};
function decision(id,m,phases){
 const gate={...turn[m.id]};
 if(gate.stage) gate.maxHp=phases[gate.stage-1];
 if(id==='fire'||id==='soul'||id==='storm'){
   if(m.w===0) gate.maxHp=phases[0];
 }
 if(id==='knight') gate.capacity=regalia.capacity;
 if(id==='queen') gate.hatch=m.id==='nestLeap'?2:m.id==='hatchlingEgg'?1:0;
 const prior=follow[m.id];
 if(prior)gate.after=prior;
 if(m.id==='nestLeap')gate.spread =4.3;
 if(m.when && !turn[m.id] && m.id!=='stomp')throw Error('조건 누락 '+m.id);
 return gate;
}

// quick은 렌더링 직전의 실제 strike 인자를 두 거리에서 읽어 시전자 기준과 대상 기준을 구분한다.
function readQuick(m,d){
 const h={x:0,z:d,y:0,yaw:0,vx:0,vz:0}, hits=[];
 const e={x:0,z:0,yaw:0,setOut:{},dirTo:()=>0,dist:()=>d,asset:{head:{motions:new Proxy({},{get:()=>({d:1})})}},
  ahead:(f,r=0)=>({x:r,z:f}),swing(){},strike:a=>(hits.push(a),a),def:{},world:{}};
 const w={leader:h,arena:{x:0,z:0,r:24},clampArena:p=>p};
 e.world=w;
 m.run(e,w).next();
 return hits;
}
function quick(m){
 let a=readQuick(m,5),b=readQuick(m,6);
 if(!a.length)throw Error(m.id);
 return {rule:0,fields:a.map((s,i)=>{
    let anchor=Math.abs(b[i].z-s.z)>.5;
    return zone(['circle','ring','line','fan'].indexOf(s.shape),s.r??s.w/2,s.warn,0,anchor?1:0,s.x,s.z-(anchor?5:0),
        (s.yaw||0)*180/Math.PI,s.len,s.angle,(s.inner||0)*(s.r||0),s.dmg,s.ground?.48:3);
 })};
}
const behavior=root+'AI/BehaviorTree/SourceJson/Boss/';
const base=JSON.parse(fs.readFileSync(behavior+'Boss_ForestWarden.json'));
const bosses=[];
for(const [id,[key,name,path,color,down,hold,clips]] of Object.entries(roster)){
 const src=id==='knight'?KNIGHT:BOSS_TRIALS.find(b=>b.id===id).foes[0][0];
 const phases=id==='knight'?[.6,.3]:src.phases;
 const moves=src.moves.filter(m=>!m.variantOf);
 if(id==='knight'){
    for(const n of [2,3]) moves.push({id:'intercept'+n,rank:'follow',title:'연속 요격 '+n+'회',w:1,cd:12});
    moves.push({id:'muster',rank:'follow',title:'검 충전',w:0,cd:18,max:16});
    moves.push({id:'swordField',rank:'follow',title:'검진 회수',w:1,cd:12,max:16});
 }
 const list=moves.map((m,i)=>{
    let x=src.jet && m.id==='breath' ? breath(src) : written[id+'.'+m.id]??written[m.id];
    if(!x)x=quick(m);
    const major=m.rank==='major',fields=x.fields;
    if(!fields.every(z=>z.radius>0&&z.warn>0&&z.shape>=0&&isFinite(z.forward)))throw Error(m.id+JSON.stringify(fields));
    let maxHp=m.phase>0?phases[m.phase-1]:1;
    return {id:m.id,name:m.title,major,follow:m.rank==='follow',cd:m.cd??9,weight:m.w??3.5,min:m.min??0,max:m.max??21,
      maxHp,clip:Number(clips[i]??0),style:major?2:fields[0].shape===3?1:fields[0].shape===2?3:0,
      realStun:false,once:false,brood:0,hatch:0,misses:0,heatRequired:0,capacity:0,need:0,priority:0,first:false,
      beyond:0,within:0,rearSpace:0,spread:0,after:'',minHp:0,radius:1.8,required:1,offset:3.5,count:1,opening:major?2.1:.68,recovery:major?.84:.45,
      limit:Math.max(...fields.map(z=>z.start+z.warn)),exposure:1.15,arenaRadius:16,...x,code:m.id,late:phases[1],...decision(id,m,phases)};
 });
 for(const move of list){
    if(id==='knight'){
      const order=['','sweep','upper','palm','fury','dash','blast','skewer','judge','rift','plunge','crown','eclipse','muster','volley','swordField','intercept'];
      move.duel=order.indexOf(move.id.replace(/intercept[23]/,'intercept'));
      if(move.duel<=0)throw Error(move.id);
      if(move.id==='volley'||move.id.startsWith('intercept')){
        move.speed=3.2;
        move.reach=move.id==='volley'?1.25:1.05;
      }
      move.contactWindow=move.id==='upper'?.16:.12;
      move.bladeRadius=.54;
      move.counterWindow=1.35;
      if(move.duel<=5 && move.id!=='palm')move.limit+=move.contactWindow;
      if(move.id==='palm')move.cd=8;
      if(move.id==='sweep')move.after='skewer';
      if(move.id==='dash')move.min=3.55;
      if(move.id==='upper')move.after='sweep';
      if(move.id==='swordField')move.recovery=1.1;
      if(move.opening===2.1)move.opening=1.85;
      if(!move.major && move.recovery===.45)move.recovery=.36;
    }
    move.fields.forEach((field,i)=>field.phase=i);
    move.spec=JSON.stringify(move);
 }
 bosses.push({key,name,source:root+'Actor/'+path+'.asset',color,down,hold,phases,list});
 const tree='Boss_Trial_'+key;
 const attack=(label,priority,phase,role)=>({name:label,priority,
   when:[{condition:'HasTarget'},{condition:'ActionDelayElapsed'},...(phase?[{condition:'IsEnemyPhase',value:phase}]:[]),
   {condition:'CanActivateAbility',attackCategory:'Skill',abilityRole:role}],
   do:[{action:'ExecuteAttack',attackCategory:'Skill',abilityRole:role}]});
 const rules=[attack('전용 발동',900,null,'Counter'),attack('전장',870,null,undefined),
   {name:'접근',priority:820,when:[{condition:'DistanceGreater',value:'optimalCombatDistance'}],do:[{action:'RequestAction',intent:'Chase'}]},
   {name:'거리 확보',priority:815,when:[{condition:'DistanceLessOrEqual',value:'minCombatDistance'}],do:[{action:'RequestAction',intent:'Retreat'}]},
   {name:'횡이동',priority:800,do:[{action:'RequestAction',intent:'KeepDistance'}]}];
 const bt={...base,blackboard:{...base.blackboard,optimalCombatDistance:id==='knight'?2.2:4.2,minCombatDistance:id==='knight'?1:1.4},id:tree,displayName:name+' 대련',sourceBehaviorSo:root+'Actor/Boss/Trial/'+key+'/Behavior.asset',
   groups:[{...base.groups[0],rules:base.groups[0].rules.filter(r=>!r.name.startsWith('Defy'))},{name:'대련',priority:900,rules}]};
 const file=behavior+tree+'.json';
 if(!fs.existsSync(file)||JSON.stringify(JSON.parse(fs.readFileSync(file)))!==JSON.stringify(bt))fs.writeFileSync(file,JSON.stringify(bt,null,2)+'\n');
 console.log(key,phases,list.filter(x=>x.major).length,list.filter(x=>!x.major&&!x.follow).length);
}
fs.writeFileSync(dest+'/Trial.json',JSON.stringify({bosses}));
