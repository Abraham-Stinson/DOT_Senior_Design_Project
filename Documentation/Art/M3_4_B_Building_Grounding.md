# M3.4-B — Bina zemine oturma ve eğim hizalaması

Cannon Tower, Shield Tower ve Mining Camp için gerçek bina kökü Dynamic Surface Solver’ın hesapladığı taban etrafında dönüyor. Bu poz yerleştirme düğümünde, tam boy taşıma önizlemesinde, gerçek inşada ve yerleşmiş binada ortak kullanılıyor. Düğümü kaybeden yük dik serbest taşıma görünümüne dönüyor. Kalıcı harita verisi mevcut Level_01 test sahnesini kullanıyor.

## Yerleşim ve destek

- Solver, yedi örnekten hesapladığı yüzey doğrultusuna ayak izini izdüşürüyor. Ardışık temaslar aynı bağlı parçaya ait olmalı. Tabanın kesintisiz desteklenmeyen bölümü hesaba katılıyor ve üst gövde için maskede boşluk kontrolü yapılıyor. Dik veya yetersiz yüzey mevcut kırmızı X’i gösteriyor. Bu durum Level_01’in dik kıyısında önce hâkimiyet genişletmeyi gerektirebilir.
- Mining Camp, cevherin kendi altındaki gerçek terrain temasına bağlı poz alıyor. Sahiplenme ve üretim kontrolü, dönen kök yerine taban ankrajını kullanıyor. Testte eğimli maden senaryosu için mevcut bir cevher yalnızca PlayMode sırasında test konumuna taşındı.
- Ahşap takoz referansları üç prefabdan çıkarıldı. Taban sprite’ı üst birleşim noktası sabit kalacak biçimde hafifçe uzatılıyor. İnşadaki ölçekleme taban ankrajını merkez alıyor. Foreground grass kısmi örtüşme sağlıyor. Fiziksel destek ve hitbox tam gameplay ölçülerini kullanıyor.
- Kesikten sonra önce mevcut taban düzleminin desteği yeniden ölçülüyor. Yeterli destek kalırsa poz tutuluyor. Geçerli yakın yüzey için yeni poz aranıyor. Destek kaybında bina yatay taban konumunu koruyarak düşüyor. Bağlı zeminde **Ease Out** ile oturuyor. Geçişteki yeni kesik hedefi geçersiz kılarsa bina tekrar düşüyor. Ayrı terrain, ayrık parça ve terminal düşme kuralları uygulanıyor.

## Savaş ve ağ

Namlu ve çanak pivotlarının konumu bina köküyle ilerliyor. Nişan ve aktif kalkan yönü dünya uzayında kalıyor. Trajectory ve gerçek atış aynı muzzle konumunu kullanıyor. Kalkanın görsel yayı ile çarpışma geometrisi ortak origin üzerinden taşınıyor. Hitbox, docking ve etkileşim ankrajları bina kökünü izliyor. Sağlık etiketi, sayaç ve komut metinleri dünya uzayında yatay çiziliyor.

Host, oluşturma mesajında poz ve uygulanmış terrain sırasını gönderiyor. Konuk, ilgili sıra yerel terrain günlüğüne gelene kadar bu oluşturmayı bekletiyor. Sonraki hareket, rotasyon, oturma ve yıkım mevcut sıralı bina snapshot’ları üzerinden sunuluyor. Değişen bina oluşturma mesajı nedeniyle Steam lobi protokolü **5**. İki bilgisayarlı Steam kabulü bekliyor. [Bekleyen Steam kabulü](../QA/PendingMultiplayerAcceptance.md)

## Inspector

| BuildingFootprint alanı | Varsayılan |
|---|---|
| Maximum Slope | Cannon ve Shield **40°**, Mining Camp **35°** |
| Minimum Ground Support | **%65** kesintisiz taban |
| Ground Contact Tolerance | **0,06** Unity birimi |
| Settling Seconds | **0,20 sn**, Ease Out |
| Visual Embed Depth | **0,045** Unity birimi, yalnızca taban sprite’ı |

## Doğrulama

Unity **6000.3.26f1** derlemesi başarılı. **5/5 EditMode** testi ve ayrı odaklı koşularda **21 farklı PlayMode** vakası geçti. Kapsam, Level_01’de üç yapının düz zeminde inşasını, iki takımda eğimli yerleşimi, eğimli madenin sahiplenilmesini, önizleme eşleşmesini, dik kıyıda kırmızı X’i, yuvarlak yüzeyleri, kısmi destek kaybını ve kraterde art arda iki iniş denemesini içeriyor. Ayrık parça, başka terrain ve dünya sınırı mevcut terminal sonuçları verdi. Eğimli Cannon gerçek atışta karşı eğimdeki Shield katmanına isabet etti. Lv2 ve Lv3 yükseltmelerinde eğim ve muzzle korundu. Replay ile saha temiz başladı.

İlk koşulardaki dik kıyı yerleşimi ve maden kök konumu beklentileri, geçerli yüzey ve döndürülmüş taban ankrajı üzerinden güncellendi. Küçük kesikten sonra kalan desteği korumak için mevcut pozun destek ölçümü eklendi. Ayrı yerel FishNet istemcisi, oluşturma ve oturma mesajlarının poz ve terrain sırası alanlarını doğruladı. Replica testi, oturma pozunun ilgili terrain revizyonu geldikten sonra uygulandığını doğruladı.

## Kanıt

- [Düz yüzey](M3_4_B_Grounding_Gameplay/Flat_Surface.png) · [Pozitif eğim](M3_4_B_Grounding_Gameplay/Positive_Slope.png) · [Negatif eğim](M3_4_B_Grounding_Gameplay/Negative_Slope.png) · [Eğimli maden](M3_4_B_Grounding_Gameplay/MiningCamp_Slope.png)
- [Yerleştirme önizlemesi](M3_4_B_Grounding_Gameplay/Placement_Preview_Alignment.png) · [Kraterde iniş](M3_4_B_Grounding_Gameplay/Crater_Landing.png) · [Cannon trajectory](M3_4_B_Grounding_Gameplay/Cannon_Trajectory_Alignment.png) · [Shield katmanları](M3_4_B_Grounding_Gameplay/Shield_Alignment.png)
- [Önce ve sonra](M3_4_B_Grounding_Gameplay/Grounding_Before_After.png) · [Tam Level_01 görüntüsü](M3_4_B_Grounding_Gameplay/Full_Gameplay_1920.png)

Ekran görüntüleri 1920 × 1080 Unity kamera çıktılarıdır. Yakın planlar aynı Level_01 maçından alındı. Karşılaştırma, önceki M3.4-R1 çekimini bu revizyondaki çekimle yan yana gösterir.
