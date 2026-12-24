# Campaign_02 R1 ve REV-002

Kullanıcı Campaign_02, Integration R1, REV-002 ve BUG-006 manuel kabulünü tamamladı. Campaign_01 zaferinden sonra bölüm erişimi, açılış ve R1 bilgi paneli düzeltmeleri 24 Aralık kapanışına dahil edildi.

| Harita | Önceki Balloon ve Tower örnekleme aralığı | Yeni ortak aralık |
| --- | ---: | ---: |
| Campaign_01 | 1,00 | 0,75 |
| Campaign_02 | 0,50 | 0,75 |
| Competitive_01 | 1,00 | 0,75 |

`TerritorySystem.PlacementNodeSpacing` sahne başına aralık ayarının yerini aldı. Üç sahnede grid orijini (0, 0), dünya ölçeği (1, 1, 1). Balonlar iki boyutlu hava grid’ini kullanıyor. Kuleler her 0,75 birimlik sütunda açık arazinin yüzey katmanlarını ayrı ayrı tarıyor. Merkezde geçerli yer yoksa aynı hücrede ±0,125 ve ±0,25 birim içinde destekli bir konum aranıyor. Bulunan kule konumu bu nedenle nominal çizgiden biraz sapabiliyor.

Her kule adayı mevcut eğim, kesintisiz taban desteği, gövde açıklığı, bina ve HQ çakışması, su seviyesi ve territory kontrollerinden geçiyor. Yerleştirmenin son onayı güncel maskeden adayları tekrar üretiyor. Oyuncu, AI ve multiplayer host aynı üretim ve onay yolunu kullanıyor. Mining Camp adayları gerçek Gold Deposit ankrajları üzerinden üretiliyor.

Campaign_02 harita paneli bölüm kataloğundaki Terrain R1 görselini kullanıyor. Açılış Campaign_01’in Blue Fleet ve Red Fleet etiketlerini, letterbox ve diyalog oynatıcısını kullanıyor. Geçici İngilizce satırlar ikinci bölümün Preview Catalog kaydında düzenlenebilir. Hedef ekranı kapandıktan sonra gameplay başlıyor.

Game View kaydında Blue, normal terasta, dar kademede ve kontrollü kesimle oluşan kraterde ayrı ayrı 45 G harcayarak Cannon Tower kurdu. Panelde Terrain R1 thumbnail’i ve Fight görünüyordu. Diyalog ve hedef ekranlarında maç saati ilerlemedi. Diyalog sırasında başlangıç altını ve AI inşa sayısı da sabit kaldı.

Üç node görüntüsü 1920 × 1080 ve ortografik boyut 5,625 ile alındı. Camgöbeği işaretler balon, altın renkli işaretler kule adaylarını gösterir. Campaign_01 ve Competitive_01 başlangıç territory’sinde, Campaign_02 ise Blue genişlemesinden sonra çekildi. Görünen aday sayısı mevcut takım alanına bağlıdır.

- [Campaign_01](../Art/REV_002_Campaign_02/Nodes_Campaign_01.png) · [Campaign_02](../Art/REV_002_Campaign_02/Nodes_Campaign_02.png) · [Competitive_01](../Art/REV_002_Campaign_02/Nodes_Competitive_01.png)
- [Bilgi paneli](../Art/REV_002_Campaign_02/01_Campaign_02_Panel.png) · [VS](../Art/REV_002_Campaign_02/02_Campaign_02_Versus.png) · [Diyalog](../Art/REV_002_Campaign_02/03_Campaign_02_Dialogue.png) · [Hedefler](../Art/REV_002_Campaign_02/04_Campaign_02_Objective.png)
- [Düz teras, dar teras ve krater kaydı](../Art/REV_002_Campaign_02/05_Terrace_And_Crater_Placement.mp4)

## Odaklı doğrulama

- EditMode 28/28 geçti. Üç sahnenin grid aralığı, orijini ve ölçeği ile Campaign ödül ve ilerleme kuralları kontrol edildi.
- İlk PlayMode koşusu 28/31 geçti. Üç başarısız senaryo eski grid koordinatlarına veya önceki yüzey yüksekliği beklentisine bağlıydı. Güncellenen tutorial, su sınırı ve krater senaryoları odaklı tekrar koşularında geçti.
- Son krater, Gold Deposit ve Competitive_01 tartışmalı alan koşusu 3/3 geçti. Competitive_01’de iki oyuncu merkez yatağa doğru gerçek balonlar kurdu. Ortak kapsama oluşunca iki oyuncunun da Mining Camp yerleştirmesi reddedildi.
- Zemin çözücü kontrolleri eğimi, dar basamağı, kesintili desteğin reddini, krateri ve tekrarlanan arazi kesimlerini kapsadı. Battle vs AI PlayMode kontrolünde gerçek satın alma, inşa ve ateşleme doğrulandı.
- Campaign_02’nin gerçek Campaign menüsü akışında Red AI, açılış bittikten sonra Territory Balloon ve destekli bir Cannon Tower satın alıp kurdu. Bu kontrol ayrı bir test profiliyle çalıştı.
- Beş FishNet regresyonu geçti. Ayrı yerel istemci ve host arasında gameplay iletileri ve arazi eşitlemesi doğrulandı. Aynı yerleştirme kuralları host eylem yolunda da kullanılıyor. İki bilgisayarlı canlı Steam kabulü açık.
- Görsel kayıt ve Campaign_02 AI koşuları tamamlandı. İzole Unity kopyasının açılışında Unity Editor Search indeksleme hatası ve D3D12 yükleme uyarısı görüldü.

Manuel kabul için Campaign haritasında ikinci bölümü seçip R1 görselini, yıldızları ve Fight durumunu kontrol edin. Ardından açılış sırasını izleyip kuleyi düz teras, dar kademe ve uygun kraterde deneyin. Desteğin kesildiği noktada, su içinde ve ortak takım alanında yapının kurulamadığını kontrol edin.

## Campaign ilerlemesini geri alma

Unity Edit Mode’da **Tools → Boom & Balloon → Campaign Progression** yolunu açın. Son tamamlanan bölümü ve kaldırılacak kartları kontrol edin. **Rollback Last Completed Level** düğmesi, onaydan sonra yalnızca o bölümün zafer ve challenge yıldızlarını temizler. Bir önceki bölüm tamamlandıysa geri alınan bölüm erişilebilir kalır. Shield Tower ve ödül animasyonu, Campaign_02 yeniden kazanıldığında tekrar açılır.

Her işlemden önce önceki Campaign kaydı, Unity’nin yerel kullanıcı veri dizinindeki `CampaignProgressionBackups` klasörüne JSON olarak yazılır. **Show Last Backup** son dosyanın konumunu gösterir. Mevcut kayıt yapısı zafer ve challenge yıldızlarını saklar. En iyi süre veya skor için ayrı bir kalıcı alan bulunmuyor.
