# Yerelleştirme Dosyaları (`languages/`)

**Usemi File Converter**, tüm arayüz metinlerini bu dizindeki JSON dil dosyalarından okur.

## Mevcut Diller

| Dosya | Dil | Not |
| --- | --- | --- |
| `en-US.json` | English (US) | Referans ve yedek (fallback) dil |
| `tr-TR.json` | Türkçe (TR) | Tam çeviri |
| `de-DE.json` | Deutsch (DE) | Tam çeviri |
| `fr-FR.json` | Français (FR) | Tam çeviri |

## Yeni Bir Dil Ekleme

1. `en-US.json` dosyasını `<kültür-kodu>.json` olarak kopyalayın (örneğin `es-ES.json`).
2. JSON **anahtarlarını değiştirmeden** yalnızca değerleri çevirin.
3. Dosyayı **UTF-8 (BOM olmadan)** biçiminde kaydedin.
4. Yeni kültür kodunu `src/Usemi.FileConverter.Infrastructure/Localization/JsonLocalizationService.cs` içindeki `AvailableLanguages` listesine ekleyin.
5. Bir Pull Request açın ve çevirinin insan tarafından gözden geçirilip geçirilmediğini belirtin.

## Eksik Anahtar Davranışı

Herhangi bir dil dosyasında eksik olan bir anahtar, çalışma zamanında otomatik olarak `en-US.json` dosyasındaki karşılığına geri döner.
