# M4.8-C2-R1 — Battle Preparation görsel ve etkileşim revizyonu

İlk tasarımın kullanıcı kabulünde fazla kurumsal bulunması üzerine ekran yerleşimi yeniden ele alındı. Bu teslim, Editor Game View önizlemesidir. Canlı Battle Preparation entegrasyonu görsel kabul sonrasında M4.8-C3 kapsamındadır.

Kullanıcının paylaştığı üç Cannon Brawl görselinden oyuncu başına Selected ve Choices ayrımı, odaktaki karta yakın komut, takılı kartta yeşil onay ve kart odağını izleyen alt bilgi alanı referans alındı. R1 görünümü kendi Competitive_01 sahne görüntümüzü, takım portrelerini, Pirata One ve Nunito'yu, yuvarlatılmış mavi ve kırmızı başlıkları ve sade krem tepsileri kullanır. Referanstaki kartlar, dokular, çerçeveler, karakterler ve istatistikler aktarılmadı.

## Görsel ve etkileşim kararları

- Arka plan, gerçek Competitive_01 sahnesinden alınmış mevcut HUD'suz Skirmish harita görüntüsüdür. Terrain, deniz, çevre ve iki HQ gemisi aynı kompozisyonda yer alır. Tam harita görünümünde oyuncu panelleri kaldırılır. Editor aracı Edit Mode'dan açılırken boş örnek sahneyle başlar ve statik harita gösterir.
- Local PvP panelleri eşit **740 × 814 px**. Ayrı mavi ve kırmızı başlıklar, krem Selected tepsisi, ton farkıyla ayrılan Choices alanı ve açık bilgi yüzeyi kullanılır. Battle vs AI aynı paneli merkeze alır. Pirata One, Nunito ve mevcut Primary Menu Button korunur.
- Selected tepsisi beş **118 × 149 px** Standard kart kullanır. Choices mevcut katalogda altı **106 × 133 px** kartı tek satırda gösterir. Birden fazla satır oluşursa önizleme, odaklanan kartın satırını gösterir. Mevcut katalog görünümünde sayfalama ve scroll göstergesi yoktur.
- Focus kartı **%9** büyütür ve mevcut altın çerçeveyi kullanır. Kartın slot ölçüsü değişmez. PICK ve UNPICK mevcut komut plakası ve keycap görselleriyle kart sırasının altına, panel sınırları içinde yerleşir. Equipped portre hafif koyulaşır ve yeşil onay alır. Locked kart mevcut kilidi daha büyük gösterir, koşulu korur ve PICK komutu göstermez. Fixed kartta UNPICK gösterilmez. HQ Shop görünümü bu Editor bileşenini kullanmaz.
- Bilgi bölümü takım portresi, katalog adı ve açıklaması, maliyet ve yalnızca ilgili istatistiklerden oluşur. Level 1–3 değerleri sağlık, hasar, cooldown veya kalkan katmanı gibi ölçütlere göre aynı satırda gruplanır. Upgrade maliyeti ve unlock eşiği mevcut veri kaynaklarından okunur.
- Bekleyen P2 için kırmızı başlık ve krem iç yüzey içinde kontrolcü simgesi ve A yönlendirmesi bulunur. Ortak klavye Editor senaryosu ayrıca seçilebilir. READY ve BACK panel altında, ortak FIGHT ekran merkezindedir.

## Değiştirilen dosyalar

| Dosya | Değişiklik |
| --- | --- |
| `Assets/UI/Editor/BattlePreparationVisualPreview.cs` | Takım panelleri, PreviewCatalog ve Standard kart sunumu, odak ayrıntıları ve tam harita önizlemesi |
| `Assets/UI/Editor/PirateGame.UI.Editor.asmdef` | Z basılı tutma önizlemesi için Editor derlemesine Input System referansı |
| `Documentation/Development_Roadmap.md` | İlk C2 kabul durumu, R1 görsel kabul kapısı ve C3 sırası |

Önizleme, Map Selection prefabındaki gerçek harita kaydının sprite'ını, mevcut Standard kart ve Primary Menu Button prefablarını ve Gameplay Presentation Theme komut görsellerini kullanır. Kart işaretleri ve bağlantı simgesi önizleme sırasında oluşturulur. C1 cihaz ataması, canlı Battle Preparation, Compact HQ Shop, fiyatlar ve unlock kuralları kendi mevcut akışlarında kalır.

## Unity Game View doğrulaması

Unity 6000.3.26f1 Editor Play Mode'da sekiz teslim durumu ve Shared Keyboard görünümü 1280 × 720, 1920 × 1080 ve 2560 × 1440 çözünürlüklerde kontrol edildi. **27 yerleşim kontrolünde TMP metin taşması veya kırpılması saptanmadı.** Görsel kontrolde odak kartının komşu kartlara taşmadığı, PICK ve UNPICK komutlarının tepsinin içinde kaldığı ve kilit koşulunun kart üzerinde okunduğu görüldü. Unity Input System test klavyesinde Z basılı tutulduğunda iki panel gizlendi, bırakıldığında aynı seçim görünümü geri geldi. Aşağıdaki görüntüler 1920 × 1080 Game View kayıtlarıdır.

| Ekran durumu | Game View |
| --- | --- |
| Local PvP, ikinci kontrolcü bekleniyor | [01 — Kontrolcü bekleme](../Art/M4_8_C2_R1_Battle_Preparation/01_Local_PvP_Waiting_For_Controller.png) |
| Local PvP, alınabilir kart odakta | [02 — PICK](../Art/M4_8_C2_R1_Battle_Preparation/02_Local_PvP_Available_Card_Focused.png) |
| Local PvP, takılı kart odakta | [03 — UNPICK](../Art/M4_8_C2_R1_Battle_Preparation/03_Local_PvP_Equipped_Card_Focused.png) |
| Local PvP, kilitli kart odakta | [04 — Kilit ve açılma koşulu](../Art/M4_8_C2_R1_Battle_Preparation/04_Local_PvP_Locked_Card_Focused.png) |
| Local PvP, iki oyuncu kart seçiyor | [05 — İki takım](../Art/M4_8_C2_R1_Battle_Preparation/05_Local_PvP_Both_Players_Selecting.png) |
| Local PvP, iki oyuncu hazır | [06 — READY ve FIGHT](../Art/M4_8_C2_R1_Battle_Preparation/06_Local_PvP_Both_Players_Ready.png) |
| Battle vs AI, tek oyuncu kart seçiyor | [07 — Battle vs AI](../Art/M4_8_C2_R1_Battle_Preparation/07_Battle_vs_AI_Card_Selection.png) |
| Paneller gizliyken seçilmiş harita | [08 — Tam harita](../Art/M4_8_C2_R1_Battle_Preparation/08_Full_Map_Preview.png) |

## Açık QA maddeleri

- Fiziksel gamepad ile Local PvP kabulü M4.8-C1 için açık. Önizleme, kontrolcü bağlantısını simüle eden görsel durumları gösterir.
- M4.8-C1 öncesinde de yeniden üretilen Campaign Replay zaman aşımı açık. [Cihaz ayrımı raporu](M4_8_C1_Local_PvP_Input_Device_Separation.md)
- Canlı kart bağlama, klavyeyle ve atanmış cihazla gerçek kart işlemleri ve maç başlatma regresyonu M4.8-C3 kapsamında ele alınacak.
- Ayrı doğrulama projesinin Editor günlüğünde açılışta Unity Search dizinleme istisnası ve kapanışta iki `JobTempAlloc` uyarısı vardı. Oyun görünümü kontrollerinde önizleme kaynaklı istisna ve C# derleme hatası kaydedilmedi.

## Manuel görsel kabul

1. Unity'de **Tools → UI → Preview Battle Preparation** açın. Bir durum seçin ve **Show in Game View** düğmesine basın.
2. Available, Equipped ve Locked focus durumlarını karşılaştırın. **Player 1 detail** ve **Player 2 detail** alanlarından farklı binaları seçin. Katalog bilgileri ve portre focus edilen binayı izlemeli.
3. Game View odaktayken **Z** tuşuna basılı tutun. İki oyuncu paneli gizlenmeli ve tuş bırakılınca aynı önizleme geri dönmeli. **Selected Map** ile sabit tam harita durumunu, **Shared Keyboard** ile Editor bağlantı tasarımını inceleyin.
4. Üç hedef çözünürlükte kartları, komutları, bilgi alanını ve READY durumunu kontrol edin.
