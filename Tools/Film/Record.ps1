param(
    [string]$Root = (Join-Path $PSScriptRoot '../../Builds/Film/External'),
    [string]$PlayerPath,
    [string]$FFmpeg = 'ffmpeg.exe',
    [string]$Scenario,
    [string]$EncodeTake,
    [int]$TimeoutSeconds = 1200,
    [switch]$CheckOnly,
    [string]$CaptureFFmpeg
)
$ErrorActionPreference = 'Stop'
if (!$Scenario) { $Scenario = Join-Path $Root 'scenario.json' }
if ($CheckOnly) {
    $p = & "$PSScriptRoot/CheckPlan.ps1" -Scenario $Scenario -PlayerPath $PlayerPath
    $shots = @($p.shots | Where-Object name -ne '_preroll')
    Write-Output ("{0} shots, {1} frames, {2} fps" -f $shots.Count, ($shots | Measure-Object frames -Sum).Sum, $p.fps)
    return
}
if (!$EncodeTake -and !(Test-Path -LiteralPath $Root)) {
    [IO.Directory]::CreateDirectory($Root) | Out-Null
}
if ($EncodeTake) { $Root = $EncodeTake }
$Root = (Resolve-Path -LiteralPath $Root).Path
$take = Join-Path $Root ('Take-' + [guid]::NewGuid().ToString('N'))
if ($EncodeTake) {
    $take = (Resolve-Path -LiteralPath $EncodeTake).Path
} else {
    New-Item -ItemType Directory -Path $take | Out-Null
}
$status = Join-Path $take 'status.txt'
try {
    $FFmpeg = (Get-Command $FFmpeg -CommandType Application).Source
    $probe = Join-Path (Split-Path $FFmpeg) 'ffprobe.exe'
    if (!(Test-Path -LiteralPath $probe)) { throw 'ffprobe.exe missing' }
    $plan = Join-Path $take 'plan.json'
    if (!$EncodeTake) { Copy-Item -LiteralPath $Scenario -Destination $plan }
    if (!$EncodeTake -and !$PlayerPath) { throw 'Specify the Build Manager executable with -PlayerPath' }
    $p = & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $PlayerPath
    $total = [int]($p.shots | Measure-Object -Property frames -Sum).Sum
    if (!$EncodeTake) {
        $localEncoder = Join-Path $PSScriptRoot '../../Builds/Film/Encoder/ffmpeg.exe'
        if (!$CaptureFFmpeg) {
            $CaptureFFmpeg = if (Test-Path -LiteralPath $localEncoder -PathType Leaf) { $localEncoder } else { $FFmpeg }
        }
        $encoder = (Get-Command $CaptureFFmpeg -CommandType Application).Source
        'Recording' | Set-Content $status
        $exe = (Get-Item -LiteralPath $PlayerPath).FullName
        $arguments = "-force-d3d11 -window-mode exclusive -screen-fullscreen 1 -screen-width $($p.width) -screen-height $($p.height) -filmPlan ""$plan"" -logFile ""$take\Player.log"""
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $previous = $env:UPLAY_FILM_FFMPEG
        try {
            $env:UPLAY_FILM_FFMPEG = $encoder
            $player = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList $arguments -PassThru -WindowStyle Normal
        } finally {
            $env:UPLAY_FILM_FFMPEG = $previous
        }
        while (!$player.WaitForExit(3000)) {
            if ($watch.Elapsed.TotalSeconds -ge $TimeoutSeconds) {
                $player.Kill()
                $player.WaitForExit()
                break
            }
            if (Test-Path "$take\parts") { continue }
            $boot = Get-Content "$take\Player.log" -Encoding UTF8 -Tail 150 -ErrorAction SilentlyContinue
            if ($boot -match '^\[BootLoader\].*Boot.*\[AssetManager\]') {
                if (!$player.HasExited) { $player.Kill() }
                throw 'Boot failed, see Player.log'
            }
        }
        if ($player.ExitCode -ne 0 -and !(Test-Path "$take\parts")) { throw "Player exit $($player.ExitCode), see Player.log" }
    }
    if (Test-Path "$take\parts") {
        'Encoding' | Set-Content $status
        & "$PSScriptRoot/Edit-Take.ps1" -Take $take -Plan $p -FFmpeg $FFmpeg -Probe $probe
        if (!$EncodeTake -and $player.ExitCode -ne 0) { throw "Player exit $($player.ExitCode), see Player.log" }
        'Complete' | Set-Content $status
        Write-Output $take
        return
    }
    'Encoding' | Set-Content $status
    $rate, $channels = (Get-Content "$take\audio.txt" -Raw).Trim().Split(' ')
    $samples = (Get-Item "$take\mix.f32").Length / 4 / [int]$channels
    if ([math]::Abs($samples / [int]$rate - $total / $p.fps) -gt 0.1) { throw 'Audio duration mismatch' }
    # 도입 연출 후 다시 켜지는 HUD를 다음 장면 시작 시 숨긴다. 준비 장면은 영상과 음원에서 함께 뺀다.
    $offset = 0
    $shots = @($p.shots)
    if ($shots[0].name -eq '_preroll') {
        $offset = [int]$shots[0].frames
        $shots = @($shots | Select-Object -Skip 1)
    }
    foreach ($s in @([pscustomobject]@{ name='master'; frames=($total-$offset) }) + $shots) {
        $out = Join-Path $take "$($s.name).mp4"
        $end = $offset + $s.frames
        $a = [math]::Round($offset * [double]$rate / $p.fps)
        $b = [math]::Round($end * [double]$rate / $p.fps)
        $video = @('-c:v','copy')
        if ($s.name -ne 'master' -or $offset -gt 0) {
            $video = @('-vf',"trim=start_frame=${offset}:end_frame=$end,setpts=PTS-STARTPTS",'-c:v','libx264','-preset','veryfast','-crf','16')
        }
        & $FFmpeg -v error -nostdin -n -i "$take\video.mp4" -f f32le -ar $rate -ac $channels -i "$take\mix.f32" @video -af "atrim=start_sample=${a}:end_sample=$b,asetpts=PTS-STARTPTS" -c:a aac -b:a 192k -movflags +faststart $out
        if ($LASTEXITCODE) { throw "Mux failed $out" }
        $info = & $probe -v error -show_entries stream=codec_type,nb_frames,width,height -of json $out | ConvertFrom-Json
        $v = $info.streams | Where-Object codec_type -eq video
        if ($LASTEXITCODE -or $v.nb_frames -ne "$($s.frames)" -or $v.width -ne $p.width -or $v.height -ne $p.height -or 'audio' -notin $info.streams.codec_type) { throw "Verification failed $out" }
        if ($s.name -ne 'master') { $offset = $end }
    }
    'Complete' | Set-Content $status
    Write-Output $take
} catch {
    $_.Exception.Message | Set-Content $status
    throw
}
