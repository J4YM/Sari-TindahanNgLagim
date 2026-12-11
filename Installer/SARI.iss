; Inno Setup script for the Windows installer of SARI.
;
; How to use it:
;   1. In Unity: Tindahan > Build Windows EXE   (the files go to Builds\Windows)
;   2. Open this file in Inno Setup and press F9 (Build > Compile)
;   3. The installer is written to Builds\Installer\SARI-Setup-<version>.exe

#define MyName      "SARI"
#define MyVersion   "0.1.0"          ; change this for every new release
#define MyPublisher "RAVEN STUDIOS"
#define MyExe       "SARI.exe"
#define BuildDir    "..\Builds\Windows"

; Stop with a clear message if the game has not been built yet.
#ifnexist BuildDir + "\" + MyExe
  #error Builds\Windows\SARI.exe is missing. In Unity, run Tindahan > Build Windows EXE first.
#endif

[Setup]
; AppId tells Windows that a newer setup is the same game, so it updates instead of installing twice.
; Never change it.
AppId={{8F3B6A52-1C47-4E9B-A7D2-5E0C9B4F7A31}
AppName={#MyName}
AppVersion={#MyVersion}
AppPublisher={#MyPublisher}

; Installs for the current user, so no administrator password is needed (handy on school PCs).
; The player can still choose "all users" on the first window.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\{#MyName}
DisableProgramGroupPage=yes

; The Unity build is 64-bit.
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

OutputDir=..\Builds\Installer
OutputBaseFilename={#MyName}-Setup-{#MyVersion}
Compression=lzma2/max
SolidCompression=yes

; Looks
WizardStyle=modern
SetupIconFile=SARI.ico
WizardImageFile=wizard-side.bmp
WizardSmallImageFile=wizard-small.bmp
DisableWelcomePage=no
UninstallDisplayIcon={app}\{#MyExe}
UninstallDisplayName={#MyName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Everything Unity built, except the debug folders it marks as "do not ship".
Source: "{#BuildDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion; Excludes: "*_DoNotShip,*_ButDontShipItWithYourGame"

[InstallDelete]
; When updating, remove the old game data first so no stale files are left behind.
; Saved games are not here (they are in AppData\LocalLow), so they are kept.
Type: filesandordirs; Name: "{app}\SARI_Data"
Type: filesandordirs; Name: "{app}\MonoBleedingEdge"

[Icons]
Name: "{autoprograms}\{#MyName}"; Filename: "{app}\{#MyExe}"
Name: "{autodesktop}\{#MyName}"; Filename: "{app}\{#MyExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyExe}"; Description: "{cm:LaunchProgram,{#MyName}}"; Flags: nowait postinstall skipifsilent
