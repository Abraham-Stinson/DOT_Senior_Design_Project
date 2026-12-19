# M4.8-C3-R1 — Battle Preparation Interaction & AI Layout Revision

Bu revizyon canlı Local PvP ve Battle vs AI hazırlık ekranlarında çalışır. M4.8-C3 manuel kabulü açıktır. İki mod mevcut Competitive harita kaydı ve HUD içermeyen sahne görüntüsünü, Standard kartı, takım portrelerini, renk paletini ve tipografiyi kullanır.

## READY ve kart seçimi

- READY odağında ilk onay yalnızca o oyuncunun **READY?** penceresini açar. Selected açık kalır, Choices ve bina bilgisi kararır. Ayrılmış cihazdaki onay girdisi bırakılıp yeniden basıldığında oyuncu READY olur. Diğer oyuncu kart seçmeye devam edebilir.
- X, Backspace veya gamepad B kendi oyuncusunun açık onayını kapatır ve önceki Choices odağını geri getirir. Aynı geri tuşu READY durumunu kaldırır. Atanmış cihaz kaybı o koltuğun onayını ve READY durumunu sıfırlar.
- Choices içinde W/A/S/D, yön tuşları veya atanmış gamepad yönleri kullanılır. Son kart satırından aşağı, READY geçerliyse alt READY kontrolünü seçer. X, Backspace veya B geçerli desteyle Choices ve READY arasında kısa yol sağlar. READY'den yukarı önceki karta döner. Selected beş slotun pasif görünümüdür. Fixed Territory Balloon korunur.
- Mevcut deste geçerlilik kuralı READY için kullanılır. Local PvP iki ayrı READY, Battle vs AI insan oyuncusunun READY onayını ister. İki aşama tamamlandığında mevcut 0,65 saniyelik FIGHT görünümü ve tek maç yükleme akışı çalışır. Show Map sırasında kart girdileri işlenmez.

## Random Building

Choices'ın ilk hücresi aynı Standard çerçeveyi, altın focus ve krem üzerinde soru işaretini kullanır. Ayrıntı alanında **Random** ve **Pick a random available building!** görünür. Gerçek kart fiyatı ve istatistiği Random yüzünde bulunmaz.

Havuz, uygun açılma koşulunu sağlayan, gerçek gameplay prefabı bulunan, Fixed olmayan ve o destede bulunmayan kartlardan oluşur. Boş slot yoksa veya aday kalmadıysa Random pasiftir. Geçerli onay eşit olasılıkla bir gerçek kart seçer ve mevcut loadout işlemiyle ekler. Placeholder katalog kaydı, maç kartı veya HQ Shop ürünü oluşturulmaz. Random Building kendi rastgele seçim kaynağını kullanır. Random Map ve çözülmüş harita kimliği bundan bağımsızdır.

Choices dört sütunlu ve iki görünür satırlıdır. Daha geniş katalogda odak görünür kalacak şekilde satır aralığı ilerler. Selected kartlar 118 × 149, Choices kartları 112 × 140 referans pikselidir.

## Battle vs AI

Sol oyuncu paneli Local PvP ile ortaktır. Sağdaki kırmızı **AI** başlığı altında krem zorluk alanı bulunur. Yeni Battle vs AI girişinde varsayılan **Easy**. Sol veya sağ Shift ile Easy → Normal → Hard → Easy arasında geçilir. READY onayı ve maç başlangıcında zorluk komutu kapalıdır. Zorluk mevcut `BattleLaunchContext.AiDifficulty` alanına aktarılır. Battle vs AI hazırlığı mevcut klavye girdisini kullanır. Zorluk seviyelerine ait rakip davranışı M4.13 kapsamındadır.

## Değiştirilen dosyalar

| Dosya | Kapsam |
| --- | --- |
| `Assets/UI/Runtime/ScreenRouter.cs` | Oyuncu başına onay, Choices odağı, difficulty ve mevcut maç geçişi |
| `Assets/UI/Runtime/BattlePreparationView.cs` | İki panelli yerleşim, Random, pasif Selected ve READY onay görünümü |
| `Assets/UI/Runtime/LoadoutPresenter.cs` | Mevcut kartlardan geçerli Random havuzu ve tek equip |
| `Assets/UI/Presentation/BuildingCardView.cs` | Standard çerçevede fiyat bilgisi taşımayan seçim eylemi |
| `Assets/UI/Editor/BattlePreparationVisualPreview.cs` | Ortak görünümün READY ve AI zorluk örnekleri |
| `Assets/UI/Tests` | Katalog, input, READY, kartlar ve regresyon kontrolleri |
| `Documentation/Development_Roadmap.md` | C3 açık, C3-R1 manuel kabul bekliyor |

## Game View kayıtları

Dokuz kayıt Main Menu'den başlayan gerçek oyuncu akışında 1920 × 1080 alındı. Random kayıtlarının açılma verisi doğrulama oturumunda hazırlandı. Local PvP Choices ve READY penceresi ile AI READY penceresi 1280 × 720 ve 2560 × 1440 boyutlarında da incelendi. TMP taşma veya kırpılma uyarısı kaydedilmedi.

| Durum | Görüntü |
| --- | --- |
| Random odakta | [01 — Random Focused](../Art/M4_8_C3_R1_Battle_Preparation/01_Local_PvP_Random_Focused.png) |
| Random gerçek kart ekledi | [02 — Random Picked](../Art/M4_8_C3_R1_Battle_Preparation/02_Local_PvP_Random_Picked.png) |
| P1 ayrı READY onayında | [03 — Local PvP Ready Confirmation](../Art/M4_8_C3_R1_Battle_Preparation/03_Local_PvP_Ready_Confirmation.png) |
| Yalnızca P1 hazır | [04 — One Player Ready](../Art/M4_8_C3_R1_Battle_Preparation/04_Local_PvP_One_Player_Ready.png) |
| İki oyuncu hazır | [05 — Both Players Ready](../Art/M4_8_C3_R1_Battle_Preparation/05_Local_PvP_Both_Players_Ready.png) |
| AI Easy | [06 — Easy](../Art/M4_8_C3_R1_Battle_Preparation/06_Battle_vs_AI_Easy.png) |
| AI Normal | [07 — Normal](../Art/M4_8_C3_R1_Battle_Preparation/07_Battle_vs_AI_Normal.png) |
| AI Hard | [08 — Hard](../Art/M4_8_C3_R1_Battle_Preparation/08_Battle_vs_AI_Hard.png) |
| AI hazırlığında READY onayı | [09 — Battle vs AI Ready Confirmation](../Art/M4_8_C3_R1_Battle_Preparation/09_Battle_vs_AI_Ready_Confirmation.png) |

## Teknik doğrulama ve açık bulgular

- **EditMode 10/10.** Standard ve Compact kart durumları, Random eyleminin fiyatsız görünümü, boş havuz, dolu deste, kilitli kart ve cihaz atama kuralları kontrol edildi.
- **Odaklı PlayMode 9/9.** Gerçek Main Menu'den Local PvP ve Battle vs AI, READY için ayrı basışlar, BACK ile eski kart odağı, P1 onayı sırasında P2 seçimi, iki ayrı simüle gamepad, cihaz kaybı, Random Building, Random Map, Show Map, Campaign intro ve tutorial ile HQ Shop regresyonları geçti.
- **Son Random kontrolü EditMode 2/2 ve PlayMode 1/1.** Random Building'in ayrı rastgele seçim kaynağı doğrulandı. READY sonrasında ilave onay girdisine rağmen Competitive_01 sahnesi yalnızca bir kez yüklendi.
- Gerçek Game View akışında kontrollü Campaign seviye 2 açılımıyla iki oyuncu ayrı ayrı Shield Tower aldı. İki deste gerçek kart kimliğiyle Competitive_01 maçına geçti. Battle vs AI'da Easy, Normal ve Hard görünümleri ve onay sırasında kilitlenen Shift kontrolü doğrulandı. Hard değeri başlatılan maçın konfigürasyonunda görüldü.
- Önceki **Campaign Replay zaman aşımı** açık ve bu turda tekrar çalıştırılmadı. Fiziksel gamepad ve iki bilgisayarlı canlı Steam kabulü de açık. Bu turdaki gamepad testleri Unity Input System simüle cihazlarıyla yapıldı.
- Önizleme ve PlayMode senaryolarında beklenmeyen gameplay istisnası görülmedi. Ayrı doğrulama Editor'ü açılışta bilinen Unity Search dizinleme istisnası, kapanışta iki `JobTempAlloc` uyarısı kaydetti.

## Manuel kabul

1. Main Menu → Skirmish → Local PvP üzerinden iki oyuncuyla hazırlığa girin. Choices içinde dolaşın. Selected kartları yalnızca gösterim alanında kalmalı. P1 onay penceresini açarken P2'nin odağını değiştirin.
2. READY'ye basılı tutun. İkinci ayrı basış gelene kadar READY oluşmamalı. Geri dönüp daha önce odaktaki kartı kontrol edin. Bir oyuncu READY iken maç başlamamalı.
3. Random'ı oturumun başlangıcında deneyin. Mevcut kilitli ve takılı kartlarla aday kalmadığında seçim pasif görünmeli. Bir uygun kart eksikse Random bir gerçek kart eklemeli.
4. Battle vs AI'da Shift ile üç değeri dolaşın. READY penceresinde Shift değeri değiştirmemeli. Ayrı ikinci onayla maç başlamalı.
5. Z veya atanmış gamepad LB ile Show Map'i açıp kapatın. Kart focus'u, deste ve READY durumları geri gelmeli.
