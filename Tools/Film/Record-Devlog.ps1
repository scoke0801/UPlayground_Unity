param(
    [string]$PlayerPath,
    [string]$Only = '*',
    [switch]$CheckOnly,
    [string]$FFmpeg = 'ffmpeg.exe',
    [string]$Root = (Join-Path $PSScriptRoot '../../Builds/Film/Devlog'),
    [string]$Scenario = (Join-Path $PSScriptRoot 'Devlog-20261230.json')
)
$ErrorActionPreference = 'Stop'
$plan = & "$PSScriptRoot/CheckPlan.ps1" -Scenario $Scenario -PlayerPath $PlayerPath
$selected = @($plan.shots | Where-Object { $_.name -ne '_preroll' -and $_.name -like $Only })
if (!$selected.Count) { throw "No matching shots: $Only" }
if (!$CheckOnly -and !$PlayerPath) { throw 'Specify -PlayerPath' }
$plan.shots = @($plan.shots | Where-Object name -eq '_preroll') + $selected
$seconds = ($selected | Measure-Object frames -Sum).Sum / $plan.fps
Write-Host ("{0} shots, maximum {1:F1} s" -f $selected.Count, $seconds)
if ($CheckOnly) { return }
$folder = New-Item -ItemType Directory -Force -Path $Root
$scenario = Join-Path $folder.FullName ("plan-" + [guid]::NewGuid().ToString('N') + ".json")
try {
    $plan | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $scenario -Encoding UTF8
    & "$PSScriptRoot/Record.ps1" -Root $folder.FullName -Scenario $scenario -PlayerPath $PlayerPath -FFmpeg $FFmpeg -TimeoutSeconds 7200
} finally {
    Remove-Item -LiteralPath $scenario -ErrorAction SilentlyContinue
}
