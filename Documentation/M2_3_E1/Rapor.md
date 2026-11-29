# M2.3-E1 · Sunucu yetkili arazi senkronizasyonu

## Arazi değişikliğinin izlediği yol

Campaign, Battle vs AI, Local PvP ve Online PvP aynı piksel girişini kullanır. `DestructibleTerrain.ApplyDestruction(x, y, radius)` offline modda mevcut silme, topoloji, küçük parça temizliği, görsel ve Physics2D collider güncellemesini çalıştırır. Mevcut TerrainWillChange ilk piksel silinmeden önce, TerrainChanged ise güncelleme bittikten sonra çağrılır. Boş patlama bu olayları üretmez. Offline yol Steam başlatılmasını veya ağ bağlantısını beklemez.

Online Level_01 açıldığında BattleSessionBootstrap maç kapsamlı bir TerrainSync oluşturur. Açık Steam lobisi, mevcut FishNet NetworkManager ve doğrulanmış koltuklar kullanılır. DestructibleIsland (ID 1) aktiftir. Sahnedeki UpperIsland (ID 2) kapalı bir test nesnesidir. Başlangıç listesi aktif arazilerden oluşturulur. Aynı ID ile iki aktif arazi veya boş liste maçı sonlandırır. Maç sırasında yeni arazi kaydı desteklenmez.

Konuk, BattleRoom iki bağlantının sahneye girişini tamamlayıp maçı etkinleştirdikten sonra başlangıç özetini gönderir. Özet, ID sırasıyla her arazinin tüm maske baytlarının FNV-1a 32 değerini, topoloji revizyonunu ve küçük parça eşiğini içerir. Sunucu gerçek konuk bağlantısını, maç kimliğini ve sahne üyeliğini kontrol eder. Eşleşme üzerine güvenilir kanaldan onay döner. Hazırlık 45 saniyelik sınırı aşarsa veya özet uyuşmazsa mevcut maçtan ayrılma yolu çalışır.

Her istek maç kimliği, arazi ID’si, tam sayı piksel merkezi, yarıçap ve gönderenin artan istek numarasını taşır. Sunucu aktif/yetkili oturumu, kayıtlı bağlantıyı, doğrulanmış koltuğu, sahne üyeliğini, araziyi, sınırlar içindeki merkezi ve 1–128 px yarıçapı denetler. Koltuk başına eski istek numaraları elenir. Konuğun çağrısı asenkrondur ve anında 0 döndürür. Host yerel çağrıda silinen piksel sayısını alabilir. Geliştirme girdisi için uzak istek işleyicisi yalnız Editor ve Development sürümlerinde etkindir.

Piksel silinirse sunucu maç genelinde sıra numarasını artırır ve yalnız konuğa kesimi, sıra numarasını, yeni arazi revizyonunu ve temizlik sonrası checksum’ı gönderir. FishNet Channel.Reliable kullanılır. Host kendi sonucunu tekrar oynatmaz. Konuk eski veya yinelenen sırayı atar. Atlanan sıra, revizyon farkı, boş çıkan yetkili kesim veya farklı checksum maçtan çıkışı tetikler. Tüm doku gönderilmez. Sayaçlar, hazır bilgisi ve kayıtlı maskeler Level_01 örneğine aittir. Sahne kapanırken broadcast abonelikleri kaldırılır.

## Dosyalar

| İşlem | Proje yolu |
|---|---|
| Yeni | Assets/Gameplay/Scripts/Terrain/TerrainSync.cs · el sıkışması, doğrulama, FishNet mesajları ve kapanış |
| Yeni | Assets/Gameplay/Scripts/Terrain/TerrainJournal.cs · deterministik kesim, sıra ve revizyon doğrulaması |
| Değişti | Assets/Gameplay/Scripts/Core/BattleSessionBootstrap.cs · online sahneye bağlama |
| Değişti | Assets/Gameplay/Scripts/Terrain/DestructibleTerrain.cs · ortak giriş ve mevcut uygulama |
| Değişti | Assets/Gameplay/Scripts/Terrain/TerrainMask.cs ve TerrainTopology.cs · maske checksum’ı ve assembly içi yazma erişimi |
| Değişti | Assets/Gameplay/Scripts/Terrain/TerrainDestructionTester.cs · Editor ve Development Build girdisi |
| Yeni | Assets/UI/Tests/EditMode/TerrainBaselineTests.cs ve Assets/UI/Tests/PlayMode/TerrainJournalTests.cs |
| Değişti | Assets/UI/Tests/PlayMode/NavigationTests.cs · oturum hazırlığı ve yeni maçta maske sıfırlama kontrolleri |

Yeni Unity scriptleri kendi .meta dosyalarıyla kaydedildi. Scene ve prefab dosyalarında değişiklik gerekmedi. BuildingFallTester ve mevcut bina düşme kuralları korunuyor.

## İki bilgisayarlı kabul

1. WindowsGameplay_M23E1 klasörünün tamamını iki bilgisayara kopyalayın. Her makinede Steam’i farklı bir arkadaş hesabıyla açın. steam_appid.txt içindeki geliştirme değeri 480 olmalı. Her test çalıştırmasında günlükleri korumak için oyunu EXE klasöründe PowerShell ile `& '.\Untitled Pirate Game.exe' -logFile "$PWD\E1-host-1.log"` şeklinde açın. Diğer makinede E1-guest-1.log adını kullanın.
2. A, MainMenu → Multiplayer üzerinden lobby oluştursun. B davet veya lobby ID ile katılsın. İki oyuncu kartlarını seçip Ready olsun. A Start Match ile Level_01’i açsın. İki tarafta renkleri ve WASD ile yalnız sahip olunan zeplinin hareketini kontrol edin.
3. Her iki günlükte `[Terrain E1] Ready` satırındaki maç kimliği ve ilk checksum aynı olmalı. Konuk yüklenirken host sol Shift + sol tık denesin. Hazırlık öncesi delik veya seq kaydı oluşmamalı.
4. A, sol Shift basılıyken kahverengi adanın sol tarafına bir kez sol tıklasın. İki ekranda aynı delik görünmeli. Her günlükte seq=1 için tek satır olmalı. Maç kimliği, terrain, revision ve checksum değerlerini karşılaştırın.
5. B aynı işlemi adanın sağında yapsın. İki günlükte seq=2 ve aynı checksum görülmeli. Her iki oyuncu sağlam yüzeyde farklı noktalara peş peşe tıklasın. Ortak sıra kesintisiz artmalı ve her sıra için checksum eşleşmeli.
6. Tamamen boş bir deliğin aynı merkezine yeniden tıklayın. Yeni sıra, revizyon veya ikinci bir arazi değişikliği oluşmamalı. Shift kullanmadan tıklamanın da araziyi değiştirmediğini kontrol edin.
7. B maçtan ayrılsın. Menüden yeni lobby kurun, yeniden Ready olup savaşa girin. Adanın ilk şekli geri gelmeli. Yeni maç kimliği, ilk maçla aynı başlangıç checksum’ı ve ilk gerçek kesimde seq=1 görülmeli.
8. Rolleri değiştirin. Bir denemede hostu kapatın, diğerinde konuk yüklenirken ayrılsın. Kalan oyuncu normal ayrılma yolundan menüye dönebilmeli. İkinci lobby’de önceki delikler görünmemeli.
9. İki logu ve karşılaştırılan görüntüleri saklayın. Kabul için her başarılı kesimin tek bir sunucu sırası ve iki tarafta aynı sonucu olmalı. Önceki iki-PC Steam/zeplin kabulü ve kullanıcının yedi yerel arazi testi önceki sürümlerin kanıtıdır.

## Sınırlamalar

FNV-1a maskede beklenmedik ayrışmayı tespit etmek için kullanılır. Kriptografik doğrulama sağlamaz. Her kabul edilen kesimde ilgili maskede 281.600 bayt taranır. Yüksek frekanslı üretim patlamaları için performans ölçümü bu sürümün kapsamı dışındadır. Yeniden senkronizasyon veya geçmiş kesimleri oynatarak geç katılım uygulanmadı. Fark saptanırsa oturum kapatılır. Bina fiziğinin ağ durumu ve arazi dışında kalan nesnelerin checksum’ı kapsama dahil değildir. İki ayrı Steam hesabında E1 uzak arazi kabulü bekleniyor.
## Doğrulama ve build sonucu

| Kontrol | Sonuç |
|---|---|
| [EditMode](TestResults/EditMode.xml) | 44 geçti, 0 başarısız, 0 atlandı. Yeni test Level_01 başlangıç maskesini bağımsız hesaplanan sabit checksum ile karşılaştırır. |
| [PlayMode](TestResults/PlayMode.xml) | 16 geçti, 0 başarısız, 0 atlandı. |
| [Windows x64 Development](TestResults/Windows.json) | Windows_Gameplay Build Profile, MainMenu indeks 0 ve Level_01 indeks 1. Unity BuildReport 0 hata ve 0 uyarı bildirdi. |
| Açılış ve teslim | Ayrı [WindowsGameplay_M23E1 klasörü](../../Builds/WindowsGameplay_M23E1/). 319 dosya derleme çıktısıyla SHA-256 üzerinden eşleşti. Oyun penceresi ve Steam API açıldı, normal kapatmada API kapanışı ve çıkış kodu 0 doğrulandı. |

PlayMode testleri üretimde kullanılan TerrainJournal kodunu iki bağımsız maske üzerinde çalıştırdı. Geçersiz ID, koordinat ve yarıçap, boş kesim, tekrarlanan host isteği, çift ve sıra dışı istemci olayı, iki ardışık başarılı kesim, hatalı checksum, küçük parça temizliği ve olay sayıları denetlendi. Gerçek Local PvP sahnesinde silinen arazi sonraki Battle vs AI oturumunda başlangıç checksum’ına döndü.

Tek Steam hesabıyla gerçek FishNet host bağlantısında Level_01 üyeliği kuruldu. Konuk hazır olmadan yerel çağrı ve uzak koltuğa ait istek yolunu kullanan host mesajı maskeyi değiştirmedi. Lobi oluşturma, Ready, yeniden lobi açma ve teknik sahnede sahipli mavi zeplin regresyonları geçti. Tam iki koltuklu el sıkışması, uzaktan gelen kesimin ağ üzerinden teslimi ve uyuşmazlık halinde iki fiziksel oyuncunun menüye dönmesi manuel kabul gerektiriyor.
