@echo off
rem Chạy trực tiếp bằng Python (không cần build). Cần Python 3.9+ và đã cài requirements.txt.
python dtc_gui.py
if errorlevel 1 pause
