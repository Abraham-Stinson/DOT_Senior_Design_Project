# M2.3-E2 · Bina desteği, düşüş ve ağ sunumu

## Uygulama

BuildingSupport eski BuildingFallTester içindeki ayak yüksekliği, destek toleransı (0,003), bileşen devamlılığı, izin verilen yüzey sütunları ve en yüksek zemine iniş kurallarını çalıştırır. TerrainChanged bildirimi sabit binanın desteğini yeniden değerlendirir. Destek sürerken yeni oyuklar geçerli sütun aralığını daraltabilir. Düşüş sırasında gelen her kesim bileşen devamlılığını günceller. Fizik adımı yalnız Y koordinatını değiştirir. Aynı kaynak arazi, geçerli bileşen ve yüzey katmanı üzerine iniş Grounded durumuna döner. Geçersiz iniş veya dünya alt sınırı Destroyed durumuna götürür. Bu son durumda görsel kapanır ve bina devreden çıkar.

Campaign, Battle vs AI ve Local PvP aynı BuildingActor ve BuildingSupport yolunu kullanır. Online PvP’de devreye giren rol, mevcut FishNet oturumunun sunucu rolüdür. Host tek bir BuildingSupport oluşturur. Konuk yalnız sunum bileşenini kullanır. Konukta arazi desteği sorgusu, yerel düşme kararı veya sunucuda bina durumu kabul eden bir mesaj işleyicisi bulunmaz.

Gerçek Level_01 içindeki mevcut test işareti, Inspector’daki kaynak arazi ve aynı kare sprite ile prefabı hazırlamak için kullanılır. Doğrudan Editor testinde mevcut nesne üzerinde aynı simülasyon çalışır. Menüden girilen maçta işaretin konum ve ölçeğinde prefab örneklenir. Geliştirme örneği Editor ve Development Build’de oluşturulur. Sabit sahne binasının kimliği 1’dir. Aynı kimlik farklı maçlarda maç kimliğiyle ayrılır. Gelecekte birden fazla bina için maç içinde benzersiz kimlik sağlanmalıdır.

## FishNet ve E1 bağı

Binanın sahnede bilinen başlangıç kimliği iki uçta aynıdır. Yeni bir NetworkObject veya Zeppelin prefab kaydı gerekmiyor. Host, E1’in başlangıç doğrulaması bittikten sonra gerçek sahne üyesi olan kimliği doğrulanmış konuğa güvenilir FishNet broadcast gönderir. Tam durum, maç ve bina kimliği, artan seri, uygulanmış E1 kesim sırası, poz, rotasyon ve Grounded/Falling/Destroyed değerini taşır. İlk poz, durum veya arazi sırası değişimi hemen yayımlanır. Düşme sırasında ara pozlar en fazla 20 Hz örneklenir. E1 checksum ve ayrılma işlemleri korunur.

Konuk eski serileri, yanlış maç/bina kimliğini ve geriye giden arazi sırasını eler. En yeni tam durum, gerekli E1 sırası yerelde uygulanana dek bekler. Düşerken yalnız Y pozisyonu yumuşatılır. Grounded ve Destroyed tam yetkili pozu kullanır. Destroyed alındıktan sonra eski durum binayı geri getiremez. Bina örnekleri, seri ve abonelikler Level_01 yaşam döngüsüne bağlıdır.

## Dosyalar

| İşlem | Proje yolu |
|---|---|
| Yeni | Assets/Gameplay/Scripts/Buildings/BuildingSupport.cs · doğrulanmış destek ve düşüş algoritması |
| Yeni | Assets/Gameplay/Scripts/Buildings/BuildingActor.cs · oturum rolü, durum, mesaj ve sunum |
| Yeni | Assets/Gameplay/Prefabs/Buildings/DevelopmentBuilding.prefab · mevcut sprite ile geliştirme binası |
| Değişti | Assets/Gameplay/Scripts/Buildings/BuildingFallTester.cs · doğrudan Editor ve Development test kurulumu |
| Değişti | Assets/Gameplay/Scripts/Core/BattleSessionBootstrap.cs ve Assets/Gameplay/Scenes/Level_01.unity · oturum açılışı ve prefab bağlantısı |
| Değişti | Assets/Gameplay/Scripts/Terrain/TerrainSync.cs · E1 hazır durumu ve uygulanmış sıraya salt okunur erişim |
| Yeni | Assets/UI/Tests/PlayMode/BuildingFallTests.cs · destek senaryoları ve sunum sırası |
| Değişti | Assets/UI/Tests/PlayMode/NavigationTests.cs · offline giriş, tek host simülasyonu ve sahne kapanışı |
| Yeni | Documentation/QA/PendingMultiplayerAcceptance.md · E1 ve E2 uzak kabul kaydı |

Yeni Unity scriptleri ve prefab kendi meta dosyalarını içerir. Paketler, NetworkFoundation, ağ zeplinleri ve FishNet spawnable prefab listesi korunmuştur.

## Offline kabul

1. Windows Development oyuncusunu açın. Steam kapalıyken Campaign → Level 1 → hazırlık → diyalog adımlarından Level_01’e girin. Adanın ortasındaki küçük mavi bina sabit durmalı. Gemi veya zeplin ile karıştırmamak için kara yüzeyindeki kareyi seçin.
2. Sol Shift basılıyken binanın ayak merkezindeki kahverengi yüzeye sol tıklayın. Bina dikey düşüp krater kenarından destek alınca durmalı. Yeni ayağın altına ikinci kez tıklayın. Yalnız Y değişmeli. Düşerken yeni kesimle de deneyin.
3. Sağ ve sol alt kenara iki kesimle sivri bir destek bırakın. Geçerli kaynak katmanındaki tek uç destek için yeterlidir. Bina yana devrilmemeli. Bina tabanından aşağı doğru yolu tamamen açın. Dünya sınırına ulaşınca bina kaybolmalı.
4. Menüye dönün. Skirmish → Battle vs AI ve ardından Local PvP yollarında yeni maç açın. Her defasında arazi ve bina ilk yerinde, hasarsız başlamalı.
5. Eski kontrollü senaryolar için Editor’da Level_01’i tek başına açın. Play öncesi TestCannonTower işaretini ve gerekli TerrainLayerTest veya TerrainSeparationTest nesnesini etkinleştirin. İlk oyuk için TerrainLayerTest üzerinde Prepare On Start seçin. Open Cavity’yi ayrı denemelerde kapalı/açık tutun. Çatıyı Destroy Tower Support komutuyla kaldırın. Dinamik oyuk için Prepare On Start kapalıyken Play’de Create Cavity ve ardından Destroy Tower Support kullanın. Yeni alttaki katmana inişte bina yok olmalı.
6. Ayrılma denemesinde yeni Play oturumunda Separate Terrain ve Destroy Tower Support komutlarını sırasıyla kullanın. Farklı bileşene iniş reddedilmeli. Bağımsız arazi denemesinde ikinci araziyi etkinleştirip işaretin Other Terrains listesine ekleyin, test binasını üstteki kaynak adaya yerleştirin ve altındaki desteği kaldırın. Alt adaya iniş terminal olmalı. Bu Editor kurulumlarını kaydetmeden Play testini bitirebilirsiniz.

## Ertelenen iki bilgisayarlı kabul

1. Aynı E2 build klasörünün tamamını A ve B bilgisayarına kopyalayın. İki farklı arkadaş Steam hesabı kullanın. EXE’nin yanında steam_appid.txt değeri 480 olmalı. İki makinede oyunu PowerShell’den açarken `& '.\Untitled Pirate Game.exe' -logFile "$PWD\E2-host.log"` komutunu kullanın. B’de log adına E2-guest.log yazın.
2. MainMenu → Multiplayer üzerinden A lobby kursun. B davet veya ID ile katılsın. İki Ready sonrası A maçı başlatsın. Her logda Terrain E1 Ready ve ilk Building E2 Grounded satırlarını, ortak maç ve bina kimliklerini kontrol edin.
3. A ve ardından B, yukarıdaki offline adımlardaki ayak kesimlerini sol Shift + sol tık ile yapsın. Her iki uçta düşüşü izleyip kaydedin. Geçiş loglarında serial, terrain, durum, X/Z, rotasyon ve son iniş Y değerlerini karşılaştırın. Geçiş logu kabul edilen ağ pozunu gösterir. Ekran kaydında konuk inişi ve deliğin görünme sırasını ayrıca doğrulayın.
4. İki uç eş zamanlı ve peş peşe patlamalar üretsin. Aynı binada en az iki düşme ve güvenli iniş, ardından terminal olay oluşturun. Konukta ara pozlar yumuşak olabilir. Son iniş pozu ve terminal sonuç eşleşmeli. Destroyed sonrasında tek uçta kalan veya yeniden görünen bina olmamalı.
5. Düşüşte konuğu kapatın. Sonraki denemede hostu kapatın. Kalan tarafın menüye dönüşünü kontrol edin. Yeni lobby ve maç açın, eski kesimler ve bina durumları taşınmamalı. Rolleri değiştirin. İki logu, kullanılan build’i ve görüntüleri [kalıcı kabul kaydındaki](../QA/PendingMultiplayerAcceptance.md) ilgili satırlara ekleyin.

## Sınırlamalar

Sabit geliştirme binası için geç katılım, dinamik yerleştirme ve üretim kimlik dağıtıcısı bu teslimata dahil değildir. Sunum E1’deki arazi farkı için aynı maç kapatma davranışına dayanır. Gecikme altında görüntü akıcılığı ve iki hesaplı uzak düşüş doğrulaması fiziksel kabul bekliyor.

## Doğrulama sonuçları · 29 Kasım 2026

| Doğrulama | Sonuç |
|---|---|
| [EditMode](TestResults/EditMode.xml) | 44/44 geçti. Atlanan test yok. |
| [PlayMode](TestResults/PlayMode.xml) | 25/25 geçti. Dokuz yeni E2 test vakası ve on altı mevcut test çalıştı. |
| [Windows_Gameplay Build Profile](TestResults/Windows.json) | Unity 6000.3.26f1, Windows x64 Development, MainMenu indeks 0 ve Level_01 indeks 1. BuildReport 0 hata, 0 uyarı bildirdi. |
| [Teslim klasörü](../../Builds/WindowsGameplay_M23E2/) | Profil çıktısıyla dosya bazında SHA-256 eşleşmesi. Windows oyuncusu ve Steam API açıldı, normal pencere kapatmasında API kapandı ve süreç 0 koduyla çıktı. |

PlayMode’da ilk destek, sivri uç, krater, tekrarlı iniş, düşüşte yeni arazi kesimi, X/rotasyon, bağımsız ada, kopuk bileşen, ilk açık/kapalı oyuk, dinamik oyuk ve dünya alt sınırı denetlendi. Sunum testleri, üretimdeki mesaj alıcısına kontrollü bina durumları iletti ve arazi sırasını bekleme, seri eleme, kesin iniş pozu ve terminal görünmezliği kontrol etti. Gerçek tek hesaplı Steam hostu ile Level_01 sahne üyeliği testinde yalnız bir bina simülasyonu bulundu. Offline menü akışlarında sahne kapanınca binanın kaldırıldığı ve sonraki maçta yeniden oluşturulduğu doğrulandı.

İki hesap arasında E1 kesim teslimi ve E2 bina durumunun FishNet/Steam üzerinden uzak sunumu bu çalıştırmada ölçülmedi. Bu satırlar kalıcı kabul kaydında bekliyor.
