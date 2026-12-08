; Script trình cài đặt cho Inno Setup 6 (miễn phí: https://jrsoftware.org/isinfo.php)
; Đầu vào: dist\DocLoiYamaha.exe (do build_windows.bat tạo ra)
; Đầu ra: dist\CaiDat_DocLoiYamaha.exe (một file, bấm đúp để cài)

[Setup]
AppName=Đọc lỗi xe Yamaha
AppVersion=1.0
AppPublisher=Cá nhân
DefaultDirName={autopf}\DocLoiYamaha
DefaultGroupName=Đọc lỗi xe Yamaha
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=CaiDat_DocLoiYamaha
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\DocLoiYamaha.exe

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Tạo biểu tượng trên màn hình"; GroupDescription: "Biểu tượng:"; Flags: unchecked

[Files]
Source: "..\dist\DocLoiYamaha.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Đọc lỗi xe Yamaha"; Filename: "{app}\DocLoiYamaha.exe"
Name: "{group}\Gỡ cài đặt Đọc lỗi xe Yamaha"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Đọc lỗi xe Yamaha"; Filename: "{app}\DocLoiYamaha.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DocLoiYamaha.exe"; Description: "Mở Đọc lỗi xe Yamaha"; Flags: nowait postinstall skipifsilent
