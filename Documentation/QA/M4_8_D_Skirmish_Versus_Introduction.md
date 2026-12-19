# M4.8-D — Skirmish Versus Introduction

Local PvP ve Battle vs AI, Main Menu’den başlayan gerçek Skirmish akışında ortak BattleIntroduction prefabını kullanır. Battle Preparation'da FIGHT sonrası seçili Competitive sahnesi tek sefer yüklenir. Açılan letterbox ve karartmayı mevcut Blue ve Red Classic Pirate gemi animasyonları izler. Gemi ve VS giriş animasyonları tamamlanınca **2 saniyelik** bekleme başlar. Versus kaybolup letterbox tamamen kapandığında gameplay ve HUD etkinleşir.

Local PvP’de **Player 1 VS Player 2**, Battle vs AI’da **Player 1 VS AI** görünür. Bu akışların mevcut maç bağlamında oyuncu adı alanı olmadığı için varsayılan koltuk adları kullanılır. Mevcut Pirata One, Nunito, renkler ve gemi görselleri paylaşılır. Campaign, kendi Blue Fleet / Red Fleet başlıklarını ve Versus → Story Dialogue → Objective akışını kullanmaya devam eder. Skirmish doğrudan Versus’tan oynanışa geçer.

Mevcut süreler saniye cinsinden letterbox açılışı **0,40**, gemi girişi **0,45**, VS beklemesi **2,00**, VS çıkışı **0,25** ve letterbox kapanışı **0,35**.

## Uygulama

- `BattleLaunchService` mevcut Campaign başlangıç kilidini isteğe bağlı Skirmish Versus için kullanır. Kilit açıkken BattleSessionBootstrap simülasyon ve kontrol yetkisini, HUD başlangıcını ve pasif geliri erteler. Kilit açıldığı karede mevcut frame koruması uygulanır. Sonraki geçerli basışlar atanmış oyuncunun gameplay girdisi olarak alınır.
- `BattleMatch` Skirmish aktif süresini simülasyon adımlarından ölçer. Campaign Speed ve Campaign metrikleri Campaign’e özel kalır. AI karar davranışı M4.13 kapsamındadır.
- `ScreenRouter` mevcut BattleLaunchContext üzerinden haritayı, çözülmüş Random Map sonucunu, loadout’ları, ekipleri, cihaz atamalarını ve difficulty değerini iletir. Aynı bağlam yükleme, Versus ve maçta kullanılır.
- `CampaignIntroduction.cs` ve mevcut `BattleIntroduction.prefab` yalnızca Versus kullanan yolu ve isim bağlarını paylaşır. `OfflineMatchIntegrationTests.SkirmishVersus.cs` iki gerçek menü yolunda kilidi doğrular.

## Odaklı PlayMode doğrulaması

Unity 6000.3.26f1 son koşusunda **6/6** test geçti. Local PvP ve Battle vs AI senaryoları gerçek Main Menu, Skirmish ve Random Map akışından başladı. Testler isimleri, iki gemi sprite’ını, giriş sonrası beklemeyi, aynı maç bağlamını, kartları, cihazları ve harita kimliğini doğruladı. Kilit açıkken oyuncu konumları, HUD görünürlüğü, aktif süre ve pasif gelir sayacı kontrol edildi. Letterbox kapandıktan sonra HUD, yeni HQ Shop girdisi, aktif maç saati ve pasif gelir çalıştı. Geçiş boyunca basılı kalan onay tuşu mağazayı açmadı.

Klavye + simüle gamepad ile iki simüle gamepad senaryoları, girişten sonra cihaz ayrımını ve mevcut gameplay davranışını doğruladı. İki Campaign regresyon testi First Voyage girişini ve Tutorial’ın Free Combat’a ulaşmasını kontrol etti. Bu koşuda Campaign Replay zaman aşımı senaryosu yeniden çalıştırılmadı.

## Game View kayıtları

Üç teslim görseli gerçek Main Menu akışından **1920 × 1080** olarak alındı. Local PvP için **1280 × 720**, Battle vs AI için **2560 × 1440** yerleşimi ayrıca incelendi. Üç çözünürlükte VS, isimler, gemiler ve bantlarda taşma görülmedi. Sessiz **5,86 saniyelik** MJPEG/AVI video, Local PvP FIGHT onayından açık HUD ile gameplay başlangıcına kadar gerçek Game View karelerini içerir.

- [01 — Local PvP Versus](../Art/M4_8_D_Skirmish_Versus/01_Local_PvP_Versus.png)
- [02 — Battle vs AI Versus](../Art/M4_8_D_Skirmish_Versus/02_Battle_vs_AI_Versus.png)
- [03 — Skirmish gameplay başlangıcı](../Art/M4_8_D_Skirmish_Versus/03_Skirmish_Gameplay_Start.png)
- [04 — Sinematik geçiş videosu](../Art/M4_8_D_Skirmish_Versus/04_Skirmish_Versus_Transition.avi)

## Manuel kabul

1. Main Menu → Skirmish → Local PvP yolundan Competitive 01 veya Random Map seçin. İki geçerli cihazla katılıp READY onaylarını tamamlayın. Editor testi için mevcut Shared Keyboard seçeneği kullanılabilir.
2. FIGHT sonrasında iki doğru gemiyi ve **Player 1 VS Player 2** yazısını izleyin. Versus sırasında hareket ve HQ Shop girdilerini deneyin. HUD, altın artışı ve gameplay, letterbox tamamen kapandıktan sonra başlamalı.
3. Battle vs AI yolunda aynı kontrolü **Player 1 VS AI** için tekrarlayın. Campaign_01'i açıp Versus sonrasında Story Dialogue ve Objective sırasını kontrol edin.

## Açık QA

Fiziksel gamepad ve gerçek iki bilgisayarlı Steam doğrulaması açık. Cihaz senaryoları Unity Input System simüle cihazlarıyla çalıştırılır. Campaign Replay zaman aşımı önceki QA kaydında açık. REV-005 ilk sürüm öncesi zorunlu backlog’da duruyor.

Son PlayMode ve Game View oynanışında beklenmeyen gameplay istisnası saptanmadı. Ayrı Unity doğrulama kopyasının Editor açılışında Unity Search dizinleme istisnası, kapanışında iki JobTempAlloc uyarısı kaydedildi.
