# Usemi File Converter

> **Sürüm Durumu:** Beta — Uygulama aktif geliştirme aşamasındadır. Karşılaştığınız hataları ve önerilerinizi GitHub Issues üzerinden bildirebilirsiniz.
>
> **Geliştirme Notu:** Bu proje **Vibe Coding** yaklaşımıyla (yapay zeka destekli geliştirme süreciyle) tasarlanmış ve geliştirilmiştir.

**Usemi File Converter**, **C#**, **.NET 10 LTS**, **Avalonia UI** ve **FluentAvalonia** ile geliştirilmiş, açık kaynaklı, hafif ve çapraz platform (Windows öncelikli, Linux uyumlu) bir medya dönüştürme uygulamasıdır.

Electron, Chromium, WebView, React veya TypeScript kullanmaz. Tamamen yerel C# ve XAML ile çalışır; düşük bellek ve boşta minimum CPU tüketimini hedefler.

---

## Özellikler

- **Video, Ses ve Görsel Dönüştürme:** Gerçek **FFmpeg / FFprobe** motoru üzerinden yüksek uyumluluklu dönüşüm (animasyonlu WebP/GIF koruma ve 256×256 otomatik ölçeklemeli `.ico` çıktısı dahil).
- **Güvenli Süreç Yönetimi:** `ProcessStartInfo.ArgumentList` ile kabuk (shell) enjeksiyonuna kapalı argüman iletimi, geçici dosya + atomik taşıma ve `CancellationToken` ile güvenli iptal.
- **Akıllı FFmpeg Bağımlılık Yönetimi:** Uygulama-yönetimli dizin, paket içi dizin, özel kullanıcı yolu, sistem `PATH` ve bilinen kurulum konumlarını sırayla kontrol eder. Kullanıcının mevcut FFmpeg kurulumunu **asla değiştirmez, güncellemez veya silmez**.
- **Gerçek İlerleme Takibi:** FFmpeg `-progress pipe:1` çıktısından anlık yüzde, dönüşüm hızı ve tahmini kalan süre (ETA) hesaplama.
- **Donanım Hızlandırma Algılama:** NVIDIA NVENC, Intel Quick Sync ve CPU kodlayıcılarının FFmpeg üzerinden gerçek varlık kontrolü; istenen donanım kodlayıcısı mevcut değilse açık uyarı ile CPU kodlayıcısına geri dönüş.
- **Dönüştürme Kuyruğu ve Geçmiş:** Bekleyen, işlenen, tamamlanan, başarısız ve iptal edilen işlerin takibi; yerel **SQLite** veritabanında arama ve yönetim destekli dönüşüm geçmişi.
- **Hazır ve Özel Profiller (Presets):** `Fast`, `Balanced`, `High Quality`, `Maximum Quality`, `Small File Size`, `Original Quality` ve özel JSON profil oluşturma/dışa-içe aktarma.
- **Bağımsız CLI (`usemi-converter`):** GUI ile aynı dönüştürme motorunu paylaşan komut satırı aracı.
- **Modern Arayüz ve Çoklu Dil:** Windows 11 Fluent Design uyumlu Açık, Koyu ve Sistem temaları; Ayarlar'dan kapatılabilen arayüz ve tema geçiş animasyonları; `en-US`, `tr-TR`, `de-DE` ve `fr-FR` dil desteği.
- **İşletim Sistemi Entegrasyonu:**
  - Windows File Explorer sağ tık menüsü (`HKCU`, yönetici izni gerektirmez).
  - Linux KDE Dolphin Service Menu ve GNOME Nautilus betik desteği.

---

## Desteklenen Formatlar

| Kategori | Formatlar |
| --- | --- |
| **Video** | `MP4`, `MKV`, `MOV`, `AVI`, `WEBM`, `WMV`, `FLV`, `M4V`, `MPEG`, `MPG`, `TS`, `3GP` |
| **Ses** | `MP3`, `WAV`, `FLAC`, `AAC`, `M4A`, `OGG`, `OPUS`, `WMA`, `AIFF` |
| **Görsel** | `PNG`, `JPG`, `JPEG`, `WEBP`, `BMP`, `GIF`, `TIFF`, `ICO`, `AVIF` |

> Gerçek kodlayıcı/çözücü desteği, sisteminizde kurulu olan FFmpeg derlemesine göre dinamik olarak doğrulanır.

---

## Gereksinimler

### Çalıştırmak İçin
- **İşletim Sistemi:** Windows 11 x64 veya Linux (`x64` / `ARM64`)
- **Medya Motoru:** Sistemde kurulu **FFmpeg** ve **FFprobe**
  - Windows: `winget install Gyan.FFmpeg`
  - Debian / Ubuntu: `sudo apt install ffmpeg`
  - Fedora: `sudo dnf install ffmpeg`

### Kaynak Koddan Derlemek İçin
- **.NET 10 SDK** (veya `global.json` uyumlu daha yeni bir sürüm)
- **Git**

---

## Kurulum

Hazır paketleri projenin **GitHub Releases** sayfasından indirebilirsiniz.

### Windows
- **Kurulum Sihirbazı:** `UsemiFileConverter-Setup-<sürüm>-win-x64.exe` dosyasını çalıştırın.
- **Taşınabilir (Portable):** `UsemiFileConverter-<sürüm>-win-x64-portable.zip` arşivini açıp `UsemiFileConverter.exe` dosyasını başlatın.

### Linux (Debian / Ubuntu / Linux Mint)
```bash
sudo apt install ./usemi-file-converter_<sürüm>_amd64.deb
```

### Linux (Fedora / RHEL / openSUSE)
```bash
sudo dnf install ./usemi-file-converter-<sürüm>-1.x86_64.rpm
```

---

## CLI Kullanımı

`usemi-converter` aracının bulunduğu klasör `PATH` ortam değişkenine eklendiyse doğrudan terminalden çalıştırılabilir:

```bash
usemi-converter --help
usemi-converter --version
usemi-converter formats
usemi-converter hardware
usemi-converter dependencies --check --info
usemi-converter info input.mp4

# Tekil dönüştürme
usemi-converter convert input.mp4 --to mkv --resolution 1080p --fps 60 --quality high
usemi-converter convert input.wav --to mp3 --output ./converted/
usemi-converter convert input.png --to webp
usemi-converter convert logo.png --to ico

# Toplu (batch) dönüştürme
usemi-converter batch ./videos/ --to mp4 --recursive
```

Ayrıntılı parametre listesi ve çıkış kodları için: [docs/CLI.md](docs/CLI.md)

---

## Kaynak Koddan Derleme

```bash
dotnet restore UsemiFileConverter.sln
dotnet build UsemiFileConverter.sln -c Release
dotnet test UsemiFileConverter.sln -c Release
```

- **Windows `.exe` ve Portable ZIP:**
  ```powershell
  powershell -ExecutionPolicy Bypass -File scripts/build-windows.ps1
  ```
- **Windows Kurulum Sihirbazı (Inno Setup 6 gerektirir):**
  ```powershell
  iscc installer\windows\UsemiFileConverter.iss
  ```
- **Linux `.deb`:**
  ```bash
  ./scripts/build-deb.sh amd64
  ```
- **Linux `.rpm`:**
  ```bash
  ./scripts/build-rpm.sh
  ```

Detaylı derleme ve sorun giderme rehberi: [docs/BUILDING.md](docs/BUILDING.md)

---

## Mimari

```text
UsemiFileConverter/
├── UsemiFileConverter.sln
├── src/
│   ├── Usemi.FileConverter.Core/              # Alan modelleri, format kataloğu, doğrulama, arayüzler
│   ├── Usemi.FileConverter.Infrastructure/    # FFmpeg/FFprobe, SQLite, JSON yapılandırma ve yerelleştirme
│   ├── Usemi.FileConverter.Platform.Windows/  # Windows Explorer (HKCU Shell Verb) entegrasyonu
│   ├── Usemi.FileConverter.Platform.Linux/    # Dolphin / Nautilus entegrasyonu
│   ├── Usemi.FileConverter.CLI/               # Bağımsız CLI (usemi-converter)
│   └── Usemi.FileConverter.App/               # Avalonia UI + FluentAvalonia masaüstü uygulaması
├── tests/                                     # Birim ve entegrasyon testleri (xUnit)
├── languages/                                 # JSON dil dosyaları (en-US, tr-TR, de-DE, fr-FR)
├── installer/                                 # Inno Setup (.iss), .desktop ve RPM .spec dosyaları
├── scripts/                                   # Derleme ve paketleme betikleri
└── docs/                                      # Teknik dokümantasyon
```

Detaylı mimari açıklaması: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

---

## Yerelleştirme

Usemi File Converter, JSON tabanlı merkezi yerelleştirme sistemi kullanır. Yeni bir dil eklemek veya mevcut çevirileri geliştirmek için [languages/README.md](languages/README.md) kılavuzunu inceleyebilirsiniz.

---

## Katkıda Bulunma ve Güvenlik

- Katkı rehberi: [CONTRIBUTING.md](CONTRIBUTING.md)
- Güvenlik politikası: [SECURITY.md](SECURITY.md)
- Değişiklik günlüğü: [CHANGELOG.md](CHANGELOG.md)

---

## Lisans

Bu proje **MIT Lisansı** altında dağıtılmaktadır. Ayrıntılar için [LICENSE](LICENSE) dosyasına bakın.

> **FFmpeg Lisans Notu:** Usemi File Converter, sisteminizde kurulu olan FFmpeg ve FFprobe çalıştırılabilir dosyalarını harici olarak çağırır; bu dosyaları içermez veya değiştirmez. FFmpeg'in lisans koşulları (LGPL/GPL), sisteminizde kurulu olan derleme yapılandırmasına bağlıdır.
