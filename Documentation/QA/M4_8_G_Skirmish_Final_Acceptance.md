# M4.8-G — Skirmish UI nihai kabul ve kapanış

**M4.8 Skirmish UI kapatıldı.** M4.8-F sonuç ekranı kullanıcı tarafından manuel olarak kabul edildi. Local PvP ve Battle vs AI menü ve gameplay arayüz döngüleri tamamlandı. Battle Preparation, M4.8-C4 kararıyla geçici kabul aldı. Nihai görsel ve etkileşim kabulü, ilk sürüm öncesi zorunlu REV-005 kapsamında açık.

## Kabul edilen kapsam

| Aşama | Teknik sonuç ve kabul |
| --- | --- |
| M4.8-A — Battle Type Selection | Ortak menü tasarımıyla Local PvP ve Battle vs AI seçimi, klavye navigasyonu, giriş koruması ve geri dönüş odağı. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_8_A_Skirmish_Battle_Type_UI.md) |
| M4.8-B — Map Selection & Random Map | Competitive_01 önizlemesi, carousel ve tek onayda çözülüp maç boyunca korunan Random Map seçimi. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_8_B_Skirmish_Map_Selection_UI.md) |
| M4.8-C — Battle Preparation | C1 cihaz ayrımı manuel kabulü geçti. İlk C2 tasarımı reddedildi, C2-R1 entegrasyon temeli olarak görsel kabul aldı. C3 ve C3-R1 ortak Standard kartları, bağımsız deste seçimini, iki aşamalı READY'yi, Show Map'i, Random Building'i ve AI zorluk seçimini canlı akışa taşıdı. C4'te geliştirmeye devam etmek üzere geçici kabul verildi. [Geçici kabul ve alt aşama raporları](M4_8_C4_Battle_Preparation_Provisional_Acceptance.md) |
| M4.8-D — Versus Introduction | Ortak Versus prefabı seçilen haritayı, desteleri, cihazları ve takımları koruyarak oynatılır. Letterbox kapanana kadar gameplay, HUD, ekonomi ve maç saati bekler. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_8_D_Skirmish_Versus_Introduction.md) |
| M4.8-E — Gameplay HUD & Pause Menu | Local PvP'de bağımsız altın, HQ Shop ve bağlamsal komutlar. Battle vs AI'da insan oyuncunun HUD'u. Cihaz sahibinin kullandığı Pause Menu, Resume, Restart, Settings ve güvenli çıkışlar. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_8_E_Skirmish_HUD_Pause_Menu.md) |
| M4.8-F — Battle Result | Ortak sonuç ekranında oyuncu galibiyeti, Victory/Defeat veya Draw, kesin süre ve iki HQ sağlığı. Rematch aynı yapılandırmayla Versus'u yeniden oynatır. Return to Skirmish ve Main Menu akışları tamamlandı. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_8_F_Skirmish_Battle_Result.md) |

**Oyuncu akışı:** Main Menu → Skirmish → Local PvP veya Battle vs AI → Map Selection → Battle Preparation → Versus → Gameplay ve Pause → Battle Result → Rematch, Return to Skirmish veya Main Menu.

Normal Local PvP klavye + gamepad veya iki ayrı gamepad kullanır. Ortak klavye Unity Editor'da geliştirme seçeneğidir. Battle vs AI, Easy, Normal ve Hard seçimini maç yapılandırmasına aktarır. Rakibin karar davranışları ve zorluk seviyeleri arasındaki gameplay farkları M4.13 — Enemy AI kapsamında geliştirilecek.

## Önceki teknik doğrulamalar

Aşağıdaki sonuçlar ilgili aşamalarda çalıştırılan koşulardan alınmıştır. M4.8-G sırasında Unity testleri yeniden çalıştırılmadı. Takip koşuları daha önce denenmiş senaryolar içerebilir.

| Aşama | Kayıtlı sonuç |
| --- | --- |
| A | Odaklı PlayMode **3/3**. Klavye ve fare davranışı, iki moda geçiş ve üç çözünürlükte yerleşim. |
| B | Odaklı PlayMode **3/3**. İki modda Map Selection, geçici çoklu harita havuzu ve güvenli Random Map çözümü. Üç çözünürlükte yerleşim. |
| C1 | EditMode **13/13**, odaklı PlayMode **7/7**. Simüle cihaz ataması, cihaz kaybı ve gameplay girdisi. Ayrı sonuç kontrolünde Local PvP ve Battle vs AI geçti, Campaign Replay zaman aşımına uğradı. |
| C2 / C2-R1 | C2'de önceki canlı akış için odaklı PlayMode **2/2** ve **24** önizleme yerleşim kontrolü. C2-R1'de üç çözünürlükte **27** yerleşim kontrolü ve simüle klavyeyle Show Map. |
| C3 | EditMode **8/8**. İlk PlayMode **9/11**, takip **3/3**. Toplam **11 farklı senaryodan 10'u** geçti. Campaign Replay zaman aşımı açık kaldı. |
| C3-R1 | EditMode **10/10**, odaklı PlayMode **9/9**. Ek Random kontrolü EditMode **2/2**, PlayMode **1/1**. Üç hedef çözünürlükte görsel kontrol. |
| D | Odaklı PlayMode **6/6**. İki Skirmish rotası, başlangıç kilidi, simüle cihaz ayrımı ve Campaign giriş regresyonu. Üç çözünürlükte görsel kontrol. |
| E | EditMode **11/11**, odaklı PlayMode **9/9**, ek Local PvP PlayMode **2/2**. HUD, Pause, Restart, cihaz ayrımı ve Campaign HUD/tutorial regresyonu. |
| F | EditMode **6/6**, odaklı PlayMode **10/10**. Gerçek HQ sağlık bileşenine kontrollü hasarla iki modda sonuçlar, Rematch, menü dönüşleri, simüle cihazlar ve iki odaklı Campaign sonuç testi. Üç çözünürlükte görsel kontrol. |

M4.8-F'nin başarılı Campaign sonuç testleri, değişiklik öncesi kopyada da görülen ayrı Campaign Replay zaman aşımı kaydını kapatmaz. M4.8-F görsel kayıt oturumundaki Unity Editor Search indeksleme hatası ve kapanıştaki `JobTempAlloc` uyarısı teknik raporda kayıtlıdır.

Kapanışta Git diff ve çalışma ağacı incelendi. M4.8-A/B assetleri dahil 40 Unity dosyası ve klasörü için .meta eşleşmeleri ve proje içindeki GUID benzersizliği doğrulandı. M4.8-A/B değişiklikleri zaten branch geçmişindeydi. Kapanış kapsamı, bekleyen M4.8-C–F değişiklikleri ve M4.8-G dokümantasyonunu içerir.

## Açık revizyonlar ve QA

- **REV-001** — Mining Camp doğal temeli. İlk sürüm öncesi zorunlu revizyon. [Revizyon kaydı](M3_4_Required_Revisions.md)
- **REV-002** — Normal ve hasarlı arazide bina yerleşim verimliliği. İlk sürüm öncesi zorunlu revizyon. [Revizyon kaydı](M3_4_Required_Revisions.md)
- **REV-004** — Font karşılaştırması tamamlandı. Kalıcı font seçimi kullanıcı kararını bekliyor. [Karşılaştırma](REV_004_A_Typography_Font_Comparison.md)
- **REV-005** — Battle Preparation Visual & Interaction Revision. Nihai görsel ve etkileşim kabulü ilk sürüm öncesinde alınacak. [Geçici kabul](M4_8_C4_Battle_Preparation_Provisional_Acceptance.md)
- **Fiziksel gamepad kabulü** — Klavye + gamepad ve iki ayrı fiziksel gamepad ile kontrol ayrımı, cihaz çıkarma ve yeniden bağlanma bekliyor. [Cihaz doğrulaması](M4_8_C1_Local_PvP_Input_Device_Separation.md)
- **İki bilgisayarlı Steam kabulü** — Canlı Steam oturum testi bekliyor. [Steam QA kaydı](PendingMultiplayerAcceptance.md)
- **Campaign Replay zaman aşımı** — Önceden var olan ayrı sonuç/Replay senaryosu açık. [Karşılaştırmalı doğrulama](M4_8_C1_Local_PvP_Input_Device_Separation.md)

**Sıradaki aşama M4.9 — Multiplayer UI Design.** [Geliştirme yol haritası](../Development_Roadmap.md)
