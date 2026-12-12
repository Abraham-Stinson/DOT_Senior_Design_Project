# M4.1-B — Main Menu Unity entegrasyonu

**Durum · Kullanıcı manuel kabulü bekliyor.** MainMenu, onaylı M4.1-A kompozisyonunu bağımsız Unity UI bileşenleriyle kullanıyor.

## Artwork, tipografi ve bileşenler

- `Assets/UI/Art/Design_System/Sprites` altında `UI_Button_Normal`, `UI_Button_Selected`, `UI_Button_Pressed`, `UI_Button_Disabled`, `UI_Secondary_Focus`, `UI_Icon_Settings`, `UI_Icon_Credits`, `UI_Icon_Quit` ve `MainMenu_Background` PNG’leri. Single Sprite, Full Rect, 100 PPU, sRGB, Bilinear, Clamp ve sıkıştırmasız import. Şeffaf UI varlıklarında alpha transparency açık. Mipmap kapalı. Dört buton ve focus zemini 24 px kenarlı 9-slice.
- Kaynak arşivdeki Pirata One Regular ve Nunito Regular, SemiBold, Bold, ExtraBold statik TTF’leri, ilgili OFL dosyaları ve beş statik `SDF.asset` aynı kitin `Fonts` klasöründe. Başlık 124 px Pirata One, ana düğmeler 43 px Nunito ExtraBold, alt düğmeler 29 px Nunito Bold. Metinler gerçek TMP bileşenleri ve kendi font yüzlerini kullanıyor.
- Yeniden kullanılabilir `PrimaryMenuButton.prefab` ve `SecondaryMenuButton.prefab` görsel çocuğu, TMP etiketi ve onay callback’ini taşıyor. İkincil prefab bağımsız ikon ve focus zemini içeriyor. `MenuKitStyle.asset` ortak sprite ve renkleri yönetiyor. `MenuKitButton`, ana seçili görseli 1.05× büyütüyor ve onay öncesinde 85 ms basılma durumu gösteriyor. Sabit düğme alanları ve komşu konumları korunuyor.
- `02_MainMenu.prefab`, mevcut `MainMenu.unity` içinde 1920 × 1080 referans çerçevesine oturuyor. Başlık ve arka plan tekil öğeler. Quit onay penceresi mevcut wireframe prefabındaki bileşenleri kullanıyor.

## Navigasyon ve başlangıç

`ScreenRouter` uygulamayı doğrudan Main Menu’ye açıyor. `showTitleOnBoot`, mevcut TitleScreen akışını yeniden etkinleştirebilen Inspector alanı. Unity Input System’in menü `Navigate` ve `Submit` aksiyonları mevcut EventSystem üzerinden WASD, yön tuşları, Enter ve Space’i işliyor. Escape geri ve iptal için `ScreenRouter` üzerinden geçiyor. Ana menüde yön tekrarına ve otomatik sarılmaya yer verilmedi. Alt menüden dönüldüğünde son ana menü seçimi geri yükleniyor.

| Seçili öğe | Yukarı | Aşağı | Sol | Sağ |
|---|---|---|---|---|
| Campaign (başlangıç) | — | Skirmish | — | — |
| Skirmish | Campaign | Multiplayer | — | — |
| Multiplayer | Skirmish | Credits | — | — |
| Settings | Multiplayer | — | — | Credits |
| Credits | Multiplayer | — | Settings | Quit |
| Quit | Multiplayer | — | Credits | — |

`MainMenu.unity` UI modülünde pointer, click ve scroll aksiyonları ayrıldı. `ScreenRouter` menü imlecini gizliyor. Gameplay ve debug girdileri kendi aksiyonlarını kullanıyor. Local PvP hazırlık ekranı iki oyuncunun mevcut ayrı tuş gruplarını koruyor.

## Menü işlevleri

| Seçenek | Sonuç |
|---|---|
| Campaign | Mevcut bölüm seçimi, hazırlık ve Campaign_01 açılışı |
| Skirmish | Mevcut Local PvP ve Battle vs AI hazırlıkları üzerinden Competitive_01. Enemy AI geliştirmesi açık |
| Multiplayer | Mevcut Steam ekranı, lobi ve FishNet akışı. Mevcut çevrimiçi harita kaydı Level_01’i kullanıyor. İki bilgisayarlı Steam kabulü bekliyor |
| Settings | Mevcut sekmeler ve ayar eylemleri |
| Credits | Mevcut Credits ekranı ve Back |
| Quit | Mevcut onay penceresi. Cancel menüye döner. Confirm Editor’de PlayMode’u durdurur ve oyuncu sürümünde mevcut `Application.Quit` yolunu kullanır |

Kod ve bağlantı değişiklikleri `ScreenRouter.cs`, `MenuKitButton.cs`, `MenuKitStyle.cs`, `BattleLaunchContext.cs`, `InputSystem_Actions.inputactions`, `MainMenu.unity`, `02_MainMenu.prefab` ve harita adını gösteren `05_MapSelection.prefab` dosyalarında. Campaign_01 ve Competitive_01 sahne varlıkları mevcut halleriyle kullanıldı.

## Doğrulama ve Game View

Unity 6000.3.26f1’de **2/2 EditMode** ve **12/12 ayrı odaklı PlayMode vakası** geçti. Gerçek PlayMode’da altı rotaya klavyeyle girildi, önceki odak geri geldi ve basılı onay yeni ekranı tetiklemedi. Fare hareketi, tıklama ve scroll menüleri etkilemedi. Mevcut Campaign akışı, Competitive_01’de iki koltuk ve Skirmish Battle vs AI açılışı, Steam çevrimdışı yedeği, lobby kimlik alanında Escape ve gameplay debug girdileri doğrulandı. Quit penceresi ve iptali doğrulandı. Oyuncu sürümünde gerçek uygulama çıkışı manuel kabul kapsamındadır.

1920 × 1080, 1280 × 720 ve 2560 × 1440 Game View’da arka plan kadrajı doldurdu. Düğme merkezleri referansın ölçekli konumlarına 1 px içinde oturdu ve metinlerde taşma yoktu. İlk kontrolde TMP başlık satır yüksekliği 159.34 px çıktı. Metin kutusu 156’dan 170 px’e yükseltildi. Yazı boyutu, başlık konumu ve çizim korundu. Beş font assetinde İngilizce ve `Ç Ğ İ Ö Ş Ü ç ğ ı ö ş ü` glifleri doğrulandı. Pirata One Türkçe glifleri Game View’da kendi atlasından çizildi. Dokuz PNG ve kaynak font dosyaları onaylı teslimle byte düzeyinde eşleşiyor.

1. [Campaign seçili](../Art/M4_1_B_MainMenu_Gameplay/01_MainMenu_Campaign_Selected.png)
2. [Skirmish seçili](../Art/M4_1_B_MainMenu_Gameplay/02_MainMenu_Skirmish_Selected.png)
3. [Multiplayer seçili](../Art/M4_1_B_MainMenu_Gameplay/03_MainMenu_Multiplayer_Selected.png)
4. [Settings seçili](../Art/M4_1_B_MainMenu_Gameplay/04_MainMenu_Settings_Selected.png)
5. [Credits seçili](../Art/M4_1_B_MainMenu_Gameplay/05_MainMenu_Credits_Selected.png)
6. [Quit seçili](../Art/M4_1_B_MainMenu_Gameplay/06_MainMenu_Quit_Selected.png)

## Manuel kabul

1. Unity’de `Assets/Scenes/MainMenu.unity` açıp Play’e basın. Campaign ilk seçili öğe olmalı.
2. WASD ve yön tuşlarını tabloya göre deneyin. Ana sıranın yatay girişlerinde ve grafiğin kenarlarında focus sabit kalmalı. Her seçimde tek öğe vurgulanmalı.
3. Enter ve Space ile altı seçeneği açın. Onayı basılı tutarken ikinci sayfa geçişi oluşmamalı. Escape önceki ana menü odağına döndürmeli. Quit onayını Escape ile kapatmayı deneyin.
4. Fare ile hareket, tıklama ve scroll deneyin. Menü odağı klavyede kalmalı. Campaign ve Skirmish’te birer maç başlatıp mevcut savaş girdilerini kontrol edin.
