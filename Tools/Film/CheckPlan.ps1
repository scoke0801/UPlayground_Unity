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
    Assert-FilmFields $s @('name','frames','settle','hideUI','teleport','from','to','look','endLook','fov','inputs','action','subject','orbit','choice','prerequisite','startMinute','endMinute','freeCamera','manual','party','section','clearRadius','lead','skills','distance','flanks','flankSubjects','chain','companionSkills','useBaseLevel','requireSwap','arenaFlag','formation','partyLevel','showcase','patrolOnly','daylight','audit','guardDemo','startHealth','targetHealth','tailFrames','approach')
    foreach ($key in 'audit','guardDemo','hideUI') {
        if ($null -ne $s.$key -and $s.$key -isnot [bool]) { throw "Invalid $key" }
    }
    if ($s.guardDemo -and ($s.action -ne 'demo' -or $s.patrolOnly)) { throw 'Invalid guard demo' }
    foreach ($key in 'startHealth','targetHealth') {
        $value = $s.$key
        if ($null -eq $value) { continue }
        if ($s.action -ne 'demo' -or $value -isnot [ValueType] -or $value -is [bool] -or
            $value -le 0 -or ($key -eq 'startHealth' -and $value -gt 1)) { throw "Invalid $key" }
    }
    if ($null -ne $s.tailFrames) { Assert-FilmInteger $s.tailFrames 0 $s.frames 'tailFrames' }
    if ($null -ne $s.approach) {
        if (!$s.showcase -or $s.approach -isnot [array] -or $s.approach.Count -ne 6) { throw 'Invalid approach' }
        foreach ($distance in $s.approach) {
            if ($distance -isnot [ValueType] -or $distance -is [bool] -or $distance -lt 0 -or $distance -gt 25) { throw 'Invalid approach distance' }
        }
    }
    if ($null -ne $s.partyLevel) {
        if ($s.action -ne 'duel') { throw 'Unexpected party level' }
        Assert-FilmInteger $s.partyLevel 1 999 'party level'
    }
    if ($s.action -eq 'demo' -or ($s.action -eq 'duel' -and $s.arenaFlag)) {
        if ($s.action -eq 'duel') {
            if ($s.formation.Count -ne 1 -or !$s.partyLevel) { throw 'Expected one boss and a party level' }
            if ($PlayerPath -and !$metadata.Contains("BeginArenaDuel`0")) { throw 'Rebuild Development Player for arena duel' }
        }
        if ($PlayerPath -and !$metadata.Contains("FilmArena`0")) { throw 'Rebuild Development Player for arena recording' }
        if (!$s.arenaFlag -or $s.teleport -or $s.formation -isnot [array] -or $s.formation.Count -notin (1..10)) {
            throw "Invalid arena setup: $($s.name)"
        }
        foreach ($point in $s.formation) {
            if ($point -isnot [array] -or $point.Count -ne 2) { throw 'Expected lateral and forward distances' }
            foreach ($v in $point) {
                if ($v -isnot [ValueType] -or $v -is [bool] -or [math]::Abs([double]$v) -gt 15) { throw 'Invalid formation offset' }
            }
            if ($point[1] -lt 1 -and !($s.showcase -and $point[1] -le -1)) { throw 'Spawn behind player' }
        }
    } elseif ($s.arenaFlag -or $s.formation) { throw 'Arena requires demo or duel' }
    if ($s.flanks -and ($s.flanks -isnot [bool] -or $s.action -ne 'auto')) { throw 'Invalid extra opponents' }
    if ($s.flankSubjects -and (!$s.flanks -or $s.flankSubjects.Count -ne 2 -or ($s.flankSubjects -notmatch '^[A-Za-z0-9_]+$'))) { throw 'Invalid flank actors' }
    if ($s.companionSkills) {
        if ($s.action -ne 'duel' -or $s.skills.Count -ne 4 -or $s.companionSkills.Count -ne 3) { throw 'Invalid party skills' }
        foreach ($row in $s.companionSkills) {
            if ($row.Count -ne 4 -or ($row -cnotmatch '^Player\.[A-Za-z0-9_.]+$') -or @($row | Sort-Object -Unique).Count -ne 4) { throw 'Invalid companion skills' }
        }
    }
    if ($s.useBaseLevel -and ($s.action -ne 'duel' -or $s.useBaseLevel -isnot [bool])) { throw 'Invalid boss level' }
    if ($s.chain -and ($s.action -ne 'duel' -or $s.chain -isnot [bool])) { throw 'Invalid chain' }
    if ($s.requireSwap -and ($s.requireSwap -isnot [bool] -or $s.action -ne 'auto')) { throw 'Swap needs party combat' }
    $lead = $p.character
    if ($null -ne $s.lead) {
        if ($s.lead -cnotmatch '^[A-Za-z][A-Za-z0-9_]*$' -or $p.party) { throw 'Invalid shot lead' }
        $lead = $s.lead
    }
    if ($PlayerPath -and ($s.lead -or $s.action -in 'demo','duel','link') -and
        !$metadata.Contains("SetFilmSkills`0")) { throw 'Rebuild Development Player for devlog recording' }
    foreach ($key in 'daylight','patrolOnly','showcase') {
        if ($null -ne $s.$key -and $s.$key -isnot [bool]) { throw "Invalid $key" }
    }
    if (($s.showcase -or $s.patrolOnly) -and $s.action -ne 'demo') { throw 'Expected weapon demo' }
    if ($s.showcase -and $s.skills.Count -ne 6) { throw 'Expected six ordered skills' }
    if ($null -ne $s.skills) {
        if ($s.action -cnotin 'demo','duel' -or $s.skills -isnot [array] -or $s.skills.Count -lt 1 -or
            (!$s.showcase -and $s.skills.Count -gt 4) -or @($s.skills | Sort-Object -Unique).Count -ne $s.skills.Count) { throw 'Invalid film skills' }
        foreach ($id in $s.skills) {
            if ($id -cnotmatch '^Player\.[A-Za-z0-9_.]+$') { throw 'Invalid ability ID' }
        }
    }
    if ($null -ne $s.distance -and ($s.action -notin 'link','duel' -or $s.distance -lt 1 -or $s.distance -gt 20)) { throw 'Invalid target distance' }
    if ($s.action -eq 'link' -and !$s.party -and !$p.party) { throw 'Missing link partner' }
    if ($s.action -eq 'duel' -and ($s.clearRadius -or !($s.teleport -or $s.arenaFlag) -or $s.party.Count -ne 4)) { throw 'Invalid duel area or party' }
    if ($s.section -and $s.section -notmatch '^[a-z0-9_-]{1,64}$') { throw 'Invalid section' }
    if ($null -ne $s.party -and ($s.party -isnot [array] -or $s.party.Count -lt 2 -or $s.party.Count -gt 4 -or
        $s.party[0] -cne $lead -or
        @($s.party | Sort-Object -Unique).Count -ne $s.party.Count)) { throw 'Invalid shot party' }
    foreach ($key in 'freeCamera','manual') {
        if ($null -ne $s.$key -and $s.$key -isnot [bool]) { throw "Invalid $key" }
    }
    if ($s.freeCamera -and (!$s.from -or $null -ne $s.teleport -or $null -ne $s.inputs -or
        ($null -ne $s.action -and $s.action -cnotin 'sky','roam'))) { throw 'Free camera cannot control actors' }
    if ($s.manual -and (!$s.freeCamera -or $s.action -or $s.to -or $s.endLook -or $s.orbit)) { throw 'Invalid manual camera' }
    if ($null -ne $s.orbit -and (!$s.from -or $s.to -or $s.endLook -or [math]::Abs($s.orbit) -ne 360)) { throw 'Invalid orbit' }
    if ($null -ne $s.action) {
        if ($s.action -cnotin 'guild','roam','intro','menu','hud','auto','ultimate','ragdoll','motion','sky','demo','link','duel','portrait') { throw 'Unknown action' }
        if ($s.action -eq 'portrait' -and (!$s.lead -or !$s.from -or !$s.look)) { throw 'Missing portrait setup' }
        if ($s.action -eq 'sky') {
            if ($PlayerPath -and !$metadata.Contains("FilmSky`0")) { throw 'Sky support missing. Rebuild in Build Manager.' }
            if ($s.subject -cnotin 'day','snow','storm' -or !$s.from -or !$s.hideUI -or $s.frames -lt $p.fps*4) { throw 'Invalid sky scene' }
            Assert-FilmInteger $s.startMinute 0 1439 'startMinute'
            Assert-FilmInteger $s.endMinute $s.startMinute ($s.startMinute+1440) 'endMinute'
            if ($s.subject -eq 'day' -and $s.startMinute -eq $s.endMinute) { throw 'Static day cycle' }
        }
        if ($s.action -notin 'hud','portrait' -and !$s.subject) { throw 'Missing subject' }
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
        Assert-FilmFields $cue @('start','frames','x','y','pan','tilt','button','afterSkill')
        if ($null -ne $cue.afterSkill) {
            if (!$s.showcase) { throw 'Unexpected afterSkill' }
            Assert-FilmInteger $cue.afterSkill 1 6 'afterSkill'
        } elseif ($s.showcase) { throw 'Expected afterSkill' }
        Assert-FilmInteger $cue.start (-[int]$s.settle) ($s.frames-1) 'input start'
        Assert-FilmInteger $cue.frames 1 ($s.frames-$cue.start) 'input frames'
        foreach ($k in 'x','y','pan','tilt') {
            if ([math]::Abs([double]$cue.$k) -gt 1) { throw "Invalid stick $k" }
        }
    }
}
Write-Output $p
