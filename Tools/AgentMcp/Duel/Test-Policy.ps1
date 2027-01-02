$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition (Get-Content "$PSScriptRoot/DuelPolicy.cs" -Raw -Encoding UTF8)
$baseline = [DuelPolicy]::new('baseline', 7411)
$expected = @('회피','가드','맞공','회피','가드','회피','맞공','가드')
foreach ($name in 'baseline','beginner','normal','expert') {
    $delay = [single]@{baseline=0.30; beginner=0.48; normal=0.32; expert=0.18}[$name]
    $rate = @{baseline=0; beginner=0.30; normal=0.15; expert=0.04}[$name]
    $a = [DuelPolicy]::new($name, 7411)
    $b = [DuelPolicy]::new($name, 7411)
    if ($a.Ready($delay - 0.001) -or !$a.Ready($delay)) { throw "$name delay" }
    $miss = 0
    for ($i = 0; $i -lt 16000; $i++) {
        $action = $a.Next()
        $original = $expected[$i % 8]
        if ($action -ne $b.Next() -or $baseline.Next() -ne $original) { throw "$name seed" }
        if ($action -eq '실수' -and $original -ne '맞공') { $miss++ }
        elseif ($original -ne $action) { throw "$name order" }
    }
    if ([Math]::Abs($miss / 12000 - $rate) -gt 0.015) { throw "$name rate" }
    "$name $delay $miss/12000"
}
