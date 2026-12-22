param([Parameter(Mandatory)][string]$Scenario, [string]$PlayerPath)
$ErrorActionPreference = 'Stop'
if ($PlayerPath) {
    $player = Get-Item -LiteralPath $PlayerPath
    $manifest = Get-Content -LiteralPath (Join-Path $player.DirectoryName 'BuildManager.manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($player.Extension -ne '.exe' -or $manifest.executableName -ne $player.BaseName -or
        $manifest.buildTarget -ne 'StandaloneWindows64') { throw 'Player does not match Build Manager manifest' }
    $assembly = Join-Path $player.DirectoryName ($player.BaseName + '_Data\Managed\Assembly-CSharp.dll')
    if (!(Test-Path -LiteralPath $assembly -PathType Leaf)) { throw 'Windows Mono Development Player required' }
    $metadata = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($assembly))
    if (!$metadata.Contains("FilmSession`0")) { throw 'FilmSession missing. Rebuild Development Player in Build Manager.' }
    if (!$metadata.Contains("FilmQhdSequence`0")) { throw 'QHD sequence support missing. Rebuild in Build Manager.' }
    if (!$metadata.Contains("BeginFilmFreeCamera`0") -or !$metadata.Contains("CheckFilmDisplay`0")) { throw 'Free camera support missing. Rebuild in Build Manager.' }
    if (!$metadata.Contains("CaptureFilmSequence`0")) { throw 'Continuous recording missing. Rebuild in Build Manager.' }
    if (!$metadata.Contains("CheckSurroundings`0") -or !$metadata.Contains("get_WaitingForIntro`0")) { throw 'Combat area check missing. Rebuild in Build Manager.' }
}
$p = Get-Content -LiteralPath $Scenario -Raw -Encoding UTF8 | ConvertFrom-Json
function Assert-FilmFields($entry, [string[]]$allowed) {
    foreach ($field in $entry.PSObject.Properties.Name) {
        if ($field -cnotin $allowed) { throw "Unknown field $field" }
    }
}
function Assert-FilmInteger($value, $min, $max, $label) {
    if (($value -isnot [int] -and $value -isnot [long]) -or $value -lt $min -or $value -gt $max) {
        throw "Invalid $label ($value)"
    }
}
Assert-FilmFields $p @('width','height','fps','character','party','shots')
Assert-FilmInteger $p.width 2560 2560 'width'
Assert-FilmInteger $p.height 1440 1440 'height'
if ($null -ne $p.party -and ($p.party -isnot [array] -or $p.party.Count -lt 2 -or $p.party.Count -gt 4 -or
    $p.party[0] -cne $p.character -or ($p.party | Sort-Object -Unique).Count -ne $p.party.Count)) { throw 'Invalid party' }
Assert-FilmInteger $p.fps 1 120 'fps'
if ($p.width%2 -or $p.height%2 -or !$p.shots -or $p.shots -isnot [array] -or
    $p.character -notmatch '^[A-Za-z][A-Za-z0-9_]*$') { throw 'Invalid format' }
$names = @{}
foreach ($s in $p.shots) {
    if ($s.name -eq '_preroll' -and ($names.Count -gt 0 -or $p.shots.Count -lt 2)) { throw 'Invalid preroll' }
    Assert-FilmFields $s @('name','frames','settle','hideUI','teleport','from','to','look','endLook','fov','inputs','action','subject','orbit','choice','prerequisite','startMinute','endMinute','freeCamera','manual','party','section','clearRadius')
    if ($s.section -and $s.section -notmatch '^[a-z0-9_-]{1,64}$') { throw 'Invalid section' }
    if ($null -ne $s.party -and ($s.party -isnot [array] -or $s.party.Count -lt 2 -or $s.party.Count -gt 4 -or
        $s.party[0] -cne $p.character -or
        @($s.party | Sort-Object -Unique).Count -ne $s.party.Count)) { throw 'Invalid shot party' }
    foreach ($key in 'freeCamera','manual') {
        if ($null -ne $s.$key -and $s.$key -isnot [bool]) { throw "Invalid $key" }
    }
    if ($s.freeCamera -and (!$s.from -or $null -ne $s.teleport -or $null -ne $s.inputs -or
        ($null -ne $s.action -and $s.action -cnotin 'sky','roam'))) { throw 'Free camera cannot control actors' }
    if ($s.manual -and (!$s.freeCamera -or $s.action -or $s.to -or $s.endLook -or $s.orbit)) { throw 'Invalid manual camera' }
    if ($null -ne $s.orbit -and (!$s.from -or $s.to -or $s.endLook -or [math]::Abs($s.orbit) -ne 360)) { throw 'Invalid orbit' }
    if ($null -ne $s.action) {
        if ($s.action -cnotin 'guild','roam','intro','menu','hud','auto','ultimate','ragdoll','motion','sky') { throw 'Unknown action' }
        if ($s.action -eq 'sky') {
            if ($PlayerPath -and !$metadata.Contains("FilmSky`0")) { throw 'Sky support missing. Rebuild in Build Manager.' }
            if ($s.subject -cnotin 'day','snow','storm' -or !$s.from -or !$s.hideUI -or $s.frames -lt $p.fps*4) { throw 'Invalid sky scene' }
            Assert-FilmInteger $s.startMinute 0 1439 'startMinute'
            Assert-FilmInteger $s.endMinute $s.startMinute ($s.startMinute+1440) 'endMinute'
            if ($s.subject -eq 'day' -and $s.startMinute -eq $s.endMinute) { throw 'Static day cycle' }
        }
        if ($s.action -ne 'hud' -and !$s.subject) { throw 'Missing subject' }
        if ($s.action -eq 'guild' -and (!$s.choice -or !$s.prerequisite)) { throw 'Missing quest setup' }
        if ($s.action -eq 'roam' -and !$s.from) { throw 'Missing tracking offset' }
        if ($s.action -in 'auto','ultimate' -and !$p.party -and !$s.party) { throw 'Missing battle party' }
        if ($s.action -eq 'intro' -and ($s.settle -or !$s.teleport -or $s.hideUI)) { throw 'Intro needs an encounter and no settle' }
        if ($s.action -eq 'menu' -and ($s.frames -lt 3*$p.fps -or $s.frames -gt 4*$p.fps -or $s.hideUI)) { throw 'Menu must show for 3-4 seconds' }
    }
    Assert-FilmInteger $s.frames 1 72000 'frames'
    if ($null -ne $s.clearRadius) { Assert-FilmInteger $s.clearRadius 1 500 'clearRadius' }
    if ($null -ne $s.settle) { Assert-FilmInteger $s.settle 0 72000 'settle' }
    if ($s.name -notmatch '^[a-z0-9_-]{1,64}$' -or $names[$s.name] -or
        $s.name -match '^(video|master|con|prn|aux|nul|com[0-9]|lpt[0-9])$') { throw "Invalid shot $($s.name)" }
    $names[$s.name] = $true
    foreach ($k in 'from','to','look','endLook','teleport') {
        if ($null -eq $s.$k) { continue }
        if ($s.$k.Count -ne 3) { throw "Expected XYZ in $k" }
        foreach ($v in $s.$k) {
            if ($v -isnot [ValueType] -or $v -is [bool] -or [math]::Abs([double]$v) -gt 100000) { throw "Invalid coordinate in $k" }
        }
    }
    if (($s.from -and !$s.look) -or (!$s.from -and ($s.to -or $s.look -or $s.endLook -or $s.fov))) { throw 'Incomplete camera path' }
    if ($null -ne $s.fov -and ($s.fov -lt 1 -or $s.fov -gt 179)) { throw 'Invalid FOV' }
    foreach ($cue in $s.inputs) {
        Assert-FilmFields $cue @('start','frames','x','y','pan','tilt','button')
        Assert-FilmInteger $cue.start (-[int]$s.settle) ($s.frames-1) 'input start'
        Assert-FilmInteger $cue.frames 1 ($s.frames-$cue.start) 'input frames'
        foreach ($k in 'x','y','pan','tilt') {
            if ([math]::Abs([double]$cue.$k) -gt 1) { throw "Invalid stick $k" }
        }
    }
}
Write-Output $p
