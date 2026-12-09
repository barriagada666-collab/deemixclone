; DeemixClone v1.2.1 — Inno Setup 7.1.1 x64
; Compilado con el instalador oficial verificado: SHA256 8a5a6711c3766a6e5fb74f280ba0e3551e719ce94538d901fdbd1f8f9920b3f0
; Las rutas son relativas al directorio del script (dotnet/installer/), por eso usan ..\..\artifacts.

#define AppName "DeemixClone"
#define AppVersion "1.2.1"
#define AppPublisher "Barriagada666"
#define AppExe "DeemixClone.exe"
#define AppId "{{6C0D2B9E-7C1A-4E3B-9B0C-4F4A7B7E9D11}}"

[Setup]
AppId={#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL=https://github.com/barriagada666-collab/deemixclone
AppSupportURL=https://github.com/barriagada666-collab/deemixclone/issues
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=..\..\artifacts\installer
OutputBaseFilename=DeemixClone_v1.2.1_NET11_SETUP_ZERO_DEPENDENCIES
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupArchitecture=x64
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
DisableProgramGroupPage=yes
AllowNoIcons=yes
CloseApplications=force
AppMutex=DeemixClone
UsePreviousAppDir=yes
MinVersion=10.0
VersionInfoVersion=1.1.2.1
VersionInfoProductName={#AppName}
Uninstallable=yes
CreateUninstallRegKey=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear acceso directo en el escritorio"; GroupDescription: "Accesos directos:"; Flags: unchecked

[Files]
Source: "..\..\artifacts\publish\win-x64\DeemixClone.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autoprograms}\{#AppName}\Desinstalar {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "InstallDir"; ValueData: "{app}"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "Version"; ValueData: "{#AppVersion}"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\{#AppName}"; ValueType: string; ValueName: "DataDir"; ValueData: "{userappdata}\DeemixClone"; Flags: uninsdeletekeyifempty

[Run]
Filename: "{app}\{#AppExe}"; Description: "Iniciar {#AppName}"; Flags: nowait postinstall skipifsilent

; Los datos del usuario en {userappdata}\DeemixClone NO se eliminan al desinstalar.
; No hay [UninstallDelete] sobre esa ruta: se preservan descargas, configuración y logs.
