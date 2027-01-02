param([string]$Take, $Plan, [string]$FFmpeg, [string]$Probe)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object Text.UTF8Encoding($false)
$labels = Get-Content "$PSScriptRoot/Captions.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$rate, $channels = (Get-Content "$Take/audio.txt" -Raw).Trim().Split(' ')
$rate = [int]$rate
$channels = [int]$channels
$fps = [int]$Plan.fps
$frames = 0
$missing = @()
$video = @()
$audio = @()
$titles = @()
function Test-FilmOutput($path, $count) {
    $info = & $Probe -v error -show_entries stream=codec_type,nb_frames,width,height,duration -of json $path | ConvertFrom-Json
    $v = $info.streams | Where-Object codec_type -eq 'video'
    $a = $info.streams | Where-Object codec_type -eq 'audio'
    if ($LASTEXITCODE -or !$a -or $v.nb_frames -ne "$count" -or $v.width -ne $Plan.width -or $v.height -ne $Plan.height -or
        [math]::Abs([double]$a.duration - $count/$fps) -gt 0.05) { throw "Verification failed $path" }
}
function Get-FilmTimestamp($frame) {
    [TimeSpan]::FromMilliseconds([math]::Round($frame * 1000.0 / $fps)).ToString('hh\:mm\:ss\,fff')
}
for ($i=0; $i -lt $Plan.shots.Count; $i++) {
    $s = $Plan.shots[$i]
    if ($s.name -eq '_preroll') { continue }
    $id = $i.ToString('D3')
    $dir = "$Take/parts/$id"
    if (($s.action -eq 'duel' -or $s.showcase -or $s.guardDemo) -and (Test-Path "$dir/frames.txt")) {
        $actual = [int](Get-Content "$dir/frames.txt" -Raw)
        if ($actual -lt 1 -or $actual -gt $s.frames) { throw "Invalid fight length $actual" }
        $s.frames = $actual
    }
    if (!(Test-Path "$dir/video.mp4") -or !(Test-Path "$dir/mix.f32")) { $missing += $s.name; continue }
    $seconds = $s.frames / $fps
    $samples = [math]::Round($seconds*$rate)
    if ([math]::Abs((Get-Item "$dir/mix.f32").Length / (4*$channels) - $samples) -gt $rate*0.1) {
        $missing += $s.name
        continue
    }
    $fade = ([math]::Max(0,$seconds-0.08)).ToString('0.######',[Globalization.CultureInfo]::InvariantCulture)
    $af = "apad,atrim=end_sample=$samples,asetpts=PTS-STARTPTS,afade=t=in:d=0.06,afade=t=out:st=$fade" + ':d=0.08'
    $clip = "$Take/$($s.name).mp4"
    & $FFmpeg -v error -nostdin -y -i "$dir/video.mp4" -f f32le -ar $rate -ac $channels -i "$dir/mix.f32" -map 0:v -map 1:a -c:v copy -af $af -c:a aac -b:a 192k -movflags +faststart $clip -map 1:a -af $af -c:a pcm_f32le "$dir/audio.wav"
    if ($LASTEXITCODE) { throw "Clip mux failed $id" }
    Test-FilmOutput $clip $s.frames
    $video += "file 'parts/$id/video.mp4'"
    $audio += "file 'parts/$id/audio.wav'"
    $section = if ($s.section) { $s.section } else { $s.name }
    if (!$titles.Count -or $titles[-1].key -ne $section) {
        $label = if ($labels.$section) { $labels.$section } else { $section }
        $titles += [pscustomobject]@{ key=$section; title=$label; start=$frames }
    }
    $frames += $s.frames
}
if (!$frames) { throw 'No completed shots, see Player.log and parts' }
$meta = @(';FFMETADATA1','title=UPlayground')
$subs = @()
for ($j=0; $j -lt $titles.Count; $j++) {
    $title = $titles[$j]
    $end = if ($j+1 -lt $titles.Count) { $titles[$j+1].start } else { $frames }
    $meta += @('[CHAPTER]',"TIMEBASE=1/$fps","START=$($title.start)","END=$end","title=$($title.title)")
    $until = [math]::Min([int]$end, [int]($title.start + 2*$fps))
    $subs += @(($j+1).ToString(), "$(Get-FilmTimestamp $title.start) --> $(Get-FilmTimestamp $until)", $title.title, '')
}
[IO.File]::WriteAllLines("$Take/video.txt",[string[]]$video,$utf8)
[IO.File]::WriteAllLines("$Take/audio-list.txt",[string[]]$audio,$utf8)
[IO.File]::WriteAllLines("$Take/chapters.txt",[string[]]$meta,$utf8)
[IO.File]::WriteAllLines("$Take/titles.srt",[string[]]$subs,$utf8)
$out = if ($missing.Count) { "$Take/partial.mp4" } else { "$Take/master.mp4" }
if ($Plan.shots.section -like 'devlog-*') {
    & $FFmpeg -v error -nostdin -y -f concat -safe 0 -i "$Take/video.txt" -f concat -safe 0 -i "$Take/audio-list.txt" -i "$Take/chapters.txt" -map 0:v -map 1:a -map_chapters 2 -map_metadata 2 -c:v copy -c:a aac -b:a 224k -movflags +faststart $out
} else {
    & $FFmpeg -v error -nostdin -y -f concat -safe 0 -i "$Take/video.txt" -f concat -safe 0 -i "$Take/audio-list.txt" -i "$Take/chapters.txt" -i "$Take/titles.srt" -map 0:v -map 1:a -map 3:s -map_chapters 2 -map_metadata 2 -c:v copy -c:a aac -b:a 224k -c:s mov_text -metadata:s:s:0 language=kor -disposition:s:0 default -movflags +faststart $out
}
if ($LASTEXITCODE) { throw 'Master mux failed' }
Test-FilmOutput $out $frames
if ($missing.Count) { throw "Partial take, missing: $($missing -join ', ')" }
