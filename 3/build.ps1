# Bien dich TinhLuong.exe bang trinh bien dich C# co san trong Windows (.NET Framework 4.x). Khong can Visual Studio.
# Dong phan mem truoc khi chay (file .exe dang mo thi bi khoa).
# -KiemTra: bien dich va chay bo kiem tra cach tinh, khong dung toi TinhLuong.exe.
param([switch]$KiemTra)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $root 'src'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'Khong tim thay csc.exe cua .NET Framework 4' }

$files = @(Get-ChildItem $src -Filter *.cs | ForEach-Object { $_.FullName })
$refs = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll', 'System.Xml.dll',
          'System.IO.Compression.dll', 'System.IO.Compression.FileSystem.dll') | ForEach-Object { "/r:$_" }
$chung = @('/nologo', '/optimize+', '/codepage:65001', '/warn:4', "/win32manifest:$(Join-Path $src 'app.manifest')",
           "/resource:$(Join-Path $src 'logo.png'),TinhLuong.logo.png", "/resource:$(Join-Path $src 'app.ico'),TinhLuong.app.ico")

if ($KiemTra) {
    $out = Join-Path $env:TEMP 'TinhLuong.KiemTra.exe'
    & $csc $chung /target:exe "/out:$out" /main:TinhLuong.KiemTra $refs $files (Join-Path $root 'kiemtra\KiemTra.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Bien dich that bai' }
    & $out
    exit $LASTEXITCODE
}
$out = Join-Path $root 'TinhLuong.exe'
& $csc $chung /target:winexe "/out:$out" "/win32icon:$(Join-Path $src 'app.ico')" /main:TinhLuong.Program $refs $files
if ($LASTEXITCODE -ne 0) { throw 'Bien dich that bai' }
"Da tao: $out"
