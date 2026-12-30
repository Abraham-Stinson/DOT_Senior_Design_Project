# Geliştirme yol haritası

**M4.8 — Skirmish UI tamamlandı.** Local PvP ve Battle vs AI menü ve gameplay arayüz döngüleri kapatıldı. M4.8-F kullanıcı manuel kabulü geçti. Battle Preparation geçici kabul aldı. Nihai görsel ve etkileşim kabulü ilk sürüm öncesi zorunlu **REV-005** kapsamında açık. **M4.10 — Settings UI & Persistence tamamlandı ve manuel kabulü geçti.** M4.9 Multiplayer UI ilk sürüm sonrasına ertelendi. M4.11 Credits UI ve Quit Game penceresi tamamlandı ve manuel kabul edildi. **M4.13-A ve M4.13-B** kullanıcı tarafından kabul edildi. **M4.13 — Enemy AI teknik olarak tamamlandı.** Campaign ve Battle vs AI doğrulandı. Kullanıcı oynanış ve M4.14 balans kabulü açık. Typography R1 için Grenze ExtraBold görsel olarak kabul edildi. Proje genelindeki entegrasyon kullanıcı tarafından manuel kabul edildi. [M4.13-A uygulama planı](Design/M4_13_A_AI_Implementation_Plan.md) · [M4.10 kapanış raporu](QA/M4_10_D_Settings_Final_Acceptance.md) · [M4.8 kapanış raporu](QA/M4_8_G_Skirmish_Final_Acceptance.md) · [M4.12 kapanış kaydı](QA/M4_12_F_Final_Acceptance.md) · [REV-003 kapanış kaydı](QA/REV_003_Final_Acceptance.md) · [M4.7 kapanış kaydı](QA/M4_7_Final_Acceptance.md) · [M4.6 kapanış kaydı](QA/M4_6_Final_Acceptance.md)

| Sıra | Aşama | Durum ve kapsam |
|---|---|---|
| 1 | Campaign_01 Final Acceptance | **Tamamlandı.** Harita altyapısı görsel ve teknik kabulü geçti. [Kabul kaydı](QA/M3_5_C_Campaign_01_Final_Acceptance.md) |
| 2 | Main Menu UI Design | **Tamamlandı.** [M4.1 entegrasyon kaydı](QA/M4_1_B_MainMenu_UI_Integration.md) |
| 3 | Competitive_01 | Harita üretimi ve Unity entegrasyonu tamamlandı. [Entegrasyon kaydı](QA/M3_5_F2_Competitive_01_Integration.md) |
| 4 | Campaign Level Selection Menu | **Tamamlandı.** Kullanıcı nihai manuel kabulü verdi. [M4.2 kabul kaydı](QA/M4_2_F_Campaign_Final_Acceptance.md) |
| 5 | M4.3-A / R1 — Versus Introduction UI ve Cinematic Letterbox | Görsel tasarım, yeniden kullanılabilir prefab ve Campaign_01 entegrasyonu manuel kabulü geçti. |
| 6 | M4.3-B — Story Dialogue UI | Campaign_01 letterbox diyaloğu ve klavye etkileşimleri manuel kabulü geçti. |
| 7 | M4.3-C — Level Objective & Challenges UI | Bölüm hedefi, maç öncesi onay ve mücadele takibi manuel kabulü geçti. |
| 8 | M4.3-D — Battle Introduction Integration & Animations | Campaign_01 giriş ekranları ve animasyonları kabul edilen akışta çalışıyor. |
| 9 | M4.3-E — Card Selection Bypass & Gameplay Start Control | Campaign_01’de mevcut üç kart otomatik donatılıyor. Objective onayından sonra maç başlıyor. |
| 10 | M4.3-F — Final Acceptance | Campaign Battle Introduction manuel kabulü geçti. |
| 11 | M4.4-A — Existing Gameplay HUD Analysis | **Tamamlandı.** Mevcut yerleşim, etkileşim ve görünürlük kuralları incelendi. |
| 12 | M4.4-B — Gold Indicator Redesign | **Tamamlandı.** Manuel kabul verildi. [Teknik rapor](QA/M4_4_B_Gold_Indicator_Redesign.md) |
| 13 | M4.4-C — Contextual Action Prompts Redesign | **Tamamlandı.** Manuel kabul verildi. [Teknik rapor](QA/M4_4_C_Contextual_Action_Prompts_Redesign.md) |
| 14 | M4.4-D — Health Bar Redesign | **Tamamlandı.** Manuel kabul verildi. [Teknik rapor](QA/M4_4_D_Health_Bar_Redesign.md) |
| 15 | M4.4-E — HQ Card Shop Panel Redesign | **Tamamlandı.** Manuel kabul verildi. [Teknik rapor](QA/M4_4_E_HQ_Card_Shop_Panel_Redesign.md) |
| 16 | M4.4-F — Live Challenge Tracker | **Tamamlandı.** Manuel kabul verildi. [Teknik rapor](QA/M4_4_F_Live_Challenge_Tracker.md) |
| 17 | M4.4-G — Integrated HUD Validation | **Tamamlandı.** First Voyage’da birleşik HUD doğrulandı. [Kapanış kaydı](QA/M4_4_Final_Acceptance.md) |
| 18 | M4.4-H — Final Acceptance | **Tamamlandı.** Gameplay HUD manuel kabulü kaydedildi. |
| 19 | M4.5-A — Pause Menu Visual Design | **Tamamlandı.** Kullanıcı görsel kabulü verdi. [Teknik rapor](QA/M4_5_A_Pause_Menu_Visual_Design.md) |
| 20 | M4.5-B — Keyboard Navigation & Gameplay Integration | **Tamamlandı.** Campaign Pause, Resume ve Settings manuel kabulü geçti. [Ortak teknik rapor](QA/M4_5_BC_Pause_Menu_Integration_Confirmation.md) |
| 21 | M4.5-C — Confirmation Dialog | **Tamamlandı.** Restart, Return to Campaign ve Main Menu onayları manuel kabulü geçti. |
| 22 | M4.5-D — Integrated Validation & Manual Acceptance | **Tamamlandı.** Mevcut birleşik PlayMode kanıtları ve kullanıcı kabulü incelendi. |
| 23 | M4.5-E — Final Acceptance & Milestone Closure | **Tamamlandı.** [Kapanış raporu](QA/M4_5_Final_Acceptance.md) |
| 24 | M4.6-A — Victory & Defeat Visual Design | **Tamamlandı.** Ortak sonuç prefabı kullanıcı görsel kabulünü geçti. [Teknik rapor](QA/M4_6_A_Victory_Defeat_Visual_Design.md) |
| 25 | M4.6-B/C — Battle Result Animations & Runtime Integration | **Tamamlandı.** Birleşik sonuç sunumu, maç entegrasyonu ve menü geçişleri manuel kabulü geçti. [Teknik rapor](QA/M4_6_BC_Battle_Result_Animations_Integration.md) |
| 26 | M4.6-D — Final Validation, Manual Acceptance & Milestone Closure | **Tamamlandı.** Mevcut test kanıtları ve kullanıcı kabulüyle M4.6 kapatıldı. [Kapanış raporu](QA/M4_6_Final_Acceptance.md) |
| 27 | M4.7-A — Tutorial Game Design & Technical Planning | **Kullanıcı kabulü tamamlandı.** İki balonlu rota ve üç T04 alt adımı kaydedildi. [Tasarım](Design/M4_7_A_Campaign_Tutorial_Design.md) |
| 28 | M4.7-B — Tutorial UI Design | **Kullanıcı görsel kabulü tamamlandı.** [Teknik rapor](QA/M4_7_B_Tutorial_UI_Design.md) |
| 29–30 | M4.7-C/D — Tutorial State Machine & Gameplay Integration | **Tamamlandı.** Adım akışı, gerçek oynanış olayları, tekrar/atlama, Speed ve AI aktivasyon bağlantısı manuel kabulü geçti. [Teknik rapor](QA/M4_7_CD_Tutorial_State_Machine_Gameplay_Integration.md) |
| 31 | M4.7-E — Integrated Validation & Manual Acceptance | **Tamamlandı.** Önceki teknik doğrulamalar ve başarılı kullanıcı manuel kabulü kaydedildi. |
| 32 | M4.7-F — Milestone Closure | **Tamamlandı.** M4.7 kapanışı E/F kapsamında kaydedildi. [Kapanış raporu](QA/M4_7_Final_Acceptance.md) |
| 33 | REV-003 — Campaign Control Improvement | **Tamamlandı.** Uçuş ve bağlamsal kontrol eşdeğerliği, R1 ile birlikte manuel kabulü geçti. [Kapanış raporu](QA/REV_003_Final_Acceptance.md) |
| 34 | REV-003-R1 — Full Campaign Directional Input Parity | **Tamamlandı.** İlk kabulde bulunan bağlamsal eksikler giderildi ve REV-003 kapsamında kapatıldı. [Teknik rapor](QA/REV_003_R1_Full_Campaign_Directional_Input_Parity.md) |
| 35 | REV-004-A — Typography Font Comparison | Typography R1 karşılaştırması tamamlandı. Kullanıcı Grenze ExtraBold’u kabul etti. |
| 36 | REV-004-B — Global Typography Replacement | Grenze ExtraBold başlık entegrasyonu tamamlandı ve manuel kabul edildi. Nunito gövde metinlerinde korunuyor. |
| 37 | REV-004-C — Final Validation & Acceptance | Typography R1 entegrasyonu manuel kabul edildi. |
| 38 | M4.8-A/B — Skirmish UI | **Tamamlandı.** Battle Type Selection, Map Selection ve Random Map kullanıcı manuel kabulü geçti. |
| 39 | M4.12 — Building Card Design | **Tamamlandı.** Envanter, ortak PSD, artwork, kart durumları ve canlı HQ entegrasyonu kabul edildi. [Kapanış raporu](QA/M4_12_F_Final_Acceptance.md) |
| 40 | M4.8-C–G — Skirmish UI | **M4.8 tamamlandı.** M4.8-C geçici kabulle kapatıldı. M4.8-D–F kullanıcı manuel kabulü geçti. Battle Preparation nihai görsel kabulü REV-005 kapsamında açık. [Kapanış raporu](QA/M4_8_G_Skirmish_Final_Acceptance.md) |
| 41 | M4.9 — Multiplayer UI Design | **İlk sürüm sonrasına ertelendi.** Ana menüde Multiplayer pasif ve Coming Soon etiketiyle görünür. Lobby, Multiplayer Pause, sonuç ekranı ve iki bilgisayarlı Steam kabulü ilk sürüm sonrasına açık. |
| 42 | M4.10 — Settings UI & Persistence | **Tamamlandı.** M4.10-A görsel kabulü ile M4.10-B ve C manuel kabulleri kaydedildi. M4.10-D kapanışı tamamlandı. Music ve SFX işitsel kabulü ses assetleri üretimine bağlı açık QA maddesi. [Kapanış raporu](QA/M4_10_D_Settings_Final_Acceptance.md) |
| 43 | M4.11 — Credits UI | **Tamamlandı ve manuel kabul edildi.** Credits UI ve Quit Game UI ilk sürüm kapsamında tamamlandı. |
| 44 | M4.13 — Enemy AI | **M4.13-A/B kullanıcı kabulü verildi.** **M4.13-C–K teknik olarak tamamlandı.** Kullanıcı oynanış ve balans kabulü açık. [Teknik rapor](QA/M4_13_Enemy_AI_Implementation_And_QA.md) · [Mimari](Design/M4_13_A_Enemy_AI_Architecture.md) · [API envanteri](Design/M4_13_A_Gameplay_Action_API_Audit.md) · [Davranış ve zorluk](Design/M4_13_A_AI_Behavior_Difficulty.md) · [Uygulama planı](Design/M4_13_A_AI_Implementation_Plan.md) |
| 44A | M4.14-A — UI Visual Identity & Typography Polish | **Arşiv referansı.** VIS-001 ve VIS-002 deneyleri ve ilk UI prototipi reddedildi. M4.14-A-R1 önizlemeleri sonraki Battle Preparation ve ortak UI değerlendirmelerinde kullanılabilir. [Stil ve önizlemeler](Design/M4_14_A_UI_Visual_Identity.md) |
| 45 | M4.14 — Gameplay Balance | **İlk sürüm sırasının 7. adımında.** Campaign_01 ekonomisi, eğitim sırasında biriken altının Speed ve serbest savaş üzerindeki etkisi, savaş dengesi ve geçici challenge eşikleri. |
| 46 | M4.15 — Campaign Progression & Save System | Campaign_01–02 bölüm ve yıldız kayıtları ilk sürüm akışında kullanılıyor. Tutorial tamamlama kaydının kalıcılaştırılması ve sonraki bölümlerin ilerleme entegrasyonu açık. |
| 47 | İlk oynanabilir sürüm | Nihai QA ve Windows build. |

### 23–31 Aralık onaylı geliştirme planı

| Tarih | Kapsam |
| --- | --- |
| 23 Aralık | **Manuel kabul verildi. GF-001 ve VFX-001 ilk teslim kapsamında tamamlandı.** [Campaign_01 final kaydı](Art/VFX_001_First_Release/08_Campaign_01_Game_Feel_Final.mp4) · [Campaign_02 onaylı harita şeması ve ödül akışı](Design/Campaign_02_Level_Design.md) |
| 24 Aralık | **Tamamlandı ve manuel kabul edildi.** Campaign_02 — Broken Passage (Kırık Geçit) bölüm tasarımı, Terrain R1 artwork’ü, Unity entegrasyonu ve oynanışı kabul edildi. Campaign_01 zaferiyle bölüm erişimi, VS → Dialogue → Objectives akışı, R1 bilgi paneli, REV-002 ve BUG-006 kapatıldı. [Bölüm tasarımı](Design/Campaign_02_Level_Design.md) · [Entegrasyon ve yerleşim doğrulaması](QA/REV_002_Campaign_02_Integration.md) |
| 25 Aralık | **Tamamlandı ve manuel kabul edildi.** Campaign_03 — Stormbreaker bölüm tasarımı ve gameplay referansı, Photoshop Terrain R1 üretimi ve görsel kabulü, Unity terrain ve Campaign entegrasyonu tamamlandı. Kullanıcı haritayı, yerleşimi, Campaign akışını ve AI davranışını manuel oynanışta kabul etti. Otomatik AI rota planlama bulgusu manuel testte tekrar görülmedi ve genel QA için açık. [Teknik QA ve Game View kanıtları](QA/Campaign_03_Terrain_R1_Unity_Integration.md) |
| 26 Aralık | Card Selection revizyonu ertelendi. Gameplay UI Polish değişiklikleri kullanıcı tarafından geri alındı. |
| 27 Aralık | **Manuel kabul edildi.** Credits UI ve Quit Game UI tamamlandı. Multiplayer’ı ilk sürüm sonrasına erteleme işlemi tamamlandı. [Game View görüntüleri](Art/Dec27_Remaining_UI) |
| 28 Aralık | **Typography R1 ve UI Polish R2 tamamlandı ve manuel kabul edildi.** R2 ortak yıldızları, hedef oklarını ve tutorial mağaza kartı yönlendirmesini kapsıyor. UI Outline Cleanup manuel kabul bekliyor. Oyun logosu ve kalan buton hizalamaları ertelendi. [R2 Game View kanıtları](Art/UI_Polish_R2) |
| 29 Aralık | **Story Bible V1.0 — The Stolen Crown**, **Campaign Dialogue V1.0** (32 İngilizce replik) ve **Campaign Narrative Integration V1.0** tamamlandı ve manuel kabul edildi. [Game View kanıtları](Art/Campaign_Narrative_V1) |
| 30 Aralık | **Opening Cinematic — Map-Based Concept V2.0**, **Storyboard V2.0**, **Unity Integration V2.0**, **V2.1 Polish** ve **Red Fleet Waterline Hotfix** tamamlandı ve manuel kabul edildi. [V2.0 arşiv kaydı](Art/Campaign_Opening_V2) · [V2.1 Game View kaydı, Replay Intro ve su hattı görüntüleri](Art/Campaign_Opening_V2_1) |
| 31 Aralık | **Tamamlandı.** Final QA-03 ve Windows Player QA kapatıldı. Kullanıcı v0.1.0 Windows x64 Offline Release için manuel kabul verdi. İlk sürüm teslim edildi ve ilk geliştirme dönemi kapatıldı. |

**28 Aralık kapanışı.** Açılış sinematiği mevcut oyun assetleriyle Unity’de gerçek zamanlı çalışan, toplam 38 saniyelik beş sahneden oluşur. İlk Campaign girişinde otomatik oynar. Tamamlama veya atlama ilk izlenme durumunu kalıcı olarak kaydeder. Campaign menüsünden Replay Intro ile yeniden izlenebilir. ESC 1,5 saniye basılı tutulduğunda sinematik atlanır. Gemi katmanları ve su temas çizgileri korunur. Son sahnede Blue Fleet gemisi mevcut Campaign rotasını izler ve hareket yönüne döner.

Önceki odaklı Unity doğrulamalarında derleme, üç bölümün diyalog sırası, Campaign_01 tutorial/skip, kontrollü HQ sonuçlarıyla Campaign_02 ilk zafer ödülü ve tekrar zafer, Campaign_03 zafer finali ve yenilgi akışı kontrol edildi. Açılışta ilk oynatma, Unity Editor yeniden başlatıldığında kaydın korunması, Replay Intro, ESC ilerlemesi ve sıfırlama, 1920×1080 ve 1280×720 Game View kontrolleri doğrulandı. Su hattı düzeltmesi The Crimson Raid ve The Royal Mission sahnelerinde sallanma boyunca ve 1920×1080 Game View’da doğrulandı. Kapanışta testler tekrarlanmadı.

**İlk sürüm sonrası:** Kapsamlı Art & UI Overhaul, Character Concept R1 değerlendirmesi, nihai karakter tasarımları ve portreler, Motion Storybook, oyun logosu ve Main Menu arka planı revizyonu. Card Selection UI ve kalan buton hizalamaları ertelenmiş durumda.

İlk teslimde üç Campaign seviyesi yer alacak. Bu teslim için kalan UI kapsamı Credits ve Quit Game ile sınırlı. Mevcut 2D kimlik ve özgün artwork korunacak. **Kritik bina yanma VFX’i açık bir revizyon olarak ertelendi.** SFX, müzik ve kapsamlı UI revizyonu ertelendi. Mevcut Steam ve FishNet altyapısı korundu. İki bilgisayarlı Steam kabul testi ilk sürüm sonrası planında açık.

27 Aralık doğrulama kaydı: Unity derlemesi başarılı, odaklı PlayMode 3/3. Game View yerleşimi 1920×1080 ve 1280×720 çözünürlüklerinde kontrol edildi. QUIT ile Unity Play Mode’dan çıkış doğrulandı.

**Final QA-01 koşusu tamamlandı.** Odaklı kapsamda 40 kontrolün 31’i geçti, 9’u başarısız oldu. Başarısızlıklardan yedisi test beklentisi veya prefab yolu ile ilgili. Credits rol metni ve Stormbreaker finalindeki ilk onay girdisi QA-03 için açık. Güncel Windows Player yeniden başlatma, ekran modu ve QUIT kontrolleri Final Windows QA’ya bırakıldı. [Final QA-01 raporu](QA/Final_QA_01.md)

**Final QA-02 koşusu tamamlandı.** 78 kontrolde 76 PASS ve 2 FAIL. İki eski test beklentisi izole kopyadaki odaklı teyitte 2/2 geçti. Yeni oyuncu hatası doğrulanmadı. Stormbreaker Red AI rota hatası bu örneklemede tekrarlanmadı ve açık kaydı korundu. QA-01 bulguları ve iki test beklentisi QA-03’e aktarıldı. [Final QA-02 raporu](QA/Final_QA_02.md)

**Final QA-03 tamamlandı.** Credits rolü kullanıcı kararıyla korundu. Dialogue komutları alt panelde hizalandı ve Stormbreaker finali yeni Enter veya Space girdisiyle ilerliyor. Sekiz test kaydı güncellendi. EditMode 3/3 ve PlayMode 9/9 sonuçları korunur. Son hizalama ve çevrimdışı profil kontrolleri ayrıca geçti. [Final QA-03 raporu](QA/Final_QA_03.md)

**Windows Player QA ve v0.1.0 manuel kabulü tamamlandı.** İzole Windows QA Player’da sinematik ve ayarlar yeniden başlatmada korundu, Campaign_01–03 ve Competitive_01 açıldı, Quit uygulamayı kapattı. Kullanıcının dağıtım paketine verdiği manuel kabul ayrı olarak kaydedildi. İlk çevrimdışı Windows x64 sürümü teslim edildi ve doğrulanmış ZIP kalıcı arşive alındı. Kapanışta yeni build veya test koşusu yapılmadı. [Final Windows QA ve arşiv kaydı](QA/Final_Windows_QA.md)

**Sonraki geliştirme dönemi.** Multiplayer ve Campaign_04–10 sonraki döneme bırakıldı. Burst AOT derleyicisinin LLVM modül doğrulama hatası teknik borç olarak açık. Burst AOT yalnızca v0.1.0 Release ve izole QA build süreçlerinde kapatıldı. İki bilgisayarlı Steam kabulü, fiziksel gamepad kabulü, Stormbreaker Red AI rota bulgusu, Campaign Replay zaman aşımı ve BUG-004 geçici görsel kabulü açık kalır. Önceki ertelenmiş revizyonlar ve QA kayıtları korunur.

Önceki UI prototipleri arşiv referansıdır. Mevcut REV ve QA kayıtları kendi durumlarını korur. [Campaign_01 darbe karşılaştırması](Art/GF_001_Terrain_Destruction/01_Campaign_Impact_Comparison.png) · [GF-001 Game View kapanış kaydı](Art/GF_001_Terrain_Destruction/02_Campaign_Game_Feel_Validation.mp4)

### M4.13 — Enemy AI alt aşamaları

| Aşama | Kapsam |
| --- | --- |
| M4.13-A — Architecture & Technical Design | Gameplay incelemesi, teknik tasarım ve bağımlılıklar. **Kullanıcı tasarım kabulü verildi.** |
| M4.13-B — AI Pilot Navigation & Gameplay Action Layer | **Kullanıcı kabulü verildi.** Fiziksel motor, kontrollü pilot görevleri, ortak gameplay eylemleri ve maç yaşam döngüsü. [Teknik rapor](QA/M4_13_B_AI_Pilot_Navigation_Action_Layer.md) |
| M4.13-C — Economy & Resource Management | Gerçek loadout, satın alma, taşıma bütçesi ve iade. |
| M4.13-D — Territory Expansion & Building Placement | Güncel düğüm sorgusu, yakalama doğrulaması ve legal inşa. |
| M4.13-E — Cannon Aiming & Combat | Fizikle uyumlu tahmin, gerçek nişan ve ateş. |
| M4.13-F — Defense & Upgrade Management | Shield kurma ve etkinleştirme, mevcut upgrade. Otomatik satış kapsam dışında. |
| M4.13-G — Strategic Decision Making & Terrain Adaptation | Utility kararları, öncelikler ve dünya revizyonunda toparlanma. |
| M4.13-H — Difficulty Profiles | Easy, Normal, Hard parametreleri ve karşılaştırmalı doğrulama. |
| M4.13-I — Campaign_01 Integration | Tutorial ve Free Combat geçişi, ilk bölüm temposu. |
| M4.13-J — Battle vs AI Integration | Seçilen harita, difficulty ve gerçek loadout ile maç akışı. |
| M4.13-K — QA & Final Acceptance | **Teknik doğrulama tamamlandı.** Gerçek Campaign ve Skirmish sonuçları, üç zorluk, savunma, upgrade ve yaşam döngüsü doğrulandı. Kullanıcı oynanış ve balans kabulü açık. |

### M4.12 — Building Card Design uygulama sırası

| Aşama | Kapsam |
| --- | --- |
| M4.12-A — Building & Card Inventory | İnceleme ve teknik teslim tamamlandı. [Envanter](Design/M4_12_A_Building_Card_Inventory.md) · [Teknik spesifikasyon](Design/M4_12_A_Card_Technical_Specification.md) · [Art Handoff](Design/M4_12_A_Art_Handoff.md) |
| M4.12-B — Building Card Master PSD | Ortak PSD ve kompakt türev kullanıcı görsel kabulünü geçti. |
| M4.12-C — Building Card Artwork Production | Sekiz Level 1 takım portresi kullanıcı görsel kabulünü geçti. |
| M4.12-D — Building Card Prefabs & Dynamic State System | Kullanıcı manuel kabulü tamamlandı. [Teknik rapor](QA/M4_12_D_Building_Card_Prefabs_State_System.md) |
| M4.12-E — Gameplay HQ Shop Card Integration | Mevcut gemi takipli beş slotlu mağazada kompakt kartlar. Kullanıcı manuel kabulü tamamlandı. [Teknik rapor](QA/M4_12_E_HQ_Shop_Card_Integration.md) |
| M4.12-F — Final Validation & Acceptance | **Tamamlandı.** [Nihai kabul ve regresyon raporu](QA/M4_12_F_Final_Acceptance.md) |

### M4.8 — Skirmish alt aşamaları

| Aşama | Kapsam |
| --- | --- |
| M4.8-A — Battle Type Selection | **Tamamlandı.** Kullanıcı manuel testte sorun bildirmedi. |
| M4.8-B — Map Selection | **Tamamlandı.** Competitive_01 önizlemesi ve Random Map manuel kabulü geçti. Kullanıcı sorun bildirmedi. |
| M4.8-C1 — Local PvP Input Device Separation & Development Test Mode | Kullanıcı manuel kabulü tamamlandı. Fiziksel gamepad QA açık. [Teknik rapor](QA/M4_8_C1_Local_PvP_Input_Device_Separation.md) |
| M4.8-C2 — Battle Preparation Visual Design | İlk görsel tasarım kabul edilmedi. [İlk tasarım](QA/M4_8_C2_Battle_Preparation_Visual_Design.md) |
| M4.8-C2-R1 — Battle Preparation Visual & Interaction Revision | Kullanıcı görsel kabulü tamamlandı. [Revizyon raporu](QA/M4_8_C2_R1_Battle_Preparation_Visual_Revision.md) |
| M4.8-C3 — Battle Preparation Runtime Integration | Canlı hazırlık entegrasyonu C3-R1 ile birlikte geçici kabul kapsamına alındı. [Teknik rapor](QA/M4_8_C3_Battle_Preparation_Runtime_Integration.md) |
| M4.8-C3-R1 — Battle Preparation Interaction & AI Layout Revision | **Kullanıcı geçici kabulü verildi.** İki aşamalı READY, pasif Selected, Random Building ve AI zorluk paneli canlı akışta. Nihai görsel kabul REV-005 kapsamında açık. [Revizyon raporu](QA/M4_8_C3_R1_Battle_Preparation_Interaction_Revision.md) |
| M4.8-C4 — Battle Preparation Provisional Acceptance | **M4.8-C geçici kabulle kapatıldı.** [Kapanış raporu](QA/M4_8_C4_Battle_Preparation_Provisional_Acceptance.md) |
| M4.8-D — Skirmish Versus Introduction | Local PvP ve Battle vs AI, ortak Versus prefabı ve gameplay başlangıç kilidiyle çalışıyor. **Kullanıcı manuel kabulü geçti.** [Teknik rapor](QA/M4_8_D_Skirmish_Versus_Introduction.md) |
| M4.8-E — Gameplay HUD & Pause Menu | Ortak HUD, cihaz sahibiyle kontrol edilen yerel Pause Menu ve onaylı sahne geçişleri. **Kullanıcı manuel kabulü geçti.** [Teknik rapor](QA/M4_8_E_Skirmish_HUD_Pause_Menu.md) |
| M4.8-F — Battle Result | Ortak sonuç görünümü, kesin maç istatistikleri, Draw ve Versus ile başlayan Rematch. **Kullanıcı manuel kabulü geçti.** [Teknik rapor](QA/M4_8_F_Skirmish_Battle_Result.md) |
| M4.8-G — Skirmish Final Acceptance | **Tamamlandı.** Önceki teknik doğrulamalar ve kullanıcı kabulleri birleştirildi. [Kapanış raporu](QA/M4_8_G_Skirmish_Final_Acceptance.md) |

Campaign_01 temel arayüzü ve tutorial akışı tamamlandı. **Main Menu → Campaign World Map → First Voyage → Level Entry Transition → Card Selection Bypass → Versus Introduction → Story Dialogue → Level Objective & Challenges → Tutorial veya Skip Tutorial → Free Combat → Victory / Defeat → Replay / Return to Campaign / Main Menu**.

İlk oynanabilir sürüm sonrası karakter konsept tasarımı, karakter artwork üretimi ve Versus ile Dialogue ekranlarının güncellenmesi zorunludur. Diyalog revizyonunda oyuncu solda, düşman sağda ve iki karakter de görünür kalır. Aktif konuşma paneli konuşmacının tarafına geçer. [İlk sürüm sonrası zorunlu revizyonlar](QA/Post_Release_Required_Revisions.md)

Campaign_01 zaferi Campaign_02 erişimini açar. Campaign_02’nin ilk zaferi Shield Tower sahipliğini ve Campaign_03 erişimini açar. Üç bölümün zafer ve yıldızları aynı yerel Campaign kaydında tutulur. Campaign_03 yeni kart ödülü vermez. Campaign_04–10 gameplay haritaları ertelendi. Campaign_01 Speed ve Survival eşikleri, Enemy AI ve bölüm dengesi tamamlandığında yeniden değerlendirilecek. Çevre animasyonları, hareketli bulutlar, dinamik dalgalar ve parallax ilk oynanabilir sürümün kapsamı dışında.

REV-001 ilk teslim öncesi zorunlu ve ertelenmiş durumda. **REV-002 ve BUG-006 tamamlandı ve manuel kabul edildi.** Balon hava grid’i ve kule yüzey adayları için kalıcı üretim standardı 0,75 dünya birimidir. Campaign_01, Campaign_02, Competitive_01 ve yeni haritalar ortak `TerritorySystem.PlacementNodeSpacing` değerini kullanır. Fiziksel bina ayak izi ve çakışma doğrulaması ayrı uygulanır. Gerçek iki bilgisayarlı Steam kabulü bekliyor. [Zorunlu revizyonlar](QA/M3_4_Required_Revisions.md) · [Bekleyen Steam kabulü](QA/PendingMultiplayerAcceptance.md)

**REV-005 — Battle Preparation Visual & Interaction Revision** ilk sürüm öncesi zorunlu ve açık. Local PvP ve Battle vs AI hazırlık ekranlarının görsel tasarımı ve etkileşimleri yeniden ele alınacak. Kapanış için yeniden görsel ve etkileşim kabulü alınacak. [Geçici kabul ve açık kapsam](QA/M4_8_C4_Battle_Preparation_Provisional_Acceptance.md)

Local PvP için fiziksel klavye + gamepad ve iki ayrı fiziksel gamepad kabulü bekliyor. Katılım, ayırma, çıkarma ve yeniden bağlama kontrolleri bu QA maddesine dahil.

Campaign sonuç/Replay zaman aşımı ayrı bir QA bulgusu olarak açık. M4.8-C1 sırasında değişiklik öncesi kopyada da yeniden üretildi. [Cihaz ayrımı doğrulaması](QA/M4_8_C1_Local_PvP_Input_Device_Separation.md)

Settings Music ve SFX işitsel kabulü açık. Mixer parametreleri doğrulandı. Müzik ve gameplay ses efektleri üretildikten sonra oyun içinde dinleme testi yapılacak. [M4.10 kapanış raporu](QA/M4_10_D_Settings_Final_Acceptance.md)
