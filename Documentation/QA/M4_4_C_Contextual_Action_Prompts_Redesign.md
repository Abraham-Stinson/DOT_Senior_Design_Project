# M4.4-C — Contextual Action Prompts

`BattlePresentation` mevcut `Interaction → Command → Keycap/Key ve Action` satırlarını kullanmaya devam ediyor. Görsel ayarlar `GameplayPresentationTheme.cs` ve `HarborPresentation.asset` üzerinden geliyor. Sahne ve prefab düzenlemesi gerekmedi. HQ mağazasının BUY ve LEAVE satırları mevcut görsel yolunu kullanıyor.

| Öğe | Görünüm |
| --- | --- |
| Komut paneli | `UI_Button_Normal`, lacivert `#1E4056` |
| Tuş arka planı | `UI_Button_Selected` `#F4CA70`, kullanım dışı `UI_Button_Disabled` `#70838D`, satış devam ederken `UI_Button_Pressed` `#C99B42` |
| Tuş metni | Nunito ExtraBold 18 px, `#19384C` |
| Komut ve maliyet | Nunito Bold 19 px, `#FFF4DE` |
| Satış ilerlemesi | `#F4CA70`, 4 px, mevcut `SellProgress` oranına bağlı |

Panel ve keycap mevcut 24 px 9-slice sprite’ları kullanıyor. 2× `pixelsPerUnitMultiplier`, köşeleri kompakt tutuyor. 1920 × 1080 referansta satır yüksekliği 32 px, keycap yüksekliği 26 px ve dikey aralık 4 px. Satırlar en az 110 px genişliğinde ve metinle büyüyor. Mevcut anchor ve kamera projeksiyonu kullanılıyor. HQ ve bina komutları objenin altında, serbest taşıma komutları yükün üstünde, yakalanan node komutları Air Tender’ın üstünde. Mevcut çakışma ve ekran kenarı kontrolü uygulanıyor.

DOCK, OPEN SHOP, BUILD, CANCEL, UPGRADE, HOLD TO SELL, SELLING, FIRE, USE ve LEAVE komutları mevcut bağlamlarından geliyor. UPGRADE tutarı bir sonraki gerçek seviyeden okunuyor. Altın yetersizse tuş grileşirken komut ve maliyet okunaklı kalıyor. X ile satış sürerken tuş koyu altın oluyor ve mevcut ilerleme şeridi doluyor. Tuş erken bırakıldığında sunum, mevcut satış iptal durumunu izliyor. Yerel PvP’nin ikinci oyuncusunda ENTER, BACKSPACE ve RSHIFT etiketleri mevcut atamalarını izliyor.

## Odaklı doğrulama

- **Campaign PlayMode başarılı.** Gerçek Main Menu → Campaign → First Voyage akışında Versus, Dialogue ve Objective boyunca HUD gizli kaldı. Serbest uçuş, HQ yaklaşması, Territory Balloon ve Cannon Tower satın alma, serbest taşıma, node yakalama ve yerleştirme doğrulandı. Cannon Tower üzerinde maliyet ve kullanılabilirlik, dock, upgrade, leave, ateşleme, ilerleyen satış şeridi, erken tuş bırakma ve tamamlanan satış kontrol edildi.
- **Competitive_01 yerel PvP PlayMode başarılı.** İki oyuncuda kendi HQ komutu ve tuş metinleri doğru geldi. Rakip HQ yaklaşmasında komut çıkmadı. İki mağazanın BUY ve LEAVE satırları önceki sprite’ları kullandı. Ayrı canlı Multiplayer oturumu açılmadı.
- **Mevcut taşıma ve contextual anchor regresyonu başarılı.** `TowerEntryRemainsImmediateAndContextFollowsCarryBuildAndInteraction`, Cannon ve Shield üzerinden serbest taşıma, yakalanmış node, obje altı konum ve docking kontrollerini geçti. Campaign Game View’da 1280 × 720, 1920 × 1080 ve 2560 × 1440 boyutlarında metin sınırları, ölçek ve konum doğrulandı. Doğrulama için kullanılan ek sahne kontrolleri geçici test kopyasında çalıştırıldı.
- **Console.** Beklenmeyen oyun zamanı hatası veya exception görülmedi. Test oturumunda Steam kapalı uyarısı ve sonuçları etkilemeyen Unity Editor lisans erişim belirteci bildirimi kaydedildi.

[HQ DOCK](../Art/M4_4_C_Contextual_Action_Prompts/01_HQ_Dock_Prompt.png) · [BUILD ve CANCEL](../Art/M4_4_C_Contextual_Action_Prompts/02_Building_Placement_Prompts.png) · [Cannon Tower komutları](../Art/M4_4_C_Contextual_Action_Prompts/03_Cannon_Interaction_Prompts.png)

## Manuel kabul

1. Main Menu → Campaign → First Voyage üzerinden girin. Versus, Dialogue ve Objective sırasında komutlar görünmemeli.
2. Aktif oyunda Air Tender ile kendi HQ geminizden uzaklaşın ve geri yaklaşın. HQ altında **[SPACE] DOCK** görünmeli. Territory Balloon veya Cannon Tower satın alın. Serbest taşımada **[X] CANCEL**, geçerli node yakalandığında **[SPACE] BUILD** ve **[X] CANCEL** görünmeli.
3. Tamamlanmış Cannon Tower’a yaklaşın. Bina altında DOCK, bir sonraki seviyenin UPGRADE maliyeti ve HOLD TO SELL görünmeli. Dock sonrasında FIRE ve LEAVE komutlarını kontrol edin. X’i kısa süre tutup bırakın ve satış şeridinin sıfırlandığını gözlemleyin.
4. Competitive_01 yerel PvP’de iki pilotu kendi ve rakip HQ gemilerine yaklaştırın. Her oyuncunun kendi HQ komutunu ve doğru tuş etiketlerini gördüğünü kontrol edin.
