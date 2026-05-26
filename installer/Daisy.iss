; Inno Setup script for Daisy — DayZ Custom Launcher
; Build the payload first:
;   dotnet publish Daisy.csproj -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=true -o publish-release
; Then compile this script with ISCC.exe to produce release\Daisy-Setup-<version>.exe
; The published payload is self-contained (bundles .NET 8 and the Windows App SDK),
; so the installed app has NO external prerequisites.

#define MyAppName "DayZ Custom Launcher"
#define MyAppShortName "Daisy"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Nazar Taraniuk"
#define MyAppExeName "Daisy.exe"
#define MyAppSourceDir "..\publish-release"

[Setup]
AppId={{E5A3E297-2298-4627-B942-9B0A83A7CEE2}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppShortName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
OutputDir=..\release
OutputBaseFilename=Daisy-Setup-{#MyAppVersion}
SetupIconFile={#MyAppSourceDir}\launcher_icon.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 2004 (build 19041) or newer — required by the Windows App SDK.
MinVersion=10.0.19041
PrivilegesRequired=admin

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#MyAppSourceDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
