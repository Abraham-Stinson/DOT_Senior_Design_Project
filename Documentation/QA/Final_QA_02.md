# Final QA-02 — Gameplay, AI, fizik ve ekonomi

Unity 6000.3.26f1 · `88509c2`

Campaign_01, Campaign_02, Campaign_03 ve Competitive_01 için odaklı doğrulama. Birleşik Unity koşularında mevcut testler kullanıldı. Ek senaryolar ayrı Unity proje kopyalarında mevcut yardımcılarla yürütüldü. HQ sonucu için kontrollü hasar kullanıldığında bu sonuç gerçek bir maç sonu arayüzü testi olarak değerlendirildi. Oyuncunun gerçek profili ve kayıt dosyaları kullanılmadı.

## Bu koşudaki sonuçlar

| Koşu | Toplam | PASS | FAIL |
| --- | ---: | ---: | ---: |
| EditMode | 22 | 22 | 0 |
| Birleşik PlayMode | 50 | 48 | 2 |
| Ek odaklı PlayMode | 5 | 5 | 0 |
| Stormbreaker kontrollü AI ve ekonomi akışı | 1 | 1 | 0 |
| **Toplam** | **78** | **76** | **2** |

İki başarısız test için izole kopyadaki beklentiler güncel akışa uyarlanarak odaklı teyit yapıldı. Teyit **2/2** geçti. Bu tekrarlar ana toplama dahil edilmedi. **BLOCKED** senaryo yok. `PASS`, tabloda belirtilen örneklenen kontrolleri kapsar.

| Test grubu | Durum | Bu koşuda doğrulananlar |
| --- | --- | --- |
| Ortak sahne ayarları ve kart verisi | PASS | Dört haritada 0,75 dünya birimli grid. Cannon ve Shield Lv1–3 istatistikleri ve upgrade bedelleri. Campaign_01/02 için farklı rakip desteleri ve gelişmiş kart sahipliği sınırı. |
| Air Tender ve Local PvP | PASS | WASD/yön tuşları, ayrı oyuncu girdileri ve HQ Shop’lar, yanaşma/ayrılma, kuleye giriş/çıkış, taşıma, inşa ve iptal ilgili senaryolarda doğrulandı. Harita sınırlarının her kenarı ve hareketli hedef kaybı kombinasyonları ayrıca taranmadı. |
| Placement ve territory | PASS | Düz ve dar teras, eğim, sürekli ve yetersiz destek, darbe sonrası krater, collider ve güncel düğüm karşılaştırması. Competitive_01’de iki takım merkez yatağına kadar genişledi ve contested alan maden kurulumunu reddetti. Territory kaynakları ve takım örtüşmesi doğrulandı. |
| Ekonomi ve maden | PASS | Normal başlangıç bakiyesi ve HQ geliri, geçerli yatağa kurulum, dinamik destek, gerçek ücret düşümü, yapı satışında tek iade. Campaign_03’te Versus, diyalog, Objectives ve Defeat sırasında iki bakiye ve gelir sayacı durdu. Campaign_01 tutorial’da iki HQ’ya eşit pasif gelir gelirken AI ve Speed sayacı kilitli kaldı. Campaign ve Skirmish Pause Settings sırasında simülasyon ve gelir dondu. |
| Cannon ve Shield | PASS | Gerçek ateş ve terrain isabeti, Cannon Lv2–3 ve Shield Lv2–3 için kayıtlı ücretler, iki takımda Shield aktivasyonu ve katman durumu. Competitive_01 AI, Cannon Tower’ı 60 ve 90 altınla Lv2 ve Lv3’e yükseltti. |
| Terrain ve bina düşüşü | PASS | Gerçek mermi krateriyle maskenin ve collider’ın güncel yüzeyi, bağlı yüzeyde Mining Camp desteği ve Stormbreaker’da destek kesilince Cannon Tower’ın suyla kaldırılması doğrulandı. Competitive bağımsız ada vakası güncel grid rotasıyla yapılan teyitte geçti. |
| Campaign AI | PASS | Campaign_01/02 profil ve deste ayrımı, Campaign_01 tutorial/skip ve Pause/Resume kapısı. Campaign_03 gerçek maden, genişleme, ilk top, kalkan ve top atışı gösterdi. Daha önceki rota bulgusu açık. |
| Competitive_01 sonuçları ve maç yaşam döngüsü | PASS | Local PvP ve Battle vs AI için kontrollü HQ sonuçlarının altı varyantı. İki modda Rematch, tek sonuç, ilk değerler, Versus ve menü dönüşleri. İki ek maçta Campaign anlatısı, yıldız, ödül, final kartı ve Campaign kayıt değişikliği oluşmadı. Campaign_02/03 Retry doğru bağlamla açıldı ve eski maç, AI, mermi ve geçici ekonomi sıfırlandı. |
| Ayrı, tam mekanik matrisi | NOT RUN | Her haritada doğal tam maç ve her seviyede düşme matrisi yeniden yürütülmedi. Bu koşuda toplam çoklu maden gelirinin ayrı ölçümü, her yetersiz altın kombinasyonu, tüm Shield yönlerinden gerçek mermi isabeti, Campaign_02’de baştan sona yeni AI savaş koşusu ve Campaign_03’te AI Cannon yükseltmesi doğrulanmadı. Competitive_01 Normal profili güncel koşuda oynatıldı. Easy/Hard için önceki çalışma ve güncel profil testleri esas alındı. |

## Stormbreaker açık AI rota kaydı

Tek kontrollü Hard koşusunda oyuncu saldırmadan Red gerçek altınla doğu yatağına Mining Camp kurdu. Sonuçlar maç saatine göredir. Doğu yatağı yaklaşık **8. saniyede** doldu ve maden **5 altın** ödeme üretti. İlk Cannon Tower yaklaşık **11. saniyede** East Defensive Ridge’de `(6,14; 0,05)` noktasına kuruldu. İlk kule etkileşimi reddedildi, pilot sonraki denemede kuleye ulaşıp ateş etti. Shield Tower yaklaşık **105. saniyede** `(3,72; −0,72)` noktasına kuruldu, ardından etkinleştirildi. İnşa olayı mevcut taşıma ve yerleşim doğrulamasından geçti. Taşıma anı ayrı bir ölçüm olarak kaydedilemedi.

AI **10 gerçek mermi** ateşledi, Shield Tower’ı **45 altınla Lv2** yaptı ve kontrollü Blue HQ imhasında durdu. Aynı koşuda Cannon Tower yükseltmesi gözlenmedi. Önceki `No route around terrain` hatası yeniden oluşmadı. İlk reddedilen kule etkileşimi `Building interaction rejected` olarak kayda geçti ve pilot toparlandı. Önceki Shield taşıma ve HQ/kule rotası bulgusu tek koşuyla kapatılmadı.

## Bulgular

Yeni oyuncu hatası doğrulanmadı. İlk koşunun iki başarısızlığı eski test rotası veya arayüz bağlantısıyla ilişkili. Teyitte yalnızca izole kopyadaki test senaryoları uyarlandı. Projedeki test dosyaları korunuyor. QA-03’te bu iki test beklentisi ile QA-01’in açık oyuncu bulguları ele alınabilir. Stormbreaker rota kaydı açık kalır.

| Kimlik | Öncelik | Mekanik ve tekrar üretme | Beklenen | Gözlemlenen ve teyit |
| --- | --- | --- | --- | --- |
| QA02-T01 | P3 · test | Campaign_01 `AdditiveResultsReuseNavigationAndRetryContext(Campaign)`. Kontrollü beraberlikten sonra Retry, ardından Blue HQ imhası ve Main Menu dönüşü. | Etkin sonuç ekranından Main Menu’ye dönülür. | Test eski sonuç ekranının gizli düğmesini çağırdı ve geçiş zaman aşımına uğradı. Etkin `BattleResultOverlay.MainMenuButton` ile aynı senaryo geçti. |
| QA02-T02 | P3 · test | Competitive_01 `CompetitiveFloatingTowerIsDestroyedOnAnotherIsland`. Eski sabit koordinatlarla yüzen adaya balon zinciri kur. | Geçerli balon düğümleriyle adaya erişilir. Kule farklı adaya düştüğünde kaldırılır. | Eski hedefe en yakın geçerli aday `0,79057` uzaktaydı. Test, kule kurulmadan önce `≤ 0,75` hedef uzaklığı kontrolünde durdu. Güncel 0,75 grid rotasıyla kule kuruldu ve düşüş `DifferentTerrain` nedeniyle kaldırıldı. |

## Önceki kanıtlar ve sınırlar

- REV-002/BUG-006 entegrasyonunda EditMode 28/28 ve ilk PlayMode 28/31 geçti. Eski grid/yüzey beklentilerine bağlı üç senaryo odaklı tekrarda geçti. Önceki kabul, teraslar, dar basamak, eğim, reddedilen destek ve krater yerleşimi için referans alındı. [REV-002](REV_002_Campaign_02_Integration.md)
- BUG-004/005/006 kapanış koşusunda PlayMode 117/117 geçti. BUG-004 için dinamik desteğin geçici görsel kabulü ve REV-001 açık kalır. [Terrain ve destek QA](M3_4_QA_R3_Terrain_Surface_Support_Placement.md)
- Stormbreaker’ın üst/alt rotaları ve yüzen yatağa ücretli Mining Camp kurulumu önceki Game View koşusuna aittir. [Campaign_03 QA](Campaign_03_Terrain_R1_Unity_Integration.md)
- Önceki AI kapanışında son birleşik PlayMode 6/7, odaklı Rematch 1/1 idi. Easy/Hard uzun maçları ve kontrollü Shield yükseltmesi bu önceki kapsamdan referans alındı. [Enemy AI QA](M4_13_Enemy_AI_Implementation_And_QA.md)
- Fiziksel cihaz, canlı Steam, performans ve güncel Windows Player bu koşunun kapsamı dışında. QA-01 kayıtları açık kalır. Kod, asset, balans ve kullanıcı kayıtları değiştirilmedi.
