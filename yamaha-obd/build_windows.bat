@echo off
rem Đóng gói phần mềm thành một file DocLoiYamaha.exe chạy trực tiếp trên Windows.
rem Chạy file này trong thư mục yamaha-obd, cần Python 3.9+ đã cài sẵn (tick "Add Python to PATH" khi cài).

echo Cai thu vien can thiet...
python -m pip install --upgrade pip
python -m pip install -r requirements.txt pyinstaller
if errorlevel 1 goto loi

echo Dang dong goi...
python -m PyInstaller --noconfirm --onefile --windowed --name DocLoiYamaha dtc_gui.py
if errorlevel 1 goto loi

echo.
echo Xong. File chay nam tai: dist\DocLoiYamaha.exe
echo Ban co the copy file nay sang may khac, khong can cai Python.
pause
exit /b 0

:loi
echo.
echo Co loi khi build. Kiem tra thong bao phia tren.
pause
exit /b 1
