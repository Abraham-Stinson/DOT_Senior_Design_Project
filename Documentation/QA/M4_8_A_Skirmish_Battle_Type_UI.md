# M4.8-A — Skirmish Battle Type Selection

Kullanıcı manuel kabulü tamamladı ve sorun bildirmedi. Local PvP ve Battle vs AI seçenekleri mevcut Map Selection rotasına başarıyla geçti.

Main Menu’de **Skirmish** seçildiğinde mevcut `ScreenRouter` aynı sahnede yenilenen `04_Skirmish.prefab` ekranını açar. Gri wireframe, geçici konturlar, başlık paneli ve “Choose a battle type” metni kaldırıldı. Ekran, Main Menu’nün tropikal arka plan sprite’ını mevcut Canvas altında tam ekrana yayar. İki düğme ortak `PrimaryMenuButton.prefab` örneğidir. **Esc Back** göstergesi TutorialHUD’da kullanılan dilimli altın keycap yüzeyini kullanır.

| Öğe | 1920 × 1080 referansı |
| --- | --- |
| SKIRMISH | Merkez (960, 220), metin kutusu 640 × 132. Pirata One Regular, 96, `#19384C`. |
| Local PvP | Merkez (960, 501), 360 × 64. Nunito ExtraBold, 28. Varsayılan odak. |
| Battle vs AI | Merkez (960, 579), 360 × 64. Nunito ExtraBold, 28. Düğmeler arasında 14 px. |
| Esc Back | Sol kenardan 64 px, grup merkezi alt kenardan 54 px. Keycap 54 × 34. Nunito ExtraBold, Esc 18 ve Back 24. |
| Düğme renkleri | Normal `#1E4056`, odak `#F4CA70`, basılı `#C99B42`. Normal metin `#FFF4DE`, odak ve keycap metni `#19384C`. Ortak focus ölçeği ve basılma animasyonu kullanılır. |

W/S ve ↑/↓ iki seçenek arasında gezinir. Space veya Enter aynı seçimi onaylar. Escape ana menüye döner ve Skirmish odağını geri yükler. Seçim göstergesi mevcut `MenuKitButton` durumlarını izler. Düğme grafikleri ve Esc Back göstergesi fare girdisi almaz.

**Local PvP** ve **Battle vs AI** mevcut `Command.Local` ve `Command.AI` eylemlerine bağlıdır. İkisi de mevcut Map Selection üzerinden devam eder. Local PvP hazırlığı ikinci oyuncunun katılmasını ve iki oyuncunun kartlarını onaylamasını bekler. Competitive_01’de P1 WASD, P2 yön tuşları kullanır. Battle vs AI etkin seçenektir. Harita, kartlar ve zorluk seçimi üzerinden maç başlatır. Zorluk değeri maç bağlamına taşınır. Rakip karar döngüsü **M4.13** kapsamındadır.

## Skirmish ekran envanteri

Menü prefabları `Assets/UI/Screens` altında `MainMenu.unity` tarafından kullanılır. Yerel maç `Assets/Gameplay/Scenes/Competitive_01.unity` sahnesine yüklenir.

| Ekran | Mevcut durum | Yeniden kullanım ve açık işler |
| --- | --- | --- |
| Battle Type Selection | `04_Skirmish.prefab`. İki gerçek rota ve yenilenen tasarım. | Main Menu arka planı, ortak düğme ve keycap kullanılıyor. Yeni Pirata One başlığı gelecekteki tipografi envanterine dahildir. |
| Map Selection | `05_MapSelection.prefab`. Local ve AI için mevcut Competitive_01 seçimi, wireframe sunum. | Campaign kart, görsel ve odak desenleri yeniden kullanılabilir. Harita seçimi görsel çalışması M4.8-B. |
| Card Selection | `06_LocalPvP_Preparation.prefab` ve `07_AI_Preparation.prefab`. Mevcut kart seçimi ve onay işlevli, geçici görseller. | Kart yuvaları ve ortak focus standardı kullanılabilir. Yerel modda iki oyuncunun birbirinden bağımsız seçimi korunmalı. Nihai kart görselleri M4.12. |
| Battle Setup | Hazırlık, aynı iki prefab içinde. Local PvP katılım ve hazır akışı, AI zorluk seçimi ve onay. | Ayrı bir Battle Setup ekranı bulunmuyor. M4.8-C’de kart seçimi ile birlikte ele alınmalı. AI zorluğunun oynanış etkisi M4.13’e bağlı. |
| Battle Introduction | Skirmish hazırlık onayı doğrudan sahne yüklemesine gider. Campaign’e özgü Versus/Dialogue/Objective bu rotada açılmaz. | M4.8-D’de ortak Versus bileşeni ve giriş kilidi uyarlanabilir. Campaign hikâyesinin Skirmish’e taşınması planlanmıyor. |
| Gameplay HUD | Competitive_01’de `BattleFieldHud` ve ortak `BattlePresentation` kullanılıyor. Gold, sağlık, prompt’lar ve HQ shop mevcut. | Paylaşılan HUD zaten kullanılıyor. M4.8-E’de yerel iki oyunculu yerleşim ve mod farkları doğrulanmalı. Live Challenge Tracker Campaign’e özgü. |
| Pause Menu | Competitive_01 sahnesindeki mevcut Pause paneli ve `BattleFieldHud` üzerinden açılıyor. | Campaign Pause ve Confirmation Dialog’un görsel bileşenleri yeniden kullanılabilir. Yerel duraklatma ve P2 girişlerinin güvenliği M4.8-E kapsamında ele alınmalı. |
| Victory / Defeat / Draw | `15_Victory.prefab` ve `16_Defeat.prefab` için mevcut sonuç sunumu. Local rotada Blue/Red Victory veya Draw başlığı, AI rotasında Victory/Defeat veya Draw. | Ortak `BattleResultOverlay` M4.8-F’de uyarlanabilir. Draw ve iki takım sonucu için görünüm gerekir. AI davranışı sonuç panelinin teknik önkoşulu değildir. |
| Replay ve Return | Aynı sonuç ekranları mevcut Replay ile maç bağlamını yeniden açar. Continue, sonuçtan Skirmish’e döner. | M4.8-F’de mevcut geçişleri koruyarak ortak buton ve release koruması kullanılabilir. |

Sonraki sıra **B Map Selection → C Card Selection & Battle Setup → D Battle Introduction → E Gameplay HUD & Pause Menu → F Battle Result → G Final Validation & Acceptance**. M4.8-A manuel kabulü sonraki alt aşamanın başlangıç koşuludur. [Güncel geliştirme yol haritası](../Development_Roadmap.md)

## Odaklı doğrulama

Unity **6000.3.26f1** üzerinde üç odaklı PlayMode senaryosu geçti.

| Senaryo | Sonuç |
| --- | --- |
| `SkirmishBattleTypesPreserveKeyboardRoutes` | Main Menu → Skirmish klavyeyle açıldı. Local PvP varsayılan odaktı. W/S, ↑/↓, Space, Enter ve Escape doğrulandı. Space + Enter basılı tutulduğunda hazırlık ekranına ikinci bir onay aktarılmadı. Local ve AI rotaları kendi hazırlıklarına ulaştı. Ana menüye dönüşte Skirmish odağı geri geldi ve Campaign World Map açıldı. |
| `MainMenuAndWireframesIgnoreMouseMovementClickAndScroll` | Fare hareketi, tıklama ve kaydırma Main Menu ve Skirmish görünümünde seçim veya rota değiştirmedi. |
| `LocalPlayersHaveIndependentSlotsAndMapHoldRestoresPanels` | Yerel hazırlık, bağımsız kart durumları ve gerçek Competitive_01 maçına giriş geçti. P1 WASD ve P2 ok tuşları ayrı kaldı. Battle vs AI ayrı maç açtı ve seçili zorluk bağlama taşındı. |

Gerçek Game View’da **1280 × 720**, **1920 × 1080** ve **2560 × 1440** ölçülerinde arka planın ekranı kapladığı, düğme ölçüleri, odak ve metin sığması doğrulandı. İlk doğrulamada Main Menu başlığından gelen `#17384F` tonu, Skirmish için belirtilen `#19384C` değerine düzeltildi. Yalnızca ilgili senaryo yeniden çalıştırıldı. [1920 × 1080 Unity Game View](../Art/M4_8_A_Skirmish_UI/01_Battle_Type_Selection_1920x1080.png)

Başarılı koşularda beklenmeyen runtime exception görülmedi. Unity lisans erişim belirteci ve kapalı Steam oturumu hakkında başlangıç uyarıları kaydedildi. Canlı Steam, tam regresyon ve Windows build bu doğrulamaya dahil değildi.

## Dosyalar ve manuel kabul

- `Assets/UI/Screens/04_Skirmish.prefab` görsel ve navigasyon düzeni. Mevcut prefab kimliği ve `ScreenView` korunur.
- `Assets/UI/Tests/PlayMode/NavigationTests.cs` Skirmish rotaları için odaklı kontrol. Fare testi ortak düğmenin basılma animasyonunu bekler.
- README, yol haritası ve eski gelecek milestone numaralarını kullanan QA/tasarım kayıtları yeni sırayla eşleştirildi.

1. Main Menu’de **Skirmish**’i seçin. Tropikal arka planı, SKIRMISH başlığını ve altın odaklı Local PvP düğmesini kontrol edin.
2. W/S ve oklarla iki düğme arasında gezinin. Space ve Enter ile iki rotanın da Map Selection’a gittiğini doğrulayın.
3. Map Selection’den Local PvP ya da Battle vs AI hazırlığına ilerleyin. Escape ile Skirmish’e, ardından Main Menu’ye dönün. Ana menüde odak Skirmish’e dönmeli.
