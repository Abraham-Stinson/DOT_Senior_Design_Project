# Final Windows QA — Boom & Balloon 0.1.0

30 Aralık 2026 · Unity 6000.3.26f1 · Windows x64 · `Windows_Gameplay`

**Windows Player QA tamamlandı.** Kullanıcı v0.1.0 Windows x64 Offline Release için nihai manuel kabulü verdi. Sürüm teslim edildi. Arşiv onaylı build’den üretildi ve kapanışta testler tekrarlanmadı.

## Dağıtım çıktısı

**Başarılı.** Unity BuildReport 0 hata ve 0 uyarı, `StandaloneWindows64` ve `BuildOptions.None` bildirdi. Development Build, Script Debugging ve Autoconnect Profiler kapalıdır. Diskteki toplam **393.045.249 bayt** (374,84 MiB), Unity BuildReport toplamı **393.045.006 bayt**. Çıktı Git repository’si dışındadır.

- Kalıcı arşiv `C:/Users/TULPAR/Documents/BoomAndBalloon-Releases/v0.1.0/BoomAndBalloon_0.1.0_Windows_x64.zip`
- ZIP boyutu **63.062.875 bayt** (60,14 MiB). SHA-256 `c2deab7753046a8778ed0de7f871bc07869168e1a0ebc362a28db153709fcb7d`
- ZIP açılarak 201 dosyanın her biri orijinal çıktı ile dosya adı, boyut ve SHA-256 üzerinden karşılaştırıldı. Orijinal build klasörü korundu. Paket içindeki `BoomAndBalloon.exe` için SHA-256 `eb143ead6441b6dd9d7d145adb85410e9389fb3878899ae537e8c9869cce38fa`.

Tam Burst AOT derlemesi LLVM modül doğrulamasında hata verdi. Başarılı Release ve izole QA çıktıları için Burst AOT, yalnızca build sürecinin ortam değişkeniyle kapatıldı. Mono, Unity stripping seviyesi ve grafik ayarları korundu. **Teknik borç:** Derleyici hatası incelenecek ve Burst AOT etkin Windows Release derlemesi yeniden doğrulanacak.

Profil MainMenu, Campaign_01–03 ve Competitive_01’i içerir. NetworkTest, Level_01 ve SampleScene dağıtım listesinden hariç tutulur. Mevcut ürün kimliği ve kullanıcı kayıt yolu korunur. Çevrimdışı Release Steam API’yi başlatmaz. Multiplayer menüde Coming Soon olarak kalır.

## Windows Player doğrulaması

Windows Sandbox ayrı profil oturumu bildirmedi. Otomatik çalışma zamanı kontrolleri aynı Release profiliyle ayrı ürün kimliğine sahip bir Windows QA Player’da yapıldı. Test yürütücüsü ve sentetik klavye girdileri yalnızca bu izole kopyada kullanıldı. Dağıtım dosyalarına ve gerçek kullanıcı kayıtlarına dokunulmadı. Dağıtım EXE’siyle otomatik çalışma zamanı doğrulaması **NOT RUN** olarak kalır. Kullanıcının dağıtım paketine verdiği manuel kabul ayrı olarak kaydedildi.

| Kontrol | Sonuç |
| --- | --- |
| Main Menu, Steam kapalı, Multiplayer Coming Soon | PASS. Player açıldı, çevrimdışı mod Steam API’yi başlatmadı ve Multiplayer pasifti. |
| İlk Campaign, Replay Intro, Hold to Skip | PASS. Yeni profilde sinematik otomatik başladı. ESC erken bırakılınca dolum sıfırlandı, basılı tutunca Campaign açıldı. Tab ve Space ile Replay Intro çalıştı ve ilerleme kaydı değişmedi. |
| Sinematik kaydının yeniden başlatılması | PASS. İlk süreç kapandıktan sonra yeni süreç sinematiği otomatik oynatmadan Campaign menüsünü açtı. |
| Campaign_01–03 ve sonraki bölümler | PASS. İzole profilde önceki iki zafer kontrollü kaydedildi. Üç bölüm Campaign menüsünden Fight ile açıldı, Dialogue ve Objectives sonrasında oynanışa geçti. Campaign_04–10 oynanabilir değildi. |
| Settings Apply ve yeniden başlatma | PASS. 1280×720 Windowed’dan 1280×1024 Borderless’a geçiş uygulandı ve Keep Changes ile kaydedildi. Yeni süreçte çalışma zamanı çözünürlüğü, ekran modu ve %95 Master Volume kayıttan geri geldi. Settings UI geri yüklenen modu ve ses değerini gösterdi. |
| Credits | PASS. Dört ekip üyesi ve Yusuf Anık’ın onaylı rolü bulundu. ESC Main Menu’ye döndü. |
| Quit Game ve gerçek çıkış | PASS. Varsayılan CANCEL odağı gözlemlendi. Klavye ile QUIT seçildi, QA yürütücüsü onay komutunu çağırdı ve Windows süreci 0 koduyla kapandı. |
| Competitive_01 Skirmish | PASS. Main Menu → Skirmish → Battle vs AI → hazırlık akışı izlendi. İlk otomasyon denemesinde Ready odağına ulaşılmadı. Odak X ile Ready’ye taşındığında iki Space onayı, Versus ve Competitive_01 oynanışına geçiş başarılı oldu. Main Menu’ye dönüş doğrulandı. |

## Performans ve açık kontroller

Competitive_01 Battle vs AI’da 1280×1024 Borderless tam ekranda yaklaşık beş saniyelik otomatik oynanış örnekleri alındı. İki örnekte **310,5–314,8 FPS** ortalama ve **5,33–5,34 ms** p95 kare süresi ölçüldü. İkinci örnekte Windows süreç ölçümünde fiziksel çalışma kümesi **678 MiB**, private bellek **1.112 MiB** idi. Donanım AMD Ryzen 7 5800H, NVIDIA GeForce RTX 3050 Ti Laptop GPU ve 16 GB RAM. Bu ölçümler kısa masaüstü profil kontrolüdür.

Canlı Steam, fiziksel gamepad ve ertelenmiş gameplay kabul kayıtları bu kapanışta açık kalır. Multiplayer ve Campaign_04–10 sonraki geliştirme dönemine devredildi.
