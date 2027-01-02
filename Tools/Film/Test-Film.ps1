param([string]$FFmpeg = 'ffmpeg.exe')
$ErrorActionPreference = 'Stop'
$dir = Join-Path ([IO.Path]::GetTempPath()) ('UPG-Film-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $dir | Out-Null
try {
    $plan = Join-Path $dir 'plan.json'
    $external = Join-Path $dir 'camera plan.json'
    $camera = Get-Content "$PSScriptRoot/Camera.json" -Raw -Encoding UTF8 | ConvertFrom-Json
    $camera.shots[1].frames = 61
    $camera | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $external -Encoding UTF8
    $summary = & "$PSScriptRoot/Record.ps1" -Scenario $external -CheckOnly
    if ($summary -ne '1 shots, 61 frames, 30 fps') { throw 'External camera plan was not used' }
    $camera.shots[1].look = @(1,2)
    $camera | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $external -Encoding UTF8
    $rejected = $false
    try { & "$PSScriptRoot/Record.ps1" -Scenario $external -CheckOnly }
    catch { $rejected = $_.Exception.Message -like 'Expected XYZ*' }
    if (!$rejected) { throw 'Invalid external camera path accepted' }
    $flight = & "$PSScriptRoot/CheckPlan.ps1" -Scenario "$PSScriptRoot/FreeCamera.json"
    foreach ($invalid in @(@{teleport=@(10,10,10)},@{inputs=@()},@{action='guild'},@{orbit=360})) {
        $sample = $flight | ConvertTo-Json -Depth 12 | ConvertFrom-Json
        $sample.shots[1] | Add-Member -NotePropertyMembers $invalid
        $sample | ConvertTo-Json -Depth 12 | Set-Content $plan -Encoding UTF8
        $rejected = $false
        try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan | Out-Null }
        catch { $rejected = $_.Exception.Message -match 'Free camera|manual camera' }
        if (!$rejected) { throw 'Unsafe free camera plan accepted' }
    }
    $freeShots = 0
    foreach ($file in Get-ChildItem "$PSScriptRoot/QHD/0[1-3]-*.json") {
        $region = Get-Content $file.FullName -Raw | ConvertFrom-Json
        foreach ($shot in $region.shots) {
            if ($shot.name -eq '_preroll' -or $shot.action -eq 'guild') { continue }
            if (!$shot.freeCamera -or $shot.teleport) { throw "Unexpected actor movement in $($shot.name)" }
            $freeShots++
        }
    }
    if ($freeShots -ne 12) { throw 'Expected 12 free camera shots' }
    $plans = @(& "$PSScriptRoot/Record-QHD.ps1" -CheckOnly -PlanFile $plan)
    $batch = Get-Content $plan -Raw -Encoding UTF8 | ConvertFrom-Json
    $duo = $batch.shots | Where-Object name -eq 'DuoUltimate'
    $full = $batch.shots | Where-Object name -eq 'ultimate'
    if (($duo.party -join ',') -cne 'Raon,Reine' -or ($full.party -join ',') -cne 'Raon,Reine,SeolA,MyoRyeong' -or
        @($batch.shots | Where-Object { $_.action -eq 'ultimate' -and $_.party -contains 'Raon' -and $_.party -contains 'Arin' }).Count) {
        throw 'Ultimate cast separation failed'
    }
    $battle = @($batch.shots | Where-Object { $_.section -match '^(08|09|10|11)-' })
    if ($battle.Count -ne 9 -or @($battle | Where-Object { !$_.clearRadius -or !$_.teleport }).Count) {
        throw 'Combat area missing'
    }
    $knight = $batch.shots | Where-Object name -eq 'Boss_DarkKnight'
    if ($knight) { throw 'Excluded intro in recording plan' }
    if ($batch.shots.Count -ne 35 -or @($batch.shots | Where-Object name -eq '_preroll').Count -ne 1 -or
        $duo.party.Count -ne 2 -or $full.party.Count -ne 4 -or
        ($batch.shots | Where-Object name -ne '_preroll' | Measure-Object frames -Sum).Sum -ne 7845) { throw 'Merged plan mismatch' }
    $expected = '01-Guild','02-Swamp','03-Landmarks','03-Sky','04-UI','05-Boss_SoulEater','07-Boss_Dryad','08-auto','09-duo','09-ultimate','10-ragdoll','11-motion'
    $combatSeconds = 0
    foreach ($name in $expected -match '^(08|09|10|11)-') {
        $combat = Get-Content "$PSScriptRoot/QHD/$name.json" -Raw | ConvertFrom-Json
        foreach ($shot in $combat.shots) {
            if ($shot.name -ne '_preroll') { $combatSeconds += $shot.frames / $combat.fps }
        }
    }
    if ($combatSeconds -lt 90) { throw 'Combat footage shorter than 90 seconds' }
    if (($plans -replace ' : .*$', '') -join ',' -cne ($expected -join ',')) { throw 'Unexpected default QHD sequence' }
    $regions = @(& "$PSScriptRoot/Record-QHD.ps1" -Only '0[1-3]-*' -CheckOnly)
    if ($regions.Count -ne 4 -or ($regions -notmatch '^0[1-3]-')) { throw 'Unexpected region selection' }
    $sky = Get-Content "$PSScriptRoot/QHD/03-Sky.json" -Raw | ConvertFrom-Json
    $sky.shots[1].endMinute = 299
    $sky | ConvertTo-Json -Depth 10 | Set-Content $plan -Encoding UTF8
    $rejected = $false
    try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'Invalid endMinute*' }
    if (!$rejected) { throw 'Reverse time accepted' }
    $example = Join-Path $PSScriptRoot 'RiverBasin.json'
    $changes = @(
        { $p.shots[1].name = $p.shots[0].name },
        { $p.width = 1920; $p.height = 1080 },
        { $p.shots[1].from = @(1,2) },
        { $p.shots[3].inputs[0].frames = 500 },
        { $p.shots[1].name = '../clip' },
        { $p.shots[1].frames = 0 }
    )
    foreach ($change in $changes) {
        $p = Get-Content $example -Raw -Encoding UTF8 | ConvertFrom-Json
        & $change
        $p | ConvertTo-Json -Depth 10 | Set-Content $plan -Encoding UTF8
        $rejected = $false
        try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan | Out-Null }
        catch { $rejected = $true }
        if (!$rejected) { throw "Invalid scenario accepted: $change" }
    }
    Copy-Item $example $plan -Force
    $build = New-Item -ItemType Directory -Path "$dir/Build Manager"
    $exe = Join-Path $build 'UPlayground.exe'
    New-Item -ItemType File -Path $exe | Out-Null
    '{"executableName":"UPlayground","buildTarget":"StandaloneWindows64"}' | Set-Content "$build/BuildManager.manifest.json"
    $managed = New-Item -ItemType Directory -Path "$build/UPlayground_Data/Managed" -Force
    $dll = Join-Path $managed 'Assembly-CSharp.dll'
    [IO.File]::WriteAllText($dll, 'OldPlayer')
    $rejected = $false
    try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $exe | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'FilmSession missing*' }
    if (!$rejected) { throw 'Old player should be rejected' }
    [IO.File]::WriteAllText($dll, "FilmSession`0")
    $rejected = $false
    try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $exe | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'QHD sequence support missing*' }
    if (!$rejected) { throw 'Legacy FilmSession should be rejected' }
    [IO.File]::WriteAllText($dll, "FilmSession`0FilmQhdSequence`0")
    $rejected = $false
    try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $exe | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'Free camera support missing*' }
    if (!$rejected) { throw 'Windowed QHD player should be rejected' }
    [IO.File]::WriteAllText($dll, "FilmSession`0FilmQhdSequence`0BeginFilmFreeCamera`0CheckFilmDisplay`0")
    $rejected = $false
    try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $exe | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'Continuous recording missing*' }
    if (!$rejected) { throw 'Non-continuous player should be rejected' }
    [IO.File]::AppendAllText($dll, "CaptureFilmSequence`0")
    $rejected = $false
    try { & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $exe | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'Combat area check missing*' }
    if (!$rejected) { throw 'Player without combat area checks should be rejected' }
    [IO.File]::AppendAllText($dll, "CheckSurroundings`0get_WaitingForIntro`0")
    & "$PSScriptRoot/CheckPlan.ps1" -Scenario $plan -PlayerPath $exe | Out-Null
    '48000 2' | Set-Content "$dir/audio.txt"
    $format = Get-Content $plan -Raw -Encoding UTF8 | ConvertFrom-Json
    $seconds = ($format.shots | Measure-Object frames -Sum).Sum / $format.fps
    & $FFmpeg -v error -f lavfi -i "testsrc2=size=$($format.width)x$($format.height):rate=$($format.fps)" -t $seconds -preset ultrafast "$dir/video.mp4"
    if ($LASTEXITCODE) { throw 'Video generator failed' }
    & $FFmpeg -v error -f lavfi -i sine=frequency=440:sample_rate=48000 -ac 2 -t $seconds -f f32le "$dir/mix.f32"
    if ($LASTEXITCODE) { throw 'Audio generator failed' }
    & "$PSScriptRoot/Record.ps1" -Root $dir -EncodeTake $dir -FFmpeg $FFmpeg | Out-Null
    if ((Get-Content "$dir/status.txt") -ne 'Complete') { throw 'Encoding failed' }
    if ((Get-ChildItem $dir -Filter '*.mp4').Count -ne 5 -or (Test-Path "$dir/_preroll.mp4")) { throw 'Preroll was exported' }
    $seq = (New-Item -ItemType Directory -Path "$dir/sequence").FullName
    $batch.shots = @($batch.shots[0],$batch.shots[1],$duo,$full)
    foreach ($shot in $batch.shots) { $shot.frames = 15 }
    $batch | ConvertTo-Json -Depth 12 | Set-Content "$seq/plan.json" -Encoding UTF8
    '48000 2' | Set-Content "$seq/audio.txt"
    foreach ($id in '001','002-try1','003') {
        $part = (New-Item -ItemType Directory -Path "$seq/parts/$id" -Force).FullName
        & $FFmpeg -v error -f lavfi -i 'testsrc2=size=2560x1440:rate=30' -frames:v 15 -preset ultrafast "$part/video.mp4"
        & $FFmpeg -v error -f lavfi -i sine=frequency=440:sample_rate=48000 -ac 2 -t 0.5 -f f32le "$part/mix.f32"
    }
    $partial = $false
    try { & "$PSScriptRoot/Record.ps1" -Root $seq -EncodeTake $seq -FFmpeg $FFmpeg | Out-Null }
    catch { $partial = $_.Exception.Message -like 'Partial take, missing: DuoUltimate' }
    if (!$partial -or !(Test-Path "$seq/partial.mp4") -or (Test-Path "$seq/master.mp4")) { throw 'Partial take mismatch' }
    Copy-Item -LiteralPath "$seq/parts/002-try1" -Destination "$seq/parts/002" -Recurse
    & "$PSScriptRoot/Record.ps1" -Root $seq -EncodeTake $seq -FFmpeg $FFmpeg | Out-Null
    $probe = Join-Path (Split-Path (Get-Command $FFmpeg).Source) 'ffprobe.exe'
    $master = & $probe -v error -show_chapters -show_streams -of json "$seq/master.mp4" | ConvertFrom-Json
    if ($master.chapters.Count -ne 3 -or 'subtitle' -notin $master.streams.codec_type -or
        ($master.streams | Where-Object codec_type -eq video).nb_frames -ne '45') { throw 'Master content mismatch' }
    Write-Output 'PASS: 34 shots, 7845 frames, party changes, partial recovery, captions, chapters, audio and legacy mux'
} finally {
    if ((Split-Path $dir -Leaf) -match '^UPG-Film-[0-9a-f]{32}$' -and
        (Resolve-Path $dir).Path -eq $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
}
