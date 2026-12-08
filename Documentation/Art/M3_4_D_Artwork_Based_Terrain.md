# M3.4-D — Artwork tabanlı terrain altyapısı

Level_01 test sahnesi artık geçici **Terrain Body**, **Back Vegetation** ve **Front Vegetation** PNG’lerini kullanıyor. Başlangıç Collision Mask, önceki yuvarlatılmış test maskesiyle hücre hücre aynı. **800 × 352 @ 64 PPU**, **12,5 × 5,5** dünya birimi ve başlangıç checksum’ı **3024A2D1** korunuyor.

## Veri sözleşmesi ve render

- **TerrainArtworkDefinition** kaynak PNG’leri, Collision Mask’i, PPU’yu ve ortak materyali tanımlar. Terrain örneği kendi kimliğini ve sol alt dünya konumunu taşır. **TerrainGrid**, dünya noktası, artwork UV, fizik hücresi ve dünya sınırları dönüşümlerini sağlar. Taban eksenlerini korumak için artwork terrain kökü yalnızca ötelenebilir. Sprite ölçeği görsel çocuklara uygulanır.
- Collision Mask’in alfa kanalı runtime fizik maskesini başlatır. Collider, Dynamic Surface Solver, yapı desteği, Gold Deposit ve bileşen topolojisi bu maskeyi okur. Diğer PNG’ler fiziksel destek üretmez. Grafik ve fizik çözünürlükleri bağımsızdır. Testte **768 × 384** görseli olan **192 × 96 @ 48 PPU** ikinci ada da kullanıldı.
- **ArtworkTerrainVisual**, her terrain için fizik hücresi boyutunda ayrı bir görünürlük maskesi oluşturur. URP shader’ı kaynak RGBA alfa değerini bu maskeyle çarpar. Başlangıçta şeffaf çizilen yerler şeffaf kalır. Sağlam dekorasyon fizik sınırının dışına taşabilir.
- Onaylanan dairesel kesik, görsel maskede aynı hücreleri kapatır. Topoloji temizliğiyle silinen katı hücreler de kapanır. Aynı kesik üst üste geldiğinde geçmiş delikler geri dönmez. Görsel katmanlar tek ortak materyali kullanır ve her terrain kendi maskesini material property block ile bağlar. Mevcut prosedürel görünüm, artwork tanımı kullanılmayan araziler için korunur.

## Performans ve ağ

CPU, yalnızca kesik dikdörtgenini ve silinen hücreleri işaretler. Her başarılı kesikten sonra **tek** düşük çözünürlüklü texture yüklemesi yapılır. Level_01’de R8 maskesi **281.600 bayttır**. R8 desteklenmediğinde RGBA32 geri dönüşü vardır. Kaynak artwork texture’ı üzerinde çalışma zamanı kopyası veya piksel yazımı yapılmaz. Sahne kapanınca çalışma maskesi ve sprite nesneleri bırakılır.

FishNet mevcut terrain commit sırasını taşır. Her uç görsel maskeyi fiziksel kesikten yerel olarak günceller. Fiziksel tanımın standart dışı ızgara ölçüleri ve PPU’su checksum’a dahil edilir. **Protokol 6** kullanılır. Görsel kaynaklar checksum’a girmez. Gerçek iki bilgisayarlı Steam kabulü açık. [QA kaydı](../QA/PendingMultiplayerAcceptance.md)

## Doğrulama

Unity **6000.3.26f1** derlemesi başarılı. **4 EditMode** ve ayrı odaklı koşularda **16 farklı PlayMode** vakası geçti. Unity kamera örnekleri, katı hücre üzerinde şeffaf çizimi, fiziksel silüet dışında görünen bitki örtüsünü ve kesik içinden yeniden görünen gökyüzünü doğruladı. Bağımsız adalar kendi maskelerini tuttu. Tekrarlanan kesikler, parçalanma, prosedürel geri dönüş, eğimli bina yerleştirme, destek kaybı ve iniş, cevher düşüşü ve Replay sıfırlaması geçti.

Ayrı yerel FishNet istemcisi iki sıralı terrain commit’i aldı. Yerel replay, istemcinin görünürlük maskesini güncelledi ve iki uçta aynı fiziksel checksum oluştu. İlk kamera testindeki sabit iki karelik cevher kontrolü, gerçek düşüş ve yeniden oturma durumlarını bekleyecek şekilde değiştirildi.

## Şimdiki sınırlar

Bitki katmanları kesik alanıyla kırpılır. Kesik dışında kalan dekorasyon, kök bağlantısını kaybettiğinde ancak sonraki aşamada ele alınacak. Şimdiki tanılama görselleri fiziksel sınırları ve katmanlamayı göstermek içindir. Photoshop teslimlerinde ortak canvas ve gerçek temas çizgisi korunmalı. [Photoshop üretim rehberi](M3_4_D_Terrain_Artwork_Authoring_Guide.md)

## Unity tanılama görüntüleri

Görüntüler **1920 × 1080** Unity kamera çıktılarıdır. Collision Mask ve örtüşme görüntülerinde fiziksel alan camgöbeğiyle işaretlendi.

- [Özgün artwork](M3_4_D_Artwork_Gameplay/Original_Artwork.png) · [Collision Mask](M3_4_D_Artwork_Gameplay/Collision_Mask.png) · [Artwork ve collider örtüşmesi](M3_4_D_Artwork_Gameplay/Artwork_Collision_Overlay.png)
- [Bitki katmanları](M3_4_D_Artwork_Gameplay/Vegetation_Layers.png) · [İlk kesik](M3_4_D_Artwork_Gameplay/First_Destruction.png) · [Tekrarlanan kesik](M3_4_D_Artwork_Gameplay/Repeated_Destruction.png)
- [Bağımsız araziler](M3_4_D_Artwork_Gameplay/Independent_Terrain_Objects.png) · [Bina ve cevher teması](M3_4_D_Artwork_Gameplay/Building_And_Gold_Grounding.png) · [Tam Level_01](M3_4_D_Artwork_Gameplay/Full_Gameplay_1920.png)
