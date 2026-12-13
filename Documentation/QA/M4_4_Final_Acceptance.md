# M4.4 — Gameplay HUD Final Acceptance

13 Aralık 2026. Kullanıcı M4.4-A–F aşamalarının tamamına manuel kabul verdi ve Live Challenge Tracker testinde sorunla karşılaşmadığını bildirdi. Birleşik doğrulama ve kapanış M4.4-G/H kapsamında yürütüldü. Sıradaki aşama **M4.5 — Pause Menu**.

| Aşama | Kabul edilen kapsam | Önceki teknik sonuç |
| --- | --- | --- |
| M4.4-A | Mevcut HUD yerleşimi, etkileşimleri ve görünürlük kuralları incelendi. | HUD analizi |
| M4.4-B | Sol üstte 151 × 62 px lacivert 9-slice Gold Indicator. Mevcut kese, Nunito metin, gerçek bakiye ve dakikalık üretim. Campaign giriş kapısına bağlı görünürlük. | PlayMode 2/2. [Rapor](M4_4_B_Gold_Indicator_Redesign.md) |
| M4.4-C | Lacivert komut satırları, altın keycap ve Nunito. Mevcut sıralama ve dünya konumu, gerçek yükseltme maliyeti ve Hold to Sell şeridi. | PlayMode 3/3. [Rapor](M4_4_C_Contextual_Action_Prompts_Redesign.md) |
| M4.4-D | Lacivert çerçeve, yeşil segment ve Nunito ExtraBold. Altı segmentli hesap, dünya ölçüleri, hasar ve yükseltme güncellemeleri, imha temizliği. | PlayMode 3/3. [Rapor](M4_4_D_Health_Bar_Redesign.md) |
| M4.4-E | Gemiye bağlı 382 × 134 px lacivert 9-slice HQ Card Shop. Nunito bina başlığı, BUY/LEAVE, mevcut beş slot ve kart görselleri. | PlayMode 3/3. [Rapor](M4_4_E_HQ_Card_Shop_Panel_Redesign.md) |
| M4.4-F | Campaign’e özel sağ üst Challenges paneli. Speed gerçek maç süresini, Survival oyuncu HQ sağlığını kullanır. Yıldızlar kesin maç sonucunu izler. Pause uyumludur, Replay canlı değerleri sıfırlar ve oturumluk kazanımlar korunur. | EditMode 6/6, PlayMode 2/2. [Rapor](M4_4_F_Live_Challenge_Tracker.md) |

Ortak stil mevcut Main Menu lacivert panelini, Campaign yıldızlarını, Pirata One başlığı ve Nunito metinleri kullanır. **Live Challenge Tracker**, M4.4’te eklenen tek kalıcı gameplay HUD bileşenidir.

Kod farkı ve kabul raporları üzerinden mevcut kamera kadrajı ve HUD konumları, placement node, Territory Indicator, Trajectory Indicator, Interaction Highlight, carry ve placement görselleri, docking, satın alma, ekonomi, bina maliyetleri, sağlık ve hasar, klavye, Campaign başlangıç kilidi ve networking kuralları kontrol edildi. HUD, mevcut verileri sunar. Ortak oynanış kuralları korunur.

## Doğrulama ve mücadele koşulları

Tablodaki sonuçlar önceki M4.4 görevlerinin kayıtlarıdır. Competitive_01 yerel PvP kayıtları iki takımın ekonomi ve sağlık göstergelerini, bağlamsal komutları, bağımsız HQ mağazalarını ve Challenge Tracker’ın gizli olduğunu kapsar. Canlı Steam Multiplayer testi gerçekleştirilmedi. Gerçek iki bilgisayarlı kabul açıktır. [Steam kabul listesi](PendingMultiplayerAcceptance.md)

**M4.4-G/H kapanış koşusu, Unity 6000.3.26f1 PlayMode 1/1.** Main Menu → First Voyage üzerinden Battle Introduction, normal Story Dialogue ilerleyişi ve Objective onayı kontrol edildi. Gameplay başladığında Gold Indicator ve Live Challenge Tracker açıldı. HQ yaklaşmasında DOCK, yanaşma sonrasında sağlık göstergesi ve beş slotlu mağaza birlikte doğrulandı. Mağazadan çıkış, Pause/Resume, maç sonucu ve Replay de aynı koşuda kontrol edildi. Beklenmeyen çalışma zamanı hatası görülmedi. Tam paket, Windows build ve yeni görsel kayıt bu kapanışın kapsamı dışındaydı.

First Voyage’da Victory rakip HQ’yu yok ederek kazanmayı, Speed en fazla **300 saniye** aktif maç süresinde kazanmayı, Survival ise en az **%50** HQ sağlığıyla kazanmayı gerektirir. Speed ve Survival değerleri geçicidir ve Enemy AI ile Campaign_01 dengesi tamamlandığında yeniden değerlendirilecektir.

## Açık geliştirmeler

- M4.5 Pause Menu, Victory & Defeat UI, Skirmish UI, Multiplayer UI ve Settings ile Credits nihai tasarımları.
- Campaign_01 Tutorial, Enemy AI, gameplay ve challenge dengesi, kalıcı Campaign progression ve save sistemi, Campaign_02–10 içerikleri.
- REV-001 Mining Camp doğal temel görünümü, REV-002 normal ve hasarlı arazide bina yerleşim verimliliği, gerçek iki bilgisayarlı Steam kabulü. [Zorunlu teknik revizyonlar](M3_4_Required_Revisions.md)
- İlk sürüm sonrasında korsan kaptanı kimlikleri, karakter konseptleri, artwork ve portreler, Versus gemi temsillerinin karakterlerle değiştirilmesi ve Story Dialogue’da karşılıklı karakterlerle konuşmacının tarafında ayrı diyalog kutusu. [İlk sürüm sonrası revizyonlar](Post_Release_Required_Revisions.md)

**Building Card Design** ayrı bir geliştirme maddesidir. M4.4, HQ mağazasının dış panelini ve komutlarını güncelledi. Mevcut kart görselleri, çerçeveleri ve durumları geçici kullanımdadır. Sonraki kart çalışması ortak şablonu, bina artwork’ünü, arka plan ve çerçeveyi, tipografiyi, maliyeti, seçili ve pasif durumları, yetersiz altını, boş slotları ve mevcut animasyonlarla uyumluluğu kapsar.
