# Harici Bağımlılıklar (`dependencies/`)

Bu dizin, harici medya bağımlılıklarına ilişkin belgeler ve bildirimler (manifest) için ayrılmıştır.

## Önemli Kurallar

- İndirilen veya derlenmiş **FFmpeg / FFprobe** ikili dosyalarını bu depoya **asla** commit etmeyin.
- `.gitignore`, `dependencies/cache/`, `dependencies/downloads/`, `dependencies/ffmpeg/` ve `dependencies/bin/` yollarını otomatik olarak yoksayar.

## Çalışma Zamanı Algılama Sırası

**Usemi File Converter**, çalışma zamanında FFmpeg ve FFprobe dosyalarını şu sırayla arar:

1. Uygulama tarafından yönetilen yerel veri dizini:
   - Windows: `%LOCALAPPDATA%\Usemi\FileConverter\dependencies\ffmpeg`
   - Linux: `$XDG_DATA_HOME/usemi-file-converter/dependencies/ffmpeg`
2. Uygulama çalıştırılabilir dosyasının yanındaki `ffmpeg/` klasörü.
3. Kullanıcının Ayarlar ekranında tanımladığı özel `ffmpeg` / `ffprobe` yolu.
4. Sistem `PATH` ortam değişkeni.
5. Bilinen işletim sistemi kurulum dizinleri (WinGet, Scoop, Chocolatey, `/usr/bin`, `/usr/local/bin`).

> Mevcut sistem FFmpeg kurulumları hiçbir koşulda değiştirilmez, güncellenmez veya silinmez.

Ayrıntılı bilgi için: [docs/FFMPEG.md](../docs/FFMPEG.md)
