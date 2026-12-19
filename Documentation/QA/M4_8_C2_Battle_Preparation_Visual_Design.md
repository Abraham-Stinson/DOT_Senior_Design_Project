# M4.8-C2 — Battle Preparation görsel tasarımı

M4.8-C1 kullanıcı manuel kabulü tamamlandı. C2 teslimi, mevcut veriler ve prefablarla oluşturulan etkileşimsiz Editor görsel önizlemesidir. Canlı menüde Standard kartların kalıcı olarak bağlanması, cihaz ve hazır olma davranışlarının yeni tasarım boyunca regresyon doğrulaması M4.8-C3 kapsamındadır.

## Yerleşim ve veri

- 1920 × 1080 referansında Local PvP panelleri **860 × 786 px** ve aralarında **56 px** bulunur. Battle vs AI aynı paneli yatay merkeze alır. Başlık Pirata One, kart ve arayüz metinleri Nunito, panel ve keycap'ler mevcut 9-slice görselleridir.
- Beş Selected kartı **118 × 149 px**, Choices kartları **114 × 143 px**. İki bölüm de mevcut Standard prefabını kullanır. Gerçek katalog fiyatları yalnızca Selected ve bilgi alanında görünür. Fixed, Equipped, Locked, focus ve boş slot davranışı kartın mevcut görsel durumlarından gelir. Gelecekteki kartlara bina portresi atanmaz.
- Takımlar küçük mavi/kırmızı çizgi ve mevcut Blue/Red portrelerle ayrılır. Bağlantı görünümündeki kontrolcü işareti basit Unity UI şekillerinden oluşur. Shared Keyboard örneği Enter, yön tuşları ve tek satır BACKSPACE gösterir.
- Bilgi paneli mevcut kart adı ve açıklamasını, gameplay kataloğundaki maliyeti ve bina bileşenlerinden alınan istatistikleri kullanır. Cannon ve Shield seviyeleri ayrı tablo satırlarıdır. Mining Camp için gerçek üretim, Territory Balloon için sağlık ve territory yarıçapı gösterilir. Açılma eşiği mevcut katalogdan okunur.
- READY ve BACK panelin altında. Ortak FIGHT mevcut Primary Menu Button prefabından ve ekranın yatay merkezinde. İki oyunculu hazır görünümü maç başlamadan önceki tasarım karesidir.
- Harita önizlemesi mevcut Skirmish harita kaydındaki gerçek Competitive_01 thumbnail'ini kullanır. Editor aracı bu görünümü **Selected Map** durumu olarak gösterir. Gerçek Battle Preparation akışında Z ile basılı tutma ve bırakma mevcut cihaz ve menü mantığı üzerinden çalışır.

## Unity Game View teslimi

| Durum | 1920 × 1080 |
| --- | --- |
| Local PvP, P2 kontrolcü bekliyor | [01 — Controller Waiting](../Art/M4_8_C2_Battle_Preparation/01_Local_PvP_Controller_Waiting.png) |
| Local PvP, Editor ortak klavye | [02 — Shared Keyboard](../Art/M4_8_C2_Battle_Preparation/02_Local_PvP_Shared_Keyboard.png) |
| Local PvP, iki oyuncu kart seçiyor | [03 — Both Selecting](../Art/M4_8_C2_Battle_Preparation/03_Local_PvP_Both_Selecting.png) |
| Local PvP, bir oyuncu hazır | [04 — One Ready](../Art/M4_8_C2_Battle_Preparation/04_Local_PvP_One_Ready.png) |
| Local PvP, iki oyuncu hazır | [05 — Both Ready](../Art/M4_8_C2_Battle_Preparation/05_Local_PvP_Both_Ready.png) |
| Battle vs AI, kart seçimi | [06 — Battle vs AI Selecting](../Art/M4_8_C2_Battle_Preparation/06_Battle_vs_AI_Selecting.png) |
| Battle vs AI, hazır | [07 — Battle vs AI Ready](../Art/M4_8_C2_Battle_Preparation/07_Battle_vs_AI_Ready.png) |
| Seçili harita | [08 — Selected Map](../Art/M4_8_C2_Battle_Preparation/08_Selected_Map_Preview.png) |

Unity **6000.3.26f1** Game View'da sekiz durum 1280 × 720, 1920 × 1080 ve 2560 × 1440 çözünürlüklerde oluşturuldu. Son 24 yerleşim kontrolünde aktif TMP metinlerinde taşma veya kırpılma raporlanmadı. İki oyunculu panel boşluğu, uzun BACKSPACE etiketi, tablo sütunları, kart odakları, ortalanan FIGHT ve harita oranı çekimlerden incelendi. Geçici kopyanın Editor açılışında Unity Search indeksleme exception'ı kaydedildi. Game View çekimleri tamamlandı.

Mevcut canlı akış için odaklı PlayMode **2/2**. Local PvP testi bağımsız kart slotları ve Z ile haritayı gösterip panellere geri dönme davranışını, Battle vs AI testi Competitive_01 ve oyuncunun mevcut HQ Shop akışını doğruladı. Bu sonuçlar C3'teki kalıcı kart entegrasyonu kabulünün kapsamı dışındadır.

Değişiklikler [Editor önizleme aracı](../../Assets/UI/Editor/BattlePreparationVisualPreview.cs), yol haritası ve bu görsel teslimi kapsar.

## Manuel görsel kabul

1. Unity'de **Tools → UI → Preview Battle Preparation** açın. Bir durum seçip **Show in Game View** düğmesine basın. Play Mode devam ederken durum seçimi önizlemeyi değiştirir.
2. 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View profillerinde panel simetrisini, kart adlarını, istatistik satırlarını, Locked/Equipped etiketlerini ve tuş göstergelerini kontrol edin.
3. Durumlar arasında FIGHT, READY ve P2 bağlantı görünümünü karşılaştırın. **Selected Map** ile harita tasarımını açın. Z ile basılı tutma ve bırakma davranışını normal Battle Preparation akışında deneyin.
4. **Close preview** ile panoyu kapatın. Fiziksel gamepad testi ve daha önce değişiklik öncesi kopyada da görülen Campaign Replay zaman aşımı açık QA maddeleridir.
