// 보스 대련 촬영본에 실제 발생한 효과음을 프레임별로 맞춘다. 인수는 촬영 순서대로 폴더명.
import fs from 'node:fs';
import {spawnSync} from 'node:child_process';
const ff=process.env.FFMPEG??'C:/Program Files/KMPlayer 64X/LAVFilters64/ffmpeg.exe';
const effects=process.argv[2]==='--effects';
const tps=effects||process.argv[2]==='--tps';
const root=tps?'output/BossPolish/':'output/BossPort/';
const db=JSON.parse(fs.readFileSync('output/BossPort/Trial.json','utf8')).bosses;
const args=process.argv.slice(tps?3:2);
const run=(...a)=>{
 const result=spawnSync(ff,['-hide_banner','-loglevel','error','-y',...a],{stdio:'inherit'});
 if(result.status!==0)throw result.error??Error('영상 인코딩 오류');
};
const chapters=[];
let time=0;
for(const [index,folder] of args.entries()){
 const dir=root+folder+'/';
 const log=fs.readFileSync(dir+'log.txt','utf8');
 const scene=log.split(/\r?\n/)[0];
 const [key,move,route]=scene.split('.');
 const fps=Number(folder.slice(scene.length));
 const count=Number(/종료 (\d+)/.exec(log)?.[1]);
 if(!count||!fps||!fs.existsSync(dir+String(count-1).padStart(5,'0')+'.jpg')||!log.includes('선택 Boss.Trial.'+key+'.'+(move==='Free'?'':move+' /')))throw Error('촬영 확인 필요 '+folder);
 // 생성 직후 훈련장이 시간을 멈춘 구간만 빼고, 시전 중의 히트스톱은 유지한다.
 const first=[...log.matchAll(/^(\d+) ([0-9.]+) Attack /gm)].find(m=>Number(m[2])>.05);
 const trim=first&&!tps?Math.max(0,Math.round(Number(first[1])-fps*Number(first[2]))):0;
 const duration=(count-trim)/fps;
 const boss=db.find(b=>b.key===key);
 const skill=boss.list.find(m=>m.id.toLowerCase()===move.toLowerCase());
 const previous=({Usurper:6,SoulEater:18,TerrorBringer:30})[key];
 if(effects && move==='Breath' && route==='evade' && previous!==undefined){
   // 직전 영상의 동일 입력 구간을 보존한다. 기존의 '수정 후' 자막만 구분해서 덮는다.
   const source='docs/전달용/Unity_BossPolish_TPS.mp4';
   const part='comparison'+index+'.mov', header=root+'prior'+index+'.txt';
   fs.writeFileSync(header,'이전  /  '+boss.name+'   ·   첫 수 지정  ·  '+skill.name+'   /   옆걸음');
   const vf="drawbox=x=30:y=31:w=775:h=43:c=0x213145:t=fill,drawbox=x=37:y=39:w=3:h=24:c=0xe9b98f:t=fill,drawtext=fontfile='C\\:/Windows/Fonts/malgunbd.ttf':textfile="+header+":x=52:y=38:fontsize=23:fontcolor=white:shadowx=1:shadowy=2:shadowcolor=black@0.85";
   run('-ss',String(previous),'-i',source,'-t','6','-vf',vf,'-c:v','libx264','-pix_fmt','yuv420p','-preset','fast','-crf','16','-threads','5','-r','30','-c:a','pcm_s16le','-ar','48000',root+part);
   chapters.push("file '"+part+"'\nduration 6.000000");
   console.log(time.toFixed(2),boss.name,'이전',6);
   time+=6;
 }
 const note=({pad:'성공',pillar:'기둥 충돌',wall:'외벽 충돌'})[route]??(move==='Counterweight'?'실패':'');
 const tags={charge:'검 2자루 사전 지급  ·  정지',evade:'옆걸음',still:'정지',before:'수정 전',after:'수정 후',idle:'정지',miss:'정지',guide:'유도 시도',pad:'발판에서 대기',strike:'발판에서 공격',fight:'회피와 반격',circle:'옆으로 돌기',back:'후퇴',close:'근접',spam:'연속 공격',wall:'외곽'};
 let label=tps?boss.name+'   /   '+(move==='Free'?'자유 대련':'첫 수 지정  ·  '+skill.name)+'   /   '+(tags[route]??route):
    boss.name+'   /   '+skill.name+(note?'   ·   '+note:'');
 if(effects && move==='Breath' && route==='evade' && previous!==undefined)label='변경 후  /  '+label;
 if(tps){
   if(route==='idle' && (move==='Dive'||move==='SilkRush'))label+='  ·  수정 전';
   if(route==='guide' || route==='miss' && (move==='Dive'||move==='SilkRush')){
     const success=log.includes(' Stun  ') && !log.includes(' Aftershock ');
     if((route==='guide')!==success)throw Error('실제 유도 결과 불일치 '+scene);
     if(success)label=label.replace('유도 시도','유도 성공  ·  기절');
     else label+=move==='Dive'?'  ·  여진':'  ·  뒤돌아 베기';
   }
   if(effects && move==='Counterweight' && ((route==='strike')!==log.includes(' Return ') || route==='strike'&&!log.includes('동작 Attack') || route==='pad'&&!log.includes(' Drop ')))throw Error('반격 검증 실패 '+scene);
   if(move==='Counterweight')label+=log.includes(' Return ')?'  ·  되받아치기':'  ·  낙하';
   if(move==='Free' && route==='fight' && !log.includes('동작 Attack'))throw Error('반격 입력 확인 필요 '+scene);
 }
 console.log(time.toFixed(2),label,duration.toFixed(2));time+=duration;
 const filename='cut'+String(index).padStart(2,'0')+(tps?'.mov':'.mp4');
 const caption=root+'caption'+index+'.txt';
 fs.writeFileSync(caption,label,'utf8');
 const filters=[],inputs=[];
 const sounds=fs.readFileSync(dir+'sound.tsv','utf8').trim().split(/\r?\n/).filter(Boolean);
 for(const [i,s] of sounds.entries()){
   const [frame,path,gain]=s.split('\t');
   inputs.push('-i',path);
   const delay=Math.round(Math.max(0,Number(frame)-trim)*1000/fps);
   filters.push('['+(i+1)+':a]aresample=48000,aformat=channel_layouts=stereo,volume='+Number(gain)+',adelay='+delay+'|'+delay+'[a'+i+']');
 }
 const n=sounds.length;
 if(tps&&!n)throw Error('녹음 누락 '+scene);
 filters.push(n?sounds.map((_,i)=>'[a'+i+']').join('')+'amix=inputs='+n+':duration=longest:dropout_transition=1000,volume='+n+',alimiter=limit=0.89,apad,afade=t=out:st='+(duration-.18)+':d=0.17[a]':'anullsrc=channel_layout=stereo:sample_rate=48000[a]');
 filters.push("[0:v]scale=1280:720:out_range=tv,format=yuv420p,drawbox=x=37:y=39:w=3:h=24:c=0x83f6de:t=fill,drawtext=fontfile='C\\:/Windows/Fonts/malgunbd.ttf':textfile="+caption+":x=52:y=38:fontsize=23:fontcolor=white:shadowx=1:shadowy=2:shadowcolor=black@0.85:borderw=1:bordercolor=black@0.33"+(tps?",drawtext=fontfile='C\\:/Windows/Fonts/malgunbd.ttf':text='기본 TPS    ·    자동 패드 입력    ·    시작 전 위치와 체력 복원    ·    효과음 재믹스':x=45:y=h-53:fontsize=17:fontcolor=white:shadowx=1:shadowy=2:shadowcolor=black@0.93":"")+"[v]");
 run('-framerate',String(fps),'-start_number',String(trim),'-i',dir+'%05d.jpg',...inputs,'-filter_complex',filters.join(';'),'-map','[v]','-map','[a]','-t',duration.toFixed(6),'-r','30','-threads','5','-c:v','libx264','-preset','fast','-crf','16','-ar','48000',...(tps?['-c:a','pcm_s16le']:['-c:a','aac','-b:a','192k']),root+filename);
 chapters.push("file '"+filename+"'"+(tps?'\nduration '+duration.toFixed(6):''));
}
if(!args.length)throw Error('촬영 폴더를 지정하세요.');
fs.writeFileSync(root+'clips.txt',chapters.join('\n')+'\n');
run('-f','concat','-safe','0','-i',root+'clips.txt',...(tps?['-c:v','copy','-c:a','aac','-b:a','192k']:['-c','copy']),'-movflags','+faststart',effects?'docs/전달용/Unity_BossEffects_TPS.mp4':tps?'docs/전달용/Unity_BossPolish_TPS.mp4':'docs/전달용/Unity_BossTrials.mp4');
