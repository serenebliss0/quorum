; Inno Setup 6 script for Quorum Course Registration System
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\publish\win-x64"
#endif

[Setup]
AppId={{8D6B4A2F-3E19-4F0C-9A7E-5D2B8C1F4A90}
AppName=Quorum
AppVersion={#AppVersion}
AppVerName=Quorum {#AppVersion}
AppPublisher=SEN201 Group 8
AppPublisherURL=https://github.com/serenebliss0/quorum
DefaultDirName={autopf}\Quorum
DefaultGroupName=Quorum
AllowNoIcons=yes
LicenseFile=..\LICENSE
OutputDir=..\dist
OutputBaseFilename=QuorumSetup-{#AppVersion}-win-x64
SetupIconFile=..\src\Quorum.UI\Assets\quorum.ico
UninstallDisplayIcon={app}\Quorum.UI.exe
WizardStyle=modern
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Quorum"; Filename: "{app}\Quorum.UI.exe"
Name: "{group}\{cm:UninstallProgram,Quorum}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Quorum"; Filename: "{app}\Quorum.UI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Quorum.UI.exe"; Description: "{cm:LaunchProgram,Quorum}"; Flags: nowait postinstall skipifsilent
