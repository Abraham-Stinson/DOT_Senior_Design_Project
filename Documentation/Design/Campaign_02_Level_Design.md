# Campaign_02 · Kırık Geçit

**Görev** Batıdaki güvenli madeni işlet, karşı kıyıya ileri üs kur ve doğudaki düşman HQ’yu yok et. Oyuncu alçak geçitte hızlı ama kırılgan bir mevziyle yüksek yan rafta daha uzun bir genişleme rotası arasında seçim yapar.

![Campaign_02 onaylı yan görünüş şeması](../Art/Campaign_02_Layout/Campaign_02_Schematic.png)

| Alan | Önerilen tasarım |
| --- | --- |
| Harita ve inşa | Batı ve doğu terasları kuru ilk inşa yüzeyleri sağlar. Alçak orta ada çekişmeli altın yatağını taşır. Ayrık üst raf ve alçak geçit farklı atış açıları sunar. Doğu sırtı top hatlarını böler. Ortak 0,75 birimlik ızgara kule adaylarını örnekler. Merkez reddedilirse mevcut destek kurallarıyla hücre içinde yakın konumlar aranır. |
| Başlangıç ve ekonomi | Blue HQ batıda, Red HQ doğuda. İki Air Tender bağlı başlar. Hazır bina yok. Taraf başına 100 G ve 60 G/dk pasif gelir var. Batı ve doğuda birer korunaklı yatak, ortada genişleme ödülü vardır. |
| AI | Normal profil kullanılır. Red AI doğu madenini işletir ve top mevzisi için genişler. İlk top kurulduğunda geçerli bir savunma noktası ve bütçe bulursa Shield Tower’a öncelik verir. Satın alma, destek, yerleşim ve ateşleme mevcut kurallarla gerçekleşir. |
| Blue oyuncu | Territory Balloon, Mining Camp, Cannon Tower. |
| Red AI | Territory Balloon, Mining Camp, Cannon Tower, Shield Tower. |
| Bölüm ilerlemesi | Campaign_01 zaferi Campaign_02 erişimini açar. Versus ve hedef ekranının ardından bölüm serbest savaşa geçer. |
| Yıldızlar | Zafer için düşman HQ’yu yok et. Hız için aktif savaş süresi en fazla 6 dakika. Hayatta Kalma için Blue HQ canı en az %50. Bu eşikler oynanış testlerine göre dengelenecek. |

## İlk zafer ödülü

1. İlk Campaign_02 zaferi Shield Tower’ı kalıcı olarak açar ve ödülün alındığını kaydeder.
2. Kart kazanma animasyonu Victory UI açılmadan önce oynar. Animasyon tamamlanınca Victory UI gösterilir.
3. Oyuncu Enter ile animasyonu geçip doğrudan Victory UI’a ulaşabilir. Kalıcı açılım geçişten bağımsızdır.
4. Tekrar zaferlerinde Victory UI doğrudan açılır. Kart kazanma sekansı bir kez oynar.

Unity sahnesi `Assets/Gameplay/Scenes/Campaign_02.unity` konumundadır. Görsel kabul alan dört R1 paketi `Assets/Gameplay/Art/Terrain/Campaign_02_R1` altında 192 PPU artwork ve hizalı 64 PPU çarpışma maskesi kullanır. Yerleşim ve altın ankrajları `Pirate_Game_Art/05_Environment/Terrain/Campaign_02_R1/Unity_Integration.md` dosyasından alınmıştır.

İlk uygun zafer ödülü, animasyon açılmadan önce `BoomAndBalloon.Campaign.Completions.v1` PlayerPrefs kaydına yazılır. Kart gereksinimi mevcut katalogdan okunur. Bölümün tekrar oynanması önceki yıldızları korur ve yeni kazanılan yıldızları kayda ekler.

## İlk arazi paketiyle yapılan Unity doğrulaması

Campaign_01 zaferinden sonra Campaign haritasındaki ikinci düğüm açıldı. Campaign_02’de dört parçanın çarpışma geometrisi ve üç altın yatağının desteği doğrulandı. Red AI gerçek altın harcayarak maden ve top kurdu, ateş etti ve Shield Tower’ı iki katmanla etkinleştirdi.

Ödül kontrolleri için maç sonucu yerleşik HQ hasar API’siyle tetiklendi. İlk zaferde kart animasyonu gösterildi ve basılı kalan Enter Victory menüsüne taşınmadı. İkinci bir Unity sürecinde sahiplik geri yüklendi. Tekrar zaferi doğrudan Victory ekranını, sonraki Replay ve yenilgi ise Defeat ekranını açtı. İki saldırı hattının oynanış dengesi manuel kabulde değerlendirilecek.

Kart ödülü ve maç yapılandırması EditMode testleri **23/23** geçti.

[1920 × 1080 Game View](../Art/Campaign_02/01_Campaign_02_Game_View.png) · [Shield Tower ve kart ödülü videosu](../Art/Campaign_02/02_Shield_Defense_And_Card_Unlock.mp4)

## Terrain R1 Game View

Oyun görüntüsü onaylı Photoshop panosundaki ada yerleşimini ve normal kamera ölçeğini koruyor. Unity’de canlı HUD ve takım alanları görünüyor. Mevcut su katmanı su altındaki kayaya Photoshop panosundan daha açık, mavi-gri bir ton veriyor. Altın parıltıları oyun süresine göre değişiyor.

Dört import testi **4/4** geçti. İki Game View koşusunda Campaign menüsünden giriş, dört ayrı collider, üç yatağın zemin desteği ve HQ açıklığı doğrulandı. Blue gerçek altınla batı terasında Mining Camp ve Cannon Tower, üst rafta Cannon Tower kurdu. Alçak geçitteki yatağı Territory Balloon ile takım alanına aldı. Kontrollü destek kesiminde batı topu düştü ve suya temasla kaldırıldı. Red AI doğu alt terasında Cannon Tower ve Shield Tower’ı birlikte kurdu, iki katmanlı kalkanı etkinleştirdi ve gerçek bir top mermisi araziyi kesti. Test ilerlemesi bellekte tutuldu.

REV-002 öncesindeki 0,50 birimlik ızgara kontrolünde doğu üst sırtında X = 2,50 ve X = 3,50 çifti geçerliydi. Canlı Red koşusunda alt terastaki top X ≈ 4,98 konumunu aldı. Topun tabanı X ≈ 5,26’daki altın yatağının maden tabanıyla çakıştığı için o inşa sırası madeni boş bıraktı. Daha sonra ortak 0,75 birim standardı uygulandı. Kullanıcı bölüm tasarımını, Terrain R1 artwork’ünü, entegrasyonu ve oynanışı kabul etti. [Son yerleşim doğrulaması](../QA/REV_002_Campaign_02_Integration.md)

[R1 bölüm başlangıcı, 1920 × 1080](../Art/Campaign_02_Terrain_R1/01_Campaign_02_Terrain_R1.png) · [R1 oynanış kaydı](../Art/Campaign_02_Terrain_R1/02_Campaign_02_Terrain_R1_Gameplay.mp4)
