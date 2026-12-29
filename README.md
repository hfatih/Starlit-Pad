<div align="center">
  <img src="docs/pad.png" width="84" height="84" alt="Starlit Pad">
  <h1>Starlit Pad</h1>
  <p><strong>Makro pad’ini Windows’ta Türkçe düzenle.</strong><br>Tuşları ve düğmeleri ayarla, renkleri önizle, taslağını cihazdaki profille karşılaştır.</p>
  <p>
    <a href="https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Setup.exe"><img alt="Windows x64 için kur" src="https://img.shields.io/badge/Windows_x64-Kurulum_EXE_%E2%86%93-cbf760?style=for-the-badge&amp;labelColor=1b2026"></a>
    <a href="https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Portable.zip"><img alt="Taşınabilir ZIP indir" src="https://img.shields.io/badge/Ta%C5%9F%C4%B1nabilir-ZIP_%E2%86%93-70dbcd?style=for-the-badge&amp;labelColor=1b2026"></a>
  </p>
  <p>
    <a href="https://github.com/hfatih/Starlit-Pad/releases/latest"><img alt="Son sürüm" src="https://img.shields.io/github/v/release/hfatih/Starlit-Pad?label=s%C3%BCr%C3%BCm&amp;style=flat-square&amp;color=cbf760"></a>
    <a href="https://github.com/hfatih/Starlit-Pad/releases"><img alt="İndirme" src="https://img.shields.io/github/downloads/hfatih/Starlit-Pad/total?label=indirme&amp;style=flat-square&amp;color=70dbcd"></a>
    <a href="LICENSE"><img alt="GPL-3.0-only" src="https://img.shields.io/badge/lisans-GPL--3.0--only-9aaeff?style=flat-square"></a>
  </p>
  <p><b>Türkçe</b> · <a href="README.en.md">English</a> · <a href="docs/Kullanim.md">Kullanım kılavuzu</a> · <a href="https://github.com/hfatih/Starlit-Pad/releases/latest/download/SHA256SUMS.txt">SHA-256</a></p>
</div>

![K12HUBN3 üzerinde tuşa özel renkleri gösteren çevrimdışı örnek düzen](docs/aydinlatma.png)

## İlk kullanım

**Windows 10 veya 11 x64** gerekir. [Kurulum EXE’si](https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Setup.exe) Başlat menüsüne kısayol ekler. [Taşınabilir ZIP’i](https://github.com/hfatih/Starlit-Pad/releases/latest/download/Starlit-Pad-Portable.zip) kullanıyorsan arşivi açıp `StarlitPad.exe` dosyasını çalıştır. İki paket de .NET 10 içerir. Uygulama ve kurulum dosyaları imzasızdır.

**Pad olmadan dene** · Modeller → K12HUBN3 (0819:D18A) → **Örnek düzeni aç**. Bir tuşa sağ tıkla, kısayol seç, ardından Aydınlatma sekmesinde rengini değiştir. Bu ekran görüntüleri aynı örnek düzeni gösteriyor.

**Pad bağlıysa** SDTech Options açıksa kapat. Kurulu olması gerekmez. Starlit Pad cihazı salt okunur açar. **Cihaz → Bakım ve kurtarma → Etkin profili yedekle** ile ilk kopyanı al. Yedek o an açık olan profili kapsar.

## Hangi modeller çalışır?

| Model | Okuma ve düzenleme | Cihaza yazma |
|---|---|---|
| **K12HUBN3** · `0819:D18A` · V101 | 12 tuş, 3 düğme, 16 makro yuvası, RGB ve profiller | Deneysel, tek tıkla kayıt |
| Diğer 26 pad düzeni | Çevrimdışı taslak ve deneysel USB okuma | Kapalı |
| 36 ek USB kaydı | Katalog bilgisi | Kapalı |

Aynı ad farklı USB kimliklerinde kullanılabilir. Windows’ta algılanan kimliği **Modeller** sekmesinde kontrol et. [Model listesi](PadModel.cs) · [USB ağacı](docs/Kullanim.md#usb-ağacı)

## Bir tuşu veya düğmeyi değiştir

1. Kare tuşa, düğmenin merkezine veya iki yanındaki oklardan birine tıkla. Her düğmenin sola çevirme, basma ve sağa çevirme işlevleri ayrıdır.
2. İşlevi seç ve üst çubuktaki **Cihaza kaydet** düğmesine bas. Bu tıklama işlemi başlatır. Uygulama etkin profili yedekler, desteklenen tüm değişiklikleri yazar ve geri okur. Ardından doğruladığı ayarları bilgisayardaki aynı profil yuvasına ve o profil için son açtığın veya kaydettiğin JSON dosyasına kaydeder.
3. Birden çok atamayı hazırlıyorsan başka tuşa geçmeden önce **Seçimi uygula** düğmesini kullan. Son seçim için doğrudan **Cihaza kaydet** yeterli. Bilgisayarda bir JSON dosyası oluşturmak için aşağı ok simgesindeki **Dosyaya kaydet** seçeneğini kullan.
4. Yalnız bir atamayı göndermek istersen **Seçimi uygula → Yazmayı incele → Yalnız bu atamayı yaz** yolunu izle.

![Atama düzenleyicisinde seçili tuş ve klavye kısayolu](docs/atamalar.png)

### İstersen yazmadan önce kontrol et

**Farklar → Taslağı denetle** ile eksik makro adımlarını ve boş bağlantıları bul. **Farklar → Tümünü incele** ekranında hedef profili ve gönderilecek değişiklikleri kontrol et. **Değişikliği yaz** düğmesi listedeki sayıyı gösterir. Makrolar, tuşlar, düğmeler ve ışıklar tek onayla sırayla gönderilir. Uygulama işlem bitince salt okumaya döner. **Toplu yazmayı geri al** cihazda önceki ayarlara dönmeyi sağlar. [Kapsam ve kurtarma](docs/Kullanim.md#toplu-yazma)

## Renkler, makrolar ve testler

- **Aydınlatma** bölümünde fırçayla tuşları boya veya palet seç. Cihaz ve taslak **Tuşa özel** modundaysa tek LED değişikliğini ayrıca gönderebilirsin. Efekt 06 önizlemesinde tüm tuşlar sabit yanar. Renk temsilidir.
- **Makrolar** bölümünde klavye ve fare adımlarını kaydet, bekleme sürelerini düzenle ve SDTech JSON dosyalarını içe aktar.
- **Donanım testleri** düğme yönlerini, basıp bırakmayı ve uyumlu tuşları sınar. Test sırasında atanmış medya komutları Windows’ta çalışır.
- **Profiller** bölümünde altı yerel kopya tutabilirsin. Yerel dosyalar, yedekler ve USB raporları özel bilgiler içerebilir. Hata bildirirken bunları paylaşma.

> [!WARNING]
> Bir K12HUBN3 V101 üzerinde tuş ataması, düğme yönü, iki adımlı makro ve tek LED rengi birlikte yazılıp USB’den doğrulandı. Geri almada 4.292 bayt ve altı ışık önayarı başlangıçla eşleşti. Deneme, makroyu çalıştırmayı veya güç kesildikten sonra kalıcılığı kapsamıyor. Önce yedek al. Yazma sırasında kabloyu çıkarma veya profili değiştirme. Uygulama firmware yüklemez.

## Kaynaktan çalıştır

Windows’ta .NET 10 SDK ile depo kökünde `dotnet run --project StarlitPad.csproj` çalıştır. [Paketleme ve çevrimdışı testler](docs/Build.md) için PowerShell 7 ve NSIS 3 gerekir.

Bağımsız bir topluluk projesidir. SDTech Options veya üretici firmware’i dağıtıma dahil değildir. Starlit Pad kaynak kodu [GPL-3.0-only](LICENSE) lisanslıdır. [HidSharp 2.6.4](HidSharp-LICENSE.txt) Apache-2.0 lisansını kullanır. .NET lisansları ve üçüncü taraf bildirimleri Windows paketlerinde bulunur.
