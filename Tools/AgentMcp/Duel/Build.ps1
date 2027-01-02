param([string]$Editor)
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '../../..')
try {
    if (!$Editor) {
        $version = (Get-Content ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
        $Editor = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor"
    }
    $compiler = Join-Path $Editor 'Data/DotNetSdkRoslyn/csc.dll'
    $rsp = Get-ChildItem Library/Bee/artifacts/*/UPlayGround.EditorTools.rsp |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (!$rsp -or !(Test-Path $compiler)) { throw 'Unity Editor / Library/Bee' }

    $out = New-Item output/AgentMcp/Duel -ItemType Directory -Force
    $refs = Get-Content $rsp.FullName -Encoding UTF8 |
        Where-Object { $_ -match '^-(r|define):' -and $_ -notmatch 'Library/Bee/artifacts/.*\.ref\.dll' }
    $refs += Get-ChildItem Library/ScriptAssemblies/*.dll | ForEach-Object { '-r:"' + $_.FullName + '"' }
    $refs | Sort-Object -Unique | Set-Content "$out/refs.rsp" -Encoding UTF8
    dotnet $compiler -noconfig -nologo -nostdlib+ -target:library -langversion:latest -nowarn:0618,1701,1702 "-out:$out/UplayDuel.dll" "@$out/refs.rsp" "$PSScriptRoot/DuelPolicy.cs" "$PSScriptRoot/UplayDuel.cs"
    if ($LASTEXITCODE) { throw 'UplayDuel.dll' }
} finally { Pop-Location }
