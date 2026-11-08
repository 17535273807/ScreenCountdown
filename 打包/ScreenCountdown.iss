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
; 卸载/覆盖安装时自动检测并关闭正在运行的程序
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "chinese"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务:"

[Files]
; 先自行执行 dotnet publish(输出到 bin\Release\...\publish\win-x64),再编译本脚本
; 打包整个 publish 目录(排除 pdb),兼容单文件与非单文件发布布局
Source: "..\ScreenCountdown\bin\Release\net10.0-windows10.0.19041.0\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

[Icons]
Name: "{group}\屏幕倒计时"; Filename: "{app}\ScreenCountdown.exe"
Name: "{group}\卸载屏幕倒计时"; Filename: "{uninstallexe}"
Name: "{userdesktop}\屏幕倒计时"; Filename: "{app}\ScreenCountdown.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ScreenCountdown.exe"; Description: "立即运行屏幕倒计时"; Flags: nowait postinstall skipifsilent

; 卸载时先结束正在运行的程序,再清理自启动注册表项,避免开机报"应用程序被修改"
[UninstallRun]
Filename: "taskkill.exe"; Parameters: "/F /IM ScreenCountdown.exe"; Flags: runhidden; RunOnceId: "KillApp"
Filename: "reg.exe"; Parameters: "DELETE HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v ScreenCountdown /f"; Flags: runhidden; RunOnceId: "DelAutoStart"

[UninstallDelete]
; 卸载时不删除 %AppData%\ScreenCountdown(保留用户设置)
