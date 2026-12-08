@echo off
rem Đóng gói phần mềm thành:
rem   dist\DocLoiYamaha.exe          : file chạy trực tiếp, không cần cài
rem   dist\CaiDat_DocLoiYamaha.exe   : trình cài đặt một cú bấm (cần Inno Setup 6)
rem Chạy file này trong thư mục yamaha-obd. Cần Python 3.9+ (tick "Add Python to PATH").

echo Cai thu vien can thiet...
python -m pip install --upgrade pip
python -m pip install -r requirements.txt pyinstaller
if errorlevel 1 goto loi

echo Dang dong goi phan mem...
python -m PyInstaller --noconfirm --onefile --windowed --name DocLoiYamaha dtc_gui.py
if errorlevel 1 goto loi

set "ISCC="
for %%V in (7 6) do (
  if exist "%ProgramFiles(x86)%\Inno Setup %%V\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup %%V\ISCC.exe"
  if exist "%ProgramFiles%\Inno Setup %%V\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup %%V\ISCC.exe"
)

if "%ISCC%"=="" goto khongcoinno

echo Dang tao trinh cai dat...
"%ISCC%" "installer\DocLoiYamaha.iss"
if errorlevel 1 goto loi

echo.
echo Xong. Gui file dist\CaiDat_DocLoiYamaha.exe cho nguoi dung. Bam dup de cai.
pause
exit /b 0

:khongcoinno
echo.
echo Xong file chay: dist\DocLoiYamaha.exe
echo Chua tim thay Inno Setup 6, nen chua tao trinh cai dat.
echo Cai Inno Setup tu https://jrsoftware.org/isinfo.php roi chay lai file nay.
pause
exit /b 0

:loi
echo.
echo Co loi khi build. Kiem tra thong bao phia tren.
pause
exit /b 1
