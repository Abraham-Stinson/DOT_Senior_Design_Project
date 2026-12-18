# M4.7 — Campaign_01 Tutorial nihai kabulü

Kullanıcı, First Voyage tutorial’ının manuel kabul testini tamamladı ve sorun bildirmedi. M4.7-A–D kabul edildi. E/F birleşik doğrulama ve kapanış kapsamında mevcut uygulama ve önceki test kayıtları incelendi. M4.7-A–F tamamlandı. Güncel geliştirme sırası yol haritasında kayıtlıdır. [Yol haritası](../Development_Roadmap.md)

## First Voyage akışı

Main Menu → Campaign World Map → First Voyage → Level Entry Transition → Card Selection Bypass → Versus Introduction → Story Dialogue → Level Objective & Challenges → Tutorial veya Skip Tutorial → Free Combat → Victory / Defeat → Replay / Return to Campaign / Main Menu.

First Voyage’un temel arayüzü ve tutorial akışı tamamlandı. Bölümün Enemy AI, nihai oynanış dengesi, Building Card Design ve kalıcı ilerleme çalışmaları açık. [M4.6 arayüz kabulü](M4_6_Final_Acceptance.md)

## Eğitim adımları

| Aşama | İlerleme koşulu |
| --- | --- |
| T01 — Movement | Yerel pilotun kontrol girdisiyle gerçekten hareket etmesi. |
| T02 — HQ Docking | Yerel pilotun kendi HQ’suna yanaşıp dükkânı açması. |
| T03 — Purchase Territory Balloon | Gerçek satın alma ile Territory Balloon’un taşınmaya başlaması. |
| T04.1 — First Territory Expansion | İlk balonun geçerli düğümde kurulup alanı genişletmesi. |
| T04.2 — Purchase Second Territory Balloon | Cevhere erişim gerekliyse ikinci balonun satın alınması. |
| T04.3 — Expand Towards Gold Deposit | Cevher yatağının oyuncunun kapsamasına girip geçerli Mining Camp yerleşimine açılması. |
| T05 — Purchase Mining Camp | Mining Camp kartının satın alınması. |
| T06 — Mining Camp Placement | Kampın geçerli cevher yatağına bağlanarak tamamlanması. |
| T07 — Gold Production | Çalışır Mining Camp’in gerçek altın ödemesi yapması. |
| T08 — Purchase Cannon Tower | Cannon Tower kartının satın alınması. |
| T09 — Cannon Tower Placement | Topun geçerli destekli konuma kurulup tamamlanması. |
| T10 — Cannon Docking | Yerel pilotun kullanıma hazır topa bağlanması. |
| T11 — Aiming | Oyuncu girdisiyle gerçek top açısının değişmesi. |
| T12 — Firing | Başarılı atışla gerçek merminin üretilmesi. |
| T13 — Tutorial Complete | Tamamlanma bildiriminin gösterilmesi ve oturum kaydının yazılması. |
| T14 — Free Combat | Aynı sahnede Speed ölçümü ve AI aktivasyon izniyle serbest savaşa geçilmesi. |

Doğrulanmış rota, ilk balon için **(−7, −2)**, ikinci balon için **(−5, −1)** düğümünü kullanır. İki Territory Balloon, bir Mining Camp ve bir Cannon Tower toplam **100 G** tutar. T04.3, balon sayısı yerine cevherin yerleşime uygunluğunu değerlendirir. Eğitimde mevcut bina fiyatları, yerleşim kuralları ve altın üretimi geçerlidir. Oyuncu binaları normal satın alma ve inşayla edinir. [Rota ve tasarım kaydı](../Design/M4_7_A_Campaign_Tutorial_Design.md)

## Durum makinesi, arayüz ve toparlanma

`CampaignTutorialRun` aşama geçişlerini yönetir. `CampaignTutorialSession`, ortak `TutorialHUD` üzerinden İngilizce talimatları, gerçek kontrol tuşlarının keycap’lerini, dünya hedef okunu, HQ kart vurgusunu ve geçerli yerleşim düğümünü sunar. Hedefler etkin sahne, oyuncu takımı ve güncel yerleşim durumuna göre seçilir. Uygunluğunu kaybeden vurgu temizlenir.

İlerleme, gerçekleşen hareketi, top açısı değişimini ve atışı gameplay olaylarından okur. HQ’ya bağlanma, satın alma, inşa ve yerleşim ilgili sistemlerin gerçek durumundan doğrulanır. Maden adımı kampın başarılı ödeme yapmasını bekler. Yanlış satın alma, iptal, geçersiz genişleme ve yapı kaybında gerekli koşullar yeniden değerlendirilir. Territory Balloon mevcut satış kurallarıyla satılamaz. Balon kaybı imha, Mining Camp kaybı gerçek Hold to Sell satışı ile doğrulandı. [Olay bağlantıları ve toparlanma](M4_7_CD_Tutorial_State_Machine_Gameplay_Integration.md)

İlk oynayışta tutorial zorunlu başlar. Tamamlanan eğitim sonraki oynayışlarda **Play Tutorial** ile baştan başlatılabilir veya **Skip Tutorial** ile atlanabilir. `CampaignPreviewProgress` eğitim kaydını oturum boyunca korur. Bu kayıt Campaign zaferi veya yıldız vermez. Pause, adım ilerlemesini ve tamamlanma süresini durdurur. Resume aynı adıma döner. Restart ve Replay deneme durumunu temizler ve oturum kaydını kullanır. Dünya haritasına, ana menüye veya maç sonucuna geçişte eğitim görünümü ve abonelikler temizlenir. Kalıcı eğitim kaydı M4.15 kapsamındadır.

## Speed ve Enemy AI

Speed tutorial boyunca beklemededir. Ölçüm Free Combat’ta sıfırdan, Skip Tutorial seçilirse ilk aktif oynanış anında başlar. Pause süresi ölçüme katılmaz. Genel aktif oynanış süresi ayrı korunur. Live Challenge Tracker, challenge evaluator ve Battle Result aynı Speed verisini kullanır. Maç ölçüm başlamadan biterse sonuç satırında **Not started** gösterilir ve Speed yıldızı verilmez. Speed sınırı **300 saniye**, Survival eşiği **%50**. Eğitim sırasında biriken altının Speed ve serbest savaş dengesine etkisi M4.14’da değerlendirilecek.

`BattleMatch.EnemyAiAllowed`, Battle Introduction ve tutorial boyunca kapalıdır. Free Combat başladığında veya Skip Tutorial ile aktif oynanışa girildiğinde açılır. Pause sırasında kapanır ve serbest savaşa dönüldüğünde yeniden açılır. Maç sonucu belirlenirken ve sonuç ekranında kapalıdır. Bu sözleşme M4.13 için hazır. Enemy AI karar ve oynanış davranışları henüz geliştirilmedi.

## Kabul kanıtı

| Aşama | Önceki doğrulama |
| --- | --- |
| M4.7-B | Odaklı PlayMode **1/1**. 1280 × 720, 1920 × 1080 ve 2560 × 1440 görsel kontrolü. Beklenmeyen çalışma zamanı hatası **0**. [Görsel rapor](M4_7_B_Tutorial_UI_Design.md) |
| M4.7-C/D | EditMode **9/9**, odaklı PlayMode **3/3**, beklenmeyen çalışma zamanı hatası **0**. Gerçek First Voyage’da iki balon, satın alma, yerleştirme, maden ödemesi, topa bağlanma, nişan, başarılı mermi üretimi ve T14 doğrulandı. [Entegrasyon raporu ve görüntüler](M4_7_CD_Tutorial_State_Machine_Gameplay_Integration.md) |
| M4.7-E/F | Kullanıcı manuel kabulü **başarılı**. Önceki teknik doğrulamalar kapanış kapsamını karşıladı. Testler yeniden çalıştırılmadı. |

Önceki test düzeneği yerleşim düğümleri yakınında kontrollü konumlandırma kullandı. Hareket, satın alma, inşa, altın ödemesi, docking ve atış gerçek oyun işlemleriyle doğrulandı. [Test senaryoları](../../Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.TutorialRuntime.cs)

## Açık işler

- **Gameplay ve Campaign** — M4.13 Enemy AI, M4.14 Gameplay & Challenge Balancing, tutorial ekonomisinin etkisi, M4.15 Campaign Progression & Save System, tutorial tamamlanmasının kalıcı kaydı ve Campaign_02–10 içerikleri.
- **UI** — Building Card Design, Skirmish UI, Multiplayer UI, Settings ve Credits nihai tasarımları.
- **Zorunlu teknik revizyonlar** — REV-001 Mining Camp doğal temel görünümü, REV-002 normal ve hasarlı arazide bina yerleşim verimliliği, gerçek iki bilgisayarlı Steam Multiplayer kabulü, Multiplayer Pause Menu, Skirmish ve Multiplayer nihai sonuç ekranları. [Revizyonlar](M3_4_Required_Revisions.md) · [Steam kabul kaydı](PendingMultiplayerAcceptance.md)
- **İlk sürüm sonrası görsel revizyonlar** — Korsan kaptanlarının kimlikleri, karakter konseptleri, artwork ve portreler, gerçek karakterlerle Versus ve karşılıklı karakterlere özel diyalog kutularıyla Story Dialogue. [Görsel revizyon kapsamı](Post_Release_Required_Revisions.md)
