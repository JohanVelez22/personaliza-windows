; Instalador de WolfCore Engine (Inno Setup 6).
; Lo compila publicar.yml:  iscc /DVersion=0.7.0 /DOrigen=<carpeta publicada> WolfCoreEngine.iss
#ifndef Version
  #define Version "0.0.0"
#endif
#ifndef Origen
  #define Origen "..\..\publish\PersonalizaWindows"
#endif

[Setup]
AppId={{6E0F3B1C-7A55-4C1B-9B7E-57A1F0C0DE01}
AppName=WolfCore Engine
AppVersion={#Version}
AppVerName=WolfCore Engine {#Version}
AppPublisher=WolfCore Engine
AppPublisherURL=https://github.com/JohanVelez22/personaliza-windows
AppSupportURL=https://github.com/JohanVelez22/personaliza-windows/issues
DefaultDirName={autopf}\WolfCore Engine
DefaultGroupName=WolfCore Engine
DisableProgramGroupPage=yes
; Por usuario: no pide permisos de administrador; quien quiera puede instalar para todos.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputDir=salida
OutputBaseFilename=WolfCoreEngine-instalador-x64
SetupIconFile=..\..\src\PersonalizaWindows\Assets\icono.ico
UninstallDisplayIcon={app}\WolfCoreEngine.exe
UninstallDisplayName=WolfCore Engine
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "{#Origen}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\WolfCore Engine"; Filename: "{app}\WolfCoreEngine.exe"
Name: "{autodesktop}\WolfCore Engine"; Filename: "{app}\WolfCoreEngine.exe"; Tasks: escritorio

[Run]
Filename: "{app}\WolfCoreEngine.exe"; Description: "Abrir WolfCore Engine"; Flags: nowait postinstall skipifsilent

[Code]
var
  OpcionApp, OpcionEscritorio, OpcionTodo: TNewRadioButton;
  Argumentos: String;

{ Antes de desinstalar se pregunta qué quitar. Las tres opciones:
  1) Solo la app.  2) La app y devolver el escritorio a como estaba.
  3) Lo anterior y además desinstalar los programas que WolfCore instaló y no estaban antes. }
function InitializeUninstall(): Boolean;
var
  Ventana: TSetupForm;
  Titulo, Nota: TNewStaticText;
  Aceptar, Cancelar: TNewButton;
begin
  Result := True;
  Argumentos := '';
  if UninstallSilent then exit;

  Ventana := CreateCustomForm(ScaleX(480), ScaleY(300), False, False);
  try
    Ventana.Caption := 'Desinstalar WolfCore Engine';

    Titulo := TNewStaticText.Create(Ventana);
    Titulo.Parent := Ventana;
    Titulo.Left := ScaleX(16);
    Titulo.Top := ScaleY(16);
    Titulo.Width := Ventana.ClientWidth - ScaleX(32);
    Titulo.AutoSize := False;
    Titulo.WordWrap := True;
    Titulo.Height := ScaleY(36);
    Titulo.Caption := '¿Qué quieres quitar? Tus plantillas propias se conservan por si vuelves a instalar.';

    OpcionApp := TNewRadioButton.Create(Ventana);
    OpcionApp.Parent := Ventana;
    OpcionApp.Left := ScaleX(16);
    OpcionApp.Top := ScaleY(60);
    OpcionApp.Width := Ventana.ClientWidth - ScaleX(32);
    OpcionApp.Height := ScaleY(22);
    OpcionApp.Caption := 'Solo la app (tu escritorio se queda como está ahora)';
    OpcionApp.Checked := True;

    OpcionEscritorio := TNewRadioButton.Create(Ventana);
    OpcionEscritorio.Parent := Ventana;
    OpcionEscritorio.Left := ScaleX(16);
    OpcionEscritorio.Top := ScaleY(92);
    OpcionEscritorio.Width := Ventana.ClientWidth - ScaleX(32);
    OpcionEscritorio.Height := ScaleY(22);
    OpcionEscritorio.Caption := 'La app y devolver el escritorio a como estaba antes de WolfCore';

    OpcionTodo := TNewRadioButton.Create(Ventana);
    OpcionTodo.Parent := Ventana;
    OpcionTodo.Left := ScaleX(16);
    OpcionTodo.Top := ScaleY(124);
    OpcionTodo.Width := Ventana.ClientWidth - ScaleX(32);
    OpcionTodo.Height := ScaleY(22);
    OpcionTodo.Caption := 'Todo: lo anterior y los programas que WolfCore instaló';

    Nota := TNewStaticText.Create(Ventana);
    Nota.Parent := Ventana;
    Nota.Left := ScaleX(32);
    Nota.Top := ScaleY(150);
    Nota.Width := Ventana.ClientWidth - ScaleX(48);
    Nota.AutoSize := False;
    Nota.WordWrap := True;
    Nota.Height := ScaleY(60);
    Nota.Caption := 'Solo se quitan los programas que no tenías antes de usar WolfCore (por ejemplo Rainmeter, Lively o Windhawk). Lo que ya tenías no se toca.';

    Aceptar := TNewButton.Create(Ventana);
    Aceptar.Parent := Ventana;
    Aceptar.Caption := 'Desinstalar';
    Aceptar.Width := ScaleX(110);
    Aceptar.Height := ScaleY(28);
    Aceptar.Left := Ventana.ClientWidth - ScaleX(16 + 110 + 8 + 90);
    Aceptar.Top := Ventana.ClientHeight - ScaleY(44);
    Aceptar.ModalResult := mrOk;
    Aceptar.Default := True;

    Cancelar := TNewButton.Create(Ventana);
    Cancelar.Parent := Ventana;
    Cancelar.Caption := 'Cancelar';
    Cancelar.Width := ScaleX(90);
    Cancelar.Height := ScaleY(28);
    Cancelar.Left := Ventana.ClientWidth - ScaleX(16 + 90);
    Cancelar.Top := Ventana.ClientHeight - ScaleY(44);
    Cancelar.ModalResult := mrCancel;
    Cancelar.Cancel := True;

    Ventana.ActiveControl := Aceptar;
    if Ventana.ShowModal() <> mrOk then
    begin
      Result := False;
      exit;
    end;

    if OpcionEscritorio.Checked then
      Argumentos := ' --restaurar'
    else if OpcionTodo.Checked then
      Argumentos := ' --restaurar --quitar-programas';
  finally
    Ventana.Free();
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Codigo: Integer;
begin
  { Antes de borrar los archivos: la app restaura lo pedido y limpia sus datos (salvo plantillas propias). }
  if CurUninstallStep = usUninstall then
  begin
    UninstallProgressForm.StatusLabel.Caption := 'Dejando tu escritorio en orden…';
    Exec(ExpandConstant('{app}\WolfCoreEngine.exe'), '--desinstalar' + Argumentos, '', SW_HIDE, ewWaitUntilTerminated, Codigo);
  end;
end;
