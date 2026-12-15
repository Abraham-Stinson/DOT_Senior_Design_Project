# M4.6 — Victory & Defeat Final Acceptance

Kullanıcı M4.6-A görsel tasarımına ve M4.6-B/C birleşik maç sonu akışına manuel kabul verdi. Son manuel testte sorun bildirmedi. Önceki test kayıtları, mevcut uygulama ve Unity prefab referansları incelendi. **M4.6-A–D tamamlandı.** Sıradaki aşama **M4.7 — Campaign_01 Tutorial**.

## Kabul edilen maç sonu akışı

Campaign Victory ve Defeat, ortak `BattleResultOverlay` prefabını gerçek savaş sonu sahnesi üzerinde açar. Ortak tasarım sistemi lacivert karartma, Pirata One başlık, Nunito mücadele ve buton metinleri ve mevcut Campaign yıldızlarını sağlar. Victory başlığı altın sarısı, Defeat başlığı soluk kırmızıdır. Yerleşim 1280 × 720, 1920 × 1080 ve 2560 × 1440 çözünürlüklerinde doğrulandı.

HQ imhası `BattleMatch` tarafından kesinleştirilir. `BattleMatchResult` ve `CampaignMatchMetrics` bölüm, yerel takım, kazanan, toplam aktif süre, oyuncu HQ’sunun kalan ve maksimum sağlığı ile bu denemenin kesin `EarnedChallenges` maskesini taşır. Sonuç ekranı bu kayıttan süreyi `MM:SS`, sağlık oranını `NN% HP` olarak gösterir. Maç kesinleştiğinde aktif süre, ekonomi, hasar ve oynanış girdisi durur, aktif HUD gizlenir. Tamamlanmış savaş Escape ile devam etmez veya Pause Menu açmaz.

| Prefab parametresi | Nihai değer |
| --- | --- |
| HQ imhası sonrası bekleme | 1,00 sn |
| Arka plan karartması | 0,35 sn |
| Sonuç başlığı | 0,30 sn |
| Üç boş yıldızın görünmesi | 0,20 sn |
| Kazanılmış yıldızın açılması | Yıldız başına 0,35 sn, tepe ölçeği 1,15× |
| Mücadele sonuç paneli | 0,25 sn |
| Menü butonları | 0,25 sn |

Sekans ölçeklenmemiş Unity zamanını kullanır. Kazanılan yıldızlar sabit Victory, Speed, Survival sırasıyla açılır. Defeat üç boş yıldızla gösterilir. Sekans bittiğinde Replay seçilir. W/S ve yukarı/aşağı yön tuşlarıyla gezinilir, Space veya Enter ile onay verilir. Basılı kalan tuşlar bırakılana kadar menü işlem almaz ve sahne geçişi tek kez başlatılır.

- **Replay** geçici savaş durumunu sıfırlar ve aynı bölümü Versus → Dialogue → Objective akışıyla yükler. Card Selection atlanır ve mevcut üç başlangıç kartı donatılır.
- **Return to Campaign** doğrudan dünya haritasına ve First Voyage yakınındaki mevcut dönüş noktasına gider. **Main Menu** mevcut ana menüye döner. Sahne geçişleri sonuç görünümünü ve geçici girdi durumunu temizler.

## Mücadele ve oturum ilerlemesi

- **Victory** düşman HQ gemisi imha edilerek kazanılır. **Speed** zaferin en fazla 300 saniye aktif oynanışta, **Survival** zaferin en az %50 HQ sağlığıyla tamamlanmasını ister. Speed ve Survival eşikleri geçici denge değerleridir.
- Speed ve Survival için Victory gerekir. Sonuç ekranındaki yıldızlar bu denemeye aittir. Ödül değerlendirmesi kesin maç sonucunda tek kez yapılır ve yıldız animasyonu ilerlemeye yazmaz.
- İlk zafer bölüm ilerlemesine bir kez katkı verir. Tekrar zaferler önceki yıldızları korur. Defeat ve yarım kalan savaş yeni zafer veya yıldız üretmez. Replay ve menü dönüşleri oturumluk ilerlemeyi saklar. Kalıcı Campaign kaydı açık geliştirme maddesidir.

## Önceki doğrulama ve manuel kabul

| Aşama | Kayıtlı sonuç |
| --- | --- |
| M4.6-A | PlayMode **2/2**. Gerçek First Voyage sahnesi üzerinde Victory ve Defeat görsel önizlemeleri, üç çözünürlük ve yıldız yerleşimi doğrulandı. Beklenmeyen çalışma zamanı hatası **0**. [Görsel tasarım raporu](M4_6_A_Victory_Defeat_Visual_Design.md) |
| M4.6-B/C | EditMode **6/6**, PlayMode **4/4**. Victory ve Defeat, kesin mücadele değerleri, Replay, sahne geçişleri, oturumluk ilerleme ve Competitive_01 beraberliği doğrulandı. Beklenmeyen çalışma zamanı hatası **0**. [Entegrasyon raporu](M4_6_BC_Battle_Result_Animations_Integration.md) |
| Kullanıcı manuel kabulü | **Başarılı.** Görsel tasarım ve birleşik çalışma zamanı akışı kabul edildi. |

Victory ve Defeat koşuları güvenli test girdileriyle tetiklenen gerçek HQ imhasını kullandı. Enemy AI ve bölüm dengesi henüz açık. Competitive_01 yerel PvP beraberliği mevcut sonuç ekranına ve Continue akışına döndü. Canlı iki bilgisayarlı Steam testi yapılmadı. Önceki testler ve manuel kabul kapanış kapsamını karşıladığı için Unity testleri yeniden çalıştırılmadı.

## First Voyage temel arayüz döngüsü

**Main Menu → Campaign World Map → First Voyage → Level Entry Transition → Card Selection Bypass → Versus Introduction → Story Dialogue → Level Objective & Challenges → Active Gameplay → Victory / Defeat → Replay / Return to Campaign / Main Menu**

Aktif oynanışta Gold Indicator, Contextual Action Prompts, Health Indicators, HQ Card Shop Panel, Live Challenge Tracker, Pause Menu ve Confirmation Dialog kabul edilmiş durumda. Campaign_01 harita altyapısı ve temel arayüz döngüsü tamamlandı. Bölümün eğitim, rakip davranışı, kart tasarımı, denge ve kalıcı ilerleme çalışmaları açık. [Gameplay HUD kabulü](M4_4_Final_Acceptance.md) · [Pause Menu kabulü](M4_5_Final_Acceptance.md)

## Açık geliştirmeler

- Campaign_01 Tutorial, Enemy AI, gameplay ve challenge dengesi, kalıcı Campaign progression ve save sistemi, Campaign_02–10 içerikleri.
- Building Card Design, Skirmish ve Multiplayer UI, bu modların nihai sonuç ekranı entegrasyonları, Skirmish Pause entegrasyonu, Multiplayer Pause Menu, Settings ve Credits nihai tasarımları.
- REV-001 Mining Camp doğal temel görünümü, REV-002 normal ve hasarlı arazide bina yerleşim verimliliği ve gerçek iki bilgisayarlı Steam Multiplayer kabulü. [Zorunlu teknik revizyonlar](M3_4_Required_Revisions.md) · [Steam kabulü](PendingMultiplayerAcceptance.md)
- İlk sürüm sonrasında korsan kaptanlarının karakter kimlikleri, konsept tasarımı, artwork ve portreler. Versus gemi temsilleri bu karakterlerle değiştirilecek. Story Dialogue karşılıklı karakterleri ve konuşmacının tarafında açılan bağımsız diyalog kutularını kullanacak. [İlk sürüm sonrası zorunlu revizyonlar](Post_Release_Required_Revisions.md)
