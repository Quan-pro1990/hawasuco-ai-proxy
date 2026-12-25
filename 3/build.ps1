# Bien dich BaoCaoSXKD.exe bang trinh bien dich C# co san trong Windows (.NET Framework 4.x).
# Khong can cai Visual Studio hay .NET SDK.
# Dung chung ma nguon voi phan mem That thoat nuoc (thu muc ..\2\src): doc/ghi Excel, doc so lieu that thoat.
param([string]$Out)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root 'src'
$chung = Join-Path (Split-Path -Parent $root) '2\src'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Khong tim thay csc.exe cua .NET Framework 4' }

$icon = Join-Path $src 'app.ico'
$logo = Join-Path $src 'logo.png'
foreach ($f in $icon, $logo) { if (-not (Test-Path $f)) { throw "Thieu $f" } }

$out = if ($Out) { $Out } else { Join-Path $root 'BaoCaoSXKD.exe' }
$outDir = Split-Path -Parent $out
if ($outDir -and -not (Test-Path $outDir)) { New-Item -ItemType Directory -Force $outDir | Out-Null }
$files = @(Get-ChildItem $src -Filter *.cs | ForEach-Object { $_.FullName })
# Ma dung chung voi phan mem That thoat nuoc
$files += @('Model.cs', 'BoTinh.cs', 'KhoDuLieu.cs', 'Cap1.cs', 'VungDma.cs', 'So.cs', 'CongThucText.cs', 'NhapExcel.cs', 'XlsxReader.cs', 'XlsxBuilder.cs') | ForEach-Object { Join-Path $chung $_ }
foreach ($f in $files) { if (-not (Test-Path $f)) { throw "Thieu $f" } }
$refs = @('System.dll', 'System.Core.dll', 'System.Data.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll',
          'System.Xml.dll', 'System.Xml.Linq.dll',
          'System.IO.Compression.dll', 'System.IO.Compression.FileSystem.dll') | ForEach-Object { "/r:$_" }

& $csc /nologo /target:winexe /optimize+ /codepage:65001 /warn:4 "/out:$out" "/win32manifest:$(Join-Path $src 'app.manifest')" "/win32icon:$icon" "/resource:$logo,BaoCaoSXKD.logo.png" "/resource:$icon,BaoCaoSXKD.app.ico" "/resource:$(Join-Path $src 'vadulieu-2026-12.txt'),BaoCaoSXKD.vadulieu-2026-12.txt" "/resource:$(Join-Path $src 'thatthoat-dma-mau.xml'),BaoCaoSXKD.thatthoat-dma-mau.xml" "/resource:$(Join-Path $src 'so-phat-ra-mau.xml'),BaoCaoSXKD.so-phat-ra-mau.xml" $refs $files
if ($LASTEXITCODE -ne 0) { throw 'Bien dich that bai' }
"Da tao: $out"
