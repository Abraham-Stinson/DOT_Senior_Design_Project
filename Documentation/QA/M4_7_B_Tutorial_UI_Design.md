# M4.7-B — Campaign Tutorial UI Design

M4.7-A tasarım kabulü kaydedildi. First Voyage’un varsayılan öğretici rotasında T04.1 ilk Territory Balloon’u yerleştirir, T04.2 ikinci balonu satın alır, T04.3 altın yatağına doğru genişler. İki balon, Mining Camp ve Cannon Tower toplam 100 G tutar. Gelecekteki başarı kontrolü, cevhere erişim sağlayan alternatif geçerli rotaları da kabul eder. [Teknik tasarım](../Design/M4_7_A_Campaign_Tutorial_Design.md) · [Yol haritası](../Development_Roadmap.md)

## Prefab ve görünüm

`TutorialHUD.prefab` altında `Panel → Title, Content → InstructionText, OptionalSecondaryText, KeycapGroup` ve ayrı `TutorialTargetIndicator → WorldTargetArrow, TutorialCardHighlight` bulunur. Panel 1920 × 1080 referansında üst ortada, 520 px genişliğinde ve üst kenardan 24 px içeridedir. Yükseklik içerikle 110–180 px arasında değişir. Yatay boşluk 24 px. Başlık alanı Pirata One satır yüksekliği için 52 px, alt iç boşluk 12 px. Keycap veya ikinci satır kullanılmıyorsa o alan kaldırılır. `TutorialReplayChoice.prefab` iki 234 × 52 px ortak Primary Menu Button örneğini kullanır.

Panel `UI_Button_Normal` lacivert 9-slice sprite’ını, tuşlar contextual HUD’daki `UI_Button_Selected` sprite’ını kullanır. Panel lacivert `#1E4056`, açıklama krem `#FFF4DE`, başlık ve vurgu altın `#F4CA70`, keycap metni koyu lacivert `#19384C`. Pasif durum için mevcut tasarım sistemi `#70838D` değerini sağlar. Başlık Pirata One 32 px, ana metin Nunito Bold 24 px, yardımcı metin ve keycap Nunito ExtraBold 17 px. Odağın rengi ve basılı durum ortak buton tasarımından gelir. Panel, tuş göstergeleri ve vurgular fare raycast’i almaz.

Panel açılışı ve kapanışı 0,20 sn. Metin geçişi 0,15 sn boyunca eski içeriği söndürüp yeni içeriği açar. Panel üst kenarda sabit kalır. Hedef oku mevcut `ObjectiveTargetArrow` geometrisini 38 × 42 px koyu konturlu altın görünümle kullanır. Hareketi 7 px genlikli, 0,9 sn periyotlu. Görsel askıya alma noktası paneli, oku ve animasyon zamanını yönetir. Gameplay Pause bağlantısı sonraki aşamaya aittir.

## Gösterilen İngilizce metinler

| Aşama | Metin | Gösterilen tuşlar |
| --- | --- | --- |
| T01 | Move your Air Tender. | W, A, S, D. Bağlı oyuncu için X ile ayrılma yardım metni. |
| T02 | Return to your ship and dock. | Space |
| T03 | Purchase a Territory Balloon. | Dükkân açıkken A, D, Space. Kapalıyken Space. |
| T04.1 | Place your Territory Balloon to expand your territory. | Space. İstenirse X ile taşıma iptali. |
| T04.2 | Return to your ship and purchase another Territory Balloon. | Dükkân açıkken A, D, Space. Kapalıyken Space. |
| T04.3 | Expand your territory towards the gold deposit. | Space. İstenirse X ile taşıma iptali. |
| T05 | Purchase a Mining Camp. | Dükkân açıkken A, D, Space. Kapalıyken Space. |
| T06 | Build the Mining Camp on the gold deposit. | Space |
| T07 | Mining Camps generate additional gold. | — |
| T08 | Purchase a Cannon Tower. | Dükkân açıkken A, D, Space. Kapalıyken Space. |
| T09 | Place your Cannon Tower within your territory. | Space. İstenirse X ile taşıma iptali. |
| T10 | Dock at your Cannon Tower. | Space |
| T11 | Adjust the cannon's firing angle. | W, A, S, D |
| T12 | Fire your cannon. | Space |
| T13 | You're ready, Captain! | — |
| T14 | Destroy the enemy ship! | Mevcut serbest savaş hedefi. Tutorial paneli kapanır. |

## Hedefler, Speed ve tekrar oynama

- Dünya oku kendisine verilen gerçek Transform’u gameplay kamerası üzerinden Canvas’a projeler. Kurtarılamayan, yok edilen, ekran dışındaki veya geçersiz hedef güvenli şekilde gizlenir. Editor önizlemesi oyuncunun HQ’sunu, batıdaki altın yatağını ve kurulu yerel topu kullanır.
- Placement önizlemesi kabul edilen konuma yakın mevcut çizilmiş geçerli marker’ı izler. Taşıma ve geçerli marker gerekir. Altın yatağı görünümünde geçerli maden marker’ı hazır oluncaya kadar gerçek cevher işaretlenebilir. İşaretler mevcut grid, support ve yerleşim onayına müdahale etmez. Gelecekteki dinamik hedef seçimi M4.7-C/D’ye aittir.
- Kart vurgusu gerçek slot RectTransform’unu izleyen dört ince altın kenardan oluşur. Kenar mevcut kartın dışına taşırılır. Dükkân kapanınca gizlenir. Normal kart seçimi, artwork, satın alma ve kullanılabilirlik kendi mevcut akışında kalır.
- Speed satırındaki görsel kip, mevcut süre sınırını aynı sağ alanda `05:00 · Paused` olarak gösterir. Kompakt değer 16 px. Önizleme bitince sayaç güncel canlı süreyi gösterir. Bekleme görünümü gerçek saati, evaluator’ı veya Battle Result verisini durdurmaz. Victory ve Survival satırları kendi sunumlarını kullanır.
- Replay önizlemesi Objective’nin mevcut Continue satırının konumunda **Play Tutorial** ve **Skip Tutorial** seçeneklerini gösterir. Varsayılan altın vurgu Skip Tutorial’dadır. İlk Objective ekranı normal akışta mevcut görünümü kullanır. Bu seçenekler henüz seçim işlemi veya tamamlanma kaydı oluşturmaz.

## Dosyalar ve kapsam

- `TutorialHUD.prefab`, `TutorialReplayChoice.prefab` ve `TutorialHUD.cs`, `TutorialTargetIndicator.cs`, `TutorialReplayChoice.cs` ortak sunum altyapısıdır. `CampaignTutorialPresentation.json` İngilizce metinleri, gösterge verisini ve önizleme hedeflerini taşır.
- `CampaignTutorialPreview.cs`, PlayMode geliştirici önizlemesini sağlar. `BattlePresentation.cs` görünür kart ankrajını salt okunur olarak verir ve `LiveChallengeTracker.cs` ile birlikte bekleme görünümünü açıp kapatan noktayı ekler.
- M4.7-C, durum makinesi ve gerçek tekrar/atlama tercihini kuracak. M4.7-D, gerçek başarı olaylarını, hedef çözümünü ve ortak Speed zaman referansını bağlayacak. Sahne, terrain ve ekonomide tasarım değişikliği yapılmadı.

## Odaklı doğrulama

Grafik etkin Unity PlayMode kontrolü **1/1 geçti**. Gerçek Main Menu → Campaign → First Voyage akışında Objective seçim önizlemesi, hareket keycap’leri, HQ hedefi, başka bir kart seçiliyken Territory Balloon vurgusu, taşıma sırasında geçerli düğüm, iki gerçek balonun ardından altın yatağı, kurulu topu izleyen ok, hedef imhasında gizlenme, T13 bildirimi ve T14 kapanışı sınandı. Speed bekleme görünümü sırasında aktif maç saati ilerlemeye devam etti. Önizleme kapanınca canlı Speed değeri geri geldi ve bölüm tamamlama kaydı değişmedi.

1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View ölçülerinde panelin üst orta hizası, Gold Indicator ve Challenge Tracker ayrımı ve metin sınırları kontrol edildi. T01–T13 açıklamaları 1920 × 1080’de tek tek sınandı. Beş istenen görüntü gerçek Game View’dan 1920 × 1080 olarak alındı. Son koşuda beklenmeyen çalışma zamanı exception sayısı **0**. Çevrimdışı Steam başlatma uyarısı ve Unity lisans bildirimi görüldü. Odaklı kontrol geçici doğrulama projesinde çalıştırıldı.

[Hareket](../Art/M4_7_B_Tutorial_UI/01_Movement_1920x1080.png) · [HQ kartı](../Art/M4_7_B_Tutorial_UI/02_HQ_Card_Highlight_1920x1080.png) · [Balon yerleşimi](../Art/M4_7_B_Tutorial_UI/03_Territory_Placement_1920x1080.png) · [Altın yatağı](../Art/M4_7_B_Tutorial_UI/04_Gold_Deposit_Target_1920x1080.png) · [Objective seçenekleri](../Art/M4_7_B_Tutorial_UI/05_Tutorial_Replay_Choice_1920x1080.png)

## Manuel görsel kabul

1. Unity PlayMode’da Main Menu → Campaign → First Voyage akışıyla Objective’e ulaşın. `Tools → UI → Preview Campaign Tutorial` penceresinde **Show Objective replay choices** ile iki seçeneği kontrol edin. **Close preview** ile mevcut Continue satırına dönün ve maça geçin.
2. Pencerede T01’i seçip **Show tutorial view** düğmesini kullanın. Üst orta paneli, dört hareket tuşunu ve isteğe bağlı **Preview Speed waiting** görünümünü kontrol edin. T02’de gerçek HQ üzerinde oku gözleyin.
3. HQ dükkânını gerçek girdilerle açın. T03, T05 ve T08’de kartın dış vurgusunun seçim odağından bağımsız olduğunu kontrol edin. Bir balon taşıyıp T04.1’de `(−7, −2)` düğümünü, T04.3’te ikinci konumu inceleyin. T06 gerçek batı cevherini gösterir. Çalışan bir Cannon Tower’dan sonra T10 ile top okunu kontrol edin.
4. T13 tamamlanma metnini, T14 panel kapanışını ve **Close preview** sonrasında canlı Speed değerini kontrol edin.
