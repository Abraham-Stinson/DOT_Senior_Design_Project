# M4.3-B — Campaign Story Dialogue

## Sunum

Campaign_01’in mevcut Versus bekleme süresinin ardından iki filo ve VS, 0,25 saniyede birlikte söner. Oyun görüntüsü, 0,60 karartma ve 170 px sinematik bantlar sabit kalır. Diyalog ile göstergeler 0,20 saniyede görünür. Ek diyalog çerçevesi veya portre yoktur.

Alt bantta merkezlenmiş altın konuşmacı adı **Nunito ExtraBold**, krem diyalog metni **Nunito Bold** kullanır. Sağda **[Space] Next**, üst bandın ortasında **[Shift] Skip Cutscene** bulunur. Bunlar fare girdisi almayan Nunito göstergeleridir. Letterbox ve Versus mevcut paleti ve font assetlerini kullanmaya devam eder.

## Metin ve girdi

`CampaignIntroduction`, satırın tamamını TMP’ye verip yerleşimi bir kez hesaplar. Ölçeklenmemiş zamanla `maxVisibleCharacters` ilerler. Varsayılan hız saniyede **40 karakter**. Rich Text biçimlendirme etiketleri süreye eklenmez. Metin kaydırma ve otomatik boyutlandırma bant genişliğine uyar. Çok uzun içerik, minimum puntoya sığmadığında ellipsis ile kesilir.

- **Space** devam eden satırı tamamlar. Yeni bir Space basışı, tamamlanmış satırdan sonraki satıra geçer. Son satır tamamen görünürken Space kapanışı başlatır. Basılı tutma yeni bir onay üretmez.
- **Sol veya Sağ Shift** diyalog sekansını atlar. Space ile aynı karede Shift önceliklidir. Her iki yol göstergeleri kapatan aynı tamamlama yoluna gider.
- **Enter** Campaign haritasında mevcut bölüm onayını sürdürür. Hikâye satırları Space ile ilerletilir.

Inspector alanları `Versus Exit Duration`, `Dialogue Fade Duration`, `Typewriter Characters Per Second`, `Dialogue Text Color` ve `Speaker Name Color` değerleridir.

## Veri ve başlangıç kapısı

`PreviewCatalog.asset` içindeki her `CampaignDialogueLine`, konuşmacı kimliği, görünen ad, mevcut metin ve sol/sağ taraf taşır. Mevcut iki satır korunur. **Pirate Captain** ve **Prince** adları ile hikâye metni geçici içeriktir. Mevcut sunum iki taraf için de merkezlenir.

Maç başlangıç kilidi diyalog ve letterbox kapanışı boyunca açılamaz. `ScreenRouter.OnCampaignLetterboxClosed`, gelecekte Objective & Challenges ekranının araya gireceği noktadır. Normal tamamlama ve atlama buraya aynı yoldan gelir. Bugünkü akış kapanıştan sonra mevcut Campaign_01 maçını başlatır.

Değişiklikler `BattleIntroduction.prefab`, `CampaignIntroduction.cs`, `ScreenRouter.cs`, `PreviewCatalog.cs` ve `PreviewCatalog.asset` dosyalarındadır. Mevcut MainMenu bağlantısı ve gameplay başlangıç servisi yeniden kullanılır.

## İlk sürüm sonrası zorunlu revizyon

Karakter konseptleri ve özgün portreler üretildikten sonra Versus ve Dialogue güncellenecek. Diyalogda oyuncu solda, düşman sağda ve ikisi de görünür olacak. Konuşmacının adı ve paneli aktif tarafa geçecek, konuşan karakter vurgulanabilecek ve dinleyen karakter hafifçe karartılabilecek. Letterbox ile Space ve Shift davranışı korunacak. [Yol haritası](../Development_Roadmap.md) · [İlk sürüm sonrası zorunlu revizyon listesi](Post_Release_Required_Revisions.md)

## Doğrulama

Unity 6000.3.26f1 ile gerçek MainMenu ve Campaign_01 üzerinde odaklı PlayMode **5/5** geçti. Testler Enter/Space ile First Voyage girişini, kart seçiminin atlanmasını, Versus çıkışını, Space’in tamamlama ve ilerletme ayrımını, basılı Space’i, her iki Shift’i, Shift ve Space birlikteyken önceliği ve yeni girişte ilk satırın sıfırlanmasını kapsadı. Türkçe harfler ve Rich Text içeren çok satırlı bir örnekte satır sayısı yazım sırasında sabit kaldı. Diyalog boyunca hareket, altın, hasar ve HUD kilidi doğrulandı. Son yerleşim kontrolü **1/1** geçti ve üst göstergenin tek satıra sığdığı doğrulandı.

Beklenmeyen runtime exception veya C# derleme hatası görülmedi. Steam kapalı uyarısı yerel koşuları etkilemedi. [1920 × 1080 Story Dialogue Game View](../Art/M4_3_B_Campaign_Story_Dialogue/01_Story_Dialogue.png)

## Manuel kabul

1. MainMenu → Campaign → First Voyage üzerinden açın. Versus sönüp ilk satır yazılırken barların konumunu ve göstergelerin belirmesini kontrol edin.
2. Yazım sürerken Space’i basılı tutun. Mevcut satır tamamlanmalı. Bırakıp tekrar basınca ikinci satır yazılmalı.
3. Normal bitirme, Sol Shift ve Sağ Shift ile Space’i aynı anda basma senaryolarını ayrı girişlerde deneyin. Göstergeler kapanmalı ve HUD ancak barlar dışarı çıktığında görünmeli.
4. Campaign’e yeniden girişte ilk konuşmacı ve ilk satırın baştan başladığını kontrol edin.
