# M4.8-E — Skirmish Gameplay HUD & Pause Menu

M4.8-D Skirmish Versus Introduction kullanıcı manuel kabulünü geçti. Local PvP ve Battle vs AI mevcut Gameplay HUD, Compact Building Card ve M4.5 Pause Menu ile Confirmation Dialog prefablarını kullanır.

## HUD

Local PvP’de P1 sol üst, P2 sağ üst cüzdanını görür. Bakiye ve dakika başına üretim aynı GoldEconomy sistemi üzerinden takım bazında okunur. Her oyuncunun bağlamsal komutları, mağazası, kart odağı ve Blue/Red portreleri kendi Air Tender durumuna bağlıdır. Battle vs AI yalnızca insan oyuncunun cüzdanını, komutlarını ve mağazasını gösterir. Dünyadaki iki takımın mevcut sağlık göstergeleri korunur. Campaign Challenge Tracker yalnızca Campaign bağlamında oluşturulur. Skirmish HUD, Versus’un letterbox kapanışı tamamlanınca açılır.

## Pause ve cihaz sahipliği

Ortak menüde Resume, Restart, Settings, Return to Skirmish ve Main Menu bulunur. Geçerli cihazlarla açılış odağı Resume’dur. Atanmış gamepad’de Start, P1 klavyesinde Escape, Editor ortak klavyede P2 için End menüyü açar. Ortak klavyede P1 WASD, Space ve X, P2 yön tuşları, Enter ve Backspace ile kendi açtığı menüyü kullanır. Gamepad’de D-pad veya sol çubuk, A ve B kullanılır. Diğer koltuğun girdileri menü seçimlerini değiştirmez.

Pause, mevcut offline simülasyon kapısını ve zaman ölçeğini birlikte kullanır. Hareket, top mermileri, fizik, pasif altın ve aktif maç süresi durur. Docking, shop ve taşınan bina durumu korunur. Resume, geçerli cihazlar ve iki koltuğun kullanılan girdilerinin bırakılmasını bekler.

Local PvP’de atanmış cihaz kaybolursa maç otomatik durur. Resume ve Restart eksik cihazla engellenir. Input System aynı cihaz nesnesini geri getirirse koltuk ataması kullanıma açılır. Diğer atanmış cihaz veya iki cihaz da kayıpsa acil durum klavyesi menüden çıkışa izin verir. Yeni bir cihaz aktif maçta koltuğu devralmaz.

Restart, onaydan sonra mevcut maç bağlamıyla aynı haritayı, çözülen Random Map sonucunu, iki loadout’u, cihaz atamalarını ve AI difficulty değerini koruyarak yeni sahne örneğini yükler. Versus yeniden oynatılır. Settings’ten dönüşte Pause Menu odağı korunur. Return to Skirmish ve Main Menu kendi onaylarından sonra mevcut sahne çıkışını kullanır.

## Değiştirilen kaynaklar

- `CampaignPauseMenu.cs` ve `ScreenRouter.cs` ortak Pause Menu kontrolü, cihaz sahipliği, onaylar ve Settings dönüşünü bağlar.
- `BattleFieldHud.cs`, `BattlePresentation.cs`, `BattleSessionBootstrap.cs` ve `ZeppelinTowerController.cs` HUD görünürlüğünü ve yerel maç duraklatmasını mevcut simülasyon kapısından yönetir.
- `BattleLaunchContext.cs` ve `BattleLaunchService.cs` geçerli cihazları okur ve mevcut bağlamla Skirmish restart yapar.
- `OfflineMatchIntegrationTests.SkirmishPause.cs`, C1 cihaz testleri ve `LocalPvpDevicesTests.cs` gerçek menü akışlarını ve cihaz kimliğini doğrular.

## Teknik doğrulama

Unity 6000.3.26f1’de **EditMode 11/11** ve **odaklı PlayMode 9/9** geçti. EditMode kart sunumunu, normal ve ortak klavye cihaz kurallarını ve yeniden bağlanan cihazın mevcut maç atamasını kontrol etti.

PlayMode Local PvP’de iki cüzdanı, takım portrelerini, mağaza ayrımını, iki klavye koltuğunun pause sahipliğini, duraklatılmış fizik gövdesini, maç saatini, pasif gelir sayacını ve Resume sonrası mağaza durumunu doğruladı. Settings dönüş odağı, varsayılan No, Return to Skirmish ve Main Menu de doğrulandı. Battle vs AI Restart senaryosu çözülmüş Random Map kimliğini, Shield Tower eklenmiş desteyi ve Hard difficulty değerini koruyarak Versus’u tekrar açtı. Cihaza ait bağlamsal işlemler, klavye + simüle gamepad ve iki simüle gamepad senaryolarıyla kontrol edildi.

**Ek Local PvP PlayMode koşusu 2/2 geçti.** Restart’ta iki klavye koltuğu ve iki loadout aynı maç bağlamıyla yeni sahneye taşındı. Atanmış gamepad eksikken Restart reddedildi. Aynı simüle cihaz geri bağlandığında Resume çalıştı.

İki Skirmish Versus testi, gameplay ve HUD kilidini doğruladı. Campaign Tutorial ve Pause regresyonu geçti. Önceden açık olan **Battle Result → Campaign Replay** zaman aşımı senaryosu bu aşamada yeniden çalıştırılmadı.

PlayMode ve görsel oyun akışlarında beklenmeyen runtime istisnası kaydedilmedi. Ayrı Unity doğrulama kopyasının görsel oturumunda Unity Search açılış istisnası ve kapanışta iki JobTempAlloc uyarısı vardı.

## Game View kayıtları

Yedi teslim görüntüsü gerçek Main Menu akışından **1920 × 1080** olarak alındı. İki mağazalı Local PvP HUD ve Pause Menu **1280 × 720** boyutunda, Battle vs AI HUD ve Pause Menu **2560 × 1440** boyutunda da incelendi. Görsel koşuda TMP taşma veya kırpılma uyarısı kaydedilmedi.

| Durum | Görüntü |
| --- | --- |
| İki takım cüzdanı ve bağlamsal komutlar | [01 — Local PvP HUD](../Art/M4_8_E_Skirmish_HUD_Pause/01_Local_PvP_Gameplay_HUD.png) |
| İki açık mağaza ve takım portreleri | [02 — İki HQ Shop](../Art/M4_8_E_Skirmish_HUD_Pause/02_Local_PvP_Both_HQ_Shops.png) |
| İnsan takımının cüzdanı ve komutları | [03 — Battle vs AI HUD](../Art/M4_8_E_Skirmish_HUD_Pause/03_Battle_vs_AI_Gameplay_HUD.png) |
| Local PvP Pause | [04 — Local PvP Pause Menu](../Art/M4_8_E_Skirmish_HUD_Pause/04_Local_PvP_Pause_Menu.png) |
| Battle vs AI Pause | [05 — Battle vs AI Pause Menu](../Art/M4_8_E_Skirmish_HUD_Pause/05_Battle_vs_AI_Pause_Menu.png) |
| Restart onayı | [06 — Restart Confirmation](../Art/M4_8_E_Skirmish_HUD_Pause/06_Restart_Confirmation.png) |
| Skirmish’e dönüş onayı | [07 — Return to Skirmish Confirmation](../Art/M4_8_E_Skirmish_HUD_Pause/07_Return_to_Skirmish_Confirmation.png) |

## Manuel kabul

1. Main Menu → Skirmish → Local PvP ile iki oyunculu maçı açın. Versus sırasında HUD gizli kalmalı. Maçta iki cüzdanı, bağımsız mağazaları ve takım portrelerini kontrol edin.
2. İki oyuncuyla sırayla pause açın. Diğer cihazdan yön ve onay girdilerini deneyin. Açık mağazalar Resume sonrasında önceki odaklarıyla geri gelmeli.
3. Settings’i açıp önceki odağa dönün. Restart onayını iptal edip tekrar açın ve onaylayın. Aynı maç konfigürasyonu ve yeni Versus ile başlayın.
4. Return to Skirmish ve Main Menu onaylarını deneyin. Battle vs AI’da tek cüzdanı ve insan oyuncunun mağazasını kontrol edin.

## Açık QA

Fiziksel gamepad ve gerçek iki bilgisayarlı Steam kabulü açık. Aktif maçta fiziksel takıp çıkarma ve aynı cihaz kimliğiyle yeniden bağlanma, fiziksel kabulde tekrar doğrulanmalı. Campaign Replay zaman aşımı önceki QA kaydında açık. REV-001, REV-002, REV-004 ve REV-005 açık kalır.
