param(
  [Parameter(Mandatory = $true)][string]$WebConfig,
  [Parameter(Mandatory = $true)][string]$EnvFile
)

# Đọc ConnectionStringQLKH từ Web.config của hệ thống cũ và ghi vào file .env.
# Mật khẩu không được in ra màn hình. Không ghi mật khẩu vào bất kỳ file nào khác.

if (-not (Test-Path -LiteralPath $WebConfig)) {
  Write-Host "Khong tim thay file: $WebConfig"
  exit 2
}

[xml]$xml = Get-Content -LiteralPath $WebConfig -Raw -Encoding UTF8
$node = $xml.configuration.appSettings.add | Where-Object { $_.key -eq 'ConnectionStringQLKH' } | Select-Object -First 1
$cs = if ($node) { $node.value } else { '' }
if (-not $cs) {
  Write-Host 'Khong co ConnectionStringQLKH trong file cau hinh.'
  exit 3
}

function Get-Part([string]$s, [string[]]$names) {
  foreach ($n in $names) {
    $m = [regex]::Match($s, "(?i)(?:^|;)\s*$([regex]::Escape($n))\s*=\s*([^;]*)")
    if ($m.Success) { return $m.Groups[1].Value.Trim() }
  }
  return ''
}

$server = Get-Part $cs @('Data Source', 'Server')
$db     = Get-Part $cs @('Initial Catalog', 'Database')
$user   = Get-Part $cs @('user', 'User ID', 'uid')
$pwd    = Get-Part $cs @('password', 'pwd')

if (-not $server -or -not $db -or -not $user) {
  Write-Host 'Chuoi ket noi thieu may chu, ten CSDL hoac tai khoan.'
  exit 4
}

$lines = @()
if (Test-Path -LiteralPath $EnvFile) {
  $lines = @(Get-Content -LiteralPath $EnvFile -Encoding UTF8 | Where-Object { $_ -notmatch '^QLKH_' })
}
$lines += "QLKH_SERVER=$server"
$lines += "QLKH_DATABASE=$db"
$lines += "QLKH_USER=$user"
$lines += "QLKH_PASSWORD=$pwd"
$lines += 'QLKH_ENCRYPT=false'
$lines += 'QLKH_TRUST_CERT=true'
Set-Content -LiteralPath $EnvFile -Value $lines -Encoding UTF8

Write-Host "Da lay ket noi QLKH: may chu $server, CSDL $db, tai khoan $user (mat khau da an)."
exit 0
