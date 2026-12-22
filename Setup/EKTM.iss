; =====================================================================
;  Elektronik Kelepçe Takip Merkezi · Inno Setup kurulum betiği
;  Derlemek için: Setup\build-setup.bat dosyasını çalıştırın
;  (önce uygulamayı "publish" klasörüne yayınlar, sonra setup.exe üretir)
; =====================================================================

#define AppName "Elektronik Kelepçe Takip Merkezi"
#define AppShortName "EKTM"
#define AppVersion "1.0.0"
#define AppPublisher "Cena İsmail · Fırat Üniversitesi"
#define AppExe "ElektronikKelepceTakip.exe"

[Setup]
AppId={{6F1D9C52-3B7A-4C2E-9E48-1A7B2C5D8E01}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppComments=YMH219 Nesne Tabanlı Programlama dönem projesi
DefaultDirName={autopf}\{#AppShortName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
; Yönetici izni istemeden, kullanıcının kendi klasörüne kurulur.
; Böylece uygulama veritabanını (kelepce.db) kendi klasörüne yazabilir.
PrivilegesRequired=lowest
OutputDir=Output
OutputBaseFilename=EKTM_Setup_{#AppVersion}
SetupIconFile=..\Assets\ektm.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek seçenekler:"

[Files]
; Yayınlanan uygulamanın tüm dosyaları.
; appsettings.json KESİNLİKLE dahil edilmez: içinde kişisel Gemini API anahtarı var.
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "appsettings.json,kelepce.db*,*.pdb"
; Yapay zekâ özelliğini kullanmak isteyenler için boş örnek ayar dosyası
Source: "..\appsettings.example.json"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\{#AppName} kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Uygulamayı şimdi başlat"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Kaldırırken çalışma sırasında oluşan veritabanı da silinsin
Type: files; Name: "{app}\kelepce.db*"
