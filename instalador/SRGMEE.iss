; =====================================================================
; SRGMEE - instalador para Windows (Inno Setup 6)
;
; Antes de compilar este ficheiro, corra .\instalador\publicar.ps1
; (ele publica a aplicação para instalador\publicado e chama o Inno Setup).
;
; O que o instalador faz:
;  - instala a aplicação em C:\Program Files\SRGMEE (já traz o .NET);
;  - cria atalhos no menu Iniciar (e, se pedido, no ambiente de trabalho);
;  - pede os dados de ligação ao MySQL e grava-os em
;    C:\ProgramData\SRGMEE\appsettings.local.json (só na primeira instalação);
;  - copia os scripts da base de dados para C:\Program Files\SRGMEE\database;
;  - cria o desinstalador (Definições > Aplicações).
; =====================================================================

#define AppName "SRGMEE"
#define AppVersion "1.0.0"
#define AppExe "SRGMEE.Desktop.exe"

[Setup]
AppId={{6D3F1C2A-8B4E-4F7A-9C1D-2E5B7A9F0C31}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=PAP - Gestão de Material Eletrónico Escolar
AppComments=Sistema de Requisição e Gestão de Material Eletrónico Escolar
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=saida
OutputBaseFilename=SRGMEE-Setup-{#AppVersion}
SetupIconFile=..\SRGMEE.Desktop\Recursos\srgmee.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
MinVersion=10.0
CloseApplications=yes

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\Portuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Dirs]
Name: "{commonappdata}\SRGMEE"

[Files]
Source: "publicado\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "publicado\appsettings.example.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\database\0*.sql"; DestDir: "{app}\database"; Flags: ignoreversion
Source: "..\database\README.md"; DestDir: "{app}\database"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autoprograms}\{#AppName} - configurar ligação à base de dados"; Filename: "{sys}\notepad.exe"; Parameters: """{commonappdata}\SRGMEE\appsettings.local.json"""
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
var
  DbPage: TInputQueryWizardPage;

function ConfigPath: String;
begin
  Result := ExpandConstant('{commonappdata}\SRGMEE\appsettings.local.json');
end;

procedure InitializeWizard;
begin
  DbPage := CreateInputQueryPage(wpSelectTasks,
    'Ligação à base de dados',
    'Servidor MySQL onde foi criada a base de dados srgmee.',
    'Use os dados definidos ao correr os scripts da pasta database. A palavra-passe é a do utilizador srgmee_app (script 04). ' +
    'Se ainda não tem a palavra-passe, deixe-a em branco. Pode alterar estes dados mais tarde no atalho «SRGMEE - configurar ligação à base de dados».');
  DbPage.Add('Servidor:', False);
  DbPage.Add('Porta:', False);
  DbPage.Add('Base de dados:', False);
  DbPage.Add('Utilizador MySQL:', False);
  DbPage.Add('Palavra-passe:', True);
  DbPage.Values[0] := 'localhost';
  DbPage.Values[1] := '3306';
  DbPage.Values[2] := 'srgmee';
  DbPage.Values[3] := 'srgmee_app';
end;

{ Numa atualização a configuração já existe: não se volta a perguntar. }
function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = DbPage.ID) and FileExists(ConfigPath);
end;

{ Estes caracteres partiriam a linha de ligação ou o ficheiro JSON. }
function HasForbiddenChars(const S: String): Boolean;
begin
  Result := (Pos(';', S) > 0) or (Pos('"', S) > 0) or (Pos('''', S) > 0) or (Pos('\', S) > 0);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  I, Port: Integer;
begin
  Result := True;
  { Numa instalação silenciosa ninguém pode corrigir os campos: não validar, }
  { senão o instalador ficaria a repetir a página para sempre.              }
  if (CurPageID <> DbPage.ID) or WizardSilent then Exit;

  { A palavra-passe (campo 4) pode ficar em branco: nesse caso não se grava }
  { a configuração e a aplicação explica no ecrã de entrada o que falta.    }
  for I := 0 to 3 do
    if Trim(DbPage.Values[I]) = '' then
    begin
      MsgBox('Preencha o servidor, a porta, a base de dados e o utilizador.', mbError, MB_OK);
      Result := False;
      Exit;
    end;

  Port := StrToIntDef(Trim(DbPage.Values[1]), 0);
  if (Port < 1) or (Port > 65535) then
  begin
    MsgBox('A porta tem de ser um número entre 1 e 65535 (normalmente 3306).', mbError, MB_OK);
    Result := False;
    Exit;
  end;

  for I := 0 to 4 do
    if HasForbiddenChars(DbPage.Values[I]) then
    begin
      MsgBox('Os campos não podem conter os caracteres ; " '' ou \.', mbError, MB_OK);
      Result := False;
      Exit;
    end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Lines: TArrayOfString;
begin
  if CurStep <> ssPostInstall then Exit;
  if FileExists(ConfigPath) then Exit;
  { Sem palavra-passe (por exemplo, numa instalação silenciosa) não se escreve }
  { nada: a aplicação explica no ecrã de entrada o que falta configurar.      }
  if DbPage.Values[4] = '' then Exit;

  SetArrayLength(Lines, 5);
  Lines[0] := '{';
  Lines[1] := '  "ConnectionStrings": {';
  Lines[2] := '    "Srgmee": "Server=' + Trim(DbPage.Values[0]) +
              ';Port=' + Trim(DbPage.Values[1]) +
              ';Database=' + Trim(DbPage.Values[2]) +
              ';User ID=' + Trim(DbPage.Values[3]) +
              ';Password=' + DbPage.Values[4] + '"';
  Lines[3] := '  }';
  Lines[4] := '}';
  SaveStringsToUTF8File(ConfigPath, Lines, False);
end;
