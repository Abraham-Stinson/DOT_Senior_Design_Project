# M3.5-C-R2 — Campaign_01 statik çevre entegrasyonu

10 Aralık 2026 · Campaign_01 nihai manuel kabulü geçti. [Kapanış kaydı](../QA/M3_5_C_Campaign_01_Final_Acceptance.md)

Unity 6000.3.26f1 · 10 Aralık 2026

## Sahne, import ve çizim sırası

`Campaign_01.unity` içindeki mevcut `Environment/Background` ve `Environment/Sea` dalları kullanıldı. Katmanların her biri bağımsız bir SpriteRenderer. Su altı dekorasyonu Inspector’dan kapatılabilir. Eski `SeaVisual` nesnesinin konumu ve bileşenleri duruyor, renderer’ı kapalı. Arka planın birleşik PNG’si referans olarak kaldı.

| Düğüm | İçe aktarılan PNG | Default sırası |
|---|---|---:|
| Background/Sky | `BG_Sky.png` | −60 |
| Background/Clouds | `BG_Clouds.png` | −59 |
| Background/DistantIslands | `BG_DistantIslands.png` | −58 |
| Background/DistantSea | `BG_DistantSea.png` | −57 |
| Sea/UnderwaterDecoration | `Sea_UnderwaterDecoration.png` | −56 |
| Sea/UnderwaterOverlay | `Sea_UnderwaterOverlay.png` | +60 |
| Sea/Surface | `Sea_Surface.png` | +61 |

Yedi PNG, `Assets/Gameplay/Art/Environment/Background` ve `Sea` altında 96 PPU, Full Rect, sRGB, Bilinear/Clamp ve sıkıştırmasız olarak aktarıldı. Dosyalar kaynak exportlarla SHA-256 düzeyinde eşleşiyor. Arka plan canvas’ı 21 × 12,25 dünya birimi ve kamera merkezi (0, 0). Sabit kamera kadrajı X ±10, Y ±5,625. Dünya içi territory −12, terrain −1/0/+24, Gold Deposit 7/8/9 ve placement düğümleri +12 sıralarında. Su çizgisi ve örtü yalnızca deniz çevresindeki ilgili pikselleri kaplıyor. HUD mevcut Overlay Canvas’ında.

Deniz çizgisi, önceki SeaVisual üst sınırından doğrulanan **Y = −3,4** konumunda. Görsel ufuk **Y = −0,15625**. Surface pivotu (0,5, 0,5), su altı katmanlarının pivotu (0,5, 1). Örtü **Y = −3,4…−5,9** aralığında. `UnderwaterOverlay` SpriteRenderer Color değeri **RGBA (0,60, 1,00, 1,00, 0,85)**. A kanalı kaynak PNG alfasını çarpar. Tint ve alfa Inspector’dan ayarlanabilir. İlk Game View koşusunda sıcak kalan kaya tonunu dengelemek için örtü alfası 0,60’tan 0,85’e yükseltildi.

## Unity doğrulaması

**Odaklı PlayMode 4/4 geçti.** MainMenu’dan Campaign_01 açıldı. Üç ada, gemi rıhtımları, Air Tender ayrılışı, balon zinciri, maden düğümü, Mining Camp üretimi ve cevher efektlerinin görünürlüğü doğrulandı. İki koltuklu testte ana adanın sağ terasına Shield ve yüzen adaya Cannon kuruldu. [PlayMode XML](../../.utmp/M35CR2_FinalPlayMode.xml)

Lv3 Cannon, su üstünden başlayan kesikte **2.242**, su altına gönderilen mermi **2.237** fizik hücresi kaldırdı. Su altı testinde örnek hücre fizik maskesinden ve artwork görünürlük maskesinden kalktı. Patlama tamamlandıktan sonra Game View kamerasındaki o piksel, ada görseli kapatılarak alınan çevre pikseliyle eşleşti. Su üstünde mermi silüeti seçiliyor. Su altı patlaması örtünün altında daha soluk görünüyor.

**Okunabilirlik.** Mavi territory dolgusunun kontrastı uzak deniz üzerinde azalıyor. Açık kontur hem su hem gökyüzü üzerinde takip edilebiliyor. Yakalanan düğüm, yapı etkileşim komutları ve Gold Deposit parıltıları seçiliyor. Su çizgisi iki gemi gövdesiyle aynı seviyede. Hem gemi bordasındaki çizgiler hem de batık kaya çatlakları okunuyor.

**1920 × 1080 Unity Game View**

- [Campaign başlangıcı](M3_5_C_R2_Gameplay/01_Campaign_Start.png) · [Territory ve yakalanan düğüm](M3_5_C_R2_Gameplay/02_Territory_And_Placement.png)
- [Binalar ve Gold Deposit](M3_5_C_R2_Gameplay/03_Buildings_And_Gold.png) · [Su altı yıkımı sonrası](M3_5_C_R2_Gameplay/04_After_Underwater_Destruction.png)
- [Su üstü kesikten sonra](M3_5_C_R2_Gameplay/05_After_Surface_Destruction.png) · [Uçan Cannon mermisi](M3_5_C_R2_Gameplay/06_Cannon_In_Flight.png) · [Su altı patlaması](M3_5_C_R2_Gameplay/07_Underwater_Impact.png)

## Water Death Rule için R2 devir notları

Bu notlar statik çevre entegrasyonunun sonundaki durumu kaydeder. Su kuralının uygulaması ve doğrulaması R3 raporunda yer alır. [Water Death Rule](../QA/M3_5_C_R3_Water_Death_Rule.md)

- Görsel çizginin sahne ankrajı `Environment/Sea/Surface.position.y`. Bugün gameplay’de ayrı bir su seviyesi kaynağı bulunmuyor. R3’te sahneye bağlı tek bir ankraj, çizgi ve fiziksel su eşiği için ortak değer sağlayabilir. Mevcut `TerrainLandingUtility.WorldKillY` değeri **−6,5** ve terminal dünya sınırıdır.
- `BuildingSupport.Step`, `Falling` ve `Settling` fazlarını yürütür. `AdvanceGroundFall` dikey adımı hesaplar. `LandingRejection` ve `ResolveGroundImpact` aynı bağlı yüzeye yeniden oturma kararını verir. R3 su hattı geçişini, adım içindeki daha derin terrain inişinden önce değerlendirebilir. `BuildingActor.TryDestroy` mevcut tek seferlik yıkım akışı ve ağ otoritesi denetimlerini taşır.
- `BuildingPlacementController` içindeki `TryAddNode` ve `NodeRejection` ortak aday doğrulama noktalarıdır. Gelecekte zemin temasını denetlemek için bina merkezinin yerine çözülen `pose.Anchor` kullanılabilir. `TryPlaceBuilding` konuyu son onayda `RefreshNodes` ile yeniden doğrular. Sualtı kuralı uygulanacak yapı kategorileri burada ayrı kalabilir.
- Host mevcut `BattleSessionBootstrap.CanSimulateGameplay` ve `BuildingActor` yetki kontrollerinden geçer. Konuk mevcut bina durumunu ve yıkım sonucunu alır. R3’te su eşiği haritaya özgü bir veri olarak bağlanabilir.

## Manuel kabul

1. MainMenu → Campaign → ilk görevi **1920 × 1080** Game View’da açın. Dört arka plan katmanının kadrajı doldurduğunu, ince su çizgisinin iki gövdeden de geçtiğini ve batık kaya dokusunun seçildiğini kontrol edin.
2. Air Tender ile ayrılın, iki Territory Balloon kurun ve geçerli bir maden düğümünü yakalayın. Mavi territory sınırını uzak su ve gökyüzü üzerinde, Glow ve Sparkle’ı cevher çevresinde gözleyin.
3. Cannon ile bir ada kenarına ateş edin. Patlama, mermi ve açılan boşluğu kontrol edin. Su altındaki kesitte boşluğun arkasında yalnızca çevre katmanları kalmalı.
