# REV-003 — Campaign Controls nihai kabulü

Kullanıcı, Campaign’de WASD ile erişilen her yön işlevinin karşılık gelen ok tuşuyla da çalışmasını istedi. İlk REV-003, Air Tender uçuşunu kapsıyordu. Manuel kabulde HQ Card Shop ve HQ rıhtımından ayrılmanın ayrı bir WASD okuması kullandığı görüldü. Aynı okuma top nişanını da besliyordu. R1, bu bağlamları ortak yön okumasına bağladı. Kullanıcı R1 manuel testini tamamladı ve sorun bildirmedi. REV-003 ve R1 birlikte kapatıldı. [İlk uygulama](REV_003_Campaign_Control_Improvement.md) · [R1 teknik raporu](REV_003_R1_Full_Campaign_Directional_Input_Parity.md)

## Nihai kontrol standardı

| Yön | Eşdeğer tuşlar |
| --- | --- |
| Yukarı | W veya ↑ |
| Aşağı | S veya ↓ |
| Sol | A veya ← |
| Sağ | D veya → |

- Air Tender serbest uçuşta ve bina taşırken iki tuş grubunu birlikte kullanabilir. Aynı yöndeki iki tuş tek girdi üretir. Karşıt yönler eksende birbirini dengeler. Mevcut hareket hızı ve çapraz hareket normalizasyonu korunur.
- HQ Card Shop’ta A/← önceki, D/→ sonraki kartı seçer. Aynı yönün iki tuşu çift geçiş oluşturmaz. Kapalı HQ rıhtımından yön girdisiyle ayrılmak mümkündür. Cannon Tower’da iki grup aynı nişan eksenlerini ve hızı kullanır. X ile binadan ayrıldıktan sonra uçuş girdileri yeniden devreye girer.
- Her bağlam kendi basış ve basılı tutma davranışını kullanır. Dock ve uçuş geçişlerinde önceki bağlamdan taşınan tuşlar bırakılana kadar yeni işlem başlatmaz. Battle Introduction, Objective, Pause ve maç sonucu kilitleri ile mevcut menü navigasyonu korunur.
- Space, X, Left Shift ve Escape gibi bağımsız eylem tuşları mevcut işlevlerini sürdürür. Competitive, Skirmish ve Multiplayer kendi kontrol ve yetki yollarını kullanır. Competitive_01 yerel PvP’de P1 WASD, P2 yön tuşlarını bağımsız kullanır.
- Tutorial T01 ve T11 dört yönün iki grubunu gösterir. HQ Card Shop açıkken satın alma adımlarında A/D ve sol/sağ oklar, Space satın alma göstergesiyle birlikte yer alır. Tutorial ilerlemesi mevcut gerçek oynanış olaylarına bağlıdır. [Tutorial kapanış kaydı](M4_7_Final_Acceptance.md)

## Önceki teknik doğrulama

| Aşama | Daha önce kaydedilen sonuç |
| --- | --- |
| REV-003 | **2/2 odaklı PlayMode.** WASD ve yön tuşlarıyla Air Tender hareketi, aynı yön güvenliği, çapraz normalizasyon, gerçek hareketle T01 ve Competitive_01 kontrol izolasyonu. İlk T01 yerleşimi 1280 × 720, 1920 × 1080 ve 2560 × 1440 çözünürlüklerinde kontrol edildi. |
| REV-003-R1 | **3/3 odaklı PlayMode.** First Voyage T01–T14 rotası gerçek klavye girdileriyle ve WASD kullanılmadan tamamlandı. HQ dükkânında yön tuşlu seçim, gemiden ayrılma, taşıma, inşa, topa bağlanma, nişan ve ateşleme doğrulandı. Çift kart geçişi engellendi. Competitive_01 P1/P2 ayrımı ve giriş kilitleri korundu. |
| Kullanıcı manuel kabulü | **Başarılı.** İlk kabulde tespit edilen bağlamsal eksikler R1 kapsamında giderildi. |

Kapanışta mevcut test sonuçları kullanıldı. Shield Tower ve First Voyage’da atlanan Card Selection için R1’de kaynak kod incelemesi yapıldı. Ayrı Skirmish oturumu ve canlı iki bilgisayarlı Steam testi gerçekleştirilmedi. [R1 doğrulama kapsamı](REV_003_R1_Full_Campaign_Directional_Input_Parity.md)

REV-004-A font karşılaştırması tamamlandı ve kullanıcı seçimi bekleniyor. **M4.13 — Enemy AI**, kalan arayüz ve kart tasarımlarından sonra planlı. REV-001, REV-002 ve Building Card Design açık geliştirme maddeleri arasında. [Geliştirme yol haritası](../Development_Roadmap.md)
