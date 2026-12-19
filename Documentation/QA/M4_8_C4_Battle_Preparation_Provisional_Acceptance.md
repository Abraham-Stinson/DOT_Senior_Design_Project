# M4.8-C4 — Battle Preparation Provisional Acceptance

Kullanıcı, geliştirmeye devam edilebilmesi için M4.8-C3-R1’i geçici olarak kabul etti. **M4.8-C bu kararla geçici kabulle kapatıldı.** Kullanıcının görsel tasarımla ilgili memnuniyetsizliği sürüyor ve nihai görsel kabul açık. **REV-005 — Battle Preparation Visual & Interaction Revision**, ilk sürüm öncesi zorunlu revizyon olarak kaydedildi.

## Kapanış kapsamı

| Aşama | Sonuç |
| --- | --- |
| M4.8-C1 — Local PvP Input Device Separation | Kullanıcı manuel kabulü tamamlandı. Normal Local PvP iki ayrı cihaz kullanır. Ortak klavye Unity Editor test seçeneğidir. Cihaz kaybında ilgili koltuğun READY durumu kaldırılır. [C1 raporu](M4_8_C1_Local_PvP_Input_Device_Separation.md) |
| M4.8-C2 ve C2-R1 — Visual Design | İlk C2 tasarımı kabul edilmedi. C2-R1 tasarımı entegrasyon temeli olarak görsel kabul aldı. Gerçek harita arka planı, takım panelleri, Standard kartlar ve bağlamsal komutlar o revizyonda hazırlandı. [C2 raporu](M4_8_C2_Battle_Preparation_Visual_Design.md) · [C2-R1 raporu](M4_8_C2_R1_Battle_Preparation_Visual_Revision.md) |
| M4.8-C3 — Runtime Integration | Local PvP ve Battle vs AI canlı hazırlık ekranları mevcut katalog ve loadout sistemine bağlandı. Çözülen Random Map kimliği maça aktarılır ve Show Map hazırlık durumunu korur. [C3 raporu](M4_8_C3_Battle_Preparation_Runtime_Integration.md) |
| M4.8-C3-R1 — Interaction & AI Layout Revision | Oyuncu başına iki aşamalı READY onayı, pasif Selected alanı, Choices üzerinden deste düzenleme, uygun gerçek kartı seçen Random Building ve sağdaki AI zorluk paneli canlı akışta. Kullanıcı bu sürüme geçici kabul verdi. [C3-R1 raporu ve Game View görüntüleri](M4_8_C3_R1_Battle_Preparation_Interaction_Revision.md) |

Battle vs AI, seçilen Easy, Normal veya Hard değerini maç konfigürasyonuna aktarır. Bu seviyelere özgü yapay zekâ davranışları **M4.13 — Enemy AI** kapsamında geliştirilecek.

## Önceki doğrulama kayıtları

C4 yalnızca dokümantasyon kapanışıdır. Aşağıdaki koşular önceki aşamalarda gerçekleştirildi ve C4 kapsamında yeniden çalıştırılmadı.

| Aşama | Kayıtlı sonuçlar |
| --- | --- |
| C1 | EditMode **13/13**, odaklı PlayMode **7/7**. Unity Input System sanal klavye ve gamepad’lerle cihaz ayrımı, katılım, cihaz kaybı ve gameplay girdi aktarımı kontrol edildi. |
| C2 | Önceki canlı akışta odaklı PlayMode **2/2**. Editor önizlemesinde üç çözünürlükte **24 yerleşim kontrolü**. |
| C2-R1 | Üç çözünürlükte **27 yerleşim kontrolü**. TMP taşması veya kırpılması saptanmadı. Simüle klavyeyle haritayı açma ve önceki önizlemeye dönme doğrulandı. |
| C3 | EditMode **8/8**. PlayMode ilk koşu **9/11**, takip koşusu **3/3**. Takipte Battle vs AI mağaza testi geçti. İki koşuda kapsanan 11 farklı senaryonun **10’u geçti**. Campaign Replay zaman aşımı açık kaldı. |
| C3-R1 | EditMode **10/10**, odaklı PlayMode **9/9**. Son Random kontrolü EditMode **2/2** ve PlayMode **1/1**. Tek maç yüklemesi, gerçek kart aktarımı ve zorluk değerinin maç konfigürasyonuna iletilmesi doğrulandı. Üç hedef çözünürlükte TMP taşması veya kırpılması kaydedilmedi. |

Önceki görsel doğrulama günlüklerindeki Unity Search dizinleme istisnası ve kapanıştaki JobTempAlloc uyarıları ilgili aşama raporlarında kayıtlıdır.

## Açık işler ve sıradaki aşama

- **REV-005 — Battle Preparation Visual & Interaction Revision.** İlk sürüm öncesinde Local PvP ve Battle vs AI hazırlık ekranlarının görsel tasarımı ile etkileşimleri yeniden ele alınacak ve kullanıcıdan nihai kabul alınacak.
- **Fiziksel gamepad kabulü.** Klavye + gamepad ve iki ayrı fiziksel gamepad kombinasyonları açık. Kayıtlı cihaz testleri simüle cihazlarla yapıldı.
- **Canlı Steam kabulü.** Gerçek iki bilgisayarlı test açık. [Steam QA kaydı](PendingMultiplayerAcceptance.md)
- **Campaign Replay zaman aşımı.** Önceki değişiklik öncesi kopyada da yeniden üretilen bulgu açık. [C1 karşılaştırma kaydı](M4_8_C1_Local_PvP_Input_Device_Separation.md)

Sıradaki aşama **M4.8-D — Skirmish Versus Introduction** olarak kaydedildi. [Development Roadmap](../Development_Roadmap.md)
