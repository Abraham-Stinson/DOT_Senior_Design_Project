# M2 Finalization — Görev 05-B · Gameplay Presentation Revision

İlk dört proje görüntüsündeki koyu komut bloğu, küçük node’lar, balonun etkileşim paneli ve `+#60/min` yazımı revize edildi. Son iki Cannon Brawl referansından ayrı tuş/eylem hiyerarşisi, kısa komut satırları ve silüet okunabilirliği alındı. Bu projede komutlar, taşınan nesne ve ipin yanında boş olan yöne kaydırılıyor. Çerçeve, parşömen ve tuş yüzeyleri bu proje için üretildi.

## Sunum ve gameplay

| Alan | Revizyon |
| --- | --- |
| Komutlar | Sabit 268×86 panel kaldırıldı. Ayrı uGUI tuş ve eylem yüzeyleri kullanılıyor. Satır 32 px, aralık 4 px, başlangıç genişliği 110 px. İçerik sığmadığında satır genişliyor. Uzun BACKSPACE veya maliyetli UPGRADE satırı 170 px’i aşabilir. |
| Dünya konumu | Etiket yerleşimi Zeppelin, önizleme, ip ve yakalanan node’un birleşik sınır kutusunu dışarıda bırakır. Önce yanlar, ardından üst ve alt denenir. Local PvP’de ikinci panel için komşu panel alanı da kontrol edilir. |
| Territory Balloon | Prefab’ın etkileşim ve HP görünürlüğü kapalı. Yakın hedef seçiminde dışlanır. `BuildingConstruction.TrySell` doğrudan çağrılsa da satış reddedilir. Aynı yetenek verisi upgrade doğrulamasında da kullanılır. Gerçek HP, inşa, hasar, ölüm ve territory korunur. |
| Node’lar | Ground ve Mining görsel ölçeği 0,28’den 0,56 dünya birimine çıkarıldı. Balloon 0,476. Yakalanan node normal ölçeğin 1,27 katına çıkıp açık yeşil olur. Para, kule ve balon silüetleri ayrıdır. Capture toleransı, footprint ve grid sabit kaldı. |
| HUD ve mağaza | İki köşe cüzdanı, daha küçük coin, sade `+60/min` biçimi, gemiye bağlı beş kartlık 382×134 mağaza. Küçük BUY ve LEAVE tuş etiketleri. Coin ilgili oyuncunun kese ikonuna gider. |
| Diğer ekranlar | Choose Army, Ready, Victory/Defeat ve Pause mevcut navigasyon yapısında parşömen ve pirinç yüzeyler kullanıyor. Satış ilerlemesi satır altına taşındı. Segmented HP, rank, dairesel cooldown, inşa dumanı ve kristal altın parıltısı mevcut verilerden besleniyor. |
| Territory | Mevcut birleşik maske ve arka plan sırası kullanıldı. Kenar bandı 7 raster pikselden 4’e indirildi. İç alfa sabit ve örtüşmede katlanmıyor. Ship 2,75, Balloon 2,25 ve normal yapı 1,50. |

## Dosyalar

- Düzenlenebilir tema `Assets/UI/Resources/HarborPresentation.asset` ve `GameplayPresentationTheme.cs`. Üç özgün dokuz dilimli sprite `Assets/UI/Art/Harbor/` altında.
- Hazırlık, Steam Lobby, Pause, Victory ve Defeat UI prefablarının yüzey bağlantıları. `Level_01.unity` gerçek mağaza panel boyutu ve `TerritoryBalloon.prefab` etkileşim/HP alanları. Gameplay prefab GUID’leri korundu.
- `BattlePresentation`, `BattleFieldHud`, `ZeppelinTowerController`, `BuildingPlacementController`, `BuildingConstruction`, `BuildingUpgrade`, `TowerInteractionView`, `CombatTarget`, `WorldFeedback`, `TerritoryUnionMask`, `LoadoutPresenter` ve `ScreenRouter`.
- `OfflineMatchIntegrationTests` balon, satış ve komut satırı doğrulamasıyla genişletildi.

## Doğrulama

**Unity 6000.3.26f1 derlemesi başarılı, odaklı PlayMode 8/8.** Campaign, Battle vs AI ve Local PvP gerçek MainMenu akışından açıldı. Testler 110–170×28–36 px BUILD satırını, komut grubunun taşıma sınırıyla ayrımını ve Canvas içinde kalmasını doğruladı. Altı gerçek top isabetiyle Victory ve Replay, maden ile top satışı ve kalkanlı savaş akışı da geçti. Balon testi inşa ve hasar sırasında HP panelinin bulunmadığını, doğrudan satışın reddini, bitişik kulenin seçilmesini ve Red top mermisiyle territory kaynağının temizlenmesini doğruladı. Dünya nesneleri bazı testlerde tekrarlanabilir konumlara alındı. Mermi ve klavye işlemleri mevcut gameplay yolunu kullandı.

## Görseller

**26 ekran görüntüsü** Unity PlayMode QA kopyasındaki kamera ve mevcut Canvas’lardan alındı. Ekran çıktılarında serbest uçuş ve iki taşıma durumunun yanı sıra panel revizyonları karşılaştırılabilir.

| Durum | 1920×1080 | 1280×720 |
| --- | --- | --- |
| Serbest uçuş | [PNG](M2_Task05B/GameViews/01_FreeFlight_1920.png) | [PNG](M2_Task05B/GameViews/01_FreeFlight_1280.png) |
| Node yakalanmadan taşıma | [PNG](M2_Task05B/GameViews/02_CarryWithoutNode_1920.png) | [PNG](M2_Task05B/GameViews/02_CarryWithoutNode_1280.png) |
| Yakalanan node ve BUILD/CANCEL | [PNG](M2_Task05B/GameViews/03_BuildAndCancel_1920.png) | [PNG](M2_Task05B/GameViews/03_BuildAndCancel_1280.png) |
| Mining Camp node | [PNG](M2_Task05B/GameViews/04_MiningNode_1920.png) | [PNG](M2_Task05B/GameViews/04_MiningNode_1280.png) |
| Ground Building node | [PNG](M2_Task05B/GameViews/05_GroundNode_1920.png) | [PNG](M2_Task05B/GameViews/05_GroundNode_1280.png) |
| Balona yaklaşma | [PNG](M2_Task05B/GameViews/06_BalloonProximity_1920.png) | [PNG](M2_Task05B/GameViews/06_BalloonProximity_1280.png) |
| Cannon Tower komutları | [PNG](M2_Task05B/GameViews/07_CannonInteraction_1920.png) | [PNG](M2_Task05B/GameViews/07_CannonInteraction_1280.png) |
| Ship Shop | [PNG](M2_Task05B/GameViews/08_ShipShop_1920.png) | [PNG](M2_Task05B/GameViews/08_ShipShop_1280.png) |
| Choose Army | [PNG](M2_Task05B/GameViews/09a_ChooseArmy_1920.png) | [PNG](M2_Task05B/GameViews/09a_ChooseArmy_1280.png) |
| Ready | [PNG](M2_Task05B/GameViews/09b_Ready_1920.png) | [PNG](M2_Task05B/GameViews/09b_Ready_1280.png) |
| Birleşik territory | [PNG](M2_Task05B/GameViews/10_Union_1920.png) | [PNG](M2_Task05B/GameViews/10_Union_1280.png) |
| Victory | [PNG](M2_Task05B/GameViews/11_Victory_1920.png) | [PNG](M2_Task05B/GameViews/11_Victory_1280.png) |
| Pause | [PNG](M2_Task05B/GameViews/12_Pause_1920.png) | [PNG](M2_Task05B/GameViews/12_Pause_1280.png) |

## Manuel kabul ve sınırlar

1. MainMenu’den üç offline modu ayrı ayrı başlatın. Local PvP’de her oyuncuyla ayrı ayrı mağaza ve kule komutlarını açın. Taşınan yapıyı ekran kenarlarına sürün. İp ve node görünür kalmalı.
2. Balona tek başına ve kuleye bitişikken yaklaşın. Balonda panel, satış, yeşil parıltı veya HP çubuğu açılmamalı. Yakındaki geçerli kule odaklanmalı. Kule ve Mining Camp satışını ayrı deneyin.
3. 1920×1080 ve 1280×720’de yakın oyuncularla panel çakışmasını, kısa uzunlukta tuş etiketlerini, dünya HP’sini ve iki ayrı kese hedefini kontrol edin. Duraklatma ve sonuç ekranlarında klavye odağını kontrol edin.
4. Windows build ve uzaktan Steam testi bu görevde yapılmadı. Nihai ortam, bina ve gemi sanat varlıkları Game Art aşamasına ait.
