# M4.8-F — Skirmish Battle Result

M4.8-E Gameplay HUD & Pause Menu kullanıcı tarafından manuel olarak kabul edildi. M4.8-F teknik doğrulaması aşağıda kayıtlıdır. M4.8-F manuel kabulü bekleniyor.

## Sonuç ekranı

Local PvP ve Battle vs AI, Campaign ile aynı `BattleResultOverlay` prefabını kullanır. Skirmish sunumu mevcut karartmayı, Pirata One başlığını, Nunito satırlarını, lacivert 9-slice paneli ve altın focus durumlu ortak menü butonlarını kullanır. Yıldız grubu gizlenir ve panelde üç maç istatistiği yer alır. Başlık, istatistikler ve eylemler mevcut prefabın yerleşiminden tek kolon halinde birbirine yaklaştırılır. Campaign sonuç ekranının içeriği, renkleri ve yıldız akışı korunur.

| Mod | Sonuç | Başlık ve renk |
| --- | --- | --- |
| Local PvP | Blue kazanır | PLAYER 1 WINS · `#77CBFF` |
| Local PvP | Red kazanır | PLAYER 2 WINS · `#E87878` |
| Battle vs AI | İnsan oyuncu kazanır | VICTORY · `#F4CA70` |
| Battle vs AI | İnsan oyuncu kaybeder | DEFEAT · `#E87878` |
| İki mod | İki HQ mevcut kurala göre aynı sonuç değerlendirmesinde imha olur | DRAW · `#FFF4DE` |

Local PvP oyuncu etiketleri mevcut Battle Preparation ve Versus takım sırasını izler. Battle vs AI sonucu `LocalTeam` üzerinden hesaplanır. İnsan HQ'su **Player 1 HQ**, rakip HQ **AI HQ** olarak etiketlenir. AI difficulty maç yapılandırmasında korunur.

## Maç verisi ve gameplay güvenliği

- `BattleMatch`, mevcut HQ imha kararını verdiğinde aktif gameplay süresini ve her iki HQ'nun anlık ve maksimum sağlığını salt okunur sonuç verisine yazar. Süre dakika ve saniye, sağlık kalan ve maksimum HP olarak gösterilir. Versus ve Pause süreleri mevcut aktif saate dahil edilmez.
- Sonuç kaydı ilk kararda sabitlenir ve bir kez yayınlanır. Mevcut maç bitiş kilidi pilotları, bina işlemlerini, kuleleri, mermileri ve ekonomiyi durdurur. Saat ilerlemez, ortak HUD kapanır ve Pause açılmaz. Karartma öncesi izleme süresi boyunca asıl maç sahnesi görünür. Skirmish herhangi bir Campaign yıldızı, ilerleme veya kart açma kaydı oluşturmaz.
- Görsel sıra 1,00 sn sonuç beklemesi, 0,35 sn karartma, 0,30 sn başlık, 0,25 sn istatistik paneli ve 0,25 sn buton geçişidir. Menü animasyon tamamlanıp yön ve onay girdileri bırakıldıktan sonra etkinleşir.
- Menü sırası **Rematch → Return to Skirmish → Main Menu**. Geçerli cihazlarla varsayılan seçim Rematch'tir. Local PvP'de atanmış iki cihaz ortak menüyü kontrol eder. Aynı karede her iki oyuncudan menü işlemi gelirse Player 1'in girdisi işlenir. Bir karede bir işlem uygulanır. Oyuncular kendi cihaz düzenlerini kullanır. Editor Shared Keyboard modunda Player 1 için W/S ve Space, Player 2 için yön tuşları ve Enter geçerlidir. Gamepad D-pad veya sol analogla gezinir ve alt yüz düğmesiyle onaylar. Battle vs AI insan oyuncunun W/S veya yön tuşları ve Space/Enter girdilerini okur. Fare etkileşimi eklenmedi.
- Local PvP cihazlarından biri geçersiz hale gelirse Rematch pasif kalır ve geçerli cihazla menüye dönülebilir. İki atanmış cihaz da kullanılamıyorsa klavye yalnızca menüye çıkış sağlar. Cihaz kimliği kuralları M4.8-C1 ile aynıdır.

## Sahne geçişleri

Rematch, M4.8-E Restart ile aynı yükleme yolundan geçer. Aynı harita, çözülmüş Random Map sonucu, gerçek loadout'lar, takım atamaları, geçerli giriş cihazları ve AI difficulty korunur. Mevcut sahne kaldırılır ve aynı sahne yeniden yüklenir. Terrain, binalar, mermiler, pozisyonlar, ekonomi, aktif saat ve önceki sonuç yeni maç örneğine taşınmaz. Gameplay açılmadan önce Versus tekrar oynar. Tek onay ve yükleme koruması iki maç açılmasını engeller.

Return to Skirmish Battle Type Selection'a, Main Menu doğrudan ana menüye döner. Bu geçişler ortak sahne kapatma yolunu kullanır. Sahneye bağlı fizik ve gameplay nesneleri, pause ve sonuç durumu temizlenir. Doğrudan açılan eski Editor prototip sahneleri ve Multiplayer mevcut sonuç yolunu kullanır.

## Dosyalar

| Dosya | Değişiklik |
| --- | --- |
| `Assets/Gameplay/Scripts/Core/BattleMatch.cs` | Kesin Skirmish maç süresi ve HQ sağlık kaydı |
| `Assets/Gameplay/Scripts/Core/BattleLaunchService.cs` | Restart ve Rematch için ortak yeniden yükleme |
| `Assets/Gameplay/Scripts/Core/BattleFieldHud.cs` | Offline maç sonunda ortak HUD gizleme |
| `Assets/UI/Runtime/BattleResultOverlay.cs` | Ortak prefabda Skirmish sunumu ve cihaz girdileri |
| `Assets/UI/Runtime/ScreenRouter.cs` | Sonuç ekranı yönlendirmesi, kapanış ve menü dönüşleri |
| `Assets/UI/Tests/EditMode/ScreenAssetTests.cs` | Ortak prefab, sonuç türleri ve insan takımına göre HQ satırları |
| `Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.SkirmishResult.cs` ve `.meta` | Gerçek menü, HQ imhası, cihaz ve Rematch senaryoları |
| `Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.BattleResult.cs` | Competitive Draw kontrolü ortak prefab için güncellendi |
| `Documentation/Development_Roadmap.md` | M4.8-E kabulü ve M4.8-F durumu |

## Odaklı doğrulama

- **EditMode 6/6.** Dört ortak prefab sunumu, ters insan takımı eşlemesi ve iki cihaz/roster kontrolü.
- **PlayMode 10/10.** Main Menu üzerinden Local PvP Blue/Red/Draw ve Battle vs AI Victory/Defeat/Draw, gerçek HQ sağlık bileşenine kontrollü hasarla doğrulandı. Tek sonuç ekranı, süre ve sağlık kaydı, HUD/Pause kilidi, basılı onay koruması, iki menü dönüşü, iki modda Rematch, aynı bağlamla Versus'a dönüş, hasarlı terrain'in sıfırlanması ve simüle gamepad ayrımı kontrol edildi. İki Campaign Victory/Defeat testi ve mevcut Competitive Draw regresyonu da geçti.
- **Game View.** 1280 × 720, 1920 × 1080 ve 2560 × 1440 ölçülerinde sonuç yerleşimi kontrol edildi. Beş sonuç görünümü ve Rematch Versus gerçek Competitive_01 Game View'da 1920 × 1080 olarak kaydedildi. Sonuçlar kontrollü HQ hasarıyla oluşturuldu. Görüntülerdeki kısa süre gerçek test maç süresidir.
- Odaklı testlerde beklenmeyen gameplay exception görülmedi. Game View kayıt kopyasında açılışta Unity Editor Search indeksleme `ArgumentOutOfRangeException` kaydı ve kapanışta `JobTempAlloc` uyarısı görüldü. Altı kayıt tamamlandı.

### Game View görüntüleri

1. [Local PvP — Player 1 Wins](../Art/M4_8_F_Skirmish_Battle_Result/01_Local_PvP_Player1_Wins.png)
2. [Local PvP — Player 2 Wins](../Art/M4_8_F_Skirmish_Battle_Result/02_Local_PvP_Player2_Wins.png)
3. [Local PvP — Draw](../Art/M4_8_F_Skirmish_Battle_Result/03_Local_PvP_Draw.png)
4. [Battle vs AI — Victory](../Art/M4_8_F_Skirmish_Battle_Result/04_Battle_vs_AI_Victory.png)
5. [Battle vs AI — Defeat](../Art/M4_8_F_Skirmish_Battle_Result/05_Battle_vs_AI_Defeat.png)
6. [Rematch — Versus](../Art/M4_8_F_Skirmish_Battle_Result/06_Rematch_Versus.png)

## Manuel kabul

1. Main Menu → Skirmish → Local PvP üzerinden geçerli iki cihazla veya Editor Shared Keyboard moduyla bir maç başlat. Bir HQ imha olduğunda kazanan oyuncu ve takım rengini, süreyi ve iki HQ sağlığını kontrol et.
2. Sonuç animasyonu boyunca onay tuşunu basılı tut. Girdi bırakılıp yeniden verilene kadar geçiş olmamalı. Her iki oyuncunun atanmış girdileriyle ortak menüyü kontrol et.
3. Rematch seç. Aynı harita ve kartlarla Versus tekrar oynamalı, eski maçın hasarı ve ekonomisi yeni maça taşınmamalı. Return to Skirmish ve Main Menu seçeneklerinin hedef ekranlarını kontrol et.
4. Battle vs AI maçında rakip HQ'yu imha et ve VICTORY ekranını doğrula. Kontrollü HQ hasarıyla insan oyuncunun kaybettiği ve eşzamanlı imha senaryoları da yeniden denenebilir.

## Açık maddeler

Fiziksel gamepad kabulü ve canlı iki bilgisayarlı Steam kabulü açık. Simüle gamepad, fiziksel cihaz kabulünün yerine geçmez. Önceden kayıtlı ayrı Campaign Replay zaman aşımı bulgusu açık. Enemy AI kararları ve difficulty davranışları M4.13 kapsamındadır. REV-001, REV-002, REV-004 ve REV-005 yol haritasında açık tutuldu.
