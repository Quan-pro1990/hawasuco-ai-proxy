@echo off
setlocal EnableDelayedExpansion
title Cai dat Zalo OA Tra cuu hoa don

:: ---- 1. Tu xin quyen Administrator (bam dup la chay) ----
net session >nul 2>&1
if %errorlevel% neq 0 (
  echo Dang xin quyen Administrator, bam Yes neu Windows hoi...
  powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
  exit /b
)

cd /d "%~dp0"
echo ==================================================
echo   CAI DAT ZALO OA TRA CUU HOA DON - MOT LAN CHAY
echo ==================================================
echo.

:: ---- 2. Node.js ----
set "NODE_DIR=%ProgramFiles%\nodejs"
where node >nul 2>&1
if %errorlevel% neq 0 set "PATH=%NODE_DIR%;%PATH%"
where node >nul 2>&1
if %errorlevel% neq 0 (
  echo [1/6] Chua co Node.js, dang cai tu winget ^(mat khoang 1-2 phut^)...
  winget install -e --id OpenJS.NodeJS.LTS --silent --accept-package-agreements --accept-source-agreements
  set "PATH=%NODE_DIR%;%PATH%"
)
where node >nul 2>&1
if %errorlevel% neq 0 goto :loi_node
for /f "delims=" %%n in ('where node') do (
  if not defined NODE_EXE set "NODE_EXE=%%n"
)
echo [1/6] Node.js OK: !NODE_EXE!

:: ---- 3. Thu vien ----
echo [2/6] Dang cai thu vien...
call npm install --omit=dev --no-audit --no-fund
if %errorlevel% neq 0 goto :loi

if not exist data mkdir data

:: ---- 4. Cau hinh .env (chi hoi lan dau) ----
if exist ".env" (
  echo [3/6] Da co file .env, giu nguyen cau hinh cu.
  goto :sau_env
)
echo [3/6] Nhap cau hinh lan dau ^(co the copy-paste roi Enter^):
echo.
echo  - Dia chi HTTPS cong khai cua may chu, vd https://tracuu.tencongty.vn
set /p "PUBLIC_BASE_URL=> "
echo  - App ID cua Zalo App
set /p "ZALO_APP_ID=> "
echo  - Secret Key cua Zalo App
set /p "ZALO_SECRET_KEY=> "
echo  - Refresh token cua OA
set /p "ZALO_REFRESH_TOKEN=> "
echo  - ID template ZNS da duyet ^(de trong neu chua co^)
set /p "ZNS_TEMPLATE_ID=> "
echo.

for /f %%i in ('powershell -NoProfile -Command "[guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')"') do set "LINK_SECRET=%%i"

>  .env echo PORT=3000
>> .env echo PUBLIC_BASE_URL=!PUBLIC_BASE_URL!
>> .env echo ZALO_APP_ID=!ZALO_APP_ID!
>> .env echo ZALO_SECRET_KEY=!ZALO_SECRET_KEY!
>> .env echo ZALO_OA_ID=3108780914212871878
>> .env echo ZALO_REFRESH_TOKEN=!ZALO_REFRESH_TOKEN!
>> .env echo ZALO_TOKEN_FILE=./data/zalo_tokens.json
>> .env echo LINK_SECRET=!LINK_SECRET!
>> .env echo LINK_TTL_HOURS=24
>> .env echo STORE_FILE=./data/lienket.json
>> .env echo CONGNO_SOURCE=file
>> .env echo CONGNO_FILE=./data/congno.json
>> .env echo ZNS_TEMPLATE_ID=!ZNS_TEMPLATE_ID!
>> .env echo MAX_MA_KH=10
>> .env echo NGAYSEGUI=5
>> .env echo NGAYSEGUILANHAI=20
>> .env echo GIOGUILANHAI=8
echo Da tao file .env ^(khoa LINK_SECRET duoc tu sinh^).

:sau_env
findstr /b /c:"QLKH_SERVER=" .env >nul 2>&1
if %errorlevel% equ 0 goto :sau_qlkh
echo.
echo [3b] Ket noi CSDL QLKH: lay tu cau hinh cu.
echo  - Duong dan file Web.config cua he thong cu ^(keo tha file vao cua so roi Enter; de trong de bo qua^):
set "WEBCFG="
set /p "WEBCFG=> "
set "WEBCFG=!WEBCFG:"=!"
if defined WEBCFG powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0lay-ket-noi-cu.ps1" -WebConfig "!WEBCFG!" -EnvFile ".env"
:sau_qlkh
:: ---- 5. Doc lich tu .env ----
set "NGAY1=5"
set "NGAY2=20"
set "GIO=8"
for /f "tokens=1,* delims==" %%a in ('findstr /b /c:"NGAYSEGUI=" .env') do set "NGAY1=%%b"
for /f "tokens=1,* delims==" %%a in ('findstr /b /c:"NGAYSEGUILANHAI=" .env') do set "NGAY2=%%b"
for /f "tokens=1,* delims==" %%a in ('findstr /b /c:"GIOGUILANHAI=" .env') do set "GIO=%%b"
if !GIO! lss 10 set "GIO=0!GIO!"
for /f "tokens=1,* delims==" %%a in ('findstr /b /c:"PORT=" .env') do set "PORT=%%b"
if not defined PORT set "PORT=3000"

:: ---- 6. File chay nen (co duong dan node day du) ----
> chay-dich-vu.cmd echo @echo off
>> chay-dich-vu.cmd echo cd /d "%%~dp0"
>> chay-dich-vu.cmd echo :vong
>> chay-dich-vu.cmd echo "!NODE_EXE!" --env-file=.env server.js ^>^> data\dich-vu.log 2^>^&1
>> chay-dich-vu.cmd echo echo [%%date%% %%time%%] Dich vu dung, khoi dong lai sau 5 giay ^>^> data\dich-vu.log
>> chay-dich-vu.cmd echo ping -n 6 127.0.0.1 ^>nul
>> chay-dich-vu.cmd echo goto vong

> chay-thongbao.cmd echo @echo off
>> chay-thongbao.cmd echo cd /d "%%~dp0"
>> chay-thongbao.cmd echo "!NODE_EXE!" --env-file=.env scripts\thongbao.js --dot %%1 ^>^> data\thongbao.log 2^>^&1

:: ---- 7. Dang ky tac vu tu dong ----
echo [4/6] Dang ky dich vu chay nen khi may khoi dong...
schtasks /Create /F /TN "ZaloOA-TraCuu-DichVu" /TR "\"%~dp0chay-dich-vu.cmd\"" /SC ONSTART /RU SYSTEM /RL HIGHEST
if %errorlevel% neq 0 goto :loi

echo [5/6] Dang ky lich gui thong bao: ngay %NGAY1% va %NGAY2% hang thang, luc %GIO%:00...
schtasks /Create /F /TN "ZaloOA-ThongBao-Lan1" /TR "\"%~dp0chay-thongbao.cmd\" 1" /SC MONTHLY /D %NGAY1% /ST %GIO%:00 /RU SYSTEM /RL HIGHEST
if %errorlevel% neq 0 goto :loi
schtasks /Create /F /TN "ZaloOA-ThongBao-Lan2" /TR "\"%~dp0chay-thongbao.cmd\" 2" /SC MONTHLY /D %NGAY2% /ST %GIO%:00 /RU SYSTEM /RL HIGHEST
if %errorlevel% neq 0 goto :loi

:: ---- 8. Chay dich vu va kiem tra ----
echo [6/6] Khoi dong dich vu va kiem tra...
schtasks /Run /TN "ZaloOA-TraCuu-DichVu" >nul 2>&1
ping -n 8 127.0.0.1 >nul
set "MA="
for /f %%c in ('curl -s -o nul -w "%%{http_code}" http://127.0.0.1:!PORT!/health') do set "MA=%%c"

echo.
if "!MA!"=="200" (
  echo ==================================================
  echo   CAI DAT XONG. Dich vu dang chay tren cong !PORT!.
  echo ==================================================
  echo.
  echo Con lai phai lam ben ngoai may nay (xem README.md):
  echo  1. Tro ten mien HTTPS ve may chu va chuyen tiep cong 443 vao cong !PORT!.
  echo  2. Khi Zalo OA co webhook, dat Webhook URL = !PUBLIC_BASE_URL!/zalo/webhook
  echo.
) else (
  echo Dich vu chua tra loi ^(ma: !MA!^). Xem file data\dich-vu.log de biet loi.
)
pause
exit /b 0

:loi_node
echo.
echo LOI: Khong cai duoc Node.js. Hay tai va cai thu cong tu https://nodejs.org ^(ban LTS^), roi chay lai file nay.
pause
exit /b 1

:loi
echo.
echo LOI: Buoc tren bi loi. Chup man hinh nay gui cho nguoi ho tro.
pause
exit /b 1
