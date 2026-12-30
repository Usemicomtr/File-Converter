# Görsel Varlıklar ve Simgeler (`assets/`)

Bu dizin, **Usemi File Converter** projesinin marka kimliği dosyalarını ve platform simgelerini barındırır.

## Dizin Yapısı

```text
assets/
├── branding/
│   ├── logo.png        # Ana uygulama logosu (yüksek çözünürlüklü PNG)
│   └── logo.ico        # Marka simge dosyası (ICO)
└── icons/
    ├── app.ico         # Windows yürütülebilir (.exe) ve pencere simgesi
    └── app.png         # Linux masaüstü girişi (.desktop, .deb, .rpm) simgesi
```

## Uygulamaya Entegrasyon

- `assets/icons/app.ico` dosyası, Windows `.exe` çıktısına `<ApplicationIcon>` ile ve ana pencereye `AvaloniaResource` (`avares://UsemiFileConverter/Assets/app.ico`) olarak gömülür.
- `assets/icons/app.png` dosyası, Linux paketleme ve kaynak kullanımına yönelik uygulama simgesi olarak paketlenir.

## Güncelleme Kuralları

- Dosya adlarını (`app.ico`, `app.png`) değiştirmeden güncelleyin.
- `.ico` dosyalarının en fazla **256×256** piksel çözünürlük içermesi gerekir.
- PNG dosyalarında şeffaf arka plan ve UTF-8 uyumlu dosya adları tercih edin.
