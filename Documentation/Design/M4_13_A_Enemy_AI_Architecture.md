# M4.13-A — Enemy AI mimarisi ve teknik tasarım

**Öneri:** Maç sahnesine bağlı tek rakip sürücüsü, sınırlı Utility AI ve küçük bir hiyerarşik durum makinesi. Kararlar mevcut takım, gerçek loadout, bütçe ve dünya durumundan türetilir. Yürütme insan ve host kodunun kullandığı eylem kurallarını paylaşır. Bu aşama kaynak incelemesi ve tasarım teslimidir. [Mevcut eylem envanteri](M4_13_A_Gameplay_Action_API_Audit.md)

## Bileşenler ve veri sahipliği

| Önerilen bileşen | Sorumluluk |
| --- | --- |
| Maç bağlantısı ve pilot sürücüsü | Scene handle, maç bağlamı örneği ve rakip takımın pilotunu bağlar. Aktivasyon izni kapalıysa motor girişini sıfırlar ve eylem üretimini durdurur. Kararları yalnızca bağlı pilota iletir. |
| Dünya görünümü | Kendi bakiye/geliri, pilot/dock/kargo, deste, HQ, görünür hedefler, geçerli placement adayları, cevher ve terrain revizyonlarından küçük salt okunur snapshot üretir. Düşman girdileri, özel altın bakiyesi, gizli planlar ve gelecekteki sonuçlar veri kaynağı değildir. |
| Utility karar verici | Önkoşulları karşılanan az sayıdaki hedefi puanlar. Tek hedefi yürütücüye verir. Olaylar ve karar aralığı yeni değerlendirmeyi tetikler. |
| Durum makinesi ve eylem bağlantısı | Tek pilotun tamamlanabilir görev zincirini tutar. Gezinme için hareket vektörü, eylem için mevcut bağlamsal giriş örneği. Başarı, gameplay durumu veya sonuç olayından okunur. |
| Navigasyon ve balistik tahmin | Geçerli yaklaşım noktası ve motor girdisi üretir. Nişanda aday hızları gerçek atış modeliyle salt okunur dener. |
| Profil ve tanılama | Karar aralığı, puan ağırlıkları, reaksiyon ve hata modelini sağlar. Tanılama hedefi ve hata nedenini kaydeder. Ekonomi ve fizik limitleri mevcut sistemde kalır. |

Genel davranış ağacı, makine öğrenmesi veya dış hizmet gerekmez. Tek pilotun kargo, dock ve cooldown adımları sırayla ilerler. Sınırlı utility seçimi stratejik esneklik sağlar. Hiyerarşi, pilotun o anda yapabileceği eylemleri yerel tutar. Snapshot karar için kullanılır. Commit anında yetkili gameplay verisi yeniden okunur.

```mermaid
flowchart LR
    L["Maç ve takım izni"] --> O["Dünya snapshot'ı"]
    O --> U["Önkoşullar ve utility puanı"]
    P["Zorluk profili"] --> U
    U --> H["Görev durum makinesi"]
    H --> N["Yaklaşım ve balistik tahmin"]
    N --> I["Pilot hareketi ve bağlamsal komut"]
    I --> G["Mevcut controller ve gameplay doğrulaması"]
    G --> R["Olay veya gözlenen durum"]
    R --> H
    R --> O
```

## Yürütme ve yetki

- Tek çevrimdışı girdi kaynağı, bağlı rakip pilota hareket vektörü ve mevcut `BattleControls` biçiminde Aim/Action/Cancel/Upgrade sağlar. `ZeppelinTowerController.UpdateContext` bu komutu tüketir. Hareket `ZeppelinMotor.SetMoveInput` ile ayrı ilerler.
- Mevcut mağaza, taşıma, odağa göre etkileşim, satış hold ve kule dalları korunur. Odağın komutun hedefiyle aynı olduğu doğrulanır. Pilot, scene ve maç context'i eşleşmezse komut reddedilir.
- `CanControl` için gereken erişim yalnızca kayıtlı çevrimdışı AI pilota ve canlı maç koşullarına bağlı olmalı. `HumanSeat`, cihaz sahipliği ve FishNet bağlantı doğrulaması korunur. `TryDock` ve transit dönüşünde sahte etkin klavye bileşeni kullanılmaz.
- Normal mağaza bedeli, iptal iadesi, inşa, support, atış, hasar ve cooldown gateway'leri kullanılır. Planner'ın doğrudan para, health, Rigidbody pozisyonu, prefab üretimi veya terrain mutasyonu yapması yasaktır. Normal dock controller'ın pozisyon geçişleri insanla ortaktır.

## Görev durum makinesi

```mermaid
stateDiagram-v2
    [*] --> Pasif
    Pasif --> Degerlendir: Aktivasyon izni
    Degerlendir --> Insa: Ekonomi / kapsam / kule
    Degerlendir --> Etkilesim: Atış / savunma / yükseltme / satış
    Degerlendir --> Bekle: Uygun hedef yok
    Insa --> Degerlendir: Sonuç veya kurtarma
    Etkilesim --> Degerlendir: Sonuç veya kurtarma
    Bekle --> Degerlendir: Olay veya karar aralığı
    Insa --> Duraklat: Pause
    Etkilesim --> Duraklat: Pause
    Degerlendir --> Duraklat: Pause
    Bekle --> Duraklat: Pause
    Duraklat --> Degerlendir: Resume ve yeniden doğrulama
    Pasif --> Bitti: Maç sonucu
    Degerlendir --> Bitti: Maç sonucu
    Insa --> Bitti: Maç sonucu
    Etkilesim --> Bitti: Maç sonucu
    Bekle --> Bitti: Maç sonucu
    Duraklat --> Bitti: Maç sonucu
    Bitti --> [*]: Sahne kapanışı
```

İnşa zinciri **Kart seç → HQ'ya yaklaş → Dock → Shop aç → Satın al → Ayrıl → Yerleşime yaklaş → Doğrula → İnşa et → Sonucu doğrula**. Süreler aktif maç saniyesiyle ölçülen ilk test bütçeleridir. Yaklaşım bütçesi planlanan mesafenin sahne hızına bölümü artı 2 sn, en az 2 ve en çok 10 sn. İlk denemeden sonra en çok bir yeni yaklaşım veya alternatif denenir. Sonraki değerlendirmede aynı hedef kısa süre veya ilgili dünya revizyonu değişene dek bekler.

| Eylem | Başarı | Hata veya iptal | Zaman bütçesi ve toparlanma |
| --- | --- | --- | --- |
| Kart ve amaç seç | Gerçek desteden geçerli kart, karşılanabilir bütçe ve uygulanabilir aday | Kart/kapsam/para yok, daha acil savunma | Bir karar turu. Uygunsa ucuz hedef veya gelir beklemesi. |
| HQ yaklaş | Kendi canlı HQ'su bağlamsal hedef ve uygun mesafede | Başka odak, sıkışma, HQ kaybı | Yaklaşım bütçesi. İlerleme kesilirse açıyı değiştir. |
| Dock ve Shop aç | Transit tamam, `IsShipDocked` ve `ShopOpen` doğru | Çakışan transit, yetki kaybı, başka odak | Transit + 1 sn. Shop açıksa yeni giriş gönderme. |
| Satın al ve ayrıl | Doğru kart, tek harcama, kargo, transit tamam ve serbest pilot | Bakiye/slot değişti, mağaza kapandı veya sonuç belirsiz | Sonuca 1 sn, ayrılmaya transit + 1 sn. Sonuç bilinmeden onayı tekrarlama. |
| Yerleşime yaklaş | Niyet edilen aday mevcut ve motor yasal yakalama bölgesinde | Cevher oynadı/doldu, territory değişti, düğüm silindi, rota tıkandı | Yaklaşım bütçesi. Önce aynı kartla alternatif, geçerli aday kalmayınca mevcut Cancel. |
| Doğrula ve inşa et | Canlı yakalama aynı aday ve kargoyla eşleşir, `TryPlaceBuilding` başarılı | Yeni revizyon, destek/alan reddi veya başka aday yakalandı | 1 sn. Bir güncel sorgu ve alternatif. |
| Sonucu doğrula | Kendi yeni bina kimliği, uygun konum/cevher ve gereken inşa tamamlanması | Destek kaybı, imha veya inşa kesintisi | İnşa süresi + 2 sn. Gerçek maden ödemesi sonraki üretim döngüsünde ayrıca gözlenir. |
| Kuleye yaklaş ve dock | Doğru tamamlanmış, kendi ve hazır kuleye bağlı pilot | Kule kaydı değişti, doldu, cooldown başladı veya odak kaydı | Yaklaşım bütçesi + bağlam onayı. Sonraki kullanılabilir kuleyi değerlendir. |
| Nişan ve Fire/Use | Gerçek projectile üretimi veya Shield katmanı aktivasyonu | Bayat tahmin, hedef kaybı, dost destek riski, cooldown veya yetki reddi | İlerlemeye bağlı en çok 4 sn ilk nişan bütçesi. Aday yoksa normal Leave. Başarılı ateş mevcut otomatik undock'u kullanır. |
| Upgrade veya Sell | LevelChanged ya da gerçek satış sonucu | Maliyet değişti, yanlış odak, sabit balon, destek kaybı | Upgrade 1 sn, satış mevcut hold + 1 sn. Hold kesilirse bırak. Sahibiyet ve iade mevcut işlemden gelir. |
| Cancel / kurtarma | Kargo yok, transit güvenle bitti, niyet temiz | Pause, maç sonu, hedef imhası | İşlem geçerli bağlamda bir kez. Maç sonu temizliği mevcut lifecycle'a aittir. |

Pause'da karar, hold ve timeout ilerlemez. Resume'da kargo ve dock gerçek durumdan okunur. Transit sürüyorsa tamamlanması beklenir. Match Result sonrası giriş yoktur. Restart ve Rematch yeni context ile pilot, cache, hedef ve zamanlayıcıları sıfırlar.

## Harita ve navigasyon

- **Campaign_01.** Terrain ID 11 batıdaki başlangıç adası, 12 kademeli ana ada, 13 yüzen adadır. Gemi kökleri yaklaşık X ±8,2 ve Y −3,4. Batı yatağı ID 1, merkez yatağı ID 2. Daha önce kabul edilen batı eğitim rotası iki balon kullanır. İnsan tutorial'ına ait bu rota rakip pilot için waypoint şablonu olmaz. [Campaign arazi kaydı](../Art/M3_5_C_Campaign_01_Terrain_Gold_Integration.md) · [Tutorial rota kaydı](M4_7_A_Campaign_Tutorial_Design.md)
- **Competitive_01.** Terrain ID 21 batı, 22 doğu, 23 merkez. Dört kıyı yatağı ve bir merkez yatağı var. Gemi başlangıçları ve yatak dağılımı simetrik. Çözülmüş Random Map sonucu `BattleLaunchContext.MapId` üzerinden gelir. Alternatif haritalarda aynı dinamik sorgu kullanılır. [Competitive harita kaydı](../QA/M3_5_F2_Competitive_01_Integration.md)
- **Uçuş.** Air Tender prefabı kinematik Rigidbody2D, 5 birim/sn hız, X [−9,5, 9,5] ve Y [−3,2, 5,1] sınırları kullanır. İncelenen prefabda Air Tender gövde collider'ı veya motorun terrain sweep'i bulunmadı. Genel kara NavMesh'i veya AI'a özgü katı çarpışma eklenmez. İlk tercih hedefe sınırlar içinden motor vektörüyle yaklaşmak. Gerekirse yasal yükseklik bandı ve yerel yaklaşım noktaları kullanılır. Temsili pilot/kargo sınırları yalnız görünür arazi ve yerleşim açıklığı için planlama maliyetine katılabilir. [Pilot prefabı](../../Assets/Gameplay/Prefabs/Players/Zeppelin.prefab) · [Campaign sahnesi](../../Assets/Gameplay/Scenes/Campaign_01.unity) · [Competitive sahnesi](../../Assets/Gameplay/Scenes/Competitive_01.unity)
- **Yakalama.** Grid aralığı 1 birim. HQ satın alma mesafesi 2,3, kule etkileşim mesafesi 1,2. Düğüm yakalama X toleransı 0,55 ve bina üstünden pilotun Y farkı 0,1–2,0. Yaklaşım adayı yakalama aralığını, motor sınırını ve canlı overlap kurallarını birlikte sağlamalı. Shop yakını tek başına purchase durumu oluşturmaz.
- **Değişen arazi.** Aday kimliği scene, bina/cevher veya ankraj ve terrain revizyonuyla tutulur. Krater, terrain parçasının yeniden numaralanması, düşen yapı, contested kapsam, cevher fazı ve temas değişikliği eski adayları geçersiz kılar. Balon mevcut Floating su istisnasını kullanır. Zemin ve cevher düğümleri mevcut kuru temas doğrulamasına bağlıdır. Air Tender için ayrı su ölüm kuralı çıkarılmadı. Bina su eşiği, düşüş, iniş ve yok olma kararları mevcut support pipeline'ına aittir.
- **REV-001/002.** Mining Camp'in dar krater temel görünümü ve normal/hasarlı arazideki footprint, support, clearance ve occupancy kısıtları açık. AI reddedilen aday için yeni satın alma döngüsü oluşturmaz. Geçerli komşu yüzey, alternatif yatak veya başka hedef denenir. Kural eşikleri değişmez. [Zorunlu revizyonlar](../QA/M3_4_Required_Revisions.md)

## Aktivasyon, performans ve tanılama

Campaign_01 rakibi gerçek takım destesini ve mevcut ekonomiyi kullanır. Versus, Dialogue, Objective ve Tutorial boyunca hareket veya komut göndermez. `BattleMatch.EnterFreeCombat` izni açar. Tutorial atlandığında `BeginCampaignPlay(false)` Free Combat izni verir. Battle vs AI, Versus kapanıp `IsActive` ve simülasyon geçerli olduğunda kendi profilini açar. Campaign'e özel `EnemyAiAllowed` tek başına Skirmish için yeterli değildir. HQ ölümü sonucu beklenirken ve Pause'da yeni AI eylemi başlamamalı. Local PvP, online host ve replica rakip sürücüsü oluşturmaz.

Motor kendi simülasyon ritmini korur. Utility değerlendirmesi saniye aralıklı ve olay temellidir. Terrain bildirimleri birleştirilir ve bölgesel cache geçersiz kılınır. Başlangıç bütçesi bir karar turunda en çok 24 kısa liste placement adayı, bir top aramasında en çok 4 hedef ve kare başına en çok 128 `StepShielded` adımıdır. Hesap karelere bölünür. Önerilen M4.13-K kabul hedefi, hedef bilgisayarda 1080p üç dakikalık terrain ve çatışma senaryosunda AI ana thread ek yükü p95 ≤ 2 ms. Bu aşamada performans ölçülmedi.

Editor veya açıkça yetkilendirilmiş Development tanılamasında scene/context, profil, state, goal, hedef, utility bileşenleri, bütçe, placement adayı/revizyonu, navigation hedefi, atış çözümü ve hata nedeni kaydedilir. Yayın build'i bu görünümü açmaz. Testler planner'a enjekte edilen maç tohumu, sabit karar aralığı ve kararlı hedef sıralaması kullanır. Unity global rastgelelik durumu ve Random Map/Building sonucu bu tohumla değişmez. [Davranış ve zorluk tasarımı](M4_13_A_AI_Behavior_Difficulty.md) · [Uygulama planı](M4_13_A_AI_Implementation_Plan.md)
