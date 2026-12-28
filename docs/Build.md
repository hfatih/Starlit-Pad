# Windows derleme ve paketleme

Windows x64 üzerinde [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) kur. USB aygıtı veya SDTech Options kurulumu gerekmez. HidSharp 2.6.4 bağımlılığı NuGet üzerinden alınır.

## Uygulamayı çalıştır

```powershell
dotnet run --project StarlitPad.csproj
```

Normal açılışta uygulama bağlı cihazları tarar. USB bağlantısı açmadan test için aşağıdaki komutları depo kökünde çalıştır. Testler yeni bir dizine ekran görüntüleri ve rapor yazar. Bu klasörü paylaşma.

```powershell
dotnet build -c Release
if ($LASTEXITCODE) { throw 'Build failed' }
$testDir = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
$process = Start-Process -FilePath (Resolve-Path 'bin/Release/net10.0-windows/StarlitPad.exe').Path -WorkingDirectory $testDir.FullName -ArgumentList '--check-offline' -WindowStyle Hidden -Wait -PassThru
Get-Content (Join-Path $testDir.FullName 'offline-check.txt')
if ($process.ExitCode) { throw 'Test failed' }
```

## Sürüm paketleri

PowerShell 7 ve [NSIS 3](https://nsis.sourceforge.io/) ile temiz bir çalışma kopyasında çalıştır. Sürüm numarası proje dosyasından okunur.

```powershell
./package.ps1 -MakeNSIS 'C:\Program Files (x86)\NSIS\makensis.exe'
```

Betik bağımsız Windows x64 uygulamasını derler, çevrimdışı testleri çalıştırır ve yalnızca uygulamayı, kılavuzu ve lisans bildirimlerini paketler. GitHub sürümüne `dist` altındaki şu üç dosya eklenir.

- `Starlit-Pad-Setup.exe` geçerli Windows hesabına kurar ve Başlat menüsüne kısayol ekler. Kaldırma işlemi yerel profilleri ve yedekleri korur.
- `Starlit-Pad-Portable.zip` aynı uygulamayı içerir. Her iki sürüm de yerel ayarlar için aynı Windows kullanıcı klasörünü kullanır.
- `SHA256SUMS.txt` iki paketin SHA-256 özetlerini içerir. İndirdikten sonra `Get-FileHash .\Starlit-Pad-Setup.exe -Algorithm SHA256` ile karşılaştırabilirsin.

## Build on Windows

Install the .NET 10 SDK. Run the build and offline test commands above from the repository root. For both Windows packages, use PowerShell 7 and NSIS 3. The packaging script runs the same offline tests before packaging. Only the two archives and checksum file in `dist` are intended for release. Keep all test directories private.
