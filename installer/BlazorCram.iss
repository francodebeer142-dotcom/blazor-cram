; The Windows installer for Blazor Cram, built with Inno Setup 6 (the tool VS Code's installer uses).
; It installs for the current user only, so it never asks for administrator rights.
;
; Build: ISCC.exe /DSourceDir=<published app folder> /DWebView2Setup=<MicrosoftEdgeWebview2Setup.exe> BlazorCram.iss
; The workflow in .github/workflows/windows.yml does this and tests the result.

#ifndef SourceDir
  #error Pass /DSourceDir=<the folder dotnet publish wrote the app to>
#endif
#ifndef WebView2Setup
  #error Pass /DWebView2Setup=<path to Microsoft's WebView2 bootstrapper>
#endif

; The version comes from the app itself (Version in src/Cram.App/Cram.App.csproj).
#define VerMajor
#define VerMinor
#define VerRev
#define VerBuild
#expr GetVersionComponents(SourceDir + "\BlazorCram.exe", VerMajor, VerMinor, VerRev, VerBuild)
#define AppVersion Str(VerMajor) + "." + Str(VerMinor) + "." + Str(VerRev)

[Setup]
; Never change AppId: Windows uses it to know a new version replaces the installed one.
AppId={{70be5a89-4cf2-4eb7-b0da-65ac1a326ee1}
AppName=Blazor Cram
AppVersion={#AppVersion}
AppVerName=Blazor Cram {#AppVersion}
AppPublisher=Blazor Cram
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\Blazor Cram
DefaultGroupName=Blazor Cram
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 version 1809, the oldest the app supports (SupportedOSPlatformVersion).
MinVersion=10.0.17763
OutputBaseFilename=BlazorCram-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\BlazorCram.exe
UninstallDisplayName=Blazor Cram
; Close a running Blazor Cram (and its runner) before replacing its files.
CloseApplications=yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#WebView2Setup}"; DestDir: "{tmp}"; DestName: "MicrosoftEdgeWebview2Setup.exe"; Flags: deleteafterinstall; Check: NeedsWebView2

[Icons]
Name: "{autoprograms}\Blazor Cram"; Filename: "{app}\BlazorCram.exe"
Name: "{autodesktop}\Blazor Cram"; Filename: "{app}\BlazorCram.exe"; Tasks: desktopicon

[Run]
Filename: "{tmp}\MicrosoftEdgeWebview2Setup.exe"; Parameters: "/silent /install"; StatusMsg: "Installing Microsoft Edge WebView2 Runtime..."; Check: NeedsWebView2; Flags: waituntilterminated
Filename: "{app}\BlazorCram.exe"; Description: "{cm:LaunchProgram,Blazor Cram}"; Flags: nowait postinstall skipifsilent

; Progress is kept in %LOCALAPPDATA%\BlazorCram, outside the app's folder, so uninstalling
; or upgrading never touches it.

[Code]
// The app draws its window with Microsoft Edge WebView2. Windows 11 has it; most Windows 10
// computers have it through Edge. This is Microsoft's documented check for the runtime.
const
  WebView2Id = '{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

function HasVersion(Root: Integer; Key: String): Boolean;
var
  Version: String;
begin
  Result := RegQueryStringValue(Root, Key, 'pv', Version) and (Version <> '') and (Version <> '0.0.0.0');
end;

function NeedsWebView2: Boolean;
begin
  Result := not (HasVersion(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\' + WebView2Id)
    or HasVersion(HKLM, 'SOFTWARE\Microsoft\EdgeUpdate\Clients\' + WebView2Id)
    or HasVersion(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\' + WebView2Id));
end;
