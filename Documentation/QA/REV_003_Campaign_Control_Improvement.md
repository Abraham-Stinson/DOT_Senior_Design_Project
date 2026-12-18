# REV-003 — Campaign Control Improvement

Bu rapor ilk uygulamayı kaydeder. Manuel kabulde tespit edilen eksikler ve güncel kontrol davranışı R1 raporunda yer alır. [REV-003-R1 teknik raporu](REV_003_R1_Full_Campaign_Directional_Input_Parity.md)

Campaign’da oyuncunun Air Tender’ı **WASD**, **yön tuşları** veya bu iki grubun birleşimiyle hareket eder. Bu alternatifler yalnızca Campaign’deki insan oyuncunun yerel uçuş girdisine bağlanır.

| Yön | Tuşlar |
| --- | --- |
| Yukarı | W veya ↑ |
| Aşağı | S veya ↓ |
| Sol | A veya ← |
| Sağ | D veya → |

## Girdi yönlendirmesi

`BattleSessionBootstrap`, Campaign ve yerel oyuncu koltuğu eşleştiğinde `ZeppelinLocalInput` için iki grubu etkinleştirir. Uçuş girdisi mevcut Input System üzerinden `Keyboard.current` ile okunur. Sınıf mevcut legacy giriş dalını da aynı kuralla destekler. Her yön iki tuşundan biri basılıyken bir kez sayılır. Karşıt yönler birbirini götürür. Örneğin W + → çapraz hareket üretir, W + ↑ tek yukarı girdisi üretir, W + ↓ dikey girdiyi sıfırlar. `ZeppelinMotor` mevcut vektör sınırlamasını, hareket hızını, fizik ve harita sınırlarını korur.

Competitive_01 yerel PvP’de P1 WASD, P2 yön tuşları kullanır. Skirmish ve Multiplayer mevcut girdi yollarını kullanır. `InputSystem_Actions.inputactions`, ağ girdisi ve otoritesi, sahneler ve prefablar bu revizyonda düzenlenmedi.

HQ bağlanma, kart seçme ve satın alma, taşıma, inşa ve iptal, topa bağlanma, nişan ve ateşleme, upgrade, Hold to Sell ve Leave kendi mevcut eylem bağlamlarını kullanır. Örneğin Campaign HQ Shop’ta kart seçimi A/D, satın alma Space, çıkış X ile sürer. Topa bağlanıldığında nişan mevcut WASD hattında kalır. Yön tuşları menülerde mevcut gezinme görevini sürdürür.

Giriş sekansı, Pause, HQ ve topa bağlanma ile maç sonucu mevcut uçuş kilitlerini kullanır. Campaign uçuş bileşeni tekrar etkinleştirildiğinde o anda basılı olan her hareket tuşunu kendi bırakılışına kadar bekletir. Diğer kontrol grubundaki yeni bir basış kullanılabilir. Pause Menu ayrıca mevcut hareket tuşu bırakma kontrolünü kullanır.

## Tutorial T01

**Move your Air Tender.** metninin altında iki grup tek satırda gösterilir. WASD ve yön tuşları altın keycap’lerde yer alır, ortada **OR** bulunur. Nunito atlasında ilgili ok glifleri bulunmadığı için yön işaretleri mevcut `ObjectiveTargetArrow` geometrisiyle çizilir. Keycap yüzeyi `TutorialHUD` prefabındaki mevcut dilimli sprite’tan alınır. Sonraki aşamalar kendi tuşlarını göstermeye devam eder.

T01 aynı **1,5 dünya birimi** kontrollü hareket eşiğini ve `ZeppelinMotor.ControlledDistance` olayını kullanır. WASD veya yön tuşlarıyla oluşan gerçek hareket ilerlemeyi sağlar. Ekrandaki bir tuşa basılmış olması tek başına tamamlanma sayılmaz.

## Değişiklikler

| Dosya | Kapsam |
| --- | --- |
| `Assets/Gameplay/Scripts/Core/BattleSessionBootstrap.cs` | Campaign oyuncu koltuğunda hareket alternatiflerini etkinleştirme. |
| `Assets/Gameplay/Scripts/Zeppelin/ZeppelinLocalInput.cs` | Yön birleştirme ve uçuşa dönüşte basılı tuş koruması. |
| `Assets/UI/Runtime/CampaignTutorialSession.cs` ve `Assets/UI/Runtime/TutorialHUD.cs` | İkinci hareket grubunu yalnızca T01’de gösterme. |
| `Assets/UI/Editor/CampaignTutorialPreview.cs` | T01 editör önizlemesinde aynı gösterimi kullanma. |
| `Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.TutorialRuntime.cs` | Campaign, yerel PvP ve tutorial bağlamı kontrolleri. |
| `Documentation/Development_Roadmap.md` | REV-003 ve REV-004-A/B sırası ile Enemy AI’nin ötelenmesi. |

## Odaklı doğrulama

Unity 6000.3.26f1’de iki odaklı PlayMode senaryosu başarılı oldu. Doğrulama gerçek Main Menu → Campaign → First Voyage akışından başlatıldı.

| Senaryo | Sonuç |
| --- | --- |
| `CampaignMovementAlternativesAndLocalPvpIsolation` | T01 yalnızca ↑ ile tamamlandı. Dört yön tuşu, WASD ile karma çapraz hareket, aynı yön ve karşıt yön birleşimleri motor girdisinden kontrol edildi. Dialogue, Objective, Pause ve mağlubiyet ekranında Air Tender’ın konumu sabit kaldı. HQ’dan ayrılışta ve Pause’dan dönüşte basılı kalan yön tuşu hareket üretmedi. Competitive_01’de eşzamanlı D ve ↑ girdisi sırasıyla yalnızca P1 ve P2’yi yönetti. |
| `CampaignTutorialRuntimeRouteAndReplay` | T01 yalnızca W ile tamamlandı. Sonraki tutorial adımları gerçek satın alma, taşıma, yerleştirme, maden ödemesi, Cannon Tower docking, nişan ve atış ile Free Combat’a ulaştı. Yön tuşlarının Campaign HQ Shop’ta seçimi ve dock edilmiş Cannon Tower’da nişan açısını değiştirmediği ayrıca kontrol edildi. |

Game View’da **1280 × 720**, **1920 × 1080** ve **2560 × 1440** boyutlarında T01 etiketleri, dört yön ikonu ve panel sınırları kontrol edildi. Panel, altın göstergesi ve Live Challenge Tracker ile çakışmadı. [1920 × 1080 First Voyage Game View](../Art/REV_003_Campaign_Controls/01_Tutorial_Movement_1920x1080.png)

Başarılı PlayMode koşularında beklenmeyen oyun zamanı hatası görülmedi. İlk görsel kontrolde geçici test yardımcısı altın göstergesini yanlış nesne adıyla aradığı için durdu. Yardımcı, sahnedeki `Wallet` adını kullanacak şekilde düzeltildi ve yalnızca ilgili test yeniden çalıştırıldı. Unity lisans ve Steam başlangıç uyarıları görüldü. Canlı iki bilgisayarlı Steam testi, ayrı Skirmish oturumu, tam regresyon ve Windows build çalıştırılmadı. EditMode testi eklenmedi.

## Manuel kabul

1. **Main Menu → Campaign → First Voyage** üzerinden başlayın. Objective onayından sonraki T01 adımında iki tuş grubunu kontrol edin. Gemiye bağlı başlarsanız X ile ayrılın.
2. T01’i yalnızca yön tuşlarıyla tamamlayın. Restart ile aynı adımı yalnızca WASD kullanarak tamamlayın. Serbest uçuşta W + → ve W + ↑ kombinasyonlarını karşılaştırın, ardından W + ↓ ile karşıt yönleri deneyin.
3. Pause sırasında yön tuşlarıyla menüde gezinin. Resume sırasında yön tuşunu basılı tutun ve tuş bırakılana kadar Air Tender’ın hareket etmediğini gözlemleyin.
4. HQ Shop’ta A/D ile kart seçin. Sonraki tutorial adımlarında bina satın alın, yerleştirin ve Cannon Tower’da WASD ile nişan alıp Space ile ateşleyin.
5. Competitive_01 yerel PvP’de farklı klavye gruplarıyla iki oyuncunun bağımsız hareket ettiğini kontrol edin.
