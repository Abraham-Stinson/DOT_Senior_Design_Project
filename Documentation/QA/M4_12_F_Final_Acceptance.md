# M4.12-F — Building Card Design nihai kabulü

**M4.12 tamamlandı.** Kullanıcı M4.12-E canlı HQ Shop entegrasyonunu manuel olarak test etti ve sorun bildirmedi. Önceki görsel ve teknik kararlar aşağıda birleştirildi.

| Aşama | Sonuç ve kabul |
| --- | --- |
| M4.12-A — Envanter ve teknik tasarım | Dört gerçek bina ve kart, üç hazırlık konsepti, katalog kuralları ve kullanım ölçüleri belgelendi. Envanter, sonraki kabul edilen PSD ve prefab çalışmasının temelini oluşturdu. [Envanter](../Design/M4_12_A_Building_Card_Inventory.md) · [Teknik şartname](../Design/M4_12_A_Card_Technical_Specification.md) · [Art teslimi](../Design/M4_12_A_Art_Handoff.md) |
| M4.12-B — Master PSD | Kullanıcı Standard 160 × 200 ve Compact 93 × 105 şablonlarını görsel olarak kabul etti. Photoshop kaynakları Art projesindedir. |
| M4.12-C — Bina portreleri | Kullanıcı Territory Balloon, Mining Camp, Cannon Tower ve Shield Tower için sekiz Blue/Red Level 1 portreyi kabul etti. Unity teslimi katmanlı PNG exportlarını kullanır. |
| M4.12-D — Prefablar ve durum sistemi | Kullanıcı iki prefabı ve dinamik kart sunumunu kabul etti. Fiyat ve portre mevcut katalogdan beslenir. Focus, pressed, equipped, fixed, locked, unaffordable, disabled ve boş slot durumları bağlama göre uygulanır. [Teknik rapor](M4_12_D_Building_Card_Prefabs_State_System.md) |
| M4.12-E — Canlı HQ Shop | Kullanıcı manuel olarak doğruladı ve sorun bildirmedi. Compact kartlar 382 × 134 gemi takipli panelde beş 62 × 70 slotu doldurur. Bakiye, loadout, takım ve focus gerçek oynanıştan okunur. Tutorial, canlı kart köklerini takip eder. [Teknik rapor, üç çözünürlük ve Game View kayıtları](M4_12_E_HQ_Shop_Card_Integration.md) |

## Teslim varlıkları

32 Unity varlığı, klasörü ve kaynak dosyasının .meta eşleri bulundu ve GUID çakışması görülmedi. Kart klasöründeki 19 PNG'nin 17'si onaylı Art exportlarıyla bayt düzeyinde eşleşti. Kalan iki PNG mevcut çerçevelerden türetilen Focus maskeleridir. [Standard prefab](../../Assets/UI/Components/BuildingCardStandard.prefab) · [Compact prefab](../../Assets/UI/Components/BuildingCardCompact.prefab) · [Unity kart grafikleri](../../Assets/UI/Art/BuildingCards)

Standard prefab hazır. Canlı Battle Preparation ve Card Selection entegrasyonu sıradaki **M4.8-C — Skirmish Battle Preparation & Card Selection UI** kapsamındadır.

## Nihai regresyon

Unity **6000.3.26f1** ile kapanış kapsamındaki Unity dosyalarını içeren geçici proje kopyasında çalıştırıldı. Önceki aşamanın sonuçları bu sayılara dahil edilmedi.

| Koşu | Sonuç | Kapsam |
| --- | --- | --- |
| EditMode | **7/7** | Dört bina ve iki takım portresi, katalog fiyatı, kart durumları, raycast davranışı, eksik portre fallback'i ve ortak tema prefab bağlantısı. |
| İlk PlayMode | **4/6** | Pressed animasyonu, Campaign canlı HQ Shop, Campaign ve Local PvP input izolasyonu ve First Voyage T01–T14 geçti. İki Competitive mağaza senaryosu izole kopyada mevcut varsayılan Level_01'i açtığı için harita doğrulamasında kaldı. |
| Odaklı PlayMode tekrarı | **2/2** | Test hazırlığı Competitive_01'i açıkça seçtikten sonra Local PvP iki mağaza ve Battle vs AI oyuncu mağazası geçti. Üretim harita akışı bu düzeltmeden etkilenmedi. |

Son durumda **6 farklı PlayMode senaryosunun tamamı geçti**. Tutorial testi, üç Compact kart hedefini ve eğitim sonrası Speed başlangıcını da doğruladı. HQ testi tek kesinti, iptal iadesi, bakiye/focus güncellemesi, boş slot ve yetersiz bütçe engeli, yeniden docking ve Pause/Resume akışını kapsadı. [EditMode](../../Assets/UI/Tests/EditMode/BuildingCardViewTests.cs) · [HQ Shop PlayMode](../../Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.HqShopCards.cs) · [Tutorial PlayMode](../../Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.TutorialRuntime.cs)

## Açık maddeler

- **REV-001** — Mining Camp doğal temel revizyonu.
- **REV-002** — Normal ve hasarlı arazide bina yerleşim verimliliği.
- **REV-004** — Kullanıcı font kararı bekleniyor.
- **İki bilgisayarlı Steam kabulü** — Açık. Bu kapanışta canlı Steam testi yapılmadı.
