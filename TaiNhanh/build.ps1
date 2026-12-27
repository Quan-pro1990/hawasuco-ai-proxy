# Tao TaiNhanh-Setup.exe tren Windows. Bien dich bang csc.exe co san; dong goi can NSIS 3 (https://nsis.sourceforge.io).
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$src = Join-Path $root 'src'; $dung = Join-Path $root 'dung'
if (Test-Path $dung) { Remove-Item $dung -Recurse -Force }
New-Item -ItemType Directory $dung | Out-Null
$files = @(Get-ChildItem $src -Filter *.cs | ForEach-Object { $_.FullName })
$refs = 'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Web.Extensions.dll', 'System.Security.dll' | ForEach-Object { "/r:$_" }
& $csc /nologo /target:winexe /optimize+ /codepage:65001 "/out:$dung\TaiNhanh.exe" "/win32manifest:$src\app.manifest" "/win32icon:$src\app.ico" "/resource:$src\app.ico,TaiNhanh.app.ico" $refs $files
if ($LASTEXITCODE -ne 0) { throw 'Bien dich that bai' }
$go = @()
foreach ($t in 'chrome', 'firefox') {
  $d = Join-Path $dung "TienIch\$t"
  New-Item -ItemType Directory $d | Out-Null
  Copy-Item (Join-Path $root 'tienich\chung\*') $d
  Copy-Item (Join-Path $root "tienich\$t\manifest.json") $d
  $go += Get-ChildItem $d | ForEach-Object { 'Delete "$INSTDIR\TienIch\' + $t + '\' + $_.Name + '"' }
}
$go | Set-Content (Join-Path $dung 'go-tienich.nsh') -Encoding ASCII
$nsis = "${env:ProgramFiles(x86)}\NSIS\makensis.exe"
if (-not (Test-Path $nsis)) { "Da tao $dung\TaiNhanh.exe. Cai NSIS 3 roi chay lai de tao bo cai."; return }
& $nsis /V2 /INPUTCHARSET UTF8 "/DNGUON=$dung" "/DDICH=$root\TaiNhanh-Setup.exe" (Join-Path $root 'caidat\caidat.nsi')
if ($LASTEXITCODE -ne 0) { throw 'Dong goi that bai' }
"Da tao: $root\TaiNhanh-Setup.exe"
