#ifndef AppVersion
  #define AppVersion "0.1.0-beta.3"
#endif
#define AstreisAppId "{{4D709700-3164-4E7F-9FEC-EA305A131FE6}"
#ifndef AppPublishDir
  #error Pass AppPublishDir to the Inno Setup compiler.
#endif

[Setup]
AppId={#AstreisAppId}
AppName=Astreis
AppVersion={#AppVersion}
UninstallDisplayName=Astreis
AppPublisher=Zenvired
VersionInfoDescription=Astreis Setup
VersionInfoProductName=Astreis
AppPublisherURL=https://github.com/Zenvired/Astreis-Win-Installer
AppUpdatesURL=https://github.com/Zenvired/Astreis-Win-Installer/releases
DefaultDirName={autopf}\Astreis
UsePreviousAppDir=yes
DefaultGroupName=Astreis
DisableDirPage=yes
DisableProgramGroupPage=yes
SetupIconFile=Setup\Assets\Astreis.ico
WizardStyle=modern light windows11 hidebevels
WizardBackColor=$00E6ECF3
UninstallDisplayIcon={app}\Astreis.exe
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
CloseApplications=no
RestartApplications=no
Compression=lzma2/max
SolidCompression=yes
OutputBaseFilename=Astreis.Install

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "{#AppPublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,*.dbg,*.map"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "Setup\Assets\SolarPearl.png"; DestDir: "{app}\Assets\Installer"; Flags: ignoreversion

[Icons]
Name: "{commonprograms}\Astreis"; Filename: "{app}\Astreis.exe"; WorkingDir: "{app}"
Name: "{commondesktop}\Astreis"; Filename: "{app}\Astreis.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Code]
function ShowRemovalConfirmation: Boolean;
var
  Form: TSetupForm;
  Artwork: TBitmapImage;
  Title, Description: TNewStaticText;
  CancelButton, RemoveButton: TNewButton;
  ArtworkPath: String;
begin
  Form := CreateCustomForm(500, 284, True, True);
  try
    Form.Caption := 'Astreis';
    Form.CenterOnShow := True;
    Form.Color := $00E6ECF3;

    Artwork := TBitmapImage.Create(Form);
    Artwork.Parent := Form;
    Artwork.SetBounds(ScaleX(246), ScaleY(20), ScaleX(234), ScaleY(197));
    Artwork.Stretch := True;
    ArtworkPath := ExpandConstant('{app}\Assets\Installer\SolarPearl.png');
    if FileExists(ArtworkPath) then
      Artwork.PngImage.LoadFromFile(ArtworkPath);

    Title := TNewStaticText.Create(Form);
    Title.Parent := Form;
    Title.Left := ScaleX(22);
    Title.Top := ScaleY(55);
    Title.Font.Size := 18;
    Title.Font.Color := $00151A21;
    Title.Font.Style := [fsBold];
    Title.Caption := 'Remove Astreis?';

    Description := TNewStaticText.Create(Form);
    Description.Parent := Form;
    Description.AutoSize := False;
    Description.WordWrap := True;
    Description.SetBounds(ScaleX(23), ScaleY(97), ScaleX(202), ScaleY(74));
    Description.Font.Color := $00515B66;
    Description.Caption := 'Astreis and its shortcuts will be removed. Your settings and saved reports will stay.';

    CancelButton := TNewButton.Create(Form);
    CancelButton.Parent := Form;
    CancelButton.SetBounds(ScaleX(279), ScaleY(236), ScaleX(92), ScaleY(31));
    CancelButton.Caption := 'Cancel';
    CancelButton.Cancel := True;
    CancelButton.Default := True;
    CancelButton.ModalResult := mrCancel;
    Form.ActiveControl := CancelButton;

    RemoveButton := TNewButton.Create(Form);
    RemoveButton.Parent := Form;
    RemoveButton.SetBounds(ScaleX(380), ScaleY(236), ScaleX(100), ScaleY(31));
    RemoveButton.Caption := '&Remove';
    RemoveButton.ModalResult := mrOk;
    Result := Form.ShowModal = mrOk;
  finally
    Form.Free;
  end;
end;

function InitializeUninstall: Boolean;
begin
  Result := True;
  if ExpandConstant('{param:ASTREISUI|0}') = '1' then
    Result := ShowRemovalConfirmation;
end;

procedure InitializeUninstallProgressForm;
begin
  UninstallProgressForm.Caption := 'Astreis';
  UninstallProgressForm.PageNameLabel.Caption := 'Removing Astreis';
  UninstallProgressForm.PageDescriptionLabel.Caption := 'Removing the application and its shortcuts.';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  UninstallKey, UninstallCommand: String;
begin
  if CurStep = ssPostInstall then begin
    DeleteFile(ExpandConstant('{app}\Astreis.UI.exe'));
    DeleteFile(ExpandConstant('{app}\Astreis.UI.dll'));
    DeleteFile(ExpandConstant('{app}\Astreis.UI.deps.json'));
    DeleteFile(ExpandConstant('{app}\Astreis.UI.runtimeconfig.json'));
  end;
  if CurStep = ssDone then begin
    UninstallKey := ExpandConstant('Software\Microsoft\Windows\CurrentVersion\Uninstall\{#AstreisAppId}_is1');
    UninstallCommand := AddQuotes(ExpandConstant('{uninstallexe}')) + ' /SILENT /NORESTART /ASTREISUI=1';
    if not RegWriteStringValue(HKLM64, UninstallKey, 'UninstallString', UninstallCommand) then
      Log('Could not register the custom removal window. The default uninstaller remains available.');
  end;
end;
