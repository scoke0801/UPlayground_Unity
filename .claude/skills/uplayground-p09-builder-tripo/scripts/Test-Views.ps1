[CmdletBinding()]
param([Parameter(Mandatory)][string]$Folder)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

# 파일 형식과 중복만 검사한다. 시선과 코 방향은 네 장을 직접 확인한다.
$views = foreach ($side in 'front','left','back','right') {
    $file = Get-Item -LiteralPath (Join-Path $Folder "$side.png")
    $image = [System.Drawing.Image]::FromFile($file.FullName)
    try {
        if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) {
            throw "PNG 형식이 아닙니다. $($file.Name)"
        }
        [pscustomobject]@{
            View = $side
            Size = "$($image.Width)x$($image.Height)"
            Bytes = $file.Length
            SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        }
    } finally {
        $image.Dispose()
    }
}
if (($views.Size | Sort-Object -Unique | Measure-Object).Count -ne 1) {
    throw "방향별 해상도가 다릅니다. $($views.Size -join ', ')"
}
if (($views.SHA256 | Sort-Object -Unique | Measure-Object).Count -ne 4) {
    throw '내용이 동일한 방향 파일이 있습니다.'
}
$views
