param(
    [string]$PlayerPath,
    [string]$Root = (Join-Path $PSScriptRoot '../../Builds/Film/QHD'),
    [string]$FFmpeg = 'ffmpeg.exe',
    [string]$Only = '*',
    [string]$PlanFile,
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
$plans = @(Get-ChildItem -LiteralPath "$PSScriptRoot/QHD" -Filter '*.json' -File |
    Where-Object { $_.BaseName -like $Only } | Sort-Object Name)
if (!$plans.Count) { throw 'No matching QHD plan' }
if (!$CheckOnly -and !$PlayerPath) { throw 'Specify the Build Manager executable with -PlayerPath' }
$shots = [Collections.Generic.List[object]]::new()
$merged = $null
foreach ($file in $plans) {
    $p = & "$PSScriptRoot/CheckPlan.ps1" -Scenario $file.FullName -PlayerPath $PlayerPath
    if (!$merged) {
        $merged = [ordered]@{ character=$p.character; width=$p.width; height=$p.height; fps=$p.fps; shots=$shots }
        if ($p.shots[0].name -eq '_preroll') { $shots.Add($p.shots[0]) }
    }
    foreach ($field in 'character','width','height','fps') {
        if ($merged[$field] -cne $p.$field) { throw "Incompatible $field in $($file.Name)" }
    }
    $count = 0
    foreach ($s in $p.shots) {
        if ($s.name -eq '_preroll') { continue }
        if ($null -ne $p.party) { $s | Add-Member -NotePropertyName party -NotePropertyValue $p.party }
        $s | Add-Member -NotePropertyName section -NotePropertyValue $file.BaseName
        $shots.Add($s)
        $count++
    }
    Write-Output ("{0} : {1} shots" -f $file.BaseName, $count)
}
if (!$PlanFile) {
    if ($CheckOnly) { $PlanFile = Join-Path ([IO.Path]::GetTempPath()) ("film-" + [guid]::NewGuid().ToString('N') + ".json"); $temporary = $true }
    else {
        $Root = (New-Item -ItemType Directory -Path (Join-Path $Root ([guid]::NewGuid().ToString('N'))) -Force).FullName
        $PlanFile = Join-Path $Root 'scenario.json'
    }
}
try {
    $merged | ConvertTo-Json -Depth 16 | Set-Content -LiteralPath $PlanFile -Encoding UTF8
    & "$PSScriptRoot/CheckPlan.ps1" -Scenario $PlanFile -PlayerPath $PlayerPath | Out-Null
    if (!$CheckOnly) {
        & "$PSScriptRoot/Record.ps1" -Root $Root -Scenario $PlanFile -PlayerPath $PlayerPath -FFmpeg $FFmpeg -TimeoutSeconds 7200
    }
} finally {
    if ($temporary) { Remove-Item -LiteralPath $PlanFile -ErrorAction SilentlyContinue }
}
