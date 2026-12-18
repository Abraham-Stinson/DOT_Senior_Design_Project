# M4.12-D — Building Card prefabları ve dinamik durum sistemi

M4.12-B Standard/Compact tasarımı ve M4.12-C sekiz takım portresi kullanıcı görsel kabulünü geçti. Bu aşama aynı görsel bileşenleri iki Unity prefabında toplar. Battle Preparation ile canlı HQ Card Shop mevcut bileşenlerini kullanmaya devam eder.

## Assetler ve veri bağlantısı

| Varlık | Kullanım |
| --- | --- |
| [BuildingCardStandard.prefab](../../Assets/UI/Components/BuildingCardStandard.prefab) | 160 × 200 master. Önizlemede Selected 118 × 149 ve Choices 114 × 143. |
| [BuildingCardCompact.prefab](../../Assets/UI/Components/BuildingCardCompact.prefab) | 93 × 105 master. HQ kullanımı 62 × 70. Kart içinde bina adı alanı bulunmaz. |
| [BuildingCards sanat varlıkları](../../Assets/UI/Art/BuildingCards) | İki format için zemin, çerçeve, bilgi plakası ve boş slot. Ortak kilit ikonu. Dört bina için ayrı Blue/Red portre PNG'leri. İki focus maskesi onaylı çerçevelerin alfa kanalından türetildi. |
| [BuildingCards.asset](../../Assets/Gameplay/Data/BuildingCards.asset) | Mevcut prefab, ikon ve satın alma maliyeti alanları. Her karta iki isteğe bağlı takım portresi eklendi. |
| [PreviewCatalog.asset](../../Assets/UI/PreviewCatalog.asset) | Mevcut gösterim adı ve açılma eşiği. |
| [BuildingCardView.cs](../../Assets/UI/Presentation/BuildingCardView.cs) | Bağımsız UI katmanlarına veri ve durum bayraklarını uygular. M4.12-E'de dosya ortak sunum assembly'sine taşındı. |

Kaynak PNG'ler orijinal sRGB/RGBA olarak aktarıldı. Unity importu 100 PPU, Full Rect, bilinear, Clamp, NPOT ölçekleme kapalı, sıkıştırmasız, mipmap kapalı, alfa şeffaf ve Read/Write kapalı. Ana Standard yüzeylerde 16 px, Compact yüzeylerde 11 px 9-slice. Bilgi plağı üst sınırı iki formatta 2 px. Sekiz portre, onaylı metadata'daki iç sprite dikdörtgeniyle import edildi. Photoshop kaynakları ile kabul panoları Art projesinde kalır.

Her iki prefabın yerleşim kökü ile animasyon alt nesnesi bağımsızdır. Visual altında kart yüzü, boş slot ve focus bulunur. Kart yüzü zemin, artwork, portre karartması, bilgi plakası, çerçeve, pasif tint, fiyat, durum ve kilidi ayrı katmanlarda tutar. Standard yüzünde ayrıca Nunito bina adı bulunur.

`BuildingCardView.Show` fiyat ve portreyi mevcut `BuildingCardCatalog` kaydından, gösterim adı ve zafer eşiğini `PreviewCatalog` kaydından alır. Blue/Red değişimi sprite seçimini değiştirir. Görsel portre eksikse mevcut katalog ikonu kullanılır. Katalog tanımı yoksa görünüm boş slota düşer. Eşiği bilinen kilitli konsept kartta mevcut açıklama ve kilit durumunu göstermek mümkündür. Yeni bina, aynı iki prefabı kullanarak katalog girdisi ve portreler üzerinden gösterilebilir.

## Durumlar ve bağlamlar

| Bağlam | Dinamik alanlar |
| --- | --- |
| Selected | Tam ad, katalog fiyatı, gerektiğinde `20 G / FIXED` örneğindeki sabit kart biçimi. |
| Choices | Tam ad, Equipped veya Locked durumu ve mevcut `WIN L…` koşulu. Bedel mevcut bilgi paneline aittir. |
| HQ Shop | Portre ve katalog fiyatı, satın alınabilirlik ve focus. Bina adı mevcut HQ başlığından gösterilir. |

- **Normal / Focused / Pressed.** Focus altın kontur, Pressed koyu altın kontur ve 0,14 sn zaman ölçeğinden bağımsız iç animasyon. Slot RectTransform'u sabit kalır.
- **Equipped / Fixed.** Equipped Choices rozetidir ve Focused ile birleşebilir. Fixed, Selected fiyatına eklenir. Mevcut deste kuralları karar sahibi olmaya devam eder.
- **Locked / Unaffordable / Disabled.** Locked kilit, portre karartması ve koşul rozeti kullanır. Unaffordable HQ kartında portreyi karartır ve fiyat rengini değiştirir. Disabled pasif tint uygular. Geçersiz işlem için pressed animasyonu oynatılmaz.
- **Empty Slot.** Standard artı, Compact sade yüzey kullanır. Yeniden bağlama eski sprite, metin, fiyat, kilit ve durum katmanlarını temizler.

Kart bileşeni navigasyon, satın alma, donatma ve network kararlarını mevcut denetleyicilere bırakır. Grafik katmanları raycast almaz. Focus bilgisi işlem yapılabilirliğinden bağımsızdır.

## Game View ve doğrulama

Unity 6000.3.26f1 Game View önizlemesi 1280 × 720, 1920 × 1080 ve 2560 × 1440 çözünürlüklerde çalıştırıldı. 1920 × 1080 teslim panosu iki takımın Standard ve Compact kartlarını, üç kullanım boyutunu ve birleşik durum örneklerini bir arada gösterir. İlk çekimde fiyat rakamlarının layout içinde kırpıldığı görüldü. Fiyat metni bağımsız alana taşındı ve üç çözünürlük yeniden kontrol edildi. 720p'de en küçük metinler HQ fiyatı ile Choices durum rozetleri. Özellikle bu alanların canlı mağaza arka planıyla birlikte kabulü M4.12-E/F'de yapılabilir. [1920 × 1080 Unity Game View](../Art/M4_12_D_Building_Card_Prefabs/01_Building_Card_Preview_1920x1080.png)

EditMode **6/6**. Dört bina için iki takım portresi, orijinal katalog bedeli ve sprite dikdörtgenleri, Selected/Choices/HQ alanları, birleşik durumlar, boş slota dönüş, güvenli fallback ve raycast engeli doğrulandı. Kaynak paketteki 17 PNG içe aktarılan kopyalarıyla bayt düzeyinde eşleşti. İki türetilmiş focus maskesi ve tüm PNG'ler Unity metadata dosyalarıyla birlikte teslim edildi.

PlayMode **2/2**. Compact fiyatının TMP'ye eksiksiz yerleşmesi, pressed animasyonunun timeScale sıfırken tamamlanması ve slot ölçülerinin korunması doğrulandı. Mevcut `CampaignMovementAlternativesAndLocalPvpIsolation` testi Campaign_01 girişini, WASD/yön tuşlarını ve Competitive_01 P1/P2 girdi ayrımını doğruladı. Hedefli test koşusunda beklenmeyen kart veya gameplay exception'ı raporlanmadı.

Geçici doğrulama projesinin grafik editor açılışında Unity Search indeksleme exception'ı kaydetti. Üç Game View çekimi tamamlandı. Mesaj kart veya gameplay bileşeninden gelmedi.

## Manuel kabul

1. Unity'de **Tools → UI → Preview Building Cards** açın. Oynatma sırasında aynı seçenek panoyu kapatır. Menü Play Mode'u başlattıysa ikinci kullanım Play Mode'u kapatır.
2. Game View'da önce 1920 × 1080, ardından 1280 × 720 ve 2560 × 1440 seçin. Sol Blue ve sağ Red dizilerinde dört portrinin ölçek ve takım renklerini karşılaştırın.
3. Standard kartlarda tam isim, Locked ve Equipped etiketleri, Fixed fiyatı ve altın focus görünümünü kontrol edin.
4. Compact kartlarda 62 × 70 yerleşimde fiyat, portre, normal/pressed focus, karartılmış Unaffordable ve sade boş yuvayı kontrol edin.
5. Pano kapalıyken normal Campaign ve Skirmish akışlarından mevcut hazırlık ve HQ ekranlarını kontrol edin. M4.12-E canlı HQ bağlantısı, M4.8-C hazırlık ekranı uygulaması için ayrılmıştır.
