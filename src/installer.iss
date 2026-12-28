; Packs the published Windows app into one setup file that adds it to the Start menu.
; It installs for the current user only, so it never asks for an administrator password.
; release.yml runs this from the repository root:
;   ISCC.exe /DVersion=1.0.0 src\installer.iss

#ifndef Version
  #define Version "1.0.0"
#endif

[Setup]
; Never change AppId. It's how an update finds the copy that is already installed.
AppId={{8FDAC50B-5F3D-48B0-99E7-97FB387E94CA}
AppName=PC Evaluator
AppVersion={#Version}
AppPublisher=usivagna
AppPublisherURL=https://github.com/usivagna/pc-eval
MinVersion=10.0.19041
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
DefaultDirName={autopf}\PC Evaluator
DisableDirPage=yes
DisableProgramGroupPage=yes
WizardStyle=modern dynamic
SetupIconFile=..\publish\windows\appicon.ico
UninstallDisplayName=PC Evaluator
UninstallDisplayIcon={app}\PCEval.exe
Compression=lzma2
SolidCompression=yes
OutputDir=..\dist
; No version in the name, so the README can link straight to the newest one.
OutputBaseFilename=PCEval-Setup

[Files]
Source: "..\publish\windows\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\PC Evaluator"; Filename: "{app}\PCEval.exe"

[Run]
Filename: "{app}\PCEval.exe"; Description: "Open PC Evaluator"; Flags: nowait postinstall skipifsilent
