#define MyAppName "NotchMuse"
#ifndef MyAppVersion
#define MyAppVersion "0.9.0"
#endif
#define MyAppPublisher "NotchMuse"
#define MyAppExeName "NotchMuse.exe"

[Setup]
AppId={{C5A9D0F4-9D5D-4F04-BE7F-5D0AF15C8B4A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\NotchMuse
DefaultGroupName=NotchMuse
OutputDir=..\artifacts\release
OutputBaseFilename=NotchMuse-Windows-Setup
Compression=lzma2/ultra64
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
SetupIconFile=..\assets\NotchMuse.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
WizardStyle=modern
DisableProgramGroupPage=yes

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式 (Create a desktop shortcut)"; GroupDescription: "附加任务 (Additional icons):"

[Files]
Source: "..\artifacts\release\portable\NotchMuse.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\NotchMuse"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\NotchMuse"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "立即启动 NotchMuse (Launch NotchMuse)"; Flags: nowait postinstall skipifsilent
