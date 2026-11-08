; 屏幕倒计时 - Inno Setup 安装包脚本
; 使用方法:安装 Inno Setup(https://jrsoftware.org/isdl.php)后,
; 双击本脚本 → 编译,生成的安装包在"安装包"目录下。

[Setup]
AppName=屏幕倒计时
AppVersion=1.0.0
AppPublisher=ScreenCountdown
; 按用户级安装,无需管理员权限(自启动走 HKCU,与程序一致)
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\ScreenCountdown
DefaultGroupName=屏幕倒计时
SetupIconFile=..\ScreenCountdown\Assets\app.ico
UninstallDisplayIcon={app}\ScreenCountdown.exe
OutputDir=安装包
OutputBaseFilename=ScreenCountdownSetup-1.0.0
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes

[Languages]
Name: "chinese"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务:"

[Files]
; 先执行 dotnet publish 生成 publish 目录,再编译本脚本
Source: "..\publish\ScreenCountdown.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\屏幕倒计时"; Filename: "{app}\ScreenCountdown.exe"
Name: "{group}\卸载屏幕倒计时"; Filename: "{uninstallexe}"
Name: "{userdesktop}\屏幕倒计时"; Filename: "{app}\ScreenCountdown.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ScreenCountdown.exe"; Description: "立即运行屏幕倒计时"; Flags: nowait postinstall skipifsilent

; 卸载时清理自启动注册表项,避免开机报"应用程序被修改"
[UninstallRun]
Filename: "reg.exe"; Params: "DELETE HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v ScreenCountdown /f"; Flags: runhidden; RunOnceId: "DelAutoStart"

[UninstallDelete]
; 卸载时不删除 %AppData%\ScreenCountdown(保留用户设置)
