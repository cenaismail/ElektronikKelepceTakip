<p align="center">
  <img src="docs/logo.png" width="80" alt="EKTM logosu">
</p>

<h1 align="center">Elektronik Kelepçe Bölge Tabanlı Adli Takip Sistemi</h1>

<p align="center">
  <b>Elektronik Kelepçe Takip Merkezi (EKTM)</b> · Olay yaşanmadan müdahale<br>
  C# · .NET 10 · WinForms · DevExpress · SQLite · EF Core · Google Gemini
</p>

<p align="center">
  <img src="docs/screenshots/02_canli_harita_kart.png" alt="Canlı harita ve kişi kartı" width="900">
</p>

> **Tüm veriler kurgusaldır.** Kişi adları, TC kimlik numaraları, telefonlar ve konumlar gerçek kişilere ait değildir.
> TC numaraları bilerek resmî doğrulama algoritmasına uymayan `1000000000X` biçimindedir.

---

## Proje hakkında

Türkiye'de uzaklaştırma kararı bulunan kişilerin mağdura yaklaşıp yaklaşmadığı elektronik kelepçeyle izleniyor.
Ancak kadın cinayetlerinin önemli bir kısmı, koruma kararı zaten verilmişken yaşanıyor: kişi mağdura yaklaşıyor
ve haber geç geliyor ya da hiç gelmiyor.

Bu proje, izleme merkezindeki görevlinin ekranını tasarlıyor. Amaç ihlali kayda geçirmek değil, **ihlal olmadan**
görevliyi ve mağduru uyarmak. Sistem 6284 sayılı Kanun kapsamındaki mağdur korumasını merkeze alır; denetimli
serbestlik ve adli kontrol kapsamındaki kişiler (ör. çocuk istismarı suçlarında okul ve park gibi yasaklı bölgeler) de kapsamdadır.

YMH219 Nesne Tabanlı Programlama dersi dönem projesi olarak geliştirilmiştir.

## Özellikler

**Canlı harita**
- İzlenen kişiler, mağdurlar, yasaklı bölgeler (daire / dikdörtgen) ve görevlinin sorumluluk alanı tek ekranda
- Kişiye tıklayınca harita üzerinde açılan kart: mağdura mesafe, durum, pil ve müdahale butonları
- Ekip yönlendirme, mağduru / kişiyi arama, ikaz, alan dışına çıkan kişiyi komşu birime devretme
- Haritadaki kartta mağdurun sadece baş harfleri, telefon numaraları maskeli

**Kademeli alarm sistemi**
- 3 seviye (Bilgi, Uyarı, Kritik) ve 10 alarm türü: mağdura yaklaşma, mesafe ihlali, yasaklı bölge, sorumluluk alanı,
  düşük pil, sinyal kaybı, kelepçeye müdahale, mağdurun panik butonu
- Aynı durum için tekrar tekrar alarm açılmaz; durum bitince alarm kapanır
- Sesli bildirim ve sol menüde kritik alarm sayacı
- Tehlike yükseldiğinde **mağdura otomatik uyarı SMS'i** (simülasyon)

**Yapay zekâ destekli risk değerlendirmesi**
- **Puanı kod hesaplar, yapay zekâ yorumlar.** Tedbir kararı, ihlaller, son 24 saatteki yaklaşmalar, kelepçe müdahalesi gibi
  etkenler açık kurallarla puana dönüşür; Google Gemini bu puanı görevli için yorumlar.
- Gizlilik: yapay zekâya isim değil sadece baş harfler gider; TC ve telefon hiç gönderilmez.
- Google'ın sunucuları yoğunsa önce tekrar dener, sonra yedek modele geçer; internet yoksa çevrimdışı kural tabanlı yoruma döner.

**Yönetim ekranları ve raporlar**
- İzlenenler, mağdurlar, tedbir kararları ve bölgeler için ekle / düzenle / sil
- DevExpress tablolarında arama, sıralama, sütuna göre gruplama ve Excel (.xlsx) çıktısı
- Süresi dolan veya 7 gün içinde bitecek tedbir kararları renkle işaretlenir
- Tüm alarm ve müdahalelerin zaman çizelgesi (Kayıtlar)
- **PDF raporlar:** dönem raporu (ortalama müdahale süresi dahil) ve kişi risk raporu

**Güvenlik**
- Şifreler PBKDF2-SHA256 (100.000 tekrar, tuz) ile özetlenerek saklanır
- 3 hatalı denemede hesap 5 dakika kilitlenir; hata mesajı sicil mi şifre mi yanlış olduğunu belli etmez
- Tüm işlemler görevli ve zaman bilgisiyle kayıt altına alınır

## Ekran görüntüleri

| Giriş | Alarmlar ve mağdura giden mesajlar |
|---|---|
| ![Giriş](docs/screenshots/01_giris.png) | ![Alarmlar](docs/screenshots/03_alarmlar_ve_sms.png) |
| **Yapay zekâ risk değerlendirmesi** | **İzlenenler (suç türüne göre gruplanmış)** |
| ![Risk](docs/screenshots/04_risk_degerlendirmesi_gemini.png) | ![İzlenenler](docs/screenshots/05_izlenenler_gruplama.png) |
| **Tedbir kararları** | **Kayıtlar** |
| ![Tedbir](docs/screenshots/06_tedbir_kararlari.png) | ![Kayıtlar](docs/screenshots/07_kayitlar.png) |
| **Raporlar** | **PDF: Kişi risk raporu** |
| ![Raporlar](docs/screenshots/08_raporlar.png) | ![PDF](docs/screenshots/10_pdf_risk_raporu.png) |

## Mimari

Proje dört katmandan oluşur. Bağımlılık yönü tek yönlüdür: **Arayüz → Servisler → Veri → Çekirdek**.

```
ElektronikKelepceTakip            Arayüz: formlar, sayfalar, harita, PDF belgeleri
├── ElektronikKelepceTakip.Services   İş mantığı: alarm kuralları, simülasyon, yapay zekâ, raporlar
├── ElektronikKelepceTakip.Data       EF Core + SQLite, migration'lar, generic Repository
└── ElektronikKelepceTakip.Core       Varlık sınıfları, enum'lar, şifre özetleme
```

### Kullanılan nesne tabanlı programlama kavramları

| Kavram | Projedeki örneği |
|---|---|
| Kapsülleme | `MonitoredPerson.TcNo` ve `BatteryLevel`, `ProtectionOrder.MinDistanceMeters` geçersiz değeri kabul etmez |
| Soyut sınıf ve kalıtım | `RestrictedZone` → `CircleZone`, `RectangleZone` (mesafeyi her şekil kendi hesaplar); `ReportDocumentBase` → iki PDF raporu |
| Interface | `IAlarmRule` (6 alarm kuralı), `IRiskAssessmentService`, `INotificationService`, `IRepository<T>` |
| Çok biçimlilik | `PageBase.Title` ve `OnPageShown`; alarm motoru kuralların hangisi olduğunu bilmeden hepsini çalıştırır |
| Generic yapılar | `Repository<T>`, `CrudPageBase<T>` (4 yönetim ekranı tek altyapıyı kullanır), `AddField<TControl>` |
| Decorator | `FallbackRiskAssessmentService`: Gemini'yi sarar, hata olursa çevrimdışı servise geçer |
| Olaylar (event) | `SimulationService.AlarmRaised`, `Ticked`; harita, alarm paneli ve bildirimler bunlara abone olur |

## Kurulum

### Hazır kurulum dosyasıyla

[Releases](../../releases) sayfasından `EKTM_Setup_1.0.0.exe` dosyasını indirip çalıştırın.
Yönetici izni gerekmez; .NET'in ayrıca kurulu olması gerekmez. İlk açılışta veritabanı demo verileriyle oluşturulur.

### Kaynak koddan

**Gerekenler:** Visual Studio 2026 (.NET 10), lisanslı DevExpress WinForms 26.1

```bash
git clone https://github.com/cenaismail/ElektronikKelepceTakip.git
```

Çözümü Visual Studio'da açıp çalıştırın. Veritabanı (`kelepce.db`) ilk çalıştırmada kendiliğinden oluşturulur.

Kurulum dosyasını üretmek için [Inno Setup](https://jrsoftware.org/isdl.php) kurulu olmalıdır:
`Setup\build-setup.bat` dosyasını çalıştırın; sonuç `Setup\Output` klasörüne yazılır.

### Demo hesapları

| Sicil no | Şifre | Görevli |
|---|---|---|
| 128456 | Demo123! | Komiser Ayşe Yılmaz |
| 130211 | Demo123! | Başkomiser Ahmet Demir |

### Yapay zekâ (isteğe bağlı)

Risk değerlendirmesi anahtar olmadan da çalışır (çevrimdışı yorum). Google Gemini'yi kullanmak için:

1. [Google AI Studio](https://aistudio.google.com)'dan ücretsiz bir API anahtarı alın.
2. `appsettings.example.json` dosyasını `appsettings.json` adıyla kopyalayıp anahtarı yazın
   (ya da anahtarı `GEMINI_API_KEY` ortam değişkenine koyun).

`appsettings.json` `.gitignore`'dadır ve kurulum dosyasına dahil edilmez; anahtarınız paylaşılmaz.

### Demoyu kullanma

Canlı harita'da **Simülasyonu başlat**'a basın, bir kişiye tıklayıp kartını açın ve üst çubuktaki **Demo** menüsünden
bir senaryo seçin: mağdura yaklaştır, alanı terk ettir, sinyali kes, kelepçeyi kes, panik butonu.
**Demoyu sıfırla** her şeyi başlangıç konumuna döndürür.

## Kullanılan teknolojiler

- **C# / .NET 10**, Windows Forms
- **DevExpress WinForms** (GridControl, LayoutControl, AccordionControl, editörler, WXI teması)
- **SQLite + Entity Framework Core 10** (code-first, migration'lar)
- **QuestPDF** (PDF raporlar, Community lisansı)
- **Google Gemini API** (REST, `gemini-3.8-flash`, yedek `gemini-3.5-flash-lite`)
- **Inno Setup** (kurulum dosyası)

## Yapay zekâ kullanımı

Bu projenin geliştirilmesinde Anthropic'in Claude asistanından kapsamlı olarak yararlanılmıştır. Projenin konusu,
amacı ve özellik kararları geliştiriciye aittir; kodun önemli bir bölümü yapay zekâ ile birlikte yazılmış, geliştirici
tarafından incelenmiş, test edilmiş ve projeye entegre edilmiştir. Ayrıntılı beyan proje raporunda yer almaktadır.

## Geliştirici

**Cena İsmail** · Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği

Proje yürütücüleri: Dr. Öğr. Üyesi V. Cem Baydoğan, Arş. Gör. Beyzanur Durmuş

YMH219 Nesne Tabanlı Programlama · Aralık 2026
