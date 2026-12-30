# Usemi File Converter — Derleme ve Paketleme Kılavuzu (Building Guide)

Bu belge, **Usemi File Converter** uygulamasının Windows (`.exe`, kurulum dosyası, portable ZIP) ve Linux (`.deb`, `.rpm`, portable) için kaynak koddan nasıl derleneceğini adım adım açıklar.

## A. Windows Geliştirme Ortamı

Gereksinimler:
- Windows 11 x64
- .NET 10 SDK (veya `global.json` uyumlu daha yeni SDK)
- Git
- Visual Studio Code + C# Dev Kit (veya Visual Studio 2022/2026)

Kurulum doğrulama:
```powershell
dotnet --info
dotnet --list-sdks
git --version
```

Geri yükleme ve derleme:
```powershell
dotnet restore UsemiFileConverter.sln
dotnet build UsemiFileConverter.sln -c Release
dotnet test UsemiFileConverter.sln -c Release
```

## B. Windows `.exe` ve Taşınabilir Paket

Tek komutla:
```powershell
powershell -ExecutionPolicy Bypass -File scripts/build-windows.ps1
```

Manuel yayınlama (self-contained single-file):
```powershell
dotnet publish src/Usemi.FileConverter.App/Usemi.FileConverter.App.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o artifacts/windows-x64

dotnet publish src/Usemi.FileConverter.CLI/Usemi.FileConverter.CLI.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -o artifacts/windows-x64
```

### Windows Setup `.exe` (Inno Setup)
`dotnet publish` tek başına bir kurulum sihirbazı üretmez. Kurulum paketi için [Inno Setup 6](https://jrsoftware.org/isinfo.php) kurup:
```powershell
iscc installer\windows\UsemiFileConverter.iss
```
Çıktı: `artifacts/UsemiFileConverter-Setup-1.0.0-win-x64.exe`

## C. Linux Derleme

```bash
dotnet restore UsemiFileConverter.sln
dotnet build UsemiFileConverter.sln -c Release
chmod +x scripts/build-linux.sh
./scripts/build-linux.sh x64
# ARM64 için:
./scripts/build-linux.sh arm64
```

## D. Debian `.deb` Paketleme

```bash
sudo apt update
sudo apt install -y dpkg-dev libfontconfig1 libx11-6 libice6 libsm6 libxrandr2 libxi6
chmod +x scripts/build-deb.sh
./scripts/build-deb.sh amd64
```

Çıktı: `artifacts/usemi-file-converter_1.0.0_amd64.deb`

Kurulum ve kaldırma:
```bash
sudo apt install ./artifacts/usemi-file-converter_1.0.0_amd64.deb
sudo apt remove usemi-file-converter
```

## E. RPM Paketleme (`.rpm`)

```bash
sudo dnf install -y rpm-build tar gzip
chmod +x scripts/build-rpm.sh
./scripts/build-rpm.sh
```

Çıktı: `artifacts/usemi-file-converter-1.0.0-1*.x86_64.rpm`

Kurulum ve kaldırma:
```bash
sudo dnf install ./artifacts/usemi-file-converter-1.0.0-1*.x86_64.rpm
sudo dnf remove usemi-file-converter
```

## F. Sorun Giderme

- **`.NET SDK bulunamadı`:** PATH ayarınızı ve `dotnet --list-sdks` çıktısını kontrol edin.
- **Linux'ta pencere açılmıyor:** `libfontconfig1 libx11-6 libice6 libsm6 libxrandr2 libxi6` kütüphanelerinin kurulu olduğundan emin olun.
- **FFmpeg bulunamadı:** Windows'ta `winget install Gyan.FFmpeg`, Ubuntu/Debian'da `sudo apt install ffmpeg`, Fedora'da `sudo dnf install ffmpeg` komutlarıyla kurun veya Ayarlar > FFmpeg Bağımlılıkları bölümünden özel yol girin.
