; Bộ cài TaiNhanh. Cài cho riêng người dùng hiện tại nên không hỏi quyền quản trị.
Unicode true
!include MUI2.nsh
!include LogicLib.nsh
!define PB "1.1.0"
!define GO "Software\Microsoft\Windows\CurrentVersion\Uninstall\TaiNhanh"
Name "TaiNhanh"
OutFile "${DICH}"
InstallDir "$LOCALAPPDATA\Programs\TaiNhanh"
InstallDirRegKey HKCU "Software\TaiNhanh" "ThuMuc"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
VIProductVersion "1.1.0.0"
VIAddVersionKey /LANG=1066 "ProductName" "TaiNhanh"
VIAddVersionKey /LANG=1066 "FileDescription" "Bộ cài TaiNhanh"
VIAddVersionKey /LANG=1066 "FileVersion" "${PB}"
VIAddVersionKey /LANG=1066 "LegalCopyright" "TaiNhanh"

!define MUI_ICON "${NGUON}\..\src\app.ico"
!define MUI_UNICON "${NGUON}\..\src\app.ico"
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_TEXT "Mở TaiNhanh và gắn tiện ích vào trình duyệt"
!define MUI_FINISHPAGE_RUN_FUNCTION MoSauCai
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Vietnamese"

Function .onInit
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 393295
    MessageBox MB_YESNO|MB_ICONEXCLAMATION "TaiNhanh cần .NET Framework 4.6 trở lên (Windows 10/11 có sẵn). Máy này chưa có, vẫn tiếp tục cài?" /SD IDYES IDYES +2
    Abort
  ${EndIf}
FunctionEnd

Function MoSauCai
  Exec '"$INSTDIR\TaiNhanh.exe" --huong-dan'
FunctionEnd

Section "TaiNhanh (bắt buộc)" SecChinh
  SectionIn RO
  ${If} ${FileExists} "$INSTDIR\TaiNhanh.exe"
    DetailPrint "Đóng bản đang chạy..."
    ExecWait '"$INSTDIR\TaiNhanh.exe" --thoat'
    Sleep 500
  ${EndIf}
  SetOutPath "$INSTDIR"
  File "${NGUON}\TaiNhanh.exe"
  SetOutPath "$INSTDIR\TienIch\chrome"
  File "${NGUON}\TienIch\chrome\*.*"
  SetOutPath "$INSTDIR\TienIch\firefox"
  File "${NGUON}\TienIch\firefox\*.*"
  SetOutPath "$INSTDIR"
  ExecWait '"$INSTDIR\TaiNhanh.exe" --dang-ky'
  WriteUninstaller "$INSTDIR\GoCai.exe"
  CreateShortcut "$SMPROGRAMS\TaiNhanh.lnk" "$INSTDIR\TaiNhanh.exe"
  WriteRegStr HKCU "Software\TaiNhanh" "ThuMuc" "$INSTDIR"
  WriteRegStr HKCU "${GO}" "DisplayName" "TaiNhanh"
  WriteRegStr HKCU "${GO}" "DisplayVersion" "${PB}"
  WriteRegStr HKCU "${GO}" "Publisher" "TaiNhanh"
  WriteRegStr HKCU "${GO}" "DisplayIcon" "$INSTDIR\TaiNhanh.exe"
  WriteRegStr HKCU "${GO}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${GO}" "UninstallString" '"$INSTDIR\GoCai.exe"'
  WriteRegStr HKCU "${GO}" "QuietUninstallString" '"$INSTDIR\GoCai.exe" /S'
  WriteRegDWORD HKCU "${GO}" "NoModify" 1
  WriteRegDWORD HKCU "${GO}" "NoRepair" 1
  WriteRegDWORD HKCU "${GO}" "EstimatedSize" 400
SectionEnd

Section "Biểu tượng trên màn hình"
  CreateShortcut "$DESKTOP\TaiNhanh.lnk" "$INSTDIR\TaiNhanh.exe"
SectionEnd

Section "Khởi động cùng Windows"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "TaiNhanh" '"$INSTDIR\TaiNhanh.exe" --khay'
SectionEnd

Section "Uninstall"
  ExecWait '"$INSTDIR\TaiNhanh.exe" --thoat'
  Sleep 500
  ExecWait '"$INSTDIR\TaiNhanh.exe" --huy-dang-ky'
  ; Chỉ xoá đúng những tệp bộ cài đã đặt, không đụng tới tệp người dùng để chung thư mục.
  Delete "$INSTDIR\TaiNhanh.exe"
  !include "${NGUON}\go-tienich.nsh"
  RMDir "$INSTDIR\TienIch\chrome"
  RMDir "$INSTDIR\TienIch\firefox"
  RMDir "$INSTDIR\TienIch"
  Delete "$INSTDIR\GoCai.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\TaiNhanh.lnk"
  Delete "$DESKTOP\TaiNhanh.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "TaiNhanh"
  DeleteRegKey HKCU "${GO}"
  DeleteRegKey HKCU "Software\TaiNhanh"
  MessageBox MB_YESNO|MB_ICONQUESTION "Xoá luôn danh sách tải và cài đặt? Các tệp đã tải vẫn được giữ." /SD IDNO IDNO giu
  Delete "$LOCALAPPDATA\TaiNhanh\*.json"
  Delete "$LOCALAPPDATA\TaiNhanh\*.bak"
  Delete "$LOCALAPPDATA\TaiNhanh\*.tmp"
  Delete "$LOCALAPPDATA\TaiNhanh\dagan-*.txt"
  Delete "$LOCALAPPDATA\TaiNhanh\kenh.txt"
  Delete "$LOCALAPPDATA\TaiNhanh\loi.log"
  RMDir "$LOCALAPPDATA\TaiNhanh"
  giu:
SectionEnd
