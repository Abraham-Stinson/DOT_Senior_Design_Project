# M4.13-B — AI Pilot Navigation & Gameplay Action Layer

M4.13-A teknik tasarımı kullanıcı tarafından kabul edildi. M4.13-B, Campaign ve Battle vs AI maçlarında kontrollü görevlerle çalıştırılabilen bir rakip pilotu sunar. Normal oyuncu akışı pilotu kendiliğinden bağlamaz ve görev üretmez.

## Bileşenler

| Dosya | Görev |
| --- | --- |
| `Assets/Gameplay/Scripts/Core/AiPilotDriver.cs` | Tek görev yürütme, durma, tekrar deneme, zaman aşımı, iptal ve sonuç kaydı |
| `Assets/Gameplay/Scripts/Core/AiPilotNavigation.cs` | Fizik tabanlı doğrudan yol ve sınırlı alternatif rota araması |
| `Assets/Gameplay/Scripts/Core/AiPilotDebugWindow.cs` | Editör komutları ve Game View durum göstergesi |
| `Assets/Gameplay/Scripts/Core/BattleSessionBootstrap.cs` | Rakip takımın pilotunu bağlama ve yalnızca o pilotun eylemi boyunca takım yetkisini açma |
| `Assets/Gameplay/Scripts/Core/BattleMatch.cs` | Bekleyen veya kesinleşen maç sonucu kontrolü |
| `Assets/Gameplay/Scripts/Buildings/ZeppelinTowerController.cs` | AI komutlarını mevcut yanaşma ve bağlamsal eylem yürütücüsüne bağlama |
| `Assets/Gameplay/Scripts/Buildings/BuildingPlacementController.cs` | Taşıma güncellemesi, güncel düğüm yakalama ve mevcut yerleşim doğrulaması |
| `Assets/Gameplay/Scripts/Zeppelin/ZeppelinMotor.cs` | Aynı hareket hızı ve sınırlarını navigasyona açan salt okunur özellikler |
| `Assets/UI/Tests/EditMode/AiPilotNavigationTests.cs` | Doğrudan rota ve geçersiz hedef denetimleri |
| `Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.AiPilot.cs` | Gerçek sahne akışları, fizik, yetki ve yaşam döngüsü denetimleri |

Pilot, fiziksel klavye veya sanal giriş cihazı oluşturmaz. Hareket hedefi, normal motorun `SetMoveInput` vektörüne dönüşür. Docking, satın alma ve taşıma iptali mevcut bağlamsal işlemleri kullanır. İnsan koltuğunun klavye/gamepad okuması ve FishNet yetki yolu kendi koşullarıyla çalışır.

## Eylemler ve sonuçlar

| Eylem | Başarı ve başarısızlık koşulu |
| --- | --- |
| Move | Motor hedefe 0,12 dünya birimi içinde ulaşınca durur. Sınır, deniz, rota veya ilerleme denetimi görevi sonlandırabilir. |
| Dock | Pilot kendi HQ'suna yaklaşır, etkileşim mesafesinde mevcut docking işlemini başlatır ve transit biterken gerçek dock durumunu doğrular. |
| Undock | Mevcut ayrılma işlemi ve varsa HQ transiti tamamlanır. Zaten serbest olan pilot için işlem sonuç üretip hareketi sıfırlar. |
| Select Card | Açık HQ Shop'ta gerçek loadout'a ait dolu slot seçilir. |
| Purchase | Bağlamsal alış ve mevcut ekonomi doğrulaması başarılı olduğunda gerçek kargo oluşur. |
| Cancel Carry | Mevcut iptal ve geri ödeme mekanizması kullanılır. |
| Placement Request | Canlı yakalamadan alınan istek aynı pilot, kargo nesli, arazi revizyonu, konum ve varsa deposit kimliğiyle eşleşir. Eylem anında düğümler yeniden üretilir ve mevcut kurallar tekrar uygulanır. |
| Building Interaction | Aynı sahnedeki kullanılabilir dost bina hedeflenir. Top veya kalkan kulesinde etkileşim mesafesi, sahiplik, cooldown ve doluluk kontrolü mevcut controller'da kalır. |

Durumlar `Idle`, `Running`, `Succeeded`, `Failed`, `Cancelled` ve `TimedOut` olarak gözlemlenebilir. Pilot bir seferde tek görev alır. Varsayılan süre 12 saniye ve en yüksek süre 30 saniyedir. Görev süresi duraklatılmış zamanda ilerlemez. Navigasyon 0,6 saniye ilerleme görmezse rotayı bir kez yeniden deneyebilir. İptal veya başarısızlık yeni hareket girdisini sıfırlar. Başlamış mekanik yanaşma veya ayrılma transiti kendi güvenli sonuna kadar ilerleyebilir.

## Navigasyon

- Motorun hareket sınırları, deniz seviyesi, Air Tender gövdesi ve varsa kargonun birleşik sınırları rotaya girer.
- Bir fizik kutu süpürmesiyle doğrudan yol denenir. Gerekirse 0,5 dünya birimi aralıklı ızgarada, en çok 900 düğüm genişleten A* alternatif arar.
- Aynı sahnedeki `DestructibleTerrain` collider'ları yüzen adalar ve ayrık parçalar dahil engel olarak okunur. Arazi sistemi collider'ları yenileyince mevcut rota geçersiz sayılır ve bir sonraki pilot adımında tekrar hesaplanır.
- Bu aşama genel bina engeli planlaması ve Gold Deposit stratejik hedeflemesi içermez. Rota arama bütçesi dolabilir. Canlı hareketin durması sınırlı yeniden planlamaya veya açık başarısızlık sonucuna dönüşür.
- Arazi fiziği, taşıma/yerleşim kuralları ve REV-001/002 kayıtları mevcut davranışlarıyla kullanılır.

## Maç yaşam döngüsü

Campaign'de mevcut Free Combat izni, Battle vs AI'da Versus tamamlandıktan sonraki aktif maç kontrolü gerekir. İzin, duraklama veya bekleyen maç sonucu başladığında kapanır. Aktif sonuç görevleri iptal eder. Restart ve Rematch yeni sahnede eski pilotu ve görevini kaldırır. Local PvP ve Multiplayer bu rakip koltuğuna pilot bağlamaz.

## Manuel kabul

1. Unity Editor'da normal menü akışından **Skirmish → Battle vs AI → Competitive 01** maçını başlat. VS görünürken **Tools → Gameplay → Enemy AI Debug** penceresini aç ve **Bind Enemy Pilot** seç. Pilot komutlarının sinematik tamamlanana kadar kapalı olduğunu kontrol et.
2. **Undock** ile kırmızı HQ'dan ayrıl. Açık deniz üstünde dünya hedefi ver ve **Move To Target** ile ilerleme ve durmayı izle. **Dock To HQ** ile aynı gemiye dön.
3. Tekrar ayrıl. `(3.3, 0.65)` noktasına ilerle. Ardından `(-3.3, 0.65)` hedefini **Navigate Around Obstacle** ile ver. Orta ada üzerinden çizilen alternatif rotayı izle. Uçuş sırasında bir insan oyuncu atışı araziyi değiştirirse **Plans** sayacının arttığını kontrol et.
4. Hareket sırasında **Cancel Current Action** ile görevi bitir. Yeniden hareket verip Pause ve Resume ile konum ve görev süresini kontrol et. `(99, 99)` hedefiyle güvenli başarısızlık durumunu gör.
5. Campaign_01'de tutorial bitmeden komutların kapalı kaldığını ve Free Combat sonrası açıldığını kontrol et. Local PvP maçında pilot bağlamayı dene. İnsan klavye girdisini ayrı doğrula.

## Test ve görsel kayıt

Odaklı PlayMode senaryoları gerçek Main Menu akışından açılan Campaign_01 ve Competitive_01 sahnelerini kullanır. Arazi revizyonu kontrollü ve gerçek collider yeniden üretimiyle tetiklenir. Hareket testi pilot konumunu atamaz.

| Koşu | Sonuç ve kapsanan davranış |
| --- | --- |
| EditMode | **1/1.** Doğrudan rotanın tek hedef üretmesi, sınır dışı ve NaN hedeflerin reddi. |
| PlayMode — pilot | **3/3.** Competitive fiziksel hareket, HQ yanaşma ve ayrılma, gerçek satın alma ve iade, orta ada rotası, katı arazi ve sınır dışı hedeflerin reddi, tahrip sonrası yeniden planlama, zaman aşımı ve iptal, Pause/Resume, maç sonu ve Rematch. Campaign Free Combat izni, klavye izolasyonu ve Restart. Local PvP pilot bağlama reddi. |
| PlayMode — mevcut regresyon | **3/3.** Campaign tutorial yalnızca yön tuşlarıyla T14'e ulaşır. Local PvP'de klavye koltukları, ayrı mağazalar ve duraklatma saati korunur. Atanmış simüle gamepad sonuç ekranını kontrol eder ve geçersiz cihazlı Rematch reddedilir. |

Karşılaştırmada insan ve pilot aynı `ZeppelinMotor` hızını ve sınırlarını kullandı. PlayMode ölçümü, iki Air Tender'ın fizik gövdesindeki yukarı hareketi iki sabit zaman örneklemiyle karşılaştırdı.

Pilotla başarıyla bina inşa etme ve top veya kalkan etkileşimine girme ayrı birer uçtan uca senaryo olarak çalıştırılmadı. Yerleşim testinde boş istek reddi gözlemlendi. Campaign Restart burada doğrulandı. Önceki Campaign Replay zaman aşımı bulgusu kendi kabul maddesinde açık.

1920 × 1080 görüntüler, Main Menu'den başlatılan gerçek Battle vs AI maçının Game View kaydıdır.

| Görüntü | Kaydedilen durum |
| --- | --- |
| [01 — Move to Target](../Art/M4_13_B_AI_Pilot/01_AI_Move_To_Target.png) | Ayrılma sonrasında süren fiziksel hareket |
| [02 — HQ Docking](../Art/M4_13_B_AI_Pilot/02_AI_HQ_Docking.png) | Rakip pilotun kendi HQ'suna yanaşma transiti |
| [03 — Obstacle Navigation](../Art/M4_13_B_AI_Pilot/03_AI_Obstacle_Navigation.png) | Orta ada etrafındaki rota |
| [04 — Terrain Replanning](../Art/M4_13_B_AI_Pilot/04_AI_Terrain_Replanning.png) | Hasar sonrası yeni rota ve plan sayacı |
| [05 — Action Debug](../Art/M4_13_B_AI_Pilot/05_AI_Action_Debug.png) | Geçersiz dünya hedefinin reddedilmesi |
| [Test videosu](../Art/M4_13_B_AI_Pilot/06_AI_Pilot_Validation.avi) | Aynı Game View'dan 7,8 saniye hareket, yanaşma ve engel aşma |

Son odaklı test loglarında beklenmeyen gameplay istisnası görülmedi. Kayıt için kullanılan geçici Unity kopyasında bir Editor Search indeksleme istisnası Play Mode açılışında görüldü. Game View kayıt akışı beş görüntüyü tamamladı. Fiziksel gamepad ve canlı Steam kabulü önceki kapsamlarında açık.
