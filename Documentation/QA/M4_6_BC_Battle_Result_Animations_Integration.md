# M4.6-B/C — Battle Result Animations & Runtime Integration

First Voyage’da gerçek HQ imhası mevcut `BattleMatch` sonucunu kesinleştirir. `ScreenRouter`, Campaign Victory ve Defeat için MainMenu sahnesine bağlanan ortak `BattleResultOverlay.prefab` örneğini otomatik açar. Eski sonuç ekranı bu iki durumda gizlidir. Beraberlik ve Campaign dışındaki modlar mevcut sonuç ekranını kullanır. Editor önizlemesi tamamlanmış sunum üzerinde çalışır ve örnek verilerini yalnızca kendi görünümünde tutar.

## Kesin maç verisi ve ilerleme

`BattleMatchResult` bölüm kimliğini, kazananı ve yerel takımı taşır. Mevcut `CampaignMatchMetrics`, başlangıç anını, toplam aktif süreyi ve oyuncu HQ’sunun kalan ve maksimum sağlığını değer olarak saklar. HQ oranı bu kayıttan okunur. Sonuç kesinleşirken mevcut challenge evaluator çalışır ve bu denemenin bit maskesi `EarnedChallenges` alanına yazılır. Sonuç görünümü, Live Challenge Tracker ve oturumluk ilerleme kesin maskeyi tüketir. Ekran açıldıktan sonra canlı HQ nesnesine erişim gerekmez.

Speed satırı toplam aktif süreyi `MM:SS`, Survival satırı son HQ oranını `NN% HP` olarak gösterir. Victory satırında `Completed` veya `Failed`, diğer satırlarda `Earned` veya `Missed` yazar. Sunumda yuvarlanan değerler ödül kararına geri beslenmez. Mevcut geçici eşikler 300 saniye ve en az %50 HQ sağlığıdır. Kazanımlar maç kesinleştiğinde oturumluk kayda eklenir. Tekrar zafer tamamlanan bölüm sayısını artırmaz ve sonraki düşük yıldızlı deneme geçmiş yıldızları silmez. Kalıcı Campaign kaydı hâlâ açıktır.

## Sunum ve Inspector

Battle Result, M4.6-A yerleşimi ve assetlerini kullanır. Animasyonlar ölçeklenmemiş Unity zamanı ile çalışır. Üç boş yıldız birlikte görünür. Kesin maskede bulunan yıldızlar sabit Victory, Speed, Survival sırasıyla açılır. Boş kalan konumlar için sekans beklemez. Defeat sırasında üç yıldız boş kalır ve başlık yalnızca opaklıkla açılır. Victory başlığı %90’dan onaylı ölçeğine gelir.

| Inspector alanı | Varsayılan |
| --- | --- |
| Post Match Presentation Delay | 1,00 sn |
| Background Fade Duration | 0,35 sn |
| Result Title Duration | 0,30 sn |
| Empty Stars Reveal Duration | 0,20 sn |
| Star Award Duration | Kazanılan yıldız başına 0,35 sn |
| Star Peak Scale | 1,15× |
| Challenge Panel Fade Duration | 0,25 sn |
| Button Group Fade Duration | 0,25 sn |

Maç kesinleştiğinde mevcut maç kapısı aktif süreyi, ekonomiyi, hasarı ve kontrolü durdurur. Mevcut HUD aynı anda gizlenir. Ardından savaş alanını görmek için bir saniye beklenir ve karartma başlar. First Voyage HQ’su şu anda maç sonrası görüntü için sahnede tutulur. Kaynakta ayrı HQ imha veya batış animasyonu bulunmadı. Mevcut kısa darbe görseli kendi süresini tamamlayabilir. Kamera ve savaş alanı görünümü aynı sahnede kalır.

## Klavye ve geçişler

Menü animasyon bitene kadar giriş almaz. Replay ilk seçenektir. W/S ve yukarı/aşağı ortak buton odağını değiştirir. Space ve Enter ortak buton onayını kullanır. Açılışta basılı kalan onay ve yön tuşları bırakılmalıdır. Eşzamanlı onay tek işlem başlatır. Escape, Pause Menu’yü açmaz veya biten maçı sürdürmez.

- **Replay** mevcut savaş sahnesini kaldırır ve aynı Campaign bağlamını tekrar yükler. Versus → Dialogue → Objective sırasını ve üç otomatik başlangıç kartını kullanır. Yeni savaş eski sağlık, altın, binalar, arazi hasarı veya süreyi devralmaz.
- **Return to Campaign** mevcut dönüş yolundan First Voyage yakınındaki dünya haritasına gider. Harita ilerleme ve yıldızları oturum kayıtlarından yeniler.
- **Main Menu** mevcut ana menüye ve TitleScreen bypass davranışına döner. Geçiş başlarken sonuç animasyonu ve seçimi temizlenir. Önceki maçın oturumluk kazanımları saklanır.

Üç sonuç seçeneği tamamlanmış maçtan doğrudan geçer. Campaign Pause Menu onayları kendi akışında kalır.

## Değişen dosyalar

- `MainMenu.unity`, `BattleResultOverlay.prefab`, `BattleResultOverlay.cs`, `ScreenRouter.cs` ve `BattleResultVisualPreview.cs` sunum, animasyon, bağlama ve Editor önizlemesi.
- `BattleMatch.cs`, `CampaignPreviewProgress.cs`, `LiveChallengeTracker.cs`, `BattleLaunchService.cs`, `BattleFieldHud.cs` ve `CombatTarget.cs` kesin sonuç, mevcut ilerleme, Replay ve HUD geçişi.
- `OfflineMatchIntegrationTests.BattleResult.cs`, `OfflineMatchIntegrationTests.cs` ve `CampaignMatchRewardTests.cs` odaklı sonuç ve regresyon senaryoları. Development Roadmap, M4.6-A görsel kabulünü ve M4.6-B/C birleşimini kaydeder.

## Odaklı doğrulama

- **EditMode 6/6.** Dört Victory yıldız kombinasyonu ortak prefabda doğrulandı. Testler 300,00 ve 300,01 saniye sınırını, %50 HQ sağlığını, geçersiz maksimum sağlığı, Draw ve Defeat sonuçlarını ve oturumluk yıldızların birleşimini kapsadı.
- **PlayMode 4/4.** Gerçek First Voyage akışında HQ hasarı mevcut oyun mekanizmasından verilerek Victory ve Defeat otomatik açıldı. Yıldız sırası, menü giriş kilidi, ölçeklenmemiş zamanda animasyon, donan süre ve altın, HUD ve Pause görünürlüğü, Replay ile savaş ve arazi sıfırlaması, doğrudan dünya haritası ve Main Menu dönüşleri doğrulandı. İkinci deneme için test mevcut aktif süre sayacına sınır üstü değer verdi. Daha düşük yıldızlı yeni zaferden sonra önceki kazanımlar ve **1 / 10** bölüm ilerlemesi korundu.
- Competitive_01 yerel PvP’de beraberlik, eski sonuç ekranını ve Continue davranışını korudu. Mevcut Campaign açılış, diyalog ve Objective PlayMode kontrolü de geçti.
- 1920 × 1080 Game View görüntüleri gerçek maç sonunda alındı. 1280 × 720 ve 2560 × 1440’ta Canvas sınırları ve metin taşması kontrol edildi. Beklenmeyen çalışma zamanı exception sayısı **0**. Çevrimdışı Unity çalıştırmasında mevcut Steam başlatma uyarısı ve Editor lisans bildirimi görüldü.
- HQ imhası doğrulamada güvenli test girdisiyle tetiklendi. Enemy AI ve mücadele dengesi açık geliştirme kalemleridir. Canlı iki bilgisayarlı Steam testi yapılmadı.

[Runtime Victory](../Art/M4_6_BC_Battle_Result/01_Runtime_Victory.png) · [Runtime Defeat](../Art/M4_6_BC_Battle_Result/02_Runtime_Defeat.png) · [Gerçek Game View animasyon kaydı, 8,5 sn](../Art/M4_6_BC_Battle_Result/03_Runtime_Result_Animations.mp4)

## Manuel kabul

1. Main Menu → Campaign → First Voyage yolunu izleyip Objective’den sonra savaşı başlatın. Düşman HQ imhasında sonuç ekranı kendiliğinden açılmalı. Yıldızlar yalnızca bu denemenin kazanımlarını yansıtmalı.
2. Sunum sırasında Space veya Enter’ı basılı tutun. Replay seçildiği halde ekran kapanmamalı. Tuşu bırakıp yeni onayla Replay’i seçin. Versus, Dialogue ve Objective yeniden görünmeli.
3. Başka denemelerde Return to Campaign ve Main Menu seçeneklerini deneyin. Sonraki deneme önceki yıldızları silmemeli. Oyuncu HQ’su kaybedildiğinde Defeat görünümünü, üç boş yıldızı ve gösterilen gerçek maç istatistiklerini kontrol edin.
