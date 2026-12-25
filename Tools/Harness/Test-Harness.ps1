Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'TestResult.ps1')
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$testRoot = Join-Path $projectRoot ('output/harness-selftest/' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
$fixturePath = Join-Path $testRoot 'result.xml'
$script:passedChecks = 0

function Assert-Result([string]$Name, [string]$Xml, [bool]$ExpectedPass, [string]$Filter = '') {
    Set-Content -LiteralPath $fixturePath -Value $Xml -Encoding UTF8
    $didPass = $true
    try { $null = Read-UnityTestResult -Path $fixturePath -TestFilter $Filter }
    catch { $didPass = $false }
    if ($didPass -ne $ExpectedPass) { throw "판정 오류: $Name" }
    $script:passedChecks++
}

$valid = '<test-run total="1" passed="1" failed="0" skipped="0" result="Passed"><test-case fullname="Example.Fixture.Works" result="Passed" /></test-run>'
Assert-Result '정상 결과' $valid $true 'Example.Fixture'
Assert-Result 'fixture 누락' $valid $false 'Example.Missing'
Assert-Result '0개 실행' '<test-run total="0" passed="0" failed="0" skipped="0" result="Passed" />' $false
Assert-Result '전부 skipped' '<test-run total="1" passed="0" failed="0" skipped="1" result="Passed"><test-case fullname="A.B" result="Skipped" /></test-run>' $false
Assert-Result '실패' ($valid.Replace('result="Passed"', 'result="Failed"')) $false
Assert-Result '중단' ($valid.Replace('result="Passed"', 'result="Inconclusive"')) $false
Assert-Result 'XML 손상' '<test-run' $false
Assert-Result '잘못된 루트' '<result />' $false
Assert-Result '속성 누락' ($valid.Replace(' passed="1"', '')) $false
Assert-Result 'case 누락' '<test-run total="1" passed="1" failed="0" skipped="0" result="Passed" />' $false
Assert-Result '거짓 집계' ($valid.Replace('fullname="Example.Fixture.Works" result="Passed"', 'fullname="Example.Fixture.Works" result="Skipped"')) $false
Assert-Result '음수 집계' ($valid.Replace('skipped="0"', 'skipped="-1"')) $false
try {
    $null = Read-UnityTestResult -Path (Join-Path $testRoot 'missing.xml')
    throw '누락 결과 파일이 통과했습니다.'
}
catch { if ($_.Exception.Message -eq '누락 결과 파일이 통과했습니다.') { throw } }
$script:passedChecks++

# 실제 Unity 대신 프로세스 응답만 대체해 실행기의 실패 기록 경로를 확인한다.
$runnerPath = Join-Path $projectRoot 'Tools/Validate-Project.ps1'
$tokens = $null
$parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($runnerPath, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count -gt 0) { throw '실행기 구문 오류' }
$definition = $ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Invoke-UnityTestRun' }, $true)
Invoke-Expression $definition.Extent.Text
$resultRoot = $testRoot
$Profile = 'Quick'
$script:resolvedUnityPath = 'mock-unity.exe'
function Test-ProjectUnityRunning { return $false }
function Start-Process {
    param($FilePath, $ArgumentList, [switch]$PassThru, $WindowStyle)
    $resultIndex = [Array]::IndexOf($ArgumentList, '"-testResults"') + 1
    if ($script:fakeCase -ne 'missing') {
        $xmlPath = $ArgumentList[$resultIndex].Trim('"')
        $xml = $valid
        if ($script:fakeCase -eq 'zero') { $xml = '<test-run total="0" passed="0" failed="0" skipped="0" result="Passed" />' }
        Set-Content -LiteralPath $xmlPath -Value $xml -Encoding UTF8
    }
    $exitCode = 0
    if ($script:fakeCase -in @('missing', 'exit')) { $exitCode = 1 }
    return [pscustomobject]@{ HasExited = $true; ExitCode = $exitCode }
}
foreach ($scenario in @('passed', 'zero', 'missing', 'exit')) {
    $script:fakeCase = $scenario
    $didPass = $true
    try { Invoke-UnityTestRun 'EditMode' $scenario 'Example.Fixture' }
    catch { $didPass = $false }
    if ($didPass -ne ($scenario -eq 'passed')) { throw "실행기 판정 오류: $scenario" }
    $receipts = @(Get-ChildItem -LiteralPath $testRoot -Filter "*-$scenario.xml.json")
    if ($receipts.Count -ne 1) { throw "실행 근거 누락: $scenario" }
    $receipt = Get-Content -LiteralPath $receipts[0].FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    $expectedStatus = '실패'
    if ($didPass) { $expectedStatus = '통과' }
    if ($receipt.status -ne $expectedStatus) { throw "실행 근거 상태 오류: $scenario" }
    $script:passedChecks++
}

# 파괴적 명령 가드 훅: 차단해야 할 명령과 통과시켜야 할 일상 명령을 함께 확인한다.
$guardPath = Join-Path $projectRoot '.claude/hooks/Guard-DestructiveCommand.ps1'
$guardCases = [ordered]@{
    'git reset --hard HEAD'                                   = $true
    'git status; git reset --hard'                            = $true
    'git clean -fdx'                                          = $true
    'git push --force origin main'                            = $true
    'git push -f'                                             = $true
    'git rebase -i HEAD~3'                                    = $true
    'Remove-Item -Recurse -Force Library'                     = $true
    'rm -rf ./Temp'                                           = $true
    'Remove-Item "C:\UsingProject\UnityProject\UPlayground\ProjectSettings" -Recurse' = $true
    'del Temp\UnityLockfile'                                  = $true
    'git status --short'                                      = $false
    'git log --oneline -5'                                    = $false
    'git push origin main'                                    = $false
    'git restore --staged Assets/a.cs'                        = $false
    'Remove-Item -LiteralPath output/harness-selftest/Temp/a.xml' = $false
    'rm output/Library/old.txt'                               = $false
    'dotnet build UPlayGround.Actor.csproj --no-restore'      = $false
}
foreach ($guardCommand in $guardCases.Keys) {
    $hookJson = @{ tool_name = 'PowerShell'; tool_input = @{ command = $guardCommand } } | ConvertTo-Json -Compress
    $guardOutput = & $guardPath -InputJson $hookJson
    $isBlocked = [bool]($guardOutput -match '"permissionDecision":"deny"')
    if ($isBlocked -ne $guardCases[$guardCommand]) { throw "가드 판정 오류: $guardCommand" }
    $script:passedChecks++
}
if ($null -ne (& $guardPath -InputJson '{not json')) { throw '가드가 손상 입력을 차단했습니다.' }
$script:passedChecks++

# 공통 지침은 AGENTS.md 하나에 두고 CLAUDE.md가 가져온다. 매 세션 전부 로드되므로 크기를 제한한다.
$claudeText = Get-Content -LiteralPath (Join-Path $projectRoot 'CLAUDE.md') -Raw -Encoding UTF8
if ($claudeText -notmatch '(?m)^@AGENTS\.md\s*$') { throw 'CLAUDE.md가 @AGENTS.md를 가져오지 않습니다.' }
$sizeLimits = [ordered]@{ 'AGENTS.md' = 12KB; 'CLAUDE.md' = 2KB; 'Tools/Harness/README.md' = 6KB; 'Tools/Harness/ROLES.md' = 3KB }
foreach ($limitedFile in $sizeLimits.Keys) {
    $fileBytes = (Get-Item -LiteralPath (Join-Path $projectRoot $limitedFile)).Length
    if ($fileBytes -gt $sizeLimits[$limitedFile]) { throw "$limitedFile 가 상한을 넘었습니다($fileBytes 바이트). 추가하기 전에 뺄 내용을 찾습니다." }
}
$script:passedChecks++

# 위키는 문서를 찾는 색인이다. 판정과 경과가 다시 쌓이면 크기로 드러난다.
foreach ($wikiPage in @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'docs/wiki') -Filter '*.md')) {
    if ($wikiPage.Length -gt 12KB) { throw "위키 페이지가 12KiB를 넘었습니다: docs/wiki/$($wikiPage.Name) ($($wikiPage.Length) 바이트). 판정과 경과는 상태 문서에 두고 주제와 링크만 남깁니다." }
}
$script:passedChecks++

# 경로별 규칙은 paths 머리말이 있어야 필요할 때만 로드된다.
foreach ($ruleFile in @(Get-ChildItem -LiteralPath (Join-Path $projectRoot '.claude/rules') -Filter '*.md')) {
    if ((Get-Content -LiteralPath $ruleFile.FullName -TotalCount 2)[1] -notmatch '^paths:') { throw "규칙 paths 머리말 누락: $($ruleFile.Name)" }
}
$script:passedChecks++

# 지침·스킬·위키의 로컬 링크가 실제 파일을 가리켜야 한다. 끊긴 곳은 한 번에 모아서 알린다.
$linkDocuments = @('AGENTS.md', 'CLAUDE.md', 'Tools/README.md', 'docs/README.md', 'docs/work-status/README.md' | ForEach-Object { Get-Item -LiteralPath (Join-Path $projectRoot $_) })
foreach ($linkFolder in @('Tools/Harness', '.claude/rules', '.claude/agents', '.claude/commands', '.claude/skills', 'docs/wiki', 'Assets/docs/guide')) {
    $linkDocuments += @(Get-ChildItem -LiteralPath (Join-Path $projectRoot $linkFolder) -Filter '*.md' -Recurse)
}
$brokenLinks = @()
foreach ($linkDocument in $linkDocuments) {
    $documentText = [IO.File]::ReadAllText($linkDocument.FullName)
    $documentText = [regex]::Replace($documentText, '(?s)```.*?```', '')
    foreach ($linkMatch in [regex]::Matches($documentText, '\]\(<?([^)#\s>]+)>?(?:#[^)]*)?\)')) {
        $target = [uri]::UnescapeDataString($linkMatch.Groups[1].Value)
        if ($target -match '^[a-z]+:' -or $target -match '[<>*{}]') { continue }
        if (-not (Test-Path -LiteralPath (Join-Path $linkDocument.DirectoryName $target))) {
            $brokenLinks += "$($linkDocument.FullName.Substring($projectRoot.Length + 1)) -> $target"
        }
    }
}
if ($brokenLinks.Count -gt 0) { throw "끊긴 링크 $($brokenLinks.Count)개:`n$($brokenLinks -join "`n")" }
$script:passedChecks++

# 역할 정의: Claude·Codex가 같은 역할을 갖고, 역할 Agent는 다른 Agent를 부르지 않는다.
$claudeRoles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot '.claude/agents') -Filter '*.md' | ForEach-Object { $_.BaseName } | Sort-Object)
$codexRoles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot '.codex/agents') -Filter '*.toml' | ForEach-Object { $_.BaseName.Replace('_', '-') } | Sort-Object)
if (($claudeRoles -join ',') -ne ($codexRoles -join ',')) { throw "역할 정의 불일치: Claude=$($claudeRoles -join ',') Codex=$($codexRoles -join ',')" }
foreach ($roleName in $claudeRoles) {
    $claudeAgentText = Get-Content -LiteralPath (Join-Path $projectRoot ".claude/agents/$roleName.md") -Raw -Encoding UTF8
    if ($claudeAgentText -notmatch '(?m)^disallowedTools:.*\bAgent\b') { throw "역할 Agent의 중첩 위임이 열려 있습니다: $roleName" }
}
$script:passedChecks++

Get-ChildItem -LiteralPath $testRoot -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
Remove-Item -LiteralPath $testRoot
Write-Output "하네스 자체 검사 $script:passedChecks 개 통과. Unity 실행 없음."
