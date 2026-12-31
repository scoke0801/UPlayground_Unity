param([string]$Encoder = 'ffmpeg')
$ErrorActionPreference = 'Stop'
# CC0 원본. https://goodgamesounds.com/sound-effects/creatures-and-monsters/ 의 rubberduck, oga_creature2_<이름>.wav
# Dragon.mp3는 https://freesound.org/people/Breviceps/sounds/479380/ 의 Breviceps, 479380_9159316-hq.mp3
$folder = 'Assets/06.Sounds/SFX/BossTrial'
New-Item -ItemType Directory -Force $folder | Out-Null
function Write-MonsterCall($key,$file,$pitch,$start,$length){
    $rate = [int](48000*$pitch)
    $fade = $length - 0.22
    & $Encoder -loglevel error -y -ss $start -i "$PSScriptRoot/Audio/$file" -af "aresample=48000,asetrate=$rate,aresample=44100,highpass=f=48,acompressor=threshold=0.13:ratio=3:attack=12:release=120:makeup=1.5,alimiter=limit=0.85:level=false,afade=t=in:d=0.012,afade=t=out:st=${fade}:d=0.22" -t $length -ac 1 -c:a libvorbis -q:a 6 "$folder/$key.ogg"
    if ($LASTEXITCODE) { throw $key }
}
Write-MonsterCall Golem roar_04.wav 0.66 0 2.2
Write-MonsterCall ForestWarden monster_10.wav 0.72 0 1.6
Write-MonsterCall LavaBrute roar_05.wav 0.87 0 2.1
Write-MonsterCall SakuraDragon Dragon.mp3 1.26 8.12 1.95
Write-MonsterCall Griffin attack_04.wav 1.23 0 1.65
Write-MonsterCall Dryad monster_15.wav 1.15 0 1.3
Write-MonsterCall SpiderQueen bug_10.wav 0.81 0 1.1
Write-MonsterCall Usurper Dragon.mp3 0.98 0 2.5
Write-MonsterCall SoulEater Dragon.mp3 0.82 34.12 2.7
Write-MonsterCall TerrorBringer Dragon.mp3 1.12 10.89 2.4
Write-MonsterCall DarkKnight breath_02.wav 0.8 0 1.1
Write-MonsterCall Flinch grunt_06.wav 0.68 0 1.45
Write-MonsterCall Snap attack_01.wav 0.84 0 0.55


# 발사 순간의 저역, 바람과 타오르는 잔향을 한 번만 시작하는 3.55초 효과음으로 굽는다.
$pack='Assets/ExternalAssets/SFX/Multiple Solutions/Basic RPG Sounds/Audio'
& $Encoder -loglevel error -y -i "$pack/Missile Fire 2.wav" -stream_loop -1 -i "$pack/Outdoor Fire(Loop).wav" -i "$pack/Explosion 1.wav" -filter_complex "[0:a]aresample=48000,asetrate=29500,aresample=44100,volume=1.5[a];[1:a]aresample=44100,asetrate=28500,aresample=44100,volume=3.2,highpass=f=70[b];[2:a]lowpass=f=600,volume=0.75[c];[a][b][c]amix=inputs=3:dropout_transition=1,volume=1.4,alimiter=limit=0.9:level=false,afade=t=out:st=3.05:d=0.5" -t 3.55 -ac 1 -c:a libvorbis -q:a 6 "$folder/Jet.ogg"
if ($LASTEXITCODE) { throw 'Jet' }

# 침식은 역방향 잔향과 낮은 공명, 갈래 번개는 엇갈린 방전과 낙뢰 저음을 겹친다.
& $Encoder -loglevel error -y -ss 1.5 -t 3.2 -i "$pack/Portal.wav" -ss 2 -i "$pack/Portal Temporary 1.wav" -i "$pack/Explosion 2.wav" -filter_complex "[0:a]aresample=48000,areverse,asetrate=33500,aresample=44100,lowpass=f=3800,volume=1.26[a];[1:a]aresample=48000,asetrate=29500,aresample=44100,tremolo=f=4.8:d=0.54,volume=1.6[b];[2:a]aresample=44100,lowpass=f=420,volume=1.4[c];[a][b][c]amix=inputs=3:dropout_transition=2,volume=1.28,highpass=f=36,alimiter=limit=0.86:level=false,afade=t=in:d=0.018,afade=t=out:st=3.18:d=0.4" -t 3.58 -ac 1 -c:a libvorbis -q:a 6 "$folder/Vortex.ogg"
if ($LASTEXITCODE) { throw 'Vortex' }
& $Encoder -loglevel error -y -i "$pack/Electricity 3.wav" -i "$pack/Electricity 2.wav" -i "$pack/Explosion 3.wav" -filter_complex "[0:a]aresample=48000,asetrate=40400,aresample=44100,volume=1.7[a];[1:a]aresample=44100,adelay=190|190,volume=0.74[b];[2:a]aresample=44100,lowpass=f=700,volume=2.1[c];[a][b][c]amix=inputs=3:dropout_transition=2,volume=1.69,highpass=f=40,alimiter=limit=0.85:level=false,afade=t=out:st=3.05:d=0.35" -t 3.4 -ac 1 -c:a libvorbis -q:a 6 "$folder/Fork.ogg"
if ($LASTEXITCODE) { throw 'Fork' }
