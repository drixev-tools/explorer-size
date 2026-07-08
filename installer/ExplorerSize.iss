; Inno Setup script for the OPTIONAL Explorer Size installer (fallback distribution).
;
; The primary distribution is the portable zip produced by build/publish.ps1. Use this
; installer only for environments that prefer a managed install (Start Menu entry, uninstall
; support). It simply lays down the already self-contained published output, so no runtime
; prerequisites are required on the target machine.
;
; Build steps:
;   1. Publish first:  ./build/publish.ps1 -Runtimes win-x64
;   2. Compile:        iscc installer/ExplorerSize.iss
;   The compiled setup .exe is written to dist/installer.

#define AppName "Explorer Size"
#define AppVersion "0.2.0"
#define AppExe "ExplorerSize.exe"
#define PublishDir "..\src\ExplorerSize.App\bin\Release\net9.0-windows10.0.19041.0\win-x64\publish"

[Setup]
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\ExplorerSize
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\dist\installer
OutputBaseFilename=ExplorerSize-{#AppVersion}-setup
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequiredOverridesAllowed=dialog
SetupIconFile=..\src\ExplorerSize.App\Assets\AppIcon.ico

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent
