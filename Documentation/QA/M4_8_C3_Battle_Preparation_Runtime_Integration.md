# M4.8-C3 — Battle Preparation Runtime Integration

M4.8-C2-R1 görsel tasarımı kullanıcı tarafından kabul edildi. Main Menu → Skirmish → Local PvP veya Battle vs AI → Map Selection → Battle Preparation akışları ortak `BattlePreparationView` sunumunu kullanır. Editor önizleme aracı aynı görünümü geçici örnek verilerle açar. Canlı ekran mevcut `ScreenRouter`, `LoadoutPresenter`, `LocalPvpDevices` ve kart kataloğundan beslenir.

## Canlı bağlar

- Map Selection, Random Map sonucunu Continue onayında bir kez belirler. Görünüm kayıtlı harita kimliğinden HUD içermeyen sprite'ı bulur. Maç başlatma aynı kimliği kullanır. Map Selection'a geri dönüldüğünde önceki carousel odağı korunur.
- Local PvP iki takım paneli, Battle vs AI ortalanmış tek panel kullanır. Beş Selected slotu, takım portreleri, katalog fiyatları, Fixed ve Empty Slot durumları korunur. Choices alanında gold focus, %9 büyüme, yeşil Equipped işareti ve gerçek unlock şartı gösterilir. Bina detayları gerçek gameplay prefablarındaki istatistiklerden okunur. Konsept kartlar yalnızca katalog açıklaması ve açılma koşulunu gösterir.
- Başlığın krem zemini kaldırıldı. Selected altın kesesi mevcut merkezinden %20 büyütüldü. Choices alt çerçevesindeki kremsi çizgiyi oluşturan tam boy krem kart zemini portreyle sınırlandı. Alt bölüm aynı çerçeve altında koyu kart rengiyle doldurulur. Compact HQ Shop prefabı ve mevcut art kaynakları korunur.
- Space/Enter ve gamepad A aynı karede yalnızca kendi koltuğundaki geçerli işlemi yapar. Kart düzenlerken PICK, UNPICK veya boş slot seçimi gösterilir. READY yalnızca aynı tuşun gerçekten hazırlığı onaylayacağı durumda sunulur. Fixed kart kaldırılamaz. Kilitli ve dolu deste için geçersiz PICK gösterilmez.
- C1 cihaz kuralları, bağımsız koltuklar ve Editor ortak klavye seçeneği kullanılır. P1 klavye için Space veya kontrolcü için A ile katılır. P2 ayrı kontrolcüden A ile, ortak klavye açıkken Enter ile katılabilir. Cihaz kaybı ilgili READY durumunu kaldırır. Kartlar ve diğer oyuncunun durumu korunur.
- Mevcut otomatik maç başlangıcı korunur. Uygun oyuncular hazır olduğunda FIGHT görünümü **0,65 saniye** vurgulanır, ardından gerçek maç bir kez yüklenir. Bu aralıkta geçerli BACK veya cihaz kaybı başlangıcı iptal edebilir. Oyuncu ve deste atamaları mevcut maç bağlamına aktarılır.
- Atanmış klavyede **Z**, atanmış gamepad'de **LB** basılıyken kart panelleri gizlenir ve tam harita gösterilir. Gösterim sırasında kart girdisi işlenmez. Bırakıldığında focus, loadout ve READY durumları geri gelir. Escape mevcut geri dönüş sırasını izler.

## Değiştirilen dosyalar

| Dosya | Değişiklik |
| --- | --- |
| `Assets/UI/Runtime/BattlePreparationView.cs` ve `.meta` | Ortak R1 sunumu, kartlar, bağlamsal komutlar ve harita katmanı |
| `Assets/UI/Runtime/ScreenRouter.cs`, `LoadoutPresenter.cs`, `SkirmishMapSelection.cs` | Canlı durum, cihaz girdi yönlendirmesi ve çözülen harita bağlantısı |
| `Assets/UI/Runtime/MenuKitButton.cs`, `Assets/Scenes/MainMenu.unity` | FIGHT vurgusu ve onaylı sanat bileşenlerinin sahne referansları |
| `Assets/UI/Editor/BattlePreparationVisualPreview.cs` | Ortak görünüme bağlı Editor önizlemesi |
| `Assets/UI/Tests/PlayMode` | Yeni canlı görünüm üzerinden kart, cihaz ve menü geçişi regresyonları |
| `Documentation/Development_Roadmap.md` | M4.8-C2-R1 kabulü ve M4.8-C3 teslimi |

## Game View kayıtları

Görüntüler Main Menu'den başlayan canlı Unity akışından 1920 × 1080 olarak alındı. Normal ve Editor bekleme durumları, iki oyuncunun ayrı focus komutları, READY geçişi ve yüklenen Competitive_01 sahnesi kaydedildi.

| Durum | Görüntü |
| --- | --- |
| P2 kontrolcü bekliyor | [01 — Kontrolcü bekleme](../Art/M4_8_C3_Battle_Preparation/01_Local_PvP_Waiting_For_Controller.png) |
| Editor ortak klavye | [02 — Development Mode](../Art/M4_8_C3_Battle_Preparation/02_Local_PvP_Development_Mode.png) |
| İki oyuncu kart seçiyor | [03 — İki oyuncunun kartları](../Art/M4_8_C3_Battle_Preparation/03_Local_PvP_Both_Players_Selecting.png) |
| Bir oyuncu hazır | [04 — Bir READY](../Art/M4_8_C3_Battle_Preparation/04_Local_PvP_One_Player_Ready.png) |
| İki oyuncu hazır | [05 — İki READY ve FIGHT](../Art/M4_8_C3_Battle_Preparation/05_Local_PvP_Both_Players_Ready.png) |
| Battle vs AI hazırlığı | [06 — Tek oyuncu](../Art/M4_8_C3_Battle_Preparation/06_Battle_vs_AI_Card_Selection.png) |
| Tam harita | [07 — Show Map](../Art/M4_8_C3_Battle_Preparation/07_Full_Map_Preview.png) |
| Gerçek Competitive_01 maçı | [08 — Maç başladı](../Art/M4_8_C3_Battle_Preparation/08_Competitive_Match_Started.png) |

## Teknik doğrulama ve açık bulgular

- **EditMode 8/8.** Takım portreleri ve katalog fiyatları, Standard ve Compact kart durumları, kart verisi eksikliği, fare girdisi ve C1 cihaz atama kuralları geçti.
- **Odaklı PlayMode ilk koşu 9/11.** Random Map üzerinden gerçek hazırlık akışı, paylaşımlı klavye, simüle gamepad ile ayrı katılım ve cihaz kaybı, iki gamepad, bağımsız kart işlemleri, Z ve LB ile harita gösterimi, maç ve deste aktarımı, iki oyunculu HQ Shop, Campaign intro ve tutorial kontrolleri geçti. Campaign Replay zaman aşımına uğradı. Battle vs AI HQ Shop testi kaldırılan eski hazırlık düğmesini aradığı için kesildi.
- **Takip koşusu 3/3.** Battle vs AI mağaza testi mevcut Q ve Space girdileriyle tamamlandı. Local PvP kart ve harita testi ile iki oyunculu Competitive HQ Shop testi de geçti. İki koşu birlikte değerlendirildiğinde **11 farklı senaryonun 10'u geçti**. Açık kalan senaryo Campaign Replay'dir. [M4.8-C1 karşılaştırma kaydı](M4_8_C1_Local_PvP_Input_Device_Separation.md)
- Game View'da iki oyunculu yoğun yerleşim **1280 × 720**, **1920 × 1080** ve **2560 × 1440** boyutlarında kontrol edildi. TMP taşma veya kırpılma uyarısı kaydedilmedi. Aynı Choices kartında eski tam boy krem arka plan bir doğrulama karesinde geri konduğunda alt köşe çizgisi yeniden göründü. Portreyle sınırlı krem katman ve koyu alt zeminle çizgi kayboldu.
- Oynanan hazırlık senaryolarında beklenmeyen runtime istisnası kaydedilmedi. Ayrı Unity doğrulama kopyasının görsel oturumunda başlangıçta Unity Search dizinleme istisnası ve kapanışta iki `JobTempAlloc` uyarısı kaydedildi.
- Gamepad doğrulaması Unity Input System'in simüle cihazlarıyla yapıldı. Fiziksel gamepad ve canlı Steam kabulü açık. Kayıt paketi kullanılmadığından teslim sekiz Game View görüntüsüyle sınırlı.

## Manuel kabul

1. Main Menu'den Local PvP ve Battle vs AI yollarını açın. Competitive 01 ve Random Map seçimlerinde hazırlık haritasını kontrol edin.
2. Local PvP'de P1'i klavyeden, P2'yi ayrı kontrolcüden bağlayın. P2 bağlanmadan FIGHT kapalı olmalı. Editor ortak klavye için **Tools → Gameplay → Allow Shared Keyboard Local PvP** seçeneğiyle P2 Enter akışını deneyin.
3. P1'de X ile, P2 gamepad'de B ile düzenlemeye dönün. Bir kartı kaldırıp tekrar takın. Kart portresini, fiyatı ve bilgi alanını kontrol edin. Fixed ve Locked kart kurallarını deneyin.
4. Bir oyuncuyu hazır edin. Diğer oyuncu hazır olana kadar maç başlamamalı. Hazır kontrolcüyü çıkarıp yeniden bağlayın. İkinci geçerli hazır onayından sonra tek maç açılmalı.
5. Z veya LB'yi tutup bırakın. Harita önizlemesi ve önceki kart odağı arasında geçiş yapın. Escape ile Map Selection'a dönüp önceki seçimi doğrulayın.
