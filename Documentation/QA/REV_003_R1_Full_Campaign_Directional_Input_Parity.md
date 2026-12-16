# REV-003-R1 — Campaign yön girdisi eşdeğerliği

Kullanıcı R1 manuel kabulünü başarıyla tamamladı. Aşağıdaki teknik kayıt, düzeltmenin kabul öncesindeki durumunu belgeler. [Nihai kabul raporu](REV_003_Final_Acceptance.md)

İlk REV-003, yön tuşlarını `ZeppelinLocalInput` üzerinden Air Tender uçuşuna ekledi. HQ Card Shop ve rıhtımdan ayrılma, ayrı çalışan `ZeppelinTowerController.ReadContext` içinde Campaign oyuncusu için yalnızca WASD okuyordu. Top nişanı da aynı bağlamsal yön verisini tüketiyordu. Kullanıcı bu eksiklerle karşılaştığı için REV-003 manuel kabulü açık.

## Girdi davranışı

`BattleSessionBootstrap`, yalnızca Campaign’in insan oyuncusuna iki klavye grubunu açar. Uçuş ve etkileşimler dört mantıksal yönü aynı klavye okuyucusundan alır. W/↑ yukarı, S/↓ aşağı, A/← sola, D/→ sağa karşılık gelir. İki eş tuş tek yön olarak birleştirilir. Karşıt yönler sürekli hareket ve nişan ekseninde birbirini dengeler. Mevcut Air Tender çapraz normalizasyonu ve topun nişan hızları korunur.

HQ dükkânı tek basışla gezinir. Aynı yönün diğer tuşu basılıyken ikinci eş tuşa basmak ek adım üretmez. Uçuş ve nişan tuş basılı kaldığı sürece işler. Bağlanma veya uçuşa dönüş sırasında taşınan tuşlar, bırakılana kadar yeni bağlamda hareket ya da nişan başlatmaz. Pause ve giriş kilitleri etkileşimleri kendi mevcut koşullarına göre bloke eder.

| İncelenen bağlam | Campaign’deki davranış |
| --- | --- |
| Air Tender ve bina taşıma | Serbest uçuş, dock yaklaşması, gemiden ayrılma sonrası uçuş ve bina taşırken dört yön iki klavye grubuyla çalışır. Space ile dock/inşa, X ile iptal korunur. |
| Kapalı HQ rıhtımı | İlk girişte veya dükkân açılmamışken birleşik yön girdisi mevcut ayrılma animasyonunu başlatır. X de ayrılır, Space dükkânı açar. |
| HQ Card Shop | A/← önceki, D/→ sonraki slotu seçer. W/↑ ve S/↓ dükkânda yeni bir işlev almaz. Space satın alır ve mevcut taşıma akışını başlatır. X çıkar. |
| Cannon Tower ve Shield Tower | Dock edilmişken iki grup mevcut nişan eksenlerine gider. Space mevcut atış/kullanım eylemini, X ayrılmayı ve Left Shift yükseltmeyi korur. Ayrılınca yönler yeniden uçuşu yönetir. |
| Card Selection | Mevcut tek oyunculu `ScreenRouter.ReadArmies` dört yönü iki gruptan okur. First Voyage, Card Selection’ı mevcut akışında atlar. |
| Campaign World Map | Harita gemisi dört yönde zaten eşdeğer girdileri okur. |
| Main Menu ve Settings | EventSystem’in `UI/Navigate` eylemi, aynı 2D Vector bileşiğinde her yöne iki tuş bağlar. |
| Level Objective ve Play/Skip Tutorial | Mevcut seçimde W/↑ ve A/← Play, S/↓ ve D/→ Skip yönündedir. |
| Pause Menu ve Confirmation Dialog | Pause’da W/↑ ve S/↓, onay ekranında A/← ve D/→ mevcut seçim işlevlerini sürdürür. |
| Battle Result Overlay | W/↑ ve S/↓ mevcut sonuç menüsünde eşdeğerdir. |
| Story Dialogue ve contextual prompt’lar | İlerleme, atlama ve gösterilen bağımsız eylem tuşları mevcut girdilerini kullanır. Prompt’lar aktif etkileşim bağlamından beslenir. |
| Input Action Asset ve ağ | `InputSystem_Actions.inputactions` içindeki klavye eşlemeleri incelendi. Campaign uçuşu ve bağlamsal eylemler doğrudan klavye okuyucusunu, menüler mevcut Navigate eylemini kullanır. Ağ girdisi, oyuncu koltuğu ve otorite yönlendirmesi korunur. |

## Tutorial ve dosyalar

T01 ve T11, dört WASD keycap’inin yanında dört yönü gösterir. HQ dükkânı açıkken T03, T04.2, T05 ve T08’de A/D ile sol/sağ ok keycap’leri gösterilir ve Space satın alma eylemi olarak kalır. Dükkân kapalıyken adım mevcut yaklaşma/dock yönlendirmesini gösterir. Yerleştirme ve iptal adımlarındaki Space ve X, bağlama göre gösterilmeye devam eder. T01 notu yön girdisi veya X ile kapalı rıhtımdan ayrılmayı belirtir. Mevcut keycap sprite’ı ve hedef oku geometrisi kullanılır. Tutorial eşikleri, gerçek gameplay olayları ve aşama geçişleri korunur.

| Dosya | Kapsam |
| --- | --- |
| `BattleSessionBootstrap.cs`, `ZeppelinLocalInput.cs`, `ZeppelinTowerController.cs` | Campaign koltuğu, ortak yön okuması, bağlamsal basış ve geçiş koruması. |
| `TutorialHUD.cs`, `CampaignTutorialPresentation.json` | Aşamanın tuş listesinden yön alternatiflerini gösterme ve rıhtımdan ayrılma notu. |
| `OfflineMatchIntegrationTests.TutorialRuntime.cs` | Yön tuşlu tam rota, kontekst geçişleri, karma tuşlar ve yerel PvP izolasyonu. |
| `Development_Roadmap.md`, `REV_003_Campaign_Control_Improvement.md` | REV-003’ün açık durumu, R1 ve ilk raporun tarihsel kapsamı. |

## Odaklı doğrulama

Unity 6000.3.26f1’de üç odaklı PlayMode senaryosu geçti.

| Senaryo | Sonuç |
| --- | --- |
| `CampaignTutorialArrowKeysThroughFreeCombat` | Main Menu → Campaign → First Voyage → T01–T14 tamamlandı. Test WASD kullanmadı. Air Tender’ı gerçek klavye girdisiyle sürdü, ↑ ile HQ’dan ayrıldı, ←/→ ile kart seçti ve iki Territory Balloon, Mining Camp ile Cannon Tower’ı taşıyıp yerleştirdi. Maden ödemesini bekledi. Cannon Tower’a bağlandı, X ile ayrıldı, yeniden bağlandı, ← ile nişan aldı ve gerçek atışla Free Combat’a geçti. Atış sonrası ↑ ile uçuşu doğruladı. T01, kart seçimi ve T11 yön keycap’lerinin panel içinde bulunduğunu kontrol etti. |
| `CampaignMovementAlternativesAndLocalPvpIsolation` | Karma ve çapraz girdiler, aynı yönde tek sonuç, karşıt yönler, Dialogue/Objective/Pause/sonuç kilitleri ve dock sırasında taşınan tuşlar doğrulandı. HQ Shop’ta D + → bir slot ilerletti. A basılıyken ← ek bir adım üretmedi. Competitive_01’de eşzamanlı D ve ↑ girdileri sırasıyla yalnızca P1 ve P2’ye ulaştı. |
| `CampaignTutorialRuntimeRouteAndReplay` | WASD ile hareket, kart seçimi, top nişanı ve gerçek ateşleme ile tutorial tamamlandı. Mevcut yeniden oynama ve toparlanma senaryoları geçti. |

Ok tuşlu rota pilotu sahnede yalnızca klavye olaylarıyla hareket ettirdi. Test amaçlı konum ataması veya yapay başarı olayı kullanılmadı. Cannon Tower için ilk testte sabit nokta varsayımı mevcut geçerli düğüm listesine uymadı. Test, canlı listede hedef x değerine en yakın geçerli düğümü kullanacak şekilde düzeltildi ve tek başına yeniden çalıştırıldı. Başarılı koşularda beklenmeyen oyun zamanı exception’ı görülmedi.

Shield Tower ve First Voyage’da atlanan Card Selection, mevcut bağlama ve girdi zincirine göre kaynak koddan doğrulandı. Ayrı Skirmish oturumu ve canlı iki bilgisayarlı Steam testi yapılmadı. Tam regresyon ve Windows build çalıştırılmadı. REV-003 ve R1 manuel kabulü açık.

## Manuel kabul

1. Main Menu → Campaign → First Voyage üzerinden girin. Kapalı HQ rıhtımından ↑ ile ayrılın ve WASD kullanmadan tekrar HQ’ya dönüp Space ile bağlanın.
2. Dükkânda ←/→ ile kart seçin. D ve → aynı anda basıldığında tek slot ilerleyin. İki Territory Balloon, Mining Camp ve Cannon Tower’ı yön tuşlarıyla taşıyıp Space ile yerleştirin.
3. Cannon Tower’a bağlanın, yön tuşlarıyla nişan alın, X ile ayrılıp yeniden bağlanın. Space ile ateşleyerek Free Combat’a geçin. Pause ve Resume sırasında basılı kalan yön tuşunun arka planda hareket üretmediğini kontrol edin.
4. Competitive_01 yerel PvP’de P1’in WASD ve P2’nin yön tuşlarını bağımsız kullandığını doğrulayın.
