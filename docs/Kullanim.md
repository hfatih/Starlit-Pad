# Starlit Pad kullanım kılavuzu

Türkçe Windows düzenleyicisi. SDINNOVATION SIDE-KEYBOARD K12HUBN3, USB 0819:D18A ve firmware 101 için hazırlanmıştır. Windows 10 ve 11 x64 paketleri .NET 10 çalışma zamanını içerir.

**USB yazımı deneysel.** K12HUBN3 V101 üzerinde tuş, düğme yönü, iki adımlı makro ve tek LED rengi aynı işlemde yazılıp USB’den geri okundu. Makronun fiziksel çalışması, profil geçişi ve güç kesintisi sonrası kalıcılık bu testin kapsamı dışındadır.

## Başlangıç

Pad olmadan denemek için **Modeller → K12HUBN3 (0819:D18A) → Örnek düzeni aç** yolunu izle. Kısayollar ve renkler çevrimdışı bir taslakta açılır. Kendi ayarlarını okumadan önce saklamak istediğin taslağı kaydet.

1. SDTech Options açıksa kapat. StarlitPad.exe dosyasını aç. Uygulama salt okuma modunda başlar. Bağlı K12HUBN3’e öncelik verir. Bu model yoksa tek desteklenen pad’i seçer ve etkin profili okur. Birden fazla aday varsa **Modeller** sekmesinden seç. Aynı kimlikte iki aygıtı ayırmak için birini çıkarmak gerekir. USB bağlı değilken **Taslak aç** kullanılabilir.
2. Üst çubuktaki **Cihaza kaydet** etkin profili yedekler, desteklenen değişiklikleri hemen gönderir ve geri okur. Bu düğme son onaydır. Seçtiğin işlev veya geçerli renk de kayda katılır. Arada bir dosya veya onay penceresi açılmaz. Dairesel ok **Cihazdan oku**, klasör **Dosya aç**, aşağı ok **Dosyaya kaydet** komutudur. Dosya işlemleri JSON kullanır.
3. **Yalnız seçtiğin tuşu yazmak için** Atamalar’da tuşu, düğmenin ortasını veya yönünü seç. İşlevi seçip **Seçimi uygula**. **Yazmayı incele** ekranında profili, hedefi, cihazdaki işlevi ve yeni atamayı karşılaştır. **Yalnız bu atamayı yaz** ile onay ver. Salt okumada bu izin tek işlem için geçerlidir. Hızlı atamada da aynı inceleme açılır. Makro atamak için o makronun cihazda kayıtlı ve taslakla aynı olması gerekir.
4. **Cihaz → Bu bağlantıda yazmayı aç** yalnızca doğrulanmış ana model için kullanılabilir. Yeniden okuma, cihazda profil değiştirme, bağlantı değişikliği veya yeniden başlatma yazma iznini kapatır. **Cihaza kaydet** için bu izni ayrıca açman gerekmez. İşlem sırasında profili değiştirme, düğmelere dokunma ve USB kablosunu çıkarma.
5. Tek tuş, tek LED veya tek makro komutları yalnız seçtiğin değişikliği gönderir. Yazma sırasında hata çıkarsa uygulama cihazı yeniden okumanı ister. Bağlantı kesildiğinde kurtarma garanti edilemez.

## Tek tıkla kayıt

**Cihaza kaydet** ile cihazdaki profil doğrulandıktan sonra iki dosya güncellenir. Örneğin P1 açıksa **Ctrl + 1** ile açılan yerel profil ve o profil için en son **Dosya aç** veya **Dosyaya kaydet** ile seçtiğin yerel JSON dosyası güncellenir. Her profilin son dosyası ayrı tutulur. Henüz bir dosya seçmediysen uygulama `%LOCALAPPDATA%\StarlitPad\Profiller\0819-D18A` içinde `StarlitPad-P1-Son.json` oluşturur.

Cihaz zaten güncelse uygulama tekrar yazmadan profili okur. Geri okuma başarısız olursa bilgisayardaki kayıtlar değişmez. Cihaza gönderilmeyen renkler yalnız düzenleyicide kalır. Son dosya taşınmışsa veya başka bir uygulama tarafından değiştirilmişse üzerine yazılmaz. Alt çubuktaki sonuç mesajını kontrol et. Yeni hedef seçmek için **Dosyaya kaydet** kullan. Otomatik yedekler, makro ve RGB dosyaları son profil dosyası olarak kullanılmaz.

## Toplu yazma

1. Etkin profili oku. Birkaç tuşu düzenlerken her hedef değişiminden önce **Seçimi uygula** ile seçimi koru. Son tuşta doğrudan **Cihaza kaydet** yeterli. Önce incelemek istiyorsan son seçim için de **Seçimi uygula** düğmesine bas.
2. **Farklar → Tümünü incele** ile eski ve yeni değerleri karşılaştır. İşlem yalnız eşleşen K12HUBN3 V101 ve etkin profil için kullanılabilir. Onay ekranında **Vazgeç** başlangıçta odaktadır. Cihaz sekmesinde ayrıca izin açman gerekmez.
3. Sayıyı kontrol edip yazma düğmesine bas. Uygulama etkin profilin yedeğini alır, değişen makroları boş alana yazar ve doğrular. Ardından atamalar, boşaltılacak yuvalar ve ışıklar işlenir. Her adımda ayarlar yeniden okunur. İşlem bitince salt okuma açılır.
4. Bağlantı ve cihazdaki değerler değişmediyse **Farklar → Toplu yazmayı geri al** ile önceki cihaz durumuna dönebilirsin. Düzenleyici ve bilgisayardaki dosyalar bu işlemde değişmez. Geri alınan ayarları dosyalara da geçirmek için önce **Cihazdan oku**, ardından **Cihaza kaydet** seç. Yeniden okumadan kaydedersen düzenleyicideki değişiklikler tekrar cihaza yazılır.

Yerel kilitler toplu yazmada her zaman geçerlidir. Tekil düzenlemeye izin verilen kilitli tuşların LED renkleri de toplu işleme alınmaz. Tuş renkleri yalnız **Tuşa özel** modunda iletilir. Gönderilmeyen renkler taslakta kalır. Genel efekt tüm tuşların görünümünü etkileyebilir. Yeni bir boş makro bağlantısı, uyumsuz bir komut veya yetersiz bellek varsa yazma başlamaz.

**Kesinti riski** · Bu işlem birden çok USB paketi kullanır. Uygulama tanıdığı değişiklikleri hata durumunda ters sırayla geri almayı dener. Fiziksel bağlantı koparsa veya beklenmeyen veri görülürse işlem yarım kalabilir. Cihazı tekrar oku, yedeği taslakta aç ve farkları kontrol et. Kesinti senaryoları sanal cihazda sınandı.

**Donanım testi** · 0.18.1 kayıt yoluyla tek bir cihazda beş USB komutu gönderildi. Önce makro adımları ve yuva adresi, ardından iki atama ve tek LED yazıldı. İki ayrı test dosyası geri okunan ayarlarla eşleşti. Ters sıradaki beş komuttan sonra 4.292 baytlık profil ve altı ışık önayarı başlangıçla aynıydı. Geri alınan profil tekrar okundu ve iki test dosyası da doğrulandı. 0.18.2 sürümü ayrıca her JSON dosyasını son konumundan okuyup beklenen içerikle karşılaştırır.

## Taslak denetimi ve fiziksel test

- **Farklar → Taslağı denetle** çevrimdışı çalışır. Boş makro bağlantılarını, desteklenmeyen komutları ve eksik bırakma adımlarını gösterir. **Düzenle** doğrudan o atamayı veya makroyu açar. LED görünümü, fiziksel yönler, USB yazımı ve boş bellek ayrıca değerlendirilir.
- **Cihaz → Tuş testi** için pad bağlı, etkin profil okunmuş ve salt okuma açık olmalı. Test, kilitsiz kare tuşlarda farklı Num 0–9, Num +, Num − veya Num . atamaları bekler. Tuşlara istediğin sırada bas. Sayaç yalnız test penceresi öndeyken çalışır, iki dakika sonra pencere kapanır. Kilitli tuşlara ve medya komutları gönderen düğmelere dokunma. Windows’ta başka bir pencere öne geçerse girişi o pencere alabilir.
- Test [Windows Raw Input](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getrawinputdata) ile [aygıt yolunu](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getrawinputdeviceinfow) kontrol eder. Yalnızca 0819:D18A MI_01 sayısal tuşlarını sayar. Test özeti aynı bağlantı ve etkin ayarlarda oturum boyunca Donanım testleri ekranında görünür. Komut satırı testi ayrıca yerel bir sayaç dosyası üretir.

### Donanım testleri

**Atamalar → Donanım testleri** veya **Cihaz → Donanım testleri** ekranında üç düğmenin sol, basma ve sağ işlevlerini birlikte görebilirsin. Bağlıyken tabloda cihazdan okunan atamalar görünür. Hücreye tıklamak taslakta doğru hareketi seçer. Tek başına bir hücre seçmek fiziksel testi başlatmaz.

Sayaçlar o oturumda denenen farklı hareketleri gösterir. Korumalı tuşlar toplamın dışındadır. Bağlantı kesildiğinde, uygulama kapandığında veya cihazın ayarları değiştiğinde sayaçlar sıfırlanır. Önceki testler başlangıçta sayılmaz.

- **Basma testi → Testi başlat** ile merkezlere çevirmeden birer kez basıp bırak. Test yalnız benzersiz medya komutu olan merkezleri ayırt edebilir. Basma ve ardından gelen bırakma raporu birlikte sayılır. Tüm uygun merkezler ve profil doğrulanınca sonuçlar oturum sayacına eklenir. Windows mevcut komutları çalıştırır. Başka bir pencere açılsa bile pad’in medya girişi en fazla 60 saniye okunur. **Kapat** ile durdurabilirsin. Test bir dosya oluşturmaz.

- **Sırayla ölç** için altı yönün her birine farklı bir medya komutu atanmış olmalı. **Ölçümü başlat** dedikten sonra ekrandaki talimatı bekle. Her düğmeyi basmadan önce sağa, sonra sola birer tık çevir. Her hareket için 25 saniye var. Windows medya komutlarını işler. **Kaydetmeden kapat** ölçümü yalnız o oturumun sayacında gösterir. **Yönleri kaydet** yalnız bu bilgisayarda okların hangi atamayı seçeceğini günceller.
- **Karşılaştır** etkin profili iki kez okur. Pad’in hub’ına takılı diskleri ve kartları önce güvenle çıkar. Pad’i ayırıp uygulamanın ayrılmayı algılamasını bekle. Aynı pad’i tak. Uygulama etkin profilin 4.292 baytını ve erişilebilen altı önayarı yeniden okuyup farkları gösterir. Bu işlem güç kesintisini kanıtlamaz. Aynı modelin iki örneği ayırt edilemez.

## SDTech Options uyumluluğu

- **Cihaz → SDTech sürümünü denetle** ile yerel SDTech Options paketinin sürümünü ve K12HUBN3 için bildirdiği firmware sürümünü karşılaştır. Uygulama önce %LOCALAPPDATA%/Programs/SDTech Options/resources/app.asar konumuna bakar. Kurulum yoksa `%LOCALAPPDATA%/StarlitPad/SDTech.path` dosyasındaki tek satırlık, sabit diskte bulunan `app.asar` dosyasının tam yolunu okur. **Paket seç** ile oturum için başka bir paket de açabilirsin. Denetim internetten sürüm indirmez. Betikler çalıştırılmaz. Gösterilen özet paketteki dosyaya aittir.
- **Profiller → SDTech başlangıç düzenleri** bilinen V101 dosyasındaki iki eş kopyadan altı tuş tablosu okur. Listede değerleri incele, istersen düğmeleri de seç ve taslağa uygula. Etkin profil, yerel kilitler, makro içeriği ve RGB korunur. **Önceki atamalara dön**, atamaları yeniden düzenlemediysen son düzeni geri alır. Bu tablolar fabrika sıfırlamasının fiziksel sonucunu garanti etmez.
- **Profiller → Yerel profiller** ile açık taslağı bilgisayarda altı konumdan birine kaydedebilirsin. Kaydedilen kopyanın profil numarası hedef konuma göre belirlenir. Bir kopyayı açmak salt okumaya döner ve USB profilini değiştirmez. Cihazla karşılaştırma için aynı profil numarası gerekir. Kayıtlar %LOCALAPPDATA%/StarlitPad/Profiller/0819-D18A altındadır.

## Otomatik okuma

- Windows bir USB değişikliği bildirdiğinde uygulama listeyi yeniler. Ayrıca dört saniyede bir takılı USB kimlikleri kontrol edilir. Fiziksel aygıt listesi için uygulamanın açık olması yeterli.
- Ana model bağlıyken pencere öndeyse ve salt okuma açıksa, dört saniyede bir etkin profil ve genel efekt bilgisi sorgulanır. Değişiklikte etkin ayarlar yeniden okunur. Taslağa uygulanan değişiklikler korunur. **Cihaz** bölümünden profil ve efekt takibini durdurabilirsin. Metin yazarken, renk seçerken ve SDTech Options çalışırken bu iki sorgu bekler.
- Yalnız tuş, makro içeriği veya tek LED değişikliğini görmek için **Farklar → Taslağı koruyarak oku** kullan. Aynı profil açıksa farkları tek tek inceleyebilir, düzenleyebilir veya taslaktan geri alabilirsin. **Cihazı bilgisayara yedekle** o an etkin olan profili dosyaya kaydeder. Başka profilleri etkinleştirmez.
- **Atamalar → Dene** ile ekrandaki tuşu veya düğmeyi seç. Bir makro bağlıysa başlama zamanlarını, gecikmeleri ve sayılı tekrardaki toplam beklemeyi incele. Bu görünüm işletim sistemine giriş göndermez.

## Modeller

**Modeller** altında USB kimliğiyle veya düzen adıyla arama yap. USB taraması Windows’un gördüğü kimlikleri gösterir. **Yeni taslak oluştur** ile cihaz bağlamadan bir düzen seçebilirsin. Model değiştirmeden önce açık çalışmanı kaydet.

- **0819:D18A / K12HUBN3** açılışta okunur. Önceki sürümdeki taslaklarla uyumludur. Cihaza yazma deneyseldir ve ayrı onay ister.
- Diğer 26 makro pad için **Cihazdan oku** seçilen aygıtın ürün, üretici, HID, sürüm ve katman bilgilerini kontrol eder. İki okuma eşleşirse tuşları, ışıkları ve makroları bilgisayarda düzenleyebilirsin. Bu modellerde USB yazımı kapalıdır. Okuyucu sanal yanıtlarla sınandı. Bu modellerde gerçek donanım uyumu henüz doğrulanmadı.
- **Diğer kayıtlar** bölümündeki 36 USB kimliği bilgi amaçlıdır. Bu bölüm ayar komutu göndermez. Düzen adları USB kimliğiyle birlikte değerlendirilmelidir. SD eki paket dosyasındaki sürüm ayrımını gösterir.
- Sayısal ve Kodlama şablonları ilk 12 tuşa kadar uygulanır. Daha büyük modellerde kalan tuşlar korunur. Taslak dosyası modele özeldir.

## USB ağacı

K12HUBN3 çiziminin bağlantı bölümüne tıkla veya sol menüden **USB ağacı** seç. Windows’un algıladığı aygıtları ve port numaralarını görürsün. Bir satırı seçerek USB sürümünü, bağlantı hızını, sürücüyü, aygıtın bildirdiği azami akımı ve arayüzleri incele. Hat hızı aktarım ölçümü değildir. Kart okuyucu ortam durumu Windows tarafından sağlanır. “Hazır değil” sonucu kartın takılı olup olmadığını kesinleştirmez.

**Tüm USB** ile Windows’un gördüğü fiziksel USB ürünlerini ara. Liste, sistemin sağladığı ad, sürücü, hizmet, sınıf ve HID kullanım kodlarından yararlanır. Bu görünümde farklı aygıtların içerikleri okunmaz. Ürün adı, işlev, sürücü veya USB kimliğiyle arayabilirsin. **Pad’e dön** ile ayrıntılı hub ağacını aç. Aynı portta değişen ürün adı ve kimliği, uygulama açık olduğu sürece bellekte tutulur. Aynı portta farklı bir cihaz da takılmış olabilir.

**Yeniden tara** ile elle yenileyebilirsin. Değişiklik karşılaştırmasında USB kimliği, ürün adı, HID kullanımı ve okuyucu durumu dikkate alınır. Aynı kimlikte iki ürünün yer değiştirmesi algılanmayabilir. USB numaraları kasadaki soket sırasını garanti etmez. Tanınan hub bulunmazsa yalnız seçilen aygıt gösterilir.

Bazı [oyun kolu alıcıları](https://github.com/jpemendonca/OmniPad-CE/blob/main/docs/COMPATIBILITY.md) USB kimliğini paylaşır. Tanınan alıcının ayrıntılarında Windows’taki uyumlu bir kol kaydı olası eşleşme olarak gösterilebilir. Bu, kablosuz bağlantının kurulduğu anlamına gelmez. Bir güncelleme başlatılmaz.

**Raporu kaydet** ile alınan JSON dosyasında ürün adları, USB kimlikleri, port yolu ve sürücü bilgileri bulunur. Seri numarası istenmez. Bağlı ürünlerin adları kişisel bilgi içerebilir. Raporu paylaşmadan önce incele.

## Pad görünümü

K12HUBN3’ün üst bağlantı bölümü USB ağacını açar. Tuşlar ve düğmeler tıklanabilir. Açık yeşil seçili kontrolü, nokta veya elmas değişmiş atamayı belirtir. Tuşların alt kenarındaki ince çizgiler tuşa özel modda taslak renklerini gösterir. Aydınlatma ekranında efektlerin yaklaşık hareketi gösterilir. **Cihaz → Kullanım kılavuzu** içinde kısa bir rehber bulabilirsin.

## Atamalar

- Tuşa, düğme ortasına veya yön okuna sağ tıklayarak **Hızlı atama** aç. İşlev ara, seçili hedefe tıkla veya sonucu pad’e sürükle. SDTech Options 1.0.3 paketi erişilebilirse işlev adlarını on ek dilde arayabilirsin. Menü ve uyarılar Türkçe kalır. Makrolar bu listeden bir defalık çalışmaya atanır. Diğer tekrar biçimleri için **Atamalar → Makro** kullan.
- **Kısayol yakala** alanına tıkla ve klavyeden istediğin bileşimi gir. **Cihaza kaydet** ile doğrudan yaz veya **Uygula** ile düzenlemeye ekle. Yalnızca alan odaktayken giriş alınır. Windows’a ayrılmış bileşimleri elle ayarla. Sekme tuşunu tek başına veya Shift ile kullanmak odağı taşır.

- Tuş yüzüne, düğmenin ortasına veya yön oklarından birine tıkla. Fareyi düğmenin üzerinde tutup tekerleği kaydırarak da yönü seçebilirsin. Basma, sol ve sağ hareketi ayrı kaydedilir. K12HUBN3 V101 için varsayılan oklar fiziksel çevirme yönlerini izler. Önceki sürümlerdeki taslakların ve yedeklerin ham tuş sırası korunur.
- **Tuşlar**, **Medya**, **Fare**, **Kısayol**, **Pad** veya **Makro** seçip **Seçimi uygula**. Cihazla fark varsa o atama için yazma seçeneği görünür. **Klavye** düğmesi ekran klavyesini açar. Bir tuşa tıkla veya onu pad üzerindeki hedefe sürükle. Etiketler fiziksel konumları gösterir. Üretilen karakteri Windows klavye düzeni belirler.
- **Tuşlar** bölümünde tek başına veya birlikte değiştirici seçebilirsin. Fn ikinci bir katman gerektirdiği için devre dışıdır. F13–F24 bu cihazın klavye raporundaki aralığın dışındadır.
- 20 medya işlevi, beş fare düğmesi, altı Ctrl kısayolu ve üç güç işlevi bulunur. Güç düğmesi veya uyku atamasına basmak Windows oturumunu kesebilir.
- **Pad** ile RGB aç/kapat, sonraki efekt, sonraki renk, parlaklık ve hız ayarı seç. **Dene** paneli ham kodu ve taslak efektine göre olası sonucu gösterir. **Sonraki profil** kısayolu yalnız taslakta. Profiller ekranında profil seçimi ayrı çalışır.

### Düğme yönlerini doğrula

K12HUBN3 0819:D18A V101 için sıfırdan başlayan atama numaraları aşağıdaki gibidir. Eski dosyaların içeriği değişmez. **Sıfırla** ile ilgili düğme model varsayılanına döner. **Yönleri değiştir** bu bilgisayarda ters sıralamayı seçer. Daha önce açıkça kaydettiğin yönler model varsayılanından önce gelir. Diğer modellerin sırası korunur.

| Düğme | Sola | Basma | Sağa |
|---|---:|---:|---:|
| 1 | 18 | 16 | 17 |
| 2 | 21 | 19 | 20 |
| 3 | 24 | 22 | 23 |

**Cihaz → Düğme yönleri** ekranında düğmeyi seç. Salt okuma açık ve pad bağlı olmalı. **Sağ yönü ölç** düğmesine tıkla. Ekranda çevirme talimatı çıkınca düğmeyi basmadan saat yönüne tek tık çevir. **Sol yönü ölç** ile tersini yap. İki yönü kontrol edip istersen ölçümü bu bilgisayara kaydet. Her düğme için ayrı tekrarla. Komutlar Windows’ta çalışmaya devam eder. Ses, parça veya parlaklık değişebilir.

Test sadece 0819:D18A medya koleksiyonunu (MI_00, COL03, 0C:01, rapor 3) ölçüm süresince okur. İki yönün de etkin profilde farklı ve benzersiz medya komutlarına atanması gerekir. Odak kaybı, iptal veya zaman aşımı ölçümü durdurur. Elle değiştirme ve sıfırlama da mümkündür. Sonuçlar %LOCALAPPDATA%/StarlitPad/0819-D18A.dials.json içinde bu model için tutulur. Tuş adresleri ve cihaz profili değişmez.

### K12HUBN3 V101 komutları

Eski taslak dosyalarının ham baytları korunur. Önceki sürümden gelen efekt, hız ve parlaklık atamalarını yeniden kontrol et. Paketteki firmware’e göre 1F türünde 00 ışığı açıp kapatır, 01 sonraki efekttir, 02 ve 03 hız, 04 renk, 05 ve 06 parlaklık içindir. SDTech ekranı ile okuma tablosu çelişir. Fiziksel tuş denemesi yapılmadı. Bu kodlar 0A ışık raporundaki efekt numaralarından ayrıdır. K12HUBN3 V101 paketinde 1F 13 kısayolu basma, bırakma ve tutma yollarında işlem yapmadan geri dönüyor. Bu nedenle yalnız taslak olarak saklanır. Uygulamanın cihaz profili seçimi ayrı bir USB komutuyla çalışır.

## Profiller

**Yerel profil kısayolları** Starlit Pad öndeyken çalışır. **Ctrl + 1–6** ile kayıtlı konumu aç. **Ctrl + Page Up / Page Down** ile önceki veya sonraki kayda git. Boş konumlar atlanır. Kaydedilmemiş değişiklikler için onay istenir. Metin girişi, kısayol yakalama, bekleyen renk veya yön ölçümü sırasında bu geçişler kullanılmaz. Yerel bir taslağı açmak cihazdaki profili değiştirmez.

**Atamalar → Kısayol** altında Önceki yerel profil ve Sonraki yerel profil, Ctrl + Page Up ve Ctrl + Page Down klavye birleşimlerini hazırlar. Uygulama dışında bu tuşlar öndeki programa gider. Bir atamayı taslakta seçmek fiziksel tuşu değiştirmez.

**Sayısal** ve **Kodlama** şablonlarını denemek yalnız taslağı değiştirir. Altı donanım profilinden birinde **Etkinleştir** komutunu onaylamak cihazı değiştirir. Önce açık taslağını kaydet. Geçişte eski etkin profil yedeklenir ve yeni profil iki kez okunur. Hedefin içeriği ancak geçişten sonra bilinir. Yerel kurallarla çelişirse uygulama geri dönmeyi dener. Etkin cihaz profili başka bir yoldan değişirse salt okuma açıkken izleme etkinse pencere öne geldiğinde değişiklik algılanır.

## Makrolar

- Kayıt penceresindeki **Adımlara ekle** mevcut diziyi korur. **Yuvadaki adımları değiştir** seçili yuvadaki adımların yerine yeni kaydı koyar. SDTech JSON içe aktarımında dosyayı olduğu gibi alabilir veya yalnız dolu yuvaları birleştirebilirsin. Yerel kilitlerle çelişen dosya reddedilir.
- **Farklar** altında değişen makrolar için bellek denetimi yapılır. Yazma izni ayrıca açıldığında **Değişen makroları yaz** komutu seçili profilin yalnız farklı ve kilitsiz yuvalarını işler. Yeni içerik için eski kayıtların dışında yer gerekir. İçerikler doğrulandıktan sonra adresler ayrı ayrı değiştirilir. Boşaltılacak yuvalar onay ekranında listelenir. Toplu aktarım ve geri alma yalnız sanal cihazda sınandı. Güç kesintisinde kısmi sonuç kalabilir.

- **Makro kaydet** ile gerçek zamanlı veya sabit aralıklı kaydı seç. **Kaydı başlat**, kayıt alanında tuşları veya fareyi kullan, sonra **Kaydı durdur** ve **Taslağa ekle**. Kayıt alanı odaktan çıktığında kayıt durur. İşletim sistemine ayrılmış kısayolları elle gir. Tuşlarını ve fare düğmelerini kaydı durdurmadan önce bırak.

- Bir yuva seç. Klavye veya fare eylemi ve gecikme ekle. **Bas ve bırak** 35 ms basılı tutar. Tek tek basma adımları bırakma adımıyla eşleşmelidir. Oklarla adım sırasını değiştir. Bir satırı ilk veya son sıraya taşımak için sağ tıkla. Gecikmeleri milisaniye olarak düzenle. Adımların yanındaki toplam süre girilen beklemelerin toplamıdır. SDTech uyumlu JSON içe ve dışa aktarılabilir.
- Makro düzenleyicisindeki tekil yazma düğmesi yalnızca seçili yuvayı değiştirir. Yuvaya bağlı tüm kontroller yeni diziyi kullanır. Son adımı da silip yazarsan yuvanın adresi boşaltılır. Bağlantılar kaldırılmaz.
- **Atamalar** bölümünden bir kontrol seç, işlevi **Makro** yap ve yuvayı seç. Yeni makroyu bağlantısıyla birlikte yazmak için **Farklar → Tümünü incele** seçeneğini kullan. Ayrı ayrı yazacaksan önce makroyu, ardından atamayı gönder. 1–255 defa çalıştırmayı, tuşu bırakana kadar tekrarı, herhangi bir tuşla durdurmayı veya aynı tuşla başlatıp durdurmayı seçebilirsin.
- Yuva değiştirilirken önce boş bir bölgede yer ayrılır. İçerik doğrulanınca o yuvanın adresi değiştirilir. Eski veriler erişilmeyen alanda yeniden kullanılana kadar kalabilir. Bitişik alan yoksa veya aygıt kısmi yazmayı kabul etmezse toplu yazmaya geçilmez.

## Aydınlatma

**Yalnız RGB** yazan bir tuşun ataması kilitlidir. Aydınlatma ekranında rengini seçebilir, fırça veya paletle değiştirebilirsin. Atama, makro, sürükleyerek düzenleme ve fiziksel tuş testindeki kilit korunur. Yerel ayarlarda `EditableLeds` yalnızca `LockedKeys` içindeki 1 tabanlı tuş numaralarını kabul eder. Bu alanı içermeyen eski ayar dosyalarında kilitli tuşların renkleri korunur.

**Tek LED** için hem cihaz hem taslak **Tuşa özel** modunda olmalı. Ekrandaki tuşu seç, rengi ayarla ve **Tuşa uygula** ile taslakta kontrol et. Yazma izni açıkken değişen LED için **Yalnız Tuş … rengini yaz** seçeneği görünür. Onay penceresi hedefi ve iki renk kodunu gösterir. Aynı anda başka taslak renkleri değişmiş olsa bile bu seçenek yalnız seçtiğin LED’i gönderir. Genel ışık modunu değiştirmek tüm pad’i etkiler.

**Efekt 06** SDTech menüsünde görünmeyen bir V101 önayarıdır. Bir K12HUBN3 denemesinde tüm tuşlar sabit yandı. Önizlemede renk temsilidir. **06 önayarını seç** yalnızca standart otomatik palet doğrulanırsa görünür. USB işleminde cihazın kendi önayarı aynen kullanılır. Önizlemeyi açmak cihaza yazmaz. Önizleme açıkken **Cihaza kaydet** düğmesi doğrulanmış 06 önayarını da gönderir. Güç tamamen kesilince ayarın kalacağı henüz doğrulanmadı.

- **Tuşa özel → Fırçayı aç** ile seçili rengi sol tıkla farklı tuşlara uygula. Sağ tık rengi örnekler. Fırçayı kapattığında normal seçim ve tek tuşa uygulama geri gelir.

- **Renk düzenleri** ile altı hazır paletten birini dene. Palet tüm düzenlenebilir LED’lere uygulanır. Işıklar sönükse önizleme için taslak parlaklığı 4 olur. **Düzeni kaydet** ile efekt, parlaklık, hız, HSV ve düzenlenebilir LED renklerini ayrı bir JSON dosyasına kaydet. **Düzeni aç** aynı modeldeki taslağa aktarır. **Efektlere dön** ile renkleri tek tek düzenle.

- **Kapalı**, **Sabit**, **Nefes**, **Tepki**, **Dalga** ve **Tuşa özel** modları bulunur. Parlaklık 0–4 arasındadır. Nefes, Tepki ve Dalga üç hız sunar. **Tepki** seçiliyken yayılmayı görmek için pad çizimindeki bir tuşa tıkla. Animasyonu duraklatabilirsin.
- **Önayarı getir**, seçtiğin mod için cihazın bildirdiği değerleri taslağa alır. Geçerli bir önayar okunamadıysa bu düğme gizlenir. Efektler arasında geçişte son denediğin ayarlar bellekte tutulur. Kaydettiğin dosyada yalnız seçili efektin ayarları ve tuş renkleri bulunur.
- **Tek renk** veya **Tuşa özel** seç. Renk çarkını ve açıklık sürgüsünü kullan, paletten renk seç, 0–255 arasında RGB değerlerini ya da altı haneli renk kodunu gir. Tuşa özel modda sağ tıklayarak başka bir düzenlenebilir LED’den renk alabilirsin.
- **Efekte uygula**, **Tuşa uygula** veya **Tüm LED’lere uygula** ile rengi taslağa işle. Enter seçili hedefe uygular. Rengi uygulamadan hedef veya ayar değiştirirsen önizleme kapanır. Efekt rengi cihazın HSV biçimine dönüştürülürken küçük ton farkları oluşabilir.
- **RGB’yi cihaza yaz** tuşa özel modunda değişen tuş renklerini tek tek gönderir. Genel mod, renk, hız veya parlaklık değişikliği tüm pad’i etkileyebilir. Ekrandaki hareket, cihazın gerçek zamanlamasını veya renklerini birebir göstermez.

## Bakım ve kurtarma

**Cihaz → Bakım ve kurtarma** içinde şu işlemler cihaza ayar yazmaz.

- **Etkin profili yedekle** iki okuma eşleşince o an etkin olan profili kaydeder. **Yedeği taslağa aç** aynı isimdeki .bin ve .sha256 dosyalarını kullanır. İçeriği yerel kilitlere ve cihaz biçimine göre kontrol eder. Yalnız güvendiğin yedekleri aç. Özet karşılaştırması dosyanın kaynağını doğrulamaz.
- **Başlangıç taslağı oluştur** etkin taslak numarasıyla eşleşen V101 tuş ve düğme tablosunu, Dalga efektini ve yeşil tuş renklerini hazırlar. Kilitli alanlar korunur. Diğer makrolar taslaktan silinir. Hazırlanan taslağı değiştirmeden **Önceki taslağa dön** ile geri alabilir ya da **Farkları incele** ile kontrol edebilirsin.
- **Dosyayı doğrula** yerel firmware dosyasını bilinen K12HUBN3 V101 dosyasının uzunluğu ve SHA-256 özetiyle karşılaştırır. Cihazdan yalnızca sürüm bilgisi okunabilir. Bu araç tüm profilleri sıfırlamaz ve firmware yüklemez.

## Yedek ve geri alma

Her yazma öncesi uygulama etkin ayarları yeniden okur. %LOCALAPPDATA%/StarlitPad/Yedekler klasöründe ham veri, SHA-256 özeti ve JSON yedeği oluşturup doğrular. İşlemden sonra 4.292 baytlık ayar görüntüsünü beklenen sonuçla karşılaştırır. Beklenmeyen değişiklikte yalnızca tanıdığı durumu geri yüklemeyi dener.

Son atama, ışık veya makro yazımı aynı oturumda geri alınabilir. Profil değiştirince geri alma geçmişi temizlenir. Yeniden başlattıktan sonra **Cihaz → Atama yedeğiyle karşılaştır** ile tek tuş veya düğme farkını geri alabilirsin. Aynı konumdaki .sha256 ve diğer tüm ayarların eşleşmesi gerekir. Makro veya ışık için eski JSON yedeğini taslak olarak açıp istediğin değişikliği inceleyerek yeniden yazabilirsin.

K12HUBN3 için varsayılan kurulumda 12 tuş ve 16 makro yuvası açıktır. Bilgisayara özel kurallar paket dışındadır. Yedekler ve taslaklar kişisel tuş dizileri içerebilir. Bunları, ekran görüntülerini ve yerel ayar dosyasını paylaşma. Uygulama firmware yüklemez, cihazı sıfırlamaz.

## Derleme ve doğrulama

.NET 10 SDK ve HidSharp 2.6.4 ile Windows’ta kaynak klasöründen çalıştır.

```powershell
dotnet publish -c Release --self-contained true -r win-x64 -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o dist/app
```

Testleri yeni, boş bir klasörde çalıştır. Çıktılar özel bilgiler içerebilir.

- `StarlitPad.exe --check-offline` USB bağlantısı açmadan tek LED değişikliği ve geri almayı, atama kilidini, basma ve bırakma sırasını, dokuz hücrenin düzenleme ve yazma adreslerini, sayaçları, 06 geçişi, yön dizisi, bağlantı karşılaştırması, ham yedek, sanal yazma, hata ve geri alma, yerel kilitler, taslak denetimi ve görünümleri sınar. Sonuç offline-check.txt içindedir.
- `StarlitPad.exe --backup-active` etkin profili iki kez okur ve eşleşen görüntü için .bin, .json ve .sha256 dosyaları kaydeder.
- `StarlitPad.exe --pad-test` ön plan penceresini açar. pad-test.txt dosyasında test durumu, son tuş ve sayılar bulunur.
- `StarlitPad.exe --check-models` USB aygıtı gerektirmeden model sınamalarını çalıştırır. Başarı çıkış kodu 0’dır. `StarlitPad.exe --usb-info` bağlı K12HUBN3 için çalışma klasörüne usb.json yazar. `StarlitPad.exe --check` bağlı K12HUBN3’ten ayar okur. Yazma, paket kaybı ve geri alma sınamaları bellekte sanal cihazla yürütülür. Kontrol çıktısı ve taslak örnekleri çalışma klasörüne kaydedilir. Bunun için boş bir kişisel klasör kullan.

USB hub kimliği için [USB ID kaydı](https://usb-ids.gowdy.us/read/UD/214b/7250) olası parça bilgisini, [okuyucu kaydı](https://usb-ids.gowdy.us/read/UD/14cd?sort=name) aygıt sınıfını destekler. İşletim sistemi bildirimleri için [Windows aygıt bildirimleri](https://learn.microsoft.com/en-us/windows/win32/devio/dbt-devnodes-changed) ve [ortam kontrolü](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntddstor/ni-ntddstor-ioctl_storage_check_verify2) kullanılır.

Teknik kaynaklar arasında üreticinin yerel model tanımı, [SDCX protokol notları](https://github.com/parsaj-dev/sdcx-keypad/blob/master/docs/PROTOCOL.md) ve [USB HID tablosu](https://www.usb.org/sites/default/files/hut1_3_0.pdf#page=92) bulunur.

HidSharp 2.6.4 © 2010–2025 James F. Bellinger, Apache License 2.0. Lisans metni dağıtımın yanında bulunur.
